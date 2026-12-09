using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// The mouse gesture's height rule (Sprint 05): while the modifier is held, vertical pointer motion from where it went
    /// down changes the target height in whole-metre steps from the flyer's height, after a small dead zone, within the
    /// altitude limits. Up raises, down lowers. Ground level is not a target: landing stays the explicit Land command.
    /// </summary>
    public static class AimGesture
    {
        /// <summary>Pixels of vertical motion ignored before the first step.</summary>
        public const float DeadZonePixels = 12f;

        /// <summary>Pixels of vertical motion per metre of height after the dead zone.</summary>
        public const float PixelsPerMetre = 40f;

        /// <summary>The one-line hint shown while aiming.</summary>
        public const string Hint = "Hold Shift and move the mouse to set height (push against the screen's top or bottom edge to keep going) · Click to fly · Release Shift or press Esc to cancel";

        /// <summary>A pointer this close (pixels) to the screen's top or bottom edge is pushed against it.</summary>
        public const float EdgePixels = 3f;

        /// <summary>While the pointer is pushed against an edge, the motion keeps accumulating at this rate (two metres of height a second).</summary>
        public const float EdgePixelsPerSecond = 80f;

        /// <summary>The motion (pixels) that reaches <paramref name="steps"/> whole-metre steps, plus a pixel.</summary>
        private static float Reach(int steps) => steps <= 0 ? DeadZonePixels : DeadZonePixels + PixelsPerMetre * (steps - 1) + 1f;

        /// <summary>
        /// The gesture's accumulated vertical motion after one frame. The pointer's own motion is added; while the pointer is
        /// pushed against the screen's top (bottom) edge, where it cannot move farther, the motion keeps growing (shrinking)
        /// with time, so a point pinned near an edge still reaches every height. The pinned point is not part of this: it
        /// never changes. The result stays within the motion that spans the altitude limits, so reversing responds at once.
        /// </summary>
        public static float Advance(float offsetPixels, float pointerDeltaPixels, float pointerY, float screenHeight, float seconds, float startHeight, AltitudeLimits limits)
        {
            float next = offsetPixels + pointerDeltaPixels;
            if (screenHeight > 0f && seconds > 0f)
            {
                float push = EdgePixelsPerSecond * Math.Min(seconds, 0.1f);
                if (pointerY >= screenHeight - 1f - EdgePixels) next += push;
                else if (pointerY <= EdgePixels) next -= push;
            }

            float up = Reach((int)Math.Ceiling(Math.Max(0f, limits.Maximum - startHeight)));
            float down = Reach((int)Math.Ceiling(Math.Max(0f, startHeight - limits.Minimum)));
            return Math.Max(-down, Math.Min(up, next));
        }

        /// <summary>
        /// The target height for a vertical pointer motion of <paramref name="deltaPixels"/> (positive: up) since the modifier
        /// went down, starting from <paramref name="startHeight"/>: whole-metre steps, clamped to the limits.
        /// </summary>
        public static float TargetHeight(float startHeight, float deltaPixels, AltitudeLimits limits)
        {
            float magnitude = Math.Abs(deltaPixels);
            int steps = magnitude <= DeadZonePixels ? 0 : (int)Math.Floor((magnitude - DeadZonePixels) / PixelsPerMetre) + 1;
            float target = startHeight + Math.Sign(deltaPixels) * steps;
            return Math.Max(limits.Minimum, Math.Min(limits.Maximum, target));
        }
    }

    /// <summary>The order's two legs, in the order they are executed.</summary>
    public enum AimSequence
    {
        /// <summary>No height change: the move alone (at the current height).</summary>
        MoveOnly,

        /// <summary>No horizontal route: the height change alone, above the flyer's own ground point.</summary>
        VerticalOnly,

        /// <summary>A climb first, then the move at the new height.</summary>
        ClimbThenMove,

        /// <summary>The move first at the current height, then the descent at the destination.</summary>
        MoveThenDescend,

        /// <summary>
        /// Turn-based combat: the move first at the current height, then the climb at the destination (the game starts a
        /// move ordered after a climb in the same order only out of combat).
        /// </summary>
        MoveThenClimb,
    }

    /// <summary>What the aimed order would do and cost, decided from the game's route and the live turn, changing nothing.</summary>
    public struct AimQuote
    {
        public float FromHeight;
        public float ToHeight;

        /// <summary>The native ground route's horizontal length in metres (0 for a vertical-only order).</summary>
        public float RouteMetres;

        public float VerticalMetres => Math.Abs(ToHeight - FromHeight);

        public AimSequence Sequence;

        public CombatMode Mode;

        /// <summary>The order spends movement (turn-based combat, on the flyer's own turn).</summary>
        public bool Charged;

        /// <summary>The movement the whole order spends, in metres of walking (route plus a metre per metre of height).</summary>
        public float CostMetres;

        /// <summary>The flyer's movement left this turn, in metres (0 when it is not charged).</summary>
        public float RemainingMetres;

        /// <summary>Why the order would be refused now; null when it would be carried out.</summary>
        public string Refusal;

        public bool Allowed => Refusal == null;
    }

    /// <summary>The combined order's rules: one quote for the route and the height change, refused before either leg.</summary>
    public static class AimPlan
    {
        /// <summary>A destination this close (horizontally, metres) to the flyer's ground point is a vertical-only order.</summary>
        public const float VerticalOnlyRadius = 0.5f;

        /// <summary>The leg order for a route length and a height change (in turn-based combat a climb follows the move).</summary>
        public static AimSequence SequenceFor(float routeMetres, float fromHeight, float toHeight, bool turnBased = false)
        {
            bool moves = routeMetres > 0f;
            if (!moves) return AimSequence.VerticalOnly;
            if (toHeight > fromHeight) return turnBased ? AimSequence.MoveThenClimb : AimSequence.ClimbThenMove;
            if (toHeight < fromHeight) return AimSequence.MoveThenDescend;
            return AimSequence.MoveOnly;
        }

        /// <summary>
        /// The quote for an airborne flyer's aimed order. <paramref name="routeProblem"/> is why the native route cannot be
        /// used (no path, a partial path, not computed yet), or null. In turn-based combat the order is charged on the flyer's
        /// own turn only, and refused unless the movement left covers the route and the height change together.
        /// </summary>
        public static AimQuote Quote(float fromHeight, float toHeight, float routeMetres, string routeProblem, CombatMode mode, bool ownTurn,
            float remainingMetres, string otherRefusal = null)
        {
            var quote = new AimQuote
            {
                FromHeight = fromHeight,
                ToHeight = toHeight,
                RouteMetres = Math.Max(0f, routeMetres),
                Mode = mode,
            };
            quote.Sequence = SequenceFor(quote.RouteMetres, fromHeight, toHeight, mode == CombatMode.TurnBased);
            quote.Charged = mode == CombatMode.TurnBased && ownTurn;
            quote.CostMetres = quote.Charged ? quote.RouteMetres + quote.VerticalMetres : 0f;
            quote.RemainingMetres = quote.Charged ? Math.Max(0f, remainingMetres) : 0f;
            if (otherRefusal != null) quote.Refusal = otherRefusal;
            else if (routeProblem != null) quote.Refusal = routeProblem;
            else if (quote.Sequence == AimSequence.VerticalOnly && quote.VerticalMetres == 0f) quote.Refusal = "nothing to do: that is where the character is";
            else if (mode == CombatMode.TurnBased && !ownTurn) quote.Refusal = "it is not this character's turn";
            else if (quote.Charged && quote.CostMetres > quote.RemainingMetres)
                quote.Refusal = "not enough movement left: " + FlightPanelText.Feet(quote.CostMetres) + " needed, " + FlightPanelText.Feet(quote.RemainingMetres) + " left";
            return quote;
        }

        /// <summary>The refusal of a new order while the character's previous flight order is still being carried out.</summary>
        public const string Busy = "the previous flight order is still being carried out; wait for it, or stop the character first";

        /// <summary>The label at the elevated endpoint: the target height, then the cost line or the refusal.</summary>
        public static string Label(AimQuote quote)
        {
            string height = quote.ToHeight.ToString("0.0") + " m" + (quote.Sequence == AimSequence.MoveThenClimb ? " (climbs on arrival)" : "");
            if (!quote.Allowed) return height + " · refused: " + quote.Refusal;
            if (quote.Mode == CombatMode.OutOfCombat) return height + " · free out of combat";
            if (!quote.Charged) return height + " · no movement cost";
            return height + " · costs " + FlightPanelText.Feet(quote.CostMetres) + " of " + FlightPanelText.Feet(quote.RemainingMetres) + " left";
        }
    }
}
