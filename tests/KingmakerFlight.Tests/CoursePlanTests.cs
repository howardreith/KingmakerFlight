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
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, MoveInterrupted = true, OffMetres = 1f }) != "next", "stopped short");
            // Pro review R26: the game's own walk succeeded 0.6 m from a point beside a wall (as near as its floor reaches).
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, MoveSucceeded = true, OffMetres = .6f }) == "next", "the walk's own success is an arrival");
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, OffMetres = .56f }) == "next", "ended on its own 0.56 m short: as near as the game walks");
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, MoveInterrupted = true, OffMetres = .56f }) != "next", "a Stop 0.56 m short is a stop");
            // R33: the game itself interrupted the walk 0.56 m short (the game alone, with no course, stopped 0.57 m short).
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, MoveInterrupted = true, InterruptedByGame = true, OffMetres = .56f }) == "next", "the game's own interruption 0.56 m short: as near as the game walks");
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, MoveInterrupted = true, InterruptedByGame = true, OffMetres = 1.5f }) != "next", "the game's interruption 1.5 m short is not near");
            Assert.True(CourseRules.Judge(CourseStep.Walk, new StageObservation { Completed = true, OffMetres = 1.5f }) != "next", "1.5 m short is not near");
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

        // Pro review R20: every plan without a refusal covers the whole route, its flown and walked parts in order with no gap.
        private static string Gap(CoursePlan plan, float routeMetres)
        {
            float covered = 0f;
            foreach (CourseStage s in plan.Stages)
            {
                if (s.Step == CourseStep.DescendInPlace || s.Step == CourseStep.Land) continue;
                if (System.Math.Abs(s.FromAlong - covered) > 1e-3f) return "gap at " + covered.ToString("0.00") + " m";
                covered = s.ToAlong;
            }
            return System.Math.Abs(covered - routeMetres) > 1e-3f ? "stops at " + covered.ToString("0.00") + " of " + routeMetres.ToString("0.00") + " m" : null;
        }

        private static string OverACap(CoursePlan plan, List<HeadroomSample> samples)
        {
            foreach (HeadroomSample s in samples)
                if (HeightAt(plan, s.Along) > s.Cap + 1e-3f)
                    return "over the cap at " + s.Along.ToString("0.00") + ": " + HeightAt(plan, s.Along).ToString("0.000") + " > " + s.Cap.ToString("0.000");
            return null;
        }

        // A route sampled every 0.2 m: rooms of varied height with one to three low stretches whose headroom varies by up to 6 cm.
        private static List<HeadroomSample> RandomRoute(System.Random random, float routeMetres)
        {
            float room = 1.18f + (float)random.NextDouble() * 3.8f;
            var caps = new float[(int)(routeMetres / 0.2f + 0.5f)];
            for (int i = 0; i < caps.Length; i++) caps[i] = room;
            int stretches = 1 + random.Next(3);
            for (int k = 0; k < stretches; k++)
            {
                int at = random.Next(caps.Length), width = 1 + random.Next(10);
                float cap = 0.3f + (float)random.NextDouble() * 1.3f;
                for (int i = at; i < System.Math.Min(caps.Length, at + width); i++)
                    caps[i] = System.Math.Min(caps[i], cap - (float)random.NextDouble() * 0.06f);
            }
            var samples = new List<HeadroomSample>();
            for (int i = 0; i < caps.Length; i++) samples.Add(new HeadroomSample((i + 1) * 0.2f, caps[i]));
            return samples;
        }

        public static void EveryPlanCoversTheWholeRouteUnderEverySampledCap()
        {
            var random = new System.Random(20);
            int planned = 0;
            for (int n = 0; n < 20000; n++)
            {
                float routeMetres = 0.2f * (15 + random.Next(60));
                List<HeadroomSample> samples = RandomRoute(random, routeMetres);
                float from = 0.5f + (float)random.NextDouble() * 2.5f, target = 0.5f + (float)random.NextDouble() * 2.5f;
                CoursePlan plan = CoursePlanner.Plan(from, target, .5f, samples, routeMetres);
                if (plan.Refusal != null) continue;
                planned++;
                string fault = Gap(plan, routeMetres) ?? OverACap(plan, samples);
                Assert.True(fault == null, "route " + n + " from " + from.ToString("0.00") + " to " + target.ToString("0.00") + " over " + routeMetres.ToString("0.0") + " m: " + fault + " (" + plan + ")");
            }
            Assert.True(planned > 15000, "most routes plan: " + planned);
        }

        public static void ALevelOrderAtTheIndoorLimitOverASillReachesItsDestination()
        {
            // The order at the indoor limit, the support lifted 0 to 4 cm on a tenth of the samples (a ramp, a sill, rubble).
            var random = new System.Random(1180);
            for (int n = 0; n < 2000; n++)
            {
                var samples = new List<HeadroomSample>();
                for (int i = 1; i <= 50; i++)
                    samples.Add(new HeadroomSample(i * 0.2f, 1.18f - (random.NextDouble() < 0.1 ? (float)random.NextDouble() * 0.04f : 0f)));
                CoursePlan plan = CoursePlanner.Plan(1.18f, 1.18f, .5f, samples, 10f);
                Assert.True(plan.Refusal == null, "plans: " + plan);
                string fault = Gap(plan, 10f) ?? OverACap(plan, samples);
                Assert.True(fault == null, "sample set " + n + ": " + fault + " (" + plan + ")");
            }
            // The review's case: caps of 1.18 m except 1.12 m at 3 m and 1.15 m at 6 m.
            var dips = new List<HeadroomSample>();
            for (int i = 1; i <= 50; i++)
                dips.Add(new HeadroomSample(i * 0.2f, i == 15 ? 1.12f : i == 30 ? 1.15f : 1.18f));
            // The owner's order (R20): the climb back to the requested height first, the sweep judging it; then 5 cm under the
            // caps (none fits after a dip at the limit, so the passage height is kept to the end).
            CoursePlan dipped = CoursePlanner.Plan(1.18f, 1.18f, .5f, dips, 10f);
            Assert.True(Gap(dipped, 10f) == null && OverACap(dipped, dips) == null && dipped.ClimbsBack, dipped.ToString());
            Assert.Near(1.18f, dipped.EndHeight, "first: back at the requested height, at the caps themselves");
            CoursePlan margin = CoursePlanner.Plan(1.18f, 1.18f, .5f, dips, 10f, CoursePlanner.ClimbMargin, PassagePlanner.DefaultLead);
            Assert.True(Gap(margin, 10f) == null && OverACap(margin, dips) == null && !margin.ClimbsBack, margin.ToString());
            Assert.Near(1.12f, margin.EndHeight, "then, with the margin, the lowest dip's height to the end");
        }

        public static void ALandingApproachStaysUnderAnEarlierLowStretch()
        {
            // A flyable 1 m stretch at 2 m, then a 0.3 m passage at 7 m: the approach must not glide straight over the first.
            var samples = new List<HeadroomSample>();
            for (int i = 1; i <= 50; i++)
            {
                float along = i * 0.2f;
                samples.Add(new HeadroomSample(along, along >= 1.8f && along <= 2.6f ? 1f : along >= 6.6f && along <= 7.4f ? .3f : 5f));
            }
            CoursePlan plan = CoursePlanner.Plan(2.5f, 2.5f, .5f, samples, 10f);
            Assert.True(plan.Refusal == null && plan.Lands, plan.ToString());
            Assert.True(OverACap(plan, samples) == null && Gap(plan, 10f) == null, OverACap(plan, samples) + " (" + plan + ")");
            // Too near to glide under: the descent is made in place first.
            var near = new List<HeadroomSample>();
            for (int i = 1; i <= 50; i++)
            {
                float along = i * 0.2f;
                near.Add(new HeadroomSample(along, along <= 0.6f ? .8f : along >= 6.6f && along <= 7.4f ? .3f : 5f));
            }
            CoursePlan first = CoursePlanner.Plan(2.5f, 2.5f, .5f, near, 10f);
            Assert.True(first.Refusal == null && first.Lands && OverACap(first, near) == null && Gap(first, 10f) == null, OverACap(first, near) + " (" + first + ")");
        }

        public static void ACourseThatTheSweepRefusesIsPlannedAgainFiveCentimetresLower()
        {
            var samples = Doorway(1.2f, doorAt: 4f);
            CoursePlan lower = CoursePlanner.Plan(3f, 3f, .5f, CoursePlanner.Lowered(samples, CoursePlanner.ClimbMargin), 10f);
            Assert.True(lower.Refusal == null && !lower.Lands, lower.ToString());
            Assert.Near(1.15f, lower.Stages[0].ToHeight, "the passage 5 cm lower");
            UnderEveryCap(lower, samples);
            Assert.True(Gap(lower, 10f) == null, Gap(lower, 10f));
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
