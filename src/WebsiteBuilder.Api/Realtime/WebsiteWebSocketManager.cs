using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using StackExchange.Redis;
using WebsiteBuilder.Application.Common.Interfaces;

namespace WebsiteBuilder.Api.Realtime;

public sealed record CollaboratorPresence(
    string ConnectionId,
    string UserId,
    string DisplayName,
    string? SelectedBlockId,
    DateTime ConnectedAtUtc);

public sealed class WebsiteWebSocketConnection(
    string connectionId,
    Guid websiteId,
    string userId,
    string displayName,
    WebSocket socket)
{
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public string ConnectionId { get; } = connectionId;
    public Guid WebsiteId { get; } = websiteId;
    public string UserId { get; } = userId;
    public string DisplayName { get; } = displayName;
    public string? SelectedBlockId { get; set; }
    public DateTime ConnectedAtUtc { get; } = DateTime.UtcNow;
    public WebSocket Socket { get; } = socket;

    public CollaboratorPresence ToPresence() =>
        new(ConnectionId, UserId, DisplayName, SelectedBlockId, ConnectedAtUtc);

    public async Task SendJsonAsync(string json, CancellationToken cancellationToken = default)
    {
        if (Socket.State != WebSocketState.Open) return;

        var bytes = Encoding.UTF8.GetBytes(json);
        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            if (Socket.State == WebSocketState.Open)
            {
                await Socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
            }
        }
        finally
        {
            _sendLock.Release();
        }
    }
}

public sealed class WebsiteWebSocketManager : IRealtimeEventPublisher, IDisposable
{
    private const string RedisChannelName = "wb:ws:broadcast";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, WebsiteWebSocketConnection>> _rooms = new();
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<WebsiteWebSocketManager> _logger;
    private readonly string _nodeId = Guid.NewGuid().ToString("N")[..8];
    private bool _subscribed;

    public WebsiteWebSocketManager(
        IConnectionMultiplexer redis,
        ILogger<WebsiteWebSocketManager> logger)
    {
        _redis = redis;
        _logger = logger;
        TrySubscribeRedis();
    }

    private void TrySubscribeRedis()
    {
        try
        {
            if (!_redis.IsConnected) return;
            var subscriber = _redis.GetSubscriber();
            subscriber.Subscribe(RedisChannel.Literal(RedisChannelName), (channel, value) =>
            {
                if (value.IsNullOrEmpty) return;
                _ = HandleRedisEnvelopeAsync(value.ToString());
            });
            _subscribed = true;
            _logger.LogInformation("WebSocket Redis Pub/Sub backplane subscribed on node {NodeId}", _nodeId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis Pub/Sub unavailable; WebSocket manager operating in single-node mode.");
        }
    }

    public async Task<WebsiteWebSocketConnection> RegisterAsync(
        Guid websiteId,
        string userId,
        string displayName,
        WebSocket socket,
        CancellationToken cancellationToken = default)
    {
        var connId = Guid.NewGuid().ToString("N")[..12];
        var connection = new WebsiteWebSocketConnection(connId, websiteId, userId, displayName, socket);

        var room = _rooms.GetOrAdd(websiteId, _ => new ConcurrentDictionary<string, WebsiteWebSocketConnection>());
        room[connId] = connection;

        _logger.LogInformation(
            "WebSocket connected: conn={ConnId} user={User} website={WebsiteId} roomSize={Count}",
            connId, displayName, websiteId, room.Count);

        await BroadcastPresenceAsync(websiteId, cancellationToken);
        return connection;
    }

    public async Task UnregisterAsync(WebsiteWebSocketConnection connection, CancellationToken cancellationToken = default)
    {
        if (_rooms.TryGetValue(connection.WebsiteId, out var room))
        {
            room.TryRemove(connection.ConnectionId, out _);
            if (room.IsEmpty)
            {
                _rooms.TryRemove(connection.WebsiteId, out _);
            }
            else
            {
                await BroadcastPresenceAsync(connection.WebsiteId, cancellationToken);
            }
        }

        _logger.LogInformation(
            "WebSocket disconnected: conn={ConnId} website={WebsiteId}",
            connection.ConnectionId, connection.WebsiteId);
    }

    public IReadOnlyList<CollaboratorPresence> GetRoomCollaborators(Guid websiteId)
    {
        if (!_rooms.TryGetValue(websiteId, out var room))
        {
            return [];
        }

        return room.Values.Select(c => c.ToPresence()).ToList();
    }

    public async Task BroadcastToRoomAsync(
        Guid websiteId,
        object message,
        string? excludeConnectionId = null,
        bool publishToRedis = true,
        CancellationToken cancellationToken = default)
    {
        var payloadJson = JsonSerializer.Serialize(message, JsonOptions);
        await FanOutLocalAsync(websiteId, payloadJson, excludeConnectionId, cancellationToken);

        if (publishToRedis)
        {
            await PublishToRedisBackplaneAsync(websiteId, payloadJson, excludeConnectionId);
        }
    }

    public async Task PublishWebsiteEventAsync(
        RealtimeEventMessage message,
        CancellationToken cancellationToken = default)
    {
        await BroadcastToRoomAsync(message.WebsiteId, message, excludeConnectionId: null, publishToRedis: true, cancellationToken);
    }

    public async Task BroadcastPresenceAsync(Guid websiteId, CancellationToken cancellationToken = default)
    {
        var collaborators = GetRoomCollaborators(websiteId);
        var message = new
        {
            type = "presence.updated",
            websiteId,
            onlineCount = collaborators.Count,
            collaborators,
            timestampUtc = DateTime.UtcNow
        };

        await BroadcastToRoomAsync(websiteId, message, excludeConnectionId: null, publishToRedis: false, cancellationToken);
    }

    private async Task FanOutLocalAsync(
        Guid websiteId,
        string payloadJson,
        string? excludeConnectionId,
        CancellationToken cancellationToken)
    {
        if (!_rooms.TryGetValue(websiteId, out var room)) return;

        var deadIds = new List<string>();
        foreach (var (connId, conn) in room)
        {
            if (excludeConnectionId is not null && connId == excludeConnectionId) continue;
            if (conn.Socket.State != WebSocketState.Open)
            {
                deadIds.Add(connId);
                continue;
            }

            try
            {
                await conn.SendJsonAsync(payloadJson, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to send WebSocket message to {ConnId}", connId);
                deadIds.Add(connId);
            }
        }

        foreach (var id in deadIds)
        {
            room.TryRemove(id, out _);
        }
    }

    private async Task PublishToRedisBackplaneAsync(Guid websiteId, string payloadJson, string? excludeConnectionId)
    {
        try
        {
            if (!_redis.IsConnected) return;
            if (!_subscribed) TrySubscribeRedis();

            var envelope = JsonSerializer.Serialize(new RedisBroadcastEnvelope(_nodeId, websiteId, payloadJson, excludeConnectionId), JsonOptions);
            await _redis.GetSubscriber().PublishAsync(RedisChannel.Literal(RedisChannelName), envelope);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Skipping Redis Pub/Sub fan-out (Redis temporarily unavailable).");
        }
    }

    private async Task HandleRedisEnvelopeAsync(string raw)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<RedisBroadcastEnvelope>(raw, JsonOptions);
            if (envelope is null || envelope.SourceNodeId == _nodeId) return;

            await FanOutLocalAsync(envelope.WebsiteId, envelope.PayloadJson, envelope.ExcludeConnectionId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to process Redis Pub/Sub WebSocket envelope.");
        }
    }

    public void Dispose()
    {
        if (_subscribed && _redis.IsConnected)
        {
            try
            {
                _redis.GetSubscriber().Unsubscribe(RedisChannel.Literal(RedisChannelName));
            }
            catch
            {
                // ignore shutdown race
            }
        }
    }

    private sealed record RedisBroadcastEnvelope(
        string SourceNodeId,
        Guid WebsiteId,
        string PayloadJson,
        string? ExcludeConnectionId);
}
