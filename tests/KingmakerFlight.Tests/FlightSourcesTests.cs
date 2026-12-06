using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>A flight source is recognized only by exact identity: GUID, name, buff type and the exact Wings graph.</summary>
    public static class FlightSourcesTests
    {
        private static FlightSource Red => FlightSources.ByBuffGuid("08ae1c01155a2184db869e9ebedc758d");

        private static List<string> Graph() => new List<string>(FlightSources.WingsGraph);

        public static void TheInstalledWingsFamilyIsRecognizedByGuid()
        {
            Assert.Equal(14, FlightSources.Supported.Count, "thirteen toggled Wings buffs and the mutagen's");
            Assert.Equal(14, FlightSources.Supported.Select(s => s.BuffGuid.ToLowerInvariant()).Distinct().Count(), "distinct buff GUIDs");
            Assert.Equal("BuffWingsDraconicRed", Red.BuffName, "lookup by GUID");
            Assert.Equal("AbilityWingsDraconicRed", Red.AbilityName, "toggled by its activatable ability");
            Assert.Null(FlightSources.ByBuffGuid("e116e1e0a17a4aceb001000000000019"), "another mod's Wings of Air buff is not a source here");
            Assert.Null(FlightSources.ByBuffGuid(null), "no GUID");
            Assert.True(FlightSources.Supported.Single(s => s.BuffName == "BuffWingsMutagen").AbilityGuid == null, "the mutagen's wings have no toggle of their own");
        }

        public static void TheAllowlistAndGraphCannotBeChangedByCallers()
        {
            Assert.True(!(FlightSources.Supported is FlightSource[]), "the source list is not its backing array");
            Assert.True(!(FlightSources.Supported is IList<FlightSource> list) || list.IsReadOnly, "the source list is read-only");
            Assert.True(!(FlightSources.WingsGraph is string[]), "the graph is not its backing array");
            Assert.True(!(FlightSources.WingsGraph is IList<string> graph) || graph.IsReadOnly, "the graph is read-only");
        }

        public static void AnExactlyMatchingWingsBuffIsASource()
        {
            Assert.Null(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", Graph()), "exact identity and graph");
            List<string> reordered = Graph();
            reordered.Reverse();
            Assert.Null(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", reordered), "component order does not matter");
        }

        public static void AnythingElseIsNotASource()
        {
            Assert.True(FlightSources.Mismatch(Red, null, null, null).Contains("not installed"), "the GUID resolves to nothing");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintFeature", Graph()).Contains("not a buff"), "another blueprint type");
            Assert.True(FlightSources.Mismatch(Red, "SomethingElse", "BlueprintBuff", Graph()).Contains("is named"), "a different object under the GUID");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", null).Contains("could not be read"), "components unreadable");
            Assert.True(FlightSources.Mismatch(null, "BuffWingsDraconicRed", "BlueprintBuff", Graph()) != null, "not a recognized source");
        }

        public static void ADifferentComponentGraphIsNotASource()
        {
            List<string> missing = Graph();
            missing.RemoveAt(2);
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", missing).Contains("missing: BuffDescriptorImmunity"), "Ground immunity missing");
            List<string> extra = Graph();
            extra.Add("SpellImmunityToSpellDescriptor");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", extra).Contains("unexpected: SpellImmunityToSpellDescriptor"), "an extra component");
            List<string> weaker = Graph();
            weaker[0] = weaker[0].Replace(":+3:", ":+2:");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", weaker) != null, "a different dodge bonus");
            List<string> duplicated = Graph();
            duplicated.Add(duplicated[1]);
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", duplicated) != null, "a duplicated component");
        }
    }
}
