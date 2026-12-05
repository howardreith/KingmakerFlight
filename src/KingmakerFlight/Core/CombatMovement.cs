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

    /// <summary>
    /// Vertical movement in turn-based combat (Sprint 02, charter M1; an experimental rule, not the final flight rules):
    /// each metre of altitude change, up or down, spends the same movement as a metre of ground movement. A change is
    /// allowed only on the unit's own turn and only when its remaining movement covers it; otherwise it is refused and
    /// nothing is spent. Movement is spent only for a change that was carried out.
    /// </summary>
    public static class CombatMovement
    {
        /// <summary>The movement, in seconds, an altitude change of this size costs at this speed.</summary>
        public static float CostSeconds(float metres, float speedMetresPerSecond) =>
            speedMetresPerSecond > 0f ? Math.Abs(metres) / speedMetresPerSecond : float.PositiveInfinity;

        /// <summary>Null when the change is affordable now; otherwise why it is refused.</summary>
        public static string Refusal(IMovementBudget budget, string unitId, float metres)
        {
            if (budget == null) return null;
            if (!budget.IsActing(unitId)) return "in turn-based combat, altitude changes only on this character's turn";
            float speed = budget.SpeedMetresPerSecond(unitId);
            float cost = CostSeconds(metres, speed);
            float remaining = budget.RemainingSeconds(unitId);
            if (cost <= remaining + 1e-4f) return null;
            return "not enough movement left: " + Feet(Math.Abs(metres)) + " ft of altitude needs " + Feet(cost * speed) + " ft, "
                + Feet(Math.Max(0f, remaining) * speed) + " ft left";
        }

        /// <summary>
        /// Carries out an altitude change under the budget: refused (nothing spent, nothing changed) when unaffordable;
        /// otherwise the change runs, and its movement is spent only if it succeeded (null refusal).
        /// </summary>
        public static string Apply(IMovementBudget budget, string unitId, float metres, Func<string> change)
        {
            string refusal = Refusal(budget, unitId, metres);
            if (refusal != null) return refusal;
            string result = change();
            if (result == null && budget != null && Math.Abs(metres) > 0f) budget.Spend(unitId, CostSeconds(metres, budget.SpeedMetresPerSecond(unitId)));
            return result;
        }

        private static string Feet(float metres) => (metres / 0.3048f).ToString("0.#");
    }
}
