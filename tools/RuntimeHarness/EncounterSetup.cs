using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The disposable encounter shared by the S02 scenarios. The harness spawns hostile enemies by blueprint name near
    /// the party, turns on the game's native turn-based combat (a setting inside the isolated profile, restored at
    /// teardown), starts combat the way the game's own StartCombat action does, and drives turns. Every attack rule that
    /// fires is recorded. Participants' hit points are raised for the test so no unit dies mid-scenario; the party's are
    /// restored and the spawned enemies are destroyed at teardown.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        internal const string MeleeEnemyName = "CR0.5_KoboldMeleeWarriorLevel1";
        internal const string RangedEnemyName = "CR3_KoboldRangedFighterLevel4";
        private const int TestHitPointBonus = 400;

        private readonly List<UnitEntityData> encounterUnits = new List<UnitEntityData>();
        private readonly Dictionary<UnitEntityData, int> raisedHitPoints = new Dictionary<UnitEntityData, int>();
        private bool? turnBasedBefore;
        private AttackLog attackLog;
        private AreaEffectEntityData hazardArea;

        /// <summary>Every RuleAttackWithWeapon that fires (any initiator), with both units' heights at that moment.</summary>
        private sealed class AttackLog : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            public readonly List<JObject> Attacks = new List<JObject>();
            public readonly List<KeyValuePair<UnitEntityData, UnitEntityData>> Pairs = new List<KeyValuePair<UnitEntityData, UnitEntityData>>();

            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
            {
            }

            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                try
                {
                    Pairs.Add(new KeyValuePair<UnitEntityData, UnitEntityData>(evt.Initiator, evt.Target));
                    Attacks.Add(new JObject
                    {
                        ["initiator"] = evt.Initiator?.CharacterName,
                        ["initiatorId"] = evt.Initiator?.UniqueId,
                        ["target"] = evt.Target?.CharacterName,
                        ["targetId"] = evt.Target?.UniqueId,
                        ["weapon"] = evt.Weapon?.Blueprint.name,
                        ["ranged"] = evt.Weapon?.Blueprint.IsRanged,
                        ["hit"] = evt.AttackRoll?.IsHit,
                        ["initiatorY"] = evt.Initiator?.Position.y,
                        ["targetY"] = evt.Target?.Position.y,
                        ["initiatorFlyHeight"] = evt.Initiator?.FlyHeight,
                        ["targetFlyHeight"] = evt.Target?.FlyHeight,
                        ["mechanicsDistance"] = evt.Initiator != null && evt.Target != null ? GeometryUtils.MechanicsDistance(evt.Initiator.Position, evt.Target.Position) : (float?)null,
                        ["reachRadius"] = ReachRadius(evt),
                        ["frame"] = Time.frameCount,
                    });
                }
                catch (Exception)
                {
                }
            }

            public int Count(UnitEntityData initiator, UnitEntityData target) => Pairs.Count(p => p.Key == initiator && p.Value == target);

            /// <summary>
            /// The approach radius UnitAttack uses for this weapon (UnitAttack.GetApproachRadius): both corpulences plus the
            /// weapon's attack range (BlueprintWeaponType.AttackRange already turns 10 ft or less into max(2 ft, range - 4 ft)).
            /// </summary>
            private static float? ReachRadius(RuleAttackWithWeapon evt)
            {
                if (evt.Initiator?.View == null || evt.Target?.View == null || evt.Weapon == null) return null;
                return evt.Initiator.View.Corpulence + evt.Target.View.Corpulence + evt.Weapon.AttackRange.Meters;
            }
        }

        private UnitEntityData SpawnEnemy(string blueprintName, Vector3 near)
        {
            BlueprintUnit blueprint = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintUnit>().FirstOrDefault(b => b.name == blueprintName);
            if (blueprint == null) return null;
            Vector3 position = ObstacleAnalyzer.GetNearestNode(near).clampedPosition;
            UnitEntityData unit = Game.Instance.EntityCreator.SpawnUnit(blueprint, position, Quaternion.identity, Game.Instance.State.LoadedAreaState.MainState);
            if (unit == null) return null;
            encounterUnits.Add(unit);
            unit.Descriptor.SwitchFactions(BlueprintRoot.Instance.SystemMechanics.FactionMobs, true);
            return unit;
        }

        /// <summary>Raises a participant's hit points for the test (restored for the party at teardown).</summary>
        private void RaiseHitPoints(UnitEntityData unit)
        {
            if (unit == null || raisedHitPoints.ContainsKey(unit)) return;
            raisedHitPoints[unit] = unit.Descriptor.Stats.HitPoints.BaseValue;
            unit.Descriptor.Stats.HitPoints.BaseValue += TestHitPointBonus;
        }

        private static void Heal(IEnumerable<UnitEntityData> units)
        {
            foreach (UnitEntityData unit in units.Where(u => u != null && !u.Destroyed)) unit.Descriptor.Damage = 0;
        }

        /// <summary>Turns on the native turn-based setting (captured first, restored at teardown).</summary>
        private void EnableTurnBased()
        {
            SettingsEntityBool setting = SettingsRoot.Instance.EnableTurnBasedMode;
            if (!turnBasedBefore.HasValue) turnBasedBefore = setting.CurrentValue;
            if (!setting.CurrentValue) setting.CurrentValue = true;
        }

        /// <summary>The game's StartCombat action between one enemy and the party (memory both ways, awake, no ambush).</summary>
        private static void StartCombat(UnitEntityData enemy, UnitEntityData partyUnit)
        {
            enemy.AttackFactions.Add(partyUnit.Descriptor.Faction);
            foreach (UnitEntityData member in partyUnit.Group)
            {
                Game.Instance.UnitMemoryController.AddToMemory(enemy, member);
                member.Stealth.InAmbush = false;
                member.Wake();
            }

            foreach (UnitEntityData member in enemy.Group)
            {
                Game.Instance.UnitMemoryController.AddToMemory(partyUnit, member);
                member.Stealth.InAmbush = false;
                member.Wake();
            }
        }

        private static bool TurnBasedReady()
        {
            CombatController controller = Game.Instance.TurnBasedCombatController;
            return CombatController.IsInTurnBasedCombat() && controller != null && controller.CurrentTurn != null && !controller.WaitingForUI.Value;
        }

        private static TurnController CurrentTurn => Game.Instance.TurnBasedCombatController?.CurrentTurn;

        /// <summary>Waits for the next turn whose unit may act now (Preparing for the party, Acting for others).</summary>
        private static IEnumerator NextActingTurn(TurnController previous, float timeout, Action<TurnController> found)
        {
            for (float waited = 0f; waited < timeout; waited += Time.unscaledDeltaTime)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false; // the turn-based tick runs only unpaused
                TurnController turn = CurrentTurn;
                if (turn != null && turn != previous && TurnBasedReady()
                    && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting))
                {
                    found(turn);
                    yield break;
                }

                yield return null;
            }

            found(null);
        }

        /// <summary>Ends the current turn (the UI's End Turn) and waits until it has ended.</summary>
        private static IEnumerator EndTurn(TurnController turn, float timeout = 5f)
        {
            if (turn == null) yield break;
            if (turn.Status != TurnController.TurnStatus.Ending && turn.Status != TurnController.TurnStatus.Ended) turn.ForceToEnd();
            for (float waited = 0f; waited < timeout && CurrentTurn == turn && turn.Status != TurnController.TurnStatus.Ended; waited += Time.unscaledDeltaTime) yield return null;
        }

        /// <summary>
        /// One attack command issued by the harness and observed to its end. The record covers the command's result,
        /// the attack rules it caused, the product's reach refusals, and how far the attacker moved horizontally.
        /// </summary>
        private IEnumerator Attack(UnitEntityData attacker, UnitEntityData target, string label, JObject into)
        {
            int rulesBefore = attackLog.Count(attacker, target);
            int refusalsBefore = product.AttackRefusals;
            Vector3 start = attacker.Position;
            var command = new UnitAttack(target);
            attacker.Commands.Run(command);
            float waited = 0f;
            while (!command.IsFinished && waited < 10f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return Seconds(0.5f); // projectiles and the rule's follow-up resolve
            var record = new JObject
            {
                ["attacker"] = attacker.CharacterName,
                ["target"] = target.CharacterName,
                ["attackerFlyHeight"] = attacker.FlyHeight,
                ["targetFlyHeight"] = target.FlyHeight,
                ["heightDifference"] = target.Position.y - attacker.Position.y,
                ["horizontalDistanceBefore"] = HorizontalDistance(start, target.Position),
                ["approachRadius"] = command.ApproachRadius,
                ["finished"] = command.IsFinished,
                ["result"] = command.Result.ToString(),
                ["attackRules"] = attackLog.Count(attacker, target) - rulesBefore,
                ["reachRefusals"] = product.AttackRefusals - refusalsBefore,
                ["lastRefusal"] = product.LastAttackRefusal,
                ["attackerHorizontalMove"] = HorizontalDistance(start, attacker.Position),
                ["waitedSeconds"] = waited,
            };
            into[label] = record;
            Heal(encounterUnits.Concat(Game.Instance.Player.Party));
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Teardown: destroys the spawned enemies, restores the party's hit points and the turn-based setting.</summary>
        private JObject RemoveEncounter()
        {
            var record = new JObject();
            if (attackLog != null)
            {
                EventBus.Unsubscribe(attackLog);
                record["attackRulesRecorded"] = attackLog.Attacks.Count;
            }

            if (hazardArea != null && !hazardArea.Destroyed)
            {
                hazardArea.ForceEnd();
                record["hazardEnded"] = true;
            }

            int destroyed = 0;
            foreach (UnitEntityData unit in encounterUnits.Where(u => u != null && !u.Destroyed))
            {
                unit.Destroy();
                destroyed++;
            }

            record["enemiesDestroyed"] = destroyed;
            int restored = 0;
            foreach (KeyValuePair<UnitEntityData, int> raised in raisedHitPoints.Where(r => r.Key != null && !r.Key.Destroyed && !encounterUnits.Contains(r.Key)))
            {
                raised.Key.Descriptor.Stats.HitPoints.BaseValue = raised.Value;
                raised.Key.Descriptor.Damage = 0;
                restored++;
            }

            record["partyHitPointsRestored"] = restored;
            if (turnBasedBefore.HasValue)
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turnBasedBefore.Value;
                record["turnBasedRestoredTo"] = turnBasedBefore.Value;
            }

            return record;
        }
    }
}
