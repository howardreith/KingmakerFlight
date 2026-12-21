using System;
using System.Collections;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 14, "s14-fly-ordinary-open": the Fly spell in ordinary play, with no lab request of any kind. The run starts
    /// with Flight's defaults (Flight's own Fly registered for saves, not offered; spell flight not admitted), then switches
    /// the experimental spell-flight option through the same settings call the mod manager's toggle makes (injected, not a
    /// physical click). On Flight alone Flight's own Fly then appears on the Sorcerer/Wizard list; with Call of the Wild that
    /// mod's verified Fly stays the one Fly on it and Flight's is never listed. A Wizard recruit learns Fly through the
    /// level-up's own offer from that list, prepares and casts it on the wingless main character; the recipient stays on the
    /// floor until its Fly command takes off, lands and takes off again. The option is switched back off at the end.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FlyOrdinary(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-ordinary", ["record"] = record });
            bool optionAtLoad = product.SpellFlightOption;
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("landFlyOrdinary", () => LandIfHeld(a)));
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("spellFlightOption",
                () =>
                {
                    record["optionRestored"] = product.SetSpellFlightOption(optionAtLoad) ?? "restored to " + optionAtLoad;
                    record["offSaved"] = product.SpellOptionInFile == false && !product.SpellFlightOption && !product.FlySpellFlightAdmitted
                        && !WizardLevel3Flies().Contains(FlightFlyAbilityGuid);
                    if (!(bool)record["offSaved"]) throw new InvalidOperationException("Spell flight option was not restored");
                }));

            // The defaults, before the player chooses anything.
            var defaults = new JObject
            {
                ["request"] = result["flySpellRequest"],
                ["suppress"] = result["flySpellSuppress"],
                ["option"] = optionAtLoad,
                ["admitted"] = product.FlySpellFlightAdmitted,
                ["registration"] = product.FlySpellRegistration,
                ["offered"] = product.FlySpellOffered,
                ["existing"] = product.ExistingFly,
                ["status"] = product.FlySpellStatus,
                ["wizard3"] = new JArray(WizardLevel3Flies()),
            };
            record["defaults"] = defaults;
            bool flightOwnRegistered = ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid) != null && ResourcesLibrary.TryGetBlueprint(FlightFlyBuffGuid) != null;
            defaults["flightOwnRegistered"] = flightOwnRegistered;
            string expectedAtLoad = WithCallOfTheWild ? "RegisteredUnlisted" : "RegisteredNotOffered";
            Check("fly ordinary: the defaults: no lab request, the option off, Flight's own Fly registered for saves but not offered, spell flight not admitted",
                (string)result["flySpellRequest"] == null && (string)result["flySpellSuppress"] == null && !optionAtLoad && !product.FlySpellFlightAdmitted
                && product.FlySpellRegistration == expectedAtLoad && !product.FlySpellOffered && flightOwnRegistered
                && !WizardLevel3Flies().Contains(FlightFlyAbilityGuid), defaults);

            // The player's choice: the experimental option, through the mod manager's own settings call.
            var choice = new JObject { ["input"] = "the mod manager option, set through its settings call (injected, not a physical click)" };
            record["option"] = choice;
            // The refusal is compared as the product returned it: a null string stored in a JObject is a JValue of type String
            // holding null, not a JTokenType.Null token (native runs 20261219T064326Z and 064442Z failed this check on that).
            string refusal = product.SetSpellFlightOption(true);
            choice["refusal"] = refusal;
            yield return Seconds(0.5f);
            choice["option"] = product.SpellFlightOption;
            choice["saved"] = product.SpellOptionInFile;
            choice["admitted"] = product.FlySpellFlightAdmitted;
            choice["registration"] = product.FlySpellRegistration;
            choice["offered"] = product.FlySpellOffered;
            choice["lists"] = new JArray(product.FlySpellListed);
            choice["offerLists"] = new JArray(product.FlySpellOfferLists);
            string[] owners = product.FlySpellListOwners;
            choice["listOwners"] = new JArray(owners);
            choice["skipped"] = new JArray(product.FlySpellUnlisted);
            choice["status"] = product.FlySpellStatus;
            // Check the actual item list independently of the product's own report.
            BlueprintSpellbook itemBook = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintSpellbook>()
                .SingleOrDefault(b => b.name == "ArmagsBladeSpellbook");
            bool itemUnchanged = itemBook?.SpellList != null && itemBook.SpellList.name == "ArmagsBladeSpellList"
                && !itemBook.SpellList.GetSpells(3).Any(x => x != null && x.AssetGuid == FlightFlyAbilityGuid);
            choice["itemExcluded"] = itemUnchanged;
            string[] flies = WizardLevel3Flies();
            choice["wizard3"] = new JArray(flies);
            choice["abilityGuid"] = product.FlySpellAbilityGuid;
            choice["sorcererListHasIt"] = SpellbookListHas("SorcererSpellbook", product.FlySpellAbilityGuid);
            choice["wizardListHasIt"] = SpellbookListHas("WizardSpellbook", product.FlySpellAbilityGuid);
            string expectedGuid = WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid;
            Check("fly ordinary: the option offers exactly one Fly: Flight's own alone, that mod's verified Fly with Call of the Wild",
                refusal == null && product.SpellFlightOption && product.SpellOptionInFile == true && product.FlySpellFlightAdmitted
                && product.FlySpellRegistration == (WithCallOfTheWild ? "RegisteredUnlisted" : "Listed") && product.FlySpellOffered == !WithCallOfTheWild
                && itemUnchanged && flies.Length == 1 && flies[0] == expectedGuid && product.FlySpellAbilityGuid == expectedGuid
                && (bool)choice["wizardListHasIt"] && (bool)choice["sorcererListHasIt"]
                // Each list it joins names what casts from it (a spellbook, or a feature's special list).
                && owners.Length == product.FlySpellOfferLists.Length && owners.All(o => o.Length > o.IndexOf(": ", StringComparison.Ordinal) + 2), choice);

            Unarmour(a, record);
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            JToken learned = (record["wizardLevels"] as JArray)?.LastOrDefault();
            record["learned"] = learned;
            record["wizardId"] = wizard?.UniqueId;
            record["recipient"] = a.CharacterName;
            record["effects"] = new JArray(product.FlyEffects(a));
            record["groundedAfterCast"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            Check("fly ordinary: the Wizard learns Fly from the list's own level-up offer, prepares it and casts it on the wingless recipient, who stays on the floor",
                wizard != null && learned != null && (bool?)learned["offeredAtLevel3"] == true && (bool?)learned["selected"] == true
                && (string)learned["list"] == "WizardSpellList" && product.FlyEffects(a).Length == 1 && (bool)record["groundedAfterCast"], record);

            // The recipient's own command: drawn with its clock, takes off, lands, takes off again.
            var command = new JObject();
            record["command"] = command;
            command["shown"] = product.FlyCommandShown(a);
            command["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            command["airborne"] = product.OwnedAltitude(a);
            command["source"] = product.ActiveFlightSource(a);
            command["airborneRefusal"] = product.SetSpellFlightOption(false);
            command["held"] = product.SpellFlightOption && product.SpellOptionInFile == true && product.FlyingOnSpell(a);
            command["land"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            command["landed"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            command["again"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            command["airborneAgain"] = product.OwnedAltitude(a);
            command["landAgain"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            command["landedAgain"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            string shown = (string)command["shown"] ?? "";
            float? up = (float?)command["airborne"], upAgain = (float?)command["airborneAgain"];
            Check("fly ordinary: the recipient's Fly command shows its time left, takes off, lands and takes off again on the spell",
                shown.Contains(" left") && up.HasValue && Math.Abs(up.Value - 0.5f) < 0.05f && (string)command["source"] == (WithCallOfTheWild ? "FlyBuff" : "KingmakerFlightFlyBuff")
                && !string.IsNullOrEmpty((string)command["airborneRefusal"]) && (bool)command["held"]
                && (bool)command["landed"] && upAgain.HasValue && Math.Abs(upAgain.Value - 0.5f) < 0.05f && (bool)command["landedAgain"], command);
        }

        // The abilities on the Sorcerer/Wizard list at level 3 that are a Fly (by name or by a known Fly GUID), as GUIDs.
        private static string[] WizardLevel3Flies()
        {
            var list = ResourcesLibrary.TryGetBlueprint(WizardListGuid) as BlueprintSpellList;
            return (list?.GetSpells(3) ?? Enumerable.Empty<BlueprintAbility>())
                .Where(x => x != null && (x.name == "Fly" || x.name == "FlyAbility" || x.AssetGuid == FlightFlyAbilityGuid || x.AssetGuid == CotwFlyAbilityGuid))
                .Select(x => x.AssetGuid).ToArray();
        }

        // Whether the named spellbook's own list offers the ability at level 3.
        private static bool SpellbookListHas(string spellbook, string abilityGuid)
        {
            BlueprintSpellbook book = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintSpellbook>().FirstOrDefault(b => b.name == spellbook);
            return book?.SpellList != null && abilityGuid != null && book.SpellList.GetSpells(3).Any(x => x != null && x.AssetGuid == abilityGuid);
        }
    }
}
