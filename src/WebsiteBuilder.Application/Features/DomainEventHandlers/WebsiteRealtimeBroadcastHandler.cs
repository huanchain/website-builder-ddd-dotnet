using MediatR;
using Microsoft.Extensions.Logging;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;

namespace WebsiteBuilder.Application.Features.DomainEventHandlers;

public sealed class WebsiteRealtimeBroadcastHandler(
    IRealtimeEventPublisher realtimePublisher,
    ICurrentUserService currentUserService,
    ILogger<WebsiteRealtimeBroadcastHandler> logger)
    : INotificationHandler<WebsiteUpdatedEvent>,
      INotificationHandler<WebsitePublishedEvent>,
      INotificationHandler<WebsiteUnpublishedEvent>,
      INotificationHandler<PageLayoutUpdatedEvent>
{
    public async Task Handle(PageLayoutUpdatedEvent notification, CancellationToken cancellationToken)
    {
        logger.LogDebug("Broadcasting WebSocket page layout update for website {WebsiteId}", notification.WebsiteId);
        await realtimePublisher.PublishWebsiteEventAsync(
            new RealtimeEventMessage(
                "layout.saved",
                notification.WebsiteId,
                notification.PageId,
                currentUserService.Email ?? "system",
                new { notification.PageId, notification.BlockCount, notification.Subdomain },
                DateTime.UtcNow),
            cancellationToken);
    }

    public async Task Handle(WebsitePublishedEvent notification, CancellationToken cancellationToken)
    {
        await realtimePublisher.PublishWebsiteEventAsync(
            new RealtimeEventMessage(
                "website.published",
                notification.WebsiteId,
                null,
                currentUserService.Email ?? "system",
                new { notification.Subdomain, notification.Version },
                DateTime.UtcNow),
            cancellationToken);
    }

    public async Task Handle(WebsiteUnpublishedEvent notification, CancellationToken cancellationToken)
    {
        await realtimePublisher.PublishWebsiteEventAsync(
            new RealtimeEventMessage(
                "website.unpublished",
                notification.WebsiteId,
                null,
                currentUserService.Email ?? "system",
                new { notification.Subdomain },
                DateTime.UtcNow),
            cancellationToken);
    }

    public async Task Handle(WebsiteUpdatedEvent notification, CancellationToken cancellationToken)
    {
        await realtimePublisher.PublishWebsiteEventAsync(
            new RealtimeEventMessage(
                "website.updated",
                notification.WebsiteId,
                null,
                currentUserService.Email ?? "system",
                new { notification.Subdomain },
                DateTime.UtcNow),
            cancellationToken);
    }
}
