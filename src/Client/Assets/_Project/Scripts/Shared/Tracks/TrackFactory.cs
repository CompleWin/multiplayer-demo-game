using _Project.Scripts.Shared.Models;

namespace _Project.Scripts.Shared.Tracks
{
    public static class TrackFactory
    {
        public static TrackLayout CreateDefault()
        {
            return new TrackLayout(
                lanes: 5,
                finishRow: 8,
                starts: new []
                {
                    new GridCell(0, 1),
                    new GridCell(0, 3)
                },
                walls: new[]
                {
                    new GridCell(3, 1),
                    new GridCell(5, 2),
                    new GridCell(7, 2),
                }
            );
        }
    }
}