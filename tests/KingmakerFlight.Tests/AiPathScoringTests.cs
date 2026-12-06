using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The AI path-score correction touches only weapon attacks with an airborne participant.</summary>
    public static class AiPathScoringTests
    {
        public static void OnlyAnOptionTheEngineCarriesOutAsAWeaponAttackIsAWeaponAttack()
        {
            Assert.True(AiPathScoring.IsWeaponAttack(true, false, false), "an attack blueprint becomes a UnitAttack");
            Assert.True(!AiPathScoring.IsWeaponAttack(false, false, false), "a spell, touch, follow or run-away blueprint");
            Assert.True(!AiPathScoring.IsWeaponAttack(true, true, false), "an available auto-use ability is cast instead of the attack");
            Assert.True(!AiPathScoring.IsWeaponAttack(true, false, true), "magus spell combat casts first");
        }

        public static void ANonWeaponActionWithTheSameGeometryKeepsTheEnginesDistanceAndScore()
        {
            bool spell = AiPathScoring.IsWeaponAttack(false, false, false);
            Assert.Equal(AiPathDecision.Vanilla, AiPathScoring.Decide(spell, true, false), "a spell at the legal 3 m geometry");
            Assert.Equal(AiPathDecision.Vanilla, AiPathScoring.Decide(spell, true, true), "a spell at the 5 m geometry is never excluded");
            bool autoUse = AiPathScoring.IsWeaponAttack(true, true, false);
            Assert.Equal(AiPathDecision.Vanilla, AiPathScoring.Decide(autoUse, true, true), "an attack option that casts an auto-use ability");
        }

        public static void GroundedParticipantsKeepTheEnginesScoring()
        {
            Assert.Equal(AiPathDecision.Vanilla, AiPathScoring.Decide(true, false, false), "a grounded weapon attack");
            Assert.Equal(AiPathDecision.Vanilla, AiPathScoring.Decide(true, false, true), "grounded, whatever the geometry");
        }

        public static void ALegalWeaponAttackIsMeasuredAndAnImpossibleOneExcluded()
        {
            Assert.Equal(AiPathDecision.MechanicsDistance, AiPathScoring.Decide(true, true, false), "legal at 3 m: the rules' distance");
            Assert.Equal(AiPathDecision.Exclude, AiPathScoring.Decide(true, true, true), "the height alone keeps it out of reach: scored 0");
        }
    }
}
