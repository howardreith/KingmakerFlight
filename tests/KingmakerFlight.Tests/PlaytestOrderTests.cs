using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 owner items 6 and 8: a drawn level offer survives pointer wobble and the click's own mouse-down hit, a failed
    /// maneuver names what still flies, and each pilot roll is one readable combat log line.
    /// </summary>
    public static class PlaytestOrderTests
    {
        public static void ALevelOfferKeepsItsDrawnPointUnderAStillOrWobblingPointer()
        {
            var plan = new DestinationPlan(0.5f);
            Assert.True(plan.KeepsDrawnPoint(400f, 300f, 400f, 300f, 0f), "the same pixel and floor point");
            Assert.True(plan.KeepsDrawnPoint(400f, 300f, 403f, 302f, 0.04f), "a 3 px wobble that moved the floor hit 4 cm (the 1 cm rule replaced the offer)");
            Assert.True(plan.KeepsDrawnPoint(400f, 300f, 400f, 306f, 0.25f), "exactly at both tolerances");
            Assert.True(!plan.KeepsDrawnPoint(400f, 300f, 400f, 306.1f, 0.01f), "beyond six pixels the pointer aims elsewhere");
            Assert.True(!plan.KeepsDrawnPoint(400f, 300f, 400f, 300f, 0.26f), "a camera scroll that moved the floor under the pointer");
            Assert.True(!plan.KeepsDrawnPoint(400f, 300f, 400f, 300f, float.NaN), "an unreadable floor distance never keeps");
        }

        public static void AnExplicitPlanUsesItsOwnPinAndNeverTheLevelAnchor()
        {
            var plan = new DestinationPlan(0.5f);
            plan.Nudge(0.5f, 1f, FlightDefaults.Limits);
            Assert.True(plan.Explicit, "a height edit makes the plan explicit");
            Assert.True(!plan.KeepsDrawnPoint(400f, 300f, 400f, 300f, 0f), "explicit plans retarget by their own rule");
        }

        public static void AFailedSharpTurnNamesWhatStillFliesAndWhenItClears()
        {
            string refusal = AimPlan.FailedAlternatives("sharp turn");
            Assert.Contains("within 45° of your heading", refusal, "a straight continuation is still open");
            Assert.Contains("land", refusal, "landing is still open");
            Assert.Contains("next turn", refusal, "when it clears");
            Assert.Contains("next turn", AimPlan.FailedAlternatives("steep climb"), "a steep climb clears next turn too");
        }

        public static void APilotRollIsOneCombatLogLineWithItsTermsAndConsequence()
        {
            var roll = new FlyCheckResult(5, 9, 15, false);
            string line = PilotLog.Line("Leinna", "sharp turn 154°", roll, PilotLog.Blocked("sharp turn"));
            Assert.Equal("Leinna · sharp turn 154° · Fly 5 + 9 = 14 vs DC 15 · failed. No movement spent. Another sharp turn is unavailable until next turn.",
                line, "the owner's example line");
            Assert.Equal("Leinna · hover at turn end · Fly 6 + 9 = 15 vs DC 15 · succeeded. Stays aloft.",
                PilotLog.Line("Leinna", "hover at turn end", new FlyCheckResult(6, 9, 15, false), "Stays aloft."), "a tie succeeds");
            Assert.Contains("Fly 12 - 2 = 10", PilotLog.Roll(new FlyCheckResult(12, -2, 15, false)), "a negative modifier is signed");
            Assert.Contains("Sharp turns and steep climbs are unavailable", PilotLog.Blocked("reversal", "sharp turn", "steep climb"), "both categories once");
            Assert.Equal("No movement spent.", PilotLog.Blocked(), "nothing blocked");
        }

        public static void TheCombatLogTooltipBreaksTheModifierDownOnce()
        {
            var inputs = new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Medium };
            FlyModifier modifier = FlyModifier.Compose(inputs, ManeuverProfile.ForSpell(SpellSources.CallOfTheWildFly, 6, 40));
            string tip = PilotLog.Breakdown(modifier);
            Assert.True(tip.StartsWith("Fly +9: Dex +2"), tip);
            Assert.True(tip.EndsWith(", good +4, Fly CL 6 (half) +3"), tip);
            Assert.True(PilotLog.Breakdown(null) == null, "no modifier, no tooltip");
        }
    }
}
