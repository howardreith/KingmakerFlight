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
            Assert.Equal(6, SpellSources.All.Count, "two ordinary, two mass and two Overland Flight identities (Sprint 25)");
            Assert.True(!(SpellSources.All is SpellSource[]) && (!(SpellSources.All is IList<SpellSource> l) || l.IsReadOnly), "read-only");
            Assert.Equal(14, FlightSources.Supported.Count, "the Wings sources are unchanged");
            foreach (SpellSource spell in SpellSources.All)
            {
                Assert.Null(FlightSources.ByBuffGuid(spell.BuffGuid), spell.BuffName + " is not a Wings source");
                Assert.True(FlightSources.Supported.All(w => w.AbilityGuid != spell.AbilityGuid), spell.AbilityName + " is no Wings toggle");
                Assert.Equal(spell == SpellSources.CallOfTheWildMass || spell == SpellSources.FlightMass ? 7 : SpellSources.IsOverland(spell) ? 5 : 3, spell.Level, spell.AbilityName + " list level");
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

        public static void InactiveFlightRetainsDefinitionsAndEligibleListsWithoutAdmittingEitherSource()
        {
            foreach (var facts in new[] { Facts(option: true), Facts(lab: true) })
            {
                var beforeEnable = FlySpellRules.Resolve(facts, active: false);
                Assert.Equal(FlySpellRegistration.RegisteredNotOffered, beforeEnable.Registration, "library loads while inactive");
                Assert.True(beforeEnable.Registered && !beforeEnable.Offered, "definitions retained");
                Assert.Equal("WizardSpellList", string.Join(",", beforeEnable.Lists), "eligible lists retained for Enable");
                foreach (bool active in new[] { true, false, true, false })
                {
                    Assert.Equal(active, FlySpellRules.Admitted(facts.LabRequested, facts.Option, active), "activation controls the offer");
                    Assert.Equal(active, FlySpellRules.CanFly(FlySpellRegistration.RegisteredUnlisted, facts.LabRequested, facts.Option, active), "provider control");
                    Assert.Equal(active, FlySpellRules.CanFly(FlySpellRegistration.Listed, facts.LabRequested, facts.Option, active), "standalone control");
                }
            }

            var provider = FlySpellRules.Resolve(Facts(option: true, existing: ExistingFly.Verified), active: false);
            Assert.True(provider.Registered && !provider.Offered && provider.Lists.Length == 0, "no second Fly on re-enable");
        }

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
                Assert.True(unverified.Registration == FlySpellRegistration.Withheld && unverified.Registered && !unverified.Offered, "a conflicting Fly preserves old save definitions only");
                Assert.True(!FlySpellRules.CanFly(unverified.Registration, true, option), "a conflicting provider disables spell flight even with lab admission");
                Assert.True(!FlySpellRules.CanFly(FlySpellRegistration.Refused, false, true), "do not bind a colliding GUID");
                Assert.True(!FlySpellRules.CanFly(FlySpellRegistration.Off, true, true), "registration must succeed first");
                Assert.True(FlySpellRules.CanFly(FlySpellRegistration.RegisteredUnlisted, false, option) == option, "provider and legacy spells need player opt-in");
                Assert.True(FlySpellRules.CanFly(FlySpellRegistration.Listed, false, option) == option, "a list alone is not permission");

                FlyResolution taken = FlySpellRules.Resolve(Facts(option: option, taken: true));
                Assert.True(taken.Registration == FlySpellRegistration.Refused && !taken.Registered, "a taken GUID: nothing, never commandeered");

                FlyResolution noList = FlySpellRules.Resolve(Facts(option: option, lists: WizardList(hasLevel: false)));
                Assert.True(noList.Registration == FlySpellRegistration.ListUnavailable && noList.Registered && !noList.Offered && noList.Lists.Length == 0,
                    "no level 3 to offer it on: resolvable, not offered");
            }

            FlyResolution inventory = FlySpellRules.Resolve(Facts(lab: true, option: true, suppressed: true));
            Assert.True(inventory.Registration == FlySpellRegistration.Off && !inventory.Registered && !inventory.Offered, "the lab inventory reads the library without it");
        }

        // A list drawn from the Sorcerer/Wizard list with the given count of its 8 level 3 transmutations.
        private static FlyListFacts Drawn(string name, int spells, int onWizard, int transmutations, bool fly = false, params string[] usedBy) =>
            new FlyListFacts { Name = name, HasLevel = true, LevelSpells = spells, LevelOnWizardList = onWizard, LevelWizardTransmutations = transmutations, WizardTransmutations = 8, HoldsFly = fly,
                UsedBy = usedBy.Length == 0 ? new[] { name.Replace("SpellList", "Spellbook") } : usedBy };

        public static void FlightsFlyJoinsOnlyListsASpellbookCastsFrom()
        {
            // Fix 2 (native run 20261219T065800Z): an item's list drawn from the Sorcerer/Wizard list joined by its spells alone.
            var item = Drawn("ArmagsBladeSpellList", 6, 6, 6); item.UsedBy = new string[0];
            var special = Drawn("WizardTransmutationSpellList", 8, 8, 8, false, "TransmutationSchoolBaseFeature (special list)");
            var magus = Drawn("MagusSpellList", 6, 6, 5, false, "MagusSpellbook", "EldritchArcherSpellbook");
            FlyResolution r = FlySpellRules.Resolve(Facts(option: true, lists: new[] { WizardList(), item, special, magus }));
            Assert.Equal("WizardSpellList,WizardTransmutationSpellList,MagusSpellList", string.Join(",", r.Lists), "the lists a spellbook casts from");
            Assert.Equal("ArmagsBladeSpellList: no class or archetype spellbook uses this list", string.Join("|", r.Skipped), "the item's list skipped with its reason");
            Assert.Equal("WizardTransmutationSpellList: TransmutationSchoolBaseFeature (special list)", r.Owners[1], "a special list names its feature");
            Assert.Equal("MagusSpellList: MagusSpellbook, EldritchArcherSpellbook", r.Owners[2], "a spellbook list names every spellbook");
            Assert.Equal(r.Lists.Length, r.Owners.Length, "an owner line per joined list");
            var bare = WizardList(); bare.UsedBy = new string[0];
            Assert.True(FlySpellRules.ListRefusal(bare) == null, "the shared list needs no recorded user");
        }

        public static void FlightsFlyJoinsTheWizardListAndTheListsDrawnFromItThatAcceptItsTransmutations()
        {
            // Sprint 14 (native run 20261219T064326Z): the transmutation specialist's list holds only transmutations; a
            // Thassilonian list holds every school its own does not oppose, so it also takes the other schools' spells.
            var specialist = Drawn("WizardTransmutationSpellList", 8, 8, 8);
            var thassilonian = Drawn("ThassilonianTransmutationSpellList", 30, 30, 8);
            var opposed = Drawn("ThassilonianEnchantmentSpellList", 22, 22, 0);
            var abjurer = Drawn("WizardAbjurationSpellList", 5, 5, 0);
            var foreign = Drawn("MagusSpellList", 9, 6, 6);
            var domain = Drawn("AirDomainSpellList", 1, 1, 1);
            var travel = Drawn("TravelDomainSpellList", 1, 1, 1, fly: true);
            var empty = Drawn("EmptyList", 0, 0, 0);
            FlyResolution r = FlySpellRules.Resolve(Facts(option: true, lists: new[] { WizardList(), specialist, thassilonian, opposed, abjurer, foreign, domain, travel, empty }));
            Assert.Equal("WizardSpellList,WizardTransmutationSpellList,ThassilonianTransmutationSpellList", string.Join(",", r.Lists),
                "the shared list, the specialist's and a Thassilonian list that accepts transmutations");
            Assert.Equal(6, r.Skipped.Length, "every other candidate skipped with a reason");
            Assert.Equal(3, r.Owners.Length, "an owner line per joined list");
            string skipped = string.Join("|", r.Skipped);
            Assert.Contains("already holds a Fly", skipped, "never a second Fly on a list");
            Assert.Contains("MagusSpellList: not drawn from the Sorcerer/Wizard list at level 3 (6 of its 9", skipped, "a list with spells of its own");
            Assert.Contains("ThassilonianEnchantmentSpellList: does not accept the Sorcerer/Wizard transmutations (0 of 8)", skipped, "a school that opposes transmutation");
            Assert.Contains("AirDomainSpellList: does not accept the Sorcerer/Wizard transmutations (1 of 8)", skipped, "one shared spell is not enough");
            Assert.True(FlySpellRules.ListRefusal(Drawn("HalfList", 4, 4, 4)) == null && FlySpellRules.ListRefusal(Drawn("BelowHalf", 3, 3, 3)) != null, "half accepts, below half does not");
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
