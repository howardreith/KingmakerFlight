using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>What one stage of a planned course does.</summary>
    public enum CourseStep
    {
        /// <summary>A height change where the flyer is, before it moves (a priced vertical descent).</summary>
        DescendInPlace,

        /// <summary>A flight along part of the route, its height changing monotonically and complete by its reach.</summary>
        Fly,

        /// <summary>A landing where the flyer is.</summary>
        Land,

        /// <summary>A walk along part of the route (the game's own movement, on the ground).</summary>
        Walk,
    }

    /// <summary>One stage: the part of the route it covers (metres along it) and its heights.</summary>
    public struct CourseStage
    {
        public CourseStep Step;
        public float FromAlong;
        public float ToAlong;
        public float FromHeight;
        public float ToHeight;

        /// <summary>For a flight: how far along its own part (metres from its start) the height change is complete.</summary>
        public float ReachBy;

        public float Metres => Math.Max(0f, ToAlong - FromAlong);

        public override string ToString() =>
            Step + " " + FromAlong.ToString("0.00") + "-" + ToAlong.ToString("0.00") + " m, " + FromHeight.ToString("0.00") + "->" + ToHeight.ToString("0.00");
    }

    /// <summary>A whole order through low passages: its stages in order, or why none exists.</summary>
    public sealed class CoursePlan
    {
        public readonly List<CourseStage> Stages = new List<CourseStage>();

        public string Refusal;

        /// <summary>The lowest headroom on the route and where it is (metres along).</summary>
        public float LowestCap = float.PositiveInfinity;
        public float LowestAt;

        /// <summary>The height the order ends at (0 when it ends walking).</summary>
        public float EndHeight;

        /// <summary>The order is the plain straight one: one flight, its height change spread over the whole route.</summary>
        public bool Unchanged => Refusal == null && Stages.Count == 1 && Stages[0].Step == CourseStep.Fly && Stages[0].ReachBy >= Stages[0].Metres - 1e-4f;

        public bool Lands => Stages.Exists(s => s.Step == CourseStep.Land);

        public bool DescendsFirst => Stages.Count > 0 && Stages[0].Step == CourseStep.DescendInPlace;

        /// <summary>The order flies a second, climbing part after the passage (back toward the requested height).</summary>
        public bool ClimbsBack => Stages.Count >= 2 && Stages[Stages.Count - 1].Step == CourseStep.Fly && Stages[Stages.Count - 2].Step == CourseStep.Fly;

        public override string ToString() => Refusal ?? string.Join("; ", Stages.ConvertAll(s => s.ToString()).ToArray());
    }

    /// <summary>
    /// Sprint 16 continuation (Pro review R4, R5): plans a whole order through the low passages on its route, as stages carried
    /// out in order under one quote and one approval. Low enough to hover: a descent before the passage (made in place first
    /// when the passage is too near to glide down to it), the passage flown low, then a climb back toward the requested height
    /// where the rest of the route allows it. Too low to hover: a flight to the near side at the minimum hover (or, with no
    /// room before the passage, a landing where the flyer is), a landing, and a walk through. No stage ever exceeds the
    /// headroom sampled along its part of the route.
    /// </summary>
    public static class CoursePlanner
    {
        /// <summary>A climb back is planned only when this much route remains after the passage (metres).</summary>
        public const float MinimumClimbMetres = 0.5f;

        /// <summary>A landing on the near side needs this much route before the passage; less, and the flyer lands in place.</summary>
        public const float MinimumApproachMetres = 0.2f;

        public static CoursePlan Plan(float from, float target, float minimum, IList<HeadroomSample> samples, float routeMetres, float lead = PassagePlanner.DefaultLead)
        {
            var plan = new CoursePlan { EndHeight = target };
            PassagePlan passage = PassagePlanner.Plan(from, target, minimum, samples, routeMetres, lead);
            plan.LowestCap = passage.LowestCap;
            plan.LowestAt = passage.LowestAt;
            if (passage.Unchanged)
            {
                plan.Stages.Add(Flight(0f, routeMetres, from, target, routeMetres));
                return plan;
            }

            if (passage.NeedsLanding)
            {
                float landBy = passage.Refusal == null ? passage.LandBy : 0f;
                if (landBy < MinimumApproachMetres)
                {
                    // No room before the passage: land where the flyer is and walk the whole route.
                    plan.Stages.Add(new CourseStage { Step = CourseStep.Land, FromHeight = from, ToHeight = 0f });
                    plan.Stages.Add(new CourseStage { Step = CourseStep.Walk, FromAlong = 0f, ToAlong = routeMetres });
                }
                else
                {
                    plan.Stages.Add(Flight(0f, landBy, from, minimum, landBy));
                    plan.Stages.Add(new CourseStage { Step = CourseStep.Land, FromAlong = landBy, ToAlong = landBy, FromHeight = minimum, ToHeight = 0f });
                    plan.Stages.Add(new CourseStage { Step = CourseStep.Walk, FromAlong = landBy, ToAlong = routeMetres });
                }
                plan.EndHeight = 0f;
                return plan;
            }

            // The height the passage is flown at: the requested height when lower, never above the lowest headroom.
            float low = Math.Min(target, passage.LowestCap);
            if (low < minimum)
            {
                plan.Refusal = "no height between the minimum hover and the headroom fits the passage";
                return plan;
            }

            float start = from;
            if (passage.Refusal != null)
            {
                // Already too high here, or too near the passage to glide down to it: the descent is made in place first.
                plan.Stages.Add(new CourseStage { Step = CourseStep.DescendInPlace, FromHeight = from, ToHeight = low });
                start = low;
            }

            // Past the bottleneck (the last sample no higher than the passage height), the rest of the route sets the climb.
            float passed = PassedAt(samples, low + 0.01f, routeMetres, lead);
            bool climb = low < target - 0.01f && passed < routeMetres - MinimumClimbMetres;
            float end = climb ? passed : routeMetres;
            float reach = passage.Refusal == null && passage.Lowered ? Math.Min(passage.ReachBy, end) : end;
            plan.Stages.Add(Flight(0f, end, start, low, Math.Max(0.05f, reach)));
            plan.EndHeight = low;
            if (!climb) return plan;

            // The climb back: straight from the passage height to the highest height the rest of the route allows.
            float top = target;
            foreach (HeadroomSample s in samples)
            {
                if (s.Along <= passed) continue;
                float fraction = (s.Along - passed) / (routeMetres - passed);
                // The straight climb's height here must stay under the cap: top ≤ low + (cap − low) / fraction.
                if (fraction > 1e-4f) top = Math.Min(top, low + (s.Cap - low) / fraction);
            }
            if (top <= low + 0.01f) return plan;
            plan.Stages.Add(Flight(passed, routeMetres, low, top, routeMetres - passed));
            plan.EndHeight = top;
            return plan;
        }

        /// <summary>
        /// Where the route is past every sample lower than `height` (metres along, a lead beyond the last), or the route's end.
        /// </summary>
        public static float PassedAt(IList<HeadroomSample> samples, float height, float routeMetres, float lead = PassagePlanner.DefaultLead)
        {
            float last = -1f;
            if (samples != null)
                foreach (HeadroomSample s in samples)
                    if (s.Cap < height) last = Math.Max(last, s.Along);
            return last < 0f ? routeMetres : Math.Min(routeMetres, last + lead);
        }

        /// <summary>The notice an adjusted order leaves once in the combat log and the order's message.</summary>
        public static string Notice(string actor, CoursePlan plan, string what = "low passage")
        {
            if (plan == null || plan.Refusal != null || plan.Unchanged) return null;
            string h(float v) => v.ToString("0.00") + " m";
            if (plan.Lands)
                return actor + (plan.Stages[0].Step == CourseStep.Land ? " lands here" : " lands before the " + what) + " and walks through.";
            CourseStage pass = plan.Stages[plan.DescendsFirst ? 1 : 0];
            string text = actor + (plan.DescendsFirst ? " descends here to " : " descends to ") + h(pass.ToHeight) + " to pass the " + what;
            if (plan.ClimbsBack) text += ", then climbs back to " + h(plan.EndHeight);
            return text + ".";
        }

        private static CourseStage Flight(float fromAlong, float toAlong, float fromHeight, float toHeight, float reach) =>
            new CourseStage { Step = CourseStep.Fly, FromAlong = fromAlong, ToAlong = toAlong, FromHeight = fromHeight, ToHeight = toHeight, ReachBy = reach };
    }
}
