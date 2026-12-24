using System;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using TurnBased.Controllers;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The native turn-based movement budget (see <see cref="IMovementBudget"/>). The current turn's
    /// TurnController.GetRemainingTime() is the unit's movement left in seconds; spending adds to the unit's
    /// CombatState.Cooldown.MoveAction, exactly as the engine's own movement does (TurnController.TickMovement), and refreshes
    /// the displayed remaining distance (ActionsState.UpdateMoveDistance). Only the unit whose turn it is can act, and a turn is
    /// identified by its TurnController instance, so a delayed landing charge is never spent from a later turn.
    /// </summary>
    internal sealed class TurnBudget : IMovementBudget
    {
        public bool IsActing(string unitId) => Acting(unitId) != null;

        public float RemainingSeconds(string unitId) => Acting(unitId)?.GetRemainingTime() ?? 0f;

        // The flight's own speed: the Fly spell's, also for its takeoff from the ground (Codex R1-F1); otherwise the unit's.
        public float SpeedMetresPerSecond(string unitId) { var turn = Acting(unitId); return turn == null ? 0f : FlightApi.FlightSpeedMps(turn.Unit); }

        public void Spend(string unitId, float seconds)
        {
            TurnController turn = Acting(unitId);
            if (turn == null || !(seconds > 0f)) return;
            turn.Unit.CombatState.Cooldown.MoveAction += seconds;
            turn.ActionsStates.UpdateMoveDistance();
            SpentSecondsTotal += seconds;
        }

        /// <summary>Every second of turn movement Flight itself has debited since load (the lab: nothing is spent silently).</summary>
        internal static float SpentSecondsTotal { get; private set; }

        /// <summary>The live TurnController itself: CombatController.StartTurn constructs a new one for every turn.</summary>
        public object TurnIdentity(string unitId) => Acting(unitId);

        private static TurnController Acting(string unitId)
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            return unit != null && string.Equals(unit.UniqueId, unitId, StringComparison.Ordinal)
                && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting) ? turn : null;
        }
    }
}
