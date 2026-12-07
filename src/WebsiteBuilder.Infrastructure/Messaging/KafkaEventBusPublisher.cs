using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebsiteBuilder.Application.Common.Interfaces;

namespace WebsiteBuilder.Infrastructure.Messaging;

public sealed class InMemoryKafkaEventAuditStore : IKafkaEventAuditStore
{
    private const int MaxEntries = 200;
    private readonly ConcurrentQueue<ConsumedKafkaEventRecord> _events = new();

    public void Record(ConsumedKafkaEventRecord record)
    {
        _events.Enqueue(record);
        while (_events.Count > MaxEntries)
        {
            _events.TryDequeue(out _);
        }
    }

    public IReadOnlyList<ConsumedKafkaEventRecord> GetRecent(int limit = 50)
    {
        var take = Math.Clamp(limit, 1, MaxEntries);
        return _events.Reverse().Take(take).ToList();
    }
}

public sealed class KafkaEventBusPublisher : IEventBusPublisher, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly KafkaOptions _options;
    private readonly ILogger<KafkaEventBusPublisher> _logger;
    private readonly IProducer<string, string>? _producer;

    public KafkaEventBusPublisher(
        IOptions<KafkaOptions> options,
        ILogger<KafkaEventBusPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.BootstrapServers))
        {
            _logger.LogInformation("Kafka publisher disabled via configuration.");
            return;
        }

        var config = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            ClientId = _options.ClientId,
            Acks = Acks.All,
            EnableIdempotence = true,
            CompressionType = CompressionType.Snappy,
            MessageTimeoutMs = 5000,
            SocketTimeoutMs = 4000,
            MessageSendMaxRetries = 2
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, err) =>
                _logger.LogWarning("Kafka producer error ({Code}): {Reason}", err.Code, err.Reason))
            .Build();
    }

    public async Task PublishAsync(
        string topic,
        string partitionKey,
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken = default)
    {
        if (_producer is null)
        {
            return;
        }

        try
        {
            var payloadJson = JsonSerializer.Serialize(envelope, JsonOptions);
            var message = new Message<string, string>
            {
                Key = partitionKey,
                Value = payloadJson,
                Headers = new Headers
                {
                    { "event-type", Encoding.UTF8.GetBytes(envelope.EventType) },
                    { "event-id", Encoding.UTF8.GetBytes(envelope.EventId.ToString()) },
                    { "source", Encoding.UTF8.GetBytes(_options.ClientId) }
                }
            };

            var delivery = await _producer.ProduceAsync(topic, message, cancellationToken);
            _logger.LogInformation(
                "Published Kafka event {EventType} to {Topic}[{Partition}]@{Offset}",
                envelope.EventType,
                delivery.Topic,
                delivery.Partition.Value,
                delivery.Offset.Value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to publish Kafka event {EventType} to topic {Topic}. Core transaction remains committed.",
                envelope.EventType,
                topic);
        }
    }

    public void Dispose()
    {
        if (_producer is not null)
        {
            try
            {
                _producer.Flush(TimeSpan.FromSeconds(3));
            }
            catch
            {
                // ignore flush error during shutdown
            }

            _producer.Dispose();
        }
    }
}
