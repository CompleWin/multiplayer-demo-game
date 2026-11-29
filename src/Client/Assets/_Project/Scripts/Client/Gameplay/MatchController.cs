using UnityEngine;
using _Project.Scripts.Shared.Models;
using _Project.Scripts.Shared.Protocol;
using _Project.Scripts.Shared.Rules;

[DisallowMultipleComponent]
public sealed class MatchController : MonoBehaviour
{
    private enum Mode { Menu, Local, Online }

    [SerializeField] private PlayerInput runnerInput;
    [SerializeField] private TrackView trackView;
    [SerializeField] private MatchHud hud;
    [SerializeField] private NetworkClient networkClient;
    [SerializeField] private NetworkMetrics networkMetrics;

    private const double ResponseTimeoutSeconds = 10;
    private Mode mode;
    private GameState state;
    private int? player;
    private string matchId;
    private double? deadline;

    private bool subscribed;

    private void OnEnable()
    {
        if (runnerInput == null || trackView == null || hud == null || !hud.IsConfigured
            || networkClient == null || networkMetrics == null)
        {
            Debug.LogError("Не назначены ссылки на MatchController или MatchHud.", this);
            enabled = false;
            return;
        }

        subscribed = true;
        runnerInput.MoveRequested += RequestMove;
        networkClient.Connected += RefreshMetrics;
        networkClient.MessageReceived += HandleMessage;
        networkClient.ConnectionLost += HandleDisconnect;
        networkClient.TrafficUpdated += RefreshMetrics;
        networkMetrics.MetricsUpdated += RefreshMetrics;
        BackToMenu();
    }

    private void OnDisable()
    {
        if (!subscribed)
        {
            return;
        }

        subscribed = false;
        runnerInput.MoveRequested -= RequestMove;
        networkClient.Connected -= RefreshMetrics;
        networkClient.MessageReceived -= HandleMessage;
        networkClient.ConnectionLost -= HandleDisconnect;
        networkClient.TrafficUpdated -= RefreshMetrics;
        networkMetrics.MetricsUpdated -= RefreshMetrics;
        ResetSession();
    }

    private void Update()
    {
        if (deadline.HasValue && Time.realtimeSinceStartupAsDouble >= deadline.Value)
        {
            ShowMenu("Сервер не ответил вовремя. Подключись снова.");
        }
    }

    public void BackToMenu()
    {
        if (subscribed)
        {
            ShowMenu("Выбери режим игры");
        }
    }

    private void ShowMenu(string status)
    {
        ResetSession();
        hud.ShowMenu(ShowPreview() ? status : "Не назначены ссылки на игроков и препятствия.");
    }

    private void ResetSession()
    {
        mode = Mode.Menu;
        state = null;
        player = null;
        matchId = null;
        deadline = null;
        networkClient.Disconnect();
        networkMetrics.ResetMetrics();
    }

    private bool ShowPreview()
    {
        GameState preview = GameRules.CreateMatch();
        if (!trackView.TryBindTrack(preview.Track))
        {
            return false;
        }

        trackView.Render(preview, instant: true, showActiveMarker: false);
        return true;
    }

    public void StartLocal()
    {
        if (!subscribed)
        {
            return;
        }

        ResetSession();
        mode = Mode.Local;
        ApplyState(GameRules.CreateMatch(), newMatch: true);
    }

    public void StartOnline()
    {
        if (!subscribed)
        {
            return;
        }

        ResetSession();
        mode = Mode.Online;
        deadline = Time.realtimeSinceStartupAsDouble + ResponseTimeoutSeconds;
        hud.ShowWaiting("Подключение к серверу...");
        _ = networkClient.ConnectAsync();
        RefreshMetrics();
    }

    public void Restart()
    {
        if (state == null || state.Result == GameResult.Playing || deadline.HasValue)
        {
            return;
        }

        if (mode == Mode.Local)
        {
            StartLocal();
        }
        else if (mode == Mode.Online)
        {
            SendCommand(Message.Restart(matchId));
        }
    }

    public void MoveLeft() => RequestMove(MoveDirection.Left);
    public void MoveForward() => RequestMove(MoveDirection.Forward);
    public void MoveRight() => RequestMove(MoveDirection.Right);

    private void RequestMove(MoveDirection direction)
    {
        if (state == null || state.Result != GameResult.Playing || deadline.HasValue)
        {
            return;
        }

        if (mode == Mode.Local)
        {
            if (GameRules.TryApplyMove(state, state.ActivePlayer, direction, out var next, out var error))
            {
                ApplyState(next, newMatch: false);
            }
            else
            {
                hud.ShowMatch(state, player, false, error);
            }
        }
        else if (mode == Mode.Online && state.ActivePlayer == player)
        {
            SendCommand(Message.Move(matchId, state.Turn, direction));
        }
    }

    private void SendCommand(Message command)
    {
        deadline = Time.realtimeSinceStartupAsDouble + ResponseTimeoutSeconds;
        hud.ShowMatch(state, player, pending: true);
        _ = networkClient.SendAsync(command);
    }

    private void HandleMessage(Message message)
    {
        if (mode != Mode.Online)
        {
            return;
        }

        switch (message.Type)
        {
            case "welcome" when message.PlayerIndex is 0 or 1:
                player = message.PlayerIndex;
                break;
            case "waiting":
            case "opponent_left":
                state = null;
                matchId = null;
                deadline = null;
                if (!ShowPreview())
                {
                    ShowMenu("Не назначены ссылки на игроков и препятствия.");
                    return;
                }
                hud.ShowWaiting(message.Type == "waiting"
                    ? "Ожидание второго игрока..." : "Соперник вышел. Ожидание нового игрока...");
                break;
            case "state" when player.HasValue && message.State != null
                && !string.IsNullOrWhiteSpace(message.MatchId):
                bool newMatch = message.MatchId != matchId;
                if (!newMatch && state != null && message.State.Turn <= state.Turn)
                    return;

                matchId = message.MatchId;
                ApplyState(message.State, newMatch);
                break;
            case "error" when message.Code == "room_full":
                ShowMenu("Комната уже занята двумя игроками.");
                break;
            case "error" when state != null:
                deadline = null;
                hud.ShowMatch(state, player, false, message.Code);
                break;
            case "probe_ok":
                break;
            default:
                ShowMenu("Получен некорректный ответ сервера.");
                break;
        }
    }

    private void ApplyState(GameState next, bool newMatch)
    {
        if (!trackView.TryBindTrack(next.Track, placeWalls: newMatch))
        {
            ShowMenu("Трасса не соответствует сцене.");
            return;
        }

        deadline = null;
        state = next;
        trackView.Render(state, instant: newMatch);
        hud.ShowMatch(state, player, pending: false);
    }

    private void HandleDisconnect(string reason)
    {
        Debug.LogWarning($"[Client] {reason}");
        ShowMenu("Сервер недоступен или связь прервалась.");
    }

    private void RefreshMetrics()
    {
        if (mode == Mode.Online)
        {
            hud.ShowMetrics(networkClient.Traffic, networkClient.IsConnected, networkMetrics.IsMeasuring,
                networkMetrics.LastRttMs, networkMetrics.MedianRttMs);
        }
    }
}
