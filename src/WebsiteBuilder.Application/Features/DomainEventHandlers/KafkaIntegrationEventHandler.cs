using MediatR;
using Microsoft.Extensions.Logging;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;

namespace WebsiteBuilder.Application.Features.DomainEventHandlers;

public sealed class KafkaIntegrationEventHandler(
    IEventBusPublisher eventBusPublisher,
    ILogger<KafkaIntegrationEventHandler> logger)
    : INotificationHandler<UserRegisteredEvent>,
      INotificationHandler<WebsiteCreatedEvent>,
      INotificationHandler<WebsiteUpdatedEvent>,
      INotificationHandler<WebsitePublishedEvent>,
      INotificationHandler<WebsiteUnpublishedEvent>,
      INotificationHandler<PageLayoutUpdatedEvent>
{
    public Task Handle(UserRegisteredEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.UserEvents,
            notification.UserId.ToString(),
            "user.registered",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.UserId, notification.Email, notification.FullName },
            cancellationToken);

    public Task Handle(WebsiteCreatedEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.WebsiteEvents,
            notification.WebsiteId.ToString(),
            "website.created",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.WebsiteId, notification.OwnerId, notification.Subdomain },
            cancellationToken);

    public Task Handle(WebsiteUpdatedEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.WebsiteEvents,
            notification.WebsiteId.ToString(),
            "website.updated",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.WebsiteId, notification.OwnerId, notification.Subdomain },
            cancellationToken);

    public Task Handle(WebsitePublishedEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.WebsiteEvents,
            notification.WebsiteId.ToString(),
            "website.published",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.WebsiteId, notification.OwnerId, notification.Subdomain, notification.Version },
            cancellationToken);

    public Task Handle(WebsiteUnpublishedEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.WebsiteEvents,
            notification.WebsiteId.ToString(),
            "website.unpublished",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.WebsiteId, notification.OwnerId, notification.Subdomain },
            cancellationToken);

    public Task Handle(PageLayoutUpdatedEvent notification, CancellationToken cancellationToken) =>
        PublishAsync(
            KafkaTopics.PageEvents,
            notification.WebsiteId.ToString(),
            "page.layout.updated",
            notification.EventId,
            notification.OccurredOnUtc,
            new { notification.WebsiteId, notification.PageId, notification.Subdomain, notification.BlockCount },
            cancellationToken);

    private async Task PublishAsync(
        string topic,
        string aggregateId,
        string eventType,
        Guid eventId,
        DateTime occurredOnUtc,
        object payload,
        CancellationToken cancellationToken)
    {
        logger.LogDebug("Publishing Kafka integration event {EventType} to topic {Topic} (key={Key})", eventType, topic, aggregateId);
        var envelope = new IntegrationEventEnvelope(eventId, eventType, aggregateId, occurredOnUtc, payload);
        await eventBusPublisher.PublishAsync(topic, aggregateId, envelope, cancellationToken);
    }
}
