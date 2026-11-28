using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace _Project.Scripts.Shared.Models
{
    public sealed class TrackLayout
    {
        [JsonProperty("lanes", Required = Required.Always)]
        public int Lanes { get; }
        
        [JsonProperty("finishRow", Required = Required.Always)]
        public int FinishRow { get; }
        
        [JsonProperty("starts", Required = Required.Always)]
        public IReadOnlyList<GridCell> Starts { get; }
        
        [JsonProperty("walls", Required = Required.Always)]
        public IReadOnlyList<GridCell> Walls { get; }

        [JsonConstructor]
        public TrackLayout(int lanes, int finishRow, GridCell[] walls, GridCell[] starts)
        {
            if (lanes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lanes));
            }

            if (finishRow <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(finishRow));
            }

            if (walls == null)
            {
                throw new ArgumentNullException(nameof(walls));
            }
            
            Lanes = lanes;
            FinishRow = finishRow;

            if (starts is not { Length: 2 })
            {
                throw new ArgumentException("Должно быть две стартовые клетки.", nameof(starts));
            }

            foreach (var start in starts)
            {
                if (start is null || start.Row != 0 || !ContainsLane(start.Lane))
                {
                    throw new ArgumentException("Некорректная стартовая клетка.", nameof(starts));
                }
            }

            if (starts[0].IsAt(starts[1]))
            {
                throw new ArgumentException("Стартовые клетки совпадают.", nameof(starts));
            }

            Starts = Array.AsReadOnly((GridCell[])starts.Clone());
            
            var occupied = new HashSet<(int row, int lane)>();
            foreach (var wall in walls)
            {
                if (wall is null || wall.Row <= 0 || wall.Row >= FinishRow || !ContainsLane(wall.Lane))
                {
                    throw new ArgumentException("Стена вне игровой части трассы.", nameof(walls));
                }

                if (!occupied.Add((wall.Row, wall.Lane)))
                {
                    throw new ArgumentException("Две стены в одной клетке.",  nameof(walls));
                }
            }
            
            Walls = Array.AsReadOnly((GridCell[])walls.Clone());

        }
        
        public bool ContainsLane(int lane) => lane >= 0 && lane < Lanes;

        public bool HasWall(GridCell cell)
        {
            foreach (var wall in Walls)
            {
                if (wall.IsAt(cell))
                {
                    return true;
                }
            }
            return false;
        }
    }
}