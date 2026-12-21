using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The runtime harness's pure logic (linked from tools/RuntimeHarness): key presses, check rules, teardown plan.</summary>
    public static class HarnessLogicTests
    {
        public static void AnEndingAttackTurnCannotSupplyTheNextPrice()
        {
            Assert.True(ScenarioChecks.PriceReady(true, true, false, 12f), "ready on the flyer");
            Assert.True(!ScenarioChecks.PriceReady(false, true, false, 12f), "stale controller");
            Assert.True(!ScenarioChecks.PriceReady(true, false, false, 12f), "owner ending the turn");
            Assert.True(!ScenarioChecks.PriceReady(true, true, true, 12f), "approach still moving");
            Assert.True(!ScenarioChecks.PriceReady(true, true, false, 36.576f), "full time on the previous turn");
        }

        public static void ColdCrossingCannotPassOnItsEndpointAlone()
        {
            Assert.True(ScenarioChecks.ColdPassage(15, 3, .05f, .02f, .4f, true), "through the light");
            Assert.True(!ScenarioChecks.ColdPassage(15, 0, 0, 0, 0, true), "no footprint beneath the measured light");
            Assert.True(!ScenarioChecks.ColdPassage(15, 1, 0, 0, .6f, true), "detour despite one good sample");
            Assert.True(!ScenarioChecks.ColdPassage(15, 1, .051f, .01f, 0, true), "one height jump");
            Assert.True(!ScenarioChecks.ColdPassage(15, 1, 0, .051f, 0, true), "rim miss");
            Assert.True(!ScenarioChecks.ColdPassage(15, 1, 0, 0, 0, false), "lost support or ownership");
            Assert.True(!ScenarioChecks.ColdPassage(1, 1, 0, 0, 0, true), "only one frame");
        }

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
            Assert.True(!ScenarioChecks.Grounded(0.001f, 0f), "a 0.001 m carrier is another writer's value, not ground");
            Assert.True(!ScenarioChecks.Grounded(-0.001f, 0f), "a negative carrier is not ground");
            Assert.True(!ScenarioChecks.Grounded(float.NaN, 0f), "a NaN carrier is not ground");
            Assert.True(ScenarioChecks.Grounded(0f, 0.09f), "the position keeps its geometric tolerance");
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
            Assert.True(!ScenarioChecks.GroundedMove(true, true, 40, 0, 0.02f, 2.4f, 0.2f, 0.001f), "a 0.001 m carrier seen during the move fails");
            Assert.True(!ScenarioChecks.GroundedMove(true, true, 40, 0, 0.02f, 2.4f, 0.2f, float.NaN), "a NaN carrier seen during the move fails");
        }

        public static void HoldNeedsAnIdleUnitThatStaysPutAtTheMeasuredAltitude()
        {
            Assert.True(ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, Idle), "stable idle hold");
            Assert.True(!ScenarioChecks.Hold(200, false, 0.3f, 0.3f, 0f, 3f, 3f, 0f, 3f, 3f, Idle), "entity and view drifting together horizontally");
            Assert.True(!ScenarioChecks.Hold(200, true, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, Idle), "moving during the hold");
            Assert.True(!ScenarioChecks.Hold(0, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, Idle), "no samples");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, null, null, 0f, 3f, 3f, Idle), "height above the surface not measured");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 2.5f, 3f, 0f, 3f, 3f, Idle), "sank below the altitude");
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, null, 3f, Idle), "not owned");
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
            Assert.True(!ScenarioChecks.AreaUnloadReleased(restored, "abc", true, 0.001f, false), "a 0.001 m reloaded carrier is not ground");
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
            Assert.True(ScenarioChecks.HarnessCarrierIsOurs(1.25f, 1.25f, false), "its own write is undone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(1.25f, 1.2500001f, false), "a carrier someone else changed since is left alone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(null, 1.5f, false), "an unowned foreign carrier is left alone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(1.25f, null, false), "an unreadable carrier is left alone");
            Assert.True(!ScenarioChecks.HarnessCarrierIsOurs(1.25f, 1.25f, true), "an active native writer holding exactly the harness's value is left alone");
        }

        public static void TheLoaderUnloadNeedsTheCallbackAndAGroundedReleasedInertProduct()
        {
            Assert.True(ScenarioChecks.UnloadLanded(true, 0f, 0.01f, 0f, 0, false), "unloaded, grounded and released");
            Assert.True(!ScenarioChecks.UnloadLanded(false, 0f, 0.01f, 0f, 0, false), "a refused unload fails");
            Assert.True(!ScenarioChecks.UnloadLanded(null, 0f, 0.01f, 0f, 0, false), "a callback that threw or never ran fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, 0.001f, 0.01f, 0f, 0, false), "a 0.001 m carrier after unload fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, 0f, 3f, 0f, 0, false), "an entity left above its surface fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, 0f, 0.01f, 3f, 0, false), "a view left off the entity fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, 0f, 0.01f, 0f, 1, false), "a product record after unload fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, 0f, 0.01f, 0f, 0, true), "a product still accepting flight fails");
            Assert.True(!ScenarioChecks.UnloadLanded(true, null, 0.01f, 0f, 0, false), "an unmeasured carrier fails");
        }

        public static void UnityCompanyIdentityMustBeExactlyTheTestCompany()
        {
            Assert.Null(ScenarioChecks.CompanyMismatch("KMFlightTest", "KMFlightTest"), "the test company");
            Assert.True(ScenarioChecks.CompanyMismatch("Owlcat Games", "KMFlightTest") != null, "the owner's company accepted");
            Assert.True(ScenarioChecks.CompanyMismatch("kmflighttest", "KMFlightTest") != null, "a case variant accepted");
            Assert.True(ScenarioChecks.CompanyMismatch("KMFlightTest2", "KMFlightTest") != null, "a prefixed name accepted");
            Assert.True(ScenarioChecks.CompanyMismatch(null, "KMFlightTest") != null, "an unread identity accepted");
            Assert.True(ScenarioChecks.CompanyMismatch("", "") != null, "an empty expectation accepted");
        }

        public static void TheFixtureSaveIsCertifiedOnlyForExactlyOneNewManualSave()
        {
            const string prof = @"C:\Lab\runtime-profiles\r1";
            string folder = prof + @"\Saved Games";
            string old = folder + @"\Auto_1.zks";
            string first = folder + @"\Manual_1_FLIGHT_FIXTURE_DATA.zks";
            string second = folder + @"\Manual_2_FLIGHT_FIXTURE_DATA.zks";
            List<string> added = ScenarioChecks.NewFiles(new[] { old }, new[] { old, first });
            Assert.Equal(1, added.Count, "one new file");
            Assert.True(ScenarioChecks.FixtureSaveCertified(added, first, prof), "exactly one new manual save, observed");
            Assert.True(!ScenarioChecks.FixtureSaveCertified(ScenarioChecks.NewFiles(new[] { old }, new[] { old, first, second }), first, prof), "a second save from another attempt fails");
            Assert.True(!ScenarioChecks.FixtureSaveCertified(ScenarioChecks.NewFiles(new[] { old }, new[] { old }), null, prof), "no new save fails");
            Assert.True(!ScenarioChecks.FixtureSaveCertified(added, second, prof), "the observed file must be the new file");
            Assert.True(!ScenarioChecks.FixtureSaveCertified(added, first, @"C:\Lab\runtime-profiles\r2"), "a save outside the run profile fails");
            string auto = folder + @"\Auto_2.zks";
            Assert.True(!ScenarioChecks.FixtureSaveCertified(ScenarioChecks.NewFiles(new[] { old }, new[] { old, auto }), auto, prof), "a non-manual save fails");
            Assert.True(ScenarioChecks.IsFixtureManualSave(first) && !ScenarioChecks.IsFixtureManualSave(auto), "manual fixture save names");
        }

        public static void WindowInputPassesOnlyWithBothPressesInTheForegroundToggledAndBack()
        {
            var desktop = new FakeDesktop();
            KeyPress first = desktop.Press();
            first.Press();
            KeyPress second = desktop.Press();
            second.Press();
            Assert.Equal("pass", WindowInputVerdict.Classify(first, second, FakeDesktop.Game, false, true, false), "complete, focused, toggled and back");
            Assert.Equal("fail", WindowInputVerdict.Classify(first, null, FakeDesktop.Game, false, null, null), "progress recorded after the first dispatch");
            Assert.Equal("fail", WindowInputVerdict.Classify(first, second, FakeDesktop.Game, false, true, null), "progress recorded after the second dispatch");
            Assert.Equal("fail", WindowInputVerdict.Classify(first, second, FakeDesktop.Game, false, true, true), "the second press did not toggle back");
            Assert.Equal("fail", WindowInputVerdict.Classify(first, second, FakeDesktop.Game, false, false, false), "the first press did not toggle");
            Assert.Equal("fail", WindowInputVerdict.Classify(first, second, FakeDesktop.Other, false, true, false), "presses addressed to another process");

            var unfocused = new FakeDesktop();
            KeyPress a = unfocused.Press();
            a.Press();
            unfocused.Foreground = FakeDesktop.OtherWindow; // the second press is dispatched without the foreground
            KeyPress b = unfocused.Press();
            b.Press();
            Assert.Equal("fail", WindowInputVerdict.Classify(a, b, FakeDesktop.Game, false, true, false), "a press without the foreground is a fail, not not_run");

            var none = new FakeDesktop { GameMainWindow = IntPtr.Zero };
            KeyPress skipped = none.Press();
            skipped.Press();
            Assert.Equal("not_run", WindowInputVerdict.Classify(skipped, null, FakeDesktop.Game, false, null, null), "zero events dispatched");
            Assert.Equal("not_run", WindowInputVerdict.Classify(null, null, FakeDesktop.Game, false, null, null), "no press made");

            var partial = new FakeDesktop { RefuseNextUp = true };
            KeyPress half = partial.Press();
            half.Press();
            Assert.Equal("fail", WindowInputVerdict.Classify(half, null, FakeDesktop.Game, false, true, null), "a partial press fails");
        }

        public static void TheFirstPauseChangeStandsUntilTheSecondTransitionIsObserved()
        {
            // The harness records only its first change (false -> true); the second press is not recorded beforehand.
            var pause = new HarnessChange<bool>();
            pause.Record(false, true);
            // Second press dispatched but it did not toggle: the game is still paused by the harness's first press.
            Assert.True(pause.ShouldUndo(true) && !pause.Before, "the standing first change is undone to the captured value");
            // Second press toggled back (observed): the state is the captured value and nothing is left to undo.
            Assert.True(!pause.ShouldUndo(false), "a returned state is never overwritten");
        }

        public static void TheDeadlineProofNeedsAnActiveParticipantAndAGroundedTeardown()
        {
            Assert.True(ScenarioChecks.DeadlineReleased(1, 3f, true), "airborne at expiry, released after");
            Assert.True(!ScenarioChecks.DeadlineReleased(0, 0f, true), "nothing active at expiry proves nothing");
            Assert.True(!ScenarioChecks.DeadlineReleased(null, 3f, true), "an unread expiry state proves nothing");
            Assert.True(!ScenarioChecks.DeadlineReleased(1, 3f, false), "a teardown that did not ground fails");
        }
        private static readonly Dictionary<string, int> Idle = new Dictionary<string, int>();

        private const string EngineStanding = "ForcePlaceAboveGround <- Kingmaker.Controllers.Units.UnitMoveController.Tick";
        private const string EngineMove = "UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement";

        public static void HoldFailsOnAnyTracedWriterEvenWhenTheUnitStayedPut()
        {
            Assert.True(ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, Idle), "a stable hold with no traced writer");
            Assert.True(ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, null), "a hold stage that never traced a writer");
            var competing = new Dictionary<string, int> { [EngineStanding] = 1 };
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, competing), "a stable hold with a traced competing placement passed");
            var product = new Dictionary<string, int> { [ScenarioChecks.ProductPlacement] = 1 };
            Assert.True(!ScenarioChecks.Hold(200, false, 0f, 0f, 0f, 3f, 3f, 0f, 3f, 3f, product), "an idle hold expects no writer at all, the product's included");
        }

        public static void SweepWritersMustBeOnlyTheProductsPlacementOncePerAcceptedChange()
        {
            var clean = new Dictionary<string, int> { [ScenarioChecks.ProductPlacement] = 9 };
            Assert.True(ScenarioChecks.SweepWritersOnlyProduct(clean, 9), "only the product's placement, once per accepted change");
            var competing = new Dictionary<string, int> { [ScenarioChecks.ProductPlacement] = 9, [EngineMove] = 1 };
            Assert.True(!ScenarioChecks.SweepWritersOnlyProduct(competing, 9), "a sweep with a competing writer passed");
            Assert.True(!ScenarioChecks.SweepWritersOnlyProduct(new Dictionary<string, int> { [ScenarioChecks.ProductPlacement] = 8 }, 9), "fewer placements than accepted changes");
            Assert.True(!ScenarioChecks.SweepWritersOnlyProduct(Idle, 9), "no traced placement");
            Assert.True(!ScenarioChecks.SweepWritersOnlyProduct(null, 9), "no trace for the stage");
            Assert.True(!ScenarioChecks.SweepWritersOnlyProduct(clean, 0), "no accepted change proves nothing");
            Assert.Equal(0, ScenarioChecks.WriterCount(null, ScenarioChecks.ProductPlacement), "an untraced stage counts zero");
        }

        public static void ASameValueHandoffMustBeYieldedWithoutAWriteOrPlacement()
        {
            Assert.True(ScenarioChecks.HandoffYielded(true, 1, true, 0, false, 3f, 3f, Idle), "relinquished, value untouched, no placement");
            var placed = new Dictionary<string, int> { [ScenarioChecks.ProductPlacement] = 1 };
            Assert.True(!ScenarioChecks.HandoffYielded(true, 1, true, 0, false, 3f, 3f, placed), "a product placement during the handoff");
            Assert.True(!ScenarioChecks.HandoffYielded(true, 1, true, 1, true, 3f, 3f, Idle), "ownership kept over the native writer");
            Assert.True(!ScenarioChecks.HandoffYielded(true, 1, true, 0, false, 0f, 3f, Idle), "the carrier was restored (written) instead of left");
            Assert.True(!ScenarioChecks.HandoffYielded(true, 1, false, 0, false, 3f, 3f, Idle), "no native writer was acting: nothing was handed off");
            Assert.True(!ScenarioChecks.HandoffYielded(false, 1, true, 0, false, 3f, 3f, Idle), "never airborne");
            Assert.True(!ScenarioChecks.HandoffYielded(true, 0, true, 0, false, 3f, 3f, Idle), "not owned before the handoff");
            Assert.True(!ScenarioChecks.HandoffYielded(true, 1, true, null, false, 3f, 3f, Idle), "unread ownership");
        }

        public static void TheHarnessCarrierCleanupYieldsToAnActiveNativeWriter()
        {
            Assert.True(ScenarioChecks.HarnessCleanupYielded(false, 3f, 3f, true, 0f, 0.01f), "yielded while active, restored its own value afterwards");
            Assert.True(!ScenarioChecks.HarnessCleanupYielded(true, 3f, 3f, true, 0f, 0.01f), "the harness wrote over an active native writer");
            Assert.True(!ScenarioChecks.HarnessCleanupYielded(false, 0f, 3f, true, 0f, 0.01f), "the value changed while the writer was active");
            Assert.True(!ScenarioChecks.HarnessCleanupYielded(false, 3f, 3f, false, 3f, 3f), "never restored after the writer was gone");
            Assert.True(!ScenarioChecks.HarnessCleanupYielded(false, 3f, 3f, true, 0f, 2f), "restored carrier but left above the surface");
        }

        public static void TheUnloadCallbackMustRefuseWhileAReleaseIsPending()
        {
            Assert.True(ScenarioChecks.UnloadRefusedWhilePending(false, 1, 1, false, true), "refused, pending, inactive, host running");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(true, 1, 1, false, true), "an unload accepted with a release pending");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(null, 1, 1, false, true), "a callback that threw");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(false, 0, 1, false, true), "no pending release recorded");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(false, 1, 0, false, true), "the pending record was dropped");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(false, 1, 1, true, true), "still accepting flight");
            Assert.True(!ScenarioChecks.UnloadRefusedWhilePending(false, 1, 1, false, false), "the refused unload stopped the host that must finish the release");
        }

        public static void ThePendingReleaseMustCompleteOnTheHostBeforeASecondUnloadSucceeds()
        {
            Assert.True(ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 0.01f, 0f, 0, true, false, false), "completed on the host, second unload succeeded");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(false, 1, true, 0f, 0.01f, 0f, 0, true, false, false), "no refusal observed first (an attempted unload is not a pending one)");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 0, true, 0f, 0.01f, 0f, 0, true, false, false), "no host-driven placement");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, false, 0f, 0.01f, 0f, 0, true, false, false), "no completed release event for the unload");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0.001f, 0.01f, 0f, 0, true, false, false), "a nonzero carrier");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 3f, 0f, 0, true, false, false), "the entity left above its surface");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 0.01f, 3f, 0, true, false, false), "the view off the entity");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 0.01f, 0f, 1, true, false, false), "a record left");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 0.01f, 0f, 0, false, false, false), "the second callback refused");
            Assert.True(!ScenarioChecks.PendingUnloadCompleted(true, 1, true, 0f, 0.01f, 0f, 0, true, false, true), "the host survived a completed shutdown");
        }

        /// <summary>A game state behind injectable read/set delegates; counts set calls.</summary>
        private sealed class FakeState
        {
            public bool Value;
            public bool IgnoreSets;
            public int Sets;

            public bool Read() => Value;

            public void Set(bool value)
            {
                Sets++;
                if (!IgnoreSets) Value = value;
            }
        }

        /// <summary>A disposable press: how many events it dispatched.</summary>
        private sealed class FakePress
        {
            public int Events;
        }

        /// <summary>The game's own pause binding: a complete press (key down and up) toggles it; zero events change nothing.</summary>
        private static FakePress Dispatch(FakeState game, Queue<int> events)
        {
            int count = events.Dequeue();
            if (count == 2) game.Value = !game.Value;
            return new FakePress { Events = count };
        }

        private static List<float> RunPauseSequence(FakeState game, HarnessChange<bool> pause, Queue<int> events, PauseToggleRun<FakePress> run, List<string> notes)
        {
            var waits = new List<float>();
            foreach (float wait in PauseToggleSequence.Run(pause, () => Dispatch(game, events), p => p.Events, p => p.Events == 2, game.Read, game.Set,
                (r, note) => notes.Add(note ?? "<complete>"), run))
            {
                waits.Add(wait);
            }

            return waits;
        }

        public static void TheWindowInputSequenceUndoesItsFirstToggleWhenTheBalancingPressDispatchesNothing()
        {
            // R1-F12: the sequence WindowInput runs, against disposable dispatch and state controls.
            var game = new FakeState();
            var pause = new HarnessChange<bool>();
            var run = new PauseToggleRun<FakePress>();
            var notes = new List<string>();
            List<float> waits = RunPauseSequence(game, pause, new Queue<int>(new[] { 2, 0 }), run, notes);
            Assert.True(run.First.Events == 2 && run.AfterFirst == true, "the first press did not toggle");
            Assert.True(run.Second != null && run.Second.Events == 0 && run.AfterSecond == true, "the balancing press dispatched events or toggled");
            Assert.True(run.UndoAttempted && run.UndoError == null && game.Sets == 1 && !game.Value, "not restored to the captured value");
            Assert.True(!pause.ShouldUndo(true) && !pause.ShouldUndo(false), "the verified undo left the change standing");
            Assert.True(waits.Count == 3 && notes.Count == 3 && notes[2] == "<complete>", "progress was not recorded before every wait");
        }

        public static void TheWindowInputSequenceReportsAnIgnoredUndoAndLeavesItForTeardown()
        {
            var game = new FakeState { IgnoreSets = true };
            var pause = new HarnessChange<bool>();
            var run = new PauseToggleRun<FakePress>();
            RunPauseSequence(game, pause, new Queue<int>(new[] { 2, 0 }), run, new List<string>());
            Assert.True(run.UndoAttempted && run.UndoError != null, "an ignored undo setter was not reported");
            Assert.Contains("pause read back True", run.UndoError, "the cleanup error does not name the state");
            Assert.True(pause.ShouldUndo(true), "a failed undo was settled (teardown would skip its retry)");
            // Teardown retries through the same change; with the setter working it restores and settles.
            game.IgnoreSets = false;
            bool retried = HarnessUndo.Begin(pause, game.Read, game.Set);
            Assert.True(retried && HarnessUndo.Verify(pause, retried, game.Read, "pause") == null && !game.Value, "teardown's retry did not restore the captured value");
        }

        public static void TheWindowInputSequenceSettlesAToggleAndBackAndSkipsAnUndispatchedPress()
        {
            var game = new FakeState();
            var pause = new HarnessChange<bool>();
            var run = new PauseToggleRun<FakePress>();
            RunPauseSequence(game, pause, new Queue<int>(new[] { 2, 2 }), run, new List<string>());
            Assert.True(run.AfterFirst == true && run.AfterSecond == false && !run.UndoAttempted && game.Sets == 0 && !pause.ShouldUndo(false), "a complete toggle and back was undone or left standing");

            var idle = new FakeState();
            var idlePause = new HarnessChange<bool>();
            var idleRun = new PauseToggleRun<FakePress>();
            List<float> waits = RunPauseSequence(idle, idlePause, new Queue<int>(new[] { 0 }), idleRun, new List<string>());
            Assert.True(idleRun.NotRun && waits.Count == 0 && idleRun.Second == null && idle.Sets == 0 && !idlePause.ShouldUndo(true), "an undispatched first press was not a clean not_run");
        }

        public static void PauseUndoRestoresTheCapturedValueWhenTheSecondPressDispatchedNothing()
        {
            var game = new FakeState();
            var pause = new HarnessChange<bool>();
            pause.Record(game.Value, true); // the first press paused
            game.Value = true;
            // The second press dispatched zero events: the game stays paused by the harness's first press.
            bool undone = HarnessUndo.Begin(pause, game.Read, game.Set);
            Assert.True(undone && game.Sets == 1, "the standing first change was not undone");
            Assert.Null(HarnessUndo.Verify(pause, undone, game.Read, "pause"), "readback error after a working undo");
            Assert.True(!game.Value, "not restored to the captured value");
            Assert.True(!pause.ShouldUndo(true) && !pause.ShouldUndo(false), "a verified undo is not settled");
        }

        public static void AnIgnoredUndoSetterIsReportedAsACleanupError()
        {
            var game = new FakeState { IgnoreSets = true };
            var activation = new HarnessChange<bool>();
            game.Value = true;
            activation.Record(true, false); // the harness disabled the product
            game.Value = false;
            bool undone = HarnessUndo.Begin(activation, game.Read, game.Set);
            Assert.True(undone && game.Sets == 1, "the undo was not attempted");
            string error = HarnessUndo.Verify(activation, undone, game.Read, "product activation");
            Assert.Contains("read back False", error, "an ignored setter was not reported");
            Assert.True(activation.ShouldUndo(false), "a failed undo was settled (a later retry would be skipped)");
        }

        public static void AStateTheHarnessNeverChangedIsPreservedWithoutASetCall()
        {
            var game = new FakeState { Value = true }; // paused by someone else
            var pause = new HarnessChange<bool>();
            bool undone = HarnessUndo.Begin(pause, game.Read, game.Set);
            Assert.True(!undone && game.Sets == 0 && game.Value, "an external change was undone");
            Assert.Null(HarnessUndo.Verify(pause, undone, game.Read, "pause"), "nothing to verify");

            pause.Record(false, true); // the harness paused, then someone else unpaused
            game.Value = false;
            Assert.True(!HarnessUndo.Begin(pause, game.Read, game.Set) && game.Sets == 0, "a later external change was overwritten");
        }

        private static string HeaderName(string json)
        {
            Match m = Regex.Match(json ?? "", "\"Name\"\\s*:\\s*\"([^\"]*)\"");
            if (!m.Success) throw new FormatException("no Name");
            return m.Groups[1].Value;
        }

        /// <summary>A minimal zip: header.json deflated, the others stored, then the central directory and end record.</summary>
        private static byte[] Archive(string headerName, params string[] skip) => ArchiveWith(headerName, null, skip);

        /// <summary>As <see cref="Archive"/>, with some members' contents replaced.</summary>
        private static byte[] ArchiveWith(string headerName, Dictionary<string, string> replace, params string[] skip)
        {
            var entries = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("header.json", "{\"Name\":\"" + headerName + "\",\"Type\":\"Manual\"}"),
                new KeyValuePair<string, string>("player.json", "{\"m_EntityData\":[]}"),
                new KeyValuePair<string, string>("party.json", "{\"m_EntityData\":[]}"),
                new KeyValuePair<string, string>("header.png", "png"),
                new KeyValuePair<string, string>("area-state.json", "{\"m_AreaState\":1}"),
            };
            if (replace != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (replace.TryGetValue(entries[i].Key, out string content)) entries[i] = new KeyValuePair<string, string>(entries[i].Key, content);
                }
            }
            var body = new MemoryStream();
            var central = new MemoryStream();
            int count = 0;
            foreach (KeyValuePair<string, string> entry in entries)
            {
                if (Array.IndexOf(skip, entry.Key) >= 0) continue;
                byte[] data = Encoding.UTF8.GetBytes(entry.Value);
                bool deflate = entry.Key == "header.json";
                byte[] stored = data;
                if (deflate)
                {
                    var packed = new MemoryStream();
                    using (var d = new DeflateStream(packed, CompressionMode.Compress, true)) d.Write(data, 0, data.Length);
                    stored = packed.ToArray();
                }

                byte[] name = Encoding.UTF8.GetBytes(entry.Key);
                uint crc = ScenarioChecks.Crc32(data);
                long local = body.Position;
                Write(body, 0x04034b50u, 4); Write(body, 20, 2); Write(body, 0, 2); Write(body, deflate ? 8u : 0u, 2); Write(body, 0, 4);
                Write(body, crc, 4); Write(body, (uint)stored.Length, 4); Write(body, (uint)data.Length, 4); Write(body, (uint)name.Length, 2); Write(body, 0, 2);
                body.Write(name, 0, name.Length);
                body.Write(stored, 0, stored.Length);
                Write(central, 0x02014b50u, 4); Write(central, 20, 2); Write(central, 20, 2); Write(central, 0, 2); Write(central, deflate ? 8u : 0u, 2); Write(central, 0, 4);
                Write(central, crc, 4); Write(central, (uint)stored.Length, 4); Write(central, (uint)data.Length, 4); Write(central, (uint)name.Length, 2);
                Write(central, 0, 2); Write(central, 0, 2); Write(central, 0, 2); Write(central, 0, 2); Write(central, 0, 4); Write(central, (uint)local, 4);
                central.Write(name, 0, name.Length);
                count++;
            }

            long offset = body.Position;
            byte[] directory = central.ToArray();
            body.Write(directory, 0, directory.Length);
            Write(body, 0x06054b50u, 4); Write(body, 0, 2); Write(body, 0, 2); Write(body, (uint)count, 2); Write(body, (uint)count, 2);
            Write(body, (uint)directory.Length, 4); Write(body, (uint)offset, 4); Write(body, 0, 2);
            return body.ToArray();
        }

        private static void Write(Stream stream, uint value, int bytes)
        {
            for (int i = 0; i < bytes; i++) stream.WriteByte((byte)(value >> (8 * i)));
        }

        public static void ALoadMayIncrementOnlyTheNativeHeaderCounter()
        {
            var a = ScenarioChecks.ReadTrial(Archive("FLIGHT_S12"));
            var b = ScenarioChecks.ReadTrial(Archive("FLIGHT_S12"));
            a["header.json"] = Encoding.UTF8.GetBytes("{\"LoadedTimes\":9}");
            b["header.json"] = Encoding.UTF8.GetBytes("{\"LoadedTimes\":10}");
            Assert.True(ScenarioChecks.CountedOnce(a, b), "native increment");
            Assert.True(!ScenarioChecks.CountedOnce(b, a), "decrement");
            b["party.json"][1]++;
            Assert.True(!ScenarioChecks.CountedOnce(a, b), "modified party");
        }

        public static void TheFixtureSaveMustBeACompleteArchiveNamedForTheFixture()
        {
            var resume = Archive("FLIGHT_S12");
            Assert.Null(ScenarioChecks.TrialArchiveProblem(resume, HeaderName, "FLIGHT_S12"), "trial");
            Assert.True(ScenarioChecks.FixtureArchiveProblem(resume, HeaderName) != null, "a trial must never qualify as a fixture");
            Assert.True(ScenarioChecks.TrialArchiveProblem(resume, HeaderName, "FLIGHT_S12_RETURN") != null, "wrong producer");
            byte[] valid = Archive("FLIGHT_FIXTURE_DATA");
            Assert.Null(ScenarioChecks.FixtureArchiveProblem(valid, HeaderName), "a valid minimal archive");

            byte[] truncated = new byte[valid.Length - 30];
            Array.Copy(valid, truncated, truncated.Length);
            Assert.True(ScenarioChecks.FixtureArchiveProblem(truncated, HeaderName) != null, "a truncated archive passed");
            byte[] cutData = new byte[valid.Length / 3];
            Array.Copy(valid, cutData, cutData.Length);
            Assert.True(ScenarioChecks.FixtureArchiveProblem(cutData, HeaderName) != null, "an archive cut inside its entries passed");
            Assert.True(ScenarioChecks.FixtureArchiveProblem(new byte[0], HeaderName) != null, "an empty file passed");
            Assert.Contains("missing entry party.json", ScenarioChecks.FixtureArchiveProblem(Archive("FLIGHT_FIXTURE_DATA", "party.json"), HeaderName), "a save without party.json");
            Assert.Contains("not FLIGHT_FIXTURE_DATA", ScenarioChecks.FixtureArchiveProblem(Archive("OTHER"), HeaderName), "another save's header");

            byte[] corrupt = (byte[])valid.Clone();
            int at = Encoding.ASCII.GetString(corrupt).IndexOf("m_EntityData", StringComparison.Ordinal);
            corrupt[at] = (byte)'M'; // a stored entry's bytes changed after its CRC was recorded
            Assert.True(ScenarioChecks.FixtureArchiveProblem(corrupt, HeaderName) != null, "a corrupted entry passed");

            // R2-F5: a valid named header with a damaged additional state member, and empty player data, are rejected.
            byte[] damagedMember = (byte[])valid.Clone();
            int member = Encoding.ASCII.GetString(damagedMember).IndexOf("m_AreaState", StringComparison.Ordinal);
            damagedMember[member] = (byte)'M';
            Assert.Contains("area-state.json", ScenarioChecks.FixtureArchiveProblem(damagedMember, HeaderName) ?? "", "a damaged additional state member passed");
            Assert.Contains("player.json: the state payload is empty",
                ScenarioChecks.FixtureArchiveProblem(ArchiveWith("FLIGHT_FIXTURE_DATA", new Dictionary<string, string> { ["player.json"] = "{}" }), HeaderName) ?? "", "empty player data passed");
            Assert.Contains("party.json: the state payload is empty",
                ScenarioChecks.FixtureArchiveProblem(ArchiveWith("FLIGHT_FIXTURE_DATA", new Dictionary<string, string> { ["party.json"] = "  " }), HeaderName) ?? "", "empty party data passed");

            // The existing output rule still applies: a duplicate output fails even when each file is complete.
            const string prof = @"C:\Lab\runtime-profiles\r1";
            string first = prof + @"\Saved Games\Manual_1_FLIGHT_FIXTURE_DATA.zks";
            string second = prof + @"\Saved Games\Manual_2_FLIGHT_FIXTURE_DATA.zks";
            Assert.True(!ScenarioChecks.FixtureSaveCertified(new List<string> { first, second }, first, prof), "a duplicate output count passed");
        }

        public static void EveryControlKeyFollowsOneRuleAndTheAggregateIsDecidedAfterEnd()
        {
            string[] keys = ControlKeyVerdict.Sequence;
            var desktop = new FakeDesktop();
            var statuses = new List<string>();
            foreach (string key in keys)
            {
                KeyPress press = desktop.Press();
                press.Press();
                statuses.Add(ControlKeyVerdict.ClassifyPress(press, FakeDesktop.GameWindow, FakeDesktop.Game, 1, true));
            }

            Assert.Equal("pass", ControlKeyVerdict.ClassifySequence(keys, statuses), "four complete, focused, handled presses that reached their states");
            Assert.Equal("fail", ControlKeyVerdict.ClassifySequence(new[] { "PageUp", "PageUp", "PageDown" }, statuses.GetRange(0, 3)), "the aggregate before End is not a pass");

            // Partial End delivery: key-down queued, key-up refused; the product handled it once and the unit landed anyway.
            var partial = new FakeDesktop();
            var partialStatuses = new List<string>();
            for (int i = 0; i < keys.Length; i++)
            {
                if (i == 3) partial.RefuseNextUp = true;
                KeyPress press = partial.Press();
                press.Press();
                partialStatuses.Add(ControlKeyVerdict.ClassifyPress(press, FakeDesktop.GameWindow, FakeDesktop.Game, 1, true));
            }

            Assert.Equal("fail", partialStatuses[3], "a partial End fails although the unit landed");
            Assert.Equal("fail", ControlKeyVerdict.ClassifySequence(keys, partialStatuses), "the aggregate after a partial End");

            // Focus lost after the first press: the second press is dispatched without the foreground.
            var focus = new FakeDesktop();
            KeyPress first = focus.Press();
            first.Press();
            focus.Foreground = FakeDesktop.OtherWindow;
            KeyPress second = focus.Press();
            second.Press();
            var focusStatuses = new List<string>
            {
                ControlKeyVerdict.ClassifyPress(first, FakeDesktop.GameWindow, FakeDesktop.Game, 1, true),
                ControlKeyVerdict.ClassifyPress(second, FakeDesktop.GameWindow, FakeDesktop.Game, 1, true),
            };
            Assert.Equal("pass", focusStatuses[0], "the focused first press");
            Assert.Equal("fail", focusStatuses[1], "a press without the foreground at dispatch");
            Assert.Equal("fail", ControlKeyVerdict.ClassifySequence(new[] { "PageUp", "PageUp" }, focusStatuses), "a sequence stopped after focus loss");
            // Focus lost and the next press withheld (nothing dispatched): still a fail, since earlier keys were sent.
            Assert.Equal("fail", ControlKeyVerdict.ClassifySequence(new[] { "PageUp", "PageUp" }, new List<string> { "pass", "not_run" }), "a withheld press after a sent one");

            // Each condition of the rule on its own.
            var single = new FakeDesktop();
            KeyPress ok = single.Press();
            ok.Press();
            Assert.Equal("fail", ControlKeyVerdict.ClassifyPress(ok, FakeDesktop.GameWindow, FakeDesktop.Game, 0, true), "not handled");
            Assert.Equal("fail", ControlKeyVerdict.ClassifyPress(ok, FakeDesktop.GameWindow, FakeDesktop.Game, 2, true), "handled twice");
            Assert.Equal("fail", ControlKeyVerdict.ClassifyPress(ok, FakeDesktop.GameWindow, FakeDesktop.Game, 1, false), "expected state missing");
            Assert.Equal("fail", ControlKeyVerdict.ClassifyPress(ok, FakeDesktop.OtherWindow, FakeDesktop.Game, 1, true), "another window");
            Assert.Equal("fail", ControlKeyVerdict.ClassifyPress(ok, FakeDesktop.GameWindow, FakeDesktop.Other, 1, true), "another process");

            // Nothing dispatched at all: the API-only run is not_run, never pass.
            var none = new FakeDesktop { GameMainWindow = IntPtr.Zero };
            KeyPress skipped = none.Press();
            skipped.Press();
            Assert.Equal("not_run", ControlKeyVerdict.ClassifyPress(skipped, FakeDesktop.GameWindow, FakeDesktop.Game, 0, true), "zero events dispatched");
            Assert.Equal("not_run", ControlKeyVerdict.ClassifySequence(new string[0], new List<string>()), "no press made");
            Assert.Equal("not_run", ControlKeyVerdict.ClassifyPress(null, FakeDesktop.GameWindow, FakeDesktop.Game, null, true), "a withheld press");
        }

        public static void AnUnconfirmedUnloadIsClassifiedFromActivationAndHostAndSettledOnlyToInactiveWithTheHostStopped()
        {
            Assert.Equal(ScenarioChecks.UnloadPending, ScenarioChecks.UnloadAttemptState(false, true), "inactive with a live host is a pending unload");
            Assert.Equal(ScenarioChecks.UnloadShutDown, ScenarioChecks.UnloadAttemptState(false, false), "inactive with the host stopped is a completed shutdown");
            Assert.Equal(ScenarioChecks.UnloadNoEffect, ScenarioChecks.UnloadAttemptState(true, true), "still active: the callback had no effect");
            Assert.Null(ScenarioChecks.SettledUnloadProblem(0, true, false, false), "settled");
            Assert.True(ScenarioChecks.SettledUnloadProblem(1, true, false, false) != null, "a release still pending when settling");
            Assert.True(ScenarioChecks.SettledUnloadProblem(0, false, false, true) != null, "the second callback refused");
            Assert.True(ScenarioChecks.SettledUnloadProblem(0, true, false, true) != null, "the host still running after the unload");
            Assert.True(ScenarioChecks.SettledUnloadProblem(0, true, true, false) != null, "the product active after the unload");
        }

        public static void TheUnmarkedSameValueHandoffPassesOnlyWhenTheForeignValueSurvivesUnownedAndUnplaced()
        {
            Assert.True(ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3f, 1, 0, false, 3f, 0, 0), "yielded");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3f, 1, 1, true, 0f, 0, 1), "the pre-fix observation: kept, landed over the foreign 3 m, placed");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3f, 1, 0, false, 3f, 0, 1), "a product placement after the assignment");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, false, 3f, 3f, 1, 0, false, 3f, 0, 0), "a native-writer marker present");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3.0000002f, 1, 0, false, 3.0000002f, 0, 0), "the assignment did not read back exactly 3 m");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3f, 1, 0, null, 3f, 0, 0), "the landing request's result unknown");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, 3f, 3f, 0, 0, false, 3f, 0, 0), "the product's setter hook observed no foreign write");
            float marked = ScenarioChecks.ProductMarkedCarrier(3f);
            Assert.True(ScenarioChecks.SameValueHandoffYielded(1, true, marked, marked, 1, 0, false, marked, 0, 0), "a copy-back of the marked bits yielded");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, marked, marked, 1, 1, true, 0f, 0, 1), "the pre-hook observation for a copy-back: kept, landed over it, placed");
            Assert.True(!ScenarioChecks.SameValueHandoffYielded(1, true, marked, 3f, 1, 0, false, 3f, 0, 0), "the read-back is not the assigned bits");
            Assert.True(ScenarioChecks.OrdinaryLandingControl(true, 0f, 0.001f, 0, 1), "control landed");
            Assert.True(!ScenarioChecks.OrdinaryLandingControl(true, 0f, 0.001f, 0, 0), "control without the product's placement");
        }

        /// <summary>A flyer for the route tests: keys and API commands change the altitude the same way.</summary>
        private sealed class FakeFlyer
        {
            public float Altitude;
            public int Landings;
            public readonly List<string> ApiCalls = new List<string>();

            public void Apply(string command)
            {
                if (command == "ascend") Altitude = Altitude == 0f ? 3f : Altitude + 1f;
                else if (command == "descend") Altitude -= 1f;
                else if (command == "land" && Altitude > 0f) { Altitude = 0f; Landings++; }
            }

            public void Api(string command)
            {
                ApiCalls.Add(command);
                Apply(command);
            }
        }

        /// <summary>
        /// Drives ControlSequence as ControlsScenario.Controls does: a key is attempted only while keys are usable; the
        /// press is withheld (no event, keysHandled unmeasured) when the game lacks the foreground; otherwise it is posted,
        /// the fake game handles a delivered key-down once, and the press is classified by the shared rule; the command
        /// then runs through the API exactly when the sequence says so.
        /// </summary>
        private static ControlSequence DriveControls(bool setupFocus, FakeDesktop desktop, FakeFlyer flyer, Func<int, bool> focusAtPress, int refuseKeyUpAt = -1)
        {
            string[] commands = { "ascend", "ascend", "descend", "land" };
            float[] expected = { 3f, 4f, 3f, 0f };
            var sequence = new ControlSequence(setupFocus);
            for (int i = 0; i < commands.Length; i++)
            {
                bool attempted = false;
                string status = null;
                int events = 0;
                int? handled = null;
                bool reached = false;
                if (sequence.KeysUsable)
                {
                    attempted = true;
                    desktop.Foreground = focusAtPress(i) ? FakeDesktop.GameWindow : FakeDesktop.OtherWindow;
                    if (desktop.Foreground != FakeDesktop.GameWindow)
                    {
                        status = "not_run"; // KeyStep withholds the press
                    }
                    else
                    {
                        desktop.RefuseNextUp = i == refuseKeyUpAt;
                        KeyPress press = desktop.Press();
                        press.Press();
                        events = press.EventsPosted;
                        handled = events > 0 ? 1 : 0;
                        if (handled == 1) flyer.Apply(commands[i]);
                        reached = flyer.Altitude == expected[i];
                        status = ControlKeyVerdict.ClassifyPress(press, FakeDesktop.GameWindow, FakeDesktop.Game, handled, reached);
                    }
                }

                if (sequence.Record(ControlKeyVerdict.Sequence[i], commands[i], attempted, status, events, handled, reached)) flyer.Api(commands[i]);
            }

            return sequence;
        }

        public static void AWithheldKeyRunsItsCommandOnceThroughTheApiAndApiCoverageNamesOnlyWhatRan()
        {
            // (1) Setup obtained the foreground, then the game lost it before the first PageUp: that press is withheld
            // (known zero dispatch), so the takeoff and every later command run once through the API; window input not_run.
            var flyer = new FakeFlyer();
            ControlSequence first = DriveControls(true, new FakeDesktop(), flyer, i => false);
            Assert.Equal("not_run", first.Aggregate(), "a withheld first press with nothing dispatched");
            Assert.Equal("ascend,ascend,descend,land", string.Join(",", flyer.ApiCalls), "every command, the takeoff included, ran through the API");
            Assert.Equal("ascend,ascend,descend,land", string.Join(",", first.ApiCommands), "the recorded API coverage is what ran");
            Assert.Equal("window-message withheld (no event dispatched), then api", first.Routes[0], "the withheld takeoff's route");
            Assert.Equal("api", first.Routes[3], "End after the withheld press");
            Assert.True(flyer.Altitude == 0f && flyer.Landings == 1, "the API landing grounded the unit once");
            Assert.True(first.NotRunReason().StartsWith("no key event was dispatched", StringComparison.Ordinal) && first.NotRunReason().EndsWith("ran ascend, ascend, descend, land", StringComparison.Ordinal), first.NotRunReason());

            // (2) The first three presses pass, then End is withheld: the API landing grounds the unit once; window input fail.
            flyer = new FakeFlyer();
            ControlSequence second = DriveControls(true, new FakeDesktop(), flyer, i => i < 3);
            Assert.Equal("pass,pass,pass,not_run", string.Join(",", second.Statuses), "three passes then a withheld End");
            Assert.Equal("fail", second.Aggregate(), "a mixed sequence never passes as window input");
            Assert.Equal("land", string.Join(",", flyer.ApiCalls), "only the landing ran through the API");
            Assert.Equal("land", string.Join(",", second.ApiCommands), "API coverage names only the landing");
            Assert.Equal("window-message withheld (no event dispatched), then api", second.Routes[3], "the withheld End's route");
            Assert.True(flyer.Altitude == 0f && flyer.Landings == 1, "the API landing grounded the unit exactly once");

            // Retained: a partial End (key-down queued, key-up refused) that the game handled and landed on is not run again.
            flyer = new FakeFlyer();
            ControlSequence partial = DriveControls(true, new FakeDesktop(), flyer, i => true, 3);
            Assert.Equal("pass,pass,pass,fail", string.Join(",", partial.Statuses), "a partial End fails");
            Assert.Equal("fail", partial.Aggregate(), "the aggregate after a partial End");
            Assert.True(flyer.ApiCalls.Count == 0 && flyer.Landings == 1 && flyer.Altitude == 0f, "the partly delivered End landed once and no API landing followed");
            Assert.True(partial.Routes[3].StartsWith("window-message (fail, 1 event(s)", StringComparison.Ordinal), partial.Routes[3]);

            // No foreground at setup: no key is attempted, every command runs through the API, and the reason says so.
            flyer = new FakeFlyer();
            ControlSequence none = DriveControls(false, new FakeDesktop(), flyer, i => true);
            Assert.True(none.Keys.Count == 0 && none.Aggregate() == "not_run", "no key attempted");
            Assert.Equal("ascend,ascend,descend,land", string.Join(",", flyer.ApiCalls), "API-only run");
            Assert.True(none.NotRunReason().StartsWith("Windows did not give the game window the foreground", StringComparison.Ordinal), none.NotRunReason());

            // The fallback decision on its own.
            Assert.True(ControlSequence.ApiNeeded(0, null, false), "known zero dispatch (withheld, unmeasured)");
            Assert.True(ControlSequence.ApiNeeded(2, 0, false), "dispatched, never handled, no effect");
            Assert.True(!ControlSequence.ApiNeeded(1, 1, true), "partly delivered and acted on: never executed twice");
            Assert.True(!ControlSequence.ApiNeeded(2, 0, true), "the state was reached anyway");
            Assert.True(!ControlSequence.ApiNeeded(2, 2, false), "handled (twice): not executed again");
        }

        public static void AHandoffStageRefusesAUnitTheProductAlreadyObservedAsTakenOverBeforeItsNextTick()
        {
            // The stages read ownership through the product's OwnedAltitude and apply the shared guard; between a hook
            // observation and the product's next tick the record still exists, but ownership excludes it.
            var controller = new KingmakerFlight.Core.FlightController(new KingmakerFlight.Core.AltitudeLimits(0.5f, 9f));
            var body = new FakeBody("ranger", 2f);
            body.SetterHook = controller.ObserveCarrierWrite;
            controller.TryTakeOff(body, 3f);
            float marked = body.NativeHeight;
            Assert.Null(ScenarioChecks.HandoffAdmissionRefusal(3f, controller.OwnedAltitude("ranger"), body.NativeHeight, body.NativeWriterActive, false), "the untouched marked value admits");

            body.HookedAssignment(body.NativeHeight); // an exact-bit foreign write; no tick follows
            int writes = body.Writes, placements = body.Placements, attached = 0;
            string refusal = ScenarioChecks.HandoffAdmissionRefusal(3f, controller.OwnedAltitude("ranger"), body.NativeHeight, body.NativeWriterActive, false);
            if (refusal == null)
            {
                // What either stage does once admitted: claim the value, attach a part or assign the carrier.
                attached++;
                body.HookedAssignment(3f);
            }

            Assert.True(refusal != null && refusal.Contains("not owned"), "refused as no longer owned: " + refusal);
            Assert.Equal(0, attached, "no part attached");
            Assert.Equal(marked, body.NativeHeight, "no carrier write by the stage");
            Assert.Equal(writes, body.Writes, "no carrier write by the product");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Equal(1, controller.OwnedCount, "checked before the product's next tick");
        }

        public static void AHandoffStageIsAdmittedOnlyOnTheProductsExactMarkedCarrierBits()
        {
            float marked = ScenarioChecks.ProductMarkedCarrier(3f);
            Assert.Equal(KingmakerFlight.Core.FlightController.CarrierValue(3f), marked, "the harness's independent marker derivation matches the product's");
            Assert.Equal("0x40400001", ScenarioChecks.BitsHex(marked), "3 m marked");
            Assert.Null(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, marked, false, false), "the marked positive is admitted");

            // A foreign plain 3 m (the value an unmarked writer assigns before the product's next tick) is never claimed.
            string plain = ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, 3f, false, false);
            Assert.True(plain != null && plain.Contains("0x40400000") && plain.Contains("0x40400001"), "the unmarked 3 m is refused, naming both patterns: " + plain);

            // Nearby nonmatching values, inside the old 1e-5 tolerance, are another writer's.
            float twoUlpsUp = System.BitConverter.ToSingle(System.BitConverter.GetBytes(0x40400002), 0);
            float oneUlpDown = System.BitConverter.ToSingle(System.BitConverter.GetBytes(0x403FFFFF), 0);
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, twoUlpsUp, false, false) != null, "two units in the last place up");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, oneUlpDown, false, false) != null, "one unit in the last place down");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, 3.000005f, false, false) != null, "within the old 1e-5 margin");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, ScenarioChecks.ProductMarkedCarrier(4f), false, false) != null, "the marked form of another altitude");

            // Ownership and writer preconditions.
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, null, marked, false, false) != null, "not owned (a stale cached altitude is not trusted)");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 4f, ScenarioChecks.ProductMarkedCarrier(4f), false, false) != null, "owned at another altitude");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, null, false, false) != null, "carrier unreadable");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, marked, true, false) != null, "a supported native writer already active");
            Assert.True(ScenarioChecks.HandoffAdmissionRefusal(3f, 3f, marked, false, true) != null, "a pit part already present");
        }

        public static void ADescentIsInterruptedOnlyOnTheProductsExactMarkedCarrierWhileItRuns()
        {
            // Codex R2-F1 of stage C: the descent's current altitude (any value, not a step of the limits) with its marked carrier.
            float owned = 3.33592081f, marked = ScenarioChecks.ProductMarkedCarrier(owned);
            Assert.Null(ScenarioChecks.DescentInterruptionRefusal(true, owned, marked, false, false, false, false), "the live, owned, marked descent is admitted");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(false, owned, marked, false, false, false, false) != null, "no live descent");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, null, marked, false, false, false, false) != null, "absent ownership");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, marked, true, false, false, false) != null, "an active native writer");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, marked, false, true, false, false) != null, "a pit part present");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, owned, false, false, false, false) != null, "an unmarked carrier (the plain altitude)");
            float nearby = System.BitConverter.ToSingle(System.BitConverter.GetBytes(ScenarioChecks.FloatBits(marked) + 2), 0);
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, nearby, false, false, false, false) != null, "a nearby carrier");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, null, false, false, false, false) != null, "an unreadable carrier");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, marked, false, false, true, false) != null, "while paused");
            Assert.True(ScenarioChecks.DescentInterruptionRefusal(true, owned, marked, false, false, false, true) != null, "a harness write already held");
        }

        public static void PredictedSpendIsNotAnActualDebitAndCannotConcealOne()
        {
            foreach (string prediction in new[] { "Available", "WillBeUsed", "WillBeLost" })
            {
                Assert.True(ScenarioChecks.StandardRetained(true, true, 0f, prediction), "preview spent the action");
                Assert.True(!ScenarioChecks.StandardRetained(false, true, 0f, prediction), "unit lost its standard");
                Assert.True(!ScenarioChecks.StandardRetained(true, false, 0f, prediction), "current action unavailable");
                Assert.True(!ScenarioChecks.StandardRetained(true, true, 3f, prediction), "cooldown charged");
            }
            Assert.True(!ScenarioChecks.StandardRetained(true, true, 0f, "Used"), "contradictory actual state");
        }

        public static void FearCleanupSurvivesTimeoutAndExceptionsAndLeavesForeignStateAlone()
        {
            int count = 0;
            bool same = true;
            Action undo = null;
            bool Start(bool afterAddFailure = false) =>
                ScenarioChecks.AcquireCondition(count != 0, false, () => same, () => count > 0,
                    () => { count++; if (afterAddFailure) throw new InvalidOperationException(); },
                    () => count--, action => undo = action);
            Assert.True(Start(), "fear not acquired");
            undo();
            Assert.True(count == 0, "normal completion left fear");
            try { Start(true); }
            catch (InvalidOperationException) { }
            Assert.True(count == 1, "failed setup did not reach the event");
            count++; // a second owner during the pending cleanup
            undo();
            undo();
            Assert.True(count == 1 && !Start(), "a foreign or pre-existing condition was removed");
            count = 0;
            Assert.True(Start(), "second acquisition failed");
            same = false;
            undo(); // timeout, the game has replaced the state
            Assert.True(count == 1, "the replacement was changed");
        }

        public static void MixedPartyReleaseSurvivesFailedReadsAndDoesNotClaimForeignCarriers()
        {
            var attempted = new List<int>();
            var foreign = new List<int>();
            var errors = new List<string>();
            for (int i = 0; i < 4; i++)
                ScenarioChecks.ReleaseMember(true,
                    () => { if (i == 0) throw new InvalidOperationException(); },
                    () => i == 1 ? throw new InvalidOperationException() : i == 2 ? (float?)null : 1.5f,
                    () => { attempted.Add(i); if (i == 1) throw new InvalidOperationException(); },
                    () => foreign.Add(i),
                    (step, run) => { try { run(); } catch (InvalidOperationException) { errors.Add(step); } });
            Assert.True(string.Join(",", errors) == "read,ownedRead,release", "failures missing");
            Assert.True(string.Join(",", attempted) == "0,1,3" && string.Join(",", foreign) == "2", "wrong releases");
            Assert.True(ScenarioChecks.SupportedMember(.01f, 0f) &&
                !ScenarioChecks.SupportedMember(1.5f, 1.5f) && !ScenarioChecks.SupportedMember(null, 0f),
                "both entity and view need measured support");
        }

        public static void ATemporaryPauseIsUndoneOnlyOverTheHarnessesOwnValueAndKeptUntilReadBack()
        {
            Func<IEnumerable<float>, float> drain = waits => { float total = 0f; foreach (float w in waits) total += w; return total; };

            // A pause someone else made is never claimed.
            bool paused = true;
            var change = new HarnessChange<bool>();
            Assert.True(!OwnedUndo.Claim(change, () => paused, v => paused = v, true) && !change.Initiated, "a foreign pause claimed");

            // The ordinary claim and undo, read back at once.
            paused = false;
            Assert.True(OwnedUndo.Claim(change, () => paused, v => paused = v, true) && paused && change.Initiated, "the pause not made");
            var result = new UndoReadback();
            Assert.True(drain(OwnedUndo.Release(change, () => paused, v => paused = v, 2f, 0.1f, "pause", result)) == 0f && !paused && result.Undone && result.Error == null && !change.Initiated,
                "the undo not settled: " + result.Describe());

            // A delayed unpause: read back within the bound, then settled.
            paused = false;
            OwnedUndo.Claim(change, () => paused, v => paused = v, true);
            int reads = 0;
            bool requested = false;
            Func<bool> delayed = () => { if (requested && ++reads > 3) paused = false; return paused; };
            result = new UndoReadback();
            float waited = drain(OwnedUndo.Release(change, delayed, v => requested = true, 2f, 0.1f, "pause", result));
            Assert.True(waited > 0f && waited <= 2f && !paused && result.Error == null && !change.Initiated, "the delayed unpause not read back: " + result.Describe());

            // An ignored unpause: the bounded readback fails and the change stays standing for teardown, which still undoes it.
            paused = false;
            OwnedUndo.Claim(change, () => paused, v => paused = v, true);
            result = new UndoReadback();
            waited = drain(OwnedUndo.Release(change, () => paused, v => { }, 2f, 0.1f, "pause", result));
            Assert.True(waited >= 1.9f && waited <= 2.11f && paused && result.Error != null && change.Initiated && change.ShouldUndo(true), "an ignored unpause settled: " + result.Describe());
            bool undone = HarnessUndo.Begin(change, () => paused, v => paused = v);
            Assert.True(undone && HarnessUndo.Verify(change, undone, () => paused, "pause") == null && !paused && !change.Initiated, "teardown did not undo the kept change");

            // Someone else unpaused first: left alone and settled, nothing written.
            paused = false;
            OwnedUndo.Claim(change, () => paused, v => paused = v, true);
            paused = false;
            int writes = 0;
            result = new UndoReadback();
            drain(OwnedUndo.Release(change, () => paused, v => writes++, 2f, 0.1f, "pause", result));
            Assert.True(result.Foreign && writes == 0 && !change.Initiated, "a foreign unpause overwritten: " + result.Describe());

            // Nothing held: nothing written.
            result = new UndoReadback();
            drain(OwnedUndo.Release(change, () => paused, v => writes++, 2f, 0.1f, "pause", result));
            Assert.True(result.NothingHeld && writes == 0, "an undo without a claim");
        }
    }
}
