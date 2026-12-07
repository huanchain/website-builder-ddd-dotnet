namespace WebsiteBuilder.Infrastructure.Messaging;

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";

    public bool Enabled { get; set; } = true;
    public bool EnableConsumer { get; set; } = true;
    public bool AutoCreateTopics { get; set; } = true;
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string ClientId { get; set; } = "siteforge-website-builder-api";
    public string ConsumerGroupId { get; set; } = "siteforge-website-builder-consumer";
    public int TopicPartitions { get; set; } = 3;
    public short ReplicationFactor { get; set; } = 1;
}
