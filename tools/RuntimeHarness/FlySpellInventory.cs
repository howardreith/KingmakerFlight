using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage A ("s13-spell-inventory"), read-only, with Flight's own Fly NOT requested: the original library as
    /// the game and any staged mod built it. Every blueprint is read once:
    /// <list type="bullet">
    /// <item>the spellbooks that use the Sorcerer/Wizard list;</item>
    /// <item>every ability whose own effect applies a flight-granting buff, found by what it does, not by its name: a buff
    /// carrying an AddFlying component (any assembly), one of the Wings buffs, or one that adds the Airborne feature; with
    /// every spell list and level holding the ability, and the assemblies of the buff's components (ownership);</item>
    /// <item>the names that suggest flight, with the debug jumps FlyTest and FlyTrampleTest recorded and excluded;</item>
    /// <item>blueprints that could not be read.</item>
    /// </list>
    /// The product's verdict on an existing Fly is compared with what was found, Flight's GUIDs must be unheld, the text
    /// pack must hold none of Flight's spell text and no spell hook of Flight's may remain; after the loader's unload no
    /// spell hook of Flight's remains either. Nothing is cast, learned or granted.
    /// </summary>
    internal sealed partial class ElevationScenario
    {

        private static readonly string[] DebugJumps = { "FlyTest", "FlyTrampleTest" };

        private IEnumerator FlySpellInventory(UnitEntityData flyer)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            // Sprint 14: Flight's own Fly is registered whenever Flight is installed, so the inventory asks the lab to leave it
            // out (accepted only before the library loads, in the isolated copy).
            Check("fly inventory: registration not requested, Flight's own Fly off and its GUIDs unheld",
                result["flySpellRequest"] == null && (string)result["flySpellSuppress"] == "suppressed" && product.FlySpellRegistration == "Off"
                && ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid) == null && ResourcesLibrary.TryGetBlueprint(FlightFlyBuffGuid) == null,
                new JObject { ["registration"] = product.FlySpellRegistration, ["status"] = product.FlySpellStatus, ["request"] = result["flySpellRequest"], ["suppress"] = result["flySpellSuppress"] });

            int scanned = 0;
            var unreadable = new JArray();
            var wizardBooks = new List<string>();
            var lists = new List<BlueprintSpellList>();
            var abilities = new List<BlueprintAbility>();
            var named = new JArray();
            // The Wings identities from the product's compiled declarations (not its resolution report, which a fresh process may
            // not have filled yet): all 14 must be present and each must resolve to a buff in this library, or the scan is incomplete.
            var wingsGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in product.FlightSourceToggles() ?? new string[0]) { string g = line.Split('|')[0]; if (!string.IsNullOrEmpty(g)) wingsGuids.Add(g); }
            var wingsResolved = wingsGuids.Select(g => ResourcesLibrary.TryGetBlueprint(g) as BlueprintBuff).Where(x => x != null).ToList();
            // Positive control: the detector, given each resolved Wings buff, must say it flies (by identity), and an ordinary
            // non-flight buff (Bull's Strength's) must not; an empty identity set must recognize none of the Wings buffs.
            var bullsBuff = ((ResourcesLibrary.TryGetBlueprint(BullsStrengthGuid) as BlueprintAbility)?.ComponentsArray ?? new BlueprintComponent[0])
                .OfType<AbilityEffectRunAction>().SelectMany(x => x.Actions?.Actions ?? new Kingmaker.ElementsSystem.GameAction[0])
                .OfType<ContextActionApplyBuff>().Select(x => x.Buff).FirstOrDefault(x => x != null);
            var empty = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int byEffectAlone = wingsResolved.Count(x => FliesBuff(x, empty));
            Check("fly inventory: the Wings identity set complete and the detector controlled",
                wingsGuids.Count == 14 && wingsResolved.Count == 14 && wingsResolved.All(x => FliesBuff(x, wingsGuids))
                && bullsBuff != null && !FliesBuff(bullsBuff, wingsGuids),
                new JObject { ["declared"] = wingsGuids.Count, ["resolved"] = wingsResolved.Count, ["recognizedWithSet"] = wingsResolved.Count(x => FliesBuff(x, wingsGuids)),
                    ["recognizedByEffectAloneWithEmptySet"] = byEffectAlone, ["ordinaryBuffRejected"] = bullsBuff != null && !FliesBuff(bullsBuff, wingsGuids),
                    ["names"] = new JArray(wingsResolved.Select(x => x.name).OrderBy(x => x, StringComparer.Ordinal)) });
            int flyingToggles = 0;
            foreach (BlueprintScriptableObject blueprint in ResourcesLibrary.LibraryObject.GetAllBlueprints().Where(b => b != null))
            {
                scanned++;
                try
                {
                    if (blueprint is BlueprintSpellbook book && book.SpellList?.AssetGuid == WizardListGuid) wizardBooks.Add(book.name);
                    if (blueprint is BlueprintSpellList list) lists.Add(list);
                    if (blueprint is BlueprintAbility ability) abilities.Add(ability);
                    if (blueprint is BlueprintActivatableAbility toggle && toggle.Buff != null && FliesBuff(toggle.Buff, wingsGuids)) flyingToggles++;
                    string name = blueprint.name ?? "";
                    if ((blueprint is BlueprintAbility || blueprint is BlueprintBuff) && FlightNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)
                        && !FlightNameExclusions.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
                        named.Add(name + "|" + blueprint.GetType().Name + "|" + blueprint.AssetGuid);
                }
                catch (Exception exception)
                {
                    if (unreadable.Count < 50) unreadable.Add(blueprint.name + "|" + exception.GetType().Name);
                }
            }

            Check("fly inventory: the whole library read", scanned > 80000, new JObject { ["blueprints"] = scanned, ["unreadable"] = unreadable });

            // Where each ability is listed (list name @ level), from the lists themselves.
            var listedAt = new Dictionary<BlueprintAbility, List<string>>();
            foreach (BlueprintSpellList list in lists)
                foreach (SpellLevelList row in (list.SpellsByLevel ?? new SpellLevelList[0]).Where(r => r?.Spells != null))
                    foreach (BlueprintAbility a in row.Spells.Where(a => a != null))
                    {
                        if (!listedAt.TryGetValue(a, out List<string> at)) listedAt[a] = at = new List<string>();
                        at.Add(list.name + "@" + row.SpellLevel);
                    }

            // Flight-granting abilities by their effect: each action of the ability's own effect that applies a buff which flies.
            var granting = new JArray();
            var effectErrors = new JArray();
            foreach (BlueprintAbility ability in abilities)
            {
                try
                {
                    foreach (ContextActionApplyBuff apply in (ability.ComponentsArray ?? new BlueprintComponent[0]).OfType<AbilityEffectRunAction>()
                        .SelectMany(r => r.Actions?.Actions ?? new Kingmaker.ElementsSystem.GameAction[0]).OfType<ContextActionApplyBuff>())
                    {
                        if (apply.Buff == null || !FliesBuff(apply.Buff, wingsGuids)) continue;
                        granting.Add(new JObject
                        {
                            ["ability"] = ability.name, ["abilityGuid"] = ability.AssetGuid, ["buff"] = apply.Buff.name, ["buffGuid"] = apply.Buff.AssetGuid,
                            ["toCaster"] = apply.ToCaster, ["permanent"] = apply.Permanent, ["rate"] = apply.DurationValue?.Rate.ToString(),
                            ["lists"] = new JArray(listedAt.TryGetValue(ability, out List<string> at) ? at.OrderBy(x => x).ToArray() : new string[0]),
                            ["buffComponentAssemblies"] = new JArray((apply.Buff.ComponentsArray ?? new BlueprintComponent[0]).Where(c => c != null)
                                .Select(c => c.GetType().Assembly.GetName().Name).Distinct().OrderBy(x => x).ToArray()),
                        });
                    }
                }
                catch (Exception exception)
                {
                    if (effectErrors.Count < 50) effectErrors.Add(ability.name + "|" + exception.GetType().Name);
                }
            }

            // Supplement the spell scan with direct creature facts. Blueprint availability only.
            // Retain every identity, including same-named variants, on each stack.
            var creatures = new JArray();
            var unreadableCreatures = new JArray();
            int creaturesScanned = 0;
            var castGrants = new HashSet<string>(granting.OfType<JObject>().Select(g => (string)g["abilityGuid"]));
            var trait = ResourcesLibrary.TryGetBlueprint(AirborneFeatureGuid);
            foreach (var unit in ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintUnit>())
            {
                creaturesScanned++;
                var facts = SafeAddFacts(unit);
                if (facts == null) { unreadableCreatures.Add(unit.AssetGuid); continue; }
                bool innate = trait != null && facts.Any(f => ReferenceEquals(f, trait));
                var direct = facts.OfType<BlueprintAbility>().ToArray();
                var casts = direct.Where(a => castGrants.Contains(a.AssetGuid)).ToArray();
                var toggles = facts.OfType<BlueprintActivatableAbility>()
                    .Where(t => t.Buff != null && FliesBuff(t.Buff, wingsGuids)).ToArray();
                var effects = facts.OfType<BlueprintBuff>().Where(b => FliesBuff(b, wingsGuids)).ToArray();
                if (!innate && casts.Length == 0 && toggles.Length == 0 && effects.Length == 0) continue;
                creatures.Add(new JObject
                {
                    ["unit"] = unit.name, ["guid"] = unit.AssetGuid, ["type"] = SafeType(unit), ["innate"] = innate,
                    ["abilities"] = new JArray(direct.Select(a => a.AssetGuid)),
                    ["directFlightCasts"] = new JArray(casts.Select(a => a.AssetGuid)),
                    ["toggles"] = new JArray(toggles.Select(t => t.AssetGuid)),
                    ["effects"] = new JArray(effects.Select(b => b.AssetGuid)),
                });
            }
            result["creatureSurvey"] = new JObject
            {
                ["scanned"] = creaturesScanned, ["trait"] = trait?.AssetGuid, ["records"] = creatures,
                ["unreadable"] = unreadableCreatures, ["scope"] = "direct blueprint facts, no encounter inference",
            };
            evidence.WriteJson("creature-survey.json", (JObject)result["creatureSurvey"]);

            var listedGranting = granting.OfType<JObject>().Where(g => ((JArray)g["lists"]).Count > 0).ToList();
            var onWizard3 = listedGranting.Where(g => ((JArray)g["lists"]).Any(l => (string)l == "WizardSpellList@3")).Select(g => (string)g["ability"]).ToList();
            bool expected = WithCallOfTheWild ? onWizard3.SequenceEqual(new[] { "FlyAbility" }) : listedGranting.Count == 0;
            Check("fly inventory: the spells that grant flight by their effect, and where they are listed",
                expected && effectErrors.Count == 0,
                new JObject { ["granting"] = granting, ["listedCount"] = listedGranting.Count, ["onSorcererWizard3"] = new JArray(onWizard3), ["errors"] = effectErrors, ["flyingToggles"] = flyingToggles });

            bool booksOk = WithCallOfTheWild ? VanillaWizardBooks.All(wizardBooks.Contains) : wizardBooks.OrderBy(s => s).SequenceEqual(VanillaWizardBooks.OrderBy(s => s));
            Check("fly inventory: spellbooks on the Sorcerer/Wizard list", booksOk, new JObject { ["spellbooks"] = new JArray(wizardBooks.OrderBy(s => s, StringComparer.Ordinal)) });

            var jumps = DebugJumps.Select(n => new JObject { ["name"] = n, ["present"] = abilities.Any(a => a.name == n), ["listed"] = abilities.Where(a => a.name == n).Any(a => listedAt.ContainsKey(a)),
                ["excluded"] = "a debug ability using the one-shot AbilityCustomFly jump; not a spell and not a flight source" }).ToList();
            Check("fly inventory: the debug jumps recorded and excluded", jumps.All(j => (bool)j["present"] && !(bool)j["listed"]),
                new JObject { ["jumps"] = new JArray(jumps), ["named"] = named });

            string existing = product.ExistingFly, existingFacts = product.ExistingFlyFacts;
            // Call of the Wild's Fly: one standard action, minutes per caster level as is (no other rank).
            bool factsOk = WithCallOfTheWild ? existingFacts != null && existingFacts.Contains("standard True") && existingFacts.Contains("duration rank is the caster level True")
                : existingFacts == null;
            Check("fly inventory: the product's verdict on an existing Fly", (WithCallOfTheWild ? existing == "Verified" : existing == "Absent") && factsOk,
                new JObject { ["existing"] = existing, ["facts"] = existingFacts });
            yield return SpellHooksThroughUnload(false);
        }

        /// <summary>Whether a buff grants flight by what it carries: AddFlying (any assembly), a Wings identity, or the Airborne feature.</summary>
        // Bull's Strength: its buff is an ordinary, non-flight spell effect (the detector's negative control).
        private const string BullsStrengthGuid = "4c3d08935262b6544ae97599b3a9556d";

        private static bool FliesBuff(BlueprintBuff buff, HashSet<string> wingsGuids)
        {
            if (wingsGuids.Contains(buff.AssetGuid ?? "")) return true;
            foreach (BlueprintComponent c in buff.ComponentsArray ?? new BlueprintComponent[0])
            {
                if (c == null) continue;
                if (c.GetType().Name == "AddFlying") return true;
                if (c is AddFacts facts && (facts.Facts ?? new BlueprintUnitFact[0]).Any(f => f != null && f.AssetGuid == AirborneFeatureGuid)) return true;
            }

            return false;
        }

        /// <summary>
        /// Flight's spell hooks (the library and the localization postfixes) and its text in the current pack, then the loader's
        /// unload, then the hooks again: none may remain. <paramref name="registered"/>: Flight's own Fly was registered.
        /// </summary>
        private IEnumerator SpellHooksThroughUnload(bool registered)
        {
            var hooks = new JObject { ["before"] = SpellHooks(), ["textPresent"] = product.FlySpellTextPresent, ["productReports"] = product.FlySpellHooks };
            yield return Seconds(0.5f);
            unloadAttempted = true;
            result["unloadAttempted"] = true;
            try
            {
                unloadFirstReturned = product.InvokeRegisteredUnload();
                if (unloadFirstReturned == true) ConfirmUnloaded();
            }
            catch (Exception exception)
            {
                hooks["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Seconds(0.5f);
            hooks["unloadReturned"] = unloadFirstReturned;
            hooks["after"] = SpellHooks();
            string before = (string)hooks["before"], after = (string)hooks["after"];
            Check((registered ? "fly survey" : "fly inventory") + ": Flight's spell hooks and text, and none of its spell hooks after the unload",
                unloadFirstReturned == true && after == "" && (registered ? before == "localization" && (bool)hooks["textPresent"] : before == "" && !(bool)hooks["textPresent"]), hooks);
        }

        // "library", "localization", both or "": the postfixes Flight owns now on the two methods its spell hooks patch.
        private string SpellHooks()
        {
            var load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", Type.EmptyTypes);
            var pack = typeof(LocalizationManager).GetMethod("LoadPack", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            bool Owned(System.Reflection.MethodInfo m) => m != null && harmony.GetPatchedMethods().Contains(m) && (harmony.GetPatchInfo(m)?.Postfixes.Any(p => p.owner == "KingmakerFlight") ?? false);
            return ((Owned(load) ? "library " : "") + (Owned(pack) ? "localization" : "")).Trim();
        }
    }
}
