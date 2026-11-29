using System;
using System.Text;
using System.Threading.Tasks;
using _Project.Scripts.Shared.Protocol;
using NativeWebSocket;
using Newtonsoft.Json;
using UnityEngine;

[DisallowMultipleComponent]
public class NetworkClient : MonoBehaviour
{
    [SerializeField] private string serverUrl = "ws://127.0.0.1:5000/ws";
    [SerializeField] private bool logByteSizes = true;
    
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    private WebSocket socket;
    
    public event Action Connected;
    public event Action<Message> MessageReceived;
    public event Action<string> ConnectionLost;
    public event Action TrafficUpdated;
    
    public TrafficStats Traffic { get; private set; } = new TrafficStats();
    public bool IsConnected => socket != null && socket.State == WebSocketState.Open;

    public async Task ConnectAsync()
    {
        Disconnect();
        Traffic = new TrafficStats();
        WebSocket connection = null;
        try
        {
            connection = new WebSocket(serverUrl);
            socket = connection;
            connection.OnOpen += () =>
            {
                if (connection == socket)
                {
                    Connected?.Invoke();
                }
            };
            
            connection.OnMessage += bytes => Receive(connection, bytes);
            connection.OnError += reason => Fail(connection, reason);
            connection.OnClose += code => Fail(connection, $"Закрыто соединение ({code}).");
            
            await connection.Connect();
        }
        catch (Exception ex)
        {
            Fail(connection, ex.Message);
        }
    }

    public async Task SendAsync(Message message)
    {
        WebSocket connection = socket;
        if (!IsConnected)
        {
            Fail(connection, "Нет открытого соединения.");
            return;
        }

        string json;
        try
        {
            json = message.Encode();
            await connection.SendText(json);
        }
        catch (Exception ex)
        {
            Fail(connection, ex.Message);
            return;
        }

        if (connection != socket)
        {
            return;
        }
        
        int size = Utf8.GetByteCount(json);
        Traffic.RecordSent(message.Type, size);
        LogTraffic("SEND", message, size);
        TrafficUpdated?.Invoke();
    }
    
    public void Disconnect()
    {
        WebSocket conection = socket;
        socket = null;
        if (conection != null)
        {
            _ = CloseAsync(conection);
        }
    }

    private static async Task CloseAsync(WebSocket conection)
    {
        try
        {
            if (conection.State == WebSocketState.Open)
            {
                Task closing = conection.Close();
                if (await Task.WhenAny(closing, Task.Delay(2000)) != closing)
                {
                    conection.CancelConnection();
                }
                await closing;
            }
            else
            {
                conection.CancelConnection();
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Не удалось закрыть соединение. {ex.Message}");
        }
    }

    private void Fail(WebSocket conection, string reason)
    {
        if (conection != socket)
        {
            return;
        }
        
        Disconnect();
        ConnectionLost?.Invoke(reason);
    }

    private void Receive(WebSocket conection, byte[] bytes)
    {
        if (conection != socket)
        {
            return;
        }

        Message message;
        try
        {
            message = Message.Decode(Utf8.GetString(bytes));
        }
        catch (Exception ex) when (ex is JsonException || ex is DecoderExceptionFallback)
        {
            Fail(conection, $"Неккоректный ответ сервера. {ex.Message}");
            return;
        }
        
        Traffic.RecordReceived(message.Type, bytes.Length);
        MessageReceived?.Invoke(message);
        LogTraffic("RECV", message, bytes.Length);
        if (conection == socket)
        {
            TrafficUpdated?.Invoke();
        }
    }

    private void LogTraffic(string operation, Message message, int bytes)
    {
        if (logByteSizes)
        {
            Debug.Log(
                $"[Traffic] {operation} type={message.Type}, UTF-8={bytes} байт, " +
                $"match={message.MatchId}, turn={message.Turn ?? message.State?.Turn}, " +
                $"dir={message.Direction}"
                );
        }
    }

    private void OnDisable()
    {
        Disconnect();
    }
}
