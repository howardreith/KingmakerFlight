using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 27 (I2), `s27-observe-open`: observation only. A Soul Eater (`CR7_SoulEaterStandart`, the census lead with the base
    /// game's Airborne trait) is spawned in the open area as a hostile and fights on its own AI: no order is ever given to it, only
    /// the party's turns are ended. Its turns are recorded (commands and targets, attack rolls, movement, Flight's attack refusals,
    /// whether the turn ended by itself) in three situations: both party members on the ground; the flyer at 5 m on granted Wings (out
    /// of the melee reach) with the ally on the ground; Flight disabled (the flyer landed). Nothing about the creature is changed.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string ObservedLead = "CR7_SoulEaterStandart";

        // Codex S27 R1-F6: the enemy-turn row of this creature (by its identity in the snapshot) whose measured state at the turn's
        // start is the phase's: the flyer airborne at 5 m or grounded, the ally grounded, Flight active or disabled. Null otherwise.
        private static JObject PhaseRow(JArray rows, UnitEntityData creature, string flyerId, string allyId, bool flyerHigh, bool allyAirborne, bool flightActive) =>
            rows.OfType<JObject>().FirstOrDefault(r =>
            {
                var snap = r["snapshot"] as JObject;
                if (snap == null || (string)snap["enemyId"] != creature.UniqueId || (bool?)snap["flightActive"] != flightActive) return false;
                // Codex S27 R2 (R1-F6): both participants by identity, the creature's own AI on at its turn, and the native carrier height
                // (not only Flight's ownership): the ally on the ground, the flyer at 5 m or on the ground.
                if ((string)snap["aId"] != flyerId || (string)snap["bId"] != allyId || (bool?)snap["enemyBrain"] != true) return false;
                if ((bool?)snap["bAirborne"] != allyAirborne || r["allyHeight"]?.Type != JTokenType.Null || Math.Abs((float?)snap["bCarrier"] ?? 1f) > .001f) return false;
                return flyerHigh ? (bool?)snap["aAirborne"] == true && Math.Abs(((float?)r["flyerHeight"] ?? 0f) - 5f) < .05f && Math.Abs(((float?)snap["aCarrier"] ?? 0f) - 5f) < .05f
                    : (bool?)snap["aAirborne"] == false && r["flyerHeight"]?.Type == JTokenType.Null && Math.Abs((float?)snap["aCarrier"] ?? 1f) < .001f;
            });

        private IEnumerator CreatureObserve(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the creature's own AI only; the party's turns ended by the harness; the flyer's height through Flight", ["lead"] = ObservedLead };
            stages.Add(new JObject { ["label"] = "observe27", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("observe27", () => { product.SetEnabled(true); LandIfHeld(a, b); }));
            EnableTurnBased();
            var creature = SpawnEnemy(ObservedLead, GroundOf(a) - AwayFromCamera(a) * 9f);
            record["spawned"] = creature != null;
            if (creature == null) { Check("observe setup: the lead could not be spawned", false, record); yield break; }
            record["creature"] = new JObject
            {
                ["name"] = creature.CharacterName, ["blueprint"] = creature.Blueprint.name, ["size"] = creature.Descriptor.State.Size.ToString(),
                ["corpulence"] = creature.View?.Corpulence, ["brain"] = creature.IsBrainActive,
                ["weapons"] = new JArray(creature.Body.AdditionalLimbs.Select(l => l?.MaybeWeapon?.Blueprint?.name).Where(n => n != null)
                    .Concat(new[] { creature.Body.PrimaryHand?.MaybeWeapon?.Blueprint?.name }).Where(n => n != null)),
                ["airborneTrait"] = creature.Descriptor.Progression.Features.Enumerable.Any(f => f.Blueprint.AssetGuid == "70cffb448c132fa409e49156d013b175"),
                ["heldByFlight"] = product.OwnedAltitude(creature).HasValue,
            };
            // The S19 reliability pattern: the opponent gets a second and keeps its AI; the party's hit points are raised.
            yield return Seconds(1f);
            foreach (var unit in new[] { creature, a, b }) RaiseHitPoints(unit);
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "observe27");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            StartCombat(creature, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            record["creatureId"] = creature.UniqueId;
            record["flyerId"] = a.UniqueId;
            record["allyId"] = b.UniqueId;
            JObject facts = (JObject)record["creature"];
            bool ready = TurnBasedReady() && creature.IsInCombat && !product.PilotEnabled && wings != null && (bool?)facts["brain"] == true
                && (bool?)facts["airborneTrait"] == true && (bool?)facts["heldByFlight"] == false && ((JArray)facts["weapons"]).Count > 0;
            Check("observe setup: the lead fights in turn-based combat on its own AI, the flyer on granted Wings", ready, record);
            if (!ready) yield break;
            var attacks = new AttackRollLog();
            SubscribeForScenario(attacks);
            TurnController turn = null;

            // 1 · Both on the ground.
            var ground = new JArray();
            record["ground"] = ground;
            yield return EnemyRound(a, b, new[] { creature }, attacks, ground, t => turn = t);
            Check("observe ground: the lead's own turn is recorded with both party members on the ground", PhaseRow(ground, creature, a.UniqueId, b.UniqueId, false, false, true) != null, record);

            // 2 · The flyer at 5 m (its own turn), the ally on the ground.
            var high = new JArray();
            record["high"] = high;
            TurnController flyerTurn = null;
            yield return FlyerTurn(a, CurrentTurn, t => flyerTurn = t);
            record["flyerTurn"] = flyerTurn?.Unit == a;
            if (flyerTurn?.Unit == a)
            {
                record["takeoff"] = Outcome(a, "ascend")?.Text;
                yield return Seconds(2f);
                record["climb"] = product.TrySetAltitude(a, 5f);
                for (float w = 0f; w < 8f && Math.Abs((product.OwnedAltitude(a) ?? 0f) - 5f) > .02f; w += .1f) yield return Seconds(.1f);
                record["flyerHeight"] = product.OwnedAltitude(a);
                yield return EndTurn(flyerTurn);
            }
            yield return EnemyRound(a, b, new[] { creature }, attacks, high, t => turn = t);
            Check("observe high: the lead's own turn is recorded with the flyer at 5 m and the ally on the ground", PhaseRow(high, creature, a.UniqueId, b.UniqueId, true, false, true) != null, record);

            // 3 · Flight disabled: the flyer lands; the lead's turn again.
            var absent = new JArray();
            record["absent"] = absent;
            product.SetEnabled(false);
            yield return Seconds(1.5f);
            record["flyerHeightDisabled"] = a.FlyHeight;
            yield return EnemyRound(a, b, new[] { creature }, attacks, absent, t => turn = t);
            product.SetEnabled(true);
            Check("observe absent: the lead's own turn is recorded with Flight disabled", PhaseRow(absent, creature, a.UniqueId, b.UniqueId, false, false, false) != null, record);
            record["creatureHeldByFlight"] = product.OwnedAltitude(creature).HasValue;
            evidence.WriteJson("observe27", record);
        }
    }
}
