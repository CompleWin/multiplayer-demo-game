using UnityEngine;
using UnityEngine.UI;
using _Project.Scripts.Shared.Models;

[DisallowMultipleComponent]
public sealed class MatchHud : MonoBehaviour
{
    [SerializeField] private Text statusText;
    [SerializeField] private GameObject metricsPanel;
    [SerializeField] private Text metricsText;
    [SerializeField] private Button rttButton;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject movePanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject backButton;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button forwardButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button restartButton;

    public bool IsConfigured =>
        statusText != null && metricsPanel != null && metricsText != null && rttButton != null
        && menuPanel != null && movePanel != null && resultPanel != null && backButton != null
        && leftButton != null && forwardButton != null && rightButton != null && restartButton != null;

    public void ShowMenu(string status) => Show(menuPanel, status, online: false);
    public void ShowWaiting(string status) => Show(null, status, online: true);

    public void ShowMatch(GameState state, int? player, bool pending, string error = null)
    {
        bool online = player.HasValue;
        string prefix = error == null ? "" : ErrorText(error) + " ";
        if (state.Result != GameResult.Playing)
        {
            restartButton.interactable = !pending;
            string result = pending ? "Запрос новой партии..." : ResultText(state.Result, player);
            Show(resultPanel, prefix + result, online);
            return;
        }

        bool canMove = !pending && (!online || state.ActivePlayer == player);
        leftButton.interactable = canMove;
        forwardButton.interactable = canMove;
        rightButton.interactable = canMove;
        string status = $"Ход игрока {state.ActivePlayer + 1} [ход №{state.Turn}]";
        if (online)
        {
            string turn = canMove ? "Твой ход" : "Ход соперника";
            status = $"Ты игрок {player.Value + 1}. {turn} [ход №{state.Turn}]";
        }

        Show(movePanel, pending ? "Ждём ответ сервера..." : prefix + status, online);
    }

    private void Show(GameObject panel, string status, bool online)
    {
        menuPanel.SetActive(panel == menuPanel);
        movePanel.SetActive(panel == movePanel);
        resultPanel.SetActive(panel == resultPanel);
        backButton.SetActive(panel != menuPanel);
        metricsPanel.SetActive(online);
        statusText.text = status;
    }

    public void ShowMetrics(TrafficStats traffic, bool connected, bool measuring,
        double? last, double? median)
    {
        rttButton.interactable = connected && !measuring;
        string rtt = "RTT: -";
        if (measuring)
        {
            rtt = last.HasValue ? $"RTT: замер... ({last:F2} мс)" : "RTT: замер...";
        }
        else if (median.HasValue)
        {
            rtt = $"RTT мед: {median:F2} мс (посл: {last:F2} мс)";
        }

        metricsText.text = $"{rtt}  |  move: {traffic.LastMoveBytes} Б  |  state: {traffic.LastStateBytes} Б" +
            $"  |  Трафик: ↑{traffic.TotalSentBytes} Б  ↓{traffic.TotalReceivedBytes} Б";
    }

    private static string ResultText(string result, int? player)
    {
        if (result == GameResult.Draw)
        {
            return "Ничья";
        }

        int winner = result == GameResult.Player1 ? 0 : 1;
        if (!player.HasValue)
        {
            return $"Победил игрок {winner + 1}";
        }

        return winner == player.Value ? "Победа!" : "Поражение";
    }

    private static string ErrorText(string code) => code switch
    {
        "out_of_bounds" => "Край трассы. Выбери другую полосу.",
        "wrong_player" => "Сейчас ход соперника.",
        "wrong_turn" => "Устаревший номер хода.",
        "wrong_match" => "Партия уже обновилась.",
        "still_playing" => "Партия ещё продолжается.",
        "game_over" => "Партия уже завершена.",
        _ => $"Команда отклонена ({code})."
    };
}



