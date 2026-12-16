using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class PadDestinationTests
    {
        private static PadDestinationInput Ready()
        {
            var pad = new PadDestinationInput();
            pad.Sample(0f, false, false, false, false, false, false);
            return pad;
        }

        public static void AModalOrNewTurnMustFirstSeeNeutralInput()
        {
            var pad = Ready();
            pad.Sample(0.9f, false, false, false, false, true, false);
            pad.Reset();
            Assert.True(!pad.Sample(0.8f, false, false, false, false, true, false) && !pad.Retarget, "held stick suppressed");
            Assert.True(!pad.Sample(0f, true, false, false, true, true, false) && !pad.Confirm, "held button suppressed");
            pad.Sample(0f, false, false, false, false, false, false);
            Assert.True(pad.Sample(0f, true, true, false, false, false, false) && pad.HeightSteps == 1, "fresh upward edit");
        }

        public static void DeflectedOpenerShowsOnlyTheReleaseThatCanArmIt()
        {
            var pad = new PadDestinationInput();
            pad.Sample(0.7f, true, false, false, false, false, false);
            string text = PadDestinationInput.Hint(PadStyle.Xbox, false, false, needsNeutral: pad.NeedsNeutral);
            Assert.True(text.Contains("release") && !text.Contains("B close") && !pad.CanLand, "no premature actions");
            pad.Sample(0f, false, false, false, false, false, false);
            Assert.True(!pad.NeedsNeutral && pad.CanLand && pad.Back(true, false, 0f), "fresh close after release");
        }

        public static void DriftDoesNotRecreateACancelledPlan()
        {
            var pad = Ready();
            pad.Sample(0.22f, false, false, false, false, false, false);
            Assert.True(!pad.Retarget && !pad.BeginsAim, "drift ignored");
            pad.Sample(0.5f, false, false, false, false, false, false);
            Assert.True(pad.Retarget && pad.BeginsAim, "first deliberate movement starts from the current column");
            pad.Sample(0.4f, false, false, false, false, false, false);
            Assert.True(pad.Retarget && !pad.BeginsAim, "continuous motion accumulates");
            pad.Sample(0.1f, false, false, false, false, false, false);
            Assert.True(!pad.Retarget && !pad.Confirm, "release is not an order");
            pad.Sample(0.5f, false, false, false, false, false, false);
            Assert.True(pad.BeginsAim, "after a camera pan reproject only on a new stick gesture");
        }

        public static void ACombinedPressNeverApprovesItsOwnEditOrRetarget()
        {
            var pad = Ready();
            pad.Sample(0f, true, true, false, true, true, false);
            Assert.True(pad.HeightSteps == 1 && !pad.Confirm, "D-pad up and A only edit");
            pad.Sample(0.5f, true, false, true, true, true, false);
            Assert.True(pad.HeightSteps == -1 && pad.Retarget && !pad.Confirm, "retarget and lower");
            pad.Sample(0.5f, true, false, false, true, true, false);
            Assert.True(pad.Retarget && !pad.Confirm, "a changed column must be shown");
            pad.Sample(0f, true, false, false, true, false, false);
            Assert.True(!pad.Confirm, "unknown or refused");
            pad.Sample(0f, true, false, false, false, true, false);
            Assert.True(!pad.Confirm, "held A is not a fresh press");
            pad.Sample(0f, true, false, false, true, true, false);
            Assert.True(pad.Confirm, "fresh A after displaying the allowed quote");
        }

        public static void AWaitingApprovalCannotBeReplacedByAnotherPadAction()
        {
            var pad = Ready();
            Assert.True(pad.Sample(0.8f, true, true, false, true, true, true), "cancel remains available");
            Assert.True(!pad.Confirm && pad.HeightSteps == 0 && !pad.Retarget, "no parallel approval");
        }

        public static void CancelRetainsBackButNotTheDeflectedAimOrA()
        {
            var pad = Ready();
            pad.Sample(0.7f, true, false, false, false, true, false);
            Assert.True(pad.Retarget && !pad.Back(true, true, 0.7f), "first B cancels");
            pad.Sample(0.7f, false, false, false, false, false, false);
            Assert.True(!pad.Retarget && !pad.Back(false, false, 0.7f), "no new aim on release");
            pad.Sample(0.7f, true, false, false, true, true, false);
            Assert.True(!pad.Confirm && !pad.Back(true, false, 0.7f) && pad.Closing && !pad.CanLand, "second B owns close");
            Assert.True(!pad.Back(false, false, 0.7f), "still holding the layer");
            Assert.True(pad.Back(false, false, 0f), "release closes without a third B");
            pad = Ready();
            Assert.True(!pad.Back(true, true, 0f) && pad.Back(true, false, 0f), "two stationary edges");
        }

        public static void StepOwnershipAlsoAppliesToNonPilotDestinationQuotes()
        {
            foreach (bool taken in new[] { false, true })
            {
                string reason = PilotRules.StepRefusal(taken, true);
                Assert.True(reason == (taken ? PilotRules.AfterFiveFootStep : PilotRules.FiveFootStepModeOn), "taken has priority");
                foreach (float height in new[] { 0.5f, 1.5f })
                {
                    var plan = new DestinationPlan(0.5f);
                    if (height > 0.5f) plan.EditHeight(0.5f, 1, FlightDefaults.Limits);
                    var open = AimPlan.Quote(0.5f, height, 3f, null, CombatMode.TurnBased, true, 12f);
                    var blocked = AimPlan.Quote(0.5f, height, 3f, null, CombatMode.TurnBased, true, 12f,
                        PilotRules.CheckStep(false, true, false) ? reason : null);
                    var pad = Ready();
                    pad.Sample(0f, true, false, false, true, blocked.Allowed, false);
                    Assert.True(open.Allowed && !blocked.Allowed && !pad.Confirm && !plan.AcceptsEnter(blocked.Allowed, false),
                        "selected or spent step blocks ordinary travel despite the full budget");
                }
            }
            Assert.True(!PilotRules.CheckStep(false, false, false) && !PilotRules.CheckStep(false, true, true)
                && PilotRules.CheckStep(true, false, true), "legacy and pilot vertical behavior unchanged");
        }

        public static void ADisplayedLandingIsBoundToHeightAndPrice()
        {
            var shown = new FlightQuote { From = 0.5f, Mode = CombatMode.TurnBased, Charged = true,
                CostSeconds = 0.1f, SpeedMetresPerSecond = 5f, RemainingSeconds = 2f };
            var live = shown;
            live.RemainingSeconds -= 0.03f;
            Assert.True(PadDestinationInput.SameLanding(shown, live), "walk changed the balance but can still pay");
            live.From = 0.52f;
            Assert.True(!PadDestinationInput.SameLanding(shown, live), "a real height change needs a fresh quote");
            live = shown;
            live.CostSeconds += 0.01f;
            Assert.True(!PadDestinationInput.SameLanding(shown, live), "a different price cannot be substituted");
            live = shown;
            live.Refusal = "insufficient budget";
            Assert.True(!PadDestinationInput.SameLanding(shown, live), "a refusal cannot land");
        }

        public static void OnlyActionableMarksOfferFly()
        {
            foreach (bool waiting in new[] { true, false })
            {
                string text = PadDestinationInput.Hint(PadStyle.Xbox, true, waiting);
                Assert.True(!text.Contains("A fly") && text.Contains("B cancel"), "cross, refused or searching");
            }
            Assert.True(PadDestinationInput.Hint(PadStyle.Xbox, true, false, true).Contains("A fly"), "allowed");
            Assert.True(PadDestinationInput.Hint(PadStyle.Xbox, false, false, false, true).Contains("release"), "closing");
        }

        public static void ControllerHintsUseTheCurrentDeviceAndPlanState()
        {
            Assert.True(PadDestinationInput.Hint(PadStyle.Xbox, false, false).Contains("B close"), "close");
            string ps = PadDestinationInput.Hint(PadStyle.PlayStation, true, false, true);
            Assert.True(ps.Contains("Cross fly") && ps.Contains("Circle cancel") && ps.Contains("Triangle land"), "PlayStation");
            string waiting = PadDestinationInput.Hint(PadStyle.Switch, true, true);
            Assert.True(waiting.Contains("A cancel") && !waiting.Contains("B fly"), "waiting only offers cancellation and landing");
        }
    }
}
