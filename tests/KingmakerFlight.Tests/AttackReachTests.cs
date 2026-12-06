using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class AttackReachTests
    {
        // Medium attacker and target (corpulence 0.5 each) with a 5-ft weapon (2 ft after the engine's adjustment):
        // the approach radius UnitAttack computes is 0.5 + 0.5 + 0.6096 m.
        private const float MeleeRadius = 1.6096f;

        public static void TheEngineDeadBandCountsSmallHeightDifferencesAsNoDistance()
        {
            Assert.Equal(0f, AttackReach.ClosestMechanicsDistance(0f), "level");
            Assert.Equal(0f, AttackReach.ClosestMechanicsDistance(1.5f), "at the dead band");
            Assert.Equal(0f, AttackReach.ClosestMechanicsDistance(-1.5f), "below, at the dead band");
            Assert.Near(1.0f, AttackReach.ClosestMechanicsDistance(2f), "above the band: half the difference");
            Assert.Near(2.0f, AttackReach.ClosestMechanicsDistance(-4f), "below the band: half the difference");
        }

        public static void AMeleeAttackWithinVerticalReachIsLeftToTheEngine()
        {
            Assert.Null(AttackReach.Refusal(3f, MeleeRadius, true), "3 m counts as 1.5 m, within 1.61 m");
            Assert.Null(AttackReach.Refusal(-3f, MeleeRadius, true), "the same from above");
            Assert.Null(AttackReach.Refusal(2f * MeleeRadius, MeleeRadius, true), "exactly at the radius: the engine's <= admits it");
        }

        public static void AMeleeAttackBeyondVerticalReachIsRefusedInEitherDirection()
        {
            string up = AttackReach.Refusal(4f, MeleeRadius, true);
            string down = AttackReach.Refusal(-4f, MeleeRadius, true);
            Assert.True(up != null && up.Contains("beyond vertical reach"), "4 m up counts as 2 m: " + up);
            Assert.True(down != null && down.Contains("beyond vertical reach"), "the flyer attacking 4 m down: " + down);
            Assert.True(AttackReach.Refusal(2f * MeleeRadius + 0.01f, MeleeRadius, true) != null, "just past the radius");
        }

        public static void ARangedAttackWithRangeToSpareIsNeverRefused()
        {
            // A 100-ft bow: 30.48 m plus both corpulences.
            Assert.Null(AttackReach.Refusal(8f, 31.48f, true), "8 m of height is far within a bow's range");
        }

        public static void AttacksBetweenUnitsFlightDoesNotHoldAreNeverRefused()
        {
            Assert.Null(AttackReach.Refusal(10f, MeleeRadius, false), "no Flight unit involved: the engine decides");
            Assert.Null(AttackReach.Refusal(float.NaN, MeleeRadius, true), "an unreadable height leaves the engine's rule");
            Assert.Null(AttackReach.Refusal(4f, float.PositiveInfinity, true), "an unbounded radius (attacks of opportunity)");
        }
    }
}
