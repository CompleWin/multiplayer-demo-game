using System;
using _Project.Scripts.Shared.Models;
using _Project.Scripts.Shared.Tracks;

namespace _Project.Scripts.Shared.Rules
{
    public static class GameRules
    {
        public static GameState CreateMatch(TrackLayout track = null)
        {
            track ??= TrackFactory.CreateDefault();

            return new GameState(
                track,
                runners: new[] { track.Starts[0], track.Starts[1] },
                activePlayer: 0,
                turn: 1,
                result: GameResult.Playing
            );
        }

        public static bool TryApplyMove(
            GameState state, 
            int player,
            MoveDirection direction, 
            out GameState next,
            out string error
            )
        {
            next = state;
            error = ValidateMove(state, player, direction, out int shift);
            if (error != null)
            {
                return false;
            }

            int other = 1 - player;
            TrackLayout track = state.Track;
            GridCell start = state.Runners[player];
            var runner = new GridCell(start.Row + 1, start.Lane + shift);
            GridCell opponent = state.Runners[other];
            bool finalReply = opponent.Row == track.FinishRow;

            if (runner.IsAt(opponent))
            {
                opponent = shift == 0
                    ? new GridCell(Math.Min(opponent.Row + 1, track.FinishRow), opponent.Lane)
                    : new GridCell(opponent.Row, opponent.Lane + shift);
            }

            var positions = new GridCell[2];
            positions[player] = runner;
            positions[other] = opponent;
            string result = ResolveResult(track, player, runner, opponent, finalReply);
            int active = result == GameResult.Playing && opponent.Row != track.FinishRow ? other : player;
            next = new GameState(track, positions, active, state.Turn + 1, result);
            return true;
        }

        private static string ValidateMove(
            GameState state, 
            int player, 
            MoveDirection direction, 
            out int shift)
        {
            shift = 0;
            if (state == null)
            {
                return "invalid_state";
            }

            if (state.Result != GameResult.Playing)
            {
                return "game_over";
            }

            if (state.ActivePlayer != player)
            {
                return "wrong_player";
            }

            switch (direction)
            {
                case MoveDirection.Left: shift = -1; break;
                case MoveDirection.Right: shift = 1; break;
                case MoveDirection.Forward: break;
                default: return "invalid_direction";
            }
            
            int lane = state.Runners[player].Lane + shift;
            return state.Track.ContainsLane(lane) ? null : "out_of_bounds";
        }

        private static string ResolveResult(
            TrackLayout track,
            int player,
            GridCell runner,
            GridCell opponent,
            bool finalReply
        )
        {
            if (track.HasWall(runner))
            {
                return GameResult.Winner(1 - player);
            }
            if (!track.ContainsLane(opponent.Lane) || track.HasWall(opponent))
            {
                return GameResult.Winner(player);
            }
            if (runner.Row == track.FinishRow && opponent.Row == track.FinishRow)
            {
                return GameResult.Draw;
            }
            if (finalReply)
            {
                return GameResult.Winner(1 - player);
            }

            return GameResult.Playing;
        }
    }
}