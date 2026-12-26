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
    /// where the rest of the route allows it (none fits: the passage height to the end). Too low to hover: a flight to the near
    /// side at the minimum hover, reached early enough for any low stretch before it (or, with no room before the passage, a
    /// landing where the flyer is), a landing, and a walk through. Every plan covers the route to its end, and no stage
    /// exceeds the headroom sampled along its part of the route.
    /// </summary>
    public static class CoursePlanner
    {
        /// <summary>A climb back is planned only when this much route remains after the passage (metres).</summary>
        public const float MinimumClimbMetres = 0.5f;

        /// <summary>A landing on the near side needs this much route before the passage; less, and the flyer lands in place.</summary>
        public const float MinimumApproachMetres = 0.2f;

        /// <summary>
        /// The climb back's margin under every sampled cap when the sweep (which checks between the planner's samples) refused
        /// the climb at the caps themselves. Owner decision for continuation 2 (R20): the climb back to the requested height is
        /// tried first with no margin, the sweep judging it; then this margin; then no climb.
        /// </summary>
        public const float ClimbMargin = 0.05f;

        public static CoursePlan Plan(float from, float target, float minimum, IList<HeadroomSample> samples, float routeMetres, float lead = PassagePlanner.DefaultLead)
            => Plan(from, target, minimum, samples, routeMetres, 0f, lead);

        /// <summary>The plan with the climb back kept `climbMargin` under every sampled cap.</summary>
        public static CoursePlan Plan(float from, float target, float minimum, IList<HeadroomSample> samples, float routeMetres, float climbMargin, float lead)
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
                    // The approach reaches the minimum hover early enough to stay under any flyable low stretch before the
                    // landing (Pro review R20); too near to glide under one, it descends where it is first.
                    float approach = ApproachReach(from, minimum, samples, landBy, lead);
                    if (approach > 0f) plan.Stages.Add(Flight(0f, landBy, from, minimum, approach));
                    else
                    {
                        plan.Stages.Add(new CourseStage { Step = CourseStep.DescendInPlace, FromHeight = from, ToHeight = minimum });
                        plan.Stages.Add(Flight(0f, landBy, minimum, minimum, landBy));
                    }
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
                // The straight climb's height here must stay under the cap (less a margin): top ≤ low + (cap − low) / fraction.
                if (fraction > 1e-4f) top = Math.Min(top, low + (s.Cap - climbMargin - low) / fraction);
            }
            if (top <= low + 0.01f)
            {
                // No climb fits under the rest of the route (at the indoor limit, a dip of a few centimetres): the passage height
                // is kept to the destination instead of the route ending at the bottleneck (Pro review R20).
                CourseStage held = plan.Stages[plan.Stages.Count - 1];
                held.ToAlong = routeMetres;
                plan.Stages[plan.Stages.Count - 1] = held;
                return plan;
            }
            plan.Stages.Add(Flight(passed, routeMetres, low, top, routeMetres - passed));
            plan.EndHeight = top;
            return plan;
        }

        /// <summary>
        /// How far along a landing approach from `from` must reach `minimum` to stay under every sample before `landBy`
        /// (metres), or 0 when no glide does (a low stretch right ahead, or steeper than a planned descent allows).
        /// </summary>
        public static float ApproachReach(float from, float minimum, IList<HeadroomSample> samples, float landBy, float lead = PassagePlanner.DefaultLead)
        {
            float reach = landBy;
            if (samples != null && from > minimum)
                foreach (HeadroomSample s in samples)
                {
                    if (s.Along >= landBy || s.Cap >= from) continue;
                    float ahead = s.Along - lead;
                    if (ahead <= 0.05f) return 0f;
                    reach = Math.Min(reach, ahead * (from - minimum) / (from - Math.Max(minimum, s.Cap)));
                }
            return (from - minimum) / Math.Max(0.05f, reach) > PassagePlanner.MaxDescentSlope ? 0f : Math.Max(0.05f, reach);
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

        /// <summary>
        /// The samples lowered by `by` metres (Pro review R20): the sweep checks between the planner's samples, and where it
        /// finds a passage a few centimetres lower than they did, the course is planned again this much under every sample
        /// before it falls back to a landing.
        /// </summary>
        public static List<HeadroomSample> Lowered(IList<HeadroomSample> samples, float by)
        {
            var lower = new List<HeadroomSample>();
            if (samples != null)
                foreach (HeadroomSample s in samples) lower.Add(new HeadroomSample(s.Along, s.Cap - by));
            return lower;
        }

        /// <summary>The same course ending at its passage height: its climb back left out (the sweep refused it).</summary>
        public static CoursePlan WithoutClimb(CoursePlan plan)
        {
            if (plan == null || !plan.ClimbsBack) return null;
            var lower = new CoursePlan { LowestCap = plan.LowestCap, LowestAt = plan.LowestAt };
            for (int i = 0; i < plan.Stages.Count - 1; i++) lower.Stages.Add(plan.Stages[i]);
            CourseStage last = lower.Stages[lower.Stages.Count - 1];
            float routeEnd = plan.Stages[plan.Stages.Count - 1].ToAlong;
            last.ToAlong = routeEnd;
            last.ReachBy = Math.Min(last.ReachBy, routeEnd - last.FromAlong);
            lower.Stages[lower.Stages.Count - 1] = last;
            lower.EndHeight = last.ToHeight;
            return lower;
        }

        /// <summary>
        /// The order when the route's sweep refuses even a planned course (a jamb or lintel the samples missed) `refusedAt`
        /// metres along: fly to just before that place at the minimum hover, land and walk; with no room before it, land here.
        /// </summary>
        public static CoursePlan LandAndWalk(float from, float minimum, float landBy, float routeMetres)
        {
            var plan = new CoursePlan { EndHeight = 0f };
            if (!(landBy >= MinimumApproachMetres) || landBy >= routeMetres - MinimumApproachMetres)
            {
                plan.Stages.Add(new CourseStage { Step = CourseStep.Land, FromHeight = from, ToHeight = 0f });
                plan.Stages.Add(new CourseStage { Step = CourseStep.Walk, FromAlong = 0f, ToAlong = routeMetres });
                return plan;
            }
            plan.Stages.Add(Flight(0f, landBy, from, minimum, landBy));
            plan.Stages.Add(new CourseStage { Step = CourseStep.Land, FromAlong = landBy, ToAlong = landBy, FromHeight = minimum, ToHeight = 0f });
            plan.Stages.Add(new CourseStage { Step = CourseStep.Walk, FromAlong = landBy, ToAlong = routeMetres });
            return plan;
        }

        private static CourseStage Flight(float fromAlong, float toAlong, float fromHeight, float toHeight, float reach) =>
            new CourseStage { Step = CourseStep.Fly, FromAlong = fromAlong, ToAlong = toAlong, FromHeight = fromHeight, ToHeight = toHeight, ReachBy = reach };
    }
}

namespace KingmakerFlight.Core
{
    /// <summary>What the game shows of a planned course's current stage, one frame.</summary>
    public struct StageObservation
    {
        /// <summary>The stage's own action (its leg, height change, landing or walk) is still under way.</summary>
        public bool Running;

        /// <summary>It ended by completing: the leg arrived at its point, the height was reached, the flyer is down.</summary>
        public bool Completed;

        /// <summary>Something else was asked of the character (a newer order, the game's Stop or Hold, any other command).</summary>
        public bool Replaced;

        /// <summary>The flight the course was ordered on ended outside a planned landing.</summary>
        public bool FlightEnded;

        public bool TurnChanged;

        /// <summary>How far the character is from the stage's end point (metres, horizontally).</summary>
        public float OffMetres;

        /// <summary>
        /// A walk's own move ended in success: the game walked it as far as its navmesh reaches toward the point (out of
        /// turn-based combat it paths there itself and stops as close as the walkable floor allows; Pro review R26).
        /// </summary>
        public bool MoveSucceeded;

        /// <summary>A walk's own move ended by an interruption (the player's Stop, or the game cancelling it), not on its own.</summary>
        public bool MoveInterrupted;

        /// <summary>
        /// That interruption was the game's own: no Stop or newer order reached the character's command list (Sprint 17
        /// continuation, R33).
        /// </summary>
        public bool InterruptedByGame;

        /// <summary>How long the stage has run (game seconds, which a pause stops; only a landing is bounded by it).</summary>
        public float Seconds;
    }

    /// <summary>
    /// Sprint 16 continuation (Pro review R7, R18): how a planned course moves from stage to stage. A stage that ended any
    /// other way than completing ends the whole course: a flight the player stopped near its point is not an arrival, and
    /// nothing of the course is dispatched after a newer order, a changed turn or a lost flight.
    /// </summary>
    public static class CourseRules
    {
        /// <summary>A walk whose move did not succeed (stopped, interrupted) still arrived within this distance of its point.</summary>
        public const float WalkArrivalMetres = 0.35f;

        /// <summary>
        /// A walk the game ended on its own (finished short, or interrupted by the game itself, not by the player's Stop or a
        /// newer order) this near its point has arrived as near as the game walks there (Pro review R26: out of combat the game
        /// gives up a few tenths of a metre short of a point beside furniture or another character, as it does for a walker's
        /// own click; R33: the game alone ended such a walk "Interrupt" 0.57 m short).
        /// </summary>
        public const float WalkNearMetres = 1f;

        /// <summary>
        /// A flight stage that only brings the flyer to its landing has arrived within this distance of its point (the game
        /// can end the move a little short beside the passage's jamb; the flyer lands where it is). Other flights: 0.15 m.
        /// </summary>
        public const float LandingApproachMetres = 0.35f;

        /// <summary>A landing still unfinished after this long (seconds) ends the course.</summary>
        public const float LandingSeconds = 8f;

        /// <summary>
        /// How long a finished landing settles before the walk is ordered (seconds): in turn-based combat the game drops a
        /// move ordered in the very frame the flight is released.
        /// </summary>
        public const float LandingSettleSeconds = 0.3f;

        /// <summary>A walk the game drops before it moved is ordered again this many times.</summary>
        public const int WalkRetries = 2;

        /// <summary>
        /// Null while the stage runs; "next" when it completed; otherwise why the course ends (shown to the player).
        /// </summary>
        public static string Judge(CourseStep step, StageObservation o)
        {
            if (o.TurnChanged) return "the turn changed before the course was finished";
            if (o.Replaced) return "a newer order replaced the rest of the course";
            bool airborneStage = step == CourseStep.DescendInPlace || step == CourseStep.Fly;
            if (airborneStage && o.FlightEnded) return "the flight ended before the course was finished";
            if (o.Running)
                return step == CourseStep.Land && o.Seconds > LandingSeconds ? "the landing before the passage did not finish" : null;
            switch (step)
            {
                case CourseStep.DescendInPlace:
                    return o.Completed ? "next" : "the descent before the passage was stopped";
                case CourseStep.Fly:
                    return o.Completed ? "next" : "the flight was stopped before the course was finished";
                case CourseStep.Land:
                    return o.Completed ? "next" : "could not land before the passage";
                default:
                    // Sprint 17 continuation (R33): out of combat the game interrupts a walk it cannot bring nearer. The same point
                    // walked by the game alone, with no course, ended "Interrupt" 0.57 m short (run 20261224T180655Z), where the
                    // course's walk ended 0.48-0.56 m short. Interrupted by the game itself (not the player's Stop), within a
                    // metre, that is as near as the game walks there.
                    return o.Completed && (o.MoveSucceeded || o.OffMetres <= WalkArrivalMetres
                        || ((!o.MoveInterrupted || o.InterruptedByGame) && o.OffMetres <= WalkNearMetres))
                        ? "next" : "the walk through the passage was stopped";
            }
        }

        /// <summary>The stage's name as the lab and diagnostics show it.</summary>
        public static string Name(CourseStep step) =>
            step == CourseStep.DescendInPlace ? "descending" : step == CourseStep.Fly ? "flying" : step == CourseStep.Land ? "landing" : "walking";
    }
}
