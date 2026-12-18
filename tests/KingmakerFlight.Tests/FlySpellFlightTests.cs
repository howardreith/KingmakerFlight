using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 13 stage B: the Fly spell's profile, speed and prices, and the recipient's command, with no game.</summary>
    public static class FlySpellFlightTests
    {
        public static void TheMissionsPricingExamplesHold()
        {
            // H horizontal route, V height (metres), bend fees excluded.
            FlightRates fly = FlightRates.FlySpell;
            Assert.Near(4f, fly.Ordinary(4f, 2f, 2f), "pilot off: 4 m ahead, level");
            Assert.Near(8f, fly.Ordinary(4f, 1f, 3f), "pilot off: 4 m ahead and 2 m up = H + 2V");
            Assert.Near(4f, fly.Ordinary(0f, 1f, 3f), "pilot off: 2 m straight up = 2V");
            Assert.Near(2f, fly.Ordinary(0f, 5f, 1f), "pilot off: 4 m straight down = V/2");
            Assert.Near(5f, fly.Ordinary(4f, 3f, 1f), "pilot off: 4 m ahead and 2 m down = H + V/2");
            ManeuverCost Pilot(float h, float from, float to) => ManeuverCost.Of(h, from, to, new List<RouteBend>(), fly.DescentShare);
            Assert.Near(4f, Pilot(4f, 2f, 2f).TotalMetres, "pilot on: 4 m ahead, level");
            Assert.Near(6f, Pilot(4f, 1f, 3f).TotalMetres, "pilot on: 4 m ahead and 2 m up = max(H, V) + V");
            ManeuverCost vertical = Pilot(0f, 1f, 3f);
            Assert.Near(4f, vertical.TotalMetres, "pilot on: 2 m straight up = 4 m");
            Assert.True(vertical.CheckDc == FlyRules.SteepAscentDc, "pilot on: a vertical climb carries the steep-ascent check");
            Assert.Near(2f, Pilot(0f, 5f, 1f).TotalMetres, "pilot on: 4 m straight down = max(H, V/2)");
            Assert.Near(4f, Pilot(4f, 3f, 1f).TotalMetres, "pilot on: 4 m ahead and 2 m down = max(H, V/2)");
            Assert.True(Pilot(0f, 5f, 1f).Breakdown().Contains("(double speed)"), "the breakdown names the double-speed descent");
        }

        public static void TheWingsKeepTheirPrices()
        {
            FlightRates wings = FlightRates.Wings;
            Assert.Near(6f, wings.Ordinary(4f, 1f, 3f), "pilot off: H + V up");
            Assert.Near(6f, wings.Ordinary(4f, 3f, 1f), "pilot off: H + V down");
            Assert.Near(4f, ManeuverCost.Of(0f, 5f, 1f, new List<RouteBend>()).TotalMetres, "pilot on: the Wings descend at normal speed");
            Assert.Near(7f, AimPlan.Quote(2f, 3f, 6f, null, CombatMode.TurnBased, true, 9f, null, null).CostMetres, "the default quote keeps 0.1.2's route + rise");
            Assert.Equal(FlightRates.Wings.AscentFactor, default(FlightRates).AscentFactor, "unset rates are the Wings'");
            Assert.Equal(FlightRates.Wings.DescentShare, default(FlightRates).DescentShare, "unset rates are the Wings'");
        }

        public static void AnAimedOrderOnTheSpellIsQuotedAtItsRates()
        {
            AimQuote up = AimPlan.Quote(1f, 3f, 4f, null, CombatMode.TurnBased, true, 20f, null, null, null, FlightRates.FlySpell);
            Assert.Near(8f, up.CostMetres, "pilot off: 4 m ahead and 2 m up");
            AimQuote down = AimPlan.Quote(3f, 1f, 4f, null, CombatMode.TurnBased, true, 20f, null, null, null, FlightRates.FlySpell);
            Assert.Near(5f, down.CostMetres, "pilot off: 4 m ahead and 2 m down");
            AimQuote tight = AimPlan.Quote(5f, 1f, 0f, null, CombatMode.TurnBased, true, 2f, null, null, null, FlightRates.FlySpell);
            Assert.True(tight.Allowed, "4 m straight down fits in exactly 2 m: " + tight.Refusal);
            AimQuote short_ = AimPlan.Quote(1f, 3f, 4f, "no path yet", CombatMode.TurnBased, true, 3.9f, null, null, null, FlightRates.FlySpell);
            Assert.True(short_.Refusal != null && short_.Refusal.Contains("height alone"), "a 2 m climb alone needs 4 m on the spell: " + short_.Refusal);
            AimQuote free = AimPlan.Quote(1f, 3f, 4f, null, CombatMode.OutOfCombat, false, 0f, null, null, null, FlightRates.FlySpell);
            Assert.True(free.CostMetres == 0f, "out of combat nothing is charged");
        }

        public static void HeightKeysAndALandingOnTheSpellPayItsRatesAndATakeoffDoesNot()
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var body = new FakeBody("flyer");
            var budget = new FakeBudget { ActingId = "flyer", Remaining = 6f, Speed = 6.096f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f, DescentFactor = 0.5f, Source = "FlyBuff#1" };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(takeoff.Accepted, "takeoff: " + takeoff.Refusal);
            Assert.Near(0.5f / 6.096f, budget.Spent.Sum(), "the 0.5 m takeoff costs 0.5 m, never doubled");
            budget.Spent.Clear();
            Assert.True(controls.Execute(body, FlightCommand.Ascend, context).Accepted, "climb");
            Assert.Near(2f / 6.096f, budget.Spent.Sum(), "1 m up costs 2 m");
            budget.Spent.Clear();
            Assert.True(controls.Execute(body, FlightCommand.Descend, context).Accepted, "descent");
            Assert.Near(0.5f / 6.096f, budget.Spent.Sum(), "1 m down costs 0.5 m");
            budget.Spent.Clear();
            FlightQuote landing = controls.Quote(body, null, context);
            Assert.Near(0.25f, landing.CostMetres, "landing from 0.5 m is quoted at 0.25 m");
            ControlResult land = controls.Execute(body, FlightCommand.Land, context);
            Assert.True(land.Accepted, "landing: " + land);
        }

        public static void AnOverloadRefusesOnlyTheTakeoff()
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var body = new FakeBody("flyer");
            var context = new ControlContext { PartyControllable = true, Source = "FlyBuff#1", TakeoffRefusal = FlySpellRules.LoadRefusal(true) };
            ControlResult refused = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(!refused.Accepted && refused.Refusal == FlySpellRules.LoadRefusal(true), "an overloaded takeoff is refused: " + refused.Refusal);
            Assert.True(controls.Quote(body, 0.5f, context).Refusal == FlySpellRules.LoadRefusal(true), "and quoted as refused");
            Assert.Null(FlySpellRules.LoadRefusal(false), "a heavy load or less is carried");
        }

        public static void TheSpellsSpeedIsSixtyOrFortyFeetAppliedOnce()
        {
            Assert.Equal(60, FlySpellRules.FlySpeedFeet(false, false), "unburdened");
            Assert.Equal(40, FlySpellRules.FlySpeedFeet(true, false), "medium or heavy armor");
            Assert.Equal(40, FlySpellRules.FlySpeedFeet(false, true), "medium or heavy load");
            Assert.Equal(40, FlySpellRules.FlySpeedFeet(true, true), "both: the reduction applies once");
            Assert.Near(18.288f, FlySpellRules.MetresPerSecond(60) * 3f, "a fresh 3 s move at 60 ft covers 18.288 m");
            Assert.Near(12.192f, FlySpellRules.MetresPerSecond(40) * 3f, "and at 40 ft 12.192 m");
        }

        public static void TheSpellsProfileAndFlyCheckCountEachPartOnce()
        {
            ManeuverProfile cl5 = ManeuverProfile.ForSpell(SpellSources.FlightFly, 5, 60);
            Assert.True(cl5.Propulsion == Propulsion.Magical && cl5.Maneuverability == ManeuverabilityCategory.Good && !cl5.AutomaticHover && cl5.PilotApplies, "magical, Good, no hover");
            Assert.Equal(2, cl5.SourceBonus, "half of caster level 5, rounded down");
            Assert.True(cl5.FlySpeedFeet == 60 && cl5.Rates.AscentFactor == 2f && cl5.Rates.DescentShare == 0.5f, "the spell's speed and rates");
            var inputs = new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Medium };
            FlyModifier m5 = FlyModifier.Compose(inputs, cl5);
            Assert.Equal(8, m5.Total, "CL 5, Medium, Dex +2, no penalty: +8 (" + m5.Describe() + ")");
            Assert.Equal(5, m5.Parts.Count, "Dex, armor check, size, Good, the spell: each once");
            Assert.True(m5.Parts.Any(p => p.Label.StartsWith("Fly CL 5") && p.Value == 2) && m5.Parts.Any(p => p.Label == "good" && p.Value == 4), m5.Describe());
            Assert.Equal(9, FlyModifier.Compose(inputs, ManeuverProfile.ForSpell(SpellSources.CallOfTheWildFly, 6, 40)).Total, "CL 6 gives +9");
            Assert.Equal(-1, FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 0, ArmorCheckPenalty = -6, Size = CreatureSize.Medium }, ManeuverProfile.ForSpell(SpellSources.FlightFly, 2, 40)).Total,
                "the signed armor and load penalty counts: 0 - 6 + 0 + 4 + 1");
            Assert.True(ManeuverProfiles.All.All(p => p.Rates.AscentFactor == 1f && p.Rates.DescentShare == 1f && p.FlySpeedFeet == null && p.SourceBonus == 0), "the Wings profiles are unchanged");
        }

        private static FlyClickState Ready() => new FlyClickState { FlightActive = true, PartyControllable = true, EffectActive = true, SecondsLeft = 298.4 };

        public static void TheRecipientsCommandTakesOffLandsAndExplains()
        {
            Assert.Equal(WingsClick.TakeOff, FlyAction.Decide(Ready(), out string _), "grounded with a live spell: take off");
            FlyClickState up = Ready();
            up.Airborne = true;
            up.OnThisEffect = true;
            Assert.Equal(WingsClick.Land, FlyAction.Decide(up, out string _), "airborne on it: land");
            up.OnThisEffect = false;
            Assert.Equal(WingsClick.Refuse, FlyAction.Decide(up, out string other), "airborne on the Wings: not this command's flight");
            Assert.True(other.Contains("another source"), other);
            FlyClickState ended = Ready();
            ended.EffectActive = false;
            Assert.Equal(WingsClick.Refuse, FlyAction.Decide(ended, out string gone), "the spell ended");
            Assert.True(gone.Contains("ended"), gone);
            FlyClickState heavy = Ready();
            heavy.LoadRefusal = FlySpellRules.LoadRefusal(true);
            Assert.Equal(WingsClick.Refuse, FlyAction.Decide(heavy, out string _), "an overload refuses");
            FlyClickState busy = Ready();
            busy.TransitionPending = true;
            busy.PendingWhat = "landing";
            Assert.Equal(WingsClick.Busy, FlyAction.Decide(busy, out string _), "busy");
            Assert.Equal(WingsClick.Native, FlyAction.Decide(new FlyClickState { FlightActive = false, PartyControllable = true, EffectActive = true }, out string _), "Flight disabled");
            string hint = FlyAction.Hint(Ready(), new FlightQuote { Action = "takeoff", To = 0.5f });
            Assert.True(hint.StartsWith("Click to take off to 0.5 m on the Fly spell.") && hint.EndsWith("Fly: 4:58 left."), hint);
            Assert.Equal("0:00", FlyAction.TimeLeft(-3), "never negative");
            Assert.Equal("6:00", FlyAction.TimeLeft(360), "CL 6");
        }
    }
}
