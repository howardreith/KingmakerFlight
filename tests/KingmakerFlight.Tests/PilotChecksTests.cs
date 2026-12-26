using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 07 PR C: the pilot's climb gate in the controls, and when an order's check cannot be tried.</summary>
    public static class PilotChecksTests
    {
        private static FlightControls Airborne(out FakeBody body)
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 3f, 1f);
            body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true });
            return controls;
        }

        public static void AClimbTheGateRefusesChangesNothingAndChargesNothing()
        {
            FlightControls controls = Airborne(out FakeBody body);
            var budget = new FakeBudget();
            var asked = new List<float>();
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f,
                PilotClimbGate = rise => { asked.Add(rise); return "press again to try"; } };
            ControlResult result = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(!result.Accepted && result.Refusal.Contains("press again"), "refused with the gate's reason: " + result);
            Assert.Near(3f, body.NativeHeight, "height unchanged");
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.Equal(1, asked.Count, "asked once");
            Assert.Near(1f, asked[0], "for the 1 m rise");
        }

        public static void TheGateIsNotAskedForAClimbRefusedForAnotherReasonNorForADescentOrATakeoff()
        {
            FlightControls controls = Airborne(out FakeBody body);
            int asked = 0;
            var poor = new FakeBudget { Remaining = 0.1f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = poor, AscentFactor = 2f, PilotClimbGate = rise => { asked++; return null; } };
            Assert.Contains("not enough movement", controls.Execute(body, FlightCommand.Ascend, context).Refusal, "unaffordable");
            Assert.Equal(0, asked, "no roll for a climb that cannot be paid for");
            context.Budget = new FakeBudget();
            controls.ExecuteTo(body, 9f, context);
            asked = 0;
            Assert.True(!controls.Execute(body, FlightCommand.Ascend, context).Accepted, "at the ceiling");
            Assert.Equal(0, asked, "no roll for a climb above the ceiling");
            Assert.True(controls.Execute(body, FlightCommand.Descend, context).Accepted, "descent");
            Assert.Equal(0, asked, "a descent needs no check");
            var grounded = new FakeBody("linzi");
            Assert.True(controls.Execute(grounded, FlightCommand.Ascend, new ControlContext { PartyControllable = true, PilotClimbGate = rise => { asked++; return "no"; } }).Accepted, "takeoff");
            Assert.Equal(0, asked, "a takeoff is never rolled for");
        }

        public static void AFailedManeuverCannotBeTriedAgainAndAMissingInputRefusesTheCheck()
        {
            var route = new List<RoutePoint> { new RoutePoint(0, 0, 0), new RoutePoint(0, 0, 3) };
            ManeuverCost sharp = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Bends(route, 1f, 0f));
            Assert.Equal(15, sharp.CheckDc ?? 0, "a right angle from the incoming heading");
            FlyModifier fine = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"));
            Assert.True(AimPlan.PilotCheckRefusal(sharp, new PilotCheckContext { Modifier = fine }) == null, "can be tried");
            Assert.Contains("failed sharp turn", AimPlan.PilotCheckRefusal(sharp, new PilotCheckContext { Modifier = fine, FailedThisTurn = new List<string> { "sharp turn" } }), "a failed sharp turn");
            Assert.True(AimPlan.PilotCheckRefusal(sharp, new PilotCheckContext { Modifier = fine, FailedThisTurn = new List<string> { "reversal" } }) == null, "another maneuver can be tried");
            FlyModifier missing = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = null, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"));
            Assert.Contains("cannot be made", AimPlan.PilotCheckRefusal(sharp, new PilotCheckContext { Modifier = missing }), "no modifier is made up");
            AimQuote quote = AimPlan.Quote(2f, 2f, 3f, null, CombatMode.TurnBased, true, 12f, null, sharp, new PilotCheckContext { Modifier = fine });
            Assert.True(quote.Allowed && quote.PilotChance.HasValue, "allowed, with its chance");
            Assert.Near(0.4f, quote.PilotChance.Value, "+2 vs DC 15: 8 of 20");
            Assert.Contains("40% to succeed", AimPlan.Label(quote), "the label shows the chance");
            AimQuote refused = AimPlan.Quote(2f, 2f, 3f, null, CombatMode.TurnBased, true, 12f, null, sharp, new PilotCheckContext { Modifier = missing });
            Assert.Contains("cannot be made", refused.Refusal, "refused before the click");
            Assert.True(sharp.Reasons.All(r => r.Key == "sharp turn"), "the maneuver's key has no angle in it");
        }

        internal static PilotCheckContext Fly(int dex, int acp, params string[] failed) => new PilotCheckContext
        {
            Modifier = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = dex, ArmorCheckPenalty = acp, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed")),
            FailedThisTurn = failed,
        };

        internal static AimQuote Sharp(PilotCheckContext check)
        {
            var route = new List<RoutePoint> { new RoutePoint(0, 0, 0), new RoutePoint(0, 0, 3) };
            return AimPlan.Quote(2f, 2f, 3f, null, CombatMode.TurnBased, true, 12f, null, ManeuverCost.Of(3f, 2f, 2f, PilotRules.Bends(route, 1f, 0f)), check);
        }

        public static void TheApprovalHoldsForTheSameRiskAndABetterOneButNotAWorseOne()
        {
            AimApproval approval = AimApproval.Of(Sharp(Fly(2, 0)));
            Assert.True(approval.Refusal(Sharp(Fly(2, 0)), 2f, false) == null, "unchanged: approved");
            Assert.True(approval.Refusal(Sharp(Fly(4, 0)), 2f, false) == null, "a better chance is still the approved order");
            Assert.Contains("chance is not the one shown", approval.Refusal(Sharp(Fly(2, -1)), 2f, false), "a worse chance needs a new click");
        }

        public static void AClickOnARefusedCheckStaysRefusedWhenTheCheckBecomesRollable()
        {
            AimQuote refused = Sharp(Fly(2, 0, "sharp turn"));
            Assert.Contains("failed sharp turn", refused.Refusal, "shown refused");
            AimApproval approval = AimApproval.Of(refused);
            Assert.Contains("failed sharp turn", approval.Refusal(Sharp(Fly(2, 0)), 2f, false), "the click approved nothing: refused with the reason shown");
        }

        public static void TheLabelNamesWhatAFailureBlocks()
        {
            Assert.Contains("sharp turns are blocked for the rest of this turn", AimPlan.Label(Sharp(Fly(2, 0))), "what a failure blocks");
        }

        public static void AFailedSharpTurnRefusesAReversalThatTurnsThroughOne()
        {
            var route = new List<RoutePoint> { new RoutePoint(0, 0, 0), new RoutePoint(0, 0, 3) };
            ManeuverCost reversal = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Bends(route, 0f, -1f));
            Assert.Equal(20, reversal.CheckDc ?? 0, "a reversal: DC 20");
            Assert.True(reversal.Reasons.Any(r => r.Key == "sharp turn") && reversal.Reasons.Any(r => r.Key == "reversal"), "it names the sharp turn on its way");
            Assert.Contains("failed sharp turn", AimPlan.PilotCheckRefusal(reversal, Fly(2, 0, "sharp turn")), "refused after a failed sharp turn");
        }

        public static void AForecastWhoseChanceCanNoLongerBeReadIsWorse()
        {
            var line = new List<RoutePoint> { new RoutePoint(0, 0, 0), new RoutePoint(0, 0, 4f) };
            var cost = ManeuverCost.Of(4f, 2f, 2f, PilotRules.Bends(line));
            AimQuote shown = AimPlan.Quote(2f, 2f, 4f, null, CombatMode.TurnBased, true, 15f, null, cost, null);
            AimQuote now = shown;
            AimPlan.Project(ref shown, 0f, 9.144f, false, Fly(2, 0).Modifier);
            FlyModifier unreadable = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = null, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"));
            AimPlan.Project(ref now, 0f, 9.144f, false, unreadable);
            Assert.True(shown.ProjectedChance.HasValue && !now.ProjectedChance.HasValue, "slow flight both; the chance is gone");
            Assert.Contains("turn's end", AimApproval.Of(shown).Refusal(now, 2f, false), "an unreadable chance (a landing) is worse");
        }
    }
}
