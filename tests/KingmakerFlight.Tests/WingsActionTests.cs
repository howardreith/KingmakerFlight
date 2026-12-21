using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The action bar's Wings icon: one click decides take off, turn the Wings on and take off, land, busy or refuse.</summary>
    public static class WingsActionTests
    {
        public static void StopBeforeRecognitionConsumesOnlyTheRealUnsubmittedLaunch()
        {
            object real = new object(), sibling = new object(), prediction = new object();
            var launch = new WingsLaunch(real);
            var other = new WingsLaunch(sibling);
            Assert.True(!launch.Claim(prediction), "temporary prediction interrupted");
            Assert.True(!launch.Claim(sibling), "other character moved");
            Assert.True(launch.Claim(real), "Stop owns rollback");
            Assert.True(!launch.Claim(real), "late recognition cannot submit");
            Assert.True(other.Claim(sibling), "sibling can submit");
            Assert.True(!other.Claim(sibling), "submitted once");
        }

        private static WingsClickState Grounded(bool sourceActive = true, bool toggleOn = true) => new WingsClickState
        {
            FlightActive = true, PartyControllable = true, Airborne = false, SourceActive = sourceActive, ToggleOn = toggleOn,
        };

        private static FlightQuote TakeoffQuote(CombatMode mode = CombatMode.OutOfCombat) =>
            new FlightQuote { Action = "takeoff", From = null, To = 3f, Metres = 3f, Mode = mode };

        public static void AGroundedClickWithActiveWingsTakesOff()
        {
            Assert.Equal(WingsClick.TakeOff, WingsAction.Decide(Grounded(), out string refusal), "active, recognized Wings");
            Assert.Null(refusal, "no refusal");
        }

        public static void AGroundedClickWithTheWingsOffTurnsThemOnThenTakesOff()
        {
            Assert.Equal(WingsClick.ActivateThenTakeOff, WingsAction.Decide(Grounded(sourceActive: false, toggleOn: false), out string _), "no second prerequisite click");
            WingsClickState restricted = Grounded(sourceActive: false, toggleOn: false);
            restricted.ToggleUnavailable = "its requirements are not met";
            Assert.Equal(WingsClick.Refuse, WingsAction.Decide(restricted, out string refusal), "the ability's restrictions are kept");
            Assert.True(refusal.Contains("cannot be turned on") && refusal.Contains("requirements"), "says why: " + refusal);
        }

        public static void AnAirborneClickLandsAndNeverTurnsTheWingsOff()
        {
            WingsClickState airborne = Grounded();
            airborne.Airborne = true;
            Assert.Equal(WingsClick.Land, WingsAction.Decide(airborne, out string _), "airborne: a voluntary landing");
            airborne.SourceActive = false;
            Assert.Equal(WingsClick.Land, WingsAction.Decide(airborne, out string _), "still a landing (the source check handles a lost source)");
        }

        public static void WingsOnButNotRecognizedIsRefusedWithTheDiagnosis()
        {
            WingsClickState state = Grounded(sourceActive: false, toggleOn: true);
            state.SourceProblem = "BuffWingsDemon: suppressed";
            Assert.Equal(WingsClick.Refuse, WingsAction.Decide(state, out string refusal), "toggle on, no recognized source");
            Assert.True(refusal.StartsWith(FlightControls.NoSource) && refusal.Contains("suppressed"), "the source refusal and its reason: " + refusal);
        }

        public static void APendingTransitionSuppressesDuplicateOrders()
        {
            WingsClickState state = Grounded();
            state.TransitionPending = true;
            state.PendingWhat = "taking off";
            Assert.Equal(WingsClick.Busy, WingsAction.Decide(state, out string refusal), "a second click while taking off");
            Assert.True(refusal.Contains("taking off"), "names what is under way: " + refusal);
            state.Airborne = true;
            state.PendingWhat = "landing";
            Assert.Equal(WingsClick.Busy, WingsAction.Decide(state, out refusal), "a second click while landing");
        }

        public static void AHeldPressIsBoundToTheOrderHeightAndCostItShowed()
        {
            var takeoff = new WingsPress { Decision = WingsClick.TakeOff, From = null, Allowed = true };
            Assert.True(WingsAction.PressHolds(takeoff, takeoff), "an unchanged press still stands");
            // Pressed while grounded; a key took the character off before the release: never a landing.
            Assert.True(!WingsAction.PressHolds(takeoff, new WingsPress { Decision = WingsClick.Land, From = 3f }), "a takeoff press does not land");
            // Pressed while flying at 3 m; a key climbed to 4 m before the release: never the larger descent.
            var land = new WingsPress { Decision = WingsClick.Land, From = 3f, Charged = true, CostMetres = 3f };
            Assert.True(!WingsAction.PressHolds(land, new WingsPress { Decision = WingsClick.Land, From = 4f, Charged = true, CostMetres = 4f }), "a landing from another height");
            Assert.True(!WingsAction.PressHolds(land, new WingsPress { Decision = WingsClick.Land, From = 3f, Charged = true, CostMetres = 3.5f }), "another cost");
            Assert.True(!WingsAction.PressHolds(land, new WingsPress { Decision = WingsClick.Land, From = 3f, Charged = false, CostMetres = 0f }), "free where it was charged");
            Assert.True(WingsAction.PressHolds(land, new WingsPress { Decision = WingsClick.Land, From = 3f, Charged = true, CostMetres = 3.004f }), "float noise is not a change");
            Assert.True(!WingsAction.PressHolds(new WingsPress { Decision = WingsClick.Busy }, takeoff), "a press that showed busy orders nothing later");
            Assert.True(WingsAction.HeldChanged.Contains("changed while it was held") && WingsAction.HeldChanged.Contains("Click it again"), "the refusal says what to do");
        }

        public static void APressThatShowedARefusalNeverCarriesTheOrderOutWhenTheRefusalClears()
        {
            // Grounded with active Wings in real-time combat: the takeoff is shown refused, free, from the ground. Combat
            // ends while the button is held: the same order, height, charge and cost, now allowed.
            var refused = new WingsPress { Decision = WingsClick.TakeOff, From = null, Allowed = false, Charged = false, CostMetres = 0f };
            var allowed = new WingsPress { Decision = WingsClick.TakeOff, From = null, Allowed = true, Charged = false, CostMetres = 0f };
            Assert.True(!WingsAction.PressHolds(refused, allowed), "a press that showed a refused takeoff does not take off at its release");
            // A landing shown refused for too little movement; the movement returns while the button is held.
            var noBudget = new WingsPress { Decision = WingsClick.Land, From = 3f, Allowed = false, Charged = true, CostMetres = 3f };
            var budget = new WingsPress { Decision = WingsClick.Land, From = 3f, Allowed = true, Charged = true, CostMetres = 3f };
            Assert.True(!WingsAction.PressHolds(noBudget, budget), "a press that showed a refused landing does not land at its release");
            Assert.True(!WingsAction.PressHolds(budget, noBudget), "and an allowed press whose order is refused by then is not that press either");
            Assert.True(WingsAction.PressHolds(budget, budget), "an allowed press, still allowed, stands");
            Assert.True(WingsAction.PressHolds(noBudget, noBudget), "a refused press, still refused, stands (its click shows the refusal)");
        }

        public static void TheHintNamesTheMinimumHeightTakeoffAndItsCost()
        {
            // The quotes are the controls' own, with the product's configuration: the takeoff height is the limits' minimum.
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            var controls = new FlightControls(controller, controller.Limits.Minimum, 1f);
            var body = new FakeBody("valerie");
            var free = new ControlContext { PartyControllable = true };
            string takeoff = WingsAction.Hint(Grounded(), controls.Quote(body, controls.TakeoffAltitude, free));
            Assert.Equal("Click to take off to 0.5 m. Free out of combat.", takeoff, "out of combat");
            string activate = WingsAction.Hint(Grounded(sourceActive: false, toggleOn: false), controls.Quote(body, controls.TakeoffAltitude, free));
            Assert.Equal("Click to take off to 0.5 m (turns the Wings on). Free out of combat.", activate, "with the Wings off");

            var budget = new FakeBudget { Remaining = 2f, Speed = 3f }; // 6 m left
            var turn = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget };
            string paid = WingsAction.Hint(Grounded(), controls.Quote(body, controls.TakeoffAltitude, turn));
            Assert.Equal("Click to take off to 0.5 m. Costs 1.6 ft of movement; 19.7 ft left this turn.", paid, "on the character's own turn");

            budget.Remaining = 0.3f / 3f; // 0.3 m left
            string refused = WingsAction.Hint(Grounded(), controls.Quote(body, controls.TakeoffAltitude, turn));
            Assert.True(refused.StartsWith("Click to take off to 0.5 m. Refused: not enough movement left") && refused.Contains("1.6 ft of movement"), refused);

            Assert.True(controls.Execute(body, FlightCommand.Ascend, free).Accepted, "take off");
            WingsClickState airborne = Grounded();
            airborne.Airborne = true;
            budget.Remaining = 2f;
            string landing = WingsAction.Hint(airborne, controls.Quote(body, null, turn));
            Assert.Equal("Click to land from 0.5 m. Costs 1.6 ft of movement; 19.7 ft left this turn.", landing, "the landing from the takeoff height");
        }

        public static void FlightOffOrAnotherCharacterKeepsTheGamesToggle()
        {
            WingsClickState off = Grounded();
            off.FlightActive = false;
            Assert.Equal(WingsClick.Native, WingsAction.Decide(off, out string _), "Flight disabled: the game's toggle");
            WingsClickState other = Grounded();
            other.PartyControllable = false;
            Assert.Equal(WingsClick.Native, WingsAction.Decide(other, out string _), "not the player's character");
            Assert.Null(WingsAction.Hint(off, TakeoffQuote()), "no Flight hint then");
        }

        public static void TheIconIsLitOnlyWhileFlightHoldsTheCharacterAirborne()
        {
            Assert.True(WingsAction.Lit(true, true), "airborne");
            Assert.True(!WingsAction.Lit(true, false), "grounded with visible Wings: unlit");
            Assert.True(!WingsAction.Lit(false, true), "Flight disabled");
        }

        public static void TheHintNamesTheNextClickAndItsCost()
        {
            string takeoff = WingsAction.Hint(Grounded(), TakeoffQuote());
            Assert.True(takeoff.Contains("take off to 3.0 m") && takeoff.Contains("Free out of combat"), takeoff);
            string activate = WingsAction.Hint(Grounded(sourceActive: false, toggleOn: false), TakeoffQuote());
            Assert.True(activate.Contains("turns the Wings on"), activate);
            var charged = new FlightQuote { Action = "takeoff", To = 3f, Metres = 3f, Mode = CombatMode.TurnBased, Charged = true, CostSeconds = 1f, RemainingSeconds = 2f, SpeedMetresPerSecond = 3f };
            string paid = WingsAction.Hint(Grounded(), charged);
            Assert.True(paid.Contains("Costs 9.8 ft of movement") && paid.Contains("19.7 ft left"), paid);
            WingsClickState airborne = Grounded();
            airborne.Airborne = true;
            var landing = new FlightQuote { Action = "land", From = 3f, To = null, Metres = 3f, Mode = CombatMode.TurnBased, Refusal = "not enough movement left" };
            string refused = WingsAction.Hint(airborne, landing);
            Assert.True(refused.Contains("land from 3.0 m") && refused.Contains("Refused: not enough movement left"), refused);
        }
    }
}
