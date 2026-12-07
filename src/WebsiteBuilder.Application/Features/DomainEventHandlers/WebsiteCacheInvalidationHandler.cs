using MediatR;
using Microsoft.Extensions.Logging;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;

namespace WebsiteBuilder.Application.Features.DomainEventHandlers;

public sealed class WebsiteCacheInvalidationHandler(
    ICacheService cacheService,
    ILogger<WebsiteCacheInvalidationHandler> logger)
    : INotificationHandler<WebsiteCreatedEvent>,
      INotificationHandler<WebsiteUpdatedEvent>,
      INotificationHandler<WebsitePublishedEvent>,
      INotificationHandler<WebsiteUnpublishedEvent>,
      INotificationHandler<PageLayoutUpdatedEvent>
{
    public async Task Handle(WebsiteCreatedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Invalidating website list cache for user {OwnerId}", notification.OwnerId);
        await cacheService.RemoveAsync(CacheKeys.UserWebsites(notification.OwnerId), cancellationToken);
    }

    public async Task Handle(WebsiteUpdatedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Invalidating caches for updated website {WebsiteId}", notification.WebsiteId);
        await cacheService.RemoveAsync(CacheKeys.WebsiteDetail(notification.WebsiteId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.UserWebsites(notification.OwnerId), cancellationToken);
    }

    public async Task Handle(WebsitePublishedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Invalidating caches for published website {WebsiteId} ({Subdomain} v{Version})",
            notification.WebsiteId,
            notification.Subdomain,
            notification.Version);

        await cacheService.RemoveAsync(CacheKeys.WebsiteDetail(notification.WebsiteId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.UserWebsites(notification.OwnerId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.PublishedSite(notification.Subdomain), cancellationToken);
    }

    public async Task Handle(WebsiteUnpublishedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Invalidating published cache for {Subdomain}", notification.Subdomain);
        await cacheService.RemoveAsync(CacheKeys.WebsiteDetail(notification.WebsiteId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.UserWebsites(notification.OwnerId), cancellationToken);
        await cacheService.RemoveAsync(CacheKeys.PublishedSite(notification.Subdomain), cancellationToken);
    }

    public async Task Handle(PageLayoutUpdatedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Invalidating detail cache after page {PageId} layout update ({BlockCount} blocks)",
            notification.PageId,
            notification.BlockCount);

        await cacheService.RemoveAsync(CacheKeys.WebsiteDetail(notification.WebsiteId), cancellationToken);
    }
}
