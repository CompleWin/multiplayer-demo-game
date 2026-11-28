using System;
using _Project.Scripts.Shared.Models;

namespace _Project.Scripts.Shared.Protocol
{
    public static class DirectionCodec
    {
        public static string ToWire(MoveDirection direction) => direction switch
        {
            MoveDirection.Left => "left",
            MoveDirection.Forward => "forward",
            MoveDirection.Right => "right",
            _ => throw new ArgumentOutOfRangeException(nameof(direction))
        };
        
        public static bool TryParse(string value, out MoveDirection direction)
        {
            switch (value)
            {
                case "left": direction = MoveDirection.Left; return true;
                case "forward": direction = MoveDirection.Forward; return true;
                case "right": direction = MoveDirection.Right; return true;
                default: direction = default; return false;
            }
        }
    }
}