using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 13: the magical flight spells are their own identities, apart from the unchanged Wings sources.</summary>
    public static class SpellSourcesTests
    {
        public static void TheSpellsAreTheirOwnIdentitiesApartFromWings()
        {
            Assert.Equal(2, SpellSources.All.Count, "Flight's Fly and Call of the Wild's");
            Assert.True(!(SpellSources.All is SpellSource[]) && (!(SpellSources.All is IList<SpellSource> l) || l.IsReadOnly), "read-only");
            Assert.Equal(14, FlightSources.Supported.Count, "the Wings sources are unchanged");
            foreach (SpellSource spell in SpellSources.All)
            {
                Assert.Null(FlightSources.ByBuffGuid(spell.BuffGuid), spell.BuffName + " is not a Wings source");
                Assert.True(FlightSources.Supported.All(w => w.AbilityGuid != spell.AbilityGuid), spell.AbilityName + " is no Wings toggle");
                Assert.Equal(3, spell.Level, spell.AbilityName + " is level 3");
                Assert.True(spell.AbilityGuid.Length == 32 && spell.BuffGuid.Length == 32 && spell.AbilityGuid != spell.BuffGuid, "32-digit GUIDs");
                Assert.True(spell.AbilityGuid.All(Uri.IsHexDigit) && spell.BuffGuid.All(Uri.IsHexDigit) && spell.AbilityGuid == spell.AbilityGuid.ToLowerInvariant(), "lower-case hex");
            }

            Assert.True(ReferenceEquals(SpellSources.FlightFly, SpellSources.ByBuffGuid("eae06c421c3247f0ac74878c44dd27ef")), "Flight's buff by GUID");
            Assert.True(ReferenceEquals(SpellSources.CallOfTheWildFly, SpellSources.ByAbilityGuid("e70ed627e4ea48ceb44bb9c314d99994")), "Call of the Wild's ability by GUID");
            Assert.Null(SpellSources.ByBuffGuid(null), "no GUID");
            Assert.Null(SpellSources.ByBuffGuid("08ae1c01155a2184db869e9ebedc758d"), "a Wings buff is not a spell source");
            Assert.True(SpellSources.FlightFly.AbilityName.StartsWith("KingmakerFlight") && SpellSources.FlightFly.BuffName.StartsWith("KingmakerFlight"),
                "Flight's blueprint names cannot collide with Call of the Wild's FlyAbility/FlyBuff (or their localization keys)");
        }

        public static void FlightsFlyJoinsOnlyTheSorcererWizardFamilyOfLists()
        {
            var lists = SpellSources.FlightFlyLists;
            Assert.Equal(7, lists.Count, "Wizard, Transmutation specialist and five Thassilonian lists");
            Assert.Equal(SpellSources.WizardSpellList, lists[0].Value, "the Sorcerer/Wizard list first");
            Assert.Equal(7, lists.Select(l => l.Value).Distinct().Count(), "distinct lists");
            Assert.True(lists.All(l => l.Key.StartsWith("Wizard") || l.Key.StartsWith("Thassilonian")), "no cleric, druid, magus, alchemist or other class list");
            Assert.True(lists.All(l => !l.Key.Contains("Enchantment") && !l.Key.Contains("Illusion")), "not the Thassilonian lists that oppose transmutation");
            Assert.Equal(5, SpellSources.WizardListSpellbooks.Count, "the spellbooks that inherit the list");
        }

        public static void RegistrationIsOffUnlessAskedAndNeverDuplicatesAGenuineFly()
        {
            Assert.Equal(FlySpellRegistration.Off, FlySpellRules.Plan(false, false, false), "the option is off by default");
            Assert.Equal(FlySpellRegistration.Off, FlySpellRules.Plan(false, true, true), "off wins");
            Assert.Equal(FlySpellRegistration.Listed, FlySpellRules.Plan(true, false, false), "Flight alone: registered and listed");
            Assert.Equal(FlySpellRegistration.RegisteredUnlisted, FlySpellRules.Plan(true, false, true),
                "with Call of the Wild's Fly: resolvable for saves but not a second Fly on the lists");
            Assert.Equal(FlySpellRegistration.Refused, FlySpellRules.Plan(true, true, false), "a taken GUID refuses only this integration");
            Assert.Equal(FlySpellRegistration.Refused, FlySpellRules.Plan(true, true, true), "a taken GUID refuses even beside a genuine Fly");
        }

        public static void TheSpellLastsOneMinutePerCasterLevel()
        {
            Assert.Equal(TimeSpan.FromMinutes(5), FlySpellRules.Duration(5), "CL 5");
            Assert.Equal(TimeSpan.FromMinutes(6), FlySpellRules.Duration(6), "CL 6");
            Assert.Equal(TimeSpan.FromMinutes(1), FlySpellRules.Duration(0), "at least a minute");
            Assert.True(FlySpellRules.LifetimeFits(TimeSpan.FromMinutes(5), 5, false), "a fresh CL 5 cast");
            Assert.True(FlySpellRules.LifetimeFits(TimeSpan.FromSeconds(1), 5, false), "nearly expired");
            Assert.True(!FlySpellRules.LifetimeFits(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(1)), 5, false), "longer than the spell gives");
            Assert.True(FlySpellRules.LifetimeFits(TimeSpan.FromMinutes(10), 5, true), "extended");
            Assert.True(!FlySpellRules.LifetimeFits(TimeSpan.Zero, 5, false), "expired");
        }
    }
}
