using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 07 PR A: maneuverability categories, source profiles, the untrained Fly modifier and check resolution.</summary>
    public static class ManeuverabilityTests
    {
        public static void TheCategoryModifiersRunFromClumsyToPerfect()
        {
            Assert.Equal(-8, FlyRules.Modifier(ManeuverabilityCategory.Clumsy), "Clumsy");
            Assert.Equal(-4, FlyRules.Modifier(ManeuverabilityCategory.Poor), "Poor");
            Assert.Equal(0, FlyRules.Modifier(ManeuverabilityCategory.Average), "Average");
            Assert.Equal(4, FlyRules.Modifier(ManeuverabilityCategory.Good), "Good");
            Assert.Equal(8, FlyRules.Modifier(ManeuverabilityCategory.Perfect), "Perfect");
        }

        public static void TheSizeModifiersFollowTheFlySkill()
        {
            int[] expected = { 8, 6, 4, 2, 0, -2, -4, -6, -8 };
            CreatureSize[] sizes = { CreatureSize.Fine, CreatureSize.Diminutive, CreatureSize.Tiny, CreatureSize.Small, CreatureSize.Medium, CreatureSize.Large, CreatureSize.Huge, CreatureSize.Gargantuan, CreatureSize.Colossal };
            for (int i = 0; i < sizes.Length; i++) Assert.Equal(expected[i], FlyRules.SizeModifier(sizes[i]), sizes[i].ToString());
        }

        public static void ATieSucceedsAndOneLessFails()
        {
            Assert.True(FlyRules.Succeeds(15, 15), "15 vs DC 15 succeeds");
            Assert.True(!FlyRules.Succeeds(14, 15), "14 vs DC 15 fails");
            var tie = new FlyCheckResult(11, 4, 15, false);
            Assert.True(tie.Success && tie.Total == 15, "d20 11 +4 = 15 vs DC 15");
            Assert.Equal("Fly d20 11 +4 = 15 vs DC 15: success", tie.Describe(), "the receipt");
            var forced = new FlyCheckResult(1, 4, 15, true);
            Assert.True(!forced.Success && forced.Describe().Contains("forced by test"), "a forced die is labelled: " + forced.Describe());
        }

        public static void TheChanceCountsTheDiceThatMeetTheDc()
        {
            Assert.Near(0.5f, FlyRules.Chance(4, 15), "+4 vs DC 15 needs 11 or more: 10 faces of 20");
            Assert.Near(0.75f, FlyRules.Chance(4, 10), "+4 vs DC 10 needs 6 or more: 15 faces");
            Assert.Near(1f, FlyRules.Chance(10, 10), "a modifier at the DC cannot fail");
            Assert.Near(0.05f, FlyRules.Chance(0, 20), "+0 vs DC 20 needs a 20");
            Assert.Near(0f, FlyRules.Chance(-1, 20), "-1 vs DC 20 cannot succeed (skill checks: no automatic 20)");
        }

        public static void EveryRecognizedWingsIdentityHasAProfileOrAnExplicitUnqualifiedStatus()
        {
            Assert.Equal(14, ManeuverProfiles.All.Count, "all 14 identities");
            Assert.Equal(FlightSources.Supported.Count, ManeuverProfiles.All.Count, "one per recognized source");
            foreach (FlightSource source in FlightSources.Supported)
            {
                ManeuverProfile profile = ManeuverProfiles.ForBuffGuid(source.BuffGuid);
                Assert.True(profile != null && profile.BuffName == source.BuffName, "a profile for " + source.BuffName);
            }

            List<ManeuverProfile> toggles = ManeuverProfiles.All.Where(p => p.BuffName != "BuffWingsMutagen").ToList();
            Assert.Equal(13, toggles.Count, "13 toggled Wings");
            Assert.True(toggles.All(p => p.Maneuverability == ManeuverabilityCategory.Average && !p.AutomaticHover && p.SourceBonus == 0 && p.Propulsion == Propulsion.Winged && p.PilotApplies),
                "the toggles: winged, Average, no automatic hover, no source bonus");
            Assert.True(toggles.All(p => p.Adaptations.Any(a => a.Contains("Average")) && p.Adaptations.Any(a => a.Contains("movement rate"))), "and say which values are adaptations");
            Assert.Equal(ProfileStatus.Qualified, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed").Status, "Red Draconic is the natively qualified one");
            Assert.Equal(12, toggles.Count(p => p.Status == ProfileStatus.Profiled), "the other twelve are profiled by identity");
            ManeuverProfile mutagen = ManeuverProfiles.ForBuffName("BuffWingsMutagen");
            Assert.True(mutagen.Status == ProfileStatus.Unqualified && !mutagen.PilotApplies && mutagen.StatusNote.Contains("not traced"), "the mutagen's Wings are explicitly unqualified");
            Assert.Null(ManeuverProfiles.ForBuffGuid("00000000000000000000000000000000"), "no profile for any other identity");
        }

        public static void TheProfileCarriesTheMovementRules()
        {
            ManeuverProfile red = ManeuverProfiles.ForBuffName("BuffWingsDraconicRed");
            Assert.Near(0.5f, red.MinimumForwardFraction, "more than half a move to stay aloft");
            Assert.Near(2f, red.AscentCostFactor, "ascent at half speed");
            Assert.Near(1f, red.DescentCostFactor, "descent at normal speed");
            Assert.True(red.Unsupported.Contains("collision") && red.Unsupported.Contains("wind"), "unsupported consequences named");
        }

        public static void TheUntrainedFlyModifierCountsEachPartOnce()
        {
            ManeuverProfile red = ManeuverProfiles.ForBuffName("BuffWingsDraconicRed");
            FlyModifier modifier = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 3, ArmorCheckPenalty = -5, Size = CreatureSize.Medium }, red);
            Assert.True(modifier.Available, "complete");
            Assert.Equal(-2, modifier.Total, "Dex +3, armor check -5, size +0, average +0");
            Assert.Equal(4, modifier.Parts.Count, "four parts, no source bonus");
            Assert.Equal("-2 (Dex +3, armor check -5, size +0, average +0)", modifier.Describe(), "itemized");
            FlyModifier small = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Small }, red);
            Assert.Equal(4, small.Total, "a Small flyer gets +2");
        }

        public static void AMissingReadingMakesTheModifierUnavailableNotZero()
        {
            ManeuverProfile red = ManeuverProfiles.ForBuffName("BuffWingsDraconicRed");
            FlyModifier noAcp = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 3, ArmorCheckPenalty = null, Size = CreatureSize.Medium }, red);
            Assert.True(!noAcp.Available && noAcp.Missing.Contains("armor check penalty"), "no silent zero: " + noAcp.Missing);
            Assert.True(noAcp.Describe().StartsWith("unavailable"), noAcp.Describe());
            FlyModifier positive = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 3, ArmorCheckPenalty = 2, Size = CreatureSize.Medium }, red);
            Assert.True(!positive.Available, "a positive armor check penalty is a misreading, not a bonus");
            FlyModifier noProfile = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 3, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, null);
            Assert.True(!noProfile.Available && noProfile.Missing.Contains("profile"), "no profile, no modifier");
            FlyModifier mutagen = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 3, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsMutagen"));
            Assert.True(!mutagen.Available && mutagen.Missing.Contains("unqualified") && mutagen.Parts.All(p => p.Label != "average"),
                "an unqualified profile gives no maneuverability modifier and no check: " + mutagen.Describe());
        }

        public static void SeveralActiveSourcesResolveByTheCanonicalOrderNotStorageOrder()
        {
            string red = ManeuverProfiles.ForBuffName("BuffWingsDraconicRed").BuffGuid;
            string angel = ManeuverProfiles.ForBuffName("BuffWingsAngel").BuffGuid;
            string unknown = "ffffffffffffffffffffffffffffffff";
            Assert.Equal(1, SourceChoice.Choose(new[] { red, angel }), "Angel comes first in the canonical order");
            Assert.Equal(0, SourceChoice.Choose(new[] { angel, red }), "whatever order the buffs are stored in");
            Assert.Equal(1, SourceChoice.Choose(new[] { unknown, red }), "an unrecognized buff is never chosen");
            Assert.Equal(-1, SourceChoice.Choose(new[] { unknown }), "none recognized");
            Assert.Equal(-1, SourceChoice.Choose(null), "none at all");
        }
    }
}
