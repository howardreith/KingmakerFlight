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

        private static FlyListFacts WizardList(bool hasLevel = true) =>
            new FlyListFacts { Name = "WizardSpellList", Guid = SpellSources.WizardSpellList, SharedWizardList = true, HasLevel = hasLevel, LevelSpells = 12 };

        private static FlyResolveFacts Facts(bool lab = false, bool option = false, ExistingFly existing = ExistingFly.Absent, bool taken = false, bool suppressed = false, params FlyListFacts[] lists) =>
            new FlyResolveFacts { LabRequested = lab, Option = option, Existing = existing, GuidTaken = taken, LabSuppressed = suppressed,
                Lists = lists.Length == 0 ? new List<FlyListFacts> { WizardList() } : lists.ToList() };

        public static void FlightsOwnFlyIsAlwaysResolvableButOfferedOnlyAloneAndWhenChosen()
        {
            // Sprint 14: registration (saves resolve) is separate from offering (a caster can learn it) and from admission.
            FlyResolution off = FlySpellRules.Resolve(Facts());
            Assert.Equal(FlySpellRegistration.RegisteredNotOffered, off.Registration, "Flight alone, option off: registered, not offered");
            Assert.True(off.Registered && !off.Offered, "resolvable for saves, not learnable");
            Assert.Equal("WizardSpellList", string.Join(",", off.Lists), "the lists it would join");

            FlyResolution on = FlySpellRules.Resolve(Facts(option: true));
            Assert.Equal(FlySpellRegistration.Listed, on.Registration, "Flight alone, option on: offered");
            Assert.True(on.Registered && on.Offered, "registered and learnable");

            FlyResolution lab = FlySpellRules.Resolve(Facts(lab: true));
            Assert.True(lab.Offered && lab.Registration == FlySpellRegistration.Listed, "a lab request offers it whatever the option");

            foreach (bool option in new[] { false, true })
            {
                FlyResolution provider = FlySpellRules.Resolve(Facts(option: option, existing: ExistingFly.Verified));
                Assert.Equal(FlySpellRegistration.RegisteredUnlisted, provider.Registration, "a verified provider's Fly is the spell (option " + option + ")");
                Assert.True(provider.Registered && !provider.Offered, "Flight's registered for saves only, never a second Fly");

                FlyResolution unverified = FlySpellRules.Resolve(Facts(option: option, existing: ExistingFly.Incompatible));
                Assert.True(unverified.Registration == FlySpellRegistration.Withheld && !unverified.Registered && !unverified.Offered, "beside an unverified Fly: nothing of Flight's");

                FlyResolution taken = FlySpellRules.Resolve(Facts(option: option, taken: true));
                Assert.True(taken.Registration == FlySpellRegistration.Refused && !taken.Registered, "a taken GUID: nothing, never commandeered");

                FlyResolution noList = FlySpellRules.Resolve(Facts(option: option, lists: WizardList(hasLevel: false)));
                Assert.True(noList.Registration == FlySpellRegistration.ListUnavailable && noList.Registered && !noList.Offered && noList.Lists.Length == 0,
                    "no level 3 to offer it on: resolvable, not offered");
            }

            FlyResolution inventory = FlySpellRules.Resolve(Facts(lab: true, option: true, suppressed: true));
            Assert.True(inventory.Registration == FlySpellRegistration.Off && !inventory.Registered && !inventory.Offered, "the lab inventory reads the library without it");
        }

        public static void FlightsFlyJoinsTheWizardListAndOnlyItsTransmutationSubsets()
        {
            var specialist = new FlyListFacts { Name = "TransmutationSpecialistList", HasLevel = true, LevelSpells = 4, LevelAllOnWizardList = true, LevelAllTransmutation = true };
            var mixed = new FlyListFacts { Name = "ThassilonianEnvyList", HasLevel = true, LevelSpells = 6, LevelAllOnWizardList = true, LevelAllTransmutation = false };
            var foreign = new FlyListFacts { Name = "MagusSpellList", HasLevel = true, LevelSpells = 5, LevelAllOnWizardList = false, LevelAllTransmutation = true };
            var domain = new FlyListFacts { Name = "TravelDomainSpellList", HasLevel = true, LevelSpells = 1, LevelAllOnWizardList = true, LevelAllTransmutation = true, HoldsFly = true };
            var empty = new FlyListFacts { Name = "EmptyList", HasLevel = true, LevelSpells = 0, LevelAllOnWizardList = true, LevelAllTransmutation = true };
            FlyResolution r = FlySpellRules.Resolve(Facts(option: true, lists: new[] { WizardList(), specialist, mixed, foreign, domain, empty }));
            Assert.Equal("WizardSpellList,TransmutationSpecialistList", string.Join(",", r.Lists), "the shared list and a transmutation subset");
            Assert.Equal(4, r.Skipped.Length, "every other candidate skipped with a reason");
            Assert.Contains("already holds a Fly", string.Join("|", r.Skipped), "never a second Fly on a list");
            Assert.Contains("not a transmutation subset", string.Join("|", r.Skipped), "the reason is recorded");
            var wizardWithFly = WizardList(); wizardWithFly.HoldsFly = true;
            Assert.Equal(FlySpellRegistration.ListUnavailable, FlySpellRules.Resolve(Facts(option: true, lists: wizardWithFly)).Registration,
                "an unrecognized Fly already on the shared list: never a second one");
        }

        public static void SpellFlightIsAdmittedByTheLabOrThePlayersOptionAlone()
        {
            Assert.True(!FlySpellRules.Admitted(false, false), "defaults: not admitted");
            Assert.True(FlySpellRules.Admitted(true, false), "a lab run that asked for it");
            Assert.True(FlySpellRules.Admitted(false, true), "the player's option");
            Assert.True(FlySpellRules.Admitted(true, true), "both");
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
