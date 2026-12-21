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

        public static void WingsAndFlyShareClimbButNotDescentRates()
        {
            FlightRates wings = FlightRates.Wings;
            Assert.Near(8f, wings.Ordinary(4f, 1f, 3f), "pilot off: H + 2V up");
            Assert.Near(6f, wings.Ordinary(4f, 3f, 1f), "pilot off: H + V down");
            Assert.Near(4f, ManeuverCost.Of(0f, 5f, 1f, new List<RouteBend>()).TotalMetres, "pilot on: the Wings descend at normal speed");
            Assert.Near(8f, AimPlan.Quote(2f, 3f, 6f, null, CombatMode.TurnBased, true, 9f, null, null).CostMetres, "default route + twice the rise");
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

        public static void ASpellTakeoffIsChargedAtTheSpellsSpeedAndAHigherOneClimbsAtItsRate()
        {
            // Codex R1-F1: the budget's speed is the flight's (the harness's fake: 60 ft while the ground speed is 30 ft).
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var body = new FakeBody("flyer");
            var budget = new FakeBudget { ActingId = "flyer", Remaining = 6f, Speed = 6.096f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f, DescentFactor = 0.5f, Source = "FlyBuff#1", TakeoffClimbFactor = 2f };
            FlightQuote high = controls.Quote(body, 1.5f, context);
            Assert.Near(2.5f, high.CostMetres, "a takeoff to 1.5 m on the spell is the 0.5 m takeoff plus 1 m of climb at twice its rise");
            Assert.True(controls.ExecuteTo(body, 1.5f, context).Accepted, "carried out");
            Assert.Near(2.5f / 6.096f, budget.Spent.Sum(), "charged 2.5 m at the spell's speed");
            var fresh = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            Assert.Near(0.5f, fresh.Quote(new FakeBody("flyer"), 0.5f, context).CostMetres, "the 0.5 m takeoff alone is priced on its own");
            var wings = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = new FakeBudget { ActingId = "w", Remaining = 6f, Speed = 9.144f }, Source = "BuffWingsDraconicRed#1" };
            Assert.Near(1.5f, controls.Quote(new FakeBody("w"), 1.5f, wings).CostMetres, "the Wings' takeoff still costs its height, metre for metre");
            var poor = new FakeBudget { ActingId = "flyer", Remaining = 0.05f, Speed = 6.096f };
            FlightQuote refused = controls.Quote(new FakeBody("flyer"), 0.5f, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = poor, Source = "FlyBuff#1", TakeoffClimbFactor = 2f });
            Assert.True(!refused.Allowed, "0.30 m of movement left does not buy the 0.5 m takeoff: " + refused.Refusal);
        }

        public static void ATurnBegunOnTheGroundIsJudgedAtTheSpellsSpeedOnceItFlies()
        {
            // Codex R1-F2: 6 m flown on a 60 ft spell flyer whose ground speed is 30 ft.
            var travel = new TurnTravel("flyer", new object(), 9.144f);
            travel.AddFlight(6f);
            Assert.Equal(SustainKind.Routine, travel.Sustain(true, false), "judged at the ground's 30 ft, 6 m is more than half a move");
            travel.FlightBegan(18.288f);
            Assert.Equal(SustainKind.SlowFlight, travel.Sustain(true, false), "at the spell's 60 ft, 6 m is under half a move: slow flight");
            Assert.Near(6f, travel.AirborneMetres, "the distance flown is kept");
            travel.FlightBegan(null);
            Assert.Near(18.288f, travel.NormalMoveMetres.Value, "an unreadable speed leaves the threshold as it was");
            var exactlyHalf = new TurnTravel("flyer", new object(), 18.288f);
            exactlyHalf.AddFlight(9.144f);
            Assert.Equal(SustainKind.SlowFlight, exactlyHalf.Sustain(true, false), "exactly half a move is still slow flight");
            var above = new TurnTravel("flyer", new object(), 18.288f);
            above.AddFlight(9.3f);
            Assert.Equal(SustainKind.Routine, above.Sustain(true, false), "above half a move is routine");
        }

        public static void AWingsFlightKeepsItsTurnsThreshold()
        {
            // Codex R2-F2: a Wings takeoff never moves the turn's baseline; a flight on the spell does.
            var travel = new TurnTravel("flyer", new object(), 9.144f);
            travel.AddFlight(3f);
            travel.FlightBegan(6.096f, false);
            Assert.Near(9.144f, travel.NormalMoveMetres.Value, "a Wings takeoff (its speed changed before it) keeps the turn's baseline");
            Assert.Near(3f, travel.AirborneMetres, "and the distance flown");
            travel.FlightBegan(18.288f, true);
            Assert.Near(18.288f, travel.NormalMoveMetres.Value, "a flight on the spell sets its own");
        }

        public static void AWingsFlightAfterASpellFlightReturnsToTheTurnsOwnThreshold()
        {
            // Codex R3-F1: a turn begun with Fly available (its threshold the spell's 18.288 m) and the Wings' own 9.144 m.
            var travel = new TurnTravel("flyer", new object(), 18.288f, 9.144f);
            travel.FlightBegan(18.288f, true);
            travel.AddFlight(2f);
            Assert.Near(18.288f, travel.NormalMoveMetres.Value, "on the spell, the spell's");
            travel.FlightBegan(18.288f, false);
            Assert.Near(9.144f, travel.NormalMoveMetres.Value, "then on the Wings, the turn's own");
            travel.AddFlight(4f);
            Assert.Near(6f, travel.AirborneMetres, "with the distance flown kept");
            Assert.True(SustainRules.Classify(true, travel.AirborneMetres, travel.NormalMoveMetres, false) == SustainKind.Routine,
                "6 m on the Wings at 30 ft is routine flight, where at the spell's 60 ft it would be slow");
            var wingsOnly = new TurnTravel("w", new object(), 9.144f);
            wingsOnly.FlightBegan(12.192f, false);
            Assert.Near(9.144f, wingsOnly.NormalMoveMetres.Value, "a Wings-only turn keeps its start reading");
        }

        public static void AWingsTakeoffAboveTheMinimumRollsNothing()
        {
            // Codex R3-F2: the takeoff's climb check is the spell's; a Wings takeoff to 1.5 m costs its height and rolls nothing.
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var rises = new List<float>();
            var budget = new FakeBudget { ActingId = "w", Remaining = 6f, Speed = 9.144f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, Source = "BuffWingsDraconicRed#1",
                PilotClimbGate = rise => { rises.Add(rise); return "refused"; } };
            Assert.True(controls.ExecuteTo(new FakeBody("w"), 1.5f, context).Accepted, "the Wings take off to 1.5 m");
            Assert.Equal(0, rises.Count, "with no climb check");
            Assert.Near(1.5f, budget.Spent.Sum() * 9.144f, "charged its height");
        }

        public static void AHigherSpellTakeoffMeetsThePilotsClimbRules()
        {
            // Codex R2-F3: the part above the minimum takeoff is a climb under the pilot; the minimum takeoff never rolls.
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var rises = new List<float>();
            string gateRefusal = null;
            var budget = new FakeBudget { ActingId = "flyer", Remaining = 6f, Speed = 6.096f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f, DescentFactor = 0.5f, Source = "FlyBuff#1",
                TakeoffClimbFactor = 2f, PilotClimbGate = rise => { rises.Add(rise); return gateRefusal; } };
            ControlResult low = controls.ExecuteTo(Acting(budget, "low"), 0.5f, context);
            Assert.True(low.Accepted, "the minimum takeoff: " + low);
            Assert.Equal(0, rises.Count, "never rolls");
            Assert.True(controls.ExecuteTo(Acting(budget, "high"), 1.5f, context).Accepted, "a takeoff to 1.5 m");
            Assert.Equal(1, rises.Count, "rolls once");
            Assert.Near(1f, rises[0], "for the 1 m above the minimum");
            budget.Spent.Clear();
            gateRefusal = "the check failed";
            ControlResult failed = controls.ExecuteTo(Acting(budget, "third"), 1.5f, context);
            Assert.True(!failed.Accepted && failed.Refusal == "the check failed", "a failed check refuses the takeoff");
            Assert.Near(0f, budget.Spent.Sum(), "and nothing is spent");
            Assert.True(controls.Controller.OwnedAltitude("third") == null, "nor taken off");
        }

        private static FakeBody Acting(FakeBudget budget, string id)
        {
            budget.ActingId = id;
            return new FakeBody(id);
        }

        public static void AnApprovalOrAHeldPressOnOtherTermsIsNotCarriedOut()
        {
            // Codex R1-F3: the speed, source, flight and turn an order was shown on are part of its approval.
            var shown = new AimQuote { FromHeight = 3f, ToHeight = 3f, Sequence = AimSequence.MoveOnly, Charged = true, CostMetres = 5f, Terms = "6.096|FlyBuff#1|7|12" };
            AimApproval approval = AimApproval.Of(shown);
            Assert.Null(approval.Refusal(shown, 3f, false), "the same order on the same terms");
            AimQuote slower = shown;
            slower.Terms = "4.064|FlyBuff#1|7|12";
            Assert.Equal(AimApproval.TermsChanged, approval.Refusal(slower, 3f, false), "60 ft became 40 ft, still affordable: not carried out");
            AimQuote replaced = shown;
            replaced.Terms = "6.096|FlyBuff#2|7|12";
            Assert.Equal(AimApproval.TermsChanged, approval.Refusal(replaced, 3f, false), "another effect");
            AimQuote nextTurn = shown;
            nextTurn.Terms = "6.096|FlyBuff#1|7|13";
            Assert.Equal(AimApproval.TermsChanged, approval.Refusal(nextTurn, 3f, false), "another turn");
            var press = new WingsPress { Decision = WingsClick.TakeOff, Allowed = true, Charged = true, CostMetres = 0.5f, Terms = "6.096|FlyBuff#1|ground|12" };
            WingsPress later = press;
            later.Terms = "6.096|FlyBuff#1|ground|13";
            Assert.True(WingsAction.PressHolds(press, press), "the same press holds");
            Assert.True(!WingsAction.PressHolds(press, later), "a press held across a turn does not");
            var shownPanel = new PanelView("flyer", null, 0.5f, "Take off | 0.5 m", "6.096|FlyBuff#1|ground|12");
            Assert.Null(PanelView.Changed(shownPanel, new PanelView("flyer", null, 0.5f, "Take off | 0.5 m", "6.096|FlyBuff#1|ground|12")), "the same panel order on the same terms");
            Assert.Equal("the order's speed, source or turn changed", PanelView.Changed(shownPanel, new PanelView("flyer", null, 0.5f, "Take off | 0.5 m", "6.096|FlyBuff#2|ground|12")),
                "a same-price effect replacement redrawn before the release");
        }

        public static void TheWingsActionRefusesAFlightOnTheSpell()
        {
            // Codex R1-F4: the Wings action neither lands nor changes a flight held by the Fly spell.
            var state = new WingsClickState { FlightActive = true, PartyControllable = true, Airborne = true, SourceActive = true, ToggleOn = true, OtherSourceFlight = "flying on the Fly spell; land with its own Fly command first" };
            Assert.Equal(WingsClick.Refuse, WingsAction.Decide(state, out string refusal), "refused");
            Assert.True(refusal.Contains("Fly spell"), refusal);
            state.OtherSourceFlight = null;
            Assert.Equal(WingsClick.Land, WingsAction.Decide(state, out string _), "a flight on the Wings lands as before");
        }

        public static void APressAcrossADescentStepStillGivesTheDescentsReason()
        {
            // Codex R1-F2 (stage C, round 5): an unpaused press and release during the same descent span its steps down; the
            // press still stands, so the click refuses with the descent's reason, on the Wings action (Refuse) and on the Fly
            // command (Busy). A press across the descent's end, a different descent, a climb, another flight or turn, or a
            // press that did not show the descent is compared in full as before.
            const string descent = "the Fly spell has ended: the character is drifting down to the ground";
            foreach (WingsClick decision in new[] { WingsClick.Refuse, WingsClick.Busy })
            {
                var press = new WingsPress { Decision = decision, From = 4.0f, Terms = "6.096|FlyBuff#1|3|-", Descent = descent };
                var later = new WingsPress { Decision = decision, From = 3.85f, Terms = "6.096|FlyBuff#1|3|-", Descent = descent };
                Assert.True(WingsAction.PressHolds(press, later), decision + ": a descent step between press and release");
                var ended = new WingsPress { Decision = WingsClick.ActivateThenTakeOff, Terms = "6.096|FlyBuff#1|ground|-" };
                Assert.True(!WingsAction.PressHolds(press, ended), decision + ": a press across the descent's end is refused as before");
                var landed = new WingsPress { Decision = decision, Terms = "6.096|FlyBuff#1|3|-", Descent = descent };
                Assert.True(!WingsAction.PressHolds(press, landed), decision + ": on the ground at the release");
                Assert.True(!WingsAction.PressHolds(press, new WingsPress { Decision = decision, From = 4.2f, Terms = press.Terms, Descent = descent }), decision + ": higher at the release");
                Assert.True(!WingsAction.PressHolds(press, new WingsPress { Decision = decision, From = 3.85f, Terms = "6.096|FlyBuff#1|4|-", Descent = descent }), decision + ": another flight");
                Assert.True(!WingsAction.PressHolds(press, new WingsPress { Decision = decision, From = 3.85f, Terms = "6.096|FlyBuff#1|3|7", Descent = descent }), decision + ": another turn");
                var plain = new WingsPress { Decision = decision, From = 4.0f, Terms = press.Terms };
                Assert.True(!WingsAction.PressHolds(plain, later), decision + ": a press that did not show the descent");
                Assert.True(!WingsAction.PressHolds(press, new WingsPress { Decision = decision, From = 3.85f, Terms = press.Terms }), decision + ": a release that no longer shows it");
            }
            // An ordinary held press keeps its exact height binding.
            var land = new WingsPress { Decision = WingsClick.Land, From = 4f, Allowed = true, Terms = "6.096|BuffWingsDraconicRed#2|5|-" };
            Assert.True(!WingsAction.PressHolds(land, new WingsPress { Decision = WingsClick.Land, From = 3.9f, Allowed = true, Terms = land.Terms }), "a landing press across a height change");
        }

        public static void TheDescentStopsOnlyAMoveFlightMayCancel()
        {
            // Codex R9-F1 (stage C, round 9): at the spell's removal Flight's own order or the player's own move stops; a
            // compulsory move (frightened, panicked, confused, another command the player did not give) goes on.
            Assert.True(MagicalDescent.StopsMoveAtRemoval(true, true), "Flight's order of a directly controlled character");
            Assert.True(MagicalDescent.StopsMoveAtRemoval(true, false), "Flight's order, even when the character is no longer directly controlled");
            Assert.True(MagicalDescent.StopsMoveAtRemoval(false, true), "the player's own move");
            Assert.True(!MagicalDescent.StopsMoveAtRemoval(false, false), "a compulsory move goes on");
            // Codex R10: a Flight leg superseded by a move the player did not give (the leg still pending, the current move
            // another): the current move is neither Flight's leg nor the player's, so nothing stops it (the old leg is still
            // ended and settled once, apart from this decision).
            bool currentIsTheLeg = false, currentIsThePlayers = false;
            Assert.True(!MagicalDescent.StopsMoveAtRemoval(currentIsTheLeg, currentIsThePlayers), "a superseded leg's replacement goes on");
        }

        public static void TheWingsActionGivesTheDescentsReasonFirst()
        {
            // Codex R1-F2 (stage C, round 4): during the spell's descent the Wings action's hint and click refuse with the descent's
            // reason, before the other-source refusal, a pending transition or a landing; nothing is toggled or ordered.
            const string descent = "the Fly spell has ended: the character is drifting down to the ground";
            var state = new WingsClickState { FlightActive = true, PartyControllable = true, Airborne = true, SourceActive = true, ToggleOn = true,
                OtherSourceFlight = "flying on the Fly spell; land with its own Fly command first", TransitionPending = true, PendingWhat = "landing", Descent = descent };
            Assert.Equal(WingsClick.Refuse, WingsAction.Decide(state, out string refusal), "refused");
            Assert.Equal(descent, refusal, "the descent's reason");
            Assert.Equal("Wings: refused: " + descent + ".", WingsAction.Hint(state, new FlightQuote()), "the hint names it");
            state.ToggleOn = false;
            state.SourceActive = false;
            state.Airborne = false;
            Assert.Equal(WingsClick.Refuse, WingsAction.Decide(state, out string _), "no toggle or takeoff during the descent");
            state.Descent = null;
            state.TransitionPending = false;
            Assert.Equal(WingsClick.ActivateThenTakeOff, WingsAction.Decide(state, out string _), "after the descent the Wings work as before");
            state.Airborne = true;
            state.SourceActive = true;
            state.ToggleOn = true;
            state.OtherSourceFlight = null;
            Assert.Equal(WingsClick.Land, WingsAction.Decide(state, out string _), "and land a Wings flight as before");
        }

        public static void AnUnaffordableLandingNamesItsWholeDropAndItsHalfCost()
        {
            // Codex R1-F7: from 3 m on the spell with less than 1.5 m left, the quote names the 3 m drop and the 1.5 m cost.
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var body = new FakeBody("flyer");
            var budget = new FakeBudget { ActingId = "flyer", Remaining = 10f, Speed = 6.096f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f, DescentFactor = 0.5f, Source = "FlyBuff#1" };
            Assert.True(controls.ExecuteTo(body, 3f, context).Accepted, "at 3 m");
            budget.Remaining = 1.2f / 6.096f;
            FlightQuote quote = controls.Quote(body, null, context);
            string expected = CombatMovement.Affordability(1.5f, 6.096f, budget.Remaining, 3f);
            Assert.Equal(expected, quote.Refusal, "the quote's refusal");
            ControlResult land = controls.Execute(body, FlightCommand.Land, context);
            Assert.Equal(expected, land.Refusal, "the landing's own refusal is the same text");
            Assert.True(quote.Refusal.StartsWith("not enough movement left: 9.8 ft of altitude needs 4.9 ft of movement"), quote.Refusal);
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
            Assert.True(ManeuverProfiles.All.All(p => p.Rates.AscentFactor == 2f && p.Rates.DescentShare == 1f && p.FlySpeedFeet == null && p.SourceBonus == 0), "Wings climb at half speed with normal descent");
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
