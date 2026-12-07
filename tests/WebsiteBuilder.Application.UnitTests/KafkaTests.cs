using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WebsiteBuilder.Application.Common;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.Features.DomainEventHandlers;
using WebsiteBuilder.Domain.Aggregates.Users;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using WebsiteBuilder.Infrastructure.Messaging;
using Xunit;

namespace WebsiteBuilder.Application.UnitTests;

public sealed class KafkaTests
{
    [Fact]
    public async Task KafkaIntegrationEventHandler_OnUserRegistered_ShouldPublishToUsersTopic()
    {
        var publisherMock = new Mock<IEventBusPublisher>();
        var handler = new KafkaIntegrationEventHandler(
            publisherMock.Object,
            NullLogger<KafkaIntegrationEventHandler>.Instance);

        var userId = Guid.NewGuid();
        var evt = new UserRegisteredEvent(userId, "creator@siteforge.dev", "Creator Name");

        await handler.Handle(evt, CancellationToken.None);

        publisherMock.Verify(
            p => p.PublishAsync(
                KafkaTopics.UserEvents,
                userId.ToString(),
                It.Is<IntegrationEventEnvelope>(e =>
                    e.EventType == "user.registered" &&
                    e.AggregateId == userId.ToString() &&
                    e.EventId == evt.EventId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task KafkaIntegrationEventHandler_OnWebsitePublished_ShouldPublishToWebsitesTopic()
    {
        var publisherMock = new Mock<IEventBusPublisher>();
        var handler = new KafkaIntegrationEventHandler(
            publisherMock.Object,
            NullLogger<KafkaIntegrationEventHandler>.Instance);

        var websiteId = Guid.NewGuid();
        var evt = new WebsitePublishedEvent(websiteId, Guid.NewGuid(), "my-store", 4);

        await handler.Handle(evt, CancellationToken.None);

        publisherMock.Verify(
            p => p.PublishAsync(
                KafkaTopics.WebsiteEvents,
                websiteId.ToString(),
                It.Is<IntegrationEventEnvelope>(e =>
                    e.EventType == "website.published" &&
                    e.AggregateId == websiteId.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task KafkaIntegrationEventHandler_OnPageLayoutUpdated_ShouldPublishToPagesTopic()
    {
        var publisherMock = new Mock<IEventBusPublisher>();
        var handler = new KafkaIntegrationEventHandler(
            publisherMock.Object,
            NullLogger<KafkaIntegrationEventHandler>.Instance);

        var websiteId = Guid.NewGuid();
        var pageId = Guid.NewGuid();
        var evt = new PageLayoutUpdatedEvent(websiteId, pageId, "landing", 8);

        await handler.Handle(evt, CancellationToken.None);

        publisherMock.Verify(
            p => p.PublishAsync(
                KafkaTopics.PageEvents,
                websiteId.ToString(),
                It.Is<IntegrationEventEnvelope>(e =>
                    e.EventType == "page.layout.updated" &&
                    e.AggregateId == websiteId.ToString()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void InMemoryKafkaEventAuditStore_ShouldReturnNewestEventsFirstAndRespectLimit()
    {
        var store = new InMemoryKafkaEventAuditStore();

        for (var i = 0; i < 10; i++)
        {
            store.Record(new ConsumedKafkaEventRecord(
                KafkaTopics.WebsiteEvents,
                0,
                i,
                $"site-{i}",
                "website.updated",
                "{}",
                DateTime.UtcNow));
        }

        var recent = store.GetRecent(3);

        recent.Should().HaveCount(3);
        recent[0].Offset.Should().Be(9);
        recent[1].Offset.Should().Be(8);
        recent[2].Offset.Should().Be(7);
    }
}
