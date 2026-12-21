using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage A, read-only ("s13-spell-survey"): the Fly spell's inventory on this stack. Every blueprint is scanned
    /// for spellbooks that use the Sorcerer/Wizard list, abilities and buffs that name flight, every list holding Flight's
    /// own Fly and the objects holding Flight's GUIDs. The product's verdicts (Call of the Wild's Fly verified or not,
    /// Flight's own registered and listed or not) are compared with what the scan finds, and Flight's own Fly's graph is
    /// read back from the library. Nothing is cast, learned or granted; the debug jumps FlyTest and FlyTrampleTest are
    /// recorded and excluded.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        internal const string FlightFlyAbilityGuid = "5c121d81ab314118ae6ef78c45a4fd1a";
        internal const string FlightFlyBuffGuid = "eae06c421c3247f0ac74878c44dd27ef";
        internal const string CotwFlyAbilityGuid = "e70ed627e4ea48ceb44bb9c314d99994";
        internal const string CotwFlyBuffGuid = "bc91b41bb7ff4e7b886dc96c171dd5fb";
        internal const string WizardListGuid = "ba0401fdeb4062f40a7aa95b6f07fe89";

        // Sprint 14 on the pinned standalone stack. This is independent of the
        // product's candidate list calculation and excludes item spellbooks.
        private static readonly string[] FlightFlyListNames =
        {
            "MagusSpellList",
            "ThassilonianAbjurationSpellList",
            "ThassilonianConjurationSpellList",
            "ThassilonianEvocationSpellList",
            "ThassilonianNecromancySpellList",
            "ThassilonianTransmutationSpellList",
            "WizardSpellList",
            "WizardTransmutationSpellList",
        };

        private static readonly string[] VanillaWizardBooks = { "WizardSpellbook", "SorcererSpellbook", "SageSpellbook", "EmpyrealSpellbook", "EldritchScoundrelSpellbook" };

        private static readonly string[] FlightNameParts = { "Fly", "Flight", "Flying", "Levitat", "Overland", "AirWalk", "WindWalk" };

        private static readonly string[] FlightNameExclusions = { "Flytrap", "FlySwatter", "Butterfly", "Dragonfly", "Firefly" };

        private bool WithCallOfTheWild => request.WithMods != null && request.WithMods.Contains("CallOfTheWild");

        private IEnumerator FlySpellSurvey(UnitEntityData flyer)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            Check("fly survey: requested before the library load", (string)result["flySpellRequest"] == "requested", new JObject { ["request"] = result["flySpellRequest"], ["existing"] = product.ExistingFly });

            string registration = product.FlySpellRegistration;
            bool cotwVerified = product.CallOfTheWildFlyVerified;
            string expected = WithCallOfTheWild ? "RegisteredUnlisted" : "Listed";
            Check("fly survey: registration", registration == expected && cotwVerified == WithCallOfTheWild,
                new JObject { ["registration"] = registration, ["expected"] = expected, ["callOfTheWildVerified"] = cotwVerified, ["status"] = product.FlySpellStatus,
                    ["listed"] = new JArray(product.FlySpellListed), ["unlisted"] = new JArray(product.FlySpellUnlisted), ["abilityGuid"] = product.FlySpellAbilityGuid });

            int scanned = 0;
            var holders = new Dictionary<string, List<BlueprintScriptableObject>>(StringComparer.OrdinalIgnoreCase)
            {
                { FlightFlyAbilityGuid, new List<BlueprintScriptableObject>() },
                { FlightFlyBuffGuid, new List<BlueprintScriptableObject>() },
            };
            var wizardBooks = new List<string>();
            var named = new JArray();
            var flightLists = new JArray();
            int flightEntries = 0, duplicateEntries = 0;
            var wizardLevel3Fly = new List<string>();
            foreach (BlueprintScriptableObject blueprint in ResourcesLibrary.LibraryObject.GetAllBlueprints().Where(b => b != null))
            {
                scanned++;
                if (blueprint.AssetGuid != null && holders.TryGetValue(blueprint.AssetGuid, out List<BlueprintScriptableObject> h)) h.Add(blueprint);
                string name = blueprint.name ?? "";
                if (blueprint is BlueprintSpellbook book && book.SpellList != null && book.SpellList.AssetGuid == WizardListGuid) wizardBooks.Add(name);
                if (blueprint is BlueprintSpellList list && list.SpellsByLevel != null)
                {
                    foreach (SpellLevelList row in list.SpellsByLevel.Where(r => r?.Spells != null))
                    {
                        int count = row.Spells.Count(s => s != null && s.AssetGuid == FlightFlyAbilityGuid);
                        if (count == 0) continue;
                        flightEntries++;
                        if (count > 1) duplicateEntries++;
                        flightLists.Add(name + "@" + row.SpellLevel + (count > 1 ? "x" + count : ""));
                    }

                    if (list.AssetGuid == WizardListGuid && list.SpellsByLevel.Length > 3 && list.SpellsByLevel[3]?.Spells != null)
                        wizardLevel3Fly.AddRange(list.SpellsByLevel[3].Spells.Where(s => s != null && (s.name ?? "").IndexOf("Fly", StringComparison.OrdinalIgnoreCase) >= 0).Select(s => s.name + "|" + s.AssetGuid));
                }

                if ((blueprint is BlueprintAbility || blueprint is BlueprintBuff)
                    && FlightNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)
                    && !FlightNameExclusions.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
                    named.Add(name + "|" + blueprint.GetType().Name + "|" + blueprint.AssetGuid);
            }

            Check("fly survey: library scanned", scanned > 80000, new JObject { ["blueprints"] = scanned });

            // Each of Flight's GUIDs is held by exactly one object, and the library's dictionary resolves it to that object.
            BlueprintAbility ability = ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid) as BlueprintAbility;
            BlueprintBuff buff = ResourcesLibrary.TryGetBlueprint(FlightFlyBuffGuid) as BlueprintBuff;
            bool single = holders.All(p => p.Value.Count == 1) && ability != null && buff != null
                && ReferenceEquals(holders[FlightFlyAbilityGuid][0], ability) && ReferenceEquals(holders[FlightFlyBuffGuid][0], buff)
                && ability.name == "KingmakerFlightFlyAbility" && buff.name == "KingmakerFlightFlyBuff";
            Check("fly survey: one object per Flight GUID", single, new JObject
            {
                ["ability"] = new JArray(holders[FlightFlyAbilityGuid].Select(b => b.name + "|" + b.GetType().FullName)),
                ["buff"] = new JArray(holders[FlightFlyBuffGuid].Select(b => b.name + "|" + b.GetType().FullName)),
            });

            JObject graph = FlyGraph(ability, buff);
            Check("fly survey: graph", graph.Value<bool>("matches"), graph);

            var expectedLists = WithCallOfTheWild ? new string[0] : FlightFlyListNames.Select(n => n + "@3").ToArray();
            var actualLists = flightLists.Select(t => (string)t).OrderBy(s => s, StringComparer.Ordinal).ToArray();
            Check("fly survey: lists", duplicateEntries == 0 && actualLists.SequenceEqual(expectedLists.OrderBy(s => s, StringComparer.Ordinal)),
                new JObject { ["lists"] = new JArray(actualLists), ["expected"] = new JArray(expectedLists), ["duplicates"] = duplicateEntries, ["entries"] = flightEntries });

            string displayName = ability?.Name, description = ability?.Description;
            Check("fly survey: text", ability == null || (displayName == "Fly" && description != null && description.IndexOf("fly", StringComparison.OrdinalIgnoreCase) >= 0 && ability.LocalizedSavingThrow?.ToString() == "Will negates (harmless)"),
                new JObject { ["name"] = displayName, ["description"] = description, ["duration"] = ability?.LocalizedDuration?.ToString(), ["save"] = ability?.LocalizedSavingThrow?.ToString(), ["icon"] = ability?.Icon != null });

            bool booksOk = WithCallOfTheWild ? VanillaWizardBooks.All(wizardBooks.Contains) : wizardBooks.OrderBy(s => s).SequenceEqual(VanillaWizardBooks.OrderBy(s => s));
            Check("fly survey: wizard-list spellbooks", booksOk, new JObject { ["spellbooks"] = new JArray(wizardBooks.OrderBy(s => s, StringComparer.Ordinal)) });

            // The genuine Fly on this stack: Call of the Wild's, on the Sorcerer/Wizard list once; none other is listed there.
            string[] expectedOnList = WithCallOfTheWild ? new[] { "FlyAbility|" + CotwFlyAbilityGuid } : new[] { "KingmakerFlightFlyAbility|" + FlightFlyAbilityGuid };
            bool debugOnly = named.Select(t => ((string)t).Split('|')[0]).Where(n => n.StartsWith("FlyTest") || n.StartsWith("FlyTrample")).Any();
            Check("fly survey: genuine Fly", wizardLevel3Fly.OrderBy(s => s).SequenceEqual(expectedOnList.OrderBy(s => s)),
                new JObject { ["wizardLevel3"] = new JArray(wizardLevel3Fly), ["expected"] = new JArray(expectedOnList), ["named"] = named, ["debugJumpsPresentAndExcluded"] = debugOnly });

            bool wingsReady = product.FlightSourcesReady;
            string[] report = product.FlightSourcesReport() ?? new string[0];
            Check("fly survey: Wings sources unchanged", wingsReady && report.Length == 14 && report.All(l => l.EndsWith("|ok")),
                new JObject { ["ready"] = wingsReady, ["status"] = product.FlightSourcesStatus, ["recognized"] = report.Count(l => l.EndsWith("|ok")) });
            yield return SpellHooksThroughUnload(true);
        }

        /// <summary>Flight's own Fly as the library holds it, against the shape it must have (a Bull's Strength-like spell).</summary>
        private static JObject FlyGraph(BlueprintAbility ability, BlueprintBuff buff)
        {
            if (ability == null || buff == null) return new JObject { ["matches"] = false, ["missing"] = true };
            BlueprintComponent[] parts = ability.ComponentsArray ?? new BlueprintComponent[0];
            var school = parts.OfType<SpellComponent>().ToArray();
            var lists = parts.OfType<SpellListComponent>().ToArray();
            var runs = parts.OfType<AbilityEffectRunAction>().ToArray();
            var actions = runs.SelectMany(r => r.Actions?.Actions ?? new Kingmaker.ElementsSystem.GameAction[0]).ToArray();
            var apply = actions.Length == 1 ? actions[0] as ContextActionApplyBuff : null;
            bool fromSpellFlag = buff.GetType().GetField("m_Flags", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) is System.Reflection.FieldInfo f
                && (Convert.ToInt32(f.GetValue(buff)) & 1) == 1;
            bool matches = ability.Type == AbilityType.Spell && ability.Range == AbilityRange.Touch && ability.CanTargetSelf && ability.CanTargetFriends
                && !ability.CanTargetEnemies && !ability.CanTargetPoint && !ability.SpellResistance
                && ability.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard && !ability.IsFullRoundAction
                && parts.Length == 3 && school.Length == 1 && school[0].School == SpellSchool.Transmutation
                && lists.Length == 1 && lists[0].SpellList != null && lists[0].SpellList.AssetGuid == WizardListGuid && lists[0].SpellLevel == 3
                && runs.Length == 1 && apply != null && ReferenceEquals(apply.Buff, buff) && !apply.Permanent && !apply.UseDurationSeconds
                && apply.IsFromSpell && !apply.IsNotDispelable && !apply.ToCaster && apply.DurationValue != null && apply.DurationValue.Rate == DurationRate.Minutes
                && apply.DurationValue.BonusValue != null && apply.DurationValue.BonusValue.ValueType == ContextValueType.Rank
                && !buff.IsClassFeature && buff.Stacking == StackingType.Replace && buff.FxOnStart != null && buff.FxOnRemove != null && fromSpellFlag && (buff.ComponentsArray ?? new BlueprintComponent[0]).Length == 0;
            return new JObject
            {
                ["matches"] = matches,
                ["type"] = ability.Type.ToString(), ["range"] = ability.Range.ToString(), ["action"] = ability.ActionType.ToString(),
                ["components"] = new JArray(parts.Select(p => p?.GetType().Name)),
                ["school"] = school.Length == 1 ? school[0].School.ToString() : null,
                ["list"] = lists.Length == 1 ? lists[0].SpellList?.name + "@" + lists[0].SpellLevel : null,
                ["durationRate"] = apply?.DurationValue?.Rate.ToString(), ["fromSpell"] = apply?.IsFromSpell, ["dispellable"] = apply != null && !apply.IsNotDispelable,
                ["buffStacking"] = buff.Stacking.ToString(), ["buffFxLinks"] = buff.FxOnStart != null && buff.FxOnRemove != null, ["buffFromSpellFlag"] = fromSpellFlag, ["buffComponents"] = (buff.ComponentsArray ?? new BlueprintComponent[0]).Length,
                ["metamagic"] = ability.AvailableMetamagic.ToString(),
            };
        }
    }
}
