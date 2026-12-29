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
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects.SriptZones;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 19 (A1, A2), `s19-combat-open`, `s19-combat-spell-open` and `s19-combat-rt-open`: one repeatable fight on a site
    /// kept clear of the area's script zones (the S17 attack cells were stopped by the camp's dialogue trigger), with the
    /// default controls (pilot and destination controls off). One unit plays three matched actors in turn: a walker with
    /// Flight disabled, the same walker with Flight active, and the flyer at 0.5 m (Wings, or a wingless Fly recipient in the
    /// spell variant). Each actor gets the same cells from a player's click through the game's pointer on an enemy, with
    /// Acid Splash as the default ability: in range, out of range (an approach, paused for two seconds in real time), the enemy
    /// moved 1 m farther after 0.3 m of approach (with an immediate re-order), and in turn-based combat the turn's move action
    /// spent through play before an out-of-range click and then an in-range one. Every cell records the chain from the click:
    /// the default ability, the issued commands and their callers, interruptions and their owners, range and sight, and the
    /// cast or the reason.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private bool combatRealTime;

        // The script zones entered during the run (any unit), the owner of a scripted interruption.
        private sealed class ZoneWatch : IScriptZoneHandler
        {
            public readonly List<string> Rows = new List<string>();

            public void OnUnitEnteredScriptZone(UnitEntityData unit, ScriptZone zone)
            {
                if (Rows.Count < 60) Rows.Add(Time.frameCount + " " + unit?.CharacterName + " entered " + zone?.name);
            }

            public void OnUnitExitedScriptZone(UnitEntityData unit, ScriptZone zone) { }
        }

        private readonly ZoneWatch zoneWatch = new ZoneWatch();

        // The area's active script zones at the site's choice (placements keep out of them).
        private List<ScriptZone> combatZones = new List<ScriptZone>();

        // The direction from the nearest active zone to the site (the fight's first bearing), when a zone has usable bounds.
        private Vector3? combatAway;

        private bool InsideActiveZone(Vector3 p, float buffer = 0f)
        {
            foreach (ScriptZone zone in combatZones)
                try
                {
                    if (zone == null || !zone.IsActive) continue;
                    if (zone.ContainsPosition(p)) return true;
                    if (buffer > 0f)
                        for (int k = 0; k < 8; k++)
                            if (zone.ContainsPosition(p + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * buffer)) return true;
                }
                catch (Exception) { }
            return false;
        }

        private IEnumerator CombatReliability(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject
            {
                ["input"] = "a player's click through the game's pointer on an enemy (the handler click only where the pointer finds no unit, labelled)",
                ["mode"] = combatRealTime ? "real time with pause" : "turn-based",
                ["controls"] = "pilot off, destination controls off (the defaults)",
            };
            stages.Add(new JObject { ["label"] = "combat19", ["record"] = record });
            CombatFight fight = null;
            yield return CombatOpening(a, b, record, "combat", false, f => fight = f);
            if (fight == null) yield break;
            UnitEntityData enemy = fight.Enemy, second = fight.Second;
            Vector3 right = fight.Right;
            float range = fight.Range;
            CastCounter counter = fight.Counter;
            AttackCounter swings = fight.Swings;
            TurnController turn = fight.Turn;

            var rows = new JObject();
            record["actors"] = rows;
            // The three matched actors in turn: the same unit, site, opponents and placements.
            foreach (string actor in new[] { "walker off", "walker on", "flyer" })
            {
                var cells = new JObject();
                rows[actor] = cells;
                if (actor == "walker off")
                {
                    activationChange.Record(product.Active, false);
                    product.SetEnabled(false);
                    yield return Seconds(1f);
                }
                else if (actor == "walker on")
                {
                    yield return CombatNext(a, turn, t => turn = t);
                    product.SetEnabled(activationChange.Before);
                    if (product.Active == activationChange.Before) activationChange.Settled();
                    yield return Seconds(1f);
                }
                else
                {
                    // The takeoff spends movement only: the in-range cell (no travel) follows on the same turn.
                    yield return CombatNext(a, turn, t => turn = t);
                    cells["takeoff"] = Outcome(a, "ascend")?.Text;
                    yield return Seconds(2f);
                    cells["height"] = product.OwnedAltitude(a);
                    if (!product.OwnedAltitude(a).HasValue) { Check("combat flyer setup: airborne at 0.5 m", false, cells); break; }
                }
                cells["flightActive"] = product.Active;
                yield return CombatActorCells(a, enemy, second, right, range, counter, swings, cells, t => turn = t, turn);
                if (!combatRealTime) turn = CurrentTurn?.Unit == a ? CurrentTurn : turn;
            }

            CombatVerdicts(rows, range);
            var interruptions = new JObject
            {
                ["cutsceneLocks"] = new JArray(rows.Descendants().OfType<JProperty>().Where(p => p.Name == "cutsceneLocks").SelectMany(p => p.Value.Values<string>()).Cast<object>().ToArray()),
                ["zoneEntries"] = new JArray(zoneWatch.Rows.Cast<object>().ToArray()),
            };
            record["interruptions"] = interruptions;
            Check("combat no interruption: no cutscene lock and no script zone entered during any cell",
                CombatRules.Uninterrupted(((JArray)interruptions["cutsceneLocks"]).Count, zoneWatch.Rows.Count), interruptions);
            evidence.WriteJson("combat19", record);
        }

        /// <summary>The fight a Sprint 19 scenario plays: its opponents, bearings, Acid Splash's approach radius, counters and turn.</summary>
        private sealed class CombatFight
        {
            public UnitEntityData Enemy, Second, Third;
            public Vector3 Right, Forward;
            public float Range;
            public CastCounter Counter;
            public AttackCounter Swings;
            public TurnController Turn;
            public Kingmaker.UnitLogic.Abilities.Ability Fact;
        }

        // The Sprint 19 fight's opening (shared by s19-combat, s19-next and s19-height): probes and counters, the site, the flight
        // source, Acid Splash as the auto-use ability, default controls, two opponents (a third with `third`), combat in the
        // scenario's mode and the unit's own first turn; reported as "<label> setup".
        private IEnumerator CombatOpening(UnitEntityData a, UnitEntityData b, JObject record, string label, bool third, Action<CombatFight> done)
        {
            bool initialDestinations = product.DestinationControls, initialPilot = product.PilotEnabled;
            record["controlsFound"] = new JObject { ["pilot"] = initialPilot, ["destinations"] = initialDestinations };
            var counter = new CastCounter { Caster = a };
            var swings = new AttackCounter { Attacker = a };
            EventBus.Subscribe(counter);
            EventBus.Subscribe(swings);
            EventBus.Subscribe(zoneWatch);
            record["probeInstalled"] = FormationProbe.Install(harmony);
            FormationProbe.Events.Clear();
            FormationProbe.Runs.Clear();
            FormationProbe.Watched = new[] { a, b };
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedFound = turnBased.CurrentValue;
            var autoEnd = SettingsRoot.Instance.AutoEndTurn;
            bool autoEndBefore = autoEnd.CurrentValue;
            autoEnd.CurrentValue = false;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("auto end turn", () => autoEnd.CurrentValue = autoEndBefore));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("combat19", () =>
            {
                EventBus.Unsubscribe(counter);
                EventBus.Unsubscribe(swings);
                EventBus.Unsubscribe(zoneWatch);
                FormationProbe.Uninstall(harmony);
                Game.Instance.IsPaused = false;
                if (!product.Active) product.SetEnabled(true);
                LandIfHeld(a, b);
                product.SetPilot(initialPilot);
                product.SetDestinationControls(initialDestinations);
                if (combatRealTime) turnBased.CurrentValue = turnBasedFound;
                try { a.AutoUseAbility = null; Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { }
            }));
            if (combatRealTime && turnBasedFound) turnBased.CurrentValue = false;

            bool siteClear = false;
            yield return CombatSite(a, b, record, ok => siteClear = ok);
            if (!siteClear) yield break;

            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r);
            if (!sourced) { Check(label + " setup: the flight source", false, record); yield break; }
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            product.SetPilot(false);
            product.SetDestinationControls(false);
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            yield return Seconds(.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            // The fight's first bearing points away from the nearest active zone (s19 base-2).
            if (combatAway.HasValue) { right = combatAway.Value; forward = Vector3.Cross(right, Vector3.up).normalized; }
            record["bearing"] = new JArray(Math.Round(right.x, 3), Math.Round(right.z, 3));
            if (!combatRealTime) EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 8f);
            UnitEntityData second = SpawnEnemy(MeleeEnemyName, home + right * 9f + forward * 3f);
            UnitEntityData extra = third ? SpawnEnemy(MeleeEnemyName, home + right * 9f - forward * 3f) : null;
            if (enemy == null || second == null || (third && extra == null)) { Check(label + " setup: native opponents", false, record); yield break; }
            foreach (var foe in new[] { enemy, second, extra }.Where(u => u != null))
            {
                foe.IsBrainActive = false;
                RaiseHitPoints(foe);
                StartCombat(foe, a);
            }
            RaiseHitPoints(a);
            RaiseHitPoints(b);
            TurnController turn = null;
            if (!combatRealTime)
            {
                var wait = new JArray();
                record["combat"] = wait;
                yield return WaitForTurnBased(45f, wait);
                for (int round = 0; round < 4 && turn?.Unit != a; round++)
                    yield return FlyerTurn(a, turn, found => turn = found);
            }
            else
            {
                yield return SecondsRealtime(2f);
                record["autoPaused"] = Game.Instance.IsPaused;
                Game.Instance.IsPaused = false;
                yield return Seconds(1f);
            }
            Select(a);
            yield return Seconds(.5f);
            float range = fact == null ? 0f : fact.Data.GetApproachDistance(enemy);
            record["approachRadius"] = range;
            var setup = new JObject
            {
                ["inCombat"] = Game.Instance.Player.IsInCombat, ["turnBased"] = TurnBasedReady(), ["turnUnit"] = turn?.Unit?.CharacterName,
                ["initiative"] = turn == null ? (float?)null : a.CombatState.Initiative, ["hostile"] = enemy.IsPlayersEnemy && second.IsPlayersEnemy,
                ["defaultAbility"] = a.AutoUseAbility?.Blueprint?.name, ["available"] = fact?.Data.IsAvailableForCast,
                ["movement"] = turn == null ? (float?)null : turn.GetRemainingTime() * a.CurrentSpeedMps, ["standard"] = a.HasStandardAction(),
                ["secondAlive"] = !second.Descriptor.State.IsDead, ["flightActive"] = product.Active, ["grounded"] = !product.OwnedAltitude(a).HasValue,
            };
            record["setup"] = setup;
            bool ready = fact != null && a.AutoUseAbility?.Blueprint == acid && enemy.IsPlayersEnemy && second.IsPlayersEnemy && Game.Instance.Player.IsInCombat
                && (combatRealTime ? !TurnBasedReady() : TurnBasedReady() && turn?.Unit == a && turn.GetRemainingTime() * a.CurrentSpeedMps > 8f)
                && a.HasStandardAction() && product.Active && !product.OwnedAltitude(a).HasValue;
            Check(label + " setup: the unit's own " + (combatRealTime ? "real-time fight" : "turn") + " with Acid Splash as its default ability, " + (third ? "three" : "two")
                + " hostile opponents, its movement and standard action, grounded with Flight active", ready, setup);
            if (!ready) yield break;
            done(new CombatFight { Enemy = enemy, Second = second, Third = extra, Right = right, Forward = forward, Range = range, Counter = counter, Swings = swings, Turn = turn, Fact = fact });

        }

        // The cells of one actor, each from a fresh turn in turn-based combat (the standard action of the last one spent).
        private IEnumerator CombatActorCells(UnitEntityData a, UnitEntityData enemy, UnitEntityData second, Vector3 right, float range, CastCounter counter,
            AttackCounter swings, JObject cells, Action<TurnController> turnFound, TurnController turn)
        {
            // 1 · In range: one cast, no travel.
            var inRange = new JObject();
            cells["in range"] = inRange;
            yield return CombatPlace(a, enemy, Math.Max(1.5f, range - 1.5f), right, inRange);
            yield return CombatCell(a, enemy, counter, swings, inRange);

            // 2 · Three metres beyond range: an approach to legal range, one cast (paused for two seconds midway in real time).
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var approach = new JObject();
            cells["approach"] = approach;
            yield return CombatPlace(a, enemy, range + 3f, right, approach);
            yield return CombatCell(a, enemy, counter, swings, approach, pauseMidway: combatRealTime);

            // 3 · The enemy 1 m farther after 0.3 m of approach; then an immediate re-order on the same target if nothing was cast.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var moving = new JObject();
            cells["moving"] = moving;
            yield return CombatPlace(a, enemy, range + 3f, right, moving);
            yield return CombatCell(a, enemy, counter, swings, moving, () => MoveAway(a, enemy));
            if ((int?)moving["intendedCasts"] == 0 && a.HasStandardAction() && (combatRealTime || ReferenceEquals(turn, CurrentTurn)))
            {
                var reorder = new JObject();
                moving["reorder"] = reorder;
                yield return CombatCell(a, enemy, counter, swings, reorder);
            }

            if (combatRealTime) yield break;
            // 4 · The turn's move action spent through play, the standard action kept: an out-of-range click, then the second
            // opponent in range on the same turn.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var spent = new JObject();
            cells["spent"] = spent;
            if (turn?.Unit != a) yield break;
            yield return CombatSpend(a, turn, right, spent);
            yield return CombatPlace(a, enemy, range + 1.5f, right, spent);
            spent["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
            yield return CombatCell(a, enemy, counter, swings, spent);
            if (ReferenceEquals(turn, CurrentTurn) && (int?)spent["intendedCasts"] == 0)
            {
                var next = new JObject();
                spent["next"] = next;
                yield return CombatPlace(a, second, Math.Max(1.5f, range - 1.5f), -right, next);
                yield return CombatCell(a, second, counter, swings, next);
            }
        }

        // The next turn of the unit (turn-based), or in real time the stand-down: Stop, then the standard action's cooldown out.
        private IEnumerator CombatNext(UnitEntityData a, TurnController turn, Action<TurnController> found)
        {
            if (!combatRealTime)
            {
                yield return CellsNextTurn(a, turn, found);
                yield break;
            }
            Game.Instance.UI.SelectionManager.Stop();
            Game.Instance.IsPaused = false;
            for (float w = 0f; w < 10f && !a.HasStandardAction(); w += .1f)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.1f);
            }
            Select(a);
            yield return Seconds(.5f);
            found(null);
        }

        // The opponent put `metres` from the unit (centre to centre, test setup) on a bearing with open sky along the way, the
        // navmesh reaching that far and the game's pointer seeing its body; each bearing tried is recorded.
        private IEnumerator CombatPlace(UnitEntityData a, UnitEntityData target, float metres, Vector3 right, JObject row)
        {
            var tries = new JArray();
            row["placement"] = tries;
            row["placedFor"] = metres;
            for (int k = 0; k < 12; k++)
            {
                Vector3 p = GroundOf(a) + Quaternion.Euler(0f, k * 30f, 0f) * right * metres;
                if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) p = floor.point;
                Vector3 node = ObstacleAnalyzer.GetNearestNode(p).clampedPosition;
                bool sky = true;
                for (float f = .1f; f <= 1f && sky; f += .15f)
                    sky = !Physics.Raycast(Vector3.Lerp(GroundOf(a), node, f) + Vector3.up * .3f, Vector3.up, 6f, NativeProbe.GroundMask);
                float off = HorizontalDistance(node, GroundOf(a));
                bool zoneFree = true;
                for (float f = 0f; f <= 1.2f && zoneFree; f += .05f)
                    zoneFree = !InsideActiveZone(GroundOf(a) + (node - GroundOf(a)) * f, CombatRules.LineBuffer);
                if (!sky || !zoneFree || Math.Abs(off - metres) > .4f) { tries.Add(new JArray(k * 30, Math.Round(off, 2), sky, zoneFree ? "rejected" : "crosses a script zone")); continue; }
                target.Position = node;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + node) * .5f);
                yield return Seconds(.5f);
                bool seen = UnitUnderPointer(target, out Vector2 _, null);
                tries.Add(new JArray(k * 30, Math.Round(off, 2), sky, seen ? "seen" : "hidden"));
                if (seen) { row["placed"] = true; yield break; }
            }
            row["placed"] = false;
        }

        // One player's click on the target and what follows, the chain recorded from the click: turn and balances before, the
        // default ability, range and sight, the commands issued for the unit with their callers, interruptions with their
        // owners, any cutscene lock or script zone entry, then the casts, travel, balances, height and Flight's message.
        // `midway` runs once the unit has travelled 0.3 m; `pauseMidway` pauses the game there for two real seconds.
        private IEnumerator CombatCell(UnitEntityData a, UnitEntityData target, CastCounter counter, AttackCounter swings, JObject row,
            Action midway = null, bool pauseMidway = false)
        {
            TurnController turn = combatRealTime ? null : CurrentTurn;
            row["ownTurn"] = combatRealTime ? Game.Instance.Player.IsInCombat : turn?.Unit == a;
            row["turn"] = turn == null ? null : turn.Unit?.CharacterName + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(turn);
            counter.Spell = a.AutoUseAbility?.Blueprint;
            counter.Target = target;
            int casts = counter.Casts, attacks = swings.Attacks, intended = counter.Intended, attempts = counter.Attempts;
            row["flightActive"] = product.Active;
            row["heightBefore"] = product.OwnedAltitude(a);
            row["defaultAbility"] = a.AutoUseAbility?.Blueprint?.name;
            row["target"] = target.CharacterName + "#" + target.UniqueId.Substring(0, Math.Min(8, target.UniqueId.Length));
            row["hostile"] = target.IsPlayersEnemy;
            row["startDistance"] = a.DistanceTo(target);
            float? radius = a.AutoUseAbility?.GetApproachDistance(target);
            row["approachRadius"] = radius;
            row["inRange"] = radius.HasValue && a.DistanceTo(target) <= radius.Value;
            row["sight"] = a.HasLOS(target);
            row["canTarget"] = a.AutoUseAbility?.CanTarget(new TargetWrapper(target));
            row["standardBefore"] = a.HasStandardAction();
            float speed = a.CurrentSpeedMps;
            row["movementBefore"] = turn == null ? (float?)null : turn.GetRemainingTime() * speed;
            row["moveActionLeft"] = turn == null ? (float?)null : MoveActionLeft(a);
            row["messageBefore"] = product.PlayerMessage;
            row["commandsBefore"] = CommandsOf(a);
            FormationProbe.Runs.Clear();
            FormationProbe.Events.Clear();
            int zonesBefore = zoneWatch.Rows.Count;
            Vector3 start = a.Position;
            int clickFrame = Time.frameCount;
            yield return PlayerUnitClick(target, row);
            if ((bool?)row["targetUnderPointer"] == true) row["inputKind"] = "player's click through the game's pointer";
            else
            {
                row["inputKind"] = "the game's unit click handler (the pointer found no unit)";
                Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(target.View.gameObject, target.Position, 0, false, false);
            }
            row["commandsAfterClick"] = CommandsOf(a);
            float begun = Time.realtimeSinceStartup;
            bool midDone = false;
            while (Time.realtimeSinceStartup < begun + 14f && counter.Casts == casts && swings.Attacks == attacks && (turn == null || ReferenceEquals(turn, CurrentTurn)))
            {
                yield return null;
                float moved = (a.Position - start).To2D().magnitude;
                if (!midDone && (midway != null || pauseMidway) && moved >= .3f)
                {
                    midDone = true;
                    row["shiftAt"] = moved;
                    row["shiftFrame"] = Time.frameCount - clickFrame;
                    row["commandsAtShift"] = CommandsOf(a);
                    row["targetDistanceAtShift"] = a.DistanceTo(target);
                    midway?.Invoke();
                    if (pauseMidway)
                    {
                        Game.Instance.IsPaused = true;
                        Vector3 held = a.Position;
                        bool throughout = true;
                        for (float w = 0f; w < 2f; w += .1f)
                        {
                            yield return SecondsRealtime(.1f);
                            throughout &= Game.Instance.IsPaused;
                        }
                        row["movedWhilePaused"] = (a.Position - held).To2D().magnitude;
                        row["pausedThroughout"] = throughout;
                        Game.Instance.IsPaused = false;
                    }
                }
                // cand-1 (20261229T050344Z): Flight's message shows for a few seconds; the first new one is caught as it appears.
                string shown = product.PlayerMessage;
                if (row["messageSeen"] == null && !string.IsNullOrEmpty(shown) && shown != (string)row["messageBefore"]) row["messageSeen"] = shown;
                if (a.Commands.Empty && Time.realtimeSinceStartup > begun + 3f) break;
            }
            for (float w = 0f; w < 1.5f; w += .1f)
            {
                yield return Seconds(.1f);
                string late = product.PlayerMessage;
                if (row["messageSeen"] == null && !string.IsNullOrEmpty(late) && late != (string)row["messageBefore"]) row["messageSeen"] = late;
            }
            row["casts"] = counter.Casts - casts;
            row["intendedCasts"] = counter.Intended - intended;
            row["castAttempts"] = counter.Attempts - attempts;
            row["lastCast"] = counter.Last;
            row["attacks"] = swings.Attacks - attacks;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["standardAfter"] = a.HasStandardAction();
            row["movementAfter"] = turn == null ? (float?)null : turn.GetRemainingTime() * speed;
            row["moveActionLeftAfter"] = turn == null ? (float?)null : MoveActionLeft(a);
            row["sameTurnAfter"] = turn == null || ReferenceEquals(turn, CurrentTurn);
            row["finalDistance"] = a.DistanceTo(target);
            row["sightAfter"] = a.HasLOS(target);
            row["heightAfter"] = product.OwnedAltitude(a);
            row["commandsEnd"] = CommandsOf(a);
            row["message"] = (string)row["messageSeen"] ?? product.PlayerMessage;
            row["messageNew"] = row["messageSeen"] != null;
            row["events"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            row["spentApproachesRefused"] = product.Optional("SpentApproachesRefused") is int refused ? (int?)refused : null;
            // The issued commands for the unit (frame|type#id|move target|selection|caller), and every interruption with its caller.
            string uid = a.UniqueId;
            row["issued"] = new JArray(FormationProbe.Runs.Where(r => r.Contains("|" + uid + "|")).Select(r => (object)r.Replace("|" + uid + "|", "|")).ToArray());
            row["interruptions"] = new JArray(FormationProbe.Events.Where(e => !e.Contains(" cutscene lock ")).Cast<object>().ToArray());
            row["cutsceneLocks"] = new JArray(FormationProbe.Events.Where(e => e.Contains(" cutscene lock True")).Cast<object>().ToArray());
            row["zoneEntries"] = new JArray(zoneWatch.Rows.Skip(zonesBefore).Cast<object>().ToArray());
        }

        // The move action's own travel left (m): the game counts travel past it as a second move, which takes the standard action.
        private static float MoveActionLeft(UnitEntityData a) => Math.Max(0f, 3f - a.CombatState.Cooldown.MoveAction) * a.CurrentSpeedMps;

        // The turn's move action spent through play (test setup): a player's ground order through the game's pointer to the move
        // action's travel left, watched until the unit stops; repeated on other bearings while more than 0.1 m of the move
        // action is left and the standard action is held.
        private IEnumerator CombatSpend(UnitEntityData a, TurnController turn, Vector3 right, JObject row)
        {
            var orders = new JArray();
            row["spendOrders"] = orders;
            row["moveActionLeftBeforeSpend"] = MoveActionLeft(a);
            // s19 base-9 (20261229T042034Z): the game's turn-based ground click does not stop at the move action (a 30 m order
            // walked 11.87 m and took the standard action), so each order asks for the move action's travel left less 3 cm.
            // cand-1 (20261229T050844Z): a Fly-spell flyer's 12.16 m order took its whole move action and the standard action
            // (charged more than the distance flown), and orders under 0.2 m do not move a flyer (the Wings flyer kept 0.10 m);
            // so the first order asks for half the move action, each later one for the remainder at the cost per metre the
            // last order was charged, and spending stops under CombatRules.SpentLeft.
            float costPerMetre = 1f;
            for (int k = 0; k < 8 && MoveActionLeft(a) >= CombatRules.SpentLeft && a.HasStandardAction() && ReferenceEquals(turn, CurrentTurn); k++)
            {
                float leftBefore = MoveActionLeft(a);
                // cand-3 (20261229T054811Z): a 6.06 m order with 6.113 m left was charged past it (the final tick varies), so a
                // later order leaves 0.12 m, still under CombatRules.SpentLeft.
                float reach = k == 0 ? leftBefore * .5f : Math.Max(.2f, (leftBefore - .12f) / costPerMetre);
                Vector3 dir = -(Quaternion.Euler(0f, k * 90f, 0f) * right);
                bool zoneFree = true;
                for (float d = 0f; d <= 12f && zoneFree; d += .5f) zoneFree = !InsideActiveZone(GroundOf(a) + dir * d, CombatRules.LineBuffer);
                if (!zoneFree) { orders.Add(new JArray(k * 90, "crosses a script zone")); continue; }
                Vector3 to = GroundOf(a) + dir * reach;
                if (Physics.Raycast(to + Vector3.up * 5f, Vector3.down, out RaycastHit floor, 12f, NativeProbe.GroundMask)) to = floor.point;
                to = ObstacleAnalyzer.GetNearestNode(to).clampedPosition;
                Vector3 from = a.Position;
                // s19 base-10 (20261229T043126Z): a 6.07 m handler click walked 11.87 m: in turn-based combat the game's ground
                // click follows the path its display last drew (the earlier hover over the enemy). The order is a player's
                // hover and click through the game's pointer on the ground point, so the display draws that path first.
                Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + to) * .5f);
                yield return Seconds(.4f);
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(to);
                var order = new JObject();
                // cand-2 (20261229T052851Z): a spending click whose point the pointer saw on a unit issued an ability order; only
                // a point the game's pointer resolves to the ground is clicked.
                bool onScreen = screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen);
                string sees = onScreen ? (string)PointerSees(screen)["handler"] : null;
                if (!onScreen) order["offScreen"] = true;
                else if (sees != "ClickGroundHandler") { orders.Add(new JArray(k * 90, "pointer sees " + (sees ?? "nothing") + ": not clicked")); continue; }
                else yield return PlayerClickAt(screen, .4f, order);
                yield return Seconds(.5f);
                for (float w = 0f; w < 15f && ReferenceEquals(turn, CurrentTurn) && (a.View?.AgentASP?.IsReallyMoving == true || product.AimLegCount > 0); w += .1f)
                    yield return Seconds(.1f);
                yield return Seconds(.5f);
                float moved = (a.Position - from).To2D().magnitude;
                if (moved > .3f) costPerMetre = Math.Max(1f, (leftBefore - MoveActionLeft(a)) / moved);
                orders.Add(new JArray(k * 90, Math.Round(reach, 2), Math.Round(moved, 2), Math.Round(MoveActionLeft(a), 3), a.HasStandardAction(), product.PlayerMessage,
                    (string)order["hovered"]?["handler"] ?? ((bool?)order["offScreen"] == true ? "off screen" : null)));
            }
            row["moveActionLeftAfterSpend"] = MoveActionLeft(a);
            row["standardAfterSpend"] = a.HasStandardAction();
        }

        private static string CommandsOf(UnitEntityData a)
        {
            UnitCommand standard = a.Commands.Standard, move = a.Commands.Move;
            return "standard=" + (standard == null ? "none" : standard.GetType().Name + (standard.IsFinished ? "(done)" : "")) + " move="
                + (move == null ? "none" : move.GetType().Name + (move.IsFinished ? "(done)" : ""));
        }

        // The verdicts: each actor's cells against the rules, the walker with Flight disabled as the counterfactual.
        private void CombatVerdicts(JObject rows, float range)
        {
            JObject Cell(string actor, string cell) => rows[actor]?[cell] as JObject;
            int I(JObject c, string k) => (int?)c?[k] ?? -1;
            float F(JObject c, string k, float d) => (float?)c?[k] ?? d;
            bool B(JObject c, string k) => (bool?)c?[k] == true;
            JObject walkerMoving = Cell("walker off", "moving");
            foreach (string actor in new[] { "walker off", "walker on", "flyer" })
            {
                if (rows[actor] == null) continue;
                JObject inRange = Cell(actor, "in range"), approach = Cell(actor, "approach"), moving = Cell(actor, "moving"), spent = Cell(actor, "spent");
                CheckWhen(inRange != null && B(inRange, "placed"), "the opponent placed in range where the game's pointer sees it",
                    "combat " + actor + " in range: a click on an opponent in range casts the default ability once with no travel first",
                    () => CombatRules.InRangeCast(B(inRange, "ownTurn"), B(inRange, "inRange"), I(inRange, "intendedCasts"), F(inRange, "moved", 9f)), inRange);
                CheckWhen(approach != null && B(approach, "placed"), "the opponent placed 3 m beyond range where the game's pointer sees it",
                    "combat " + actor + " approach: a click on an opponent 3 m beyond range approaches to legal range " + (actor == "flyer" ? "at its height " : "")
                    + "and casts once" + (combatRealTime ? ", held through a two-second pause midway" : ""),
                    () => CombatRules.ApproachCast(B(approach, "ownTurn"), !B(approach, "inRange"), I(approach, "intendedCasts"), F(approach, "moved", 0f),
                        F(approach, "finalDistance", 99f), F(approach, "approachRadius", 0f), (float?)approach["heightBefore"], (float?)approach["heightAfter"])
                        && (!combatRealTime || CombatRules.PauseHeld(B(approach, "pausedThroughout"), F(approach, "movedWhilePaused", 9f), I(approach, "intendedCasts"))), approach);
                if (actor != "walker off")
                {
                    int reorder = I(moving?["reorder"] as JObject, "intendedCasts"), walkerReorder = I(walkerMoving?["reorder"] as JObject, "intendedCasts");
                    CheckWhen(moving != null && CombatRules.MovingShown(B(moving, "ownTurn"), (float?)moving["shiftAt"]) && walkerMoving != null
                        && CombatRules.MovingShown(B(walkerMoving, "ownTurn"), (float?)walkerMoving["shiftAt"]),
                        "the opponent moved 1 m farther after 0.3 m of approach, for this actor and the walker with Flight disabled",
                        "combat " + actor + " moving: an opponent moving away during the approach is cast at once, or, where the walker with Flight disabled did not cast either, the player is told why and the re-order does as well as the walker's",
                        () => CombatRules.MovingMatchesOrExplains(I(walkerMoving, "intendedCasts"), Math.Max(0, walkerReorder), I(moving, "intendedCasts"),
                            B(moving, "messageNew"), Math.Max(0, reorder))
                            || (actor == "walker on" && CombatRules.GroundedMatches(I(walkerMoving, "intendedCasts"), F(walkerMoving, "moved", 0f), I(moving, "intendedCasts"), F(moving, "moved", 0f))
                                && Math.Max(0, reorder) == Math.Max(0, walkerReorder)), moving);
                }
                if (!combatRealTime)
                {
                    JObject walkerSpent = Cell("walker off", "spent");
                    bool shown = spent != null && B(spent, "placed") && CombatRules.SpentShown(B(spent, "sameTurn"), F(spent, "moveActionLeft", 9f), B(spent, "standardBefore"));
                    JObject walkerNext = walkerSpent?["next"] as JObject;
                    // The walker with Flight disabled is the engine's own outcome, recorded as the control (base-11: the approach
                    // took the standard action, nothing was cast, and the in-range target then got nothing).
                    if (actor == "walker on")
                        CheckWhen(shown && walkerSpent != null && CombatRules.SpentShown(B(walkerSpent, "sameTurn"), F(walkerSpent, "moveActionLeft", 9f), B(walkerSpent, "standardBefore")),
                            "the turn's move action spent through play with the standard action kept, for this actor and the walker with Flight disabled",
                            "combat walker on spent: with no movement left a grounded walker with Flight active does what the walker with Flight disabled does (casts, travel, standard action, the in-range target)",
                            () => CombatRules.SpentGroundedMatches(I(walkerSpent, "intendedCasts"), F(walkerSpent, "moved", 0f), B(walkerSpent, "standardAfter"),
                                I(walkerNext, "intendedCasts"), I(spent, "intendedCasts"), F(spent, "moved", 9f), B(spent, "standardAfter"), I(spent["next"] as JObject, "intendedCasts")), spent);
                    else if (actor == "flyer")
                        CheckWhen(shown, "the turn's move action spent through play with the standard action kept",
                            "combat flyer spent: with no movement left an out-of-range click makes no approach, no cast and no loss and says it needs movement; an opponent in range then gets one cast",
                            () => CombatRules.SpentRefusal(I(spent, "intendedCasts"), F(spent, "moved", 9f), B(spent, "standardAfter"), F(spent, "movementBefore", 9f),
                                F(spent, "movementAfter", -9f), B(spent, "messageNew"), I(spent["next"] as JObject, "intendedCasts"), (string)spent["message"]), spent);
                }
            }
        }

        // The site: the qualified open spot's neighbourhood searched for a spot as open, at least CombatRules.SiteClearance from
        // every active script zone; the party moved there (test setup) and bystanders near it taken out of play.
        private IEnumerator CombatSite(UnitEntityData a, UnitEntityData b, JObject record, Action<bool> done)
        {
            var site = new JObject();
            record["site"] = site;
            var zones = new List<KeyValuePair<string, Bounds>>();
            var active = new List<ScriptZone>();
            var zoneRows = new JArray();
            foreach (ScriptZone zone in UnityEngine.Object.FindObjectsOfType<ScriptZone>())
            {
                bool on;
                try { on = zone != null && zone.IsActive; } catch (Exception) { on = false; }
                if (!on) continue;
                active.Add(zone);
                Bounds bounds = new Bounds(zone.transform.position, Vector3.zero);
                bool any = false;
                foreach (IScriptZoneShape shape in zone.Shapes)
                {
                    Bounds s = shape.GetBounds();
                    if (!any) { bounds = s; any = true; } else bounds.Encapsulate(s);
                }
                // s19 base-1: a polygon zone's bounds read infinite before its shape is built; such a zone is judged by
                // sampling its membership only.
                bool finite = !float.IsInfinity(bounds.min.x) && !float.IsInfinity(bounds.min.z) && !float.IsNaN(bounds.min.x) && !float.IsNaN(bounds.min.z)
                    && !float.IsInfinity(bounds.max.x) && !float.IsInfinity(bounds.max.z);
                // s19 base-3 (20261229T033410Z): such a zone's membership also answered for the party's disk, 14.5 m from the
                // only bounded zone; one that claims points 300 m off in any direction says nothing about place and is
                // recorded, not used for placement (the no-interruption check still covers every zone).
                bool degenerate = false;
                if (!finite)
                {
                    Vector3 c0 = a.Position;
                    foreach (Vector3 far in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                        try { degenerate |= zone.ContainsPosition(c0 + far * 300f); } catch (Exception) { degenerate = true; }
                }
                if (degenerate) active.Remove(zone);
                if (finite) zones.Add(new KeyValuePair<string, Bounds>(zone.name, bounds));
                zoneRows.Add(new JArray(zone.name, Math.Round(bounds.center.x, 1), Math.Round(bounds.center.z, 1), Math.Round(bounds.extents.x, 1), Math.Round(bounds.extents.z, 1),
                    finite ? "bounds" : degenerate ? "degenerate: claims points 300 m off" : "sampled"));
            }
            site["activeZones"] = zoneRows;
            combatZones = active;
            Vector3 origin = openSpot ?? a.Position;
            // s19 base-4: a zone's bounds can misstate where it is (the dialogue zone contained ground 9 m from the open spot,
            // its bounds 14.5 m away), so the clearance is measured from its sampled membership: every 2 m within 180 m of
            // the open spot, on the navmesh's ground.
            var contained = new List<Vector2>();
            int sampledCells = 0;
            for (float x = -180f; x <= 180f; x += 2f)
            {
                for (float z = -180f; z <= 180f; z += 2f)
                {
                    if (x * x + z * z > 180f * 180f) continue;
                    Vector3 p = origin + new Vector3(x, 0f, z);
                    Pathfinding.NNInfo n = ObstacleAnalyzer.GetNearestNode(p);
                    if (n.node != null) p.y = n.clampedPosition.y;
                    sampledCells++;
                    if (InsideActiveZone(p)) contained.Add(new Vector2(p.x, p.z));
                }
                yield return null;
            }
            site["membership"] = new JObject { ["cells"] = sampledCells, ["contained"] = contained.Count, ["spacing"] = 2f, ["radius"] = 180f };
            float Clearance(Vector3 p) => contained.Count == 0 ? 999f : contained.Min(c => (c - new Vector2(p.x, p.z)).magnitude);
            string Miss(OpenAreaRecord r) => r == null ? "not measured" : r.Indoor != false ? "indoor" : !r.OrdinaryPlay ? "not in ordinary play"
                : CombatRules.CombatFootprintMiss(r.Expected, r.Samples, r.MissingGround, r.Unwalkable, r.CoreSamples, r.CoreUnwalkable, r.CoreSpan, r.GroundSpan,
                    r.MaxNeighbourStep, r.MinColumnClearance, r.HostilesNearby);
            bool Footprint(OpenAreaRecord r) => Miss(r) == null;
            // s19 base-5 (20261229T034948Z): none of 2153 zone-clear spots met the footprint; each spot's first missed limit is
            // counted and the nearest misses kept with their readings.
            var misses = new Dictionary<string, int>();
            var nearMisses = new List<KeyValuePair<float, JArray>>();
            // No point of the party's disk (6 m, every 1 m) inside or within the line buffer of any active zone, whatever its shape.
            bool DiskFree(Vector3 c)
            {
                for (float x = -6f; x <= 6f; x += 1f)
                    for (float z = -6f; z <= 6f; z += 1f)
                        if (x * x + z * z <= 36f && InsideActiveZone(c + new Vector3(x, 0f, z), CombatRules.LineBuffer)) return false;
                return true;
            }
            List<UnitEntityData> living = LivingUnits();
            List<UnitEntityData> enemies = living.Where(u => u.IsPlayersEnemy).ToList();
            List<UnitEntityData> others = living.Where(u => !u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList();
            Vector3 best = origin;
            float bestScore = float.MaxValue, bestClearance = Clearance(origin);
            site["originClearance"] = bestClearance;
            int walkable = 0, clearOfZones = 0, qualified = 0, measuredCount = 0;
            for (int i = -32; i <= 32; i++)
                for (int k = -32; k <= 32; k++)
                {
                    Vector3 offset = new Vector3(i * 5f, 0f, k * 5f);
                    if (offset.magnitude > 160f) continue;
                    Pathfinding.NNInfo near = ObstacleAnalyzer.GetNearestNode(origin + offset);
                    if (near.node == null || !near.node.Walkable) continue;
                    walkable++;
                    Vector3 spot = near.clampedPosition;
                    float clearance = Clearance(spot);
                    if (clearance < CombatRules.SiteClearance) continue;
                    clearOfZones++;
                    float score = HorizontalDistance(origin, spot);
                    if (score >= bestScore) continue;
                    OpenAreaRecord measured = MeasureFootprint(spot, false, enemies, others);
                    measured.OthersNearby = 0;
                    if (++measuredCount % 4 == 0) yield return null;
                    string miss = Miss(measured);
                    if (miss != null)
                    {
                        misses[miss] = misses.TryGetValue(miss, out int seen) ? seen + 1 : 1;
                        nearMisses.Add(new KeyValuePair<float, JArray>(score, new JArray(Math.Round(spot.x, 1), Math.Round(spot.z, 1), Math.Round(score, 1), miss,
                            measured.GroundSpan, measured.CoreSpan, measured.MaxNeighbourStep, measured.Unwalkable, measured.MinColumnClearance, measured.HostilesNearby)));
                        continue;
                    }
                    qualified++;
                    if (!DiskFree(spot)) continue;
                    bestScore = score; best = spot; bestClearance = clearance;
                }
            if (contained.Count > 0)
            {
                Vector2 nearest = contained.OrderBy(c => (c - new Vector2(best.x, best.z)).sqrMagnitude).First();
                Vector3 away = new Vector3(best.x - nearest.x, 0f, best.z - nearest.y);
                if (away.sqrMagnitude > .01f) combatAway = away.normalized;
            }
            site["away"] = combatAway.HasValue ? new JArray(Math.Round(combatAway.Value.x, 3), Math.Round(combatAway.Value.z, 3)) : null;
            var missCounts = new JObject();
            foreach (KeyValuePair<string, int> m in misses) missCounts[m.Key] = m.Value;
            site["misses"] = missCounts;
            site["nearestMisses"] = new JArray(nearMisses.OrderBy(m => m.Key).Take(8).Select(m => (object)m.Value).ToArray());
            site["search"] = new JObject { ["radius"] = 160f, ["step"] = 5f, ["walkable"] = walkable, ["clearOfZones"] = clearOfZones, ["measured"] = measuredCount, ["qualified"] = qualified };
            bool found = bestScore < float.MaxValue;
            // Each zone's membership over the origin's party disk, for the record.
            var hits = new JObject();
            foreach (ScriptZone zone in active)
            {
                int n = 0;
                for (float x = -9f; x <= 9f; x += 1f)
                    for (float z = -9f; z <= 9f; z += 1f)
                        try { if (x * x + z * z <= 81f && zone.ContainsPosition(origin + new Vector3(x, 0f, z))) n++; } catch (Exception) { }
                hits[zone.name + "#" + zone.GetInstanceID()] = n;
            }
            site["originDiskHits"] = hits;
            site["spot"] = new JArray(Math.Round(best.x, 2), Math.Round(best.y, 2), Math.Round(best.z, 2));
            site["fromOpenSpot"] = HorizontalDistance(origin, best);
            site["clearance"] = bestClearance;
            if (found)
            {
                var cleared = new JArray();
                foreach (UnitEntityData unit in others.Where(u => u.IsInGame && HorizontalDistance(u.Position, best) <= HostileRadius).ToList())
                {
                    unit.IsInGame = false;
                    clearedBystanders.Add(unit);
                    cleared.Add(unit.CharacterName);
                }
                site["bystandersCleared"] = cleared;
                a.Translocate(best, null);
                int n = 0;
                foreach (UnitEntityData member in Game.Instance.Player.Party.Where(u => u != null && u.IsInGame && u != a))
                {
                    Vector3 slot = best - Vector3.right * (1.5f + 1.5f * (n % 3)) - Vector3.forward * (2f * (n / 3));
                    member.Translocate(ObstacleAnalyzer.GetNearestNode(slot).clampedPosition, null);
                    member.Commands.InterruptAll();
                    n++;
                }
                a.Commands.InterruptAll();
                Focus(a);
                yield return Seconds(2f);
            }
            OpenAreaRecord again = MeasureFootprint(best, false, LivingUnits().Where(u => u.IsPlayersEnemy).ToList(),
                LivingUnits().Where(u => !u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList());
            site["disqualification"] = OpenAreaChecks.Disqualification(again);
            again.OthersNearby = 0;
            site["combatFootprint"] = Footprint(again);
            site["footprint"] = new JObject { ["groundSpan"] = again.GroundSpan, ["coreSpan"] = again.CoreSpan, ["neighbourStep"] = again.MaxNeighbourStep,
                ["unwalkable"] = again.Unwalkable, ["expected"] = again.Expected, ["column"] = again.MinColumnClearance };
            int inside = 0;
            foreach (UnitEntityData member in Game.Instance.Player.Party.Where(u => u != null && u.IsInGame))
                foreach (ScriptZone zone in UnityEngine.Object.FindObjectsOfType<ScriptZone>())
                    try { if (zone.IsActive && zone.ContainsPosition(member.Position)) inside++; } catch (Exception) { }
            site["partyInsideZones"] = inside;
            site["flyerFromSpot"] = HorizontalDistance(a.Position, best);
            bool clear = found && CombatRules.SiteClear(Clearance(a.Position), Footprint(again), inside);
            Check("combat site: an open spot of gentle ground at least " + CombatRules.SiteClearance + " m from every point an active script zone of the area contains, the fight turned away from the nearest, no party member inside one",
                clear, site);
            done(clear);
        }
    }
}
