using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 19 (Codex R1-F10): the stationary cast's remaining cases, turn-based, for the walker with Flight disabled and the
    /// flyer, each from a player's click through the game's pointer on its own turn: Acid Splash chosen through the game's
    /// ability targeting on an enemy beyond range (manual selection); an enemy the pointer sees but the actor has no line of
    /// sight to (an obstructed target, told apart from an occluded input hit by the pointer's own hit test); and an ordinary
    /// ranged weapon (a light crossbow equipped in an empty weapon set as test setup) on an enemy in its range.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator CombatStationaryExtras(UnitEntityData a, UnitEntityData enemy, Vector3 right, float range, CastCounter counter, AttackCounter swings,
            JObject cells, Action<TurnController> turnFound, TurnController turn, Kingmaker.UnitLogic.Abilities.Ability fact)
        {
            // 5 · Manual selection: the ability chosen through the game's targeting, then the pointer's click on an enemy 3 m beyond range.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var manual = new JObject();
            cells["manual"] = manual;
            yield return CombatPlace(a, enemy, range + 3f, right, manual, "manual");
            if (fact != null)
            {
                var priorSelected = Game.Instance.SelectedAbilityHandler.Ability;
                combatSelectedAbility.Record(priorSelected, fact.Data);
                Game.Instance.SelectedAbilityHandler.SetAbility(fact.Data);
                manual["selected"] = Game.Instance.SelectedAbilityHandler.Ability?.Blueprint?.name;
                yield return CombatCell(a, enemy, counter, swings, manual);
                // Codex R2 (R1-F13): the targeting put back as it was found (a prior selection restored), read back.
                // Codex R3 (R1-F13): only while the selection is still the scenario's own (not replaced meanwhile).
                if (combatSelectedAbility.ShouldUndo(Game.Instance.SelectedAbilityHandler.Ability))
                {
                    Game.Instance.SelectedAbilityHandler.DropAbility();
                    if (priorSelected != null) Game.Instance.SelectedAbilityHandler.SetAbility(priorSelected);
                }
                manual["selectionRestored"] = Game.Instance.SelectedAbilityHandler.Ability == priorSelected;
                if ((bool)manual["selectionRestored"]) combatSelectedAbility.Settled();
            }

            // 6 · An obstructed target: seen by the pointer, out of the actor's sight, within range.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var obstructed = new JObject();
            cells["obstructed"] = obstructed;
            yield return PlaceObstructed(a, enemy, range, right, obstructed);
            if ((bool?)obstructed["placed"] == true) yield return CombatCell(a, enemy, counter, swings, obstructed);

            // 7 · An ordinary ranged weapon: a light crossbow in an empty weapon set (test setup), no auto-use ability, an enemy in its range.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var ranged = new JObject();
            cells["ranged weapon"] = ranged;
            ItemEntityWeapon crossbow = null;
            int setBefore = a.Body.CurrentHandEquipmentSetIndex;
            var autoUse = a.AutoUseAbility;
            try
            {
                BlueprintItemWeapon blueprint = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintItemWeapon>()
                    .Where(w => w.Category == WeaponCategory.LightCrossbow && !w.IsMagic).OrderBy(w => w.name).FirstOrDefault();
                ranged["blueprint"] = blueprint?.name;
                int empty = Enumerable.Range(0, a.Body.HandsEquipmentSets.Count).FirstOrDefault(i => i != setBefore && !a.Body.HandsEquipmentSets[i].PrimaryHand.HasItem
                    && !a.Body.HandsEquipmentSets[i].SecondaryHand.HasItem);
                ranged["set"] = empty;
                if (blueprint != null && empty != setBefore)
                {
                    crossbow = blueprint.CreateEntity<ItemEntityWeapon>();
                    a.Body.HandsEquipmentSets[empty].PrimaryHand.InsertItem(crossbow);
                    a.Body.CurrentHandEquipmentSetIndex = empty;
                    combatAutoUse.Record(a.AutoUseAbility, null);
                    a.AutoUseAbility = null;
                }
            }
            catch (Exception e) { ranged["equipError"] = e.GetType().Name + ": " + e.Message; }
            ranged["weapon"] = a.Body.PrimaryHand?.MaybeWeapon?.Blueprint?.name;
            ranged["weaponRange"] = a.Body.PrimaryHand?.MaybeWeapon?.AttackRange.Meters;
            if (crossbow != null && a.Body.PrimaryHand?.MaybeWeapon == crossbow)
            {
                yield return Seconds(.5f);
                yield return CombatPlace(a, enemy, 8f, right, ranged, "ranged weapon");
                yield return CombatCell(a, enemy, counter, swings, ranged);
            }
            try
            {
                a.Body.CurrentHandEquipmentSetIndex = setBefore;
                if (crossbow != null)
                {
                    crossbow.HoldingSlot?.RemoveItem();
                    a.Inventory.Remove(crossbow);
                }
                // Codex R2 (R1-F13): the nested change undone and the tracker brought back to the scenario's own value.
                if (combatAutoUse.ShouldUndo(a.AutoUseAbility))
                {
                    a.AutoUseAbility = autoUse;
                    combatAutoUse.Record(a.AutoUseAbility, autoUse);
                }
                ranged["autoUseRestored"] = a.AutoUseAbility == autoUse;
            }
            catch (Exception e) { ranged["unequipError"] = e.GetType().Name; }
            ranged["restoredWeapon"] = a.Body.PrimaryHand?.MaybeWeapon?.Blueprint?.name;
        }

        // An obstructed target: the first bearing and distance (within range, 4 m to range - 1.5 m) where the game's pointer sees
        // the enemy's body but the actor has no line of sight to it; the first actor's choice is reused by the next.
        private IEnumerator PlaceObstructed(UnitEntityData a, UnitEntityData target, float range, Vector3 right, JObject row)
        {
            var tries = new JArray();
            row["placement"] = tries;
            if (combatBearings.TryGetValue("obstructed", out int fixedBearing) && combatObstructedDistance.HasValue)
            {
                Vector3 p = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + Quaternion.Euler(0f, fixedBearing, 0f) * right * combatObstructedDistance.Value).clampedPosition;
                target.Position = p;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + p) * .5f);
                yield return Seconds(.5f);
                bool seen = UnitUnderPointer(target, out Vector2 _, null);
                row["placed"] = seen;
                row["bearing"] = fixedBearing;
                row["placedFor"] = combatObstructedDistance.Value;
                row["bearingMatched"] = true;
                row["placedSight"] = a.HasLOS(target);
                row["targetAt"] = new JArray(Math.Round(p.x, 2), Math.Round(p.z, 2));
                yield break;
            }
            // r2-8: none found at 12 bearings and 4 distances on the site; 24 bearings and 5 distances.
            foreach (float d in new[] { range - .5f, range - 1.5f, range - 3f, 6f, 4f })
            {
                for (int k = 0; k < 24; k++)
                {
                    Vector3 p = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + Quaternion.Euler(0f, k * 15f, 0f) * right * d).clampedPosition;
                    if (Math.Abs(HorizontalDistance(p, GroundOf(a)) - d) > .4f || InsideActiveZone(p, CombatRules.LineBuffer)) continue;
                    target.Position = p;
                    yield return null;
                    if (a.HasLOS(target)) continue;
                    Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + p) * .5f);
                    yield return Seconds(.4f);
                    bool seen = UnitUnderPointer(target, out Vector2 _, null);
                    tries.Add(new JArray(k * 15, d, seen));
                    if (!seen) continue;
                    combatBearings["obstructed"] = k * 15;
                    combatObstructedDistance = d;
                    row["placed"] = true;
                    row["bearing"] = k * 15;
                    row["placedFor"] = d;
                    row["placedSight"] = false;
                    row["targetAt"] = new JArray(Math.Round(p.x, 2), Math.Round(p.z, 2));
                    yield break;
                }
            }
            row["placed"] = false;
            row["reason"] = "no point within range where the pointer sees the enemy and the actor has no line of sight";
        }

        private float? combatObstructedDistance;
    }
}
