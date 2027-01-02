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
            combatBearings.Clear();
            combatHome = null;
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
                // Codex R1-F10: manual selection, an obstructed target and an ordinary ranged weapon, turn-based, walker and flyer.
                if (!combatRealTime && actor != "walker on")
                {
                    turn = CurrentTurn?.Unit == a ? CurrentTurn : turn;
                    yield return CombatStationaryExtras(a, enemy, right, range, counter, swings, cells, t => turn = t, turn, fight.Fact);
                }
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
        private IEnumerator CombatOpening(UnitEntityData a, UnitEntityData b, JObject record, string label, bool third, Action<CombatFight> done, bool rangedThird = false)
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
                // Codex R1-F13: only what this scenario changed, and only while it still holds the scenario's value: the pause it
                // set, the auto-use ability and selected ability it set, the controls and the turn-based setting it switched.
                // Flight's activation is the harness teardown's (activationChange, undone with readback there).
                var restored = new JObject();
                if (combatPause.ShouldUndo(Game.Instance.IsPaused)) { Game.Instance.IsPaused = combatPause.Before; restored["pause"] = Game.Instance.IsPaused == combatPause.Before; }
                combatPause.Settled();
                LandIfHeld(a, b);
                if (product.PilotEnabled != initialPilot) restored["pilot"] = product.SetPilot(initialPilot);
                if (product.DestinationControls != initialDestinations) { product.SetDestinationControls(initialDestinations); restored["destinations"] = product.DestinationControls == initialDestinations; }
                if (combatRealTime && turnBasedFound && !turnBased.CurrentValue) { turnBased.CurrentValue = true; restored["turnBased"] = turnBased.CurrentValue; }
                try
                {
                    if (combatAutoUse.ShouldUndo(a.AutoUseAbility)) { a.AutoUseAbility = combatAutoUse.Before; restored["autoUse"] = a.AutoUseAbility == combatAutoUse.Before; }
                    combatAutoUse.Settled();
                    if (combatSelectedAbility.ShouldUndo(Game.Instance.SelectedAbilityHandler.Ability))
                    {
                        Game.Instance.SelectedAbilityHandler.DropAbility();
                        if (combatSelectedAbility.Before != null) Game.Instance.SelectedAbilityHandler.SetAbility(combatSelectedAbility.Before);
                        restored["selectedAbility"] = Game.Instance.SelectedAbilityHandler.Ability == combatSelectedAbility.Before;
                    }
                    combatSelectedAbility.Settled();
                }
                catch (Exception e) { restored["error"] = e.GetType().Name; }
                evidence.Event("combat19-cleanup", restored);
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
            if (fact != null) { combatAutoUse.Record(a.AutoUseAbility, fact.Data); a.AutoUseAbility = fact.Data; }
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
            // s19 next-1 (20261229T064726Z): an opponent spawned after the fight began never got a turn, so the height cells' ranged
            // kobold is the third opponent, in the fight from its start.
            UnitEntityData extra = third || rangedThird ? SpawnEnemy(rangedThird ? RangedEnemyName : MeleeEnemyName, home + right * 9f - forward * 3f) : null;
            if (enemy == null || second == null || ((third || rangedThird) && extra == null)) { Check(label + " setup: native opponents", false, record); yield break; }
            // r2-4 (20261229T082352Z): the ranged kobold stayed out of the fight even with its AI on; as s02-encounter does, the
            // spawned opponents get a second before the fight is started.
            yield return Seconds(1f);
            foreach (var foe in new[] { enemy, second, extra }.Where(u => u != null))
            {
                // r2-3 (20261229T074531Z): the ranged kobold with its AI off at the start never joined the fight (not in combat);
                // its AI stays on until turn-based combat runs, as in s02-encounter.
                foe.IsBrainActive = rangedThird && foe == extra;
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
                if (extra != null && !extra.IsInCombat)
                {
                    record["thirdJoinRetry"] = new JObject { ["distance"] = HorizontalDistance(extra.Position, a.Position), ["brain"] = extra.IsBrainActive,
                        ["inGame"] = extra.IsInGame, ["dead"] = extra.Descriptor.State.IsDead };
                    StartCombat(extra, a);
                    for (float w = 0f; w < 4f && !extra.IsInCombat; w += .1f) yield return Seconds(.1f);
                    record["thirdJoinRetry"]["joined"] = extra.IsInCombat;
                }
                if (extra != null) extra.IsBrainActive = false;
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
                ["opponentsInCombat"] = new JArray(new[] { enemy, second, extra }.Where(u => u != null).Select(u => (object)(u.CharacterName + ":" + u.IsInCombat)).ToArray()),
            };
            record["setup"] = setup;
            bool ready = fact != null && a.AutoUseAbility?.Blueprint == acid && enemy.IsPlayersEnemy && second.IsPlayersEnemy && Game.Instance.Player.IsInCombat
                && (extra == null || extra.IsInCombat)
                && (combatRealTime ? !TurnBasedReady() : TurnBasedReady() && turn?.Unit == a && turn.GetRemainingTime() * a.CurrentSpeedMps > 8f)
                && a.HasStandardAction() && product.Active && !product.OwnedAltitude(a).HasValue;
            Check(label + " setup: the unit's own " + (combatRealTime ? "real-time fight" : "turn") + " with Acid Splash as its default ability, " + (third || rangedThird ? "three" : "two")
                + " hostile opponents, its movement and standard action, grounded with Flight active", ready, setup);
            if (!ready) yield break;
            combatHome = GroundOf(a);
            done(new CombatFight { Enemy = enemy, Second = second, Third = extra, Right = right, Forward = forward, Range = range, Counter = counter, Swings = swings, Turn = turn, Fact = fact });

        }

        // The cells of one actor, each from a fresh turn in turn-based combat (the standard action of the last one spent).
        private IEnumerator CombatActorCells(UnitEntityData a, UnitEntityData enemy, UnitEntityData second, Vector3 right, float range, CastCounter counter,
            AttackCounter swings, JObject cells, Action<TurnController> turnFound, TurnController turn)
        {
            // 1 · In range: one cast, no travel.
            var inRange = new JObject();
            cells["in range"] = inRange;
            yield return CombatPlace(a, enemy, Math.Max(1.5f, range - 1.5f), right, inRange, "in range");
            yield return CombatCell(a, enemy, counter, swings, inRange);

            // 2 · Three metres beyond range: an approach to legal range, one cast (paused for two seconds midway in real time).
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var approach = new JObject();
            cells["approach"] = approach;
            yield return CombatPlace(a, enemy, range + 3f, right, approach, "approach");
            yield return CombatCell(a, enemy, counter, swings, approach, pauseMidway: combatRealTime);

            // 3 · The enemy 1 m farther after 0.3 m of approach; then an immediate re-order on the same target if nothing was cast.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var moving = new JObject();
            cells["moving"] = moving;
            yield return CombatPlace(a, enemy, range + 3f, right, moving, "moving");
            yield return CombatCell(a, enemy, counter, swings, moving, () => CombatMoveAway(a, enemy));
            if ((int?)moving["intendedCasts"] == 0)
            {
                // Codex R1-F7: the first further legal input at the approach's end, with the resources it had; a re-order that
                // cannot be given is recorded as such (not as a zero).
                if (a.HasStandardAction() && (combatRealTime || ReferenceEquals(turn, CurrentTurn)))
                {
                    var reorder = new JObject();
                    moving["reorder"] = reorder;
                    yield return CombatCell(a, enemy, counter, swings, reorder);
                }
                else moving["reorderNotGiven"] = a.HasStandardAction() ? "the turn changed" : "no standard action left";
            }

            if (combatRealTime) yield break;
            // 4 · The turn's move action spent through play, the standard action kept: an out-of-range click, then the second
            // opponent in range on the same turn.
            yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
            var spent = new JObject();
            cells["spent"] = spent;
            if (turn?.Unit != a) yield break;
            yield return CombatSpend(a, turn, right, spent);
            yield return CombatPlace(a, enemy, range + 1.5f, right, spent, "spent");
            spent["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
            yield return CombatCell(a, enemy, counter, swings, spent);
            if (ReferenceEquals(turn, CurrentTurn) && (int?)spent["intendedCasts"] == 0)
            {
                var next = new JObject();
                spent["next"] = next;
                yield return CombatPlace(a, second, Math.Max(1.5f, range - 1.5f), -right, next, "spent next");
                yield return CombatCell(a, second, counter, swings, next);
            }

            // 5, 6 · Codex R1-F2: the boundary. The move action spent down to about 1 m (left measured), then the opponent put on a
            // straight, level line at exactly the approach radius plus that remainder less 0.3 m (affordable: pursuit preserved)
            // and, on the next turn, plus 0.03 m (inside the up-front tolerance: the approach must stop where the move action ends,
            // keeping the standard action); after the stop another opponent in range on the same turn.
            foreach (float margin in new[] { -.3f, .03f })
            {
                yield return CombatNext(a, turn, t => { turn = t; turnFound(t); });
                var boundary = new JObject { ["margin"] = margin };
                cells[margin < 0f ? "boundary pursuit" : "boundary stop"] = boundary;
                if (turn?.Unit != a) continue;
                // r2-6 (20261229T094812Z): the flyer had drifted beside the zones and no exact line was found; home first.
                yield return CombatGoHome(a, boundary);
                yield return CombatSpend(a, turn, right, boundary, 1f);
                yield return PlaceExact(a, enemy, range, MoveActionLeft(a) + margin, right, boundary);
                yield return CombatCell(a, enemy, counter, swings, boundary);
                if (margin > 0f && ReferenceEquals(turn, CurrentTurn) && (int?)boundary["intendedCasts"] == 0)
                {
                    var next = new JObject();
                    boundary["next"] = next;
                    yield return CombatPlace(a, second, Math.Max(1.5f, range - 1.5f), -right, next, "boundary next");
                    yield return CombatCell(a, second, counter, swings, next);
                }
            }
        }

        // The opponent put on a level line from the unit at exactly the approach radius plus `beyond` (test setup, not snapped to
        // the navmesh, so the travel the approach needs is known to the millimetre); the bearings are tried in turn until the
        // line is level (0.1 m), open to the sky, clear of zones and the pointer sees the body.
        private IEnumerator PlaceExact(UnitEntityData a, UnitEntityData target, float radius, float beyond, Vector3 right, JObject row)
        {
            var tries = new JArray();
            row["placement"] = tries;
            row["beyondRadius"] = beyond;
            row["moveActionLeftAtPlacement"] = MoveActionLeft(a);
            for (int k = 0; k < 12; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 30f, 0f) * right;
                Vector3 p = a.Position + dir * (radius + beyond);
                if (!Physics.Raycast(new Vector3(p.x, a.Position.y + 3f, p.z), Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) { tries.Add(new JArray(k * 30, "no ground")); continue; }
                p = floor.point;
                // Codex R2-F2: the original 0.1 m ground step; a placement that finds none is not shown (r2-4 and r2-6's relaxed
                // readings are retained in the records).
                bool level = Math.Abs(p.y - GroundOf(a).y) < .1f, sky = true, zoneFree = true;
                for (float f = .1f; f <= 1f && sky; f += .15f) sky = !Physics.Raycast(Vector3.Lerp(GroundOf(a), p, f) + Vector3.up * .3f, Vector3.up, 6f, NativeProbe.GroundMask);
                for (float f = 0f; f <= 1.1f && zoneFree; f += .05f) zoneFree = !InsideActiveZone(GroundOf(a) + (p - GroundOf(a)) * f, CombatRules.LineBuffer);
                if (!level || !sky || !zoneFree) { tries.Add(new JArray(k * 30, level, sky, zoneFree)); continue; }
                target.Position = p;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + p) * .5f);
                yield return Seconds(.5f);
                bool seen = UnitUnderPointer(target, out Vector2 _, null);
                tries.Add(new JArray(k * 30, seen ? "seen" : "hidden"));
                if (!seen) continue;
                row["placed"] = true;
                row["bearing"] = k * 30;
                row["travelNeeded"] = new Vector2(target.Position.x - a.Position.x, target.Position.z - a.Position.z).magnitude - radius;
                row["targetGroundStep"] = p.y - GroundOf(a).y;
                yield break;
            }
            row["placed"] = false;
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

        // The fight's home point (the flyer's ground where the fight opened), where each keyed placement starts.
        private Vector3? combatHome;

        // Codex R1-F4: the bearing each cell's opponent was placed on, chosen by the first actor (the walker with Flight
        // disabled) and reused by the others, so paired cells share their geometry; reset per scenario.
        private readonly Dictionary<string, int> combatBearings = new Dictionary<string, int>();

        // The actor put back at the fight's home point before a keyed cell (see CombatPlace).
        private IEnumerator CombatGoHome(UnitEntityData a, JObject row)
        {
            // r2-5: in real time the party AI re-issues the automatic ability right after the Stop, so the actor's AI is held
            // for the stand-down and the return (test setup) and restored before the cell's click.
            bool brainBefore = a.IsBrainActive;
            if (combatHome.HasValue && combatRealTime) a.IsBrainActive = false;
            if (combatHome.HasValue && !a.Commands.Empty)
            {
                Game.Instance.UI.SelectionManager.Stop();
                for (float w = 0f; w < 2f && !a.Commands.Empty; w += .1f) yield return Seconds(.1f);
                row["stoppedForHome"] = a.Commands.Empty;
            }
            // r2-5 (20261229T085221Z): after a 7.7 m scripted return of the airborne flyer in real time, its approaches were
            // refused ("cannot verify the supporting floor here"; the same return in Fly-spell real time and in turn-based
            // combat was followed by ordinary approaches). In real time, where movement costs nothing, the airborne flyer flies
            // home on a player's ground order instead, so no scripted placement precedes its cells.
            if (combatHome.HasValue && a.Commands.Empty && combatRealTime && product.OwnedAltitude(a).HasValue)
            {
                Vector3 toHome = combatHome.Value - GroundOf(a);
                toHome.y = 0f;
                if (toHome.magnitude > .3f) yield return CombatGroundOrder(a, toHome, toHome.magnitude, row, "homeFlight");
                row["homeReturn"] = HorizontalDistance(combatHome.Value, GroundOf(a));
            }
            else if (combatHome.HasValue && a.Commands.Empty)
            {
                Vector3 delta = combatHome.Value - GroundOf(a);
                float heightBefore = product.OwnedAltitude(a) ?? 0f;
                if (delta.To2D().magnitude > .05f)
                {
                    a.Position = a.Position + delta;
                    yield return Seconds(.5f);
                }
                row["homeReturn"] = delta.To2D().magnitude;
                row["homeHeightKept"] = Math.Abs((product.OwnedAltitude(a) ?? 0f) - heightBefore) < .02f;
            }
            if (combatRealTime) a.IsBrainActive = brainBefore;
        }

        // The opponent put `metres` from the unit (centre to centre, test setup) on a bearing with open sky along the way, the
        // navmesh reaching that far, clear of script zones and the game's pointer seeing its body; each bearing tried is
        // recorded. With `cellKey` the first placement of that cell fixes its bearing and later actors try only that one.
        private IEnumerator CombatPlace(UnitEntityData a, UnitEntityData target, float metres, Vector3 right, JObject row, string cellKey = null)
        {
            // r2-3 (20261229T073848Z): the actors drifted several metres over the cells and the site's ground undulates, so paired
            // cells landed on different bearings and slopes. Before a keyed placement the actor is put back at the fight's home
            // point (test setup: a scripted placement, which Flight keeps at its height and does not treat as a teleport, as
            // s16-teleport's control shows), so every actor starts each cell from the same point.
            // r2-4 (20261229T082531Z): in real time the unit still held a command after the stand-down, so the return never ran;
            // the game's Stop is given first.
            if (cellKey != null) yield return CombatGoHome(a, row);
            var tries = new JArray();
            row["placement"] = tries;
            row["placedFor"] = metres;
            bool fixedBearing = cellKey != null && combatBearings.ContainsKey(cellKey);
            // The first actor's bearing first; where the actor's own position takes it off the walkable ground, the others in turn
            // (comparable only when both lines are level: CombatRules.MatchedGeometry).
            int first = fixedBearing ? combatBearings[cellKey] : 0;
            for (int k = 0; k < 12; k++)
            {
                int bearing = (first + k * 30) % 360;
                Vector3 p = GroundOf(a) + Quaternion.Euler(0f, bearing, 0f) * right * metres;
                if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) p = floor.point;
                Vector3 node = ObstacleAnalyzer.GetNearestNode(p).clampedPosition;
                bool sky = true;
                for (float f = .1f; f <= 1f && sky; f += .15f)
                    sky = !Physics.Raycast(Vector3.Lerp(GroundOf(a), node, f) + Vector3.up * .3f, Vector3.up, 6f, NativeProbe.GroundMask);
                float off = HorizontalDistance(node, GroundOf(a));
                bool zoneFree = true;
                for (float f = 0f; f <= 1.2f && zoneFree; f += .05f)
                    zoneFree = !InsideActiveZone(GroundOf(a) + (node - GroundOf(a)) * f, CombatRules.LineBuffer);
                if (!sky || !zoneFree || Math.Abs(off - metres) > .4f) { tries.Add(new JArray(bearing, Math.Round(off, 2), sky, zoneFree ? "rejected" : "crosses a script zone")); continue; }
                target.Position = node;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + node) * .5f);
                yield return Seconds(.5f);
                bool seen = UnitUnderPointer(target, out Vector2 _, null);
                tries.Add(new JArray(bearing, Math.Round(off, 2), sky, seen ? "seen" : "hidden"));
                if (!seen) continue;
                row["placed"] = true;
                row["bearing"] = bearing;
                row["bearingMatched"] = fixedBearing && bearing == first;
                float lo = float.MaxValue, hi = float.MinValue;
                for (float f = 0f; f <= 1f; f += .1f)
                {
                    Vector3 q = Vector3.Lerp(GroundOf(a), node, f);
                    if (Physics.Raycast(q + Vector3.up * 3f, Vector3.down, out RaycastHit g, 6f, NativeProbe.GroundMask)) { lo = Math.Min(lo, g.point.y); hi = Math.Max(hi, g.point.y); }
                }
                row["lineSpan"] = hi >= lo ? hi - lo : 99f;
                row["actorAt"] = new JArray(Math.Round(a.Position.x, 2), Math.Round(a.Position.z, 2));
                row["targetAt"] = new JArray(Math.Round(node.x, 2), Math.Round(node.z, 2));
                row["placedSight"] = a.HasLOS(target);
                if (cellKey != null && !fixedBearing) combatBearings[cellKey] = bearing;
                yield break;
            }
            row["placed"] = false;
        }

        // One player's click on the target and what follows, the chain recorded from the click: turn and balances before, the
        // default ability, range and sight, the press and release through the game's pointer with the unit's commands at each,
        // the command the click issued (type, ability, target), every standard command seen during the cell, the commands issued
        // with their callers, interruptions with their owners, any cutscene lock or script zone entry, the height band through
        // the approach, and at the cast its distance and sight; then the casts, travel, balances, height and Flight's message.
        // `midway` runs once the unit has travelled 0.3 m (the target's displacement recorded); `pauseMidway` pauses the game
        // there for two real seconds. Codex R1-F5: a pointer that finds no unit clicks nothing (no handler stand-in).
        private IEnumerator CombatCell(UnitEntityData a, UnitEntityData target, CastCounter counter, AttackCounter swings, JObject row,
            Action midway = null, bool pauseMidway = false)
        {
            // r2-2 (20261229T070328Z): a cell whose placement failed ran on the opponent's earlier position; it is skipped.
            if (row["placed"] != null && (bool?)row["placed"] != true)
            {
                row["skipped"] = "the opponent was not placed";
                yield break;
            }
            TurnController turn = combatRealTime ? null : CurrentTurn;
            row["ownTurn"] = combatRealTime ? Game.Instance.Player.IsInCombat : turn?.Unit == a;
            row["turn"] = turn == null ? null : turn.Unit?.CharacterName + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(turn);
            counter.Spell = a.AutoUseAbility?.Blueprint;
            counter.Target = target;
            int casts = counter.Casts, attacks = swings.Attacks, intended = counter.Intended, attempts = counter.Attempts;
            row["flightActive"] = product.Active;
            row["airborne"] = product.OwnedAltitude(a).HasValue;
            row["heightBefore"] = product.OwnedAltitude(a);
            row["defaultAbility"] = a.AutoUseAbility?.Blueprint?.name;
            row["target"] = target.CharacterName + "#" + target.UniqueId.Substring(0, Math.Min(8, target.UniqueId.Length));
            row["targetId"] = target.UniqueId;
            row["hostile"] = target.IsPlayersEnemy;
            row["targetAlive"] = !target.Descriptor.State.IsDead;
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
            FormationProbe.Orders.Clear();
            int zonesBefore = zoneWatch.Rows.Count;
            Vector3 start = a.Position;
            int clickFrame = Time.frameCount;
            var tries = new JArray();
            row["pointerTries"] = tries;
            if (!UnitUnderPointer(target, out Vector2 at, tries))
            {
                Focus(target);
                yield return Seconds(.4f);
            }
            bool under = UnitUnderPointer(target, out at, tries);
            row["targetUnderPointer"] = under;
            if (!under)
            {
                row["inputKind"] = "none: the game's pointer found no unit there (not clicked)";
                yield break;
            }
            row["inputKind"] = "player's click through the game's pointer";
            yield return PlayerClickAt(at, .4f, row, phase =>
            {
                row["commandsAt" + (phase == "press" ? "Press" : "Release")] = CommandsOf(a);
                if (phase == "release") row["releaseFrame"] = Time.frameCount;
            });
            row["commandsAfterClick"] = CommandsOf(a);
            // The order the click dispatched (the first real ability or attack dispatch for the unit since the press), as
            // "Type|ability|target id"; null when the click dispatched none.
            string firstOrder = FormationProbe.Orders.FirstOrDefault(o => o.Split('|').Length > 4 && o.Split('|')[1] == a.UniqueId);
            row["issuedStandard"] = firstOrder == null ? null : string.Join("|", firstOrder.Split('|').Skip(2).Take(3).ToArray());
            var standardsSeen = new HashSet<string>();
            float begun = Time.realtimeSinceStartup;
            bool midDone = false;
            float? resumedAt = null;
            float minHeight = float.MaxValue, maxHeight = float.MinValue;
            while (Time.realtimeSinceStartup < begun + 14f && counter.Casts == casts && swings.Attacks == attacks && (turn == null || ReferenceEquals(turn, CurrentTurn)))
            {
                yield return null;
                float? h = product.OwnedAltitude(a);
                if (h.HasValue) { minHeight = Math.Min(minHeight, h.Value); maxHeight = Math.Max(maxHeight, h.Value); }
                string std = StandardOf(a);
                if (std != null) standardsSeen.Add(std);
                float moved = (a.Position - start).To2D().magnitude;
                if (!midDone && (midway != null || pauseMidway) && moved >= .3f)
                {
                    midDone = true;
                    row["shiftAt"] = moved;
                    row["shiftFrame"] = Time.frameCount - clickFrame;
                    row["commandsAtShift"] = CommandsOf(a);
                    row["targetDistanceAtShift"] = a.DistanceTo(target);
                    Vector3 targetBefore = target.Position;
                    midway?.Invoke();
                    row["targetShift"] = HorizontalDistance(targetBefore, target.Position);
                    if (pauseMidway)
                    {
                        combatPause.Record(Game.Instance.IsPaused, true);
                        Game.Instance.IsPaused = true;
                        Vector3 held = a.Position;
                        int castsBefore = counter.Casts;
                        bool throughout = true;
                        for (float w = 0f; w < 2f; w += .1f)
                        {
                            yield return SecondsRealtime(.1f);
                            throughout &= Game.Instance.IsPaused;
                        }
                        row["movedWhilePaused"] = (a.Position - held).To2D().magnitude;
                        row["castsWhilePaused"] = counter.Casts - castsBefore;
                        row["pausedThroughout"] = throughout;
                        Game.Instance.IsPaused = false;
                        combatPause.Settled();
                        resumedAt = Time.realtimeSinceStartup;
                    }
                }
                // cand-1 (20261229T050344Z): Flight's message shows for a few seconds; the first new one is caught as it appears.
                string shown = product.PlayerMessage;
                if (row["messageSeen"] == null && !string.IsNullOrEmpty(shown) && shown != (string)row["messageBefore"]) row["messageSeen"] = shown;
                if (a.Commands.Empty && Time.realtimeSinceStartup > begun + 3f) break;
            }
            // Codex R1-F6: the cast's own moment, read in the frame the loop saw it.
            if (counter.Casts != casts || swings.Attacks != attacks)
            {
                float actedAt = Time.realtimeSinceStartup;
                row["distanceAtAct"] = a.DistanceTo(target);
                row["sightAtAct"] = a.HasLOS(target);
                row["heightAtAct"] = product.OwnedAltitude(a);
                row["actedAfterResume"] = !pauseMidway || (resumedAt.HasValue && actedAt >= resumedAt.Value);
            }
            for (float w = 0f; w < 1.5f; w += .1f)
            {
                yield return Seconds(.1f);
                string late = product.PlayerMessage;
                if (row["messageSeen"] == null && !string.IsNullOrEmpty(late) && late != (string)row["messageBefore"]) row["messageSeen"] = late;
                string std = StandardOf(a);
                if (std != null) standardsSeen.Add(std);
            }
            row["standardsSeen"] = new JArray(standardsSeen.Cast<object>().ToArray());
            row["minHeight"] = minHeight == float.MaxValue ? (float?)null : minHeight;
            row["maxHeight"] = maxHeight == float.MinValue ? (float?)null : maxHeight;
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
            row["actorEnd"] = new JArray(Math.Round(a.Position.x, 2), Math.Round(a.Position.z, 2));
            row["commandsEnd"] = CommandsOf(a);
            row["message"] = (string)row["messageSeen"] ?? product.PlayerMessage;
            row["messageNew"] = row["messageSeen"] != null;
            row["events"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            row["spentApproachesRefused"] = product.Optional("SpentApproachesRefused") is int refused ? (int?)refused : null;
            row["spentApproachesStopped"] = product.Optional("SpentApproachesStopped") is int stopped ? (int?)stopped : null;
            row["floorStopNoticesRepeated"] = product.Optional("FloorStopNoticesRepeated") is int repeated ? (int?)repeated : null;
            // The issued commands for the unit (frame|type#id|move target|selection|caller), and every interruption with its caller.
            string uid = a.UniqueId;
            row["issued"] = new JArray(FormationProbe.Runs.Where(r => r.Contains("|" + uid + "|")).Select(r => (object)r.Replace("|" + uid + "|", "|")).ToArray());
            row["orders"] = new JArray(FormationProbe.Orders.Where(r => r.Contains("|" + uid + "|")).Select(r => (object)r.Replace("|" + uid + "|", "|")).ToArray());
            row["interruptions"] = new JArray(FormationProbe.Events.Where(e => !e.Contains(" cutscene lock ")).Cast<object>().ToArray());
            row["cutsceneLocks"] = new JArray(FormationProbe.Events.Where(e => e.Contains(" cutscene lock True")).Cast<object>().ToArray());
            row["zoneEntries"] = new JArray(zoneWatch.Rows.Skip(zonesBefore).Cast<object>().ToArray());
        }

        // The enemy moved 1 m farther from the unit: straight away, or at up to 45 degrees off where the navmesh clamps the straight
        // point short (r2-5, 20261229T091445Z: a clamped shift of 0.74 m).
        private static void CombatMoveAway(UnitEntityData a, UnitEntityData enemy)
        {
            Vector3 away = enemy.Position - a.Position;
            away.y = 0f;
            away.Normalize();
            Vector3 from = enemy.Position;
            foreach (float turn in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f })
            {
                Vector3 p = ObstacleAnalyzer.GetNearestNode(from + Quaternion.Euler(0f, turn, 0f) * away).clampedPosition;
                if (HorizontalDistance(p, from) >= .95f && HorizontalDistance(p, a.Position) > HorizontalDistance(from, a.Position) + .5f)
                {
                    enemy.Position = p;
                    return;
                }
            }
            enemy.Position = ObstacleAnalyzer.GetNearestNode(from + away).clampedPosition;
        }

        // The unit's standard command as "Type|ability|target" (null with none): what a click issued.
        private static string StandardOf(UnitEntityData a)
        {
            UnitCommand standard = a.Commands.Standard;
            if (standard == null || standard.IsFinished) return null;
            string ability = standard is Kingmaker.UnitLogic.Commands.UnitUseAbility use ? use.Spell?.Blueprint?.name : null;
            return standard.GetType().Name + "|" + (ability ?? "-") + "|" + (standard.TargetUnit?.UniqueId ?? "-");
        }

        // Codex R1-F13: the pause, auto-use ability and selected ability this scenario set, restored at cleanup only while they
        // still hold the scenario's value.
        private readonly HarnessChange<bool> combatPause = new HarnessChange<bool>();
        private readonly HarnessChange<Kingmaker.UnitLogic.Abilities.AbilityData> combatAutoUse = new HarnessChange<Kingmaker.UnitLogic.Abilities.AbilityData>();
        private readonly HarnessChange<Kingmaker.UnitLogic.Abilities.AbilityData> combatSelectedAbility = new HarnessChange<Kingmaker.UnitLogic.Abilities.AbilityData>();

        // The move action's own travel left (m): the game counts travel past it as a second move, which takes the standard action.
        private static float MoveActionLeft(UnitEntityData a) => Math.Max(0f, 3f - a.CombatState.Cooldown.MoveAction) * a.CurrentSpeedMps;

        // The turn's move action spent through play (test setup): a player's ground order through the game's pointer to the move
        // action's travel left, watched until the unit stops; repeated on other bearings while more than 0.1 m of the move
        // action is left and the standard action is held.
        private IEnumerator CombatSpend(UnitEntityData a, TurnController turn, Vector3 right, JObject row, float leave = .06f)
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
            // r2-4 (20261229T082852Z): the boundary cells stop near their 1 m target; an ordinary spend goes on under CombatRules.SpentLeft.
            float stopAt = leave < CombatRules.SpentLeft ? CombatRules.SpentLeft : leave + .25f;
            for (int k = 0; k < 10 && MoveActionLeft(a) >= stopAt && a.HasStandardAction() && ReferenceEquals(turn, CurrentTurn); k++)
            {
                float leftBefore = MoveActionLeft(a);
                // cand-3 (20261229T054811Z): a 6.06 m order with 6.113 m left was charged past it (the final tick varies); a later
                // order leaves 0.075 m (under CombatRules.SpentLeft, above that overshoot).
                // r2-5 (20261229T085558Z): a 0.2 m order with 0.14 m left moved nothing; near the end an order asks for the remainder
                // less 4 cm (at least 5 cm), and the bearings turn in 45 degree steps past units in the way.
                // r2-6 (20261229T094812Z): a Fly-spell order of 5.99 m with 6.071 m left was charged past it, and r2-7 (20261229T101225Z
                // ..105737Z): orders of 0.26-0.42 m pointed at the actor's own body or the party beside it on screen and were not
                // clicked or did not move. The coarse orders leave about 1 m above the target and one fine order of about 1 m takes
                // the rest, leaving 5.5 cm.
                float reach = k == 0 ? Math.Min(leftBefore * .5f, Math.Max(.2f, leftBefore - leave - 1.3f))
                    : leftBefore - leave > 1.4f ? Math.Max(.2f, (leftBefore - leave - 1f) / costPerMetre)
                    : Math.Max(.05f, (leftBefore - Math.Max(leave, .055f)) / costPerMetre);
                Vector3 dir = -(Quaternion.Euler(0f, k * 45f, 0f) * right);
                bool zoneFree = true;
                for (float d = 0f; d <= 12f && zoneFree; d += .5f) zoneFree = !InsideActiveZone(GroundOf(a) + dir * d, CombatRules.LineBuffer);
                if (!zoneFree) { orders.Add(new JArray(k * 45, "crosses a script zone")); continue; }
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
                else if (sees != "ClickGroundHandler") { orders.Add(new JArray(k * 45, "pointer sees " + (sees ?? "nothing") + ": not clicked")); continue; }
                else yield return PlayerClickAt(screen, .4f, order);
                yield return Seconds(.5f);
                for (float w = 0f; w < 15f && ReferenceEquals(turn, CurrentTurn) && (a.View?.AgentASP?.IsReallyMoving == true || product.AimLegCount > 0); w += .1f)
                    yield return Seconds(.1f);
                yield return Seconds(.5f);
                float moved = (a.Position - from).To2D().magnitude;
                if (moved > .3f) costPerMetre = Math.Max(1f, (leftBefore - MoveActionLeft(a)) / moved);
                orders.Add(new JArray(k * 45, Math.Round(reach, 2), Math.Round(moved, 2), Math.Round(MoveActionLeft(a), 3), a.HasStandardAction(), product.PlayerMessage,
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

        // The verdicts: each actor's cells against the rules, the walker with Flight disabled as the counterfactual. Codex R1-F4
        // to F7, F9: a cell is credited only for a player's pointer click of the intended ability at the intended target by the
        // intended actor, on the geometry the walker's cell had, with the cast legal at its own moment.
        private void CombatVerdicts(JObject rows, float range)
        {
            JObject Cell(string actor, string cell) => rows[actor]?[cell] as JObject;
            int I(JToken c, string k) => (int?)c?[k] ?? -1;
            int? N(JToken c, string k) => (int?)c?[k];
            float F(JToken c, string k, float d) => (float?)c?[k] ?? d;
            bool B(JToken c, string k) => (bool?)c?[k] == true;
            string S(JToken c, string k) => (string)c?[k];
            float? Expected(string actor) => actor == "flyer" ? .5f : (float?)null;
            bool Order(string actor, JObject c) => c != null && CombatRules.PlayerOrderShown(S(c, "inputKind") == "player's click through the game's pointer", B(c, "flightActive"),
                actor != "walker off", B(c, "airborne"), actor == "flyer", S(c, "issuedStandard"), S(c, "defaultAbility"), S(c, "targetId"));
            bool Geometry(string actor, JObject c, JObject first) => actor == "walker off" ? c != null && B(c, "placed")
                : c != null && first != null && CombatRules.MatchedGeometry(N(c, "bearing"), N(first, "bearing"), F(c, "placedFor", 0f), F(first, "placedFor", -1f), B(c, "placedSight"), B(first, "placedSight"),
                    F(c, "lineSpan", 99f), F(first, "lineSpan", 99f));
            bool Legal(string actor, JObject c) => CombatRules.ExecutionLegal(I(c, "casts"), I(c, "castAttempts"), I(c, "intendedCasts"), (float?)c?["distanceAtAct"],
                F(c, "approachRadius", 0f), B(c, "sightAtAct"), (float?)c?["minHeight"], (float?)c?["maxHeight"], Expected(actor), c?["actedAfterResume"] == null || B(c, "actedAfterResume"),
                Math.Max(0, I(c, "castsWhilePaused")));
            JObject walkerMoving = Cell("walker off", "moving");
            foreach (string actor in new[] { "walker off", "walker on", "flyer" })
            {
                if (rows[actor] == null) continue;
                JObject inRange = Cell(actor, "in range"), approach = Cell(actor, "approach"), moving = Cell(actor, "moving"), spent = Cell(actor, "spent");
                CheckWhen(Geometry(actor, inRange, Cell("walker off", "in range")) && Order(actor, inRange), "the opponent in range on the walker's geometry, clicked through the pointer by the intended actor, the click issuing the default ability at it",
                    "combat " + actor + " in range: a click on an opponent in range casts the default ability once with no travel first, legally at the cast",
                    () => CombatRules.InRangeCast(B(inRange, "ownTurn"), B(inRange, "inRange"), I(inRange, "intendedCasts"), F(inRange, "moved", 9f)) && Legal(actor, inRange), inRange);
                CheckWhen(Geometry(actor, approach, Cell("walker off", "approach")) && Order(actor, approach), "the opponent 3 m beyond range on the walker's geometry, clicked through the pointer by the intended actor, the click issuing the default ability at it",
                    "combat " + actor + " approach: a click on an opponent 3 m beyond range approaches to legal range " + (actor == "flyer" ? "at its height " : "")
                    + "and casts once, legally at the cast" + (combatRealTime ? ", held through a two-second pause midway and cast after the resume" : ""),
                    () => CombatRules.ApproachCast(B(approach, "ownTurn"), !B(approach, "inRange"), I(approach, "intendedCasts"), F(approach, "moved", 0f),
                        F(approach, "finalDistance", 99f), F(approach, "approachRadius", 0f), (float?)approach["heightBefore"], (float?)approach["heightAfter"])
                        && Legal(actor, approach)
                        && (!combatRealTime || CombatRules.PauseHeld(B(approach, "pausedThroughout"), F(approach, "movedWhilePaused", 9f), I(approach, "intendedCasts"))), approach);
                if (actor != "walker off")
                {
                    JObject reorder = moving?["reorder"] as JObject, walkerReorder = walkerMoving?["reorder"] as JObject;
                    CheckWhen(Geometry(actor, moving, walkerMoving) && Order(actor, moving) && moving != null && CombatRules.MovingShown(B(moving, "ownTurn"), (float?)moving["shiftAt"])
                        && walkerMoving != null && CombatRules.MovingShown(B(walkerMoving, "ownTurn"), (float?)walkerMoving["shiftAt"])
                        && F(moving, "targetShift", 0f) >= .9f && F(walkerMoving, "targetShift", 0f) >= .9f,
                        "the opponent moved at least 0.9 m after 0.3 m of approach on the walker's geometry, for this actor and the walker with Flight disabled, each from a player's click",
                        "combat " + actor + " moving: an opponent moving away during the approach is cast at once, or, where the walker with Flight disabled did not cast either, both re-order and this actor's re-order casts once on the same turn and action"
                            + (actor == "flyer" ? ", the player told the target was out of range" : ""),
                        () => CombatRules.MovingVerdict(F(moving, "targetShift", 0f), I(walkerMoving, "intendedCasts"), N(walkerReorder, "intendedCasts"), F(walkerMoving, "moved", 0f),
                            I(moving, "intendedCasts"), N(reorder, "intendedCasts"), F(moving, "moved", 0f), reorder != null && B(reorder, "sameTurnAfter") && S(reorder, "turn") == S(moving, "turn"),
                            reorder != null && B(reorder, "standardBefore"), actor == "flyer", S(moving, "message"))
                            && (actor != "walker on" || CombatRules.GroundedMatches(I(walkerMoving, "intendedCasts"), F(walkerMoving, "moved", 0f), I(moving, "intendedCasts"), F(moving, "moved", 0f))), moving);
                }
                if (!combatRealTime && actor == "flyer")
                {
                    JObject pursuit = Cell(actor, "boundary pursuit"), stop = Cell(actor, "boundary stop");
                    CheckWhen(pursuit != null && B(pursuit, "placed") && Order(actor, pursuit) && F(pursuit, "travelNeeded", 9f) < F(pursuit, "moveActionLeft", 0f),
                        "the opponent placed so the approach needs 0.3 m less than the move action has left",
                        "combat flyer boundary pursuit: an approach the move action affords near its end runs and casts once, legally at the cast",
                        () => I(pursuit, "intendedCasts") == 1 && Legal(actor, pursuit) && B(pursuit, "sameTurnAfter"), pursuit);
                    JObject stopNext = stop?["next"] as JObject;
                    // Codex R3-F1: the narrow excess (more than 0.01 m and at most 0.05 m past the remainder), and for this up-front check no
                    // travel and a fresh refusal recorded; a longer-path stop on the way is a different control (r2-4).
                    float excess = F(stop, "travelNeeded", 0f) - F(stop, "moveActionLeft", 9f);
                    CheckWhen(stop != null && B(stop, "placed") && Order(actor, stop) && excess > .01f && excess <= .05f,
                        "the opponent placed so the approach needs 0.03 m more than the move action has left",
                        "combat flyer boundary stop: an approach needing 0.03 m more than the move action has left is refused before any travel past the remainder, nothing cast, the standard action kept, the reason given; another opponent in range on the same turn then gets one cast",
                        // r2-4 (20261229T081453Z): the flyer's path ran about 10% longer than the straight line, so the remainder check
                        // ("not enough movement left") stopped it 0.24 m before the move action's end; either reason protects the
                        // standard action, and both name movement.
                        () => I(stop, "intendedCasts") == 0 && B(stop, "standardAfter") && F(stop, "moved", 9f) < .05f
                            && Math.Abs(F(stop, "movementAfter", -9f) - F(stop, "movementBefore", 9f)) < .05f && B(stop, "messageNew")
                            && CombatRules.BoundaryReason(S(stop, "message")) && I(stopNext, "intendedCasts") == 1 && S(stopNext, "turn") == S(stop, "turn"), stop);
                }
                if (!combatRealTime && actor != "walker on")
                {
                    JObject manual = Cell(actor, "manual"), obstructed = Cell(actor, "obstructed"), ranged = Cell(actor, "ranged weapon");
                    JObject walkerObstructed = Cell("walker off", "obstructed");
                    CheckWhen(Geometry(actor, manual, Cell("walker off", "manual")) && Order(actor, manual) && S(manual, "selected") == S(manual, "defaultAbility"),
                        "Acid Splash chosen through the game's ability targeting, the opponent 3 m beyond range on the walker's geometry, clicked through the pointer",
                        "combat " + actor + " manual: Acid Splash chosen through the game's ability targeting on an opponent 3 m beyond range approaches to legal range and casts once, legally at the cast",
                        () => CombatRules.ApproachCast(B(manual, "ownTurn"), !B(manual, "inRange"), I(manual, "intendedCasts"), F(manual, "moved", 0f),
                            F(manual, "finalDistance", 99f), F(manual, "approachRadius", 0f), (float?)manual["heightBefore"], (float?)manual["heightAfter"]) && Legal(actor, manual), manual);
                    CheckWhen(ranged != null && B(ranged, "placed") && S(ranged, "inputKind") == "player's click through the game's pointer" && S(ranged, "weapon") == S(ranged, "blueprint")
                        && S(ranged, "issuedStandard") != null && S(ranged, "issuedStandard").StartsWith("UnitAttack|", StringComparison.Ordinal),
                        "a light crossbow equipped (test setup) and an opponent in its range, clicked through the pointer, the click issuing an attack",
                        "combat " + actor + " ranged weapon: an ordinary ranged weapon attacks an opponent in its range once with no travel" + (actor == "flyer" ? ", at its height" : ""),
                        () => I(ranged, "attacks") == 1 && F(ranged, "moved", 9f) < .3f && CombatRules.SameHeight((float?)ranged["heightBefore"], (float?)ranged["heightAfter"]), ranged);
                    if (actor == "flyer")
                        CheckWhen(obstructed != null && walkerObstructed != null && B(obstructed, "placed") && B(walkerObstructed, "placed") && !B(obstructed, "placedSight")
                            && !B(walkerObstructed, "placedSight") && Order(actor, obstructed) && Order("walker off", walkerObstructed),
                            "an opponent in range the pointer sees but neither the walker nor the flyer has a line of sight to, on the same geometry",
                            "combat flyer obstructed: on an obstructed opponent in range the flyer casts as often as the walker with Flight disabled, and never without sight at the cast",
                            () => I(obstructed, "intendedCasts") == I(walkerObstructed, "intendedCasts") && (I(obstructed, "intendedCasts") == 0 || B(obstructed, "sightAtAct")), obstructed);
                }
                if (!combatRealTime)
                {
                    JObject walkerSpent = Cell("walker off", "spent");
                    bool shown = spent != null && B(spent, "placed") && Order(actor, spent)
                        && CombatRules.SpentShown(B(spent, "sameTurn"), F(spent, "moveActionLeft", 9f), B(spent, "standardBefore"));
                    JObject walkerNext = walkerSpent?["next"] as JObject, next = spent?["next"] as JObject;
                    // The walker with Flight disabled is the engine's own outcome, recorded as the control (base-11: the approach
                    // took the standard action, nothing was cast, and the in-range target then got nothing).
                    if (actor == "walker on")
                        CheckWhen(shown && walkerSpent != null && CombatRules.SpentShown(B(walkerSpent, "sameTurn"), F(walkerSpent, "moveActionLeft", 9f), B(walkerSpent, "standardBefore"))
                            && Geometry(actor, spent, walkerSpent),
                            "the turn's move action spent through play with the standard action kept, for this actor and the walker with Flight disabled, on the walker's geometry",
                            "combat walker on spent: with no movement left a grounded walker with Flight active does what the walker with Flight disabled does (casts, travel, standard action, the in-range target)",
                            () => CombatRules.SpentGroundedMatches(I(walkerSpent, "intendedCasts"), F(walkerSpent, "moved", 0f), B(walkerSpent, "standardAfter"),
                                I(walkerNext, "intendedCasts"), I(spent, "intendedCasts"), F(spent, "moved", 9f), B(spent, "standardAfter"), I(next, "intendedCasts")), spent);
                    else if (actor == "flyer")
                        CheckWhen(shown && Geometry(actor, spent, walkerSpent), "the turn's move action spent through play with the standard action kept, on the walker's geometry",
                            "combat flyer spent: with no movement left an out-of-range click makes no approach, no cast and no loss and says it needs movement; another opponent in range on the same turn then gets one cast",
                            () => CombatRules.SpentRefusal(I(spent, "intendedCasts"), F(spent, "moved", 9f), B(spent, "standardAfter"), F(spent, "movementBefore", 9f),
                                F(spent, "movementAfter", -9f), B(spent, "messageNew"), I(next, "intendedCasts"), S(spent, "message"))
                                && CombatRules.SpentFollowUp(S(spent, "turn"), S(next, "turn"), S(spent, "targetId"), S(next, "targetId"), S(next, "inputKind") == "player's click through the game's pointer",
                                    B(next, "inRange"), B(next, "sight"), B(next, "standardBefore"), F(next, "moved", 9f), I(next, "intendedCasts")), spent);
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
