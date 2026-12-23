using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R4, R5): a whole order through a low passage, in stages under one quote. The passage
    /// is flown low and the order climbs back toward its requested height after it; a passage too near to glide down to is
    /// reached by a descent in place first; a passage too low to hover is landed before and walked, or, with no room before
    /// it, landed in place and walked. No stage is ever sent to the height keys, and none exceeds a sampled cap.
    /// </summary>
    public static class CoursePlanTests
    {
        // A 10 m route sampled every 0.2 m with a 1 m wide passage at `doorAt` of the given cap, tall rooms either side.
        private static List<HeadroomSample> Doorway(float cap, float doorAt = 6f, float tall = 5f)
        {
            var samples = new List<HeadroomSample>();
            for (int i = 1; i <= 50; i++)
            {
                float along = i * 0.2f;
                samples.Add(new HeadroomSample(along, along >= doorAt - 0.5f && along <= doorAt + 0.5f ? cap : tall));
            }
            return samples;
        }

        // The height a plan flies at `along` (its flown stages only; a walk is on the ground).
        private static float HeightAt(CoursePlan plan, float along)
        {
            float h = plan.Stages.Count > 0 ? plan.Stages[0].FromHeight : 0f;
            foreach (CourseStage s in plan.Stages)
            {
                if (s.Step == CourseStep.DescendInPlace || s.Step == CourseStep.Land) { h = s.ToHeight; continue; }
                if (along < s.FromAlong - 1e-4f) break;
                if (s.Step == CourseStep.Walk) return 0f;
                float into = along - s.FromAlong;
                float fraction = s.ReachBy > 0f ? System.Math.Min(1f, into / s.ReachBy) : 1f;
                h = s.FromHeight + (s.ToHeight - s.FromHeight) * fraction;
                if (along <= s.ToAlong + 1e-4f) return h;
            }
            return h;
        }

        private static void UnderEveryCap(CoursePlan plan, List<HeadroomSample> samples)
        {
            foreach (HeadroomSample s in samples)
                Assert.True(HeightAt(plan, s.Along) <= s.Cap + 1e-3f, "under the cap at " + s.Along + ": " + HeightAt(plan, s.Along) + " > " + s.Cap + " (" + plan + ")");
        }

        public static void AFittingRouteIsOneStraightFlight()
        {
            CoursePlan plan = CoursePlanner.Plan(1f, 2f, .5f, Doorway(4f), 10f);
            Assert.True(plan.Unchanged && plan.Stages.Count == 1, plan.ToString());
            Assert.Near(2f, plan.EndHeight, "ends at the requested height");
            Assert.True(CoursePlanner.Notice("Leinna", plan) == null, "no notice for an unchanged order");
        }

        public static void ALowPassageIsFlownLowThenClimbedBackFrom()
        {
            var samples = Doorway(1.2f, doorAt: 4f);
            CoursePlan plan = CoursePlanner.Plan(3f, 3f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && !plan.Lands && !plan.DescendsFirst && plan.ClimbsBack, plan.ToString());
            Assert.Near(1.2f, plan.Stages[0].ToHeight, "the passage at its headroom");
            Assert.Near(3f, plan.EndHeight, "back at the requested height");
            Assert.True(plan.Stages[1].FromAlong >= 4.5f && plan.Stages[1].FromAlong <= 4.5f + PassagePlanner.DefaultLead + .21f, "the climb starts just past the passage: " + plan.Stages[1].FromAlong);
            UnderEveryCap(plan, samples);
            string notice = CoursePlanner.Notice("Leinna", plan);
            Assert.True(notice == "Leinna descends to 1.20 m to pass the low passage, then climbs back to 3.00 m.", notice);
        }

        public static void TheClimbBackStopsUnderALowerCeilingAfterThePassage()
        {
            var samples = Doorway(1.2f, doorAt: 4f);
            for (int i = 0; i < samples.Count; i++)
                if (samples[i].Along > 5f) samples[i] = new HeadroomSample(samples[i].Along, 2f);
            CoursePlan plan = CoursePlanner.Plan(3f, 3f, .5f, samples, 10f);
            Assert.True(plan.ClimbsBack && plan.EndHeight <= 2f + 1e-3f && plan.EndHeight > 1.2f, plan.ToString());
            UnderEveryCap(plan, samples);
        }

        public static void APassageNearTheEndIsNotClimbedBackFrom()
        {
            var samples = Doorway(1f, doorAt: 9.5f);
            CoursePlan plan = CoursePlanner.Plan(2f, 2f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && !plan.ClimbsBack && plan.Stages.Count == 1, plan.ToString());
            Assert.Near(1f, plan.EndHeight, "ends at the passage height");
            UnderEveryCap(plan, samples);
        }

        public static void APassageTooNearToGlideToIsReachedByADescentInPlace()
        {
            // The flyer at 3 m is 0.4 m from a 1 m passage: no smooth glide reaches it, so it descends where it is first.
            var samples = Doorway(1f, doorAt: 0.9f);
            CoursePlan plan = CoursePlanner.Plan(3f, 3f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && plan.DescendsFirst, plan.ToString());
            Assert.Near(1f, plan.Stages[0].ToHeight, "descends to the passage height in place");
            Assert.True(plan.Stages[1].Step == CourseStep.Fly && plan.Stages[1].FromHeight == 1f, "then flies from that height");
            Assert.True(plan.ClimbsBack && System.Math.Abs(plan.EndHeight - 3f) < 1e-3f, "and climbs back after the passage: " + plan);
            UnderEveryCap(plan, samples);
            string notice = CoursePlanner.Notice("Leinna", plan);
            Assert.True(notice.StartsWith("Leinna descends here to 1.00 m"), notice);
        }

        public static void AFlyerAlreadyInsideALowDoorwayDescendsInPlace()
        {
            // The owner's screenshot: already standing in the doorway, too high for it.
            var samples = new List<HeadroomSample>();
            for (int i = 1; i <= 25; i++) samples.Add(new HeadroomSample(i * .2f, i * .2f < 1f ? .9f : 5f));
            CoursePlan plan = CoursePlanner.Plan(1.5f, 1.5f, .5f, samples, 5f);
            Assert.True(plan.Refusal == null && plan.DescendsFirst && !plan.Lands, plan.ToString());
            Assert.Near(.9f, plan.Stages[0].ToHeight, "to the doorway's headroom where it stands");
            UnderEveryCap(plan, samples);
        }

        public static void APassageTooLowToHoverIsLandedBeforeAndWalked()
        {
            var samples = Doorway(.3f, doorAt: 6f);
            CoursePlan plan = CoursePlanner.Plan(1f, 1f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && plan.Lands && plan.Stages.Count == 3, plan.ToString());
            Assert.True(plan.Stages[0].Step == CourseStep.Fly && plan.Stages[1].Step == CourseStep.Land && plan.Stages[2].Step == CourseStep.Walk, plan.ToString());
            Assert.True(plan.Stages[0].ToAlong < 5.5f && plan.Stages[0].ToAlong > 4.5f, "lands just before the passage: " + plan.Stages[0].ToAlong);
            Assert.Near(10f, plan.Stages[2].ToAlong, "walks to the end");
            Assert.Near(0f, plan.EndHeight, "ends on the ground");
            Assert.True(CoursePlanner.Notice("Leinna", plan) == "Leinna lands before the low passage and walks through.", CoursePlanner.Notice("Leinna", plan));
        }

        public static void APassageTooLowWithNoRoomBeforeItIsLandedInPlace()
        {
            var samples = new List<HeadroomSample>();
            for (int i = 1; i <= 25; i++) samples.Add(new HeadroomSample(i * .2f, i * .2f < 1f ? .3f : 5f));
            CoursePlan plan = CoursePlanner.Plan(.5f, .5f, .5f, samples, 5f);
            Assert.True(plan.Refusal == null && plan.Stages.Count == 2 && plan.Stages[0].Step == CourseStep.Land && plan.Stages[1].Step == CourseStep.Walk, plan.ToString());
            Assert.Near(0f, plan.Stages[1].FromAlong, "walks the whole route");
            Assert.True(CoursePlanner.Notice("Leinna", plan) == "Leinna lands here and walks through.", CoursePlanner.Notice("Leinna", plan));
        }

        public static void AFlightStoppedNearItsPointEndsTheCourseInsteadOfLanding()
        {
            // The player's Stop half a metre short of the landing point: the leg is gone but never arrived (Pro review R7).
            var stopped = new StageObservation { Running = false, Completed = false, OffMetres = .4f };
            string judged = CourseRules.Judge(CourseStep.Fly, stopped);
            Assert.True(judged != null && judged != "next", "a stop is not an arrival: " + judged);
            Assert.True(CourseRules.Judge(CourseStep.Fly, new StageObservation { Completed = true }) == "next", "an arrival moves on");
            Assert.True(CourseRules.Judge(CourseStep.Fly, new StageObservation { Running = true }) == null, "a flight under way waits");
        }

        public static void ANewerOrderATurnChangeOrALostFlightEndsTheCourse()
        {
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Running = true, Replaced = true }).Contains("newer order"), "replaced");
            Assert.True(CourseRules.Judge(CourseStep.Land, new StageObservation { Running = true, TurnChanged = true }).Contains("turn changed"), "turn");
            Assert.True(CourseRules.Judge(CourseStep.Fly, new StageObservation { Running = true, FlightEnded = true }).Contains("flight ended"), "lost flight");
            // A landing's own end of flight is what it is for.
            Assert.True(CourseRules.Judge(CourseStep.Land, new StageObservation { Completed = true, FlightEnded = true }) == "next", "landed");
        }

        public static void AWalkMustEndAtItsPointAndALandingIsBounded()
        {
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, OffMetres = .2f }) == "next", "arrived on foot");
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, OffMetres = 1f }) != "next", "stopped short");
            Assert.True(CourseRules.Judge(CourseStep.Land, new StageObservation { Running = true, Seconds = 3f }) == null, "landing under way");
            Assert.True(CourseRules.Judge(CourseStep.Land, new StageObservation { Running = true, Seconds = 9f }) != null, "landing that never finishes");
        }

        public static void TheLandingFallbackLandsHereWithoutRoomBeforeTheRefusal()
        {
            CoursePlan near = CoursePlanner.LandAndWalk(1f, .5f, .1f, 6f);
            Assert.True(near.Stages.Count == 2 && near.Stages[0].Step == CourseStep.Land && near.Stages[1].FromAlong == 0f, near.ToString());
            CoursePlan far = CoursePlanner.LandAndWalk(1f, .5f, 3f, 6f);
            Assert.True(far.Stages.Count == 3 && far.Stages[0].Step == CourseStep.Fly && System.Math.Abs(far.Stages[0].ToAlong - 3f) < 1e-4f
                && far.Stages[2].Step == CourseStep.Walk, far.ToString());
        }

        public static void ARefusedClimbBackLeavesTheOrderAtItsPassageHeight()
        {
            var samples = Doorway(1.2f, doorAt: 4f);
            CoursePlan plan = CoursePlanner.Plan(3f, 3f, .5f, samples, 10f);
            CoursePlan lower = CoursePlanner.WithoutClimb(plan);
            Assert.True(lower != null && !lower.ClimbsBack && lower.Stages.Count == plan.Stages.Count - 1, lower?.ToString());
            Assert.Near(10f, lower.Stages[lower.Stages.Count - 1].ToAlong, "flies to the route's end");
            Assert.Near(1.2f, lower.EndHeight, "ends at the passage height");
            UnderEveryCap(lower, samples);
            Assert.True(CoursePlanner.WithoutClimb(CoursePlanner.Plan(1f, 1f, .5f, Doorway(4f), 10f)) == null, "nothing to leave out");
        }

        public static void ADescendingOrderEndsAtItsOwnLowerHeight()
        {
            var samples = Doorway(1.2f, doorAt: 4f);
            CoursePlan plan = CoursePlanner.Plan(3f, .8f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && !plan.ClimbsBack, plan.ToString());
            Assert.Near(.8f, plan.EndHeight, "the requested lower height");
            UnderEveryCap(plan, samples);
        }
    }
}
