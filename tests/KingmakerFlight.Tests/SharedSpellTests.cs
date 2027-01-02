using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class SharedSpellTests
    {
        private const string Mass = "fc8b00640b5d409abce2f12678e9a9ac";
        private const string Overland = "3433e2f772c647df9bf0ac09d0a483d9";
        // Sprint 25: Overland Flight is now a supported parent; an ability no source names stands for the unsupported one.
        private const string Unsupported = "0123456789abcdef0123456789abcdef";
        private const string Common = "bc91b41bb7ff4e7b886dc96c171dd5fb";

        public static void TheProviderBuffAloneCannotIdentifyWhichSpellWasCast()
        {
            Assert.Null(SpellSources.ByBuffGuid(Common), "the same effect is shared by Fly, Mass Fly, Overland and unrelated abilities");
        }

        private static FlightSnapshot Saved(string unit, string reference, string ability = Mass) => new FlightSnapshot
        {
            Unit = unit, Area = "outdoors", Part = "part", Scene = "map", Surface = "path", Source = Common, Reference = reference,
            SpellAbility = ability, SpellRecipient = unit, SpellCaster = "W", SpellCasterLevel = 13,
            Height = unit == "A" ? 1.5f : 3.5f, EndTicks = 635000000000000000, Radius = .5f
        };

        private static FlyCastFacts Cast(string unit, string ability = Mass) => new FlyCastFacts
        {
            Recognized = true, CasterResolved = true, CasterLevel = 13, Active = true, Admitted = true,
            Caster = "W", Recipient = unit, Ability = ability, Remaining = TimeSpan.FromMinutes(130)
        };

        public static void MatchingButMisboundCastFieldsCannotAuthorizeAnotherUnit()
        {
            var swapped = Saved("A", "2");
            swapped.SpellRecipient = "B";
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(swapped, Cast("B")), "owner and recipient must agree");
        }

        public static void MatchingTextDoesNotMakeAnUnsupportedParentOrWrongBuffValid()
        {
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(Saved("A", "1", Unsupported), Cast("A", Unsupported)), "unsupported parent");
            var mismatched = Saved("A", "1");
            mismatched.Source = SpellSources.FlightFly.BuffGuid;
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(mismatched, Cast("A")), "wrong ability and buff pair");
        }

        private sealed class Effect
        {
            public FlyCastFacts Facts;
            public override int GetHashCode() => 42;
            public override bool Equals(object other) => other is Effect;
        }

        public static void EqualTimersAndHashesCannotSubstituteTheEffectOnAHeldCommand()
        {
            var single = new Effect { Facts = Cast("A", SpellSources.CallOfTheWildFly.AbilityGuid) };
            var mass = new Effect { Facts = Cast("A") };
            var other = new Effect { Facts = Cast("B") };
            var stale = new Effect { Facts = Cast("A") };
            stale.Facts.CasterResolved = false;
            stale.Facts.Remaining += TimeSpan.FromHours(1);
            foreach (var effects in new[] { new[] { single, mass }, new[] { mass, single } })
            {
                Assert.True(ReferenceEquals(effects[0], FlySpellRules.ChooseEffect("A", effects, e => e.Facts)), "stable tie");
                Assert.True(ReferenceEquals(mass, FlySpellRules.ChooseEffect("A", effects, e => e.Facts, mass)), "held identity");
            }
            Assert.True(ReferenceEquals(single, FlySpellRules.ChooseEffect("A", new[] { stale, other, single }, e => e.Facts)), "valid shorter effect");
            Assert.Null(FlySpellRules.ChooseEffect("A", new[] { single, other, new Effect { Facts = mass.Facts } }, e => e.Facts, mass), "recast");
            mass.Facts.Caster = null;
            Assert.Null(FlySpellRules.ChooseEffect("A", new[] { single, mass }, e => e.Facts, mass), "lost caster");
        }

        public static void ACorruptSharedRecipientCannotGroundItsValidSibling()
        {
            foreach (string fault in new[] { "reference", "recipient", "caster", "parent", "end", "none" })
            {
                var controller = new FlightController(new AltitudeLimits(.5f, 9f));
                var a = new SavedCastTests.Body("A");
                var b = new SavedCastTests.Body("B");
                var current = Saved("A", fault == "reference" ? "2" : "1");
                if (fault == "end") --current.EndTicks;
                var cast = Cast(fault == "recipient" ? "B" : "A");
                if (fault == "caster") cast.CasterResolved = false;
                if (fault == "parent") cast.Ability = SpellSources.CallOfTheWildFly.AbilityGuid;
                string refusal = Saved("A", "1").Resume(controller, a, "mass#1", current, 1, true, cast);
                Assert.Equal(fault == "none", refusal == null, fault);
                Assert.Equal(fault == "none" ? 1 : 0, a.Writes, "A writes");
                Assert.Null(Saved("B", "2").Resume(controller, b, "mass#2", Saved("B", "2"), 1, true, Cast("B")), "B still valid");
                Assert.Equal(1, b.Writes, "only one writer");
                Assert.Equal(3.5f, controller.OwnedAltitude("B").Value, "B at B's own height");
                Assert.Equal(FlightController.CarrierValue(3.5f), b.Carrier, "exact marked value");
                Assert.Equal(fault == "none" ? FlightController.CarrierValue(1.5f) : 0f, a.Carrier, "A independent");
            }
        }
    }
}
