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
                    // Codex round 4 (R3-F3): position (3D, so terrain counts) and debit at the press, then every frame from the
                    // first sample through the stop. What happened between the press and the first sample is the unobserved
                    // interval, recorded; the debit on the frames after the last movement is the stopping frame's.
                    Vector3 atPress = start;
                    float remainingAtPress = before;
                    yield return PlayerClickAt(screen, .3f, row, phase => { if (phase == "press") { atPress = a.Position; remainingAtPress = turn.GetRemainingTime(); } });
                    Vector3 last = a.Position;
                    float lastRemaining = turn.GetRemainingTime();
                    row["unobserved"] = new JObject { ["moved"] = (last - atPress).magnitude, ["debit"] = (remainingAtPress - lastRemaining) * speed,
                        ["fromStart"] = (atPress - start).magnitude, ["debitBeforePress"] = (before - remainingAtPress) * speed };
                    var frames = new JArray();
                    float path = (last - atPress).magnitude, waited = 0f, settle = 0f;
                    while (waited < 9.5f && settle < .5f)
                    {
                        yield return null;
                        waited += Time.unscaledDeltaTime;
                        float moved = (a.Position - last).magnitude, debit = (lastRemaining - turn.GetRemainingTime()) * speed;
                        frames.Add(new JArray(Time.frameCount, Math.Round(moved, 4), Math.Round(debit, 4)));
                        path += moved;
                        last = a.Position;
                        lastRemaining = turn.GetRemainingTime();
                        if (waited > .4f && a.View?.AgentASP?.IsReallyMoving != true) settle += Time.unscaledDeltaTime;
                    }
                    // The frames after the last one that moved: the stop. Their debit is the stopping frame's; the rest is the route's.
                    int lastMoving = -1;
                    for (int f = 0; f < frames.Count; f++) if ((float)frames[f][1] > .001f) lastMoving = f;
                    // Round 5: the stop is the first three frames after the last movement; debit later in the settling is not the
                    // stop's (lateDebit, recorded apart).
                    float stopDebit = 0f, lateDebit = 0f, routeDebit = (float)((JObject)row["unobserved"])["debit"];
                    for (int f = 0; f < frames.Count; f++)
                        if (f <= lastMoving) routeDebit += (float)frames[f][2];
                        else if (f <= lastMoving + 3) stopDebit += (float)frames[f][2];
                        else lateDebit += (float)frames[f][2];
                    row["lateDebit"] = lateDebit;
                    float walked = (a.Position - start).To2D().magnitude, charged = (before - turn.GetRemainingTime()) * speed;
                    row["frames"] = frames;
                    row["walked"] = walked;
                    row["path"] = path;
                    row["charged"] = charged;
                    row["routeDebit"] = routeDebit;
                    row["stopDebit"] = stopDebit;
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
                () => { bool over = false; foreach (JObject row in moves) over |= (float)row["overPath"] > .005f && (float)row["stopDebit"] >= (float)row["overPath"] - .002f
                    && (float)row["lateDebit"] <= .001f && Math.Abs((float)row["routeDebit"] - (float)row["path"]) <= .002f; return over; }, record);
        }
    }
}
