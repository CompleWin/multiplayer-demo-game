using System;
using _Project.Scripts.Shared.Models;
using Newtonsoft.Json;

namespace _Project.Scripts.Shared.Protocol
{
    public sealed class Message
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            DateParseHandling = DateParseHandling.None,
            MaxDepth = 16,
            CheckAdditionalContent = true
        };
        
        [JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        [JsonProperty("matchId")]
        public string MatchId { get; private set; }

        [JsonProperty("playerIndex")]
        public int? PlayerIndex { get; private set; }

        [JsonProperty("turn")]
        public int? Turn { get; private set; }

        [JsonProperty("direction")]
        public string Direction { get; private set; }

        [JsonProperty("tag")]
        public string Tag { get; private set; }

        [JsonProperty("code")]
        public string Code { get; private set; }

        [JsonProperty("state")]
        public GameState State { get; private set; }
        
        [JsonConstructor]
        private Message(string type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new JsonSerializationException("Не задан тип сообщения.");
            }

            Type = type;
        }

        public static Message Move(string matchId, int turn, MoveDirection direction) =>
            new Message("move") { MatchId = matchId, Turn = turn, Direction = DirectionCodec.ToWire(direction) };

        public static Message Restart(string matchId) => new Message("restart") { MatchId = matchId };
        public static Message Probe(string tag) => new Message("probe") { Tag = tag };
        public static Message ProbeOk(string tag) => new Message("probe_ok") { Tag = tag };
        public static Message Welcome(int player) => new Message("welcome") { PlayerIndex = player };
        public static Message Waiting() => new Message("waiting");
        public static Message OpponentLeft() => new Message("opponent_left");
        public static Message Error(string code) => new Message("error") { Code = code };

        public static Message Snapshot(string matchId, GameState state) =>
            new Message("state") { MatchId = matchId, State = state };

        public string Encode() => JsonConvert.SerializeObject(this, Settings);

        public static Message Decode(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<Message>(json, Settings)
                       ?? throw new JsonSerializationException("Получено пустое сообщение.");
            }
            catch (ArgumentException ex)
            {
                throw new JsonSerializationException("Повреждены данные сообщения.", ex);
            }
        }
    }
}