using MediatR;
using Microsoft.Extensions.Logging;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using WebsiteBuilder.Domain.Repositories;

namespace WebsiteBuilder.Application.Features.DomainEventHandlers;

public sealed class WebsiteSearchSyncHandler(
    IWebsiteRepository websiteRepository,
    IWebsiteSearchService searchService,
    ILogger<WebsiteSearchSyncHandler> logger)
    : INotificationHandler<WebsiteCreatedEvent>,
      INotificationHandler<WebsiteUpdatedEvent>,
      INotificationHandler<WebsitePublishedEvent>,
      INotificationHandler<WebsiteUnpublishedEvent>,
      INotificationHandler<PageLayoutUpdatedEvent>
{
    public Task Handle(WebsiteCreatedEvent notification, CancellationToken cancellationToken) =>
        SyncAsync(notification.WebsiteId, cancellationToken);

    public Task Handle(WebsiteUpdatedEvent notification, CancellationToken cancellationToken) =>
        SyncAsync(notification.WebsiteId, cancellationToken);

    public Task Handle(WebsitePublishedEvent notification, CancellationToken cancellationToken) =>
        SyncAsync(notification.WebsiteId, cancellationToken);

    public Task Handle(WebsiteUnpublishedEvent notification, CancellationToken cancellationToken) =>
        SyncAsync(notification.WebsiteId, cancellationToken);

    public Task Handle(PageLayoutUpdatedEvent notification, CancellationToken cancellationToken) =>
        SyncAsync(notification.WebsiteId, cancellationToken);

    private async Task SyncAsync(Guid websiteId, CancellationToken cancellationToken)
    {
        var website = await websiteRepository.GetByIdAsync(websiteId, cancellationToken);
        if (website is null) return;

        logger.LogDebug("Syncing website {WebsiteId} to Elasticsearch index", websiteId);
        await searchService.IndexWebsiteAsync(website, cancellationToken);
    }
}
