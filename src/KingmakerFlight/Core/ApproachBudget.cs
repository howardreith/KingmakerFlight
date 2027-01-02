using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 19 (A2, the spent cast): a flyer's attack or ability that has to approach its target on a turn whose move action
    /// is spent. The engine lets the approach take the standard action's movement (its two-move rule), then has no action
    /// left to act with: the character travels to the edge of reach and nothing happens, the standard action gone (run
    /// 20261229T044955Z: the walker with Flight disabled travelled 1.63 m, the flyer 1.51 m, no cast, and the in-range
    /// target that followed got nothing). For a character Flight holds airborne, a player's own order that needs more travel
    /// than its move action has left is refused before it moves, with the reason; the standard action stays for another
    /// target. An approach the move action affords, an order with no approach, and every grounded character's order run as
    /// the engine decides.
    /// </summary>
    public static class ApproachBudget
    {
        /// <summary>Float noise (m) between the straight travel and the remainder that is not a shortfall.</summary>
        public const float Noise = .005f;

        private const float MetresPerFoot = .3048f;

        /// <summary>
        /// Null when the approach may run as the engine decides; otherwise why it is refused. <paramref name="travelNeeded"/> is
        /// the horizontal travel to the command's approach radius, <paramref name="moveActionLeft"/> the move action's own travel
        /// left (the travel past it would take the standard action), <paramref name="standardHeld"/> whether the character still
        /// has its standard action and <paramref name="needsStandard"/> whether the order acts with it. Measured before the
        /// approach moves and again on every tick: an approach that needs more than the remainder is refused before any debit,
        /// and one whose path proves longer than the straight line is stopped once the remainder no longer covers what is left
        /// (Codex R1-F2: no tolerance lets an unaffordable start through; R2-F1: an affordable final step is never stopped).
        /// </summary>
        public static string Refusal(float travelNeeded, float moveActionLeft, bool standardHeld, bool needsStandard)
        {
            if (!needsStandard || !standardHeld) return null;
            if (float.IsNaN(travelNeeded) || float.IsInfinity(travelNeeded) || float.IsNaN(moveActionLeft) || float.IsInfinity(moveActionLeft)) return null;
            float left = Math.Max(0f, moveActionLeft);
            if (!(travelNeeded > left + Noise)) return null;
            return "not enough movement left to reach range and still act (needs " + Feet(travelNeeded) + " ft, " + Feet(left)
                + " ft left before the standard action)";
        }

        private static string Feet(float metres) => (metres / MetresPerFoot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }
}
