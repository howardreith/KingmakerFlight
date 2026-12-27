using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>One installed fact that authorizes flight: a buff, and the activatable ability that toggles it (if any).</summary>
    public sealed class FlightSource
    {
        public FlightSource(string buffName, string buffGuid, string abilityName, string abilityGuid)
        {
            BuffName = buffName;
            BuffGuid = buffGuid;
            AbilityName = abilityName;
            AbilityGuid = abilityGuid;
        }

        public string BuffName { get; }
        public string BuffGuid { get; }

        /// <summary>The activatable ability that toggles the buff; null when there is no associated toggle (the mutagen).</summary>
        public string AbilityName { get; }
        public string AbilityGuid { get; }
    }

    /// <summary>
    /// The installed flight sources Flight recognizes (Sprint 03, charter M2). A name search of the installed blueprints found
    /// no Fly spell (s03-source-survey run 20261206T181703Z on Assembly-CSharp 3b6450ff: 81,301 blueprints; FlyTest is a
    /// debug ability built on the one-shot AbilityCustomFly jump); a spell under an unrelated name would not be found that
    /// way. The persistent flight facts found are the Wings buffs: 13 toggled by an activatable ability in the Wings group
    /// (ActivationType Immediately, IsOnByDefault, DeactivateImmediately) that a Wings feature grants, plus the mutagen's,
    /// which no activatable ability applies through its own buff slot (indirect grants were not traced). Each of the 13 toggled buffs is marked a class feature and applied with no duration of
    /// its own, and is not expected to be dispellable (S03-2 tests this natively; nothing here assumes it); the mutagen's
    /// duration and dispel behaviour were not traced. In the installed game all 14 have exactly the same three-component
    /// graph: +3 dodge AC against melee, immunity to difficult terrain and immunity to buffs with the Ground descriptor.
    /// Call of the Wild 1.14.4c rewrites that graph on all 14 (<see cref="CallOfTheWildWingsGraph"/>); a recognized buff
    /// must have exactly one verified graph (<see cref="Variants"/>), and any other change is not recognized.
    /// <para>
    /// A buff counts as a source only by identity: its GUID, the canonical blueprint object it resolves to, and that
    /// object's exact component graph (one of the verified <see cref="Variants"/>). A similar name, a copied GUID on another object or a
    /// matching descriptor elsewhere is not a source. The Gunslinger lab's Wings of Air buff has the same graph but is
    /// another mod's identity and is not recognized here.
    /// </para>
    /// </summary>
    public static class FlightSources
    {
        private static readonly FlightSource[] wings =
        {
            new FlightSource("BuffWingsAngel", "d596694ff285f3f429528547f441b1c0", "AbilityWingsAngel", "13143852b74718144ac4267b949615f0"),
            new FlightSource("BuffWingsDemon", "3c958be25ab34dc448569331488bee27", "AbilityWingsDemon", "3c5c902ec6397094184195419a231ee6"),
            new FlightSource("BuffWingsDevil", "38431e32f0e210342968d3a997eb233e", "AbilityWingsDevil", "9ae14c50ef7a28e468b585c673b5c48f"),
            new FlightSource("BuffWingsDraconicBlack", "ddfe6e85e1eed7a40aa911280373c228", "AbilityWingsDraconicBlack", "a800d71694dc7634b9481c1cbf5b355f"),
            new FlightSource("BuffWingsDraconicBlue", "800cde038f9e6304d95365edc60ab0a4", "AbilityWingsDraconicBlue", "7c46d0168cbc6884694f8392802a8f39"),
            new FlightSource("BuffWingsDraconicBrass", "7f5acae38fc1e0f4c9325d8a4f4f81fc", "AbilityWingsDraconicBrass", "a5daeacf181c8bd44aea74b53542104c"),
            new FlightSource("BuffWingsDraconicBronze", "482ee5d001527204bb86e34240e2ce65", "AbilityWingsDraconicBronze", "dade4a4a146073945bb2b50c0d669d52"),
            new FlightSource("BuffWingsDraconicCopper", "a25d6fc69cba80548832afc6c4787379", "AbilityWingsDraconicCopper", "74b13a9f82635454facf7e2456fda78f"),
            new FlightSource("BuffWingsDraconicGold", "984064a3dd0f25444ad143b8a33d7d92", "AbilityWingsDraconicGold", "0d610d5c3713d5a46bca0833fad1847e"),
            new FlightSource("BuffWingsDraconicGreen", "a4ccc396e60a00f44907e95bc8bf463f", "AbilityWingsDraconicGreen", "76ade4bf20c5f48459734087cf3f9a86"),
            new FlightSource("BuffWingsDraconicRed", "08ae1c01155a2184db869e9ebedc758d", "AbilityWingsDraconicRed", "b00344e4b4134bb42a374ad8971392fd"),
            new FlightSource("BuffWingsDraconicSilver", "5a791c1b0bacee3459d7f5137fa0bd5f", "AbilityWingsDraconicSilver", "7679910a16368cc43b496cef2babe1cb"),
            new FlightSource("BuffWingsDraconicWhite", "381a168acd79cd54baf87a17ca861d9b", "AbilityWingsDraconicWhite", "04b894e77ecc2b14d9c4297c1faba0cb"),
            new FlightSource("BuffWingsMutagen", "e4979934bdb39d842b28bee614606823", null, null),
        };

        /// <summary>
        /// The exact component graph of every Wings buff, one signature per component (built by the native layer from the
        /// component's public fields, see Native.FlightSourceRegistry).
        /// </summary>
        public static readonly IReadOnlyList<string> WingsGraph = new ReadOnlyCollection<string>(new[]
        {
            "ACBonusAgainstAttacks:Dodge:+3:melee-only:value-simple-0:touch-allowed:all-attacks:no-armor-check:shield-allowed",
            "AddConditionImmunity:DifficultTerrain",
            "BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature",
        });

        /// <summary>The name of the vanilla Wings graph among the <see cref="Variants"/>.</summary>
        public const string Vanilla = "vanilla";

        /// <summary>The name of Call of the Wild's rewritten Wings graph among the <see cref="Variants"/>.</summary>
        public const string CallOfTheWild = "Call of the Wild 1.14.4c";

        /// <summary>
        /// Call of the Wild 1.14.4c-2.1's Wings graph (its FixFlying, observed natively in run 20261208T221924Z on every one
        /// of the 14 sources): the vanilla dodge bonus removed (Call of the Wild grants its own +3 against melee and touch
        /// attacks from a non-flying attacker through its RuleCalculateAC patch) and the five components of its rewritten
        /// Airborne feature appended after the two vanilla immunities, which it repeats. The native layer accepts this graph
        /// only when those five are the installed Airborne feature's own component objects (<see cref="AirborneFeatureGuid"/>).
        /// </summary>
        public static readonly IReadOnlyList<string> CallOfTheWildWingsGraph = new ReadOnlyCollection<string>(new[]
        {
            "AddConditionImmunity:DifficultTerrain",
            "BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature",
            "AddConditionImmunity:DifficultTerrain",
            "BuffDescriptorImmunity:Ground:no-fact-check:no-ignore-feature",
            "SpellImmunityToSpellDescriptor:Ground:no-caster-ignore-fact",
            "CallOfTheWild.AddFlying",
            "ManeuverImmunity:Trip",
        });

        /// <summary>The number of trailing components the Call of the Wild graph takes from the Airborne feature.</summary>
        public const int CallOfTheWildAirborneComponents = 5;

        /// <summary>The game's Airborne feature, whose components Call of the Wild appends to every Wings buff.</summary>
        public const string AirborneFeatureGuid = "70cffb448c132fa409e49156d013b175";

        private static readonly KeyValuePair<string, IReadOnlyList<string>>[] variants =
        {
            new KeyValuePair<string, IReadOnlyList<string>>(Vanilla, WingsGraph),
            new KeyValuePair<string, IReadOnlyList<string>>(CallOfTheWild, CallOfTheWildWingsGraph),
        };

        /// <summary>The verified Wings graphs, by name: a recognized buff must have exactly one of them.</summary>
        public static IReadOnlyList<KeyValuePair<string, IReadOnlyList<string>>> Variants => new ReadOnlyCollection<KeyValuePair<string, IReadOnlyList<string>>>(variants);

        // Each verified graph sorted once (the identity rule runs every frame for the panel and the source check).
        private static readonly string[][] sortedVariants = variants.Select(v => v.Value.OrderBy(x => x, StringComparer.Ordinal).ToArray()).ToArray();

        /// <summary>The verified variant whose graph the signatures are exactly (as a multiset: order free, counts exact), or null.</summary>
        public static string VariantOf(IList<string> componentSignatures)
        {
            if (componentSignatures == null) return null;
            string[] sorted = componentSignatures.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < variants.Length; i++)
            {
                if (sortedVariants[i].SequenceEqual(sorted, StringComparer.Ordinal)) return variants[i].Key;
            }

            return null;
        }

        /// <summary>
        /// The structure Call of the Wild's graph must have, beyond its signatures: exactly the two retained vanilla immunities
        /// first, in order, then the five components of the installed Airborne feature, which must itself be the game's
        /// feature under <see cref="AirborneFeatureGuid"/> (exact BlueprintFeature type) with exactly those five signatures,
        /// each appended component the very object Airborne holds at that position, and AddFlying from the CallOfTheWild
        /// assembly. Null when it holds; otherwise why not.
        /// </summary>
        /// <param name="buffSignatures">The buff's component signatures, in the buff's order.</param>
        /// <param name="airborneGuid">The GUID of the object the library holds for <see cref="AirborneFeatureGuid"/> (null: none).</param>
        /// <param name="airborneIsExactFeature">Whether that object's runtime type is exactly the game's BlueprintFeature.</param>
        /// <param name="airborneSignatures">That object's component signatures, in order.</param>
        /// <param name="suffixSameObjects">Per appended component: whether it is the very object Airborne holds at that position.</param>
        /// <param name="addFlyingAssembly">The assembly name of the appended AddFlying component's type (null: none).</param>
        public static string CallOfTheWildStructure(IList<string> buffSignatures, string airborneGuid, bool airborneIsExactFeature, IList<string> airborneSignatures,
            IList<bool> suffixSameObjects, string addFlyingAssembly)
        {
            int appended = CallOfTheWildAirborneComponents;
            int retained = CallOfTheWildWingsGraph.Count - appended;
            if (buffSignatures == null || buffSignatures.Count != CallOfTheWildWingsGraph.Count) return "the buff does not have Call of the Wild's " + CallOfTheWildWingsGraph.Count + " components";
            for (int i = 0; i < retained; i++)
            {
                if (!string.Equals(buffSignatures[i], CallOfTheWildWingsGraph[i], StringComparison.Ordinal)) return "its first components are not the two retained vanilla immunities";
            }

            if (!string.Equals(airborneGuid, AirborneFeatureGuid, StringComparison.OrdinalIgnoreCase) || !airborneIsExactFeature) return "the installed Airborne feature is not the game's feature under its GUID";
            if (airborneSignatures == null || airborneSignatures.Count != appended) return "the installed Airborne feature does not have Call of the Wild's " + appended + " components";
            for (int i = 0; i < appended; i++)
            {
                if (!string.Equals(airborneSignatures[i], CallOfTheWildWingsGraph[retained + i], StringComparison.Ordinal)) return "the installed Airborne feature's components are not Call of the Wild's";
                if (!string.Equals(buffSignatures[retained + i], airborneSignatures[i], StringComparison.Ordinal)) return "its appended components are not the Airborne feature's, in order";
            }

            if (suffixSameObjects == null || suffixSameObjects.Count != appended || suffixSameObjects.Any(same => !same)) return "its appended components are not the installed Airborne feature's own objects";
            if (addFlyingAssembly != "CallOfTheWild") return "its AddFlying component is not Call of the Wild's";
            return null;
        }

        private static readonly ReadOnlyCollection<FlightSource> supported = new ReadOnlyCollection<FlightSource>(wings);

        /// <summary>The recognized sources, the Wings family of the installed game (a read-only view; the list cannot be changed).</summary>
        public static IReadOnlyList<FlightSource> Supported => supported;

        /// <summary>
        /// The position of a recognized source buff in the canonical order (<see cref="Supported"/>), or -1: the order a
        /// flight chooses among several active sources in (<see cref="SourceChoice"/>).
        /// </summary>
        public static int RankOf(string buffGuid)
        {
            for (int i = 0; i < supported.Count; i++)
            {
                if (string.Equals(supported[i].BuffGuid, buffGuid, StringComparison.OrdinalIgnoreCase)) return i;
            }

            return -1;
        }

        public static FlightSource ByBuffGuid(string guid)
        {
            if (guid == null) return null;
            for (int i = 0; i < wings.Length; i++)
                if (string.Equals(wings[i].BuffGuid, guid, StringComparison.OrdinalIgnoreCase)) return wings[i];
            return null;
        }

        /// <summary>Null when a resolved buff is exactly the expected source; otherwise why it is not.</summary>
        public static string Mismatch(FlightSource expected, string resolvedName, string resolvedType, IList<string> componentSignatures)
        {
            if (expected == null) return "not a recognized flight source";
            if (resolvedName == null) return expected.BuffName + " (" + expected.BuffGuid + ") is not installed";
            if (resolvedType != "BlueprintBuff") return expected.BuffName + " resolves to a " + resolvedType + ", not a buff";
            if (!string.Equals(resolvedName, expected.BuffName, StringComparison.Ordinal)) return expected.BuffGuid + " is named " + resolvedName + ", not " + expected.BuffName;
            if (componentSignatures == null) return expected.BuffName + ": its components could not be read";
            if (VariantOf(componentSignatures) != null) return null;
            // Reported against the vanilla graph, counting duplicates (a repeated component is a difference too).
            List<string> missing = MultisetMinus(WingsGraph, componentSignatures);
            List<string> extra = MultisetMinus(componentSignatures, WingsGraph);
            return expected.BuffName + ": component graph matches no verified variant (" + string.Join(", ", variants.Select(v => v.Key).ToArray())
                + "); against vanilla, missing: " + (missing.Count == 0 ? "none" : string.Join(", ", missing))
                + "; unexpected: " + (extra.Count == 0 ? "none" : string.Join(", ", extra));
        }

        private static List<string> MultisetMinus(IEnumerable<string> from, IEnumerable<string> remove)
        {
            List<string> left = from.ToList();
            foreach (string item in remove) left.Remove(item);
            return left;
        }
    }
}
