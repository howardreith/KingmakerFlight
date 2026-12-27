using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Overnight Stage 5: random inputs against the invariants the Core rules state in their own comments (CourseRules,
    /// ExitGather, RoundClock, ManeuverLockout, WingHitRules, PointTeleportReach, GameDeadline). Seeds are fixed.
    /// </summary>
    public static class CoreRulePropertyTests
    {
        private static float F(Random r, float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo);

        public static void CourseRulesEndACourseOnlyByCompletingOrForANamedReason()
        {
            // "A stage that ended any other way than completing ends the whole course", and nothing runs on after a newer order,
            // a changed turn or a lost flight (a landing's own end of flight excepted).
            var r = new Random(301);
            var steps = (CourseStep[])Enum.GetValues(typeof(CourseStep));
            for (int n = 0; n < 20000; n++)
            {
                CourseStep step = steps[r.Next(steps.Length)];
                var o = new StageObservation
                {
                    Running = r.Next(2) == 0, Completed = r.Next(2) == 0, Replaced = r.Next(4) == 0, FlightEnded = r.Next(4) == 0,
                    TurnChanged = r.Next(6) == 0, OffMetres = F(r, 0f, 2f), Seconds = F(r, 0f, 12f), MoveSucceeded = r.Next(2) == 0,
                    MoveInterrupted = r.Next(3) == 0, InterruptedByGame = r.Next(2) == 0,
                };
                string judged = CourseRules.Judge(step, o);
                if (o.TurnChanged || o.Replaced)
                    Assert.True(judged != null && judged != "next", "a turn change or a newer order ends the course: " + step + " " + judged);
                if (o.FlightEnded && (step == CourseStep.Fly || step == CourseStep.DescendInPlace))
                    Assert.True(judged != null && judged != "next", "a lost flight ends an airborne stage");
                if (judged == "next")
                    Assert.True(!o.Running && o.Completed && !o.TurnChanged && !o.Replaced, "only a completed stage moves on: " + step);
                if (judged == "next" && step == CourseStep.Walk)
                    Assert.True(o.MoveSucceeded || o.OffMetres <= CourseRules.WalkArrivalMetres || ((!o.MoveInterrupted || o.InterruptedByGame) && o.OffMetres <= CourseRules.WalkNearMetres),
                        "a walk arrives by its move, near its point, or at the rule's distance");
                if (o.Running && !o.TurnChanged && !o.Replaced && !(o.FlightEnded && step != CourseStep.Land && step != CourseStep.Walk))
                    Assert.True(judged == null || (step == CourseStep.Land && o.Seconds > CourseRules.LandingSeconds), "a stage under way waits, but for a stuck landing");
            }
        }

        public static void ExitGatherNeverHoldsPastItsWaitOrWithoutDescents()
        {
            var r = new Random(302);
            for (int n = 0; n < 20000; n++)
            {
                bool gathered = r.Next(2) == 0;
                int descending = r.Next(4);
                double waited = r.NextDouble() * 12.0;
                bool hold = ExitGather.Hold(gathered, descending, waited);
                Assert.True(!hold || (gathered && descending > 0 && waited <= ExitGather.MaxWaitSeconds), "held only while gathered, descending and within the wait");
                float? height = r.Next(5) == 0 ? (float?)null : F(r, 0f, 9f);
                bool down = ExitGather.ShouldDescend(height, .5f);
                Assert.True(down == (height.HasValue && height.Value > .5f + ExitGather.Tolerance), "descends exactly when above the minimum hover");
            }
        }

        public static void ARoundClockCompletesOneRoundPerSixSecondsOfRealTimePlayAndCountsNoGap()
        {
            // Frames of random length; random gaps outside real time (pause, turn-based) add nothing.
            var r = new Random(303);
            for (int trial = 0; trial < 200; trial++)
            {
                double now = 1000.0, played = 0.0;
                var clock = new RoundClock(now);
                int rounds = 0;
                for (int f = 0; f < 2000; f++)
                {
                    float delta = F(r, .005f, .05f);
                    now += delta;
                    played += delta;
                    if (r.Next(200) == 0) now += F(r, 1f, 30f); // a pause or turn-based stretch
                    float? done = clock.Tick(now, delta, F(r, 0f, .2f), r.Next(2) == 0, 9f);
                    if (done.HasValue)
                    {
                        rounds++;
                        Assert.True(done.Value >= 0f, "a round's airborne metres are never negative");
                    }
                }
                int expected = (int)Math.Floor(played / RoundClock.RoundSeconds);
                Assert.True(Math.Abs(rounds - expected) <= 1, "rounds follow real-time play only: " + rounds + " vs " + expected);
            }
        }

        public static void AFailedManeuverStaysLockedUntilItsUnitCompletesARound()
        {
            var r = new Random(304);
            var keys = new[] { "sharp", "reversal", "steep" };
            var units = new[] { "a", "b", "c" };
            for (int trial = 0; trial < 500; trial++)
            {
                var lockout = new ManeuverLockout();
                var model = new Dictionary<string, HashSet<string>>();
                foreach (string u in units) model[u] = new HashSet<string>();
                for (int e = 0; e < 60; e++)
                {
                    string u = units[r.Next(units.Length)];
                    int what = r.Next(10);
                    if (what < 5) { string k = keys[r.Next(keys.Length)]; lockout.Fail(u, k); model[u].Add(k); }
                    else if (what < 8) { lockout.RoundCompleted(u); model[u].Clear(); }
                    else if (what == 8) { lockout.Clear(u); model[u].Clear(); }
                    else { lockout.Clear(); foreach (var s in model.Values) s.Clear(); }
                    foreach (string v in units)
                        foreach (string k in keys)
                            Assert.True(lockout.HasFailed(v, k) == model[v].Contains(k), "locked exactly until the unit's round completes or combat clears it");
                }
            }
        }

        public static void AWingHitDropsTenFeetOrTouchesDownAndNeverRisesOrDipsUnderTheMinimum()
        {
            var r = new Random(305);
            for (int n = 0; n < 20000; n++)
            {
                float height = F(r, .5f, 9f), minimum = .5f;
                bool available = r.Next(8) != 0, success = r.Next(2) == 0;
                WingHitOutcome outcome = WingHitRules.Outcome(available, success, height, minimum, out float dropTo);
                if (!available) Assert.True(outcome == WingHitOutcome.CannotCheck, "no modifier: no check");
                else if (success) Assert.True(outcome == WingHitOutcome.StaysAloft && dropTo == height, "a success keeps the height");
                else if (outcome == WingHitOutcome.Drops) Assert.True(Math.Abs(height - dropTo - WingHitRules.DropMetres) < 1e-4f && dropTo >= minimum, "drops exactly 10 ft, still above the minimum");
                else Assert.True(outcome == WingHitOutcome.TouchesDown && height - WingHitRules.DropMetres < minimum, "touches down only when 10 ft lower is under the minimum");
                bool applies = WingHitRules.Applies(r.Next(2) == 0, r.Next(2) == 0, r.Next(2) == 0, r.Next(2) == 0, r.Next(3) - 1);
                Assert.True(WingHitRules.Consequence(outcome, dropTo) != null, "every outcome of a check is logged");
                _ = applies;
            }
            Assert.True(!WingHitRules.Applies(true, true, true, true, 5), "a flyer bound to the spell is exempt");
            Assert.True(!WingHitRules.Applies(true, true, false, true, 0), "zero damage rolls nothing");
        }

        public static void APinnedTeleportPointIsNeverOutOfRangeInThreeDimensions()
        {
            var r = new Random(306);
            for (int n = 0; n < 20000; n++)
            {
                float range = F(r, 3f, 40f), flat = F(r, 0f, 45f), casterY = F(r, -5f, 15f), floorY = F(r, -5f, 15f);
                float highest = PointTeleportReach.HighestArrival(range, flat, casterY, floorY);
                if (flat >= range) { Assert.True(float.IsPositiveInfinity(highest), "a floor point out of range is the game's to refuse"); continue; }
                float dy = floorY + highest - casterY;
                Assert.True(Math.Abs(Math.Sqrt(flat * flat + dy * dy) - range) < 1e-2, "the highest arrival is on the range's sphere");
                float lower = highest - F(r, .01f, 3f);
                float dz = floorY + lower - casterY;
                if (dz >= 0f) Assert.True(Math.Sqrt(flat * flat + dz * dz) <= range + 1e-3, "anything lower (still above the caster) is in range");
            }
        }

        public static void ADeadlineCountsOnlyTheGameTimePassed()
        {
            var r = new Random(307);
            for (int n = 0; n < 5000; n++)
            {
                double start = r.NextDouble() * 1000.0, seconds = r.NextDouble() * 10.0;
                var d = new GameDeadline(start, seconds);
                double played = 0.0, now = start;
                while (played < seconds * 2)
                {
                    double step = r.NextDouble() * .1;
                    if (r.Next(3) != 0) { now += step; played += step; } // a paused frame adds nothing to the game clock
                    Assert.True(d.Passed(now) == (played > seconds), "passed exactly when its game time has run");
                }
            }
        }
    }
}
