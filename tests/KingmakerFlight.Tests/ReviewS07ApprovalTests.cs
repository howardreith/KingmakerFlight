using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 07 owner review, approval of the shown risk (the reviewer's tests, unchanged).</summary>
    public static class ReviewS07ApprovalTests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static PilotCheckContext Context(int acp) => new PilotCheckContext
        {
            Modifier = FlyModifier.Compose(
                new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = acp, Size = CreatureSize.Medium },
                ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"))
        };

        private static AimQuote Climb(int acp)
        {
            var route = new[] { P(0, 0), P(2f, 0) };
            ManeuverCost cost = ManeuverCost.Of(2f, 1.5f, 4.5f, PilotRules.Bends(route, 1f, 0f));
            return AimPlan.Quote(1.5f, 4.5f, 2f, null, CombatMode.TurnBased, true, 14f, null, cost, Context(acp));
        }

        public static void ACheckThatHasBecomeImpossibleNeedsFreshApproval()
        {
            AimQuote shown = Climb(0);
            AimQuote now = Climb(-5);
            Assert.True(shown.Allowed && now.Allowed, "both otherwise eligible");
            Assert.Near(0.15f, shown.PilotChance.Value, "shown success chance");
            Assert.Near(0f, now.PilotChance.Value, "new success chance");
            Assert.True(AimApproval.Of(shown).Refusal(now, 1.5f, false) != null,
                "a change from 15% to 0% at unchanged DC 20 was silently accepted");
        }

        public static void AnExtraFailureConsequenceNeedsFreshApprovalAtTheSameHighestDc()
        {
            // The same endpoint is now 4 cm nearer. A reversal still needs DC 20.
            // Ascent at exactly 45 degrees has also become a steep climb.
            AimQuote shown = ReversalAndRise(3f);
            AimQuote now = ReversalAndRise(2.96f);
            Assert.True(shown.Allowed && now.Allowed && shown.Pilot.CheckDc == 20 && now.Pilot.CheckDc == 20, "DC 20");
            // Adapted (candidate 2 review): a reversal now also names the sharp turn it passes through, so the counts are
            // one higher; the extra consequence is still the steep climb the shown order did not have.
            Assert.True(!shown.Pilot.Reasons.Any(r => r.Key == "steep climb") && now.Pilot.Reasons.Any(r => r.Key == "steep climb")
                && now.Pilot.Reasons.Count == shown.Pilot.Reasons.Count + 1, "extra failure consequence");
            Assert.True(AimApproval.Of(shown).Refusal(now, 1.5f, false) != null,
                "failure can now lock out steep climbs too");
        }

        private static AimQuote ReversalAndRise(float length)
        {
            var route = new[] { P(0, 0), P(length, 0) };
            ManeuverCost cost = ManeuverCost.Of(length, 1.5f, 4.5f, PilotRules.Bends(route, -1f, 0f));
            return AimPlan.Quote(1.5f, 4.5f, length, null, CombatMode.TurnBased, true, 14f, null, cost, Context(0));
        }
    }
}
