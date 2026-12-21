using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Capture the marker's actual render state and the label's repaint frame,
        // separately from the planner, the supplied hit and Unity's mouse position.
        private JObject PreviewSample(string phase, string device, int step, Vector3? hit)
        {
            var camera = Game.GetCamera();
            var mouse = Input.mousePosition;
            float[] point = product.AimGround, rect = product.AimLabelRect;
            return new JObject { ["frame"] = Time.frameCount, ["phase"] = phase, ["device"] = device,
                ["edit"] = step, ["hit"] = hit.HasValue ? new JArray(hit.Value.x, hit.Value.y, hit.Value.z) : null,
                ["pin"] = point == null ? null : new JArray(point), ["height"] = product.AimTarget,
                ["unity"] = new JArray(mouse.x, mouse.y), ["camera"] = camera.transform.position.ToString(),
                ["fov"] = camera.fieldOfView, ["generation"] = product.DestinationGeneration,
                ["searches"] = product.AimRouteRequests, ["route"] = product.AimRouteState,
                ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel, ["quote"] = product.AimCostMetres,
                ["marker"] = product.AimDrawnState, ["line"] = product.AimRouteLinePoints,
                ["rect"] = rect == null ? null : new JArray(rect), ["repaint"] = product.AimLabelFrame,
                ["orders"] = product.AimOrdersCommitted, ["pending"] = product.AimCommitPending };
        }

        private IEnumerator MousePreview(UnitEntityData a, TurnController turn)
        {
            if (turn == null) StartDestinationInput();
            else SetRemainingMetres(a, turn, 12f);
            var sample = new DestinationSample { Ui = true };
            AimInjector.Destination = sample;
            yield return Frames(6);
            foreach (bool drag in new[] { true, false })
            {
                product.SetDestinationControls(!drag);
                AimInjector.Destination = drag ? null : sample;
                AimInjector.Modifier = false;
                yield return Frames(6);
                yield return PreviewSweep(a, turn, drag ? "drag" : "wheel", sample);
            }
            sample.Ui = true;
            yield return Frames(5);
        }

        private IEnumerator PreviewSweep(UnitEntityData a, TurnController turn, string device, DestinationSample sample)
        {
            bool pad = device == "pad", drag = device == "drag", combat = turn != null;
            string key = device + (combat ? "-turn" : "-open");
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            Vector3 start = a.Position, forward = AwayFromCamera(a), side = Vector3.Cross(Vector3.up, forward).normalized;
            float budget = Balance(turn);
            float? height = product.OwnedAltitude(a);
            if (pad)
            {
                if (!combat) InstallPadEdges(a);
                else SetRemainingMetres(a, turn, 12f);
                budget = Balance(turn);
                yield return VirtualPad.Hold(PadOpen, 0.75f);
            }
            var rig = Game.Instance.UI.GetCameraRig();
            Focus(a);
            yield return Seconds(0.5f);
            Vector3 original = Node(GroundOf(a) + forward * 3.5f);
            Vector3 next = Node(GroundOf(a) + forward * 4f + side * 1.2f);
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restore-" + key, () => RestoreNavmesh(terrain)));
            var setup = new JObject();
            Vector3? island = MakeIsland(a, -forward, terrain, setup) ?? MakeIsland(a, -side, terrain, setup);
            var log = new JArray();
            var zoom = rig?.CameraZoom;
            float zoom0 = zoom?.CurrentNormalizePosition ?? 0f;
            if (pad) yield return AimWithStick(a, 2.7f);
            else
            {
                sample.Ui = false;
                sample.Ground = original;
                sample.X = 320f;
                AimInjector.Ground = original;
                AimInjector.PointerY = AimPointerY;
                AimInjector.Modifier = drag;
                yield return Frames(12);
            }
            int requests = product.AimRouteRequests;
            float[] column = product.AimGround;
            bool pinned = column != null, retarget = false;
            var phases = new[] { "slow", "fast", "stationary", "jitter", "camera", "ui", "retarget", "miss", "island", "return" };
            foreach (string phase in phases)
            {
                bool returning = pad && phase == "return";
                int count = phase == "slow" ? 60 : returning ? 72 : phase == "fast" ? 36 : 24;
                if (phase == "camera" && zoom != null) zoom.ForceSetZoomValue(zoom0 < 0.5f ? 0.9f : 0.1f);
                if (phase == "ui" && zoom != null) zoom.ForceSetZoomValue(zoom0);
                if (drag && (phase == "island" || phase == "return"))
                {
                    AimInjector.Modifier = false;
                    yield return Frames(4);
                    AimInjector.Modifier = true;
                }
                for (int i = 0; i < count; i++)
                {
                    int step = phase == "slow" && i % 15 == 0 ? (i < 30 ? 1 : -1)
                        : phase == "fast" && i % 3 == 0 ? (i % 12 < 6 ? 1 : -1)
                        : phase == "stationary" && i == 0 ? 1 : 0;
                    Vector3? hit = phase == "island" ? island : phase == "miss" || phase == "ui" ? (Vector3?)null
                        : phase == "retarget" ? next : original;
                    if (pad)
                    {
                        PadEdges.InvalidHit = phase == "island" ? island : null;
                        PadEdges.Miss = phase == "miss";
                        PadAxes.Left = phase == "jitter" ? Vector2.right * 0.18f : phase == "retarget" && i < 6
                            || (phase == "miss" || phase == "island" || phase == "return") && i < 2 ? Vector2.right * 0.56f : Vector2.zero;
                        // A new stick gesture starts at the island itself. Steer
                        // all the way back to the original screen point. A couple
                        // of nudges can leave the cursor on that same triangle.
                        if (returning && column != null && island.HasValue)
                        {
                            Vector2 wanted = Game.GetCamera().WorldToScreenPoint(new Vector3(column[0], column[1], column[2]));
                            // In combat the first valid hit can be only a few
                            // pixels clear of the unit. Continue past that edge.
                            if (combat) wanted += Vector2.up * 44f;
                            Vector2 current = i == 0 ? (Vector2)Game.GetCamera().WorldToScreenPoint(island.Value)
                                : (Vector2)RewiredCursorController.CursorPos;
                            Vector2 delta = wanted - current;
                            PadAxes.Left = delta.magnitude > 13f && i < 50 ? delta.normalized * 0.94f : Vector2.zero;
                        }
                        if (step != 0) VirtualPad.NextPoll(step > 0 ? PadUp : PadDown);
                    }
                    else if (drag)
                    {
                        AimInjector.OverUi = phase == "ui";
                        AimInjector.Ground = hit ?? Vector3.zero;
                        AimInjector.PointerY += step * 40f;
                        if (phase == "jitter") AimInjector.PointerY = AimPointerY + 40f + i % 3;
                    }
                    else
                    {
                        sample.Ctrl = phase == "slow" || phase == "fast" || step != 0;
                        sample.Wheel = step;
                        sample.Ui = phase == "ui";
                        sample.Ground = hit;
                        if (phase == "jitter") sample.X = 320f + i % 4;
                        if (phase == "retarget" || phase == "island" || phase == "return") sample.X += i == 3 ? 40f : 0f;
                    }
                    yield return null;
                    var row = PreviewSample(phase, device, step, pad ? PadEdges.LastHit : hit);
                    row["x"] = pad ? RewiredCursorController.CursorPos.x : drag ? AimPointerX : sample.X;
                    row["y"] = pad ? RewiredCursorController.CursorPos.y : drag ? AimInjector.PointerY : sample.Y;
                    if (pad)
                    {
                        row["stick"] = new JArray(PadAxes.Left.x, PadAxes.Left.y);
                        row["sampledHit"] = PadEdges.HitFrame == Time.frameCount;
                    }
                    row["ui"] = !pad && phase == "ui";
                    row["modifier"] = !pad && (drag || sample.Ctrl);
                    log.Add(row);
                    if (i == count - 2 && (phase == "stationary" || phase == "island" || phase == "return"))
                        evidence.Shot("preview-" + key + "-" + phase);
                    if (phase == "slow" || phase == "fast" || phase == "stationary" || phase == "jitter" || phase == "camera")
                        pinned &= SameDestination(column, product.AimGround);
                    if (phase == "retarget" && i == count - 1)
                        retarget = product.AimAllowed && product.AimGround != null && (drag ? SameDestination(column, product.AimGround)
                            : !SameDestination(column, product.AimGround));
                }
            }

            if (pad)
            {
                PadAxes.Left = Vector2.zero;
                yield return VirtualPad.Press(PadBack);
                yield return VirtualPad.Press(PadBack);
            }
            else if (drag) yield return ReleaseAim(5);
            else
            {
                sample.Ui = true;
                sample.Escape = true;
                yield return Frames(6);
            }
            RestoreNavmesh(terrain);
            evidence.WriteJson("preview-" + key + ".json", log);
            var valid = log.Where(r => new[] { "slow", "fast", "stationary", "jitter", "camera" }.Contains((string)r["phase"])).ToArray();
            int transitions = valid.Skip(1).Where((r, i) => (string)r["marker"] != (string)valid[i]["marker"]).Count();
            int red = valid.Count(r => (string)r["marker"] == "refused");
            int green = valid.Count(r => (string)r["marker"] == "allowed");
            int invalid = log.Count(r => (string)r["phase"] == "island" && (string)r["marker"] == "refused"
                && ((string)r["label"] ?? "").Contains(AimNoRoute));
            int recovered = log.Count(r => (string)r["phase"] == "return" && (string)r["marker"] == "allowed");
            float span = valid.Max(r => (float?)r["height"] ?? 0f) - valid.Min(r => (float?)r["height"] ?? 0f);
            var result = new JObject { ["key"] = key, ["sampleCount"] = log.Count, ["validFrames"] = valid.Length,
                ["pinned"] = pinned, ["retarget"] = retarget, ["green"] = green, ["falseRed"] = red,
                ["transitions"] = transitions, ["heightSpan"] = span, ["searches"] = (int)valid.Last()["searches"] - requests,
                ["label"] = valid.Last()["label"], ["island"] = island.HasValue, ["genuineRed"] = invalid,
                ["recovery"] = recovered, ["orders"] = product.AimOrdersCommitted - orders,
                ["rolls"] = product.PilotCheckCounts[0] - rolls, ["height"] = height, ["budget"] = budget,
                ["after"] = Balance(turn), ["tier"] = pad ? VirtualPad.Tier : "injected product pointer and hit" };
            bool safe = true;
            var coverage = new JObject();
            foreach (string phase in phases)
            {
                var captions = new CaptionCoverage();
                bool gap = true;
                foreach (var row in log.Where(r => (string)r["phase"] == phase))
                {
                    if ((string)row["marker"] == null) { gap = true; continue; }
                    captions.Observe((int)row["frame"], (int)row["repaint"],
                        (row["rect"] as JArray)?.Values<float>().ToArray(), Screen.width,
                        Screen.height * (combat ? 0.70f : 0.76f) + 0.01f, gap);
                    gap = false;
                }
                // A pad cross has no destination caption. The mouse keeps its
                // pinned preview even while the pointer misses the floor.
                bool expected = !pad || phase != "miss";
                coverage[phase] = new JObject { ["expected"] = expected, ["visible"] = captions.Visible,
                    ["fresh"] = captions.Fresh, ["invalid"] = captions.Invalid };
                safe &= expected ? captions.Passed : captions.Visible == 0;
            }
            result["captions"] = coverage;
            result["inside"] = safe;
            Check("preview sweep: " + key, safe && transitions == 0 && (int)result["searches"] == 0 && pinned && retarget && span >= 2f && red == 0 && green > valid.Length * 0.8f
                && valid.All(r => combat ? (int)r["line"] >= 2 || (string)r["marker"] != "allowed" : (int)r["line"] == 0)
                && invalid > 10 && recovered > 10 && orders == product.AimOrdersCommitted && rolls == product.PilotCheckCounts[0]
                && (!combat || ReferenceEquals(turn, CurrentTurn) && Math.Abs(budget - Balance(turn)) < 0.002f)
                && product.OwnedAltitude(a) == height && (a.Position - start).To2D().magnitude < 0.01f, result);
        }
    }
}
