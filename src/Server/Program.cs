using System.Net.WebSockets;
using System.Text;
using Newtonsoft.Json;
using Server;
using _Project.Scripts.Shared.Protocol;

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrEmpty(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://127.0.0.1:5000");
}

var app = builder.Build();

const int BufferSize = 1024;
const int MaxMessageBytes = 8192;
var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
int nextConnectionId = 0;
var room = new GameRoom();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(15),
    KeepAliveTimeout = TimeSpan.FromSeconds(15)
});

app.MapGet("/health", () => Results.Text("ready"));

app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    int connectionId = Interlocked.Increment(ref nextConnectionId);
    using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
    CancellationToken ct = context.RequestAborted;
    Console.WriteLine($"[#{connectionId}] Подключён");

    try
    {
        if (!await room.TryJoinAsync(socket))
        {
            return;
        }

        while (socket.State == WebSocketState.Open)
        {
            string text = await ReadTextAsync(socket, ct);
            if (text == null)
            {
                break;
            }

            Message request = null;
            try
            {
                request = Message.Decode(text);
            }
            catch (JsonException)
            {
                Console.WriteLine($"[#{connectionId}] Некорректное сообщение JSON");
            }

            await room.HandleMessageAsync(socket, request);
        }
    }
    catch (WebSocketException ex)
    {
        Console.WriteLine($"[#{connectionId}] Ошибка WebSocket: {ex.Message}");
    }
    catch (OperationCanceledException)
    {
    }
    finally
    {
        await room.LeaveAsync(socket);
        await room.CloseSafeAsync(socket, WebSocketCloseStatus.NormalClosure);
        Console.WriteLine($"[#{connectionId}] Отключён (состояние: {socket.State})");
    }
});

app.Run();

async Task<string> ReadTextAsync(WebSocket socket, CancellationToken ct)
{
    byte[] buffer = new byte[BufferSize];
    using var body = new MemoryStream();
    WebSocketReceiveResult part;

    do
    {
        part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
        if (part.MessageType == WebSocketMessageType.Close)
        {
            return null;
        }

        if (part.MessageType != WebSocketMessageType.Text)
        {
            await room.CloseSafeAsync(socket, WebSocketCloseStatus.InvalidMessageType, "Text only");
            return null;
        }

        if (body.Length + part.Count > MaxMessageBytes)
        {
            await room.CloseSafeAsync(socket, WebSocketCloseStatus.MessageTooBig, "Message too large");
            return null;
        }

        body.Write(buffer, 0, part.Count);
    } while (!part.EndOfMessage);

    try
    {
        return utf8.GetString(body.ToArray());
    }
    catch (DecoderFallbackException)
    {
        await room.CloseSafeAsync(socket, WebSocketCloseStatus.InvalidPayloadData, "Invalid UTF-8");
        return null;
    }
}