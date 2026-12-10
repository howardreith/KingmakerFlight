using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// A held panel click acts only on what its press began on (Pro S04-9-F1): the native panel refreshes between press
    /// and release, and <see cref="PanelView.Changed"/> decides whether the click may act.
    /// </summary>
    public static class PanelViewTests
    {
        private const string LandAt3 = "Landing: Costs 9.8 ft of movement; 20.2 ft left this turn.";
        private const string LandAt4 = "Landing: Costs 13.1 ft of movement; 16.9 ft left this turn.";

        public static void AnUnchangedPanelLetsTheClickAct()
        {
            Assert.Null(PanelView.Changed(new PanelView("a", 3f, null, LandAt3), new PanelView("a", 3f, null, LandAt3)), "unchanged landing");
            Assert.Null(PanelView.Changed(new PanelView("a", null, 3f, "Take off to 3.0 m?\nFree out of combat."), new PanelView("a", null, 3f, "Take off to 3.0 m?\nFree out of combat.")), "unchanged takeoff");
        }

        public static void ALandHeldWhileTheSelectionChangesToAnotherFlyerDoesNotAct()
        {
            // Pressed on airborne A; before release the panel shows airborne B at the same height and price.
            Assert.Equal("the selection changed", PanelView.Changed(new PanelView("a", 3f, null, LandAt3), new PanelView("b", 3f, null, LandAt3)), "another flyer");
            Assert.Equal("the selection changed", PanelView.Changed(new PanelView("a", 3f, null, LandAt3), new PanelView(null, null, null, null)), "nothing shown");
        }

        public static void ALandHeldWhileTheHeightChangesDoesNotActAtTheNewPrice()
        {
            Assert.Equal("the character's height changed", PanelView.Changed(new PanelView("a", 3f, null, LandAt3), new PanelView("a", 4f, null, LandAt4)), "3 m to 4 m");
            Assert.Equal("the character's height changed", PanelView.Changed(new PanelView("a", 3f, null, LandAt3), new PanelView("a", null, null, "")), "landed meanwhile");
        }

        public static void AConfirmHeldWhileThePlanOrItsCostChangesDoesNotAct()
        {
            var pressed = new PanelView("a", 3f, 5f, "Climb to 5.0 m?\nCosts 6.6 ft of movement; 20.2 ft left this turn.");
            Assert.Equal("the planned order changed", PanelView.Changed(pressed, new PanelView("a", 3f, 6f, "Climb to 6.0 m?\nCosts 9.8 ft of movement; 20.2 ft left this turn.")), "plan raised");
            Assert.Equal("the planned order changed", PanelView.Changed(pressed, new PanelView("a", 3f, null, "")), "plan discarded");
            Assert.Equal("the cost shown changed", PanelView.Changed(pressed, new PanelView("a", 3f, 5f, "Climb to 5.0 m?\nRefused: not enough movement left this turn.")), "same plan, new cost");
        }

        public static void APressWhoseViewWasDiscardedDoesNotAct()
        {
            Assert.Equal("the panel changed", PanelView.Changed(null, new PanelView("a", 3f, null, LandAt3)), "view discarded when the panel hid");
        }

        public static void AKeyOrdersMessageSaysWhatItSpent()
        {
            Assert.Equal("flying at 0.5 m (1.6 ft of movement spent; 38.4 ft left this turn).", FlightPanelText.WithSpent("flying at 0.5 m.", 0.5f, 11.7f), "the takeoff's cost and what is left");
            Assert.Equal("landed.", FlightPanelText.WithSpent("landed.", 0f, 12f), "nothing spent (out of combat): the message as it was");
            Assert.Equal("landed (1.6 ft of movement spent; 0 ft left this turn).", FlightPanelText.WithSpent("landed.", 0.5f, -0.01f), "never a negative remainder");
        }

        public static void OrdinaryMouseAndKeyboardPlayHasNoPanel()
        {
            Assert.True(!PanelDisplay.Shown(false, false), "no panel with mouse and keyboard by default");
            Assert.True(PanelDisplay.Shown(false, true), "the diagnostic option shows it with the mouse");
            Assert.True(PanelDisplay.Shown(true, false), "the game's gamepad mode keeps it as the controller's overlay");
            Assert.True(PanelDisplay.Shown(true, true), "and so do both together");
            Assert.True(PanelDisplay.DiagnosticLabel.Contains("off by default"), "the option says it is off by default");
        }
    }
}
