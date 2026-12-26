using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The owner's Q4 decision (b), 2026-12-26, `s17-walker-stop-open`: the player documents say the game counts the frame it
    /// takes to stop, as it does for a walker; this shows it once. Under open sky in turn-based combat, with Flight disabled,
    /// the caster on the ground is given three level moves of 2, 3 and 4.5 m with the game's own ground click on its turn.
    /// Each move's walked distance and the movement the turn was charged for it are recorded; the claim holds when the game
    /// charges a walker more than the distance it walked. Codex round 3 (R3-F3): each move is a player's click on the ground
    /// through the game's pointer, it must arrive, and the path actually walked is summed frame by frame, so a bent route's
    /// extra distance is excluded and only the charge over the walked path is read as the stopping frame.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator QualifyWalkerStop(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's ground click with Flight disabled, turn-based combat" };
            stages.Add(new JObject { ["label"] = "walker stop", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("walker stop", () => { if (!product.Active) product.SetEnabled(true); }));
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            activationChange.Record(product.Active, false);
            product.SetEnabled(false);
            yield return Seconds(1f);
            record["flightActive"] = product.Active;
            EnableTurnBased();
            // r2b (20261226T072733Z, 080620Z): no turn of the caster's came, unrecorded. The party's surprise window is waited
            // out before the enemy appears (R48), and the wait and every turn seen are recorded.
            yield return SurpriseActionsSettle(a, record);
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + forward * 12f);
            record["enemy"] = enemy != null;
            if (enemy != null)
            {
                enemy.IsBrainActive = false;
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                StartCombat(enemy, a);
                var wait = new JArray();
                record["combat"] = wait;
                yield return WaitForTurnBased(45f, wait);
            }
            TurnController turn = null;
            var turns = new JArray();
            record["turns"] = turns;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, found => seen = found);
                turns.Add(new JArray(round, seen?.Unit?.CharacterName, CurrentTurn?.Unit?.CharacterName, TurnBasedReady()));
                if (seen != null) turn = seen;
            }
            record["turnBased"] = TurnBasedReady();
            record["inCombat"] = a.IsInCombat;
            bool ready = !product.Active && TurnBasedReady() && turn?.Unit == a && ReferenceEquals(CurrentTurn, turn);
            Check("walker stop setup: the caster on the ground with Flight disabled, on its own turn in turn-based combat", ready, record);
            var moves = new JArray();
            record["moves"] = moves;
            if (ready)
            {
                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(.3f);
                foreach (float metres in new[] { 2f, 3f, 4.5f })
                {
                    var row = new JObject { ["asked"] = metres };
                    moves.Add(row);
                    Vector3 goal = GroundOf(a) - right * metres;
                    if (Physics.Raycast(goal + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) goal = floor.point;
                    goal = ObstacleAnalyzer.GetNearestNode(goal).clampedPosition;
                    Vector3 start = a.Position;
                    float before = turn.GetRemainingTime(), speed = a.CurrentSpeedMps;
                    Camera camera = Game.GetCamera();
                    Vector3 screen = camera.WorldToScreenPoint(goal);
                    bool onScreen = screen.z > 0f && camera.pixelRect.Contains(screen);
                    row["input"] = onScreen ? "player" : "none (the point is off screen)";
                    if (!onScreen) continue;
                    yield return PlayerClickAt(screen, .3f, row);
                    // The path walked, summed each frame from the press (a bent route walks more than its displacement).
                    float path = 0f, waited = 0f;
                    Vector3 last = start;
                    while (waited < 9f && (waited < .4f || a.View?.AgentASP?.IsReallyMoving == true))
                    {
                        yield return null;
                        waited += Time.unscaledDeltaTime;
                        path += (a.Position - last).To2D().magnitude;
                        last = a.Position;
                    }
                    for (float settle = 0f; settle < .5f; settle += Time.unscaledDeltaTime)
                    {
                        yield return null;
                        path += (a.Position - last).To2D().magnitude;
                        last = a.Position;
                    }
                    float walked = (a.Position - start).To2D().magnitude, charged = (before - turn.GetRemainingTime()) * speed;
                    row["walked"] = walked;
                    row["path"] = path;
                    row["charged"] = charged;
                    row["over"] = charged - walked;
                    row["overPath"] = charged - path;
                    row["speed"] = speed;
                    row["toGoal"] = (a.Position - goal).To2D().magnitude;
                    row["stillTurn"] = ReferenceEquals(turn, CurrentTurn);
                }
            }
            product.SetEnabled(activationChange.Before);
            if (product.Active == activationChange.Before) activationChange.Settled();
            if (enemy != null) yield return EndCombatHere(enemy);
            bool shown = ready && moves.Count == 3;
            foreach (JObject row in moves)
                shown &= (string)row["input"] == "player" && (string)row["hovered"]?["handler"] == nameof(ClickGroundHandler)
                    && row["stillTurn"] != null && (bool)row["stillTurn"] && (float)row["walked"] > 1f && (float)row["toGoal"] <= .3f
                    && (float)row["path"] - (float)row["walked"] <= .05f;
            CheckWhen(shown, "three level moves on the caster's own turn with Flight disabled, each a player's ground click through the game's pointer, arrived, on a nearly straight path",
                "walker stop: with Flight disabled the game charges a walker's level move more than the path it walked (its stopping frame)",
                () => { bool over = false; foreach (JObject row in moves) over |= (float)row["overPath"] > .005f; return over; }, record);
        }
    }
}
