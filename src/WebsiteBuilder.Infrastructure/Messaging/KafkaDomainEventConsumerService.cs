using System.Text;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Interfaces;

namespace WebsiteBuilder.Infrastructure.Messaging;

public sealed class KafkaDomainEventConsumerService(
    IOptions<KafkaOptions> options,
    IKafkaEventAuditStore auditStore,
    ILogger<KafkaDomainEventConsumerService> logger)
    : BackgroundService
{
    private readonly KafkaOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled || !_options.EnableConsumer || string.IsNullOrWhiteSpace(_options.BootstrapServers))
        {
            logger.LogInformation("Kafka background consumer disabled.");
            return;
        }

        // Yield immediately so Kestrel starts without waiting for Kafka broker warmup
        await Task.Yield();

        if (_options.AutoCreateTopics)
        {
            await EnsureTopicsExistAsync(stoppingToken);
        }

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroupId,
            ClientId = $"{_options.ClientId}-consumer",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            AllowAutoCreateTopics = true
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig)
            .SetErrorHandler((_, err) =>
                logger.LogWarning("Kafka consumer error ({Code}): {Reason}", err.Code, err.Reason))
            .Build();

        consumer.Subscribe(KafkaTopics.All);
        logger.LogInformation(
            "Kafka consumer subscribed to topics [{Topics}] with group {GroupId}",
            string.Join(", ", KafkaTopics.All),
            _options.ConsumerGroupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(TimeSpan.FromSeconds(1));
                if (result is null || result.IsPartitionEOF)
                {
                    continue;
                }

                var eventType = ExtractHeader(result.Message.Headers, "event-type") ?? "unknown";
                var record = new ConsumedKafkaEventRecord(
                    result.Topic,
                    result.Partition.Value,
                    result.Offset.Value,
                    result.Message.Key ?? string.Empty,
                    eventType,
                    result.Message.Value ?? "{}",
                    DateTime.UtcNow);

                auditStore.Record(record);

                logger.LogInformation(
                    "Consumed Kafka event {EventType} from {Topic}[{Partition}]@{Offset} (key={Key})",
                    record.EventType,
                    record.Topic,
                    record.Partition,
                    record.Offset,
                    record.Key);

                consumer.Commit(result);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException ex)
            {
                logger.LogWarning("Kafka consume error: {Reason}. Retrying in 3s...", ex.Error.Reason);
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error in Kafka consumer loop. Retrying in 5s...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        try
        {
            consumer.Close();
        }
        catch
        {
            // ignore shutdown race
        }
    }

    private async Task EnsureTopicsExistAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= 5 && !cancellationToken.IsCancellationRequested; attempt++)
        {
            try
            {
                using var admin = new AdminClientBuilder(new AdminClientConfig
                {
                    BootstrapServers = _options.BootstrapServers
                }).Build();

                var specs = KafkaTopics.All.Select(topic => new TopicSpecification
                {
                    Name = topic,
                    NumPartitions = _options.TopicPartitions,
                    ReplicationFactor = _options.ReplicationFactor
                }).ToList();

                await admin.CreateTopicsAsync(specs);
                logger.LogInformation("Ensured Kafka topics exist: {Topics}", string.Join(", ", KafkaTopics.All));
                return;
            }
            catch (CreateTopicsException ex)
            {
                var nonExistingErrors = ex.Results
                    .Where(r => r.Error.Code != ErrorCode.TopicAlreadyExists && r.Error.IsError)
                    .ToList();

                if (nonExistingErrors.Count == 0)
                {
                    logger.LogInformation("Kafka topics already exist.");
                    return;
                }

                logger.LogWarning("Kafka topic creation retry {Attempt}/5 failed: {Message}", attempt, ex.Message);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Kafka admin unavailable (attempt {Attempt}/5): {Message}", attempt, ex.Message);
            }

            await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
        }
    }

    private static string? ExtractHeader(Headers? headers, string key)
    {
        if (headers is null) return null;
        var header = headers.FirstOrDefault(h => h.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        return header is null ? null : Encoding.UTF8.GetString(header.GetValueBytes());
    }
}
