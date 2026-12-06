using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A unit's movement budget in the supported combat mode (native turn-based), as the native layer reads it. The engine
    /// budgets turn-based movement in seconds (a move action is 3 s; a standard action spent on movement another 3 s), so
    /// the budget answers in seconds and converts with the unit's own speed.
    /// </summary>
    public interface IMovementBudget
    {
        /// <summary>Whether the unit is the one acting now (its own turn).</summary>
        bool IsActing(string unitId);

        /// <summary>The unit's movement left this turn, in seconds (0 when it is not acting).</summary>
        float RemainingSeconds(string unitId);

        /// <summary>The unit's movement speed in metres per second.</summary>
        float SpeedMetresPerSecond(string unitId);

        /// <summary>Spends movement from the unit's turn, exactly as the engine's own movement does.</summary>
        void Spend(string unitId, float seconds);
    }

    /// <summary>The combat situation a discretionary altitude change happens in, read from one native signal.</summary>
    public enum CombatMode
    {
        /// <summary>The party is not in combat: altitude changes are free.</summary>
        OutOfCombat,

        /// <summary>Real-time combat: outside this build's support, so discretionary flight is refused.</summary>
        RealTime,

        /// <summary>The game's native turn-based combat: each change needs this unit's live, payable turn.</summary>
        TurnBased,
    }

    /// <summary>
    /// Vertical movement in combat (Sprint 02, charter M1; an experimental rule, not the final flight rules), applied the
    /// same way to the player's keys and to the public takeoff and altitude calls.
    /// <list type="bullet">
    /// <item>Out of combat, a change is free.</item>
    /// <item>In real-time combat, discretionary flight is refused.</item>
    /// <item>In turn-based combat, a change needs this unit's own live turn and remaining movement that covers it. Each
    /// metre up or down spends a metre of movement. Movement is spent only for a change that was carried out; a refusal
    /// spends and changes nothing.</item>
    /// </list>
    /// Emergency release (the automatic landings and the API's release path) never goes through here and stays free.
    /// </summary>
    public static class CombatMovement
    {
        /// <summary>The movement, in seconds, an altitude change of this size costs at this speed.</summary>
        public static float CostSeconds(float metres, float speedMetresPerSecond) =>
            speedMetresPerSecond > 0f ? Math.Abs(metres) / speedMetresPerSecond : float.PositiveInfinity;

        /// <summary>Null when the change is allowed now; otherwise why it is refused.</summary>
        public static string Refusal(CombatMode mode, IMovementBudget budget, string unitId, float metres)
        {
            if (mode == CombatMode.OutOfCombat) return null;
            if (mode == CombatMode.RealTime) return "flight in combat needs the game's turn-based mode in this build";
            if (budget == null || !budget.IsActing(unitId)) return "in turn-based combat, altitude changes only on this character's own turn";
            float speed = budget.SpeedMetresPerSecond(unitId);
            float cost = CostSeconds(metres, speed);
            float remaining = budget.RemainingSeconds(unitId);
            if (cost <= remaining + 1e-4f) return null;
            return "not enough movement left: " + Feet(Math.Abs(metres)) + " ft of altitude needs " + Feet(Math.Abs(metres)) + " ft of movement, "
                + Feet(Math.Max(0f, remaining) * speed) + " ft left";
        }

        /// <summary>
        /// Carries out an altitude change under the rule above. <paramref name="spent"/> is the movement charged, in seconds:
        /// non-zero only for a change carried out in turn-based combat.
        /// </summary>
        public static string Apply(CombatMode mode, IMovementBudget budget, string unitId, float metres, Func<string> change, out float spent)
        {
            spent = 0f;
            string refusal = Refusal(mode, budget, unitId, metres);
            if (refusal != null) return refusal;
            string result = change();
            if (result == null && mode == CombatMode.TurnBased && Math.Abs(metres) > 0f)
            {
                spent = CostSeconds(metres, budget.SpeedMetresPerSecond(unitId));
                budget.Spend(unitId, spent);
            }

            return result;
        }

        private static string Feet(float metres) => (metres / 0.3048f).ToString("0.#");
    }
}
