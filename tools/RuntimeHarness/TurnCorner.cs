using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // A real navmesh gap, with a turn budget. Exercise the destination
        // handler in both directions. Every observation ends before the
        // next independent test allowance is supplied.
        private IEnumerator TurnCorner(UnitEntityData a, TurnController turn, JObject record)
        {
            StartDestinationInput();
            PadMoves.Watch(a, harmony);
            var sample = new DestinationSample { Ui = true };
            AimInjector.Destination = sample;
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreCornerSurvey", () => RestoreNavmesh(terrain)));
            yield return SurveyTerrain(a, record, terrain);
            KeyValuePair<Vector3, Vector3>? corner = null;
            var attempts = new JArray();
            foreach (var pair in terrain.GapPairs.Take(4))
            {
                sample.Ui = true;
                yield return CombatPosition(a, turn, pair.Key, 0.5f);
                Focus(a);
                sample.Ground = pair.Value;
                sample.X += 40f;
                sample.Ui = false;
                yield return Seconds(0.7f);
                var points = product.AimPreviewRoute;
                attempts.Add(new JObject { ["label"] = product.AimLabel, ["points"] = (points?.Length ?? 0) / 3 });
                if (product.AimAllowed && points != null && points.Length >= 9 && RouteLength(points) < 10f)
                {
                    corner = pair;
                    break;
                }
            }

            Check("destination corner setup: a native detour with room for two vertical metres", corner.HasValue, attempts);
            if (!corner.HasValue) yield break;
            foreach (string kind in new[] { "up", "down", "stop", "waypoint" })
            {
                bool waypoint = kind == "waypoint";
                bool stop = kind == "stop" || waypoint, down = kind == "down";
                if (waypoint)
                {
                    // The previous independent Stop was already settled and
                    // measured. Restore the start before an exact leg-end Stop.
                    yield return CombatPosition(a, turn, corner.Value.Key, 0.5f);
                }
                float from = down ? 2.5f : 0.5f, to = down ? 0.5f : 2.5f;
                Vector3 end = down ? corner.Value.Key : corner.Value.Value;
                int orders = product.AimOrdersCommitted, moves = PadMoves.Count, legs = product.AimSegmentsIssued;
                int settlements = product.Settlements, rolls = product.PilotCheckCounts[0];
                SetRemainingMetres(a, turn, 12f);
                sample.Ui = false;
                sample.Ground = end;
                sample.X += 40f;
                yield return Seconds(0.7f);
                sample.Ctrl = true;
                for (int i = 0; i < 2; i++)
                {
                    sample.Wheel = down ? -1 : 1;
                    yield return Frames(3);
                }

                sample.Ctrl = false;
                yield return Frames(8);
                float budget = Balance(turn), quote = product.AimCostMetres ?? -1f;
                float[] path = product.AimPreviewRoute;
                int points = (path?.Length ?? 0) / 3;
                float length = points < 2 ? 0f : RouteLength(path);
                var data = new JObject { ["from"] = from, ["to"] = to, ["budget"] = budget, ["quote"] = quote,
                    ["path"] = path == null ? null : new JArray(path), ["points"] = points, ["length"] = length };
                bool ready = Forecast(data, budget, quote, false) && product.AimAllowed && product.AimPreviewDrawn
                    && points > 2 && Near(budget, 12f) && Near(quote, length + 2f) && ReachedStep(a, from)
                    && Near(product.AimTarget ?? -1f, to) && ReferenceEquals(turn, CurrentTurn)
                    && moves == PadMoves.Count && product.PilotCheckCounts[0] == rolls;
                Check("destination corner display: " + kind, ready, data);
                if (!ready) yield break;
                evidence.Shot("corner-" + kind);
                yield return Frames(4);

                // The middle leg can finish between the movement tick and
                // the poll. Aim for the exact interior point nearest halfway.
                float threshold = length * 0.5f;
                if (waypoint)
                    threshold = Enumerable.Range(1, points - 2)
                        .Select(i => RouteLength(path.Take((i + 1) * 3).ToArray()))
                        .OrderBy(s => Math.Abs(s - length * 0.5f)).First();
                data["threshold"] = threshold;
                Vector3 prev = a.Position;
                float travel = 0f, worst = 0f, last = from, change = 0f, stopHeight = -1f;
                bool continuous = true;
                var frames = new JArray();
                var interrupt = new JObject();
                sample.Mouse = true;
                for (float t = 0; t < 20f; t += Time.unscaledDeltaTime)
                {
                    yield return null;
                    float height = product.OwnedAltitude(a) ?? -1f;
                    float along = AlongRoute(path, a.Position);
                    float error = Mathf.Abs(height - Mathf.Lerp(from, to, along / length));
                    travel += (prev - a.Position).To2D().magnitude;
                    prev = a.Position;
                    change = Mathf.Max(change, Mathf.Abs(height - last));
                    worst = Mathf.Max(worst, error);
                    continuous &= (height - last) * (to - from) >= -0.001f && Near(a.FlyHeight, height);
                    last = height;
                    frames.Add(new JArray(Time.frameCount, along, travel, height, Balance(turn), PadMoves.Count - moves));
                    if (stop && stopHeight < 0f && along >= threshold - 0.0001f && product.AimDescentPending)
                    {
                        stopHeight = height;
                        interrupt["engineStep"] = a.HasMotionThisTick && a.LastMoveTime == Game.Instance.TimeController.GameTime;
                        interrupt["atStop"] = along;
                        interrupt["prior"] = AlongRoute(path, a.PreviousPosition);
                        interrupt["boundary"] = a.CurrentSpeedMps * Game.Instance.TimeController.DeltaTime + 0.01f;
                        interrupt["agentMoving"] = a.View.MovementAgent.IsReallyMoving;
                        interrupt["previousPoll"] = product.AimGlideState;
                        interrupt["time"] = turn.TimeMoved;
                        interrupt["spent"] = budget - Balance(turn);
                        Game.Instance.UI.SelectionManager.Stop();
                    }
                    if (product.Settlements != settlements) break;
                }

                sample.Ui = true;
                yield return Seconds(1f);
                float actual = product.OwnedAltitude(a) ?? -1f;
                float spend = budget - Balance(turn);
                int issued = product.AimSegmentsIssued - legs;
                float miss = (end - a.Position).To2D().magnitude;
                float alongEnd = AlongRoute(path, a.Position);
                var summary = new JObject
                {
                    ["orders"] = product.AimOrdersCommitted - orders, ["legs"] = issued, ["moves"] = PadMoves.Count - moves,
                    ["settled"] = product.Settlements - settlements, ["rolls"] = product.PilotCheckCounts[0] - rolls,
                    ["spent"] = spend, ["left"] = Balance(turn), ["travel"] = travel, ["along"] = alongEnd, ["miss"] = miss,
                    ["atStop"] = stopHeight, ["actual"] = actual, ["worst"] = worst, ["step"] = change,
                    ["continuous"] = continuous, ["last"] = product.AimLastOrder, ["settlement"] = product.LastSettlement,
                };
                if (stop && stopHeight > 0f)
                {
                    // Native movement can debit a further tick after Stop.
                    // Do not let it hide missing cost for work already done.
                    float earned = (float)interrupt["atStop"] + Mathf.Abs(stopHeight - from);
                    float walked = Field(product.LastSettlement, "walked=");
                    float paid = Field(product.LastSettlement, "charged=");
                    interrupt["earned"] = earned;
                    interrupt["accounted"] = walked + paid;
                    interrupt["laterDebit"] = spend - walked - paid;
                    interrupt["delta"] = walked + paid - earned;
                    summary["interrupt"] = interrupt;
                }
                bool reached = stop
                    ? stopHeight > from && stopHeight < to && (float)interrupt["delta"] >= -0.002f && Near(actual, stopHeight, 0.01f) && miss > 1f
                        && Near(alongEnd, threshold, waypoint ? 0.002f : 0.3f)
                        && (!waypoint || (bool)interrupt["engineStep"]) && Near(spend, alongEnd + Mathf.Abs(actual - from), 0.15f)
                        && spend < quote && ((string)summary["last"] ?? "").Contains("stopped")
                    : miss < 0.15f && Near(actual, to, 0.01f) && Near(spend, quote, 0.01f) && issued == points - 1;
                bool ok = reached && continuous && worst <= 0.15f && change <= 0.15f && issued > 0 && issued <= points - 1
                    && PadMoves.Count - moves == issued && product.AimOrdersCommitted == orders + 1
                    && product.Settlements == settlements + 1 && product.PilotCheckCounts[0] == rolls
                    && ReferenceEquals(turn, sample.TurnOnClick) && ReferenceEquals(turn, CurrentTurn) && !product.AimDescentPending;
                evidence.WriteJson("corner-" + kind + ".json", new JObject { ["preview"] = data, ["execution"] = summary,
                    ["columns"] = "frame,along,travel,height,remaining,commands", ["frames"] = frames });
                Check("destination corner execution: " + kind, ok, summary);
                if (!ok) yield break;
            }
        }
    }
}
