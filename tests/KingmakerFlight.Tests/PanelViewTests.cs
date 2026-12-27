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

        public static void AConfirmHeldThroughAnotherOrderOrAModeChangeDoesNotAct()
        {
            // Sprint 18 (Codex R2, R1-F1): pressed on a climb's offer; before release another command replaced the course and
            // finished (or the combat mode went and came back), and the panel shows the same height, plan, cost and terms.
            const string climb = "Climb to 4.0 m?\nFly check DC 20: Fly +2, 15% to succeed.";
            var pressed = new PanelView("a", 3f, 4f, climb, "3.048|wings|1|-", "7|2");
            Assert.Null(PanelView.Changed(pressed, new PanelView("a", 3f, 4f, climb, "3.048|wings|1|-", "7|2")), "nothing came between");
            Assert.Equal("another order or combat mode began", PanelView.Changed(pressed, new PanelView("a", 3f, 4f, climb, "3.048|wings|1|-", "8|2")), "a replacing order, already finished");
            Assert.Equal("another order or combat mode began", PanelView.Changed(pressed, new PanelView("a", 3f, 4f, climb, "3.048|wings|1|-", "7|4")), "a combat-mode round trip");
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

        public static void AnOrdersReceiptKeepsTheSpeedAndMovementItWasDecidedOn()
        {
            // Owner review of Sprint 06: the key message multiplied the seconds spent by the unit's speed read afterwards.
            // Turn-based, 3 m/s, 4 s (12 m) left: takeoff to 0.5 m, climb to 1.5 m, then land; after each command the
            // unit's speed changes (as a landing into Grease does), and the receipt must not follow it.
            var limits = new AltitudeLimits(0.5f, 9f);
            var controls = new FlightControls(new FlightController(limits), limits.Minimum, 1f);
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Speed = 3f, Remaining = 4f };
            var turn = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget };

            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, turn);
            budget.Speed = 1f;
            Assert.True(takeoff.Receipt.Charged, "the takeoff was charged");
            Assert.Near(0.5f, takeoff.Receipt.SpentMetres, "0.5 m spent, at the speed it was decided on");
            Assert.Near(11.5f, takeoff.Receipt.RemainingMetres, "11.5 m left, from the same reading");
            // The key's own message (FlightInput shows exactly FlightPanelText.KeyMessage after the character's name).
            Assert.Equal("flying at 0.5 m (1.6 ft of movement spent; 37.7 ft left this turn).", FlightPanelText.KeyMessage(takeoff), "the takeoff key's message");

            budget.Speed = 3f;
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, turn);
            Assert.Near(1f, climb.Receipt.SpentMetres, "the climb's metre");
            Assert.Near(10.5f, climb.Receipt.RemainingMetres, "10.5 m left");

            ControlResult land = controls.Execute(body, FlightCommand.Land, turn);
            budget.Speed = 0f; // prone in what it landed in
            Assert.True(land.Accepted && land.Receipt.Charged, "the landing was charged: " + land);
            Assert.Near(1.5f, land.Receipt.SpentMetres, "1.5 m spent by the landing, whatever the speed is now");
            Assert.Near(9f, land.Receipt.RemainingMetres, "9 m left by the landing's own reading");
            Assert.Equal("landed (4.9 ft of movement spent; 29.5 ft left this turn).", FlightPanelText.KeyMessage(land), "the landing key's message, the speed now being 0");

            // Nothing charged: no receipt (a refusal; a free change out of combat).
            budget.Speed = 3f;
            budget.Remaining = 0.1f;
            ControlResult refused = controls.Execute(body, FlightCommand.Ascend, turn);
            Assert.True(!refused.Accepted && !refused.Receipt.Charged, "a refusal has no receipt");
            Assert.True(!FlightPanelText.KeyMessage(refused).Contains("spent"), "and its message no cost: " + FlightPanelText.KeyMessage(refused));
            ControlResult free = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true });
            Assert.True(free.Accepted && !free.Receipt.Charged, "a free takeoff has no receipt");

            // A settled arrival (the walk overran its route by 3 cm, so the turn truly had 0.97 m for the 1 m climb, and
            // the budget the climb was decided on counted the 3 cm as still there): the waived part is in neither figure.
            MovementReceipt settled = new MovementReceipt(3f, 1f / 3f, 1f / 3f).Less(0.01f);
            Assert.Near(1f - 0.03f, settled.SpentMetres, "the climb less the waived 3 cm");
            Assert.Near(0f, settled.RemainingMetres, "and nothing left, as the turn itself says");
        }

        public static void OrdinaryMouseAndKeyboardPlayHasNoPanel()
        {
            Assert.True(!PanelDisplay.Shown(false, false), "no panel with mouse and keyboard by default");
            Assert.True(PanelDisplay.Shown(false, true), "the diagnostic option shows it with the mouse");
            Assert.True(PanelDisplay.Shown(true, false), "open gamepad flight mode shows it as its overlay");
            Assert.True(PanelDisplay.Shown(true, true), "and so do both together");
            Assert.True(PanelDisplay.DiagnosticLabel.Contains("off by default"), "the option says it is off by default");
        }
    }
}
