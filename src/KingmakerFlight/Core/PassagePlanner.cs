using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>One sample of a route's headroom: how far along the route it lies and the highest legal altitude there.</summary>
    public struct HeadroomSample
    {
        public HeadroomSample(float along, float cap)
        {
            Along = along;
            Cap = cap;
        }

        public float Along { get; }

        /// <summary>The highest legal altitude at this sample (below the minimum hover: only walking passes here).</summary>
        public float Cap { get; }
    }

    /// <summary>How an order flies a route with a low passage on it.</summary>
    public struct PassagePlan
    {
        /// <summary>The order needs no change: its own straight height change fits everywhere.</summary>
        public bool Unchanged;

        /// <summary>A height change completed early, held low through the passage.</summary>
        public bool Lowered;

        /// <summary>The altitude the order flies at and ends at, and how far along it is reached.</summary>
        public float Target;
        public float ReachBy;

        /// <summary>Even the minimum hover does not fit somewhere on the route: the flyer must land before it to walk through.</summary>
        public bool NeedsLanding;

        /// <summary>Where the landing must be complete (metres along the route) when <see cref="NeedsLanding"/>.</summary>
        public float LandBy;

        /// <summary>The lowest headroom on the route, and where it is.</summary>
        public float LowestCap;
        public float LowestAt;

        /// <summary>Why the route cannot be flown at all by a planned descent (the flyer is already too high where it is).</summary>
        public string Refusal;
    }

    /// <summary>
    /// Sprint 16 (owner item 9): plans a whole course through a bottleneck. A flyer above a low passage descends smoothly before
    /// it, passes low and ends at the passage height (the requested height when it is lower); a passage where even the minimum
    /// hover does not fit asks for a landing before it. The descent is one monotonic height change, priced and charged exactly as
    /// any descent along its route; only where along the route it is made changes. A climb never has to dip: a route lower
    /// than both ends ends at the passage height.
    /// </summary>
    public static class PassagePlanner
    {
        /// <summary>
        /// How far ahead of the first sample that needs it the planned height is reached (metres along the route): a sample step
        /// and a little more. The headroom samples already account for the body's radius (the airspace clip and the edge rays).
        /// </summary>
        public const float DefaultLead = 0.25f;

        /// <summary>
        /// How long the flyer's height trails its planned descent in flight (seconds of travel): the height is written a tick
        /// after the move. Block s17-r2b (20261226T075206Z, 075416Z): the en-route recheck met the room's unverified band
        /// with the flyer 0.07 m (Wings) and 0.29 m (the Fly spell) above its 1.18 m cap, about 0.1 and 0.2 m of travel behind
        /// the plan, and stopped the course.
        /// </summary>
        public const float LagSeconds = 0.05f;

        /// <summary>The lead for a flyer travelling at <paramref name="speed"/> (metres per second): <see cref="DefaultLead"/> and <see cref="LagSeconds"/> of travel.</summary>
        public static float LeadFor(float speed) => DefaultLead + (speed > 0f ? speed * LagSeconds : 0f);

        /// <summary>
        /// The speed the clearance trail and the passage lead are worked out at (Codex round 6, R6-F1): the turn's own speed while
        /// the flyer prepares or acts in turn-based combat, otherwise its flight speed. The turn's reading is zero outside an
        /// acting turn (exploration, real time), where the height written still trails the flight by a tick of travel.
        /// </summary>
        public static float ClearanceSpeed(float turnSpeed, float flightSpeed) => turnSpeed > 0f ? turnSpeed : Math.Max(0f, flightSpeed);

        /// <summary>The steepest planned descent (metres of height per metre of route): a smooth glide down, never a drop.</summary>
        public const float MaxDescentSlope = 4f;

        public static PassagePlan Plan(float from, float target, float minimum, IList<HeadroomSample> samples, float horizontalMetres, float lead = DefaultLead)
        {
            var plan = new PassagePlan { Target = target, ReachBy = horizontalMetres, LowestCap = float.PositiveInfinity, LowestAt = 0f };
            if (samples == null || samples.Count == 0 || !(horizontalMetres > 0f))
            {
                plan.Unchanged = true;
                return plan;
            }

            bool fits = true;
            foreach (HeadroomSample s in samples)
            {
                if (s.Cap < plan.LowestCap)
                {
                    plan.LowestCap = s.Cap;
                    plan.LowestAt = s.Along;
                }
                float straight = from + (target - from) * Clamp01(s.Along / horizontalMetres);
                if (straight > s.Cap) fits = false;
            }

            if (fits)
            {
                plan.Unchanged = true;
                return plan;
            }

            if (plan.LowestCap < minimum)
            {
                // The first place even the minimum hover does not fit: land before it, never under it.
                foreach (HeadroomSample s in samples)
                {
                    if (s.Cap >= minimum) continue;
                    plan.NeedsLanding = true;
                    plan.LandBy = Math.Max(0f, s.Along - lead);
                    if (plan.LandBy <= 0.05f) plan.Refusal = "there is no room to land before the low passage";
                    return plan;
                }
            }

            float low = Math.Min(target, plan.LowestCap);
            plan.Target = low;
            if (low >= from)
            {
                // A climb under a passage no lower than the start: climbing only to the passage height fits throughout.
                plan.Lowered = true;
                return plan;
            }

            // A descent completed by `reach` keeps the height at or below every cap: at a sample with cap c < from the height
            // from + (low − from) × min(1, s / reach) must not exceed c, so reach ≤ s × (from − low) / (from − c).
            float reach = horizontalMetres;
            foreach (HeadroomSample s in samples)
            {
                if (s.Cap >= from) continue;
                float ahead = s.Along - lead;
                if (ahead <= 0.05f)
                {
                    plan.Refusal = "the flyer is already too high for the passage here; descend first";
                    return plan;
                }
                reach = Math.Min(reach, ahead * (from - low) / (from - s.Cap));
            }

            if ((from - low) / Math.Max(0.05f, reach) > MaxDescentSlope)
            {
                plan.Refusal = "the passage is too close to descend to it smoothly; descend first";
                return plan;
            }
            plan.Lowered = true;
            plan.ReachBy = Math.Max(0.05f, reach);
            return plan;
        }

        /// <summary>The notice an adjusted order leaves once: "Leinna descends to 0.50 m to pass the low passage."</summary>
        public static string Notice(string actor, PassagePlan plan, string passage) =>
            plan.NeedsLanding ? actor + " lands to pass through the " + passage + "."
            : plan.Lowered ? actor + " flies at " + plan.Target.ToString("0.00") + " m to pass the " + passage + "."
            : null;

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
