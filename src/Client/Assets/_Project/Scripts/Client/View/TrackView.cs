using _Project.Scripts.Shared.Models;
using _Project.Scripts.Shared.Tracks;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TrackView : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float laneWidth = 1.65f;
    [SerializeField, Min(0.01f)] private float rowLength = 1.55f;
    [SerializeField] private float wallHeightOffset;
    [SerializeField, Min(0f)] private float overlapOffsetX = 0.38f;
    [SerializeField] private PlayerView playerOneView;
    [SerializeField] private PlayerView playerTwoView;
    [SerializeField] private GameObject playerOneMarker;
    [SerializeField] private GameObject playerTwoMarker;
    [SerializeField] private Transform[] wallObjects;

    private readonly TrackLayout sceneLayout = TrackFactory.CreateDefault();

    public bool TryBindTrack(TrackLayout track, bool placeWalls = true)
    {
        if (playerOneView == null || playerTwoView == null || playerOneMarker == null || playerTwoMarker == null)
        {
            Debug.LogError("Не назначены игроки или их маркеры.", this);
            return false;
        }

        if (track.Lanes != sceneLayout.Lanes
            || track.FinishRow != sceneLayout.FinishRow
            || track.Walls.Count != sceneLayout.Walls.Count
            || wallObjects == null
            || wallObjects.Length != track.Walls.Count
           )
        {
            return false;
        }

        for (int i = 0; i < wallObjects.Length; i++)
        {
            if (wallObjects[i] == null || !sceneLayout.HasWall(track.Walls[i]))
            {
                return false;
            }
        }

        if (!placeWalls)
        {
            return true;
        }

        for (int i = 0; i < wallObjects.Length; i++)
        {
            wallObjects[i].position = WorldPosition(track.Walls[i], track.Lanes) + transform.up * wallHeightOffset;
        }
        
        return true;
    }

    public void Render(GameState state, bool instant, bool showActiveMarker = true)
    {
        GridCell first = state.Runners[0];
        GridCell second = state.Runners[1];
        
        Vector3 one = WorldPosition(first, state.Track.Lanes);
        Vector3 two = WorldPosition(second, state.Track.Lanes);

        if (first.IsAt(second))
        {
            one -= transform.right * overlapOffsetX;
            two += transform.right * overlapOffsetX;
        }
        
        playerOneView.SetTarget(one, instant);
        playerTwoView.SetTarget(two, instant);
        bool playing = showActiveMarker && state.Result == GameResult.Playing;
        playerOneMarker.SetActive(playing && state.ActivePlayer == 0);
        playerTwoMarker.SetActive(playing && state.ActivePlayer == 1);
    }
    
    private Vector3 WorldPosition(GridCell cell, int lanes)
    {
        float centerLane = (lanes - 1) * 0.5f;
        return transform.TransformPoint((cell.Lane - centerLane) * laneWidth, 0f, cell.Row * rowLength);
    }
    
}
