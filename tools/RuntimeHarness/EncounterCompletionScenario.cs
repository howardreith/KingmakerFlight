using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02-3 native scenario ("s02-encounter"): the first tactical flight encounter in native turn-based combat, with the
    /// enemies' own AI choosing every enemy action. The party flyer and a grounded ally face a kobold melee warrior
    /// (3 m from the ally) and a kobold ranged fighter (about 10 m away).
    /// <list type="bullet">
    /// <item>Round 1: the flyer, at 3 m, attacks the warrior within vertical reach. The view's height, the entity's height
    /// and the ground plus the carrier are sampled every frame through the attack and must agree.</item>
    /// <item>Round 2: on its turn the flyer climbs to 5 m, beyond the warrior's melee reach. Every enemy turn must end by
    /// itself (no stall, no harness command). Every attack an enemy makes must be legal when made: within reach by the
    /// engine's distance, or a ranged attack.</item>
    /// <item>Round 3: on its turn the flyer lands by the controls command, then an ordinary native move order is issued
    /// and must complete with the unit grounded (ordinary control restored).</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator EncounterCompletion(UnitEntityData flyer, UnitEntityData ally)
        {
            var setup = new JObject();
            Check("product attack reach guard ready", product.ReachGuardReady, new JObject { ["status"] = product.ReachGuardStatus });
            Vector3 forward = flyer.View.transform.forward;
            UnitEntityData melee = SpawnEnemy(MeleeEnemyName, ally.Position + forward * 3f);
            UnitEntityData ranged = SpawnEnemy(RangedEnemyName, flyer.Position + forward * 10f);
            bool spawned = melee != null && ranged != null;
            Check("encounter setup: kobold melee warrior and ranged fighter spawned", spawned, setup);
            if (!spawned) yield break;
            yield return Seconds(1f);
            foreach (UnitEntityData unit in new[] { flyer, ally, melee, ranged }) RaiseHitPoints(unit);
            attackLog = new AttackLog();
            EventBus.Subscribe(attackLog);
            string takeoff = product.TryTakeOff(flyer, ReachAltitudeIn);
            yield return Seconds(1f);
            EnableTurnBased();
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            for (float w = 0f; w < 20f && !TurnBasedReady(); w += 0.1f)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return new WaitForSecondsRealtime(0.1f);
            }

            bool started = takeoff == null && TurnBasedReady() && product.OwnedAltitude(flyer) == ReachAltitudeIn;
            Check("encounter setup: native turn-based combat started with the flyer airborne at 3 m and enemy AI active", started && melee.IsBrainActive && ranged.IsBrainActive, setup);
            if (!started) yield break;

            var enemyTurns = new JArray();
            var flyerTurns = new JObject();
            int flyerTurnCount = 0;
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 240f;
            bool done = false;
            while (Time.realtimeSinceStartup < deadline && !done)
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 30f, t => found = t);
                if (found == null) break;
                turn = found;
                UnitEntityData unit = turn.Unit;
                if (unit == melee || unit == ranged)
                {
                    yield return WatchEnemyTurn(turn, flyer, ally, enemyTurns);
                    continue; // the enemy's own AI ends its turn
                }

                if (unit == flyer)
                {
                    flyerTurnCount++;
                    if (flyerTurnCount == 1)
                    {
                        var sampled = new JObject();
                        yield return SampledAttack(flyer, melee, sampled);
                        flyerTurns["round1Attack"] = sampled;
                    }
                    else if (flyerTurnCount == 2)
                    {
                        flyerTurns["round2Climb"] = product.Command(flyer, "ascend") ?? "accepted";
                        yield return Seconds(0.5f);
                        product.Command(flyer, "ascend");
                        yield return Seconds(0.5f);
                        flyerTurns["round2Altitude"] = product.OwnedAltitude(flyer);
                    }
                    else
                    {
                        var landing = new JObject();
                        landing["landResult"] = product.Command(flyer, "land");
                        yield return Seconds(1f);
                        landing["afterLanding"] = NativeProbe.Unit(flyer, product);
                        flyerTurns["round3Landing"] = landing;
                        done = true;
                    }
                }

                yield return EndTurn(turn);
            }

            // Ordinary control after landing: a native move order in combat, on the flyer's own movement.
            var move = new JObject();
            if (done)
            {
                TurnController flyerTurn = null;
                yield return NextFlyerTurn(flyer, enemyTurns, ally, t => flyerTurn = t);
                if (flyerTurn != null)
                {
                    Vector3 start = flyer.Position;
                    Vector3 target = ObstacleAnalyzer.GetNearestNode(start + flyer.View.transform.right * 2f).clampedPosition;
                    var order = new UnitMoveTo(target, 0.3f);
                    flyer.Commands.Run(order);
                    for (float w = 0f; w < 8f && !order.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                    yield return Seconds(0.5f);
                    JObject after = NativeProbe.Unit(flyer, product);
                    move["moved"] = HorizontalDistance(start, flyer.Position);
                    move["result"] = order.Result.ToString();
                    move["after"] = after;
                    move["grounded"] = ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"]));
                    yield return EndTurn(flyerTurn);
                }
            }

            stages.Add(new JObject { ["label"] = "encounter-enemy-turns", ["turns"] = enemyTurns });
            stages.Add(new JObject { ["label"] = "encounter-flyer", ["flyer"] = flyerTurns, ["move"] = move });
            evidence.WriteJson("encounter-attacks.json", new JArray(attackLog.Attacks));

            JObject attack = flyerTurns["round1Attack"] as JObject;
            Check("encounter: the flyer's attack at 3 m is made and its displayed and mechanical heights agree through it",
                attack != null && (int?)attack["attackRules"] >= 1 && (float?)attack["maxViewEntityDelta"] <= 0.05f && (float?)attack["maxCarrierDelta"] <= 0.05f
                && (int?)attack["frames"] > 10, attack);
            Check("encounter: the flyer climbs to 5 m on its turn", (float?)flyerTurns["round2Altitude"] == ReachAltitudeOut, flyerTurns);
            JArray afterClimb = new JArray(enemyTurns.Where(t => (bool?)t["afterClimb"] == true));
            Check("encounter: every enemy turn ended by itself within its time limit",
                enemyTurns.Count >= 4 && enemyTurns.All(t => (bool?)t["endedByItself"] == true), enemyTurns);
            Check("encounter: every enemy attack was legal when made (within reach, or ranged)",
                enemyTurns.SelectMany(t => (JArray)t["attacks"] ?? new JArray()).All(a => (bool?)a["legal"] == true), enemyTurns);
            Check("encounter: with the flyer beyond melee reach the enemies still acted (attacks on reachable targets, ranged attacks or movement)",
                afterClimb.Count >= 2 && afterClimb.All(t => (bool?)t["acted"] == true), afterClimb);
            Check("encounter: landing by the controls command restored the ground",
                flyerTurns["round3Landing"] is JObject l && l["landResult"]?.Type == JTokenType.Null
                && ScenarioChecks.Grounded(F(l["afterLanding"]?["flyHeight"]), F(l["afterLanding"]?["entityAboveSurface"])) && product.OwnedCount == 0, flyerTurns["round3Landing"]);
            Check("encounter: after landing an ordinary move order completes on the ground",
                (bool?)move["grounded"] == true && (float?)move["moved"] > 1f, move);
        }

        /// <summary>
        /// One enemy turn under its own AI: waits until the turn ends (the engine's own ending, no harness command) and
        /// records every attack rule the enemy fired, with its legality at that moment.
        /// </summary>
        private IEnumerator WatchEnemyTurn(TurnController turn, UnitEntityData flyer, UnitEntityData ally, JArray into)
        {
            UnitEntityData enemy = turn.Unit;
            int ruleIndex = attackLog.Attacks.Count;
            Vector3 start = enemy.Position;
            float waited = 0f;
            const float Limit = 25f;
            while (CurrentTurn == turn && turn.Status != TurnController.TurnStatus.Ended && waited < Limit)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            bool ended = CurrentTurn != turn || turn.Status == TurnController.TurnStatus.Ended;
            var attacks = new JArray();
            for (int i = ruleIndex; i < attackLog.Attacks.Count; i++)
            {
                JObject a = attackLog.Attacks[i];
                if ((string)a["initiatorId"] != enemy.UniqueId) continue;
                bool ranged = (bool?)a["ranged"] == true;
                a["legal"] = ranged || (float?)a["mechanicsDistance"] <= (float?)a["reachRadius"] + 1e-3f;
                attacks.Add(a);
            }

            float moved = HorizontalDistance(start, enemy.Position);
            into.Add(new JObject
            {
                ["unit"] = enemy.CharacterName,
                ["afterClimb"] = product.OwnedAltitude(flyer) == ReachAltitudeOut,
                ["endedByItself"] = ended && waited < Limit,
                ["seconds"] = waited,
                ["moved"] = moved,
                ["attacks"] = attacks,
                ["acted"] = attacks.Count > 0 || moved > 0.3f,
                ["unreachableMarked"] = enemy.CombatState.AIData.UnreachableUnits.Contains(flyer),
            });
            if (!ended) yield return EndTurn(turn);
        }

        /// <summary>An attack with the attacker's view, entity and carrier heights sampled every frame until it ends.</summary>
        private IEnumerator SampledAttack(UnitEntityData attacker, UnitEntityData target, JObject into)
        {
            int rulesBefore = attackLog.Count(attacker, target);
            var command = new UnitAttack(target);
            attacker.Commands.Run(command);
            float maxViewEntity = 0f, maxCarrier = 0f;
            int frames = 0;
            for (float w = 0f; w < 10f && !command.IsFinished; w += Time.unscaledDeltaTime)
            {
                Sample(attacker, ref maxViewEntity, ref maxCarrier, ref frames);
                yield return null;
            }

            for (int i = 0; i < 30; i++)
            {
                Sample(attacker, ref maxViewEntity, ref maxCarrier, ref frames);
                yield return null;
            }

            into["result"] = command.Result.ToString();
            into["attackRules"] = attackLog.Count(attacker, target) - rulesBefore;
            into["frames"] = frames;
            into["maxViewEntityDelta"] = maxViewEntity;
            into["maxCarrierDelta"] = maxCarrier;
            into["after"] = NativeProbe.Unit(attacker, product);
            Heal(encounterUnits.Concat(Game.Instance.Player.Party));
        }

        private static void Sample(UnitEntityData unit, ref float maxViewEntity, ref float maxCarrier, ref int frames)
        {
            float viewY = unit.View.transform.position.y;
            float entityY = unit.Position.y;
            float? ground = NativeProbe.GroundBelow(unit.Position);
            maxViewEntity = Math.Max(maxViewEntity, Math.Abs(viewY - entityY));
            if (ground.HasValue) maxCarrier = Math.Max(maxCarrier, Math.Abs(entityY - (ground.Value + unit.FlyHeight)));
            frames++;
        }

        /// <summary>Waits through other units' turns (enemies under their own AI) until the flyer acts again.</summary>
        private IEnumerator NextFlyerTurn(UnitEntityData flyer, JArray enemyTurns, UnitEntityData ally, Action<TurnController> found)
        {
            TurnController turn = CurrentTurn;
            for (int guard = 0; guard < 8; guard++)
            {
                TurnController next = null;
                yield return NextActingTurn(turn, 30f, t => next = t);
                if (next == null) break;
                turn = next;
                if (turn.Unit == flyer)
                {
                    found(turn);
                    yield break;
                }

                if (encounterUnits.Contains(turn.Unit)) yield return WatchEnemyTurn(turn, flyer, ally, enemyTurns);
                else yield return EndTurn(turn);
            }

            found(null);
        }
    }
}
