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
        /// <summary>Travel (m) the refusal allows past the move action's remainder: rounding of the game's own path.</summary>
        public const float Tolerance = .05f;

        private const float MetresPerFoot = .3048f;

        /// <summary>Travel (m) left to the approach radius at which the target counts as reached (the engine's own rounding).</summary>
        public const float Reached = .01f;

        /// <summary>
        /// Null when the approach may run as the engine decides; otherwise why it is refused or stopped.
        /// <paramref name="travelNeeded"/> is the horizontal travel to the command's approach radius, <paramref name="moveActionLeft"/>
        /// the move action's own travel left (the travel past it would take the standard action), <paramref name="nextStepTravel"/>
        /// the travel the approach's next tick can make, <paramref name="standardHeld"/> whether the character still has its
        /// standard action and <paramref name="needsStandard"/> whether the order acts with it. Before it moves an approach is
        /// refused when it needs more than the remainder (with <see cref="Tolerance"/>); while it moves it is stopped as soon as
        /// the next tick could pass the remainder with the target not yet reached, so an estimate defeated by rounding or a bent
        /// path still keeps the standard action (Codex R1-F2: 0.100 m needed with 0.058 m left passed the tolerance).
        /// </summary>
        public static string Refusal(float travelNeeded, float moveActionLeft, float nextStepTravel, bool standardHeld, bool needsStandard)
        {
            if (!needsStandard || !standardHeld) return null;
            if (float.IsNaN(travelNeeded) || float.IsInfinity(travelNeeded) || float.IsNaN(moveActionLeft) || float.IsInfinity(moveActionLeft)) return null;
            float left = Math.Max(0f, moveActionLeft);
            if (travelNeeded > left + Tolerance)
                return "not enough movement left to reach range and still act (needs " + Feet(travelNeeded) + " ft, " + Feet(left)
                    + " ft left before the standard action)";
            float step = float.IsNaN(nextStepTravel) || nextStepTravel < 0f ? 0f : nextStepTravel;
            if (travelNeeded > Reached && left <= step)
                return "the move action ran out " + Feet(travelNeeded) + " ft short of range (going on would take the standard action)";
            return null;
        }

        private static string Feet(float metres) => (metres / MetresPerFoot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }
}
