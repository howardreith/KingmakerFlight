using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The runtime harness's pure logic (linked from tools/RuntimeHarness): key pairing and check rules.</summary>
    public static class HarnessLogicTests
    {
        private sealed class FakeKeyboard
        {
            public bool Foreground = true;
            public int Downs;
            public int Ups;

            public bool Send(bool down)
            {
                if (down) Downs++;
                else Ups++;
                return true;
            }
        }

        public static void KeyUpIsSentEvenAfterFocusMovesAway()
        {
            var keyboard = new FakeKeyboard();
            var press = new KeyPress(() => keyboard.Foreground, keyboard.Send);

            Assert.True(press.Down(), "down sent while foreground");
            keyboard.Foreground = false;
            press.Up();

            Assert.Equal(1, keyboard.Downs, "one down");
            Assert.Equal(1, keyboard.Ups, "the up still went out");
            Assert.True(press.Balanced, "balanced");
        }

        public static void CancellingAPressReleasesTheKey()
        {
            var keyboard = new FakeKeyboard();
            using (var press = new KeyPress(() => keyboard.Foreground, keyboard.Send))
            {
                press.Down();
                // cancelled here: Dispose runs from the iterator's finally
            }

            Assert.Equal(1, keyboard.Ups, "released on disposal");
        }

        public static void NoKeyEventsWithoutTheForeground()
        {
            var keyboard = new FakeKeyboard { Foreground = false };
            var press = new KeyPress(() => keyboard.Foreground, keyboard.Send);

            Assert.True(!press.Down(), "down refused");
            press.Up();
            press.Dispose();

            Assert.Equal(0, keyboard.Downs + keyboard.Ups, "nothing sent at all");
            Assert.True(press.Balanced, "balanced");
        }

        public static void ReachedAltitudeNeedsAnAcceptedTransitionAndAMeasurement()
        {
            Assert.True(ScenarioChecks.ReachedAltitude(null, 3.01f, 3f), "accepted and measured");
            Assert.True(!ScenarioChecks.ReachedAltitude("refused", 3f, 3f), "a refused takeoff fails even if the unit happens to be there");
            Assert.True(!ScenarioChecks.ReachedAltitude(null, null, 3f), "no ground measurement fails");
            Assert.True(!ScenarioChecks.ReachedAltitude(null, 0f, 3f), "a no-op transition fails");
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

        public static void HoldNeedsAnIdleSampledUnitAtTheOwnedAltitude()
        {
            Assert.True(ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f), "stable idle hold");
            Assert.True(!ScenarioChecks.Hold(200, true, 0f, 0f, 0f, 3f, 3f), "moving during the hold");
            Assert.True(!ScenarioChecks.Hold(0, false, 0f, 0f, 0f, 3f, 3f), "no samples");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, null, 3f), "not owned");
            Assert.True(!ScenarioChecks.Hold(200, false, 0.2f, 0f, 0f, 3f, 3f), "drift");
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

        public static void AreaUnloadReleaseMustNameThisUnitAfterTheReload()
        {
            var events = new List<string> { "12:00:01.000 released abc altitude=3 (AreaUnloading)" };
            Assert.True(ScenarioChecks.AreaUnloadReleased(events, "abc", true, 0f, false), "released this unit");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(events, "other", true, 0f, false), "another unit's release does not count");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(events, "abc", false, 0f, false), "the unit was never airborne");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(new List<string>(), "abc", true, 0f, false), "no release event since the reload");
            Assert.True(!ScenarioChecks.AreaUnloadReleased(events, "abc", true, null, false), "reloaded carrier not measured");
        }
    }
}
