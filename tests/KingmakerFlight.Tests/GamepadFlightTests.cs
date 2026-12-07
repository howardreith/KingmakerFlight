using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class GamepadFlightTests
    {
        public static void TheModeOpensOnlyFromItsButtonAndOnlyWithThePanelShown()
        {
            var mode = new GamepadFlightMode();
            Assert.Equal(PanelAction.None, mode.Press(PadButton.Open, false, false, false), "no panel: the press is the game's");
            Assert.Equal(PanelAction.None, mode.Press(PadButton.Confirm, true, false, false), "closed: other buttons are the game's");
            Assert.Equal(PanelAction.None, mode.Press(PadButton.DPadUp, true, false, false), "closed: the D-pad is the game's");
            Assert.Equal(PanelAction.OpenMode, mode.Press(PadButton.Open, true, false, false), "opened");
            Assert.True(mode.IsOpen, "open");
        }

        public static void TheOpenModeChoosesAHeightConfirmsCancelsLandsAndCloses()
        {
            var mode = new GamepadFlightMode();
            mode.Press(PadButton.Open, true, false, false);
            Assert.Equal(PanelAction.Raise, mode.Press(PadButton.DPadUp, true, false, false), "D-pad up raises");
            Assert.Equal(PanelAction.Lower, mode.Press(PadButton.DPadDown, true, true, false), "D-pad down lowers");
            Assert.Equal(PanelAction.None, mode.Press(PadButton.Confirm, true, false, false), "nothing planned: confirm does nothing");
            Assert.Equal(PanelAction.Confirm, mode.Press(PadButton.Confirm, true, true, false), "a plan: confirm");
            Assert.Equal(PanelAction.Cancel, mode.Press(PadButton.Decline, true, true, true), "a plan: decline cancels it");
            Assert.True(mode.IsOpen, "cancelling keeps the mode open");
            Assert.Equal(PanelAction.None, mode.Press(PadButton.Land, true, false, false), "grounded: land does nothing");
            Assert.Equal(PanelAction.Land, mode.Press(PadButton.Land, true, false, true), "airborne: land");
            Assert.Equal(PanelAction.CloseMode, mode.Press(PadButton.Decline, true, false, true), "nothing planned: decline closes");
            Assert.True(!mode.IsOpen, "closed");
            mode.Press(PadButton.Open, true, false, false);
            Assert.Equal(PanelAction.CloseMode, mode.Press(PadButton.Open, true, true, false), "the open button closes too");
        }

        public static void TheModeClosesWhenThePanelGoesAway()
        {
            var mode = new GamepadFlightMode();
            mode.Press(PadButton.Open, true, false, false);
            Assert.Equal(PanelAction.CloseMode, mode.Press(PadButton.DPadUp, false, false, false), "the panel went away: closed, nothing raised");
            Assert.True(!mode.IsOpen, "closed");
            mode.Press(PadButton.Open, true, false, false);
            Assert.True(mode.Close() && !mode.Close(), "Close reports whether it was open");
        }

        public static void TheHintsNameThePadsButtonsAndOnlyWhatTheyDoNow()
        {
            Assert.Equal("RS: flight controls", GamepadHints.Line(PadStyle.Xbox, "RS", false, false, false), "closed");
            Assert.Equal("D-pad up/down: height   B: close", GamepadHints.Line(PadStyle.Xbox, "RS", true, false, false), "open, grounded, nothing planned");
            Assert.Equal("D-pad up/down: height   Cross: confirm   Circle: cancel   Triangle: land", GamepadHints.Line(PadStyle.PlayStation, "R3", true, true, true), "open, airborne, planned");
        }
    }
}
