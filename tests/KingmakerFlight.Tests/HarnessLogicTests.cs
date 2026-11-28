using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The runtime harness's pure logic (linked from tools/RuntimeHarness): key presses, check rules, teardown plan.</summary>
    public static class HarnessLogicTests
    {
        /// <summary>A desktop whose foreground can move; records the recipient and direction of every injected event.</summary>
        private sealed class FakeDesktop
        {
            public int Foreground = Game;
            public const int Game = 100;
            public const int Other = 200;
            public readonly List<string> Delivered = new List<string>();

            public bool SendPair()
            {
                // One injection call: both events reach whatever holds the foreground at that instant.
                Delivered.Add(Foreground + ":down");
                Delivered.Add(Foreground + ":up");
                return true;
            }
        }

        public static void APressGoesWhollyToTheGameOrNotAtAll()
        {
            var desktop = new FakeDesktop();
            var first = new KeyPress(() => desktop.Foreground, FakeDesktop.Game, desktop.SendPair);
            Assert.True(first.Press(), "sent while the game holds the foreground");
            Assert.Equal(FakeDesktop.Game, first.Recipient.Value, "recipient recorded");

            desktop.Foreground = FakeDesktop.Other; // focus moves to another application
            var second = new KeyPress(() => desktop.Foreground, FakeDesktop.Game, desktop.SendPair);
            Assert.True(!second.Press(), "nothing sent once another application holds the foreground");

            Assert.Equal(2, desktop.Delivered.Count, "exactly one down/up pair delivered");
            Assert.True(desktop.Delivered.TrueForAll(e => e.StartsWith(FakeDesktop.Game + ":")), "every event went to the game: " + string.Join(",", desktop.Delivered));
        }

        public static void APressIsSentOnce()
        {
            var desktop = new FakeDesktop();
            var press = new KeyPress(() => desktop.Foreground, FakeDesktop.Game, desktop.SendPair);
            press.Press();
            Assert.True(!press.Press(), "a second send of the same press is refused");
            Assert.Equal(2, desktop.Delivered.Count, "one pair");
        }

        public static void ReachedAltitudeNeedsAnAcceptedTransitionAndAMeasurement()
        {
            Assert.True(ScenarioChecks.ReachedAltitude(null, 3.01f, 3f), "accepted and measured");
            Assert.True(!ScenarioChecks.ReachedAltitude("refused", 3f, 3f), "a refused transition fails even if the unit happens to be there");
            Assert.True(!ScenarioChecks.ReachedAltitude(null, null, 3f), "no ground measurement fails");
            Assert.True(!ScenarioChecks.ReachedAltitude(null, 6f, 3f), "an ineffective adjustment (still at 6 m) fails");
        }

        public static void GroundedNeedsAMeasurement()
        {
            Assert.True(ScenarioChecks.Grounded(0f, 0.02f), "grounded");
            Assert.True(!ScenarioChecks.Grounded(0f, null), "missing surface measurement fails");
            Assert.True(!ScenarioChecks.Grounded(null, 0f), "missing carrier fails");
            Assert.True(!ScenarioChecks.Grounded(3f, 0f), "carrier still raised fails");
        }

        public static void GroundedMoveNeedsGroundHitsAMoveAndAStop()
        {
            Assert.True(ScenarioChecks.GroundedMove(true, true, 40, 0, 0.02f, 2.4f, 0.2f, 0f), "good move");
            Assert.True(!ScenarioChecks.GroundedMove(false, true, 40, 0, 0.02f, 2.4f, 0.2f, 0f), "never moved");
            Assert.True(!ScenarioChecks.GroundedMove(true, false, 40, 0, 0.02f, 2.4f, 0.2f, 0f), "never stopped");
            Assert.True(!ScenarioChecks.GroundedMove(true, true, 40, 3, 0.02f, 2.4f, 0.2f, 0f), "frames without a ground hit");
            Assert.True(!ScenarioChecks.GroundedMove(true, true, 2, 0, 0.02f, 2.4f, 0.2f, 0f), "too few samples");
            Assert.True(!ScenarioChecks.GroundedMove(true, true, 40, 0, 0.5f, 2.4f, 0.2f, 0f), "left the surface");
        }

        public static void HoldNeedsAnIdleUnitThatStaysPutAtTheMeasuredAltitude()
        {
            Assert.True(ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f), "stable idle hold");
            Assert.True(!ScenarioChecks.Hold(200, false, 0.3f, 0.3f, 0f, 3f, 3f, 0f, 3f, 3f), "entity and view drifting together horizontally");
            Assert.True(!ScenarioChecks.Hold(200, true, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f), "moving during the hold");
            Assert.True(!ScenarioChecks.Hold(0, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f), "no samples");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, null, null, 0f, 3f, 3f), "height above the surface not measured");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 2.5f, 3f, 0f, 3f, 3f), "sank below the altitude");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, null, 3f), "not owned");
        }

        public static void SweepNeedsEveryLabelledPointMeasured()
        {
            var points = new List<ScenarioChecks.SweepPoint>
            {
                new ScenarioChecks.SweepPoint { Label = 1f, MeasuredAboveSurface = 1.0f, FlyerReaches = true, ReferenceReaches = true },
                new ScenarioChecks.SweepPoint { Label = 8f, MeasuredAboveSurface = 8.0f, FlyerReaches = false, ReferenceReaches = false },
            };
            Assert.True(ScenarioChecks.SweepMeasured(points, new[] { 1f, 8f }), "measured");
            Assert.True(ScenarioChecks.ReachChangesWithAltitude(points), "reach changes");

            points[1].Refusal = "outside limits";
            Assert.True(!ScenarioChecks.SweepMeasured(points, new[] { 1f, 8f }), "a refused point fails");
            points[1].Refusal = null;
            points[1].MeasuredAboveSurface = 1.0f;
            Assert.True(!ScenarioChecks.SweepMeasured(points, new[] { 1f, 8f }), "a point measured at the wrong height fails");
            Assert.True(!ScenarioChecks.SweepMeasured(points, new[] { 1f, 8f, 4f }), "a missing label fails");

            points[1].ReferenceReaches = null;
            Assert.True(!ScenarioChecks.ReachChangesWithAltitude(points), "an unanswered direction fails");
        }

        public static void AreaUnloadMustBeACompletedRestoreOfThisUnit()
        {
            var restored = new List<string> { "12:00:01.000 released abc altitude=0 (AreaUnloading)" };
            Assert.True(ScenarioChecks.AreaUnloadReleased(restored, "abc", true, 0f, false), "restored this unit");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(restored, "other", true, 0f, false), "another unit's release does not count");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(restored, "abc", false, 0f, false), "the unit was never airborne");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(new List<string>(), "abc", true, 0f, false), "no release event since the reload");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(restored, "abc", true, null, false), "reloaded carrier not measured");
            var discarded = new List<string> { "12:00:01.000 released abc altitude=3 (AreaUnloading; entity gone, nothing written)" };
            Assert.True(!ScenarioChecks.AreaUnloadReleased(discarded, "abc", true, 0f, false), "a discard-only event is not a restoration");
            var pending = new List<string> { "12:00:01.000 release-pending abc altitude=0 (AreaUnloading; placement failed: x)" };
            Assert.True(!ScenarioChecks.AreaUnloadReleased(pending, "abc", true, 0f, false), "a pending release is not a restoration");
        }

        public static void TeardownSucceedsOnlyWhenEverythingIsMeasuredAndReleased()
        {
            Assert.True(ScenarioChecks.TeardownSucceeded(0f, 0.01f, 0f, 0), "released and grounded");
            Assert.True(!ScenarioChecks.TeardownSucceeded(0f, 0.01f, 0f, 1), "a pending record is not success");
            Assert.True(!ScenarioChecks.TeardownSucceeded(0f, 0.01f, 3f, 0), "a raised view is not success");
            Assert.True(!ScenarioChecks.TeardownSucceeded(0.0005f, 0.01f, 0f, 0), "a nonzero carrier is not success");
            Assert.True(!ScenarioChecks.TeardownSucceeded(null, 0.01f, 0f, 0), "a failed measurement is not success");
            Assert.True(!ScenarioChecks.TeardownSucceeded(0f, 0.01f, 0f, null), "unknown ownership is not success");
        }

        public static void TeardownUndoesOnlyWhatTheHarnessOrProductOwns()
        {
            ScenarioChecks.TeardownActions foreign = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { ProductHoldsFlyer = false, HarnessCarrierWrite = null, CurrentCarrier = 1.5f });
            Assert.True(!foreign.LandThroughProduct && !foreign.RestoreHarnessCarrier, "an unowned foreign carrier is left alone");

            ScenarioChecks.TeardownActions harness = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { HarnessCarrierWrite = 1.25f, CurrentCarrier = 1.25f });
            Assert.True(harness.RestoreHarnessCarrier, "the harness's own carrier write is undone");

            ScenarioChecks.TeardownActions overwritten = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { HarnessCarrierWrite = 1.25f, CurrentCarrier = 1.2500001f });
            Assert.True(!overwritten.RestoreHarnessCarrier, "a carrier someone else changed since is left alone");

            ScenarioChecks.TeardownActions disabled = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { HarnessDisabledProduct = true, ProductHoldsFlyer = false });
            Assert.True(disabled.ReEnableProduct && !disabled.LandThroughProduct, "a product the harness disabled is re-enabled");

            ScenarioChecks.TeardownActions paused = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { HarnessPaused = true });
            Assert.True(paused.Unpause, "a pause the harness caused is undone");

            ScenarioChecks.TeardownActions owned = ScenarioChecks.PlanTeardown(new ScenarioChecks.TeardownState { ProductHoldsFlyer = true, CurrentCarrier = 3f });
            Assert.True(owned.LandThroughProduct && !owned.RestoreHarnessCarrier && !owned.Unpause, "product altitude goes through the product; pause untouched unless the harness paused");
        }
    }
}
