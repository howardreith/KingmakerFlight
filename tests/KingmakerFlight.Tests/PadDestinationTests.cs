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

        public static void ControllerHintsUseTheCurrentDeviceAndPlanState()
        {
            Assert.True(PadDestinationInput.Hint(PadStyle.Xbox, false, false).Contains("B close"), "close");
            string ps = PadDestinationInput.Hint(PadStyle.PlayStation, true, false);
            Assert.True(ps.Contains("Cross fly") && ps.Contains("Circle cancel") && ps.Contains("Triangle land"), "PlayStation");
            string waiting = PadDestinationInput.Hint(PadStyle.Switch, true, true);
            Assert.True(waiting.Contains("A cancel") && !waiting.Contains("B fly"), "waiting only offers cancellation and landing");
        }
    }
}
