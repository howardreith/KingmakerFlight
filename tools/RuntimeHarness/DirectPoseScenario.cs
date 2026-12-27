using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Controllers.Combat;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Film the same native move on each build. The measured vector is from the
        // rendered skeleton, independent of the requested angle in the product.
        private IEnumerator DirectPose(UnitEntityData armed, UnitEntityData ally)
        {
            var data = new JObject { ["input"] = "selection manager, native ground handler, game cast" };
            stages.Add(new JObject { ["label"] = "direct-pose", ["record"] = data });
            UnitEntityData caster = null;
            yield return CastFlyWithWizard(ally, data, u => caster = u, 2);
            if (caster == null) { Check("pose cast setup: recruit learned and cast Fly", false, data); yield break; }
            Check("pose cast setup: recruit learned and cast Fly", caster != ally && caster != armed, data);
            yield return WithSourceWatch(PoseInFlight(armed, caster, data), armed, caster);
        }

        private IEnumerator PoseInFlight(UnitEntityData armed, UnitEntityData wizard, JObject data)
        {
            var camera = Game.Instance.UI.GetCameraRig();
            float? zoom = camera?.CameraZoom?.CurrentNormalizePosition;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pose", () =>
            {
                if (zoom.HasValue) camera?.CameraZoom?.ForceSetZoomValue(zoom.Value);
                LandIfHeld(armed, wizard);
            }));
            var takes = new JArray();
            data["takes"] = takes;
            foreach (var unit in new[] { armed, wizard })
            {
                bool caster = unit == wizard;
                string id = caster ? "wizard" : "melee";
                var wing = GrantWingsAbility(unit, DiagnoseWings[0][2], id);
                if (wing != null && !wing.IsOn) wing.IsOn = true;
                Select(unit);
                Focus(unit);
                yield return Seconds(.8f);
                Outcome(unit, "ascend");
                yield return Seconds(1.5f);
                data[id + "Camera"] = FrameCamera(unit);
                yield return Seconds(.7f);
                var avatar = unit.View.CharacterAvatar?.transform;
                var bones = avatar?.GetComponentsInChildren<Transform>(true);
                Transform Joint(string name) => bones?.SingleOrDefault(b => b.name == name);
                var spine = Joint("Spine_1");
                var neck = Joint("Neck");
                var left = Joint("L_Up_arm");
                var right = Joint("R_Up_arm");
                var elbow = Joint("L_ForeArm");
                var other = Joint("R_ForeArm");
                var head = Joint("Head");
                bool rig = spine != null && neck != null && left != null && right != null && elbow != null && other != null && head != null;
                Check("pose body: low hover and observable humanoid shoulders", rig && ReachedStep(unit, .5f)
                    && (caster || unit.GetThreatHand() != null), data);
                if (!rig) yield break;
                ClipRecorder.CloseHoverTooltips();
                var forward = AwayFromCamera(unit);
                var side = Vector3.Cross(Vector3.up, forward).normalized;
                foreach (var direction in new[] { side, (side + forward).normalized })
                {
                    string angle = direction == side ? "side" : "oblique";
                    var home = GroundOf(unit);
                    var far = Node(home + direction * 8f);
                    var heading = (far - home).normalized;
                    var rows = new JArray();
                    var cell = new JObject { ["body"] = id, ["angle"] = angle, ["samples"] = rows, ["route"] = (far - home).To2D().magnitude };
                    takes.Add(cell);
                    var film = new ClipRecorder(560, .6f);
                    var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
                    Vector3 last = unit.Position;
                    float elapsed = 0, peak = float.MinValue;
                    var phases = new[] { "hover", "travel", "reverse", "stop" };
                    foreach (string phase in phases)
                    {
                        if (phase == "travel") handler.OnClick(null, far, 0, false, false);
                        if (phase == "reverse") handler.OnClick(null, home, 0, false, false);
                        if (phase == "stop") Game.Instance.UI.SelectionManager.Stop();
                        // R9: each phase ends on what it is meant to show, in game time (the per-frame capture holds the game
                        // to about 0.04 game-s a frame, so fixed real-time windows cut the reversal and the uprighting short):
                        // the hover once upright, the travel 2 m out, the reversal 0.6 m back from its peak, the stop after
                        // three still upright samples. A real-time cap ends a phase that never gets there.
                        float phaseStart = elapsed;
                        float until = Time.realtimeSinceStartup + (phase == "hover" ? 4f : 8f);
                        int still = 0;
                        while (Time.realtimeSinceStartup < until)
                        {
                            camera?.ScrollToImmediately(unit.Position);
                            yield return film.Capture();
                            elapsed += Game.Instance.TimeController.GameDeltaTime;
                            Vector3 current = unit.Position;
                            var axis = neck.position - spine.position;
                            var up = axis.normalized;
                            var torso = unit.View.CenterTorso;
                            rows.Add(new JObject
                            {
                                ["phase"] = phase, ["frame"] = Time.frameCount, ["seconds"] = elapsed,
                                ["height"] = unit.FlyHeight, ["step"] = (current - last).To2D().magnitude,
                                ["forward"] = Vector3.Dot(current - home, heading),
                                ["inclination"] = Vector3.Angle(axis, Vector3.up),
                                ["left"] = Vector3.Angle(elbow.position - left.position, -up),
                                ["right"] = Vector3.Angle(other.position - right.position, -up),
                                ["gaze"] = Vector3.Angle(head.position - neck.position, Vector3.up),
                                ["torsoHeight"] = torso.position.y - current.y,
                                ["rootDrift"] = (unit.View.transform.position - current).magnitude,
                                ["pose"] = product.HoverPoseStatus(unit),
                            });
                            last = current;
                            float ahead = Vector3.Dot(current - home, heading), lean = Vector3.Angle(axis, Vector3.up);
                            if (phase == "travel") peak = Math.Max(peak, ahead);
                            still = phase == "stop" && (float)rows.Last["step"] < .01f && lean < 25f ? still + 1 : 0;
                            if (phase == "hover" && elapsed - phaseStart >= .6f && lean < 25f) break;
                            if (phase == "travel" && ahead >= 2f) break;
                            if (phase == "reverse" && ahead <= peak - .6f) break;
                            if (phase == "stop" && still >= 3 && elapsed - phaseStart >= .3f) break;
                        }
                    }
                    cell["frames"] = film.FrameCount;
                    cell["bytes"] = film.Save(Path.Combine(evidence.Directory, "clips", id + "-" + angle + ".gif"));
                    var views = rows.OfType<JObject>().ToList();
                    var cruise = views.Where(r => (string)r["phase"] == "travel" && (float)r["step"] > .001f).ToList();
                    var final = views.LastOrDefault();
                    bool moved = cruise.Count >= 5 && cruise.Max(r => (float)r["forward"]) > .75f
                        && views.Any(r => (string)r["phase"] == "reverse" && (float)r["step"] > .001f
                            && (float)r["forward"] < cruise.Max(x => (float)x["forward"]) - .4f);
                    bool upright = final != null && (float)final["inclination"] < 25f && (float)final["step"] < .01f;
                    Check("pose view: measurable lean in flight, reversal and upright stop", moved && upright
                        && cruise.Count(r => (float)r["inclination"] >= 45f) >= 3
                        && views.All(r => (float)r["rootDrift"] < .01f && Math.Abs((float)r["height"] - .5f) < .01f)
                        && (long)cell["bytes"] > 0 && film.Failure == null, cell);
                    evidence.WriteJson(id + "-" + angle, cell);
                }
                if (caster)
                {
                    var clip = new ClipRecorder(560, .6f);
                    bool finished = false;
                    IEnumerator Cast()
                    {
                        yield return CastFlyAgain(unit, unit, data, "castWhileAirborne");
                        finished = true;
                    }
                    StartInjector();
                    var coroutine = aimInjector.GetComponent<AimInjector>().StartCoroutine(Cast());
                    bool sawCast = false;
                    for (float end = Time.realtimeSinceStartup + 12f; !finished && Time.realtimeSinceStartup < end;)
                    {
                        yield return clip.Capture();
                        sawCast |= unit.View.AnimationManager.ActiveActions.OfType<UnitAnimationActionHandle>()
                            .Any(h => h.Action?.Type == UnitAnimationType.CastSpell);
                    }
                    if (!finished) aimInjector.GetComponent<AimInjector>().StopCoroutine(coroutine);
                    data["castBytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "cast.gif"));
                    data["sawCast"] = sawCast;
                    Check("pose casting: a real cast animation on the airborne recruit", sawCast && finished
                        && (string)data["castWhileAirborne"] == "Success" && (long)data["castBytes"] > 0 && ReachedStep(unit, .5f), data);
                }
                Outcome(unit, "land");
                yield return Seconds(1.5f);
                Check("pose release: grounded with overlay released", LandedState(unit) && product.HoverPoseStatus(unit) == "not posed", data);
            }
        }
    }
}
