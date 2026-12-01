using System.Net.WebSockets;
using System.Text;
using _Project.Scripts.Shared.Models;
using _Project.Scripts.Shared.Protocol;
using _Project.Scripts.Shared.Rules;

namespace Server;

public sealed class GameRoom
{
    private readonly WebSocket[] players = new WebSocket[2];
    private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
    private GameState state;
    private string matchId;

    public async Task<bool> TryJoinAsync(WebSocket socket)
    {
        await gate.WaitAsync();
        try
        {
            int slot = Array.IndexOf(players, null);
            if (slot < 0)
            {
                await SendErrorAsync(socket, "room_full");
                Console.WriteLine("[Room] Отказано в подключении: room_full");
                return false;
            }

            players[slot] = socket;
            Console.WriteLine($"[Room] Игрок занял слот {slot}");
            await SendAsync(socket, Message.Welcome(slot));

            if (players[1 - slot] == null)
            {
                await SendAsync(socket, Message.Waiting());
            }
            else
            {
                await StartMatchAsync();
            }

            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task HandleMessageAsync(WebSocket socket, Message request)
    {
        await gate.WaitAsync();
        try
        {
            int player = Array.IndexOf(players, socket);
            if (player < 0)
            {
                return;
            }

            if (request?.Type == "probe")
            {
                if (string.IsNullOrEmpty(request.Tag))
                {
                    await SendErrorAsync(socket, "invalid_message");
                    return;
                }

                await SendAsync(socket, Message.ProbeOk(request.Tag));
                return;
            }

            string error;
            if (request == null || string.IsNullOrEmpty(request.Type))
            {
                error = "invalid_message";
            }
            else if (request.Type != "move" && request.Type != "restart")
            {
                error = "unknown_type";
            }
            else if (state == null)
            {
                error = "waiting";
            }
            else if (request.MatchId != matchId)
            {
                error = "wrong_match";
            }
            else if (request.Type == "restart")
            {
                if (state.Result != GameResult.Playing)
                {
                    Console.WriteLine($"[Room] Рестарт по запросу слота {player} (старый match={matchId})");
                    await StartMatchAsync();
                    return;
                }

                error = "still_playing";
            }
            else if (request.Turn != state.Turn)
            {
                error = "wrong_turn";
            }
            else if (!DirectionCodec.TryParse(request.Direction, out MoveDirection direction))
            {
                error = "invalid_direction";
            }
            else if (GameRules.TryApplyMove(state, player, direction, out GameState next, out error))
            {
                state = next;
            }

            Console.WriteLine(
                $"[Room] slot={player} match={matchId ?? "-"} reqTurn={request?.Turn?.ToString() ?? "-"} " +
                $"type={request?.Type ?? "-"} dir={request?.Direction ?? "-"} -> " +
                $"{(error == null ? $"OK (nextTurn={state.Turn}, result={state.Result})" : $"ERR {error}")}");

            if (error == null)
            {
                await BroadcastStateAsync();
            }
            else
            {
                await SendErrorAsync(socket, error);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task LeaveAsync(WebSocket socket)
    {
        await gate.WaitAsync();
        try
        {
            int slot = Array.IndexOf(players, socket);
            if (slot < 0)
            {
                return;
            }

            players[slot] = null;
            state = null;
            matchId = null;
            Console.WriteLine($"[Room] Слот {slot} освобождён, партия сброшена");

            WebSocket remaining = players[1 - slot];
            if (remaining != null)
            {
                await SendAsync(remaining, Message.OpponentLeft());
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task CloseSafeAsync(WebSocket socket, WebSocketCloseStatus status, string reason = "")
    {
        await gate.WaitAsync();
        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await socket.CloseOutputAsync(status, reason, timeout.Token);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or InvalidOperationException)
        {
            socket.Abort();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task StartMatchAsync()
    {
        matchId = Guid.NewGuid().ToString("N");
        state = GameRules.CreateMatch();
        Console.WriteLine($"[Room] Старт новой партии match={matchId}");
        await BroadcastStateAsync();
    }

    private async Task BroadcastStateAsync()
    {
        byte[] snapshot = Encoding.UTF8.GetBytes(Message.Snapshot(matchId, state).Encode());

        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] != null)
            {
                await SendAsync(players[i], snapshot);
            }
        }
    }

    private static Task SendErrorAsync(WebSocket socket, string code)
    {
        return SendAsync(socket, Message.Error(code));
    }

    private static Task SendAsync(WebSocket socket, Message message) =>
        SendAsync(socket, Encoding.UTF8.GetBytes(message.Encode()));

    private static async Task SendAsync(WebSocket socket, byte[] bytes)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, timeout.Token);
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException or InvalidOperationException)
        {
            socket.Abort();
        }
    }
}