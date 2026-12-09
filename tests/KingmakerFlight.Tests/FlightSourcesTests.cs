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

        private static List<string> CotwGraph() => new List<string>(FlightSources.CallOfTheWildWingsGraph);

        public static void CallOfTheWildsRewrittenWingsGraphIsAVerifiedVariant()
        {
            // Run 20261208T221924Z: with Call of the Wild 1.14.4c-2.1 every Wings buff has this graph, and the pre-fix build
            // refused every takeoff with "no flight source".
            Assert.Null(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", CotwGraph()), "Call of the Wild's graph");
            Assert.Equal(FlightSources.CallOfTheWild, FlightSources.VariantOf(CotwGraph()), "named as Call of the Wild's");
            Assert.Equal(FlightSources.Vanilla, FlightSources.VariantOf(Graph()), "the vanilla graph is still recognized");
            List<string> reordered = CotwGraph();
            reordered.Reverse();
            Assert.Null(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", reordered), "component order does not matter");
            Assert.Equal(7, FlightSources.CallOfTheWildWingsGraph.Count, "two vanilla immunities and the Airborne feature's five");
            Assert.Equal(5, FlightSources.CallOfTheWildAirborneComponents, "the appended Airborne components");
        }

        public static void AnyOtherChangeToCallOfTheWildsGraphIsNotASource()
        {
            List<string> doubled = CotwGraph();
            doubled.Add(FlightSources.WingsGraph[0]);
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", doubled) != null, "the vanilla dodge bonus kept beside Call of the Wild's own");
            List<string> lostRepeat = CotwGraph();
            lostRepeat.Remove("AddConditionImmunity:DifficultTerrain");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", lostRepeat) != null, "counts are exact: one repeated immunity missing");
            List<string> noFlying = CotwGraph();
            noFlying.Remove("CallOfTheWild.AddFlying");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", noFlying) != null, "AddFlying missing");
            List<string> otherManeuver = CotwGraph();
            otherManeuver[6] = "ManeuverImmunity:Grapple";
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", otherManeuver) != null, "another maneuver immunity");
            List<string> mixed = Graph();
            mixed.Add("CallOfTheWild.AddFlying");
            string mismatch = FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", mixed);
            Assert.True(mismatch != null && mismatch.Contains("matches no verified variant") && mismatch.Contains("unexpected: CallOfTheWild.AddFlying"), "names the verified variants and the difference: " + mismatch);
            Assert.True(FlightSources.Mismatch(Red, "SomethingElse", "BlueprintBuff", CotwGraph()).Contains("is named"), "the graph never makes up for identity");
            Assert.Null(FlightSources.VariantOf(null), "no components read");
        }

        public static void TheVerifiedVariantsCannotBeChangedByCallers()
        {
            Assert.True(!(FlightSources.CallOfTheWildWingsGraph is string[]), "the graph is not its backing array");
            Assert.True(!(FlightSources.CallOfTheWildWingsGraph is IList<string> graph) || graph.IsReadOnly, "the graph is read-only");
            Assert.True(!(FlightSources.Variants is IList<KeyValuePair<string, IReadOnlyList<string>>> list) || list.IsReadOnly, "the variant list is read-only");
            Assert.Equal(2, FlightSources.Variants.Count, "vanilla and Call of the Wild 1.14.4c");
        }

        private static List<string> AirborneSignatures() => FlightSources.CallOfTheWildWingsGraph.Skip(2).ToList();

        private static List<bool> AllSame() => new List<bool> { true, true, true, true, true };

        private static string Structure(List<string> buff = null, string guid = FlightSources.AirborneFeatureGuid, bool exact = true, List<string> airborne = null,
            List<bool> same = null, string assembly = "CallOfTheWild") =>
            FlightSources.CallOfTheWildStructure(buff ?? CotwGraph(), guid, exact, airborne ?? AirborneSignatures(), same ?? AllSame(), assembly);

        public static void CallOfTheWildsGraphMustHaveItsStructureNotJustItsSignatures()
        {
            Assert.Null(Structure(), "two retained immunities, then the installed Airborne feature's own five components");
            // Codex round 1: the same seven signatures regrouped (two terrain immunities in the appended part) are not it.
            List<string> regrouped = CotwGraph();
            regrouped[1] = "AddConditionImmunity:DifficultTerrain";
            regrouped[2] = "BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature";
            Assert.Equal(FlightSources.CallOfTheWild, FlightSources.VariantOf(regrouped), "the multiset alone would match");
            Assert.True(Structure(buff: regrouped) != null, "but the retained immunities are not first, in order");
            Assert.True(Structure(buff: CotwGraph().Take(6).ToList()) != null, "a short component array");
            Assert.True(FlightSources.CallOfTheWildStructure(null, FlightSources.AirborneFeatureGuid, true, AirborneSignatures(), AllSame(), "CallOfTheWild") != null, "no components read");
        }

        public static void TheAirborneFeatureAndItsObjectsAreChecked()
        {
            Assert.True(Structure(guid: null) != null, "no Airborne feature installed");
            Assert.True(Structure(guid: "00000000000000000000000000000000") != null, "another object under the GUID");
            Assert.True(Structure(exact: false) != null, "a subclass of the feature type");
            List<string> otherAirborne = AirborneSignatures();
            otherAirborne[4] = "ManeuverImmunity:Grapple";
            Assert.True(Structure(airborne: otherAirborne) != null, "Airborne changed by something else");
            Assert.True(Structure(airborne: AirborneSignatures().Take(4).ToList()) != null, "Airborne with fewer components");
            List<bool> copied = AllSame();
            copied[3] = false;
            Assert.True(Structure(same: copied) != null, "an appended component that is a copy, not Airborne's own object");
            Assert.True(Structure(same: new List<bool> { true, true }) != null, "too few compared");
            Assert.True(Structure(assembly: "SomethingElse") != null, "an AddFlying type from another assembly");
            Assert.True(Structure(assembly: null) != null, "no AddFlying");
            // The native layer passes "CallOfTheWild" only when the type's assembly is the loaded mod's own (by reference).
            Assert.True(Structure(assembly: "another assembly") != null, "an AddFlying from another assembly object of the same name");
            List<string> reordered = CotwGraph();
            string t = reordered[5];
            reordered[5] = reordered[6];
            reordered[6] = t;
            Assert.True(Structure(buff: reordered) != null, "the appended components out of Airborne's order");
        }

        public static void ASameSizeSubstitutionThatShiftsCountsIsNotASource()
        {
            List<string> shifted = CotwGraph();
            shifted[0] = "BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature"; // three Ground immunities, one terrain immunity
            Assert.Null(FlightSources.VariantOf(shifted), "same size, different counts");
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", shifted) != null, "not recognized");
            List<string> vanillaShifted = Graph();
            vanillaShifted[1] = vanillaShifted[2];
            Assert.True(FlightSources.Mismatch(Red, "BuffWingsDraconicRed", "BlueprintBuff", vanillaShifted) != null, "a vanilla-size graph with a repeated immunity");
        }
    }
}
