using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Shields;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07-A native measurements ("s07-rules", run as "s07-rules-open"): the readings an untrained Fly check is built from,
    /// on real equipped characters; the deterministic choice between two active Wings sources and what happens when the
    /// chosen one ends; the engine's turn lifecycle; and one normal move's distance against the turn-based move action.
    /// Nothing here rolls a die or changes a rule: it measures what the product reads.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string MutagenBuffGuid = "e4979934bdb39d842b28bee614606823";

        private IEnumerator Rules(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "rules", ["rules"] = record });
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landRulesParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);

            // --- 1. the readings, as the characters are and with armour and a shield put on -----------------------------
            var readings = new JObject();
            record["readings"] = readings;
            readings["aAsIs"] = Readings(a);
            readings["bAsIs"] = Readings(b);
            BlueprintItemArmor chain = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintItemArmor>()
                .Where(x => x.name == "ChainmailStandard" && x.ArmorChecksPenalty < 0).FirstOrDefault();
            BlueprintItemShield shield = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintItemShield>()
                .Where(x => x.name == "HeavyShield" && x.ArmorComponent != null && x.ArmorComponent.ArmorChecksPenalty < 0).FirstOrDefault();
            readings["armourItem"] = chain == null ? null : new JObject { ["name"] = chain.name, ["guid"] = chain.AssetGuid, ["blueprintPenalty"] = chain.ArmorChecksPenalty };
            readings["shieldItem"] = shield == null ? null : new JObject { ["name"] = shield.name, ["guid"] = shield.AssetGuid, ["blueprintPenalty"] = shield.ArmorComponent.ArmorChecksPenalty };
            var armourBefore = a.Body.Armor.MaybeItem;
            var secondaryBefore = a.Body.CurrentHandsEquipmentSet.SecondaryHand.MaybeItem;
            var primaryBefore = a.Body.CurrentHandsEquipmentSet.PrimaryHand.MaybeItem;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreRulesEquipment", () =>
            {
                try
                {
                    if (a.Body.Armor.HasItem) a.Body.Armor.RemoveItem();
                    if (armourBefore != null) a.Body.Armor.InsertItem(armourBefore);
                    var set = a.Body.CurrentHandsEquipmentSet;
                    if (set.SecondaryHand.HasItem) set.SecondaryHand.RemoveItem();
                    if (primaryBefore != null && !set.PrimaryHand.HasItem) set.PrimaryHand.InsertItem(primaryBefore);
                    if (secondaryBefore != null) set.SecondaryHand.InsertItem(secondaryBefore);
                }
                catch (Exception)
                {
                }
            }));
            try
            {
                // Unenchanted standard chain mail alone (the character's own shield taken off: restored at cleanup), so the
                // reading can be compared with the armour's own penalty.
                if (a.Body.CurrentHandsEquipmentSet.SecondaryHand.HasItem) a.Body.CurrentHandsEquipmentSet.SecondaryHand.RemoveItem();
                if (chain != null)
                {
                    if (a.Body.Armor.HasItem) a.Body.Armor.RemoveItem();
                    a.Body.Armor.InsertItem(chain.CreateEntity());
                }
            }
            catch (Exception exception)
            {
                readings["armourError"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Seconds(1.5f);
            readings["aInArmour"] = Readings(a);
            try
            {
                var set = a.Body.CurrentHandsEquipmentSet;
                // A two-handed weapon leaves no hand for a shield: it is taken off for this reading (restored at cleanup).
                if (set.PrimaryHand.HasItem && set.PrimaryHand.MaybeWeapon != null && set.PrimaryHand.MaybeWeapon.HoldInTwoHands) set.PrimaryHand.RemoveItem();
                if (set.SecondaryHand.HasItem) set.SecondaryHand.RemoveItem();
                if (shield != null) set.SecondaryHand.InsertItem(shield.CreateEntity());
            }
            catch (Exception exception)
            {
                readings["shieldError"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Seconds(1.5f);
            readings["aInArmourAndShield"] = Readings(a);
            JObject asIs = (JObject)readings["aAsIs"], armoured = (JObject)readings["aInArmour"], shielded = (JObject)readings["aInArmourAndShield"];
            int dex = (int?)asIs["dexterityModifier"] ?? 99;
            int dexScore = (int?)asIs["dexterityScore"] ?? -99;
            Check("rules readings: the Dexterity modifier read for the Fly check is the attribute's own bonus ((score - 10) / 2, rounded down), on the flyer and on a second party character",
                (int?)asIs["dexterityModifier"] == (int)Math.Floor((dexScore - 10) / 2.0) && (int?)((JObject)readings["bAsIs"])["dexterityModifier"] == (int)Math.Floor((((int?)((JObject)readings["bAsIs"])["dexterityScore"] ?? -99) - 10) / 2.0), readings);
            Check("rules readings: with standard chain mail put on (no shield), the armor check penalty read is negative and equals the armour's own penalty; with a standard heavy shield as well, it is the sum of the two; nothing positive is ever read",
                chain != null && shield != null && (int?)armoured["armorCheckPenalty"] == chain.ArmorChecksPenalty
                    && (int?)shielded["armorCheckPenalty"] == chain.ArmorChecksPenalty + shield.ArmorComponent.ArmorChecksPenalty
                    && (int?)shielded["armorCheckPenalty"] < (int?)armoured["armorCheckPenalty"] && (int?)armoured["armorCheckPenalty"] < 0, readings);
            // (Mobility's own total is recorded beside it; for a character without Mobility ranks or bonuses it can equal the
            // Fly modifier by coincidence, so it is not compared. That Mobility is never read is the unit tests' and the source's.)
            Check("rules readings: the Fly modifier is Dex + armor check + size + maneuverability (Average +0), each once: its total and parts match the readings in each outfit",
                new[] { asIs, armoured, shielded }.All(r => (bool?)r["available"] == true && (int?)r["flyModifier"] == (int?)r["dexterityModifier"] + (int?)r["armorCheckPenalty"] + (int?)r["sizeModifier"]), readings);

            // --- 2. two active sources, the choice and its loss ------------------------------------------------------------
            var choice = new JObject();
            record["sourceChoice"] = choice;
            BlueprintBuff mutagen = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(MutagenBuffGuid);
            choice["mutagenFound"] = mutagen != null && mutagen.name == "BuffWingsMutagen";
            Buff mutagenBuff = null;
            if (mutagen != null)
            {
                mutagenBuff = a.Descriptor.Buffs.AddBuff(mutagen, a, TimeSpan.FromMinutes(10), null);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeMutagenWings", () => { if (mutagenBuff != null && a.Descriptor.Buffs.Enumerable.Contains(mutagenBuff)) mutagenBuff.Remove(); }));
            }

            yield return Seconds(0.5f);
            choice["activeSources"] = new JArray(product.ActiveSourceNames(a));
            choice["chosen"] = product.ChosenSourceName(a);
            choice["profileGrounded"] = product.ManeuverProfileName(a);
            CommandOutcome takeoff = Outcome(a, "ascend", choice, "takeoff");
            yield return Seconds(1f);
            choice["airborne"] = product.OwnedAltitude(a);
            choice["flightSource"] = product.SourcedFlightOf(a);
            choice["profileAirborne"] = product.ManeuverProfileName(a);
            if (wingsA != null) wingsA.IsOn = false; // the chosen source ends; the mutagen's Wings stay
            yield return Seconds(1.5f);
            choice["altitudeAfterChosenEnded"] = product.OwnedAltitude(a);
            choice["activeSourcesAfter"] = new JArray(product.ActiveSourceNames(a));
            choice["profileAfter"] = product.ManeuverProfileName(a);
            Check("rules sources: with Red Draconic Wings and the mutagen's Wings both active, the takeoff chooses Red (the canonical order, whatever order the buffs are stored in) and its profile, Qualified, applies",
                (bool?)choice["mutagenFound"] == true && ((JArray)choice["activeSources"]).Count == 2 && (string)choice["chosen"] == "BuffWingsDraconicRed"
                    && takeoff != null && takeoff.Accepted && ((string)choice["flightSource"] ?? "").StartsWith("BuffWingsDraconicRed", StringComparison.Ordinal)
                    && (string)choice["profileAirborne"] == "BuffWingsDraconicRed Qualified", choice);
            Check("rules sources: when the chosen Red Wings end, the flight ends with them (the free source-lost landing) although the mutagen's Wings are still active; the profile does not transfer, and the grounded character's profile is now the mutagen's, Unqualified",
                choice["altitudeAfterChosenEnded"].Type == JTokenType.Null && ((JArray)choice["activeSourcesAfter"]).Select(x => (string)x).SequenceEqual(new[] { "BuffWingsMutagen" })
                    && (string)choice["profileAfter"] == "BuffWingsMutagen Unqualified", choice);
            if (mutagenBuff != null && a.Descriptor.Buffs.Enumerable.Contains(mutagenBuff)) mutagenBuff.Remove();
            if (wingsA != null) wingsA.IsOn = true;
            yield return Seconds(0.5f);

            // --- 3. the turn lifecycle, and one normal move ---------------------------------------------------------------
            var turns = new JObject();
            record["turns"] = turns;
            turns["ready"] = product.TurnLifecycleReady;
            turns["status"] = product.TurnLifecycleStatus;
            int[] countsBefore = product.TurnLifecycleCounts();
            Vector3 forward = AwayFromCamera(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 6f);
            if (enemy == null)
            {
                Check("rules turns: native turn-based combat started", false, turns);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            turns["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            var flyerTurns = new JArray();
            turns["flyerTurns"] = flyerTurns;
            TurnController turn = null;
            for (int round = 0; round < 3 && flyerTurns.Count < 2; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen == null) break;
                turn = seen;
                float speed = a.CurrentSpeedMps;
                flyerTurns.Add(new JObject
                {
                    ["serial"] = product.TurnSerialOf(turn),
                    ["status"] = turn.Status.ToString(),
                    ["remainingSeconds"] = turn.GetRemainingTime(),
                    ["remainingMetres"] = turn.GetRemainingTime() * speed,
                    ["moveActionFeet"] = turn.GetRemainingActionMovementRangeFeet(UnitCommand.CommandType.Move).Value,
                    ["normalMoveMetres"] = product.NormalMoveMetres(a),
                    ["speedFeet"] = a.Stats.Speed.ModifiedValue,
                    ["speedMps"] = speed,
                });
                yield return Seconds(0.5f);
                yield return EndTurn(turn);
            }

            int[] countsAfter = product.TurnLifecycleCounts();
            turns["countsBefore"] = new JArray(countsBefore);
            turns["countsAfter"] = new JArray(countsAfter);
            string[] entries = product.TurnLifecycleEntries();
            turns["entries"] = new JArray(entries.Skip(Math.Max(0, entries.Length - 40)));
            List<JObject> fts = flyerTurns.OfType<JObject>().ToList();
            Check("rules turns: the turn lifecycle hooks are installed, every turn the game started was recorded with a new turn object, and the flyer's two turns were two different turn objects, each ended through TurnController.End, and every current-turn assignment came from StartTurn",
                (bool?)turns["ready"] == true && fts.Count == 2 && (long?)fts[0]["serial"] != (long?)fts[1]["serial"] && countsAfter[0] - countsBefore[0] >= 2 && countsAfter[2] - countsBefore[2] >= 2
                    && fts.All(t => entries.Any(e => e.Contains(" ending ") && e.Contains("turn#" + (long)t["serial"] + " ")))
                    // Every current-turn assignment in these rounds came from StartTurn: no turn object was replaced otherwise.
                    && countsAfter[1] - countsBefore[1] == 0, turns);
            Check("rules turns: one normal move is the Speed stat in metres, and at the start of the flyer's turn it equals the game's own move-action range (its remaining movement for a move action), within 5 cm",
                fts.Count >= 1 && fts.All(t => Math.Abs((float)t["normalMoveMetres"] - (int)t["speedFeet"] * 0.3048f) < 0.001f && Math.Abs((float)t["normalMoveMetres"] - (float)t["moveActionFeet"] * 0.3048f) <= 0.05f), turns);
        }

        /// <summary>The readings the product makes for the Fly check, beside the game's own values they come from.</summary>
        private JObject Readings(UnitEntityData unit) => new JObject
        {
            ["unit"] = unit.CharacterName,
            ["dexterityScore"] = unit.Stats.Dexterity.ModifiedValue,
            ["dexterityModifier"] = unit.Stats.Dexterity.Bonus,
            ["armorCheckPenalty"] = product.FlyArmorCheckPenalty(unit),
            ["size"] = unit.Descriptor.State.Size.ToString(),
            ["sizeModifier"] = unit.Descriptor.State.Size == Kingmaker.Enums.Size.Medium ? 0 : unit.Descriptor.State.Size == Kingmaker.Enums.Size.Small ? 2 : (int?)null,
            ["mobilityTotal"] = unit.Stats.SkillMobility.ModifiedValue,
            ["armour"] = unit.Body?.Armor?.MaybeItem?.Blueprint?.name,
            ["shield"] = unit.Body?.CurrentHandsEquipmentSet?.SecondaryHand?.MaybeItem?.Blueprint?.name,
            ["flyModifier"] = product.FlyModifierTotal(unit),
            ["flyModifierText"] = product.FlyModifierText(unit),
            ["available"] = product.FlyModifierTotal(unit).HasValue,
            ["note"] = product.FlyReadingsNote(unit),
            ["profile"] = product.ManeuverProfileName(unit),
        };
    }
}
