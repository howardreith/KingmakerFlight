using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 17 continuation (Pro review R32, owner item 9): where the planner's headroom caps along a route need finer
    /// samples than the route's ordinary step.
    /// <para>
    /// The caps are sampled every <see cref="FloorSafety.Step"/> (0.2 m) along the route, and a cap stands for the support
    /// under it: the floor, lifted where the body's 0.4 m contact sphere rests on a step's edge beside it (the lift is
    /// <c>s + √(0.16 − d²) − 0.4</c> at distance <c>d</c> from a step of height <c>s</c>). The clearance sweep cuts each flown
    /// stage at stations of its own, so it tests points between those samples; beside a step the lift changes by up to
    /// 5.4 cm within one 0.2 m step, more than the 2 cm margin, and the sweep refused the planner's own course at the caps
    /// (about one sill crossing in nine in the review's model). Between two stations where either reads a lift or the
    /// floor level changes, the caps are therefore also sampled every <see cref="FineStep"/>; elsewhere the floor is flat and
    /// the ordinary step stands.
    /// </para>
    /// <para>
    /// Continuation 2 (Pro review R44): the route sweep takes the same extra stations, so a quote sees what a recheck of the
    /// same route sees. The running leg's recheck starts its stations wherever the flyer is, so over a few frames it reaches
    /// every point of the route; a quote that judged a comb of 0.2 m accepted orders that the recheck then refused at a point
    /// between the teeth (one order in nine across a sill in the review's model). A quote is also judged
    /// <see cref="QuoteStrictness"/> stricter than a recheck, which covers what still differs between any two sets of
    /// stations (a few millimetres of floor between two fine stations). A lift is a step only beyond
    /// <see cref="FloorTolerance"/>: a real floor reads a millimetre or two of lift almost everywhere, and the caps of an
    /// ordinary route were sampled every 2.5 cm along its whole length.
    /// </para>
    /// </summary>
    public static class HeadroomSampling
    {
        /// <summary>The spacing of the extra samples beside a step (metres).</summary>
        public const float FineStep = 0.025f;

        /// <summary>A change of floor level between two stations, or a support lift at either, beyond this is a step (metres).</summary>
        public const float FloorTolerance = 0.005f;

        /// <summary>
        /// How much higher a quote's sweep judges the body than a recheck of the same route does (metres). A recheck answers a
        /// changed world or a changed order; it is never a second opinion on the route the quote accepted.
        /// </summary>
        public const float QuoteStrictness = 0.005f;

        /// <summary>
        /// How far behind the progress the written height trails at <paramref name="speed"/> (metres of route; Codex round 5,
        /// R2-F3): <see cref="PassagePlanner.LagSeconds"/> of travel, as the passage planner's lead takes it. The running leg's
        /// recheck inspects its starting station at the body's own height, written a tick behind, so a quote judges each
        /// station at <see cref="QuotedHeight"/>; one that judged the plan alone accepted straight orders across a sill that
        /// their own recheck then stopped (8 of 366 in the property once the starting station was modelled).
        /// </summary>
        public static float QuoteTrail(float speed) => speed > 0f ? speed * PassagePlanner.LagSeconds : 0f;

        /// <summary>
        /// The height a quote judges a station at: the higher of the planned height there and the planned height
        /// <paramref name="trail"/> metres earlier (where the written height can still be on a descent; a climb keeps its plan).
        /// The order's start is the floor of the trail: the body is never higher than where it set out from.
        /// </summary>
        public static float QuotedHeight(Func<float, float> planned, float along, float trail) =>
            Math.Max(planned(along), planned(Math.Max(0f, along - trail)));

        /// <summary>
        /// How many extra samples go between two stations <paramref name="spacing"/> apart, given each station's support lift
        /// and floor level: none on flat, unlifted floor; otherwise enough for every <see cref="FineStep"/>.
        /// </summary>
        /// <summary>
        /// The caps' rule as it was before R44 (`e9fa9dc`), for the lab's side-by-side cost measurement only (Codex round 9,
        /// R2-F3): any positive support lift was a step, where R44 counts a lift as a step only beyond <see cref="FloorTolerance"/>.
        /// </summary>
        public static int BetweenBeforeR44(float spacing, float liftBefore, float liftAfter, float floorBefore, float floorAfter)
        {
            if (!(spacing > FineStep)) return 0;
            bool step = liftBefore > 0f || liftAfter > 0f || Math.Abs(floorAfter - floorBefore) > FloorTolerance;
            return step ? (int)Math.Ceiling(spacing / FineStep) - 1 : 0;
        }

        public static int Between(float spacing, float liftBefore, float liftAfter, float floorBefore, float floorAfter)
        {
            if (!(spacing > FineStep)) return 0;
            bool step = liftBefore > FloorTolerance || liftAfter > FloorTolerance || Math.Abs(floorAfter - floorBefore) > FloorTolerance;
            return step ? (int)Math.Ceiling(spacing / FineStep) - 1 : 0;
        }
    }
}
