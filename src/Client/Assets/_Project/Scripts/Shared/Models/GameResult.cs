using System;

namespace _Project.Scripts.Shared.Models
{
    public static class GameResult
    {
        public const string Playing = "playing";
        public const string Player1 = "player1";
        public const string Player2 = "player2";
        public const string Draw = "draw";

        public static bool IsKnown(string result) =>
            result is Playing or Player1 or Player2 or Draw;

        public static string Winner(int player) => player switch
        {
            0 => Player1,
            1 => Player2,
            _ => throw new ArgumentOutOfRangeException(nameof(player))
        };
    }
}