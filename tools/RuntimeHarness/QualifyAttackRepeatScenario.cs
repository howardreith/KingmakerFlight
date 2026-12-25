using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 continuation (Pro review R31, owner item 4), `s17-attack-repeat-open`: the open-sky enemy click repeated in
    /// one launch. An airborne Wings flyer with Acid Splash as its default attack, the pilot and destination controls on, in
    /// turn-based combat; on each of its turns it is put back at its home point at 0.5 m with movement to spare, the enemy is
    /// placed out of range in a new direction, and the enemy is clicked through the game's own unit click handler. Each
    /// click records the approach as the game builds it (right after the click and on the frame the command starts): the
    /// command, whether it carries a forced path and where that path ends, where the turn-based path display's stored path
    /// ends, the approach point and radius, and the stale paths Flight cleared. A click that ends farther from the enemy than
    /// it started, or casts nothing, is named with its numbers. From continuation 2 (Pro review R45/R47) every click but one
    /// control is a player's, through the game's own pointer, and the game's behaviour is the same click by the caster on the
    /// ground with Flight disabled, direction by direction (rule 7): the flyer casts wherever that walker casts.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const int AttackRepeats = 20;

        private IEnumerator QualifyAttackRepeat(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "a player's click through the game's own pointer on an out-of-range enemy, auto-use Acid Splash, repeated", ["repeats"] = AttackRepeats };
            stages.Add(new JObject { ["label"] = "attack repeat", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("attack repeat", () =>
            {
                EventBus.Unsubscribe(counter);
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                try { a.AutoUseAbility = null; } catch (Exception) { }
            }));
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("attack repeat setup: the flight source", false, record); yield break; }
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(.5f);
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
            if (enemy == null) { Check("attack repeat setup: native opponent", false, record); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            bool ready = TurnBasedReady() && turn?.Unit == a && ReachedStep(a, .5f) && a.AutoUseAbility != null;
            record["setupState"] = new JObject { ["turnBased"] = TurnBasedReady(), ["actor"] = turn?.Unit?.CharacterName, ["height"] = product.OwnedAltitude(a),
                ["autoUse"] = a.AutoUseAbility?.Blueprint?.name };
            Check("attack repeat setup: an airborne flyer with Acid Splash as its default attack on its own turn", ready, record);
            if (!ready) yield break;

            // Directions around the home point: the enemy is placed out of range in each in turn.
            var directions = new[] { right, -right, forward, (right + forward).normalized, (-right + forward).normalized };
            var clicks = new JArray();
            record["clicks"] = clicks;
            int cast = 0, away = 0, nothing = 0, notShown = 0;
            for (int i = 0; i < AttackRepeats; i++)
            {
                var row = new JObject { ["i"] = i };
                clicks.Add(row);
                if (i > 0) yield return FlyerTurn(a, turn, found => turn = found);
                if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn))
                {
                    row["notShown"] = "the flyer's own turn did not start";
                    notShown++;
                    continue;
                }
                Select(a);
                yield return CombatPosition(a, turn, home, .5f);
                Vector3 place = home + directions[i % directions.Length] * 16f;
                if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                enemy.Position = place;
                yield return Seconds(.5f);
                float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                row["approachRadius"] = range;
                row["startDistance"] = a.DistanceTo(enemy);
                row["height"] = product.OwnedAltitude(a);
                row["standardBefore"] = a.HasStandardAction();
                if (!ReachedStep(a, .5f) || !a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f)
                {
                    row["notShown"] = "an airborne flyer at 0.5 m with its standard action and the enemy out of range";
                    notShown++;
                    continue;
                }
                yield return AttackRepeatClick(a, enemy, turn, counter, row, true);
                if (row["notShown"] != null) { notShown++; continue; }
                float startDistance = (float)row["startDistance"];
                bool castOnce = (int)row["casts"] == 1 && (float)row["finalDistance"] <= range + .25f;
                bool walkedAway = (float)row["finalDistance"] > startDistance + .5f || (float)row["farthest"] > startDistance + 1f;
                row["verdict"] = castOnce && !walkedAway ? "cast" : walkedAway ? "walked away" : "nothing cast";
                if (castOnce && !walkedAway) cast++;
                else if (walkedAway) away++;
                else nothing++;
            }

            record["summary"] = new JObject { ["cast"] = cast, ["walkedAway"] = away, ["nothingCast"] = nothing, ["notShown"] = notShown };

            // R31 control: the same clicks by the same caster on the ground (Flight on, not airborne), one per direction, each a
            // player's click (R47).
            var grounded = new JArray();
            record["grounded"] = grounded;
            int groundCast = 0, groundShown = 0;
            for (int i = 0; i < directions.Length; i++)
            {
                var row = new JObject { ["i"] = i };
                grounded.Add(row);
                yield return FlyerTurn(a, turn, found => turn = found);
                // s17-h8 (20261225T124246Z): the landing was asked outside the caster's own turn and refused ("altitude changes
                // only on this character's own turn"), so no grounded click was shown. Asked on its turn, and waited for.
                if (turn?.Unit == a && ReferenceEquals(turn, CurrentTurn) && product.OwnedAltitude(a).HasValue)
                {
                    Outcome(a, "land", record, "landing");
                    for (float waited = 0f; waited < 3f && product.OwnedAltitude(a).HasValue; waited += .2f) yield return Seconds(.2f);
                }
                if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn) || product.OwnedAltitude(a).HasValue)
                {
                    row["notShown"] = "the caster's own turn on the ground did not start";
                    continue;
                }
                Select(a);
                SetRemainingMetres(a, turn, 12f);
                a.Position = home;
                yield return Seconds(.5f);
                Vector3 place = home + directions[i] * 16f;
                if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                enemy.Position = place;
                yield return Seconds(.5f);
                float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                row["approachRadius"] = range;
                row["startDistance"] = a.DistanceTo(enemy);
                if (!a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f)
                {
                    row["notShown"] = "a grounded caster with its standard action and the enemy out of range";
                    continue;
                }
                yield return AttackRepeatClick(a, enemy, turn, counter, row, true);
                if (row["notShown"] != null) continue;
                groundShown++;
                if ((int)row["casts"] == 1) groundCast++;
            }
            record["groundedSummary"] = new JObject { ["cast"] = groundCast, ["shown"] = groundShown };
            Check("attack repeat away: no enemy click walks the flyer away from the enemy", away == 0 && notShown < AttackRepeats, record["summary"]);
            // R31: a click that cast nothing tells the flyer's player why (the game's own approach ended short of a cast).
            int silent = clicks.Count(c => (string)c["verdict"] == "nothing cast" && !(((string)c["message"]) ?? "").Contains("was not used"));
            record["silentNothingCast"] = silent;
            CheckWhen(nothing > 0, "a click that cast nothing", "attack repeat told: every click that cast nothing tells the player why",
                () => silent == 0, record["summary"]);

            // Continuation 2 (Pro review R45): controls that change one thing each, one click per direction, recorded as above.
            // The walker with Flight disabled, and a player's click through the game's own pointer (R47: the game's hover and
            // path display follow it), against the lab's click; the flyer at 3 m against 0.5 m.
            var controls = new JObject();
            record["controls"] = controls;
            IEnumerator Control(string label, bool airborne, float height, bool player)
            {
                var rows = new JArray();
                controls[label] = rows;
                int castCount = 0, shown = 0;
                for (int i = 0; i < directions.Length; i++)
                {
                    var row = new JObject { ["i"] = i };
                    rows.Add(row);
                    yield return FlyerTurn(a, turn, found => turn = found);
                    if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn) || product.OwnedAltitude(a).HasValue != airborne)
                    {
                        row["notShown"] = "the caster's own turn, " + (airborne ? "airborne" : "on the ground");
                        continue;
                    }
                    Select(a);
                    if (airborne)
                    {
                        // s17-h8 (20261225T124246Z): the climb to 3 m is a steep climb with a Fly check; a failed check locked steep
                        // climbs for the turn and no click at 3 m was shown. The die is fixed at 20 for the climb only.
                        bool dice = height > 1f && ForcedDice.Install(harmony);
                        if (dice) ForcedDice.Always = 20;
                        yield return CombatPosition(a, turn, home, height);
                        // A climb of 2.5 m takes longer than CombatPosition waits: asked again and waited for, up to 4 s.
                        for (float waited = 0f; waited < 4f && !ReachedStep(a, height); waited += .2f)
                        {
                            if (waited == 0f) row["heightOrder"] = product.TrySetAltitude(a, height) ?? "ok";
                            yield return Seconds(.2f);
                        }
                        // Left installed with no value set (the game's own roll); the scenario's teardown unpatches it.
                        if (dice) ForcedDice.Always = null;
                        SetRemainingMetres(a, turn, 12f);
                        yield return Seconds(.3f);
                    }
                    else
                    {
                        SetRemainingMetres(a, turn, 12f);
                        a.Position = home;
                        yield return Seconds(.5f);
                    }
                    Vector3 place = home + directions[i] * 16f;
                    if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                    enemy.Position = place;
                    yield return Seconds(.5f);
                    float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                    row["approachRadius"] = range;
                    row["startDistance"] = a.DistanceTo(enemy);
                    row["height"] = product.OwnedAltitude(a);
                    if (!a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f
                        || (airborne && !ReachedStep(a, height)))
                    {
                        row["notShown"] = "the caster with its standard action, the enemy out of range" + (airborne ? ", at " + height.ToString("0.0") + " m" : "");
                        continue;
                    }
                    yield return AttackRepeatClick(a, enemy, turn, counter, row, player);
                    if (row["notShown"] != null) continue;
                    shown++;
                    if ((int?)row["casts"] == 1) castCount++;
                }
                controls[label + " · summary"] = new JObject { ["cast"] = castCount, ["shown"] = shown };
            }

            // Flight disabled: the game's own walker, the lab's click and a player's click (the grounded control above is the
            // walker with Flight on and a player's click; the main clicks are the flyer at 0.5 m with a player's click).
            activationChange.Record(product.Active, false);
            product.SetEnabled(false);
            yield return Seconds(1f);
            yield return Control("walker, Flight disabled, lab click", false, 0f, false);
            yield return Control("walker, Flight disabled, player's click", false, 0f, true);
            product.SetEnabled(activationChange.Before);
            if (product.Active == activationChange.Before) activationChange.Settled();
            yield return Seconds(1f);
            // Airborne again: a player's click at 3 m (the height alone changed from the main clicks).
            yield return FlyerTurn(a, turn, found => turn = found);
            if (turn?.Unit == a && ReferenceEquals(turn, CurrentTurn))
            {
                SetRemainingMetres(a, turn, 12f);
                Outcome(a, "ascend", controls, "takeoff");
                yield return Seconds(2f);
            }
            yield return Control("flyer 3 m, player's click", true, 3f, true);

            // Rule 7: the game's behaviour is the walker's with Flight disabled and a player's click, direction by direction.
            const string GameLabel = "walker, Flight disabled, player's click";
            var gameCasts = new bool?[directions.Length];
            foreach (JObject row in ((JArray)controls[GameLabel]).Cast<JObject>())
                if (row["notShown"] == null && row["casts"] != null) gameCasts[(int)row["i"]] = (int)row["casts"] == 1;
            bool gameShown = gameCasts.All(c => c.HasValue);
            // Clicks shown where the game's walker cast and this one did not.
            JArray Short(JArray rows) => new JArray(rows.Cast<JObject>().Where(row => row["notShown"] == null && row["casts"] != null
                && gameCasts[(int)row["i"] % directions.Length] == true && (int)row["casts"] != 1).Select(row => (int)row["i"]).Cast<object>().ToArray());
            var reference = new JObject
            {
                ["gameCasts"] = new JArray(gameCasts.Select(c => c.HasValue ? (JToken)c.Value : null).ToArray()),
                ["shortOpen"] = Short(clicks),
                ["shortGrounded"] = Short(grounded),
                ["shortHigh"] = Short((JArray)controls["flyer 3 m, player's click"]),
                ["labClick"] = controls["walker, Flight disabled, lab click · summary"],
                ["summary"] = record["summary"],
                ["groundedSummary"] = record["groundedSummary"],
                ["high"] = controls["flyer 3 m, player's click · summary"],
            };
            record["reference"] = reference;
            Check("attack repeat walker player: the control, the game's own walker (Flight disabled, a player's click) clicked in every direction; its casts are the reference",
                gameShown, reference);
            CheckWhen(gameShown && groundShown > 0, "the game's walker and the grounded clicks shown",
                "attack repeat grounded: the control, a player's click by the caster on the ground with Flight on casts wherever the game's walker casts",
                () => ((JArray)reference["shortGrounded"]).Count == 0, reference);
            CheckWhen(gameShown && notShown < AttackRepeats, "the game's walker and the flyer's clicks shown",
                "attack repeat open: every out-of-range enemy click by the flyer at 0.5 m (a player's click) approaches and casts wherever the game's walker casts (" + AttackRepeats + " clicks, one launch)",
                () => ((JArray)reference["shortOpen"]).Count == 0, reference);
            CheckWhen(gameShown && (int)((JObject)reference["high"])["shown"] > 0, "the game's walker and the flyer at 3 m shown",
                "attack repeat player: a player's click by the flyer at 3 m casts wherever the game's walker casts",
                () => ((JArray)reference["shortHigh"]).Count == 0, reference);
        }

        // One click and its approach, recorded as the game built it.
        private IEnumerator AttackRepeatClick(UnitEntityData a, UnitEntityData enemy, TurnController turn, CastCounter counter, JObject row, bool player = false)
        {
            int casts = counter.Casts;
            Vector3 start = a.Position;
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime(), startDistance = a.DistanceTo(enemy), farthest = startDistance;
            int stale = (int?)product.Optional("StaleApproachPathsCleared") ?? 0;
            if (player)
            {
                // R45/R47: the player's click, through the game's own pointer: hovered first (the game's path display follows
                // the pointer), then pressed and released on the enemy.
                row["click"] = "player";
                if (!UnitOnScreen(enemy, out Vector2 at))
                {
                    Focus(enemy);
                    yield return Seconds(.4f);
                }
                if (!UnitOnScreen(enemy, out at))
                {
                    row["notShown"] = "the enemy on screen for a player's click";
                    yield break;
                }
                yield return PlayerClickAt(at, .6f, row);
                row["clicked"] = a.Commands.Standard != null || a.Commands.Move != null;
            }
            else row["clicked"] = Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            row["atClick"] = ApproachRecord(a, enemy);
            UnitCommand clickedCommand = a.Commands.Standard ?? a.Commands.Move;
            bool started = false;
            float end = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < end && counter.Casts == casts && ReferenceEquals(turn, CurrentTurn))
            {
                yield return null;
                UnitCommand command = a.Commands.Standard ?? a.Commands.Move;
                if (!started && command != null && command.IsStarted)
                {
                    started = true;
                    row["atStart"] = ApproachRecord(a, enemy);
                }
                farthest = Math.Max(farthest, a.DistanceTo(enemy));
                if (a.Commands.Empty && Time.realtimeSinceStartup > end - 9f) break;
            }
            yield return Seconds(1.5f);
            row["casts"] = counter.Casts - casts;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["farthest"] = farthest;
            row["finalDistance"] = a.DistanceTo(enemy);
            // s17-i (20261224T160648Z): 16 of 20 clicks ended at the approach radius with nothing cast and the action spent;
            // the four that cast had the enemy lower than the flyer. The vertical separation at the end, and the distances.
            row["endRise"] = enemy.Position.y - a.Position.y;
            row["endAltitude"] = product.OwnedAltitude(a);
            row["endFlat"] = (a.Position - enemy.Position).To2D().magnitude;
            row["end3d"] = Vector3.Distance(a.Position + Vector3.up * (product.OwnedAltitude(a) ?? 0f), enemy.Position);
            row["spentMove"] = (before - turn.GetRemainingTime()) * speed;
            row["standardAfter"] = a.HasStandardAction();
            row["heightAfter"] = product.OwnedAltitude(a);
            row["stalePathsCleared"] = ((int?)product.Optional("StaleApproachPathsCleared") ?? 0) - stale;
            row["message"] = product.PlayerMessage;
            // How the click's own command ended (the message Flight owes the flyer's player depends on it).
            row["commandEnd"] = clickedCommand == null ? null : (JToken)(clickedCommand.GetType().Name + (clickedCommand.IsStarted ? " started" : " never started") + (clickedCommand.IsFinished ? ", finished " + clickedCommand.Result : ", not finished"));
            row["commandsAfter"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(" + c.Result + ")" : "")).Cast<object>().ToArray());
        }

        // The click's command as the game holds it: its type, forced path, approach point and radius, and the turn-based path
        // display's stored path for the flyer.
        private static JObject ApproachRecord(UnitEntityData a, UnitEntityData enemy)
        {
            UnitCommand command = a.Commands.Standard ?? a.Commands.Move;
            var row = new JObject { ["frame"] = Time.frameCount, ["position"] = a.Position.ToString("F2"), ["distance"] = a.DistanceTo(enemy) };
            if (command == null) { row["command"] = null; return row; }
            row["command"] = command.GetType().Name + (command.IsStarted ? " started" : "") + (command.AiAction != null ? " ai" : "");
            row["approach"] = command.ShouldUnitApproach;
            row["approachPoint"] = command.ApproachPoint.ToString("F2");
            row["approachRadius"] = command.ApproachRadius;
            var forced = command.ForcedPath?.vectorPath;
            row["forcedPath"] = forced == null ? null : (JToken)(forced.Count + " points, ends " + forced.Last().ToString("F2") + " at " + Math.Round((forced.Last() - enemy.Position).To2D().magnitude, 2) + " m from the enemy");
            var visualizer = Kingmaker.TurnBasedMode.PathVisualizer.Instance;
            var stored = visualizer == null || a.View == null ? null : visualizer.CurrentPathForUnit(a.View)?.vectorPath;
            row["storedPath"] = stored == null || stored.Count == 0 ? null : (JToken)(stored.Count + " points, ends " + stored.Last().ToString("F2") + " at " + Math.Round((stored.Last() - enemy.Position).To2D().magnitude, 2) + " m from the enemy");
            row["storedForApproach"] = visualizer == null || a.View == null || visualizer.CurrentPathForUnit(a.View) == null ? (JToken)null
                : visualizer.IsCurrentPathForPoint(a.Position, command.ApproachPoint, command.ApproachRadius);
            return row;
        }
    }
}
