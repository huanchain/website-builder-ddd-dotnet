using System.Net.WebSockets;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using StackExchange.Redis;
using WebsiteBuilder.Api.Realtime;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.Features.DomainEventHandlers;
using WebsiteBuilder.Domain.Aggregates.Websites.Events;
using Xunit;

namespace WebsiteBuilder.Application.UnitTests;

public sealed class WebSocketTests
{
    [Fact]
    public async Task WebsiteWebSocketManager_RegisterBroadcastAndUnregister_ShouldTrackPresenceAndFanOut()
    {
        var redisMock = new Mock<IConnectionMultiplexer>();
        redisMock.Setup(r => r.IsConnected).Returns(false);

        using var manager = new WebsiteWebSocketManager(redisMock.Object, NullLogger<WebsiteWebSocketManager>.Instance);
        var websiteId = Guid.NewGuid();

        var socketA = new InMemoryTestWebSocket();
        var socketB = new InMemoryTestWebSocket();

        var connA = await manager.RegisterAsync(websiteId, "user-1", "Alice", socketA);
        var connB = await manager.RegisterAsync(websiteId, "user-2", "Bob", socketB);

        manager.GetRoomCollaborators(websiteId).Should().HaveCount(2);

        await manager.BroadcastToRoomAsync(
            websiteId,
            new { type = "layout.draft", pageId = "p1" },
            excludeConnectionId: connA.ConnectionId,
            publishToRedis: false);

        socketB.SentMessages.Should().Contain(m => m.Contains("layout.draft"));
        socketA.SentMessages.Should().NotContain(m => m.Contains("layout.draft"));

        await manager.UnregisterAsync(connA);
        manager.GetRoomCollaborators(websiteId).Should().ContainSingle(c => c.DisplayName == "Bob");
    }

    [Fact]
    public async Task WebsiteRealtimeBroadcastHandler_OnWebsitePublished_ShouldEmitRealtimeEvent()
    {
        var publisherMock = new Mock<IRealtimeEventPublisher>();
        var userMock = new Mock<ICurrentUserService>();
        userMock.Setup(u => u.Email).Returns("demo@siteforge.dev");

        var handler = new WebsiteRealtimeBroadcastHandler(
            publisherMock.Object,
            userMock.Object,
            NullLogger<WebsiteRealtimeBroadcastHandler>.Instance);

        var websiteId = Guid.NewGuid();
        var evt = new WebsitePublishedEvent(websiteId, Guid.NewGuid(), "demo-site", 2);

        await handler.Handle(evt, CancellationToken.None);

        publisherMock.Verify(
            p => p.PublishWebsiteEventAsync(
                It.Is<RealtimeEventMessage>(m =>
                    m.Type == "website.published" &&
                    m.WebsiteId == websiteId &&
                    m.Actor == "demo@siteforge.dev"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task WebsiteRealtimeBroadcastHandler_OnPageLayoutUpdated_ShouldEmitLayoutSavedEvent()
    {
        var publisherMock = new Mock<IRealtimeEventPublisher>();
        var userMock = new Mock<ICurrentUserService>();
        userMock.Setup(u => u.Email).Returns("builder@siteforge.dev");

        var handler = new WebsiteRealtimeBroadcastHandler(
            publisherMock.Object,
            userMock.Object,
            NullLogger<WebsiteRealtimeBroadcastHandler>.Instance);

        var websiteId = Guid.NewGuid();
        var pageId = Guid.NewGuid();
        var evt = new PageLayoutUpdatedEvent(websiteId, pageId, "my-site", 5);

        await handler.Handle(evt, CancellationToken.None);

        publisherMock.Verify(
            p => p.PublishWebsiteEventAsync(
                It.Is<RealtimeEventMessage>(m =>
                    m.Type == "layout.saved" &&
                    m.WebsiteId == websiteId &&
                    m.PageId == pageId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private sealed class InMemoryTestWebSocket : WebSocket
    {
        public List<string> SentMessages { get; } = [];
        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => WebSocketState.Open;
        public override string? SubProtocol => null;

        public override void Abort() { }
        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken) => Task.CompletedTask;
        public override void Dispose() { }

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken) =>
            Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, true));

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            SentMessages.Add(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count));
            return Task.CompletedTask;
        }
    }
}
