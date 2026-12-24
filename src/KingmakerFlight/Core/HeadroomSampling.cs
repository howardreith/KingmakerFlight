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
    /// </summary>
    public static class HeadroomSampling
    {
        /// <summary>The spacing of the extra samples beside a step (metres).</summary>
        public const float FineStep = 0.025f;

        /// <summary>A change of floor level between two stations beyond this is a step (metres).</summary>
        public const float FloorTolerance = 0.005f;

        /// <summary>
        /// How many extra samples go between two stations <paramref name="spacing"/> apart, given each station's support lift
        /// and floor level: none on flat, unlifted floor; otherwise enough for every <see cref="FineStep"/>.
        /// </summary>
        public static int Between(float spacing, float liftBefore, float liftAfter, float floorBefore, float floorAfter)
        {
            if (!(spacing > FineStep)) return 0;
            bool step = liftBefore > 0f || liftAfter > 0f || Math.Abs(floorAfter - floorBefore) > FloorTolerance;
            return step ? (int)Math.Ceiling(spacing / FineStep) - 1 : 0;
        }
    }
}
