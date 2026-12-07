using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites;

namespace WebsiteBuilder.Application.Common.Interfaces;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}

public sealed record RealtimeEventMessage(
    string Type,
    Guid WebsiteId,
    Guid? PageId,
    string? Actor,
    object? Payload,
    DateTime TimestampUtc);

public sealed record IntegrationEventEnvelope(
    Guid EventId,
    string EventType,
    string AggregateId,
    DateTime OccurredOnUtc,
    object Payload);

public interface IEventBusPublisher
{
    Task PublishAsync(
        string topic,
        string partitionKey,
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken = default);
}

public sealed record ConsumedKafkaEventRecord(
    string Topic,
    int Partition,
    long Offset,
    string Key,
    string EventType,
    string PayloadJson,
    DateTime ConsumedAtUtc);

public interface IKafkaEventAuditStore
{
    void Record(ConsumedKafkaEventRecord record);
    IReadOnlyList<ConsumedKafkaEventRecord> GetRecent(int limit = 50);
}

public interface IWebsiteSearchService
{
    Task IndexWebsiteAsync(Website website, CancellationToken cancellationToken = default);
    Task DeleteWebsiteAsync(Guid websiteId, CancellationToken cancellationToken = default);
    Task<DTOs.WebsiteSearchResponseDto> SearchWebsitesAsync(
        string query,
        Guid? ownerId = null,
        bool publishedOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
    Task<int> ReindexAllAsync(IReadOnlyList<Website> websites, CancellationToken cancellationToken = default);
}

public interface IRealtimeEventPublisher
{
    Task PublishWebsiteEventAsync(RealtimeEventMessage message, CancellationToken cancellationToken = default);
}

public interface IHtmlRendererService
{
    string RenderPageHtml(Website website, Page page);
    string RenderPublishedSnapshotPageHtml(DTOs.PublishedWebsiteDto site, string? slug = null);
}
