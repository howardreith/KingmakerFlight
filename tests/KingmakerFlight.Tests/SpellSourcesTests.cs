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

        public static void FlightsFlyJoinsOnlyTheSorcererWizardList()
        {
            var lists = SpellSources.FlightFlyLists;
            Assert.Equal(1, lists.Count, "the shared Sorcerer/Wizard list alone (the enrolled boundary)");
            Assert.Equal(SpellSources.WizardSpellList, lists[0].Value, "the Sorcerer/Wizard list");
            Assert.Equal(5, SpellSources.WizardListSpellbooks.Count, "the spellbooks that inherit the list");
        }

        public static void RegistrationIsForLabRunsAndNeverDuplicatesOrJoinsAnUnverifiedFly()
        {
            Assert.Equal(FlySpellRegistration.Off, FlySpellRules.Plan(false, false, ExistingFly.Absent, true), "no lab request: nothing");
            Assert.Equal(FlySpellRegistration.Off, FlySpellRules.Plan(false, true, ExistingFly.Incompatible, false), "no request wins over everything");
            Assert.Equal(FlySpellRegistration.Listed, FlySpellRules.Plan(true, false, ExistingFly.Absent, true), "Flight alone: registered and listed");
            Assert.Equal(FlySpellRegistration.RegisteredUnlisted, FlySpellRules.Plan(true, false, ExistingFly.Verified, true),
                "beside Call of the Wild's verified Fly: resolvable but never a second Fly on the list");
            Assert.Equal(FlySpellRegistration.Withheld, FlySpellRules.Plan(true, false, ExistingFly.Incompatible, true),
                "beside a Fly that could not be verified: nothing of Flight's, and the other is not recognized");
            Assert.Equal(FlySpellRegistration.Refused, FlySpellRules.Plan(true, true, ExistingFly.Absent, true), "a taken GUID refuses this integration");
            Assert.Equal(FlySpellRegistration.ListUnavailable, FlySpellRules.Plan(true, false, ExistingFly.Absent, false), "no list to join: refused, never reported listed");
        }

        internal static FlyGraphFacts GenuineFly() => new FlyGraphFacts
        {
            AbilityIdentity = true, BuffIdentity = true, IsSpell = true, StandardAction = true, TouchRange = true, TargetsSelf = true, TargetsFriends = true,
            Transmutation = true, ListComponentLevel = 3, Listed = true, RunActions = 1, Actions = 1, AppliesTheBuff = true,
            FromSpell = true, DurationRate = "Minutes", DurationScalesWithCasterLevel = true, DurationRankIsCasterLevel = true, BuffFlies = true,
        };

        public static void AnExistingFlyIsVerifiedOnlyWithItsWholeBehaviour()
        {
            Assert.Null(FlyGraph.Problem(GenuineFly(), 3), "Call of the Wild's Fly as built");
            var cases = new List<KeyValuePair<string, Func<FlyGraphFacts, FlyGraphFacts>>>
            {
                Case("another ability under the GUID", f => { f.AbilityIdentity = false; return f; }),
                Case("another buff under the GUID", f => { f.BuffIdentity = false; return f; }),
                Case("not a spell", f => { f.IsSpell = false; return f; }),
                Case("a swift, move or free action", f => { f.StandardAction = false; return f; }),
                Case("a full-round cast", f => { f.StandardAction = false; return f; }),
                Case("minutes per another rank (not the caster level as is)", f => { f.DurationRankIsCasterLevel = false; return f; }),
                Case("a ranged, not touch, spell", f => { f.TouchRange = false; return f; }),
                Case("cannot target an ally", f => { f.TargetsFriends = false; return f; }),
                Case("can target an enemy", f => { f.TargetsEnemies = true; return f; }),
                Case("a point target", f => { f.TargetsPoint = true; return f; }),
                Case("another school", f => { f.Transmutation = false; return f; }),
                Case("missing its list component", f => { f.ListComponentLevel = null; return f; }),
                Case("listed at level 4", f => { f.ListComponentLevel = 4; return f; }),
                Case("not on the list", f => { f.Listed = false; return f; }),
                Case("a second action", f => { f.Actions = 2; return f; }),
                Case("no run-action component", f => { f.RunActions = 0; f.Actions = 0; f.AppliesTheBuff = false; return f; }),
                Case("applies another buff", f => { f.AppliesTheBuff = false; return f; }),
                Case("applies to the caster only", f => { f.ToCaster = true; return f; }),
                Case("a permanent buff", f => { f.Permanent = true; return f; }),
                Case("a fixed duration in seconds", f => { f.FixedSeconds = true; return f; }),
                Case("rounds instead of minutes", f => { f.DurationRate = "Rounds"; return f; }),
                Case("fixed minutes, not per caster level", f => { f.DurationScalesWithCasterLevel = false; return f; }),
                Case("not from a spell", f => { f.FromSpell = false; return f; }),
                Case("not dispellable", f => { f.NotDispelable = true; return f; }),
                Case("a buff that does not fly", f => { f.BuffFlies = false; return f; }),
            };
            foreach (var c in cases)
                Assert.True(FlyGraph.Problem(c.Value(GenuineFly()), 3) != null, c.Key + " must not be verified");
        }

        private static KeyValuePair<string, Func<FlyGraphFacts, FlyGraphFacts>> Case(string name, Func<FlyGraphFacts, FlyGraphFacts> change) =>
            new KeyValuePair<string, Func<FlyGraphFacts, FlyGraphFacts>>(name, change);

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
