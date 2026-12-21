using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    // Drop into tests/KingmakerFlight.Tests. Production Core only, no game or lab hooks.
    public static class ReviewSpellHoldTests
    {
        public static void RefusedFlyLandingDoesNotHoldAClimb() => Check(true, false);
        public static void RefusedWingsLandingDoesNotHoldAClimb() => Check(false, false);
        public static void AffordableFlyLandingHoldsAClimb() => Check(true, true);
        public static void AffordableWingsLandingHoldsAClimb() => Check(false, true);

        private static void Check(bool spell, bool affordable)
        {
            const float start = 7.5f, target = 8.5f, distance = 1f, atPress = 8f;
            float before = affordable ? 12f : 3.1f;
            AimQuote climb = AimPlan.Quote(start, target, distance, null, CombatMode.TurnBased,
                true, before, null, null, null, spell ? FlightRates.FlySpell : FlightRates.Wings);
            Assert.True(climb.Allowed, "the original climb fits: " + climb.Refusal);
            Assert.Near(spell ? 3f : 2f, climb.CostMetres, "approved climb");
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            var controls = new FlightControls(controller, 0.5f, 1f);
            var body = new FakeBody("flyer");
            string source = spell ? "FlyBuff#1" : "Wings#1";
            Assert.True(controller.TryTakeOff(body, start, source) == null, "start");
            var path = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, distance) }, start, target);
            for (int i = 0; i <= 10; ++i) path.Observe(1, 0f, i * 0.05f, true);
            Assert.Near(atPress, path.Altitude, "halfway");
            Assert.True(controller.TrySetAltitude(body, path.Altitude) == null, "mid-climb altitude");
            path.RecordWrittenAltitude(path.Altitude);
            float speed = spell ? 6.096f : 3.048f;
            var budget = new FakeBudget { ActingId = "flyer", Speed = speed, Remaining = before / speed };
            var charge = new ProgressCharge(climb.CostMetres, climb.RouteMetres, speed);
            charge.ObserveWalk(0.5f / speed, speed);
            charge.Charged(charge.DueAt(path.ConfirmedFraction, path.WrittenChangeFraction));
            budget.Spend(body.Id, (0.5f + charge.ChargedMetres) / speed);
            Assert.Near(before - (spell ? 1.5f : 1f), budget.Remaining * speed, "halfway budget");
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true,
                Budget = budget, AscentFactor = spell ? 2f : 1f, DescentFactor = spell ? 0.5f : 1f, Source = source };
            FlightQuote land = controls.Quote(body, null, context);
            Assert.Near(spell ? 4f : 8f, land.CostMetres, "landing price");
            Assert.Equal(affordable, land.Allowed, "landing affordability");
            WingsClick click = spell
                ? FlyAction.Decide(new FlyClickState { FlightActive = true, PartyControllable = true, Airborne = true,
                    OnThisEffect = true, EffectActive = true, SecondsLeft = 200 }, out string _)
                : WingsAction.Decide(new WingsClickState { FlightActive = true, PartyControllable = true,
                    Airborne = true, SourceActive = true, ToggleOn = true }, out string _);
            Assert.Equal(WingsClick.Land, click, "right icon");
            bool held = false;
            HeldPressCapture.Capture(() => new WingsPress { Decision = click, Allowed = land.Allowed,
                Charged = land.Charged, From = land.From, CostMetres = land.CostMetres },
                WingsAction.HoldsFlight, () => held = true);
            Assert.Equal(affordable, held, "hold only for a legal landing. Quote: " + land.Refusal);
        }
    }
}
