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

public interface IRealtimeEventPublisher
{
    Task PublishWebsiteEventAsync(RealtimeEventMessage message, CancellationToken cancellationToken = default);
}

public interface IHtmlRendererService
{
    string RenderPageHtml(Website website, Page page);
    string RenderPublishedSnapshotPageHtml(DTOs.PublishedWebsiteDto site, string? slug = null);
}
