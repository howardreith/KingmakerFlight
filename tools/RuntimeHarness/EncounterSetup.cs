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
using Kingmaker.Visual.FogOfWar;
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
        private TutorialState? tutorialsBefore;
        private AttackLog attackLog;
        private AreaEffectEntityData hazardArea;

        /// <summary>
        /// Every RuleAttackWithWeapon that fires (any initiator). Every received event is recorded, with the weapon's kind,
        /// the engine's distance, the weapon's reach, the engine's sight test and each unit's height above the ground at
        /// that moment. Each read is isolated (<see cref="ObservationReads"/>): one that throws leaves its field null and
        /// marks the record incomplete (ObservationError), so an observer failure can never pass for "no attack" or for a
        /// legal one.
        /// </summary>
        private sealed class AttackLog : IGlobalRulebookHandler<RuleAttackWithWeapon>
        {
            public readonly List<JObject> Attacks = new List<JObject>();
            public readonly List<AttackRuleRecord> Records = new List<AttackRuleRecord>();

            /// <summary>Events received, counted before any read.</summary>
            public int Received { get; private set; }

            /// <summary>Optional: whether a rule comes from the command the scenario issued (recorded per rule).</summary>
            public Func<RuleAttackWithWeapon, bool> FromIssued;

            private readonly Dictionary<RuleAttackWithWeapon, float?> entryHeights = new Dictionary<RuleAttackWithWeapon, float?>();

            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
            {
                // The initiator's height above the ground as the rule begins, attached to this rule's outcome below.
                try
                {
                    UnitEntityData initiator = evt.Initiator;
                    float? ground = initiator != null ? NativeProbe.GroundBelow(initiator.Position) : null;
                    entryHeights[evt] = initiator != null && ground.HasValue ? initiator.Position.y - ground.Value : (float?)null;
                }
                catch (Exception)
                {
                    entryHeights[evt] = null;
                }
            }

            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                Received++;
                var reads = new ObservationReads();
                var record = new AttackRuleRecord { Frame = Time.frameCount };
                UnitEntityData initiator = reads.Read("initiator", () => evt.Initiator);
                UnitEntityData target = reads.Read("target", () => evt.Target);
                bool both = initiator != null && target != null;
                record.InitiatorId = reads.Read("initiatorId", () => initiator?.UniqueId);
                record.TargetId = reads.Read("targetId", () => target?.UniqueId);
                record.Ranged = reads.Read("ranged", () => evt.Weapon?.Blueprint.IsRanged);
                record.Hit = reads.Read("hit", () => evt.AttackRoll?.IsHit);
                record.MechanicsDistance = reads.Read("mechanicsDistance", () => both ? GeometryUtils.MechanicsDistance(initiator.Position, target.Position) : (float?)null);
                record.ReachRadius = reads.Read("reachRadius", () => ReachRadius(evt));
                record.SightClear = reads.Read("sightClear", () => both ? !LineOfSightGeometry.Instance.HasObstacle(initiator.EyePosition, target.Position) : (bool?)null);
                record.InitiatorY = reads.Read("initiatorY", () => initiator?.Position.y);
                record.TargetY = reads.Read("targetY", () => target?.Position.y);
                float? initiatorGround = reads.Read("initiatorGround", () => initiator != null ? NativeProbe.GroundBelow(initiator.Position) : null);
                float? targetGround = reads.Read("targetGround", () => target != null ? NativeProbe.GroundBelow(target.Position) : null);
                record.InitiatorAboveGround = record.InitiatorY - initiatorGround;
                record.TargetAboveGround = record.TargetY - targetGround;
                string weapon = reads.Read("weapon", () => evt.Weapon?.Blueprint.name);
                float? initiatorFlyHeight = reads.Read("initiatorFlyHeight", () => initiator?.FlyHeight);
                float? targetFlyHeight = reads.Read("targetFlyHeight", () => target?.FlyHeight);
                float? initiatorViewY = reads.Read("initiatorViewY", () => initiator?.View != null ? initiator.View.transform.position.y : (float?)null);
                float? targetViewY = reads.Read("targetViewY", () => target?.View != null ? target.View.transform.position.y : (float?)null);
                string initiatorName = reads.Read("initiatorName", () => initiator?.CharacterName);
                string targetName = reads.Read("targetName", () => target?.CharacterName);
                if (FromIssued != null) record.FromIssuedCommand = reads.Read("fromIssued", () => (bool?)FromIssued(evt));
                if (entryHeights.TryGetValue(evt, out float? atEntry)) { record.InitiatorAboveGroundAtEntry = atEntry; entryHeights.Remove(evt); }
                record.ObservationError = reads.Errors;
                Records.Add(record);
                Attacks.Add(new JObject
                {
                    ["initiator"] = initiatorName,
                    ["initiatorId"] = record.InitiatorId,
                    ["target"] = targetName,
                    ["targetId"] = record.TargetId,
                    ["weapon"] = weapon,
                    ["ranged"] = record.Ranged,
                    ["hit"] = record.Hit,
                    ["mechanicsDistance"] = record.MechanicsDistance,
                    ["reachRadius"] = record.ReachRadius,
                    ["sightClear"] = record.SightClear,
                    ["initiatorY"] = record.InitiatorY,
                    ["targetY"] = record.TargetY,
                    ["initiatorFlyHeight"] = initiatorFlyHeight,
                    ["targetFlyHeight"] = targetFlyHeight,
                    ["initiatorViewY"] = initiatorViewY,
                    ["targetViewY"] = targetViewY,
                    ["initiatorGround"] = initiatorGround,
                    ["targetGround"] = targetGround,
                    ["initiatorAboveGround"] = record.InitiatorAboveGround,
                    ["targetAboveGround"] = record.TargetAboveGround,
                    ["complete"] = record.Complete,
                    ["observationError"] = record.ObservationError,
                    ["frame"] = record.Frame,
                });
            }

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

        /// <summary>The product's refusal log entries ("attackerId|targetId|commandId|player|reason") as records.</summary>
        private static List<RefusalRecord> Refusals(IEnumerable<string> entries)
        {
            var list = new List<RefusalRecord>();
            foreach (string entry in entries ?? new string[0])
            {
                string[] parts = entry.Split(new[] { '|' }, 5);
                if (parts.Length < 5 || !int.TryParse(parts[2], out int id)) continue;
                list.Add(new RefusalRecord { AttackerId = parts[0], TargetId = parts[1], CommandId = id, PlayerIssued = parts[3] == "1", Reason = parts[4] });
            }

            return list;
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

        /// <summary>
        /// Switches the game's screen-edge camera scrolling off for the run (see the caller), recording what was found
        /// and where the desktop's pointer is; the setting goes back to the game's default (on) at cleanup, and the
        /// preferences are saved, so the test profile never keeps a run's value.
        /// </summary>
        private void NoScreenEdgeScrolling()
        {
            try
            {
                SettingsEntityBool edge = SettingsRoot.Instance.ScreenEdgeScrolling;
                var record = new JObject
                {
                    ["screenEdgeScrollingFound"] = edge.CurrentValue,
                    ["pointer"] = new JArray(UnityEngine.Input.mousePosition.x, UnityEngine.Input.mousePosition.y),
                    ["screen"] = UnityEngine.Screen.width + "x" + UnityEngine.Screen.height,
                };
                evidence.Event("camera-not-following-pointer", record);
                if (edge.CurrentValue) edge.CurrentValue = false;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreScreenEdgeScrolling", () =>
                {
                    SettingsRoot.Instance.ScreenEdgeScrolling.CurrentValue = true;
                    UnityEngine.PlayerPrefs.Save();
                }));
            }
            catch (Exception exception)
            {
                evidence.Event("camera-not-following-pointer", new JObject { ["error"] = exception.GetType().Name + ": " + exception.Message });
            }
        }

        /// <summary>
        /// Turns on the native turn-based setting and turns tutorials off, both captured first and restored at teardown.
        /// The game's first turn-based combat otherwise opens a full-screen tutorial, which holds the game in its escape-menu
        /// mode, and turn-based combat does not tick there (run 20261205T212512Z).
        /// </summary>
        private void EnableTurnBased()
        {
            SettingsEntityBool setting = SettingsRoot.Instance.EnableTurnBasedMode;
            if (!turnBasedBefore.HasValue) turnBasedBefore = setting.CurrentValue;
            if (!setting.CurrentValue) setting.CurrentValue = true;
            SettingsEntityDropdownEnumTutorial tutorials = SettingsRoot.Instance.TutorialMessages;
            if (tutorials != null)
            {
                if (!tutorialsBefore.HasValue) tutorialsBefore = tutorials.CurrentValue;
                if (tutorials.CurrentValue != TutorialState.Off) tutorials.CurrentValue = TutorialState.Off;
            }
        }

        /// <summary>
        /// Every offensive action the game counts (an attack roll on an enemy or a neutral, an ability effect tried on one):
        /// who on whom, when, and whether the actor was in combat. The game opens a surprise round for a party whose member
        /// made one out of combat in the last 6 s of game time (R48).
        /// </summary>
        private sealed class OffensiveActionLog : IUnitMakeOffensiveActionGlobalHandler
        {
            public readonly JArray Rows = new JArray();

            public void HandleUnitMakeOffensiveAction(UnitEntityData unit, UnitEntityData target)
            {
                if (Rows.Count >= 40) return;
                Rows.Add(new JObject
                {
                    ["gameTime"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 2),
                    ["frame"] = Time.frameCount,
                    ["unit"] = unit?.CharacterName,
                    ["target"] = target?.CharacterName,
                    ["targetFaction"] = target?.Descriptor.Faction?.name,
                    ["unitInCombat"] = unit?.IsInCombat,
                });
            }
        }

        /// <summary>
        /// R48: the game opens a surprise round for a party whose member made an offensive action out of combat in the last
        /// 6 s of game time, and when that member then has no offensive command its controller skips it and hands the round
        /// to a surprised unit, whose turn never comes. Before combat starts, the party's last such action is waited out (up
        /// to 10 s); nothing in the game is changed. The ages before and after are recorded.
        /// </summary>
        private static IEnumerator SurpriseActionsSettle(UnitEntityData partyUnit, JObject record)
        {
            // s17-h9 (20261225T133403Z, 133737Z): the game's test (CombatController's combat start) is the seconds part of the
            // age, (GameTime - LastSurpriseActionTime).Seconds < 6, not its total. The fixture's age at the fight's start was
            // 43260.4 s (721 min 0.4 s), seconds part 0, so the party was made Surprising with no recent action. Waited, over
            // the game's controllable characters as the game takes them, until that part is clear of the window (at most 12 s).
            JArray Ages() => new JArray(Game.Instance.Player.ControllableCharacters.Select(m => (object)Math.Round((Game.Instance.TimeController.GameTime - m.CombatState.LastSurpriseActionTime).TotalSeconds, 2)).ToArray());
            JArray Parts() => new JArray(Game.Instance.Player.ControllableCharacters.Select(m => (object)(Game.Instance.TimeController.GameTime - m.CombatState.LastSurpriseActionTime).Seconds).ToArray());
            bool Recent() => Game.Instance.Player.ControllableCharacters.Any(m =>
            {
                int part = (Game.Instance.TimeController.GameTime - m.CombatState.LastSurpriseActionTime).Seconds;
                return part < 7 || part > 57;
            });
            record["surpriseAgesBefore"] = Ages();
            record["surprisePartsBefore"] = Parts();
            // s17-h10 (20261225T150004Z, 150343Z): the parts were clear (7) when the fight was started, yet the flyer was
            // Surprising and acting: whether the fight had already begun during this wait is recorded.
            record["inCombatBeforeWait"] = Game.Instance.Player.IsInCombat;
            float waited = 0f;
            for (; waited < 12f && Recent(); waited += .25f)
                yield return Seconds(.25f);
            record["surpriseWait"] = Math.Round(waited, 2);
            record["surpriseAgesAfter"] = Ages();
            record["surprisePartsAfter"] = Parts();
            record["inCombatAfterWait"] = Game.Instance.Player.IsInCombat;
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

        /// <summary>
        /// Waits up to the timeout for turn-based combat to hand a turn to a unit, recording once a second what the
        /// controller's tick needs: default game mode, the party in combat, the game unpaused, no UI wait, a current turn.
        /// </summary>
        private static IEnumerator WaitForTurnBased(float timeout, JArray diagnostics, Action unpausing = null)
        {
            float next = 0f, holding = 0f;
            // R48: every change of a combatant's commands in the first 10 s, frame by frame (a surprise round's command that
            // ends before its turn).
            var commandsSeen = new Dictionary<string, string>();
            for (float waited = 0f; waited < timeout && !TurnBasedReady(); waited += Time.unscaledDeltaTime)
            {
                if (diagnostics != null && waited < 10f)
                    foreach (UnitEntityData u in Game.Instance.State.Units.Where(u => u != null && (u.IsInCombat || u.IsPlayerFaction)).Take(10))
                    {
                        string commands = string.Join(", ", u.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsStarted ? " started" : "")
                            + (c.IsFinished ? " finished " + c.Result : "") + (c.TargetUnit != null ? " at " + c.TargetUnit.CharacterName : "")).ToArray());
                        string key = u.UniqueId;
                        if (commandsSeen.TryGetValue(key, out string seen) && seen == commands) continue;
                        commandsSeen[key] = commands;
                        if (seen == null && commands.Length == 0) continue;
                        diagnostics.Add(new JObject { ["t"] = Math.Round(waited, 3), ["frame"] = Time.frameCount, ["unit"] = u.CharacterName, ["inCombat"] = u.IsInCombat, ["commands"] = commands });
                    }
                // A caller that tracks its pause changes records this one before it is made (Codex S28 R1-F9).
                if (Game.Instance.IsPaused) { unpausing?.Invoke(); Game.Instance.IsPaused = false; }
                // Pro review R22: the console interface's combat start window holds the first turn (WaitingForUI) until its
                // button closes it; held for 5 s, it is closed as its button closes it (its view model's Close).
                holding = Game.Instance.TurnBasedCombatController?.WaitingForUI.Value == true ? holding + Time.unscaledDeltaTime : 0f;
                if (holding > 5f)
                {
                    holding = 0f;
                    foreach (var view in UnityEngine.Object.FindObjectsOfType<Kingmaker.UI._ConsoleUI.CombatStartScreen.CombatStartWindowView>())
                    {
                        var model = view.GetType().GetProperty("ViewModel", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(view, null)
                            as Kingmaker.UI._ConsoleUI.CombatStartScreen.CombatStartWindowVM;
                        model?.Close();
                        diagnostics?.Add(new JObject { ["t"] = Math.Round(waited, 1), ["closedStartWindow"] = model != null });
                    }
                }
                if (waited >= next)
                {
                    next += 1f;
                    CombatController controller = Game.Instance.TurnBasedCombatController;
                    diagnostics?.Add(new JObject
                    {
                        ["t"] = Math.Round(waited, 1),
                        ["mode"] = Game.Instance.CurrentMode.ToString(),
                        ["inCombat"] = Game.Instance.Player.IsInCombat,
                        ["paused"] = Game.Instance.IsPaused,
                        ["turnBasedCombat"] = CombatController.IsInTurnBasedCombat(),
                        ["waitingForUI"] = controller?.WaitingForUI.Value,
                        ["waitingForUICount"] = controller?.WaitingForUI.GuardCount,
                        ["currentTurnUnit"] = controller?.CurrentTurn?.Unit?.CharacterName,
                        ["currentTurnStatus"] = controller?.CurrentTurn?.Status.ToString(),
                        ["round"] = controller?.RoundNumber,
                        // Continuation 2 (Pro review R48): the controller's own simple fields, and each unit in combat with its
                        // commands, whether its agent is moving and Flight's height (a first round that never begins).
                        ["controller"] = ControllerFields(controller),
                        ["next"] = NextUnitName(controller),
                        ["order"] = TurnOrder(controller),
                        ["units"] = new JArray(Game.Instance.State.Units.Where(u => u != null && u.IsInCombat).Take(8).Select(u => new JObject
                        {
                            ["name"] = u.CharacterName,
                            ["commands"] = new JArray(u.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsStarted ? " started" : "") + (c.IsFinished ? " finished" : "")).Cast<object>().ToArray()),
                            ["moving"] = u.View?.AgentASP?.IsReallyMoving,
                            ["canAct"] = u.Descriptor.State.CanAct,
                            ["height"] = u.FlyHeight,
                        }).Cast<object>().ToArray()),
                    });
                }

                yield return null;
            }
        }

        // The unit the turn-based controller chose to act next (its private m_NextUnit), by name.
        private static string NextUnitName(CombatController controller)
        {
            if (controller == null) return null;
            var field = typeof(CombatController).GetField("m_NextUnit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (field?.GetValue(controller) as UnitEntityData)?.CharacterName;
        }

        // The controller's turn order as it judges it: each unit's surprise flags, its time to its next turn, whether it is
        // the party's enemy and visible to the player (the tests its next-unit choice skips on).
        private static JArray TurnOrder(CombatController controller)
        {
            var rows = new JArray();
            if (controller == null) return rows;
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var units = typeof(CombatController).GetField("m_Units", flags)?.GetValue(controller) as System.Collections.IEnumerable;
            if (units == null) return rows;
            var acting = typeof(CombatController.TBUnitInfo).GetField("ActingInSurpriseRound", flags);
            foreach (CombatController.TBUnitInfo info in units)
            {
                UnitEntityData u = info?.Unit;
                if (u == null) continue;
                rows.Add(new JObject
                {
                    ["name"] = u.CharacterName,
                    ["surprising"] = info.Surprising,
                    ["surprised"] = info.Surprised,
                    ["acting"] = acting?.GetValue(info) as bool?,
                    ["offensive"] = u.HasOffensiveCommand(),
                    ["toNextTurn"] = Math.Round(u.GetTimeToNextTurn(), 2),
                    ["initiative"] = Math.Round(u.CombatState.Cooldown.Initiative, 2),
                    ["enemy"] = Game.Instance.Player.Group.IsEnemy(u),
                    ["visible"] = u.IsVisibleForPlayer,
                    ["party"] = u.IsPlayerFaction,
                    ["faction"] = u.Descriptor.Faction?.name,
                });
            }
            return rows;
        }

        // The turn-based controller's fields of simple types, by name (diagnostics).
        private static JObject ControllerFields(CombatController controller)
        {
            var fields = new JObject();
            if (controller == null) return fields;
            foreach (var f in controller.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                Type t = f.FieldType;
                if (!(t.IsPrimitive || t.IsEnum || t == typeof(string))) continue;
                try { fields[f.Name] = f.GetValue(controller)?.ToString(); } catch (Exception) { }
            }
            return fields;
        }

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
        /// One attack command issued by the harness and observed to its end. The record keeps the attack rules and the
        /// product's refusals seen while it ran, and the attacker's horizontal displacement sampled every frame.
        /// </summary>
        private IEnumerator Attack(UnitEntityData attacker, UnitEntityData target, bool expectRanged, string label, JObject into, Action<AttackAttempt> observed, UnitEntityData flyer, float flyerAltitude)
        {
            int ruleIndex = attackLog.Records.Count;
            int refusalCount = product.AttackRefusalLog.Length;
            Vector3 start = attacker.Position;
            var command = new UnitAttack(target);
            int commandId = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);
            attacker.Commands.Run(command);
            float waited = 0f, maxMove = 0f;
            while (!command.IsFinished && waited < 10f)
            {
                maxMove = Math.Max(maxMove, HorizontalDistance(start, attacker.Position));
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            for (int frame = 0; frame < 30; frame++) // projectiles and the rule's follow-up resolve
            {
                maxMove = Math.Max(maxMove, HorizontalDistance(start, attacker.Position));
                yield return null;
            }

            string[] log = product.AttackRefusalLog;
            var attempt = new AttackAttempt
            {
                AttackerId = attacker.UniqueId,
                TargetId = target.UniqueId,
                CommandId = commandId,
                ExpectRanged = expectRanged,
                FlyerId = flyer?.UniqueId,
                FlyerAltitude = flyerAltitude,
                Finished = command.IsFinished,
                Result = command.Result.ToString(),
                Rules = attackLog.Records.Skip(ruleIndex).ToList(),
                Refusals = Refusals(log.Skip(Math.Min(refusalCount, log.Length))),
                MaxHorizontalDisplacement = maxMove,
            };
            into[label] = new JObject
            {
                ["attacker"] = attacker.CharacterName,
                ["attackerId"] = attempt.AttackerId,
                ["target"] = target.CharacterName,
                ["targetId"] = attempt.TargetId,
                ["commandId"] = commandId,
                ["expectRanged"] = expectRanged,
                ["flyerId"] = attempt.FlyerId,
                ["intendedFlyerAltitude"] = flyerAltitude,
                ["eventsReceived"] = attackLog.Received,
                ["attackerFlyHeight"] = attacker.FlyHeight,
                ["targetFlyHeight"] = target.FlyHeight,
                ["heightDifference"] = target.Position.y - attacker.Position.y,
                ["approachRadius"] = command.ApproachRadius,
                ["finished"] = attempt.Finished,
                ["result"] = attempt.Result,
                ["rules"] = new JArray(attackLog.Attacks.Skip(ruleIndex)),
                ["refusals"] = new JArray(attempt.Refusals.Select(r => new JObject { ["attackerId"] = r.AttackerId, ["targetId"] = r.TargetId, ["commandId"] = r.CommandId, ["player"] = r.PlayerIssued, ["reason"] = r.Reason })),
                ["maxHorizontalDisplacement"] = maxMove,
                ["waitedSeconds"] = waited,
                ["playerMessage"] = product.PlayerMessage,
            };
            observed?.Invoke(attempt);
            Heal(encounterUnits.Concat(Game.Instance.Player.Party));
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// <summary>Teardown: destroys the spawned enemies, restores the party's hit points and the turn-based setting.</summary>
        private JObject RemoveEncounter()
        {
            var record = new JObject();
            if (saveLog != null) EventBus.Unsubscribe(saveLog);
            if (attackLog != null)
            {
                EventBus.Unsubscribe(attackLog);
                record["attackRulesRecorded"] = attackLog.Attacks.Count;
                record["attackEventsReceived"] = attackLog.Received;
                record["attackRecordsIncomplete"] = attackLog.Records.Count(r => !r.Complete);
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
            if (tutorialsBefore.HasValue && SettingsRoot.Instance.TutorialMessages != null)
            {
                SettingsRoot.Instance.TutorialMessages.CurrentValue = tutorialsBefore.Value;
                record["tutorialsRestoredTo"] = tutorialsBefore.Value.ToString();
            }

            if (turnBasedBefore.HasValue)
            {
                // The test profile's baseline is the setting off, whatever this run found. A run whose restore did not
                // reach the game's stored preferences left it on (after 20261210T175218Z), every later run then found it on
                // and faithfully put it back on, and with it on a scenario whose enemies may engage before it switches the
                // tutorials off met the game's turn-based tutorial window (s02-movement, from 20261210T194323Z).
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                record["turnBasedFoundAtStart"] = turnBasedBefore.Value;
                record["turnBasedRestoredTo"] = false;
                try { UnityEngine.PlayerPrefs.Save(); record["preferencesSaved"] = true; }
                catch (Exception exception) { record["preferencesSaved"] = exception.GetType().Name; }
            }

            return record;
        }
    }
}
