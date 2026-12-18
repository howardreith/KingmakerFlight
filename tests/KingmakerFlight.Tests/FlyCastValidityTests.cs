using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 13 stage D round 3: the one valid-cast decision for a Fly effect, shared by a new takeoff's source selection and
    /// a cold resume (Codex R1-F1 and R1-F2 of stage D; Pro's review of December 18).
    /// </summary>
    public static class FlyCastValidityTests
    {
        private static FlyCastFacts Valid() => new FlyCastFacts
        {
            Recognized = true,
            CasterLevel = 5,
            CasterResolved = true,
            Active = true,
            Suppressed = false,
            Remaining = TimeSpan.FromSeconds(295),
            Admitted = true,
        };

        public static void AValidCastCarriesItsRecipientAndEachFactRefusesOnItsOwn()
        {
            Assert.Null(FlySpellRules.CastRefusal(Valid()), "the recognized spell's live effect with its own cast's level and caster");
            FlyCastFacts f = Valid(); f.Recognized = false;
            Assert.Equal(FlySpellRules.NotTheSpell, FlySpellRules.CastRefusal(f), "another buff, or the spell's buff from another ability");
            f = Valid(); f.CasterLevel = 0;
            Assert.Equal(FlySpellRules.NoCasterLevel, FlySpellRules.CastRefusal(f), "a zero caster level is no cast");
            f = Valid(); f.CasterLevel = -1;
            Assert.Equal(FlySpellRules.NoCasterLevel, FlySpellRules.CastRefusal(f), "a negative caster level is no cast");
            f = Valid(); f.CasterResolved = false;
            Assert.Equal(FlySpellRules.CasterUnresolved, FlySpellRules.CastRefusal(f), "a missing caster");
            f = Valid(); f.Suppressed = true;
            Assert.Equal(FlySpellRules.NotActive, FlySpellRules.CastRefusal(f), "a suppressed effect");
            f = Valid(); f.Active = false;
            Assert.Equal(FlySpellRules.NotActive, FlySpellRules.CastRefusal(f), "an inactive effect");
            f = Valid(); f.Remaining = TimeSpan.Zero;
            Assert.Equal(FlySpellRules.Expired, FlySpellRules.CastRefusal(f), "an expired effect");
            f = Valid(); f.Admitted = false;
            Assert.Equal(FlySpellRules.NotAdmitted, FlySpellRules.CastRefusal(f), "spell flight not admitted");
        }

        public static void AnyPositiveLevelOfTheEffectsOwnCastIsItsLevel()
        {
            // The saved graph restores the effect with its own context: the loaded level is the cast's level, read once. Any
            // positive level is accepted as that cast's; the decision never compares it with the duration or current stats.
            FlyCastFacts f = Valid(); f.CasterLevel = 1;
            Assert.Null(FlySpellRules.CastRefusal(f), "caster level 1");
            f.CasterLevel = 20;
            Assert.Null(FlySpellRules.CastRefusal(f), "caster level 20");
        }

        public static void TheResumeAddsTheLoadAndAHeavyLoadIsCarried()
        {
            Assert.Null(FlySpellRules.ResumeRefusal(Valid(), false), "a heavy load or less resumes");
            Assert.Equal(FlySpellRules.LoadRefusal(true), FlySpellRules.ResumeRefusal(Valid(), true), "an overloaded recipient stays on the ground");
            FlyCastFacts f = Valid(); f.CasterResolved = false;
            Assert.Equal(FlySpellRules.CasterUnresolved, FlySpellRules.ResumeRefusal(f, true), "the cast's own refusal comes before the load");
        }

        public static void EachEffectIsDecidedOnItsOwn()
        {
            // Two flyers: a refused row never changes the other's decision (each is decided from its own instance only).
            FlyCastFacts bad = Valid(); bad.CasterLevel = 0;
            FlyCastFacts good = Valid(); good.CasterLevel = 7;
            Assert.Equal(FlySpellRules.NoCasterLevel, FlySpellRules.ResumeRefusal(bad, false), "the invalid row is refused");
            Assert.Null(FlySpellRules.ResumeRefusal(good, false), "the valid second flyer still resumes");
        }
    }
}
