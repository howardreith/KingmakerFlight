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
    /// the displayed remaining distance (ActionsState.UpdateMoveDistance). Only the unit whose turn it is can act.
    /// </summary>
    internal sealed class TurnBudget : IMovementBudget
    {
        /// <summary>The budget when native turn-based combat is running, otherwise null (no budget applies).</summary>
        public static IMovementBudget Current() => CombatController.IsInTurnBasedCombat() ? new TurnBudget() : null;

        public bool IsActing(string unitId) => Acting(unitId) != null;

        public float RemainingSeconds(string unitId) => Acting(unitId)?.GetRemainingTime() ?? 0f;

        public float SpeedMetresPerSecond(string unitId) => Acting(unitId)?.Unit.CurrentSpeedMps ?? 0f;

        public void Spend(string unitId, float seconds)
        {
            TurnController turn = Acting(unitId);
            if (turn == null || !(seconds > 0f)) return;
            turn.Unit.CombatState.Cooldown.MoveAction += seconds;
            turn.ActionsStates.UpdateMoveDistance();
        }

        private static TurnController Acting(string unitId)
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            return unit != null && string.Equals(unit.UniqueId, unitId, StringComparison.Ordinal)
                && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting) ? turn : null;
        }
    }
}
