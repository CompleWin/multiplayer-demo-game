using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace _Project.Scripts.Shared.Models
{
    public class GameState
    {
        [JsonProperty("track", Required = Required.Always)]
        public TrackLayout Track { get; }
        
        [JsonProperty("runners", Required = Required.Always)]
        public IReadOnlyList<GridCell> Runners { get; }
        
        [JsonProperty("activePlayer", Required = Required.Always)]
        public int ActivePlayer { get; }
        
        [JsonProperty("turn", Required = Required.Always)]
        public int Turn { get; }
        
        [JsonProperty("result", Required = Required.Always)]
        public string Result { get; }

        [JsonConstructor]
        public GameState(
            TrackLayout track,
            GridCell[] runners, 
            int activePlayer,
            int turn,
            string result
            )
        {
            Track = track ?? throw new ArgumentNullException(nameof(track));

            if (runners is not { Length: 2 })
            {
                throw new ArgumentException($"{nameof(runners)} должно быть два игрока.");
            }

            if (activePlayer != 0 && activePlayer != 1)
            {
                throw new ArgumentOutOfRangeException(nameof(activePlayer));
            }

            if (turn < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(turn));
            }

            if (!GameResult.IsKnown(result))
            {
                throw new ArgumentException("Неизвестный результат.", nameof(result));
            }

            for (int i = 0; i < runners.Length; i++)
            {
                GridCell runnerCell = runners[i];
                
                if (runnerCell == null || runnerCell.Row < 0 || runnerCell.Row > track.FinishRow || runnerCell.Lane < -1 ||
                    runnerCell.Lane > track.Lanes)
                {
                    throw new ArgumentException("Некорректная позиция.", nameof(runners));
                }
                
                bool eliminated = !track.ContainsLane(runnerCell.Lane) || track.HasWall(runnerCell);
                if (eliminated && result != GameResult.Winner(1 - i))
                {
                    throw new ArgumentException("Позиция не соответствует результату.", nameof(result));
                }
            }
            
            bool firstFinished = runners[0].Row == track.FinishRow && track.ContainsLane(runners[0].Lane);
            bool secondFinished = runners[1].Row == track.FinishRow && track.ContainsLane(runners[1].Lane);

            if ((result == GameResult.Draw) != (firstFinished && secondFinished))
            {
                throw new ArgumentException("Для ничьи нужны два игрока на финише.", nameof(result));
            }

            if (result == GameResult.Playing && runners[activePlayer].Row == track.FinishRow)
            {
                throw new ArgumentException("Игрок на финише не может ходить.", nameof(activePlayer));
            }
            
            Runners = Array.AsReadOnly((GridCell[])runners.Clone());
            ActivePlayer = activePlayer;
            Turn = turn;
            Result = result;
        }
    }
}