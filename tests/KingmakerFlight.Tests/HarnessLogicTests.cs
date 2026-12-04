using System;
using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The runtime harness's pure logic (linked from tools/RuntimeHarness): key presses, check rules, teardown plan.</summary>
    public static class HarnessLogicTests
    {
        /// <summary>A desktop of windows owned by processes; records which window receives every posted event.</summary>
        private sealed class FakeDesktop
        {
            public const int Game = 100;
            public const int Other = 200;
            public static readonly IntPtr GameWindow = new IntPtr(11);
            public static readonly IntPtr OtherWindow = new IntPtr(22);
            public IntPtr Foreground = GameWindow;
            public IntPtr GameMainWindow = GameWindow;
            public Action BeforePost;
            public readonly List<string> Delivered = new List<string>();

            public int Owner(IntPtr window) => window == GameWindow ? Game : window == OtherWindow ? Other : 0;

            /// <summary>When set, the key-up of the next press is refused after its key-down was queued.</summary>
            public bool RefuseNextUp;

            public int PostEvents(IntPtr window)
            {
                BeforePost?.Invoke(); // focus may move between the check and the dispatch
                Delivered.Add(Owner(window) + ":down");
                if (RefuseNextUp)
                {
                    RefuseNextUp = false;
                    return 1;
                }

                Delivered.Add(Owner(window) + ":up");
                return 2;
            }

            public KeyPress Press() => new KeyPress(() => GameMainWindow, Owner, Game, PostEvents, () => Foreground == GameWindow);
        }

        public static void IsolationChecksActualDestinationsOnPathBoundaries()
        {
            const string low = @"D:\Profile\AppData\LocalLow";
            const string ev = @"C:\Lab\evidence\native\r1";
            const string prof = @"C:\Lab\runtime-profiles\r1";
            Assert.Null(ScenarioChecks.IsolationMismatch(low + @"\KMFlightTest\Pathfinder Kingmaker", ev + @"\player.log", low, "KMFlightTest", "Pathfinder Kingmaker", ev, prof, prof + @"\Saved Games", prof + @"\Areas"), "a correct layout");
            Assert.True(ScenarioChecks.IsolationMismatch(low + @"\Owlcat Games\Pathfinder Kingmaker", ev + @"\player.log", low, "KMFlightTest", "Pathfinder Kingmaker", ev, prof, prof + @"\Saved Games", prof + @"\Areas") != null, "the owner's profile accepted");
            Assert.True(ScenarioChecks.IsolationMismatch(low + @"\KMFlightTest\Pathfinder Kingmaker2", ev + @"\player.log", low, "KMFlightTest", "Pathfinder Kingmaker", ev, prof, prof + @"\Saved Games", prof + @"\Areas") != null, "a name-prefixed profile accepted");
            Assert.True(ScenarioChecks.IsolationMismatch(low + @"\KMFlightTest\Pathfinder Kingmaker", ev + @"-other\player.log", low, "KMFlightTest", "Pathfinder Kingmaker", ev, prof, prof + @"\Saved Games", prof + @"\Areas") != null, "a log outside the evidence accepted");
            Assert.True(ScenarioChecks.IsolationMismatch(low + @"\KMFlightTest\Pathfinder Kingmaker", ev + @"\player.log", low, "KMFlightTest", "Pathfinder Kingmaker", ev, prof, prof + @"x\Saved Games", prof + @"\Areas") != null, "saves in a sibling-prefixed directory accepted");
        }

        public static void APartiallyPostedPressFailsAndIsNeverNotRun()
        {
            var desktop = new FakeDesktop { RefuseNextUp = true };
            KeyPress press = desktop.Press();
            Assert.True(!press.Press(), "a partial press reported as sent");
            Assert.True(press.Partial && press.EventsPosted == 1, "partial dispatch not recorded");
            Assert.Equal("fail", press.Status, "partial status");
            Assert.Equal(FakeDesktop.Game, press.RecipientProcess.Value, "recipient of the posted event");
            Assert.True(!press.Press(), "a partial press was retried");
            Assert.Equal(1, desktop.Delivered.Count, "events");
        }

        public static void ZeroDispatchIsNotRunAndFocusIsObservedPerPress()
        {
            var none = new FakeDesktop { GameMainWindow = IntPtr.Zero };
            KeyPress skipped = none.Press();
            skipped.Press();
            Assert.Equal("not_run", skipped.Status, "zero events");
            Assert.Equal(0, none.Delivered.Count, "nothing delivered");

            var desktop = new FakeDesktop();
            KeyPress first = desktop.Press();
            first.Press();
            desktop.Foreground = FakeDesktop.OtherWindow; // focus changes between presses
            KeyPress second = desktop.Press();
            second.Press();
            Assert.True(first.ForegroundAtPress == true && second.ForegroundAtPress == false, "foreground not observed per press");
            Assert.True(first.Status == "pass" && second.Status == "pass", "both presses dispatched to the game window");
            Assert.True(desktop.Delivered.TrueForAll(e => e.StartsWith(FakeDesktop.Game + ":")), "an event left the game window");
        }

        public static void TheHarnessUndoesOnlyChangesItInitiatedAndThatStillStand()
        {
            var pause = new HarnessChange<bool>();
            Assert.True(!pause.ShouldUndo(true) && !pause.ShouldUndo(false), "an external change (harness never changed it) would be undone");

            pause.Record(false, true); // the harness paused; interrupted right after
            Assert.True(pause.ShouldUndo(true) && !pause.Before, "a standing harness change is not undone to its observed value");
            Assert.True(!pause.ShouldUndo(false), "a value someone else set afterwards would be overwritten");

            pause.Record(true, false); // second toggle back by the harness
            Assert.True(!pause.Before, "the first observed starting value was replaced");
            pause.Settled();
            Assert.True(!pause.ShouldUndo(false) && !pause.ShouldUndo(true), "a settled change is undone");

            var activation = new HarnessChange<bool>();
            activation.Record(true, false); // the harness disabled the product
            Assert.True(activation.ShouldUndo(false) && activation.Before, "interrupted disable not restored to enabled");
        }

        public static void APressIsPostedToTheGameWindowWhateverTheFocusDoes()
        {
            var desktop = new FakeDesktop();
            desktop.BeforePost = () => desktop.Foreground = FakeDesktop.OtherWindow; // focus moves after the check
            KeyPress first = desktop.Press();
            Assert.True(first.Press(), "posted");
            Assert.Equal(FakeDesktop.Game, first.RecipientProcess.Value, "recipient recorded");

            desktop.Foreground = FakeDesktop.OtherWindow; // another application holds the focus throughout
            KeyPress second = desktop.Press();
            Assert.True(second.Press(), "still posted to the game's own window");

            Assert.Equal(4, desktop.Delivered.Count, "two down/up pairs");
            Assert.True(desktop.Delivered.TrueForAll(e => e.StartsWith(FakeDesktop.Game + ":")), "every event went to the game: " + string.Join(",", desktop.Delivered));
        }

        public static void APressIsNotSentWithoutAGameWindow()
        {
            var desktop = new FakeDesktop { GameMainWindow = IntPtr.Zero };
            Assert.True(!desktop.Press().Press(), "no window, nothing sent");
            desktop.GameMainWindow = FakeDesktop.OtherWindow; // a handle that does not belong to the game
            Assert.True(!desktop.Press().Press(), "a foreign window is never addressed");
            Assert.Equal(0, desktop.Delivered.Count, "nothing delivered");
        }

        public static void APressIsSentOnce()
        {
            var desktop = new FakeDesktop();
            KeyPress press = desktop.Press();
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

        public static void AirborneMoveNeedsTheCarrierHeightOnEverySampledFrameAndOwnership()
        {
            Assert.True(ScenarioChecks.AirborneMove(true, true, 40, 0, 0.03f, 2.8f, 0.2f, 0f, true), "a good airborne move failed");
            Assert.True(!ScenarioChecks.AirborneMove(true, true, 40, 0, 0.4f, 2.8f, 0.2f, 0f, true), "a move that sank or rose passed");
            Assert.True(!ScenarioChecks.AirborneMove(true, true, 40, 2, 0.03f, 2.8f, 0.2f, 0f, true), "frames without ground passed");
            Assert.True(!ScenarioChecks.AirborneMove(true, true, 40, 0, 0.03f, 2.8f, 0.2f, 0.5f, true), "a changed carrier passed");
            Assert.True(!ScenarioChecks.AirborneMove(true, true, 40, 0, 0.03f, 2.8f, 0.2f, 0f, false), "lost ownership passed");
            Assert.True(!ScenarioChecks.AirborneMove(false, false, 40, 0, 0f, 0f, 3f, 0f, true), "no movement passed");
            Assert.True(!ScenarioChecks.AirborneMove(true, true, 3, 0, 0.03f, 2.8f, 0.2f, 0f, true), "too few samples passed");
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

        public static void TheRunProfileMustBeThisLabsProfileForThisRun()
        {
            const string data = @"C:\Lab\game-copy\PathfinderKingmaker\Kingmaker_Data";
            Assert.True(ScenarioChecks.RunProfileMismatch(@"C:\Lab\runtime-profiles\run-1", "run-1", data) == null, "this lab, this run");
            Assert.True(ScenarioChecks.RunProfileMismatch(@"D:\Other\runtime-profiles\run-1", "run-1", data) != null, "a correctly named run under another lab is refused");
            Assert.True(ScenarioChecks.RunProfileMismatch(@"C:\Lab\runtime-profiles\run-2", "run-1", data) != null, "another run's profile is refused");
            Assert.True(ScenarioChecks.RunProfileMismatch(@"C:\Lab\runtime-profiles\run-1", "run-1", @"C:\Games\Kingmaker\Kingmaker_Data") != null, "a game outside a lab copy is refused");
            Assert.True(ScenarioChecks.RunProfileMismatch(@"C:\Lab\runtime-profiles\..", "..", data) != null, "a traversing run id is refused");
        }

        public static void TheHarnessUndoesOnlyItsOwnExactCarrierWrite()
        {
            Assert.True(ScenarioChecks.HarnessCarrierIsOurs(1.25f, 1.25f), "its own write is undone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(1.25f, 1.2500001f), "a carrier someone else changed since is left alone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(null, 1.5f), "an unowned foreign carrier is left alone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(1.25f, null), "an unreadable carrier is left alone");
        }

        public static void TheDeadlineProofNeedsAnActiveParticipantAndAGroundedTeardown()
        {
            Assert.True(ScenarioChecks.DeadlineReleased(1, 3f, true), "airborne at expiry, released after");
            Assert.True(!ScenarioChecks.DeadlineReleased(0, 0f, true), "nothing active at expiry proves nothing");
            Assert.True(!ScenarioChecks.DeadlineReleased(null, 3f, true), "an unread expiry state proves nothing");
            Assert.True(!ScenarioChecks.DeadlineReleased(1, 3f, false), "a teardown that did not ground fails");
        }
    }
}
