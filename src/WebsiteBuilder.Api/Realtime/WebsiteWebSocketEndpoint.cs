using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace WebsiteBuilder.Api.Realtime;

public static class WebsiteWebSocketEndpoint
{
    private const int MaxMessageBytes = 512 * 1024; // 512 KB max live layout sync payload

    public static IEndpointRouteBuilder MapWebsiteBuilderWebSockets(this IEndpointRouteBuilder endpoints)
    {
        endpoints.Map("/ws/websites/{websiteId:guid}", HandleConnectionAsync)
            .RequireAuthorization()
            .ExcludeFromDescription();

        return endpoints;
    }

    private static async Task HandleConnectionAsync(
        HttpContext context,
        Guid websiteId,
        WebsiteWebSocketManager wsManager,
        ILoggerFactory loggerFactory)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Expected a WebSocket upgrade request.");
            return;
        }

        var logger = loggerFactory.CreateLogger("WebsiteBuilder.WebSocket");
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
        var displayName = context.User.FindFirstValue(ClaimTypes.Name)
                          ?? context.User.FindFirstValue(ClaimTypes.Email)
                          ?? "Creator";

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var connection = await wsManager.RegisterAsync(websiteId, userId, displayName, socket, context.RequestAborted);

        var welcome = JsonSerializer.Serialize(new
        {
            type = "connected",
            connectionId = connection.ConnectionId,
            websiteId,
            user = displayName,
            collaborators = wsManager.GetRoomCollaborators(websiteId),
            timestampUtc = DateTime.UtcNow
        });
        await connection.SendJsonAsync(welcome, context.RequestAborted);

        try
        {
            await ReceiveLoopAsync(connection, wsManager, logger, context.RequestAborted);
        }
        catch (OperationCanceledException)
        {
            // normal disconnect
        }
        catch (WebSocketException ex)
        {
            logger.LogDebug(ex, "WebSocket closed unexpectedly for {ConnId}", connection.ConnectionId);
        }
        finally
        {
            await wsManager.UnregisterAsync(connection, CancellationToken.None);
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                try
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                }
                catch
                {
                    // ignore close race
                }
            }
        }
    }

    private static async Task ReceiveLoopAsync(
        WebsiteWebSocketConnection connection,
        WebsiteWebSocketManager wsManager,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];

        while (connection.Socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult result;

            do
            {
                result = await connection.Socket.ReceiveAsync(buffer, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return;
                }

                ms.Write(buffer, 0, result.Count);
                if (ms.Length > MaxMessageBytes)
                {
                    await connection.Socket.CloseAsync(
                        WebSocketCloseStatus.MessageTooBig,
                        "Message exceeds 512KB limit.",
                        cancellationToken);
                    return;
                }
            }
            while (!result.EndOfMessage);

            if (result.MessageType != WebSocketMessageType.Text) continue;

            var text = Encoding.UTF8.GetString(ms.ToArray());
            await ProcessClientMessageAsync(connection, text, wsManager, logger, cancellationToken);
        }
    }

    private static async Task ProcessClientMessageAsync(
        WebsiteWebSocketConnection connection,
        string rawJson,
        WebsiteWebSocketManager wsManager,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            if (!doc.RootElement.TryGetProperty("type", out var typeProp)) return;

            var msgType = typeProp.GetString()?.ToLowerInvariant();
            switch (msgType)
            {
                case "ping":
                    await connection.SendJsonAsync(
                        JsonSerializer.Serialize(new { type = "pong", timestampUtc = DateTime.UtcNow }),
                        cancellationToken);
                    break;

                case "cursor.select":
                    connection.SelectedBlockId = doc.RootElement.TryGetProperty("blockId", out var blk)
                        ? blk.GetString()
                        : null;
                    await wsManager.BroadcastPresenceAsync(connection.WebsiteId, cancellationToken);
                    break;

                case "layout.draft":
                    await wsManager.BroadcastToRoomAsync(
                        connection.WebsiteId,
                        new
                        {
                            type = "layout.draft",
                            websiteId = connection.WebsiteId,
                            pageId = doc.RootElement.TryGetProperty("pageId", out var pId) ? pId.GetString() : null,
                            blocks = doc.RootElement.TryGetProperty("blocks", out var blks) ? blks.Clone() : default,
                            actor = connection.DisplayName,
                            senderConnectionId = connection.ConnectionId,
                            timestampUtc = DateTime.UtcNow
                        },
                        excludeConnectionId: connection.ConnectionId,
                        publishToRedis: true,
                        cancellationToken: cancellationToken);
                    break;

                case "theme.draft":
                    await wsManager.BroadcastToRoomAsync(
                        connection.WebsiteId,
                        new
                        {
                            type = "theme.draft",
                            websiteId = connection.WebsiteId,
                            theme = doc.RootElement.TryGetProperty("theme", out var th) ? th.Clone() : default,
                            actor = connection.DisplayName,
                            senderConnectionId = connection.ConnectionId,
                            timestampUtc = DateTime.UtcNow
                        },
                        excludeConnectionId: connection.ConnectionId,
                        publishToRedis: true,
                        cancellationToken: cancellationToken);
                    break;

                default:
                    logger.LogDebug("Ignored unknown WebSocket message type '{Type}'", msgType);
                    break;
            }
        }
        catch (JsonException ex)
        {
            logger.LogDebug(ex, "Malformed WebSocket JSON received from {ConnId}", connection.ConnectionId);
        }
    }
}
