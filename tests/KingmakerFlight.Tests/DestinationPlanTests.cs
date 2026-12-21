using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class DestinationPlanTests
    {
        public static void PadHeightTracksTheFlyerUntilTheStickSelectsAFloorMark()
        {
            var fromHeight = new DestinationPlan(1.37f);
            fromHeight.Nudge(1.37f, 1, FlightDefaults.Limits);
            Assert.True(fromHeight.OverFlyer && !fromHeight.NeedsColumnRefresh(true, .6f), "follow beyond half a metre");
            fromHeight.MarkWithStick();
            Assert.True(!fromHeight.OverFlyer && fromHeight.NeedsColumnRefresh(true, .6f), "explicit point remains fixed");
            var fromStick = new DestinationPlan(1.37f);
            fromStick.MarkWithStick();
            fromStick.Nudge(1.37f, 1, FlightDefaults.Limits);
            Assert.True(!fromStick.OverFlyer && fromStick.NeedsColumnRefresh(false, .3f), "stick before D-pad stays fixed");
            Assert.Near(2.37f, fromStick.Height, "fractional height retained");
        }

        public static void OnlyTheConsumedControlPressAndSelectionSuppressASecondClick()
        {
            var click = new CtrlClick();
            foreach (string group in new[] { "wings,walker", "wings,fly,walker" })
            {
                Assert.True(!click.Duplicate(true, group), "fresh A");
                click.Consume(group);
                Assert.True(click.Duplicate(true, group), "held duplicate");
                Assert.True(!click.Duplicate(true, "fly"), "another selection");
                click.Release();
                Assert.True(!click.Duplicate(true, group), "fresh B while A is still queued");
                click.Consume(group);
                Assert.True(!click.Duplicate(false, group), "plain click");
                click.Release();
            }
        }

        public static void AnUnseenLevelRedirectPriceNeedsAnotherClickWithoutPinningTheOldAltitude()
        {
            var plan = new DestinationPlan(1.37f);
            Assert.True(!plan.NeedsDecision && !plan.OwnsCancel(false), "default native level move");
            plan.OfferTerms();
            Assert.True(plan.NeedsDecision && plan.OwnsCancel(false), "price survives until confirmed or cancelled");
            Assert.True(!plan.Explicit && !plan.AcceptsEnter(true, false), "the offer never enables experimental editing");
            Assert.Near(1.61f, plan.AtHandoff(1.61f), "live height from the earlier climb");
            Assert.True(!plan.ForMember(3.5f, 1, "fly", null).NeedsDecision, "no shared approval");
            plan.ChangePoint();
            Assert.True(!plan.NeedsDecision && !plan.OwnsCancel(false), "unrelated clicks return to native movement");
            plan.Pin(1.61f, 200, 300);
            plan.Release(200, 300);
            plan.OfferTerms();
            plan.ChangePoint();
            Assert.True(plan.NeedsDecision && plan.Explicit && plan.OwnsCancel(false), "a real edit still follows the cursor");
        }

        public static void SustainedEditorInputPreservesTheFractionAndNeedsItsOwnPress()
        {
            var repeat = new HeightRepeat();
            var editor = new DestinationPlan(1.37f);
            Assert.Near(0, repeat.Read(0, 1, 5f), "a takeoff held into a new edit cannot repeat");
            editor.Nudge(1.37f, repeat.Read(1, 1, .01f), FlightDefaults.Limits);
            Assert.Near(2.37f, editor.Height, "initial metre");
            for (int i = 0; i < 4; i++) Assert.Near(0, repeat.Read(0, 1, .1f), "delay");
            editor.Nudge(1.37f, repeat.Read(0, 1, .05f), FlightDefaults.Limits);
            Assert.Near(2.47f, editor.Height, "fine nudge");
            Assert.Near(0, repeat.Read(0, 0, .1f), "release");
            Assert.Near(0, repeat.Read(0, 1, .1f), "no fresh press");
            editor.Nudge(1.37f, repeat.Read(-1, -1, .01f), FlightDefaults.Limits);
            Assert.Near(1.47f, editor.Height, "reverse without snapping");
            repeat.Reset();
            Assert.Near(0, repeat.Read(0, -1, 9f), "mode change");
        }

        public static void FormationSlotsUseTheirOwnLiveHeightOrAnIndependentSnapshotOfTheSharedEdit()
        {
            var editor = new DestinationPlan(1.37f, 1, "wings");
            var other = editor.ForMember(3.50f, 2, "spell", null);
            Assert.True(other.Matches(2, "spell", null) && !other.Matches(1, "wings", null), "independent command owner");
            Assert.True(other.AtHandoff(3.22f) == 3.22f && editor.AtHandoff(1.37f) == 1.37f, "level follows actual handoff");
            editor.Pin(1.37f, 0f, 350f);
            editor.Adjust(431.8f, 1080, 0.02f, FlightDefaults.Limits);
            var a = editor.ForMember(1.37f, 1, "wings", null);
            var b = editor.ForMember(3.50f, 2, "spell", null);
            editor.EditHeight(1.37f, 1, FlightDefaults.Limits);
            Assert.True(System.Math.Abs(a.AtHandoff(1.53f) - 2.65f) < .0001f && a.Height == b.AtHandoff(3.7f), "independent explicit height");
            Assert.True(!b.Matches(2, "recast", null) && !b.Matches(3, "spell", null), "late answer after recast or retakeoff");
            Assert.True(!b.Matches(2, "spell", new object()), "turn change");
        }

        public static void StackedFloorsCannotBecomeVerticalShortcuts()
        {
            Assert.True(!DestinationPlan.InOwnColumn(0f, 3f) && !DestinationPlan.InOwnColumn(.3f, -2f), "other floor");
            Assert.True(DestinationPlan.InOwnColumn(.45f, .12f), "same support on a gentle rise");
        }

        public static void AnUnchangedHoverOnlyNeedsANewPlanWhenTheFlyerCrossesTheColumn()
        {
            var plan = new DestinationPlan(0.5f);
            Assert.True(plan.TrackPointer(true, 150, 200, false), "initial hover");
            Assert.True(!plan.NeedsColumnRefresh(true, 0.5f), "still vertical at the boundary");
            Assert.True(plan.TrackPointer(true, 150, 200, false), "same screen point");
            Assert.True(plan.NeedsColumnRefresh(true, 0.5001f), "offer travel without a detent");
            Assert.True(!plan.NeedsColumnRefresh(false, 3.1947f), "reuse a horizontal route");
            Assert.True(plan.NeedsColumnRefresh(false, 0.5f), "the boundary belongs to the flyer");
            Assert.True(plan.NeedsColumnRefresh(false, 0.48f), "retire the short walk");
            Assert.True(!plan.NeedsColumnRefresh(true, 0.48f), "no repeated refresh");
        }

        public static void PageEditsStayOverTheMovingFlyerUntilAWorldPointIsChosen()
        {
            var plan = new DestinationPlan(0.5f);
            plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
            Assert.True(!plan.NeedsColumnRefresh(true, 3.2435f), "a vertical pin stays vertical");
            Assert.True(!plan.NeedsColumnRefresh(false, 0.48f), "the key edit stays over the flyer");
            Assert.True(plan.OverFlyer, "PageUp follows the moving footprint");
            plan.TrackPointer(true, 110, 310, true);
            Assert.True(!plan.TrackPointer(true, 111, 311, false) && plan.OverFlyer, "ignore incidental mouse motion");
            Assert.True(plan.TrackPointer(true, 130, 330, false) && !plan.OverFlyer, "deliberately switch to a ground point");
            Assert.True(plan.NeedsColumnRefresh(false, .45f), "arrived under the edited destination");
        }

        public static void MovingAwayFromAPinnedPointRequiresAPathBackToThatPoint()
        {
            var plan = new DestinationPlan(1.37f);
            plan.Pin(1.37f, 240, 300);
            plan.Adjust(381.8f, 1080f, .01f, FlightDefaults.Limits);
            Assert.True(plan.NeedsColumnRefresh(true, .501f), "the earlier order moved out from under the pin");
            Assert.True(!plan.NeedsColumnRefresh(true, .499f), "still in place");
            Assert.True(plan.NeedsColumnRefresh(true, .01f, 3f), "no vertical shortcut to another floor");
            plan.Release(320, 382);
            Assert.True(plan.NeedsColumnRefresh(false, .499f), "return under the pin retires the horizontal route");
            Assert.True(!plan.NeedsColumnRefresh(false, .7f), "no fresh search for a pure height edit");
            Assert.Near(2.65f, plan.AtHandoff(2.05f), "keep the edited height through the change");
        }

        public static void TheFirstDetentUsesTheCurrentDistanceToTheSnappedColumn()
        {
            foreach (float prior in new[] { 0.4999f, 0.5001f })
            {
                var plan = new DestinationPlan(0.5f);
                Assert.True(plan.TrackPointer(true, 100, 100, false), "passive hit");
                bool vertical = DestinationPlan.InOwnColumn(prior);
                Assert.True(plan.TrackPointer(true, 100, 100, true), "resolve the identical hit again");
                Assert.True(DestinationPlan.InOwnColumn(1f - prior) != vertical, "flyer crossed the boundary");
                plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
                Assert.True(!plan.TrackPointer(true, 100, 100, true), "later edit stays pinned");
            }
            Assert.True(DestinationPlan.InOwnColumn(0.5f), "boundary belongs to the vertical column");
        }

        public static void TheFirstDetentFollowsTheCurrentHitAndLaterEditsPreserveIt()
        {
            var plan = new DestinationPlan(0.5f);
            Assert.True(plan.TrackPointer(true, 100f, 100f, false), "hover A");
            Assert.True(plan.TrackPointer(true, 120f, 100f, true), "pin B in the first edit sample");
            plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
            Assert.True(!plan.TrackPointer(true, 120f, 100f, false), "Ctrl release keeps B");
            Assert.True(!plan.TrackPointer(true, 140f, 100f, true), "further wheel input only edits height");
            Assert.True(!plan.TrackPointer(true, 146f, 100f, false), "six pixels of jitter");
            Assert.True(plan.TrackPointer(true, 147f, 100f, false), "deliberate retarget");
        }

        public static void DestinationControlsRequireBothHookSets()
        {
            Assert.True(!DestinationPlan.Available(false, true), "missing aim hooks leave altitude keys with the original reader");
            Assert.True(!DestinationPlan.Available(true, false), "missing bindings leave altitude keys with the original reader");
            Assert.True(DestinationPlan.Available(true, true), "both dependencies available");
        }

        public static void NeutralHeightHintsNameOnlyTheActiveControls()
        {
            var here = AimPlan.Quote(0.5f, 0.5f, 0f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.True(AimPlan.Label(here).Contains(AimPlan.CurrentHeightHint), "legacy drag hint");
            string hint = AimPlan.Label(here, true);
            Assert.True(hint.Contains("PageUp") && hint.Contains("Ctrl + mouse") && !hint.Contains("mouse up"), "destination height edits");
        }

        public static void APageKeyOverTheToolbarStartsAtTheFlyerAndEnterNeedsTheShownPlan()
        {
            var plan = new DestinationPlan(0.5f);
            Assert.True(plan.StartOverFlyer(true), "the first Page key uses the flyer's own point");
            Assert.True(!plan.AcceptsEnter(true, false) && !plan.OwnsCancel(false), "hover does not own Enter or Escape");
            plan.TrackPointer(false, 80f, 60f, true);
            plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
            Assert.Near(1.5f, plan.Height, "the existing one-metre step");
            Assert.True(!plan.StartOverFlyer(true) && plan.OwnsCancel(false), "further keys edit this explicit plan");
            Assert.True(!plan.AcceptsEnter(true, true) && !plan.AcceptsEnter(false, false), "no unseen or unavailable order");
            Assert.True(plan.AcceptsEnter(true, false), "Enter on a later poll can confirm a displayed allowed plan");
        }

        public static void ReleasingCtrlJitterCameraAndUICrossingsKeepTheLatchedColumn()
        {
            var plan = new DestinationPlan(1.5f);
            Assert.True(plan.TrackPointer(true, 100f, 100f, false), "level feedback follows a ground point");
            plan.EditHeight(1.5f, 2, FlightDefaults.Limits);
            Assert.True(!plan.TrackPointer(true, 100f, 100f, true), "the edit latches");
            Assert.True(!plan.TrackPointer(true, 100f, 100f, false), "Ctrl release or camera motion without pointer travel");
            Assert.True(!plan.TrackPointer(true, 104f, 104f, false), "less than six pixels");
            Assert.True(plan.TrackPointer(true, 107f, 100f, false), "deliberate ground motion");
            Assert.Near(3.5f, plan.Height, "retargeting retains the chosen altitude");
            plan.TrackPointer(false, 400f, 300f, false);
            Assert.True(!plan.TrackPointer(true, 700f, 100f, false), "first sample back over ground anchors again");
            Assert.True(plan.TrackPointer(true, 709f, 100f, false), "fresh deliberate motion after UI");
        }

        public static void ReplacingTheTurnFlightOrSourceInvalidatesTheExplicitPlan()
        {
            var turn = new object();
            var plan = new DestinationPlan(2f, 10, "wings instance A", turn);
            plan.EditHeight(2f, 1, FlightDefaults.Limits);
            Assert.True(plan.Matches(10, "wings instance A", turn), "same flight, source and turn");
            Assert.True(!plan.Matches(11, "wings instance A", turn), "new flight");
            Assert.True(!plan.Matches(10, "wings instance B", turn), "new source instance");
            Assert.True(!plan.Matches(10, "wings instance A", new object()), "even the same actor on a different turn");
        }

        public static void DestinationHeightsUseTheExistingLevelVerticalAndCombinedQuotes()
        {
            var plan = new DestinationPlan(0.5f);
            var level = AimPlan.Quote(0.5f, plan.Height, 8f, null, CombatMode.TurnBased, true, 12f);
            Assert.True(level.Sequence == AimSequence.MoveOnly && level.Allowed, "ordinary level move");
            Assert.Near(8f, level.CostMetres, "level price");
            plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
            var up = AimPlan.Quote(0.5f, plan.Height, 0f, null, CombatMode.TurnBased, true, 12f);
            var combined = AimPlan.Quote(0.5f, plan.Height, 8f, null, CombatMode.TurnBased, true, 12f);
            Assert.True(up.Sequence == AimSequence.VerticalOnly && combined.Sequence == AimSequence.Diagonal, "planner chooses the order");
            Assert.Near(2f, up.CostMetres, "only ascent");
            Assert.Near(10f, combined.CostMetres, "same travel and ascent price");
        }

        public static void OnlyNativeGroundMovementCanConfirmADestinationClick()
        {
            Assert.True(DestinationPlan.WorldMove(true, false, false, false), "ground movement");
            Assert.True(!DestinationPlan.WorldMove(false, false, false, false), "native attack or interaction");
            Assert.True(!DestinationPlan.WorldMove(true, true, false, false), "UI retains click");
            Assert.True(!DestinationPlan.WorldMove(true, false, true, false), "Shift selection and step");
            Assert.True(!DestinationPlan.WorldMove(true, false, false, true), "step mode without Shift");
        }

        public static void CtrlPinsThenReleaseMotionRetargetsWithoutDroppingTheFraction()
        {
            var plan = new DestinationPlan(1.37f);
            var bounds = new AltitudeLimits(0.5f, 9f);
            plan.Pin(1.37f, 200, 300);
            plan.Adjust(381.8f, 1080, 0.016f, bounds);
            Assert.Near(2.65f, plan.Height, "continuous");
            plan.Release(303, 382);
            Assert.True(!plan.TrackPointer(true, 304, 384, false), "release jitter");
            Assert.True(plan.TrackPointer(true, 320, 384, false), "move under pointer");
            plan.Pin(1.40f, 320, 384);
            plan.Adjust(482, 1080, 0.016f, bounds);
            Assert.Near(4.2f, plan.Height, "refinement starts at edit");
            plan.EditHeight(1.37f, -1, bounds);
            Assert.Near(3.2f, plan.Height, "keyboard retains fraction");
        }

        public static void AConsumedPressSurvivesPlanTeardownUntilItsReleaseFrameEnds()
        {
            var press = new DestinationPress();
            Assert.True(press.FreshDown(10, true, true), "fresh edge");
            press.Claim(10);
            Assert.True(!press.FreshDown(11, true, true) && press.Owns(11), "repeat cannot confirm a second order");
            Assert.True(!press.FreshDown(12, false, true) && press.Owns(12), "still held after the plan closes");
            Assert.True(!press.FreshDown(13, false, false) && press.Owns(13), "late game listeners cannot receive the release");
            Assert.True(!press.Owns(14) && press.FreshDown(14, true, true), "a fresh press belongs to the new context");
        }

        public static void ADestinationClickRequiresTheQuoteDisplayedBeforeIt()
        {
            var original = AimPlan.Quote(1f, 2f, 8f, null, CombatMode.TurnBased, true, 14f);
            var cheaper = AimPlan.Quote(1f, 2f, 7f, null, CombatMode.TurnBased, true, 14f);
            var approval = AimApproval.Of(original);
            Assert.True(approval.Refusal(cheaper, 1f, false) == null, "legacy approval still accepts a lower cost");
            Assert.True(approval.Refusal(cheaper, 1f, false, true) != null, "explicit destination needs the changed quote shown");
            Assert.True(approval.Refusal(original, 1f, false, true) == null, "the displayed plan still commits");
            original.ProjectedSustain = SustainKind.Hover;
            original.ProjectedChance = 50f;
            approval = AimApproval.Of(original);
            original.ProjectedChance = 65f;
            Assert.True(approval.Refusal(original, 1f, false, true) != null, "a materially changed displayed end-turn risk needs fresh confirmation");
        }

        public static void DestinationEditsStayWithinTheExistingFlightLimits()
        {
            var plan = new DestinationPlan(0.5f);
            plan.EditHeight(0.5f, -1, FlightDefaults.Limits);
            Assert.Near(FlightDefaults.Limits.Minimum, plan.Height, "preview cannot land a flyer");
            plan.EditHeight(0.5f, 40, FlightDefaults.Limits);
            Assert.Near(FlightDefaults.Limits.Maximum, plan.Height, "maximum height from current limits");
            Assert.True(new DestinationPlan(0.5f).OwnsCancel(true), "an automatic click waiting for its route can be canceled");
        }
    }
}
