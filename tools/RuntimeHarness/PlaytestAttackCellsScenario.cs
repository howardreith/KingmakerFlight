using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation 2 (Pro review R25, owner item 4), `s16-attack-cells-open`: the rest of S16-11 and S16-12 in one
    /// turn-based fight outdoors, a Wings flyer at 0.5 m with Acid Splash and the pilot and destination controls on, one cell
    /// per flyer turn: an explicit cast through the game's ability targeting, a Stop during the approach, an enemy that moves
    /// away during it, no movement left, the flyer's own weapon, the target's death during the approach, and a grounded caster.
    /// Line of sight needs a fixture with an obstacle between flyer and enemy (the tavern doorway cell is the nearest).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // Codex round 4 (R2-F6): `s16-attack-step-open` runs the setup and the five-foot step alone (the walker's, then the
        // flyer's), so the step's remaining attempt never repeats the exhausted cells (moving, spent, weapon).
        private bool cellsStepOnly;

        private IEnumerator PlaytestAttackCells(UnitEntityData a, UnitEntityData b, bool stepOnly = false)
        {
            cellsStepOnly = stepOnly;
            var record = new JObject { ["input"] = "the game's unit click and ability targeting on an enemy" };
            stages.Add(new JObject { ["label"] = "attack-cells", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            var counter = new CastCounter { Caster = a };
            var swings = new AttackCounter { Attacker = a };
            EventBus.Subscribe(counter);
            EventBus.Subscribe(swings);
            // The game's automatic end of a turn off (a turn with no movement left would end before its next action).
            var autoEnd = SettingsRoot.Instance.AutoEndTurn;
            bool autoEndBefore = autoEnd.CurrentValue;
            autoEnd.CurrentValue = false;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("auto end turn", () => autoEnd.CurrentValue = autoEndBefore));
            // The die fixed at 20 (a pilot roll at a turn's end never grounds the flyer between cells).
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("attack cells", () =>
            {
                EventBus.Unsubscribe(counter);
                EventBus.Unsubscribe(swings);
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                try { a.AutoUseAbility = null; Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { }
            }));
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("attack cells setup: the flight source", false, record); yield break; }
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            product.SetPilot(true);
            product.SetDestinationControls(true);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 8f);
            UnitEntityData second = SpawnEnemy(MeleeEnemyName, home + right * 9f + forward * 2f);
            if (enemy == null || second == null) { Check("attack cells setup: native opponents", false, record); yield break; }
            foreach (var foe in new[] { enemy, second })
            {
                foe.IsBrainActive = false;
                RaiseHitPoints(foe);
                StartCombat(foe, a);
            }
            RaiseHitPoints(a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            Select(a);
            yield return Seconds(.5f);
            bool ready = TurnBasedReady() && turn?.Unit == a && ReachedStep(a, .5f) && fact != null;
            Check("attack cells setup: an airborne flyer with Acid Splash on its own turn, two enemies in the fight", ready, record);
            if (!ready) yield break;
            float range = fact.Data.GetApproachDistance(enemy);
            record["approachRadius"] = range;
            // Beyond the range by 3 m: an approach a 20 ft move affords, leaving the standard action for the cast.
            float far = range + 3f;

            // The enemy put out of range on the flyer's turn (test setup): `metres` away in the first direction (from `right`)
            // where the navmesh reaches that far, else the farthest found.
            Vector3 Away(float metres)
            {
                Vector3 best = GroundOf(a);
                for (int k = 0; k < 16; k++)
                {
                    Vector3 p = GroundOf(a) + Quaternion.Euler(0f, k * 22.5f, 0f) * right * metres;
                    if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) p = floor.point;
                    Vector3 node = ObstacleAnalyzer.GetNearestNode(p).clampedPosition;
                    // Open sky along the way (nothing overhead within 6 m), so the approach meets no low passage.
                    bool sky = true;
                    for (float f = .1f; f <= 1f && sky; f += .15f)
                        sky = !Physics.Raycast(Vector3.Lerp(GroundOf(a), node, f) + Vector3.up * .3f, Vector3.up, 6f, NativeProbe.GroundMask);
                    if (!sky) continue;
                    if ((node - p).To2D().magnitude < .5f) return node;
                    if ((node - GroundOf(a)).To2D().magnitude > (best - GroundOf(a)).To2D().magnitude) best = node;
                }
                return best;
            }
            bool UnitClick(UnitEntityData target) =>
                Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(target.View.gameObject, target.Position, 0, false, false);

            if (cellsStepOnly) record["stepOnly"] = "the five-foot step alone: no other cell runs";
            if (!cellsStepOnly)
            {
            // 1 · An explicit cast through the game's own ability targeting on an out-of-range enemy: approach, one cast.
            var explicitCast = new JObject { ["case"] = "explicit cast" };
            record["explicit"] = explicitCast;
            enemy.Position = Away(far);
            yield return Seconds(.5f);
            yield return AttackCell(a, enemy, turn, counter, swings, explicitCast, () =>
            {
                Game.Instance.SelectedAbilityHandler.SetAbility(fact.Data);
                return Game.Instance.SelectedAbilityHandler.OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            });
            Check("attack explicit: Acid Splash chosen and cast on an out-of-range enemy approaches at the flyer's height to legal range and casts once",
                (int)explicitCast["casts"] == 1 && (float)explicitCast["moved"] > 1f && (float)explicitCast["finalDistance"] <= range + .25f
                && Math.Abs(((float?)explicitCast["height"] ?? -1f) - .5f) < .02f, explicitCast);

            // 2 · Stop during the approach: it ends where it is, nothing cast, the flyer still aloft.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var stop = new JObject { ["case"] = "Stop during the approach" };
            record["stop"] = stop;
            if (turn?.Unit == a)
            {
                enemy.Position = Away(far);
                yield return Seconds(.5f);
                yield return AttackCell(a, enemy, turn, counter, swings, stop, () => UnitClick(enemy), .3f, () => Game.Instance.UI.SelectionManager.Stop());
            }
            Check("attack stop: Stop during an approach to cast ends it where it is: nothing cast, nothing more moved, the flyer aloft",
                turn?.Unit == a && (int?)stop["casts"] == 0 && (float?)stop["midwayAt"] > .2f && ((float?)stop["moved"] ?? 99f) < (float)stop["startDistance"] - range - .3f
                && (bool?)stop["commandsEmpty"] == true && ((float?)stop["afterStop"] ?? 1f) < .3f && Math.Abs(((float?)stop["height"] ?? -1f) - .5f) < .02f, stop);

            // 3 · The enemy moves 1 m farther away during the approach: followed to legal range and cast, or stopped with a reason.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var moving = new JObject { ["case"] = "moving enemy" };
            record["moving"] = moving;
            if (turn?.Unit == a)
            {
                enemy.Position = Away(far);
                yield return Seconds(.5f);
                yield return AttackCell(a, enemy, turn, counter, swings, moving, () => UnitClick(enemy), .3f, () => MoveAway(a, enemy),
                    () => PlayerUnitClick(enemy, moving));
            }
            string movingMessage = (string)moving["message"] ?? "";
            CheckWhen(turn?.Unit == a && (bool?)moving["targetUnderPointer"] == true, "the flyer's own turn and the enemy under the game's pointer for a player's click",
                "attack moving: an enemy that moves away during the approach is followed to legal range and cast at, or the approach stops with a reason",
                () => (float?)moving["midwayAt"] > .2f && (((int?)moving["casts"] == 1 && (float)moving["finalDistance"] <= range + .25f)
                    || ((int?)moving["casts"] == 0 && movingMessage.Length > 0 && movingMessage != (string)moving["messageBefore"])), moving);

            // 4 · No movement left: an out-of-range click moves nothing and says why; the enemy brought into range is cast at.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var spent = new JObject { ["case"] = "no movement left" };
            record["spent"] = spent;
            if (turn?.Unit == a)
            {
                // R2-F6: the turn's movement spent through play (a move order beyond the turn's reach, walked or flown until the
                // movement runs out), not written into the move-action cooldown.
                yield return SpendThroughPlay(a, turn, right, spent);
                // R2a: the enemy out of range where the game's pointer sees its body (r2a's single placement was hidden by the
                // terrain from the camera).
                yield return PlaceSeen(a, enemy, Away(far) - GroundOf(a), range + 1f, spent);
                spent["remaining"] = turn.GetRemainingTime();
                yield return Seconds(.5f);
                yield return AttackCell(a, enemy, turn, counter, swings, spent, () => UnitClick(enemy), playerClick: () => PlayerUnitClick(enemy, spent));
                if ((int?)spent["casts"] == 0 && ReferenceEquals(turn, CurrentTurn))
                {
                    var next = new JObject();
                    spent["next"] = next;
                    enemy.Position = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + right * Math.Max(1f, range - 1f)).clampedPosition;
                    yield return Seconds(.5f);
                    yield return AttackCell(a, enemy, turn, counter, swings, next, () => UnitClick(enemy));
                }
            }
            string spentMessage = (string)spent["message"] ?? "";
            CheckWhen(turn?.Unit == a && (bool?)spent["targetUnderPointer"] == true && (float?)spent["remaining"] < .05f, "the flyer's own turn, its movement spent through play, and the enemy under the game's pointer",
                "attack spent: with no movement left an out-of-range enemy click moves nothing and says why; an enemy in range is then cast at once",
                () => (int?)spent["casts"] == 0 && ((float?)spent["moved"] ?? 1f) < .1f && spentMessage.Length > 0
                && spentMessage != (string)spent["messageBefore"] && (int?)spent["next"]?["casts"] == 1, spent);

            // 5 · The flyer's own weapon (no default ability): approach to reach and one attack, aloft.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var weapon = new JObject { ["case"] = "manual weapon" };
            record["weapon"] = weapon;
            if (turn?.Unit == a)
            {
                a.AutoUseAbility = null;
                enemy.Position = Away(6f);
                yield return Seconds(.5f);
                weapon["weapon"] = a.Body?.PrimaryHand?.MaybeWeapon?.Blueprint?.name;
                yield return AttackCell(a, enemy, turn, counter, swings, weapon, () => UnitClick(enemy));
                a.AutoUseAbility = fact.Data;
            }
            Check("attack weapon: with no default ability an out-of-range enemy click approaches at the flyer's height and attacks once",
                turn?.Unit == a && (int?)weapon["attacks"] == 1 && (float)weapon["moved"] > 1f && Math.Abs(((float?)weapon["height"] ?? -1f) - .5f) < .02f, weapon);

            // 6 · The target dies during the approach: it ends, nothing cast, the flyer aloft (the second enemy keeps the fight).
            yield return CellsNextTurn(a, turn, t => turn = t);
            var death = new JObject { ["case"] = "target's death" };
            record["death"] = death;
            if (turn?.Unit == a)
            {
                enemy.Position = Away(far);
                yield return Seconds(.5f);
                yield return AttackCell(a, enemy, turn, counter, swings, death, () => UnitClick(enemy), .3f,
                    () => enemy.Descriptor.Damage = enemy.Descriptor.Stats.HitPoints.ModifiedValue + 100);
                death["enemyDead"] = enemy.Descriptor.State.IsDead;
                death["turnGoesOn"] = ReferenceEquals(turn, CurrentTurn);
            }
            Check("attack death: the target dying during the approach ends it: nothing cast, the flyer aloft, the turn goes on",
                turn?.Unit == a && (bool?)death["enemyDead"] == true && (int?)death["casts"] == 0 && (bool?)death["commandsEmpty"] == true
                && Math.Abs(((float?)death["height"] ?? -1f) - .5f) < .02f && (bool?)death["turnGoesOn"] == true && Game.Instance.Player.IsInCombat, death);

            // 7 · A grounded caster: the flyer lands; an out-of-range click is the game's own approach and one cast.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var grounded = new JObject { ["case"] = "grounded caster" };
            record["grounded"] = grounded;
            if (turn?.Unit == a)
            {
                grounded["land"] = Outcome(a, "land")?.Text;
                for (float w = 0f; w < 12f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
                grounded["landed"] = !product.OwnedAltitude(a).HasValue;
                yield return CellsNextTurn(a, turn, t => turn = t);
                if (turn?.Unit == a)
                {
                    second.Position = Away(far);
                    yield return Seconds(.5f);
                    // A grounded caster's approach is the game's own: in turn-based combat it follows the path the path display
                    // last drew, which a player's pointer over the enemy draws and the harness's does not. Cleared first, as the
                    // pointer moving onto the enemy would replace it (test setup; the airborne cells need no help: Flight
                    // clears it itself).
                    Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
                    yield return AttackCell(a, second, turn, counter, swings, grounded, () => UnitClick(second));
                }
            }
            Check("attack grounded: a grounded caster's out-of-range enemy click is the game's own approach and one cast",
                turn?.Unit == a && !product.OwnedAltitude(a).HasValue && (int?)grounded["casts"] == 1 && (float)grounded["moved"] > 1f, grounded);

            // S17 · the 'spent' cell on the ground, for comparison: what the game itself does with a walker's out-of-range
            // enemy click when no movement is left (the airborne cell moved about 2.3 m on the candidate and on 0.1.5). A
            // measurement for the Sprint 17 diagnosis, not a verdict.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var spentGround = new JObject { ["case"] = "no movement left, grounded" };
            record["spentGround"] = spentGround;
            if (turn?.Unit == a && !product.OwnedAltitude(a).HasValue)
            {
                second.Position = Away(far);
                a.CombatState.Cooldown.MoveAction += turn.GetRemainingTime();
                spentGround["remaining"] = turn.GetRemainingTime();
                yield return Seconds(.5f);
                Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
                yield return AttackCell(a, second, turn, counter, swings, spentGround, () => UnitClick(second));
            }
            }
            else
            {
                // The step alone: the caster lands for the walker's step (Flight disabled on the ground), on a turn of its own.
                yield return CellsNextTurn(a, turn, t => turn = t);
                if (turn?.Unit == a)
                {
                    record["stepLand"] = Outcome(a, "land")?.Text;
                    for (float w = 0f; w < 12f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
                }
            }
            // R2-F6: the game's own behaviour for the two failing cases, the walker with Flight disabled and a player's click
            // through the game's own pointer (rule 7): the enemy moving away during the approach, and no movement left after a
            // walk that used it up. Recorded as controls for the attribution of 'attack moving' and 'attack spent'.
            var controls = new JObject();
            record["walkerControls"] = controls;
            yield return CellsNextTurn(a, turn, t => turn = t);
            if (turn?.Unit == a && !product.OwnedAltitude(a).HasValue)
            {
                activationChange.Record(product.Active, false);
                product.SetEnabled(false);
                yield return Seconds(1f);
                if (!cellsStepOnly)
                {
                var walkerMoving = new JObject { ["case"] = "moving enemy, walker, Flight disabled" };
                controls["moving"] = walkerMoving;
                second.Position = Away(far);
                yield return Seconds(.5f);
                Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
                yield return AttackCell(a, second, turn, counter, swings, walkerMoving, () => UnitClick(second), .3f, () => MoveAway(a, second),
                    () => PlayerUnitClick(second, walkerMoving));
                yield return CellsNextTurn(a, turn, t => turn = t);
                var walkerSpent = new JObject { ["case"] = "no movement left after a walk, walker, Flight disabled" };
                controls["spent"] = walkerSpent;
                if (turn?.Unit == a)
                {
                    yield return SpendThroughPlay(a, turn, right, walkerSpent);
                    yield return PlaceSeen(a, second, Away(far) - GroundOf(a), range + 1f, walkerSpent);
                    walkerSpent["remaining"] = turn.GetRemainingTime();
                    yield return Seconds(.5f);
                    Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
                    yield return AttackCell(a, second, turn, counter, swings, walkerSpent, () => UnitClick(second), playerClick: () => PlayerUnitClick(second, walkerSpent));
                }
                }
                // R2-F6: the five-foot step, the walker's (the game's own step, then a player's click on an enemy in range).
                yield return CellsNextTurn(a, turn, t => turn = t);
                var walkerStep = new JObject { ["case"] = "five-foot step, walker, Flight disabled" };
                controls["fiveFootStep"] = walkerStep;
                if (turn?.Unit == a) yield return FiveFootStepThenAttack(a, second, turn, counter, swings, walkerStep, right, range);
                product.SetEnabled(activationChange.Before);
                if (product.Active == activationChange.Before) activationChange.Settled();
                yield return Seconds(1f);
            }
            else controls["notShown"] = "the caster's own turn on the ground";
            // R2-F6: the five-foot step, the flyer's: aloft from the turn before (a takeoff spends movement, which takes the
            // step away), the game's own step, then a player's click on an enemy in range; judged against the walker's.
            var step = new JObject { ["case"] = "five-foot step, flyer at 0.5 m" };
            record["fiveFootStep"] = step;
            yield return CellsNextTurn(a, turn, t => turn = t);
            if (turn?.Unit == a)
            {
                step["takeoff"] = Outcome(a, "ascend")?.Text;
                yield return Seconds(2f);
                yield return CellsNextTurn(a, turn, t => turn = t);
            }
            step["airborneAtTurn"] = turn?.Unit == a && product.OwnedAltitude(a).HasValue;
            if ((bool)step["airborneAtTurn"]) yield return FiveFootStepThenAttack(a, second, turn, counter, swings, step, right, range);
            JObject walkerStepRow = controls["fiveFootStep"] as JObject;
            // Codex round 3 (R2-F6): the walker with Flight disabled and the flyer aloft with Flight active, the game's step taken by
            // each, the enemy under the pointer and in reach each time; then one intended cast each and no approach (0 = 0 is not
            // a match).
            bool stepShown = walkerStepRow != null && QualifyRules.StepShown((bool?)walkerStepRow["flightActive"] ?? true, (bool?)walkerStepRow["stepTaken"] == true,
                (bool?)walkerStepRow["targetUnderPointer"] == true, (bool?)walkerStepRow["inReach"] == true, (bool?)step["flightActive"] == true,
                (bool?)step["airborneAtTurn"] == true, (bool?)step["stepTaken"] == true, (bool?)step["targetUnderPointer"] == true, (bool?)step["inReach"] == true);
            CheckWhen(stepShown,
                "the game's five-foot step taken by the flyer aloft (Flight active) and by the walker with Flight disabled, and the enemy in reach under the game's pointer each time",
                "attack five-foot step: after the game's five-foot step a player's click on an enemy in range casts as the walker's does, with no approach",
                () => QualifyRules.StepCastsAsTheWalker((int?)walkerStepRow["intendedCasts"] ?? 0, (int?)step["intendedCasts"] ?? 0,
                    (float?)walkerStepRow["moved"] ?? 9f, (float?)step["moved"] ?? 9f), step);
            evidence.WriteJson("attack-cells", record);
        }
        // R2a: the enemy `offset` from the caster turned through up to four bearings, kept at the first where the game's pointer
        // sees its body and it is at least `beyond` away (each bearing recorded).
        private IEnumerator PlaceSeen(UnitEntityData a, UnitEntityData enemy, Vector3 offset, float beyond, JObject row)
        {
            var bearings = new JArray();
            row["bearings"] = bearings;
            for (int k = 0; k < 4; k++)
            {
                enemy.Position = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + Quaternion.Euler(0f, k * 90f, 0f) * offset).clampedPosition;
                Focus(enemy);
                yield return Seconds(.5f);
                bool seen = UnitUnderPointer(enemy, out Vector2 _, null);
                float off = (enemy.Position - a.Position).To2D().magnitude;
                bearings.Add(new JArray(k * 90, off, seen));
                if (seen && off >= beyond) yield break;
            }
        }

        // R2-F6: the game's five-foot step (step mode on, as the step toggle sets it; the ground handler's click 1.4 m away with
        // the path display primed from that point, as DestinationScenario does: the harness pointer does not move the hardware
        // pointer), then a player's click on an enemy in range.
        private IEnumerator FiveFootStepThenAttack(UnitEntityData a, UnitEntityData enemy, TurnController turn, CastCounter counter, AttackCounter swings,
            JObject row, Vector3 right, float range)
        {
            row["flightActive"] = product.Active;
            row["stepAvailable"] = turn.HasFiveFootStep();
            float stepBefore = turn.MetersMovedByFiveFootStep;
            Vector3 origin = GroundOf(a), stepPoint = origin;
            bool found = false;
            for (int k = 0; k < 8 && !found; k++)
            {
                Vector3 candidate = ObstacleAnalyzer.GetNearestNode(origin + Quaternion.Euler(0f, k * 45f, 0f) * right * 1.4f).clampedPosition;
                float d = (candidate - origin).To2D().magnitude;
                if (d >= .8f && d <= TurnController.MetersOfFiveFootStep) { stepPoint = candidate; found = true; }
            }
            row["stepPointFound"] = found;
            bool previous = turn.ModifyMovementLimitValue;
            Vector3 from = a.Position;
            try
            {
                turn.ModifyMovementLimit(true);
                row["stepMode"] = turn.EnabledFiveFootStep;
                yield return Frames(4);
                if (found && turn.EnabledFiveFootStep)
                {
                    turn.ActionsStates.ApproachRadius = 0f;
                    turn.ActionsStates.ApproachPoint = stepPoint;
                    Kingmaker.TurnBasedMode.PathVisualizer.Instance.CalculatePathForCommand(turn.ActionsStates, true, true);
                    var predicted = Kingmaker.TurnBasedMode.PathVisualizer.Instance.CurrentPathForUnit(a.View);
                    row["predictedError"] = predicted?.vectorPath != null && predicted.vectorPath.Count > 0 ? (predicted.vectorPath.Last() - stepPoint).To2D().magnitude : -1f;
                    row["stepClick"] = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, stepPoint, 0, false, false);
                }
                yield return Seconds(2f);
            }
            finally { turn.ModifyMovementLimit(previous); }
            row["stepTravel"] = (a.Position - from).To2D().magnitude;
            row["stepMetres"] = turn.MetersMovedByFiveFootStep - stepBefore;
            row["stepTaken"] = turn.MetersMovedByFiveFootStep - stepBefore > .5f;
            row["heightAfterStep"] = product.OwnedAltitude(a);
            yield return PlaceSeen(a, enemy, right * Math.Max(1f, range - 1.5f), 0f, row);
            row["enemyDistance"] = (enemy.Position - a.Position).To2D().magnitude;
            yield return Seconds(.5f);
            Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
            yield return AttackCell(a, enemy, turn, counter, swings, row,
                () => Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false),
                playerClick: () => PlayerUnitClick(enemy, row));
        }

        // The enemy moved 1 m farther from the caster (the moving-enemy case).
        private static void MoveAway(UnitEntityData a, UnitEntityData enemy)
        {
            Vector3 farther = enemy.Position - a.Position;
            farther.y = 0f;
            enemy.Position = ObstacleAnalyzer.GetNearestNode(enemy.Position + farther.normalized * 1f).clampedPosition;
        }

        // R2-F6: a player's click on a unit through the game's own pointer, at a point where its hit test finds that unit.
        private IEnumerator PlayerUnitClick(UnitEntityData target, JObject row)
        {
            var tries = new JArray();
            row["pointerTries"] = tries;
            if (!UnitUnderPointer(target, out Vector2 at, tries))
            {
                Focus(target);
                yield return Seconds(.4f);
            }
            bool under = UnitUnderPointer(target, out at, tries);
            row["targetUnderPointer"] = under;
            if (!under) yield break;
            yield return PlayerClickAt(at, .4f, row);
        }

        // R2-F6: the turn's movement spent through play: a move order to a point beyond the turn's reach (the game's ground
        // click), watched until the character stops; the movement left before and after is recorded.
        private IEnumerator SpendThroughPlay(UnitEntityData a, TurnController turn, Vector3 right, JObject row)
        {
            row["remainingBeforeWalk"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
            Vector3 start = a.Position;
            // R2a: up to four bearings, until the movement is spent (r2a's single order was refused for clearance and moved nothing).
            var orders = new JArray();
            row["spendOrders"] = orders;
            // r2b (20261226T074001Z, 082036Z): Flight refuses a flyer's order beyond its reach ("not enough movement left"), so
            // a flyer is sent just short of its reach (0.08 m short), shortened by a tenth after each such refusal.
            bool flying = product.Active && product.OwnedAltitude(a).HasValue;
            row["spendFlying"] = flying;
            float shorten = 1f;
            for (int k = 0; k < 6 && turn.GetRemainingTime() * a.CurrentSpeedMps > .05f && ReferenceEquals(turn, CurrentTurn); k++)
            {
                float reach = flying ? Math.Max(.5f, turn.GetRemainingTime() * a.CurrentSpeedMps * shorten - .08f) : 30f;
                Vector3 beyond = GroundOf(a) - Quaternion.Euler(0f, k * 90f, 0f) * right * reach;
                if (Physics.Raycast(beyond + Vector3.up * 5f, Vector3.down, out RaycastHit floor, 12f, NativeProbe.GroundMask)) beyond = floor.point;
                beyond = ObstacleAnalyzer.GetNearestNode(beyond).clampedPosition;
                Vector3 from = a.Position;
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, beyond, 0, false, false);
                yield return Seconds(.5f);
                for (float w = 0f; w < 15f && ReferenceEquals(turn, CurrentTurn) && (a.View?.AgentASP?.IsReallyMoving == true || product.AimLegCount > 0); w += .1f)
                    yield return Seconds(.1f);
                yield return Seconds(.5f);
                orders.Add(new JArray(k * 90, (a.Position - from).To2D().magnitude, product.PlayerMessage, reach));
                if ((product.PlayerMessage ?? "").Contains("not enough movement")) shorten *= .9f;
            }
            row["walked"] = (a.Position - start).To2D().magnitude;
            row["remainingAfterWalk"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
        }

        private IEnumerator CellsNextTurn(UnitEntityData a, TurnController turn, Action<TurnController> found)
        {
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            Select(a);
            yield return Seconds(.5f);
            found(next);
        }

        // One click on an enemy and what follows on the flyer's turn, with `midway` done once the flyer has moved 0.2 m and
        // `midwayAfter` real seconds have passed.
        private IEnumerator AttackCell(UnitEntityData a, UnitEntityData enemy, TurnController turn, CastCounter counter, AttackCounter swings, JObject row,
            Func<bool> click, float midwayAfter = -1f, Action midway = null, Func<IEnumerator> playerClick = null)
        {
            // Codex round 3 (R2-F6): the intended cast is the default ability at this enemy, counted apart from any other cast.
            counter.Spell = a.AutoUseAbility?.Blueprint;
            counter.Target = enemy;
            int casts = counter.Casts, attacks = swings.Attacks, intended = counter.Intended;
            row["flightActive"] = product.Active;
            row["intendedSpell"] = counter.Spell?.name;
            Vector3 start = a.Position;
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime();
            row["messageBefore"] = product.PlayerMessage;
            row["startDistance"] = a.DistanceTo(enemy);
            row["approachRadius"] = a.AutoUseAbility?.GetApproachDistance(enemy);
            row["inReach"] = row["approachRadius"].Type != JTokenType.Null && (float)row["startDistance"] <= (float)row["approachRadius"];
            row["standardBefore"] = a.HasStandardAction();
            row["movementBefore"] = before * speed;
            // R2-F6: a player's click through the game's own pointer where the cell asks for one (it records the target under
            // the pointer), else the handler click.
            if (playerClick != null)
            {
                yield return playerClick();
                row["clicked"] = a.Commands.Standard != null || a.Commands.Move != null;
            }
            else row["clicked"] = click();
            float begun = Time.realtimeSinceStartup;
            Vector3? atMidway = null;
            while (Time.realtimeSinceStartup < begun + 12f && counter.Casts == casts && swings.Attacks == attacks && ReferenceEquals(turn, CurrentTurn))
            {
                yield return null;
                if (!atMidway.HasValue && midway != null && Time.realtimeSinceStartup - begun >= midwayAfter && (a.Position - start).To2D().magnitude > .2f)
                {
                    midway();
                    atMidway = a.Position;
                    row["midwayAt"] = (a.Position - start).To2D().magnitude;
                }
                if (a.Commands.Empty && Time.realtimeSinceStartup > begun + 3f) break;
            }
            yield return Seconds(1.5f);
            row["casts"] = counter.Casts - casts;
            row["intendedCasts"] = counter.Intended - intended;
            row["lastCast"] = counter.Last;
            row["attacks"] = swings.Attacks - attacks;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["standardAfter"] = a.HasStandardAction();
            row["movementAfter"] = turn.GetRemainingTime() * speed;
            if (atMidway.HasValue) row["afterStop"] = (a.Position - atMidway.Value).To2D().magnitude;
            row["finalDistance"] = a.DistanceTo(enemy);
            row["height"] = product.OwnedAltitude(a);
            row["spentMove"] = (before - turn.GetRemainingTime()) * speed;
            row["commandsEmpty"] = a.Commands.Empty;
            row["message"] = product.PlayerMessage;
            row["events"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
        }
    }
}
