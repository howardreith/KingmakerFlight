using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 C2 (owner item 2), `s16-bounce-open`: a measurement, not a verdict on looks. A Wings flyer makes steady,
    /// straight, level passes at 0.5 m and 3 m out of combat with the camera held still. Every rendered frame records the
    /// floor under the flyer, the owned altitude, the entity, the render root, the pelvis and the upper spine. Over the steady
    /// middle of each pass the vertical series are detrended (a straight line fitted and removed) and their peak-to-peak and
    /// RMS reported: the pelvis against the carrier (floor + altitude) separates gait and pose from terrain following, and the
    /// root against the carrier separates the engine's placement from both. A side clip of each pass is kept privately.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestBounce(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "resolved ground clicks, destination controls on, camera held" };
            stages.Add(new JObject { ["label"] = "bounce", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("bounce", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetDestinationControls(initialDestinations);
            }));
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            product.SetDestinationControls(true);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            var input = new DestinationSample();
            StartInjector();
            AimInjector.Destination = input;
            Transform avatar = a.View.CharacterAvatar != null ? a.View.CharacterAvatar.transform : null;
            Transform pelvis = Bone(avatar, "Pelvis"), spine = Bone(avatar, "Spine_2");
            record["bones"] = (pelvis != null) + "/" + (spine != null);
            var passes = new JArray();
            record["passes"] = passes;
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            float direction = 1f;
            foreach (float height in new[] { .5f, 3f, .5f, 3f })
            {
                if (Math.Abs((product.OwnedAltitude(a) ?? 0f) - height) > .01f)
                {
                    product.TrySetAltitude(a, height);
                    yield return Seconds(3f);
                }
                var pass = new JObject { ["height"] = height };
                passes.Add(pass);
                Vector3 start = GroundOf(a);
                Vector3 end = start + side * 7f * direction;
                direction = -direction;
                end.y = FloorAt(end, start.y);
                // The camera is held still over the middle of the pass, seen from the side of the travel.
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((start + end) * .5f);
                yield return Frames(6);
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(end);
                input.X = screen.x;
                input.Y = screen.y;
                input.Ground = end;
                yield return Seconds(.3f);
                var clip = new ClipRecorder(560, .9f);
                ClipRecorder.CloseHoverTooltips();
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, end, 0, false, false);
                var rows = new List<float[]>();
                float until = Time.realtimeSinceStartup + 9f;
                yield return Frames(2);
                while (Time.realtimeSinceStartup < until && (product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true))
                {
                    yield return new WaitForEndOfFrame();
                    Vector3 at = a.Position;
                    float floor = Physics.Raycast(new Vector3(at.x, at.y + .3f, at.z), Vector3.down, out RaycastHit hit, 15f, NativeProbe.GroundMask) ? hit.point.y : float.NaN;
                    float owned = product.OwnedAltitude(a) ?? float.NaN;
                    rows.Add(new[] { (at - start).To2D().magnitude, floor, owned, at.y, a.View.transform.position.y,
                        pelvis != null ? pelvis.position.y : float.NaN, spine != null ? spine.position.y : float.NaN, Time.time });
                    if (rows.Count % 2 == 0) yield return clip.Capture();
                }
                pass["frames"] = rows.Count;
                pass["travel"] = rows.Count == 0 ? 0f : rows[rows.Count - 1][0];
                // The steady middle: from 1.5 m after the start to 1.5 m before the end (no takeoff of speed or arrival).
                var steady = rows.Where(r => r[0] >= 1.5f && r[0] <= (float)pass["travel"] - 1.5f && !float.IsNaN(r[1])).ToList();
                pass["steadyFrames"] = steady.Count;
                pass["pelvisVsCarrier"] = Spread(steady, r => r[5] - (r[1] + r[2]));
                pass["spineVsCarrier"] = Spread(steady, r => r[6] - (r[1] + r[2]));
                pass["rootVsCarrier"] = Spread(steady, r => r[4] - (r[1] + r[2]));
                pass["pelvisVsRoot"] = Spread(steady, r => r[5] - r[4]);
                pass["floor"] = Spread(steady, r => r[1]);
                pass["pelvisWorld"] = Spread(steady, r => r[5]);
                pass["samples"] = new JArray(rows.Where((r, i) => i % 3 == 0).Select(r => new JArray(r.Select(v => (object)Math.Round(v, 4)).ToArray())).Cast<object>().ToArray());
                pass["clipBytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "bounce-" + passes.Count + "-" + height.ToString("0.0") + "m.gif"));
                yield return Frames(10);
            }
            AimInjector.Destination = null;
            bool measured = passes.Count == 4 && passes.All(p => (int)p["steadyFrames"] >= 20 && p["pelvisVsCarrier"] is JObject);
            Check("bounce measured: four steady level passes at 0.5 m and 3 m with per-frame floor, carrier, root, pelvis and spine", measured, record);
            // S2-2: "measured" passes on the 0.1.5 product too (its body bob is 0.12 m peak to peak against the carrier); the
            // Sprint 16 behaviour is the steady body: under 6 cm peak to peak on every pass.
            record["steadyLimit"] = .06f;
            Check("bounce steady: the body stays within 6 cm (peak to peak, pelvis against the carrier) on every level pass",
                measured && passes.All(p => (float)p["pelvisVsCarrier"]["peakToPeak"] < .06f), record);
            evidence.WriteJson("bounce", record);
        }

        // Detrended peak-to-peak and RMS of one series over the steady frames (a least-squares line on travel removed).
        private static JObject Spread(List<float[]> rows, Func<float[], float> value)
        {
            var points = rows.Select(r => new KeyValuePair<double, double>(r[0], value(r))).Where(p => !double.IsNaN(p.Value)).ToList();
            if (points.Count < 3) return null;
            double mx = points.Average(p => p.Key), my = points.Average(p => p.Value);
            double sxx = points.Sum(p => (p.Key - mx) * (p.Key - mx)), sxy = points.Sum(p => (p.Key - mx) * (p.Value - my));
            double slope = sxx > 1e-9 ? sxy / sxx : 0.0;
            var residual = points.Select(p => p.Value - (my + slope * (p.Key - mx))).ToList();
            return new JObject
            {
                ["peakToPeak"] = Math.Round(residual.Max() - residual.Min(), 4),
                ["rms"] = Math.Round(Math.Sqrt(residual.Average(r => r * r)), 4),
                ["slope"] = Math.Round(slope, 4),
                ["mean"] = Math.Round(my, 4),
                ["n"] = points.Count,
            };
        }
    }
}
