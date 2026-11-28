using System;
using Newtonsoft.Json;

namespace _Project.Scripts.Shared.Models
{
    public sealed class GridCell
    {
        [JsonProperty("row", Required = Required.Always)]
        public int Row { get; }
        
        [JsonProperty("lane", Required = Required.Always)]
        public int Lane { get; }
        
        [JsonConstructor]
        public GridCell(int row, int lane)
        {
            Row = row;
            Lane = lane;
        }

        public bool IsAt(GridCell other)
        {
            return other != null && Row == other.Row && Lane == other.Lane;
        }
    }
}