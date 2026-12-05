using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02-1 native scenario ("s02-reach"): reach and targeting in the game's native turn-based combat, the build's
    /// named combat mode. A kobold melee warrior stands 1.2 m from the party flyer, and a kobold ranged fighter about
    /// 9 m away. Their AI brains are paused, so the harness issues every attack on the attacker's own turn. The flyer
    /// takes off to 3 m before combat starts and must stay airborne into turn-based combat.
    /// <para>
    /// Round A, at 3 m: a height difference of 3 m counts as 1.5 m, within the 1.61 m melee reach. The flyer's melee
    /// attack on the grounded warrior, the warrior's melee attack on the flyer and the ranged fighter's attack on the flyer
    /// are each made (an attack rule fires; hit or miss).
    /// Round B, at 5 m: 2.5 m is beyond melee reach. The flyer's melee attack and the warrior's melee attack are each
    /// refused by the product before the attacker moves, with no attack rule. The ranged fighter's attack is still made,
    /// because range and sight permit. Nothing is refused for an attack the engine would allow.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float ReachAltitudeIn = 3f;
        private const float ReachAltitudeOut = 5f;

        private IEnumerator Reach(UnitEntityData flyer, UnitEntityData ally)
        {
            var setup = new JObject();
            setup["reachGuard"] = new JObject { ["ready"] = product.ReachGuardReady, ["status"] = product.ReachGuardStatus };
            Check("product attack reach guard ready", product.ReachGuardReady, setup["reachGuard"]);

            Vector3 side = flyer.View.transform.right;
            Vector3 forward = flyer.View.transform.forward;
            UnitEntityData melee = SpawnEnemy(MeleeEnemyName, flyer.Position + side * 1.2f);
            UnitEntityData ranged = SpawnEnemy(RangedEnemyName, flyer.Position + forward * 9f);
            setup["melee"] = melee == null ? null : EncounterUnit(melee);
            setup["ranged"] = ranged == null ? null : EncounterUnit(ranged);
            bool spawned = melee != null && ranged != null;
            Check("reach setup: kobold melee warrior and ranged fighter spawned near the party", spawned, setup);
            if (!spawned) yield break;
            yield return Seconds(1f);
            setup["meleeHorizontal"] = HorizontalDistance(melee.Position, flyer.Position);
            setup["rangedHorizontal"] = HorizontalDistance(ranged.Position, flyer.Position);
            setup["rangedPrimaryIsRanged"] = ranged.Body.PrimaryHand.MaybeWeapon?.Blueprint.IsRanged;
            setup["meleePrimaryIsRanged"] = melee.Body.PrimaryHand.MaybeWeapon?.Blueprint.IsRanged;
            foreach (UnitEntityData unit in new[] { flyer, ally, melee, ranged }) RaiseHitPoints(unit);
            melee.IsBrainActive = false;
            ranged.IsBrainActive = false;
            attackLog = new AttackLog();
            EventBus.Subscribe(attackLog);

            string takeoff = product.TryTakeOff(flyer, ReachAltitudeIn);
            yield return Seconds(1f);
            setup["takeoffRefusal"] = takeoff;
            EnableTurnBased();
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            for (float w = 0f; w < 20f && !TurnBasedReady(); w += 0.1f)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return new WaitForSecondsRealtime(0.1f);
            }

            setup["turnBasedCombat"] = CombatController.IsInTurnBasedCombat();
            setup["flyerAfterCombatStart"] = NativeProbe.Unit(flyer, product);
            setup["ownedAltitudeAfterCombatStart"] = product.OwnedAltitude(flyer);
            bool started = takeoff == null && TurnBasedReady() && product.OwnedAltitude(flyer) == ReachAltitudeIn;
            stages.Add(new JObject { ["label"] = "reach-setup", ["setup"] = setup });
            Check("reach setup: native turn-based combat started with the flyer still airborne at 3 m", started, setup);
            if (!started) yield break;

            // Each attacker acts on its own turn; turns of every other unit are ended at once.
            var roundA = new JObject();
            var roundB = new JObject();
            bool raised = false;
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 150f;
            while (Time.realtimeSinceStartup < deadline && !(roundA.Count == 3 && roundB.Count == 3))
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                UnitEntityData unit = turn.Unit;
                if (unit == flyer)
                {
                    if (roundA["flyerMelee"] == null) yield return Attack(flyer, melee, "flyerMelee", roundA);
                    else if (roundB["flyerMelee"] == null)
                    {
                        if (!raised)
                        {
                            roundB["raiseRefusal"] = product.TrySetAltitude(flyer, ReachAltitudeOut);
                            raised = true;
                            yield return Seconds(1f);
                            roundB["flyerAtB"] = NativeProbe.Unit(flyer, product);
                        }

                        yield return Attack(flyer, melee, "flyerMelee", roundB);
                    }
                }
                else if (unit == melee)
                {
                    JObject round = !raised ? roundA : roundB;
                    if (round["meleeOnFlyer"] == null && (raised || roundA["flyerMelee"] != null)) yield return Attack(melee, flyer, "meleeOnFlyer", round);
                }
                else if (unit == ranged)
                {
                    JObject round = !raised ? roundA : roundB;
                    if (round["rangedOnFlyer"] == null && (raised || roundA["flyerMelee"] != null)) yield return Attack(ranged, flyer, "rangedOnFlyer", round);
                }

                yield return EndTurn(turn);
            }

            roundA.Remove("raiseRefusal");
            stages.Add(new JObject { ["label"] = "reach-round-a", ["round"] = roundA });
            stages.Add(new JObject { ["label"] = "reach-round-b", ["round"] = roundB });
            evidence.WriteJson("reach-attacks.json", new JArray(attackLog.Attacks));

            Check("reach: the flyer at 3 m makes its melee attack on the grounded warrior (within vertical reach)", Made(roundA["flyerMelee"]), roundA["flyerMelee"]);
            Check("reach: the grounded warrior makes its melee attack on the flyer at 3 m", Made(roundA["meleeOnFlyer"]), roundA["meleeOnFlyer"]);
            Check("reach: the ranged fighter makes its attack on the flyer at 3 m", Made(roundA["rangedOnFlyer"]), roundA["rangedOnFlyer"]);
            Check("reach: the climb to 5 m is accepted and measured", roundB["raiseRefusal"]?.Type == JTokenType.Null && Near(F(roundB["flyerAtB"]?["entityAboveSurface"]), ReachAltitudeOut, 0.05f), roundB["flyerAtB"]);
            Check("reach: the flyer's melee attack from 5 m is refused before it moves, with no attack rule", Refused(roundB["flyerMelee"]), roundB["flyerMelee"]);
            Check("reach: the grounded warrior's melee attack on the flyer at 5 m is refused before it moves, with no attack rule", Refused(roundB["meleeOnFlyer"]), roundB["meleeOnFlyer"]);
            Check("reach: the ranged fighter's attack on the flyer at 5 m is made (range and sight permit)", Made(roundB["rangedOnFlyer"]), roundB["rangedOnFlyer"]);
            Check("reach: the flyer stayed airborne at its altitude throughout", product.OwnedAltitude(flyer) == ReachAltitudeOut, NativeProbe.Unit(flyer, product));
        }

        private static JObject EncounterUnit(UnitEntityData unit) => new JObject
        {
            ["name"] = unit.CharacterName,
            ["blueprint"] = unit.Blueprint.name,
            ["id"] = unit.UniqueId,
            ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z),
            ["weapon"] = unit.Body.PrimaryHand.MaybeWeapon?.Blueprint.name,
        };

        /// <summary>An attack the engine made: at least one attack rule, no reach refusal.</summary>
        private static bool Made(JToken record) =>
            record is JObject r && (int?)r["attackRules"] >= 1 && (int?)r["reachRefusals"] == 0;

        /// <summary>
        /// An attack the product refused: one reach refusal, no attack rule, the command interrupted, and the attacker
        /// moved less than 0.1 m horizontally.
        /// </summary>
        private static bool Refused(JToken record) =>
            record is JObject r && (int?)r["reachRefusals"] == 1 && (int?)r["attackRules"] == 0 && (string)r["result"] == "Interrupt"
            && (float?)r["attackerHorizontalMove"] < 0.1f;
    }
}
