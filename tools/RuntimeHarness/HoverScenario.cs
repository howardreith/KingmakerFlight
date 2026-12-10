using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S03-3 native scenario ("s03-hover", run as "s03-hover-open" in the qualified open area): the hover stance, seen and
    /// measured; reworked in Sprint 06 for the hanging-leg stance. The test flyer gets the vanilla Wings (as in
    /// s03-source-play), the camera is brought close beside it, and seven short clips are recorded as GIFs for visual
    /// review, each with a full-resolution still: grounded idle; hover idle at the lowest airborne altitude (0.5 m); the
    /// same hover with the stance switched off (comparison); hover idle at 3 m; horizontal travel at 0.5 m; an attack in
    /// native turn-based combat; and the landing back to the grounded stance. Every phase samples the rendered legs after
    /// the stance is applied (end of frame): how far the thighs and lower legs are from straight down, the knee bend,
    /// whether the feet are below the knees and trail the hips, every foot bone's clearance above the ground, whether the
    /// legs cycle during travel, and the entity, view, carrier and owned altitude. With the stance on and off
    /// the scenario compares the mechanical height, the reach distance to the target and the movement charged for a 1 m
    /// climb: the stance must change none of them.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float HoverAltitude = 0.5f;
        private const float ComfortableAltitude = 3f;

        /// <summary>Every foot bone (ankle and toes) stays at least this far above the ground beneath the unit (HoverPose.MinFootClearance).</summary>
        private const float FootClearMinimum = 0.05f;

        /// <summary>
        /// The hanging stance on one sampled frame: both thighs within <paramref name="thighLimit"/> degrees of straight
        /// down, both knees bent at most <paramref name="kneeLimit"/> degrees, the feet below the knees and trailing the hips
        /// (by at most <paramref name="trailLimit"/> metres), and every foot bone clear of the ground. The defaults are the
        /// free hang (thighs mostly downward, knees only slightly relaxed); a crouch near the ground may draw the legs up.
        /// </summary>
        private static bool Hanging(JObject x, float thighLimit = 15f, float kneeLimit = 30f, float trailLimit = 0.3f) =>
            (bool?)x["valid"] == true && F(x["thighFromDown"]) <= thighLimit && F(x["kneeBendMaxDegrees"]) <= kneeLimit && (bool?)x["feetBelowKnees"] == true
            && F(x["footForward"]) < 0f && F(x["footTrail"]) <= trailLimit && F(x["footBonesClearance"]) >= FootClearMinimum;

        /// <summary>The stance's own allowance for the sole below the lowest foot bone (HoverPose.SoleBelowBone).</summary>
        private const float SoleBelowBone = 0.04f;

        /// <summary>
        /// Not a seat even when the legs are drawn up for clearance: thighs nearer down than level, feet below the knees and
        /// trailing; the lowest foot bone leaves the sole its 5 cm (the bones 9 cm, to half a centimetre); and a frame that
        /// is drawn up is drawn up no further than that needs (the lowest foot bone within 3 cm of the 9 cm it was solved
        /// for), so a fixed or excessive fold does not pass (review of S06-A).
        /// </summary>
        private static bool HangingOrDrawnUp(JObject x) => Hanging(x, 40f, 125f, 0.7f)
            && F(x["footBonesClearance"]) >= FootClearMinimum + SoleBelowBone - 0.005f
            && (F(x["fold"]) == 0f || F(x["fold"]) >= 0.999f || F(x["footBonesClearance"]) <= FootClearMinimum + SoleBelowBone + 0.03f);

        private IEnumerator Hover(UnitEntityData flyer, UnitEntityData ally)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var setup = new JObject
            {
                ["sourcesReady"] = product.FlightSourcesReady, ["poseEnabled"] = product.HoverPoseEnabled, ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
                ["flyerHadWingsAbility"] = flyer.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility),
            };
            stages.Add(new JObject { ["label"] = "hover-setup", ["setup"] = setup });

            // The vanilla Wings, granted inside the isolated copy (teardown removes this exact fact), toggled on.
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            Feature granted = feature == null || (bool)setup["flyerHadWingsAbility"] ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility wings = granted == null ? null : flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (granted != null)
            {
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeGrantedWingsFeature", () =>
                {
                    if (wings != null && flyer.Descriptor.ActivatableAbilities.Enumerable.Contains(wings)) wings.IsOn = false;
                    flyer.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            if (wings != null) wings.IsOn = true;
            yield return Seconds(1f);
            setup["source"] = product.ActiveFlightSource(flyer);
            Check("hover setup: Wings active and recognized, the stance enabled, the developer override off",
                product.FlightSourcesReady && product.HoverPoseEnabled && !product.AllowUnsourcedFlight && wings != null && product.ActiveFlightSource(flyer) == PlayBuff, setup);
            if (wings == null) yield break;

            // Reveal the fog of war around the flyer for the clips, as a cutscene does (runs 20261206T203606Z and 204146Z:
            // the unrevealed fog hid the flyer and blacked out the clips recorded without camera follow).
            Transform revealPoint = flyer.View.transform;
            Kingmaker.Designers.GameHelper.AddFogOfWarRevealPoint(revealPoint);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeFogRevealPoint", () => Kingmaker.Designers.GameHelper.RemoveFogOfWarRevealPoint(revealPoint)));
            JObject camera = FrameCamera(flyer);
            setup["camera"] = camera;
            yield return Seconds(1.5f);

            var clips = new JObject();
            stages.Add(new JObject { ["label"] = "hover-clips", ["clips"] = clips });

            // 1. Grounded idle: the ordinary stance, for comparison.
            var grounded = new List<JObject>();
            yield return Clip("01-grounded-idle", 2.5f, flyer, grounded, clips);
            float groundedClearance = MinOf(grounded, "feetClearance");
            stages.Add(new JObject { ["label"] = "hover-grounded", ["summary"] = Summary(grounded) });

            // 2. Up to the lowest airborne altitude by the player's commands: the takeoff itself reaches it (0.5 m; the loop below only acts if a build takes off higher).
            var climb = new JObject();
            // The takeoff blend, every frame (Codex rounds 20 to 23), measured by MeasureBlend from the last grounded frame.
            var takeoffBlend = new BlendMeasure();
            CommandOutcome hoverTakeoff = null;
            yield return MeasureBlend(flyer, takeoffBlend, () => hoverTakeoff = Outcome(flyer, "ascend", climb, "takeoff"));
            takeoffBlend.Write(climb, "takeoffBlend");
            int blendFrames = takeoffBlend.Frames;
            bool consecutive = takeoffBlend.Consecutive, weightRose = takeoffBlend.WeightRose;
            float largestStep = takeoffBlend.LargestStep;
            for (int i = 0; i < 3 && product.OwnedAltitude(flyer) > HoverAltitude; i++)
            {
                Outcome(flyer, "descend", climb, "descend" + (i + 1));
                yield return Seconds(0.7f);
            }

            FrameCamera(flyer);
            yield return Seconds(1f);
            climb["ownedAltitude"] = product.OwnedAltitude(flyer);
            climb["flyer"] = NativeProbe.Unit(flyer, product);
            Check("hover: the flyer is held at the lowest airborne altitude (0.5 m) by the player's commands, and the takeoff blend turned the legs without a jump (from the last grounded frame, every consecutive frame for 1 s, at most 30 degrees between frames, the stance's weight rising from under half through intermediate values to full over 0.3 s of game time)",
                // The takeoff itself reaches 0.5 m (review of S06-B: a 3 m takeoff stepped down by the loop above would
                // otherwise pass).
                hoverTakeoff != null && hoverTakeoff.Accepted && hoverTakeoff.AltitudeAfter == HoverAltitude && climb["descend1"] == null
                && product.OwnedAltitude(flyer) == HoverAltitude && Near(F(climb["flyer"]["entityAboveSurface"]), HoverAltitude, 0.02f)
                && blendFrames >= 20 && consecutive && largestStep <= 30f && weightRose && takeoffBlend.DurationMatched, climb);

            // 3. Hover idle with the stance.
            // The stance-on and stance-off clips are compared with the animator's own rotations on the same frame (Codex round
            // 25, and the owner's review: a comparison with a different clip depends on the idle animation standing still). A
            // recorder just before the stance (execution order 31999) keeps each leg bone's rotation as that frame's animation
            // left it; at the end of the frame the stance must differ from it on all six bones with the stance on, and match
            // it exactly on all six with the stance off. A missing or stale record fails the frame.
            // The six bones are resolved live, by name under the current avatar, both when the recorder runs and at the
            // capture, and must be the same transforms (Codex round 26: a leg replaced during a clip must not leave the check
            // comparing bones that are no longer rendered).
            string[] legNames = { "L_Up_leg", "L_leg", "L_foot", "R_Up_leg", "R_leg", "R_foot" };
            Func<Transform[]> liveLegs = () =>
            {
                Transform avatarNow = flyer.View != null && flyer.View.CharacterAvatar != null ? flyer.View.CharacterAvatar.transform : null;
                return legNames.Select(n => Bone(avatarNow, n)).ToArray();
            };
            var offRecorder = flyer.View.gameObject.AddComponent<PreStanceRecorder>();
            offRecorder.Resolve = liveLegs;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeStanceOffRecorder", () => { if (offRecorder != null) UnityEngine.Object.Destroy(offRecorder); }));
            // The stance's own last pose before it is switched off: no stance-off frame may still hold it on any bone (Codex
            // round 29: a fresh record of a bone the animator skipped would otherwise certify a leftover rotation).
            Quaternion[] lastStance = null;
            Action<JObject> againstAnimator = x =>
            {
                Transform[] offBones = liveLegs();
                bool current = offRecorder != null && offRecorder.Frame == Time.frameCount && offRecorder.Seen != null && offRecorder.Bones != null
                    && offBones.All(b => b != null) && Enumerable.Range(0, offBones.Length).All(k => offBones[k] == offRecorder.Bones[k]);
                x["animatorRecordCurrent"] = current;
                x["bonesMatchingAnimator"] = current ? new JArray(Enumerable.Range(0, offBones.Length).Where(k => SameRotation(offBones[k].localRotation, offRecorder.Seen[k])).Select(k => offBones[k].name)) : null;
                x["legsMatchAnimator"] = current && Enumerable.Range(0, offBones.Length).All(k => SameRotation(offBones[k].localRotation, offRecorder.Seen[k]));
                x["legsDifferFromAnimator"] = current && Enumerable.Range(0, offBones.Length).All(k => !SameRotation(offBones[k].localRotation, offRecorder.Seen[k]));
                x["noStanceLeftover"] = lastStance != null && current && Enumerable.Range(0, offBones.Length).All(k => !SameRotation(offBones[k].localRotation, lastStance[k]));
                // The animator itself wrote all six bones this frame: each was marked in Update, before animation, and no
                // longer holds the mark (Codex rounds 29 and 30: a record of a bone the animator skipped proves nothing).
                x["animatorWroteAll"] = current && offRecorder.Marking && offRecorder.Written != null && offRecorder.Written.All(w => w);
            };
            var idle = new List<JObject>();
            long framesBefore = product.HoverPoseFrames;
            yield return Clip("02-hover-idle", 3f, flyer, idle, clips, annotate: againstAnimator);
            JObject idleSummary = Summary(idle);
            idleSummary["groundedFeetClearance"] = groundedClearance;
            idleSummary["poseFramesDuringClip"] = product.HoverPoseFrames - framesBefore;
            idleSummary["poseStatus"] = product.HoverPoseStatus(flyer);
            stages.Add(new JObject { ["label"] = "hover-idle", ["summary"] = idleSummary });
            Check("hover: at 0.5 m the legs hang beneath the hips (thighs within 15 degrees of straight down, knees bent at most 30 degrees, feet below the knees and trailing the hips by at most 0.3 m, nothing drawn up) with every foot bone at least 0.05 m above the surface beneath the unit, every sampled frame",
                idle.Count >= 10 && AppliedEveryFrame(idle) && idle.All(s => Hanging(s) && F(s["fold"]) == 0f)
                && MinOf(idle, "feetClearance") >= groundedClearance + 0.25f && MinOf(idle, "kneeBendDegrees") >= 5f
                && (long)idleSummary["poseFramesDuringClip"] > 0, idleSummary);
            Check("hover: the stance moves no mechanical height (entity at 0.5 m above the ground, view on the entity, carrier and owned altitude unchanged)",
                idle.All(s => Near(F(s["entityAboveGround"]), HoverAltitude, 0.02f) && F(s["viewEntityDelta"]) < 0.001f && F(s["ownedAltitude"]) == HoverAltitude), idleSummary);

            // 4. The same hover with the stance switched off: the mechanics are identical, only the legs differ.
            yield return new WaitForEndOfFrame();
            Transform[] stanceBones = liveLegs();
            lastStance = stanceBones.All(b => b != null) ? stanceBones.Select(b => b.localRotation).ToArray() : null;
            product.HoverPoseEnabled = false;
            // The release frame itself is not captured (Codex round 28): the disabled stance finishes one full frame before
            // the clip, so every captured frame is the animator's own.
            yield return null;
            yield return null;
            var marker = flyer.View.gameObject.AddComponent<AnimatorMark>();
            marker.Recorder = offRecorder;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeAnimatorMark", () => { if (marker != null) UnityEngine.Object.Destroy(marker); }));
            offRecorder.Marking = true;
            // A coroutine resumes after the frame's Update phase, so the marker first runs on the next frame; the clip starts
            // there (Codex round 31: otherwise the first captured frame has no mark and fails).
            yield return null;
            var off = new List<JObject>();
            yield return Clip("03-hover-pose-off", 2f, flyer, off, clips, annotate: againstAnimator);
            offRecorder.Marking = false;
            UnityEngine.Object.Destroy(marker);
            UnityEngine.Object.Destroy(offRecorder);
            // Switched back on, the stance blends in again from the animated legs, measured from the last frame with it off
            // (Codex round 23: a fixed wait would hide a snap).
            var reenableBlend = new BlendMeasure();
            yield return MeasureBlend(flyer, reenableBlend, () => product.HoverPoseEnabled = true);
            product.HoverPoseEnabled = true;
            JObject offSummary = Summary(off);
            reenableBlend.Write(offSummary, "reenableBlend");
            stages.Add(new JObject { ["label"] = "hover-pose-off", ["summary"] = offSummary });
            float onEntity = AverageOf(idle, "entityY"), offEntity = AverageOf(off, "entityY");
            offSummary["entityYWithStance"] = onEntity;
            offSummary["entityYWithoutStance"] = offEntity;
            // Every mechanical quantity is the same with and without the stance: the carrier's exact bits, the entity and
            // view positions (the flyer is still between the two clips), and the owned altitude.
            var mechanical = new[] { "entityX", "entityY", "entityZ", "viewX", "viewY", "viewZ" };
            bool positionsSame = mechanical.All(k => Math.Abs(AverageOf(idle, k) - AverageOf(off, k)) < 0.001f
                && Math.Abs(MaxOf(idle, k) - MinOf(idle, k)) < 0.001f && Math.Abs(MaxOf(off, k) - MinOf(off, k)) < 0.001f);
            var carriers = idle.Concat(off).Select(x => (int?)x["carrierBits"]).Distinct().ToList();
            offSummary["carrierBitsSeen"] = new JArray(carriers);
            offSummary["positionsSame"] = positionsSame;
            offSummary["stanceOnFramesDifferingFromAnimator"] = idle.Count(x => (bool?)x["legsDifferFromAnimator"] == true);
            offSummary["stanceOnFrames"] = idle.Count;
            offSummary["stanceOffFramesMatchingAnimator"] = off.Count(x => (bool?)x["legsMatchAnimator"] == true);
            offSummary["stanceOffFrames"] = off.Count;
            // The earlier comparison with the most extreme stance-off frame, now a record only (it failed with the idle's
            // fidget in runs 20261207T031501Z and 071132Z): knee bend and trailing feet with the stance on and off.
            offSummary["kneeBendStanceOnLowest"] = MinOf(idle, "kneeBendDegrees");
            offSummary["kneeBendStanceOffHighest"] = MaxOf(off, "kneeBendDegrees");
            offSummary["footForwardStanceOnHighest"] = MaxOf(idle, "footForward");
            offSummary["footForwardStanceOffLowest"] = MinOf(off, "footForward");
            // So is the feet's clearance against the other clip (Codex round 26: an idle fidget can raise the free feet).
            offSummary["feetClearanceStanceOnLowest"] = MinOf(idle, "feetClearance");
            offSummary["feetClearanceStanceOffHighest"] = MaxOf(off, "feetClearance");
            Check("hover: switching the stance off changes the legs but not the entity, view, carrier or owned altitude (every leg rotation written by the animator that frame, equal to its output, and none the stance's last, on each stance-off frame), and switched back on it blends in again (every consecutive frame from the last frame off, at most 30 degrees between frames, the weight rising from under half through intermediate values to full over 0.3 s of game time)",
                off.Count >= 5 && positionsSame && carriers.Count == 1 && carriers[0] == (FlightBits(HoverAltitude) ^ 1) /* the product's marked carrier: the lowest bit flipped */
                && off.All(x => F(x["ownedAltitude"]) == HoverAltitude)
                // The legs: the animator's, exactly, on every stance-off frame. (That the stance-on frames differ from the
                // animator is recorded only, Codex round 27: after a skipped animator frame the recorder sees the stance's own
                // last write, which the stance correctly applies again. The stance-on geometry is the hover check above.)
                && off.All(x => (bool?)x["legsMatchAnimator"] == true && (bool?)x["noStanceLeftover"] == true && (bool?)x["animatorWroteAll"] == true)
                && reenableBlend.Frames >= 20 && reenableBlend.Consecutive && reenableBlend.LargestStep <= 30f && reenableBlend.WeightRose && reenableBlend.DurationMatched, offSummary);
            yield return Seconds(0.5f);

            // 4b. Hover idle at a comfortable altitude (3 m): the legs hang free, nothing drawn up. Out of combat the height
            // changes are free; the flyer returns to 0.5 m for the rest.
            var high = new List<JObject>();
            var highStage = new JObject { ["climb"] = product.TrySetAltitude(flyer, ComfortableAltitude) };
            yield return Seconds(1f);
            FrameCamera(flyer);
            yield return Seconds(1f);
            yield return Clip("02b-hover-idle-3m", 3f, flyer, high, clips);
            JObject highSummary = Summary(high);
            highSummary["poseStatus"] = product.HoverPoseStatus(flyer);
            highStage["summary"] = highSummary;
            highStage["label"] = "hover-idle-3m";
            stages.Add(highStage);
            Check("hover: at 3 m the legs hang free beneath the hips (thighs within 15 degrees of straight down, knees bent at most 30 degrees, feet below the knees, nothing drawn up) with the flyer held at 3 m, every sampled frame",
                (string)highStage["climb"] == null && high.Count >= 10 && AppliedEveryFrame(high)
                && high.All(s => Hanging(s) && F(s["fold"]) == 0f && F(s["ownedAltitude"]) == ComfortableAltitude && Near(F(s["entityAboveGround"]), ComfortableAltitude, 0.05f))
                && MinOf(high, "kneeBendDegrees") >= 5f, highSummary);
            highStage["descend"] = product.TrySetAltitude(flyer, HoverAltitude);
            yield return Seconds(1f);
            FrameCamera(flyer);
            yield return Seconds(1f);
            Check("hover: back at 0.5 m after the 3 m clip", (string)highStage["descend"] == null && product.OwnedAltitude(flyer) == HoverAltitude, highStage);

            // 4c. The clearance rule at its limit (owner review of Sprint 06). A test component lowers the pelvis after the
            // animation, as an animation with low hips would. Lowered 0.6 m the legs must be drawn up and every complete foot
            // stay 5 cm clear. Lowered 1.0 m no fold can keep the feet clear: the stance must write nothing (all six leg
            // bones hold the animator's own rotations at the end of every frame, and the product says it withheld the
            // stance on that frame). Released, the legs hang free again.
            yield return HipsTooLow(flyer, liveLegs);

            // 5. Horizontal travel at 0.5 m: the legs hold the stance instead of walking.
            // Out 3 m and back to the qualified spot (run 20261206T193547Z: a 4 m leg ended under trees, which hid the
            // flyer in the later clips).
            var travel = new List<JObject>();
            Vector3 start = flyer.Position;
            // Away from the camera (up the screen): run 20261206T205701Z's sideways path and forward attack put scenery between
            // camera and legs (Pro visual review); the idle and on/off clips keep their spot and framing.
            Vector3 away = AwayFromCamera(flyer);
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + away * 3f).clampedPosition;
            var move = new UnitMoveTo(target, 0.3f);
            flyer.Commands.Run(move);
            yield return Clip("04-hover-travel", 6f, flyer, travel, clips, () => move.IsFinished, true, false, x => x["moveActive"] = !move.IsFinished);
            List<JObject> travelOut = travel.ToList(); // captured while the outward move ran
            Vector3 turnaround = flyer.Position;
            float outward = HorizontalDistance(start, turnaround);
            var back = new UnitMoveTo(ObstacleAnalyzer.GetNearestNode(start).clampedPosition, 0.3f);
            flyer.Commands.Run(back);
            yield return Clip("04-hover-travel", 6f, flyer, travel, clips, () => back.IsFinished, true, true, x => x["moveActive"] = !back.IsFinished);
            List<JObject> travelBack = travel.Skip(travelOut.Count).ToList(); // captured while the return move ran
            JObject travelSummary = Summary(travel);
            float returned = HorizontalDistance(start, flyer.Position);
            float returnLeg = HorizontalDistance(turnaround, flyer.Position); // measured from the turnaround (Codex round 16)
            travelSummary["travelled"] = outward;
            travelSummary["returnLeg"] = returnLeg;
            travelSummary["returnedTo"] = returned;
            travelSummary["result"] = move.Result + "/" + back.Result;
            travelSummary["samplesOut"] = travelOut.Count;
            travelSummary["samplesBack"] = travelBack.Count;
            stages.Add(new JObject { ["label"] = "hover-travel", ["summary"] = travelSummary });
            // Each direction separately, on the frames captured while that move ran: the stance (bent knees, trailing feet)
            // held throughout, both moves succeeded and the flyer came back.
            // Only frames captured while the issued move had not finished (UnitMoveTo never reports IsStarted here: run
            // 20261207T001647Z) and that show horizontal motion (the flyer moved at least 1 cm since the previous captured frame) are
            // credited, at least five per direction, and the stance must hold on all of that direction's frames.
            Func<List<JObject>, int> moving = leg => Enumerable.Range(1, Math.Max(0, leg.Count - 1)).Count(i =>
                (bool?)leg[i]["moveActive"] == true && leg[i]["entityX"] != null && leg[i - 1]["entityX"] != null
                && Math.Sqrt(Math.Pow((float)leg[i]["entityX"] - (float)leg[i - 1]["entityX"], 2) + Math.Pow((float)leg[i]["entityZ"] - (float)leg[i - 1]["entityZ"], 2)) >= 0.01);
            travelSummary["movingSamplesOut"] = moving(travelOut);
            travelSummary["movingSamplesBack"] = moving(travelBack);
            Func<List<JObject>, bool> stanceHeld = leg => moving(leg) >= 5 && AppliedEveryFrame(leg) && leg.All(x => Hanging(x, 20f, 35f, 0.35f)
                && F(x["ownedAltitude"]) == HoverAltitude && Near(F(x["entityAboveGround"]), HoverAltitude, 0.05f));
            // The travel sweep eases in and out with the motion; while it is fully in, the legs must be still (the walk-cycle
            // measure: feet fixed under their hips, every leg bone's orientation held, roll and ankle included; run
            // 20261207T002531Z: pelvis-relative 6.7 cm was the pelvis's sway). Each direction needs at least five such frames.
            Func<List<JObject>, List<JObject>> swept = leg => leg.Where(x => F(x["travelWeight"]) >= 0.999f).ToList();
            JObject sweptOut = Summary(swept(travelOut)), sweptBack = Summary(swept(travelBack));
            travelSummary["sweptOut"] = sweptOut;
            travelSummary["sweptBack"] = sweptBack;
            travelSummary["footTrailIdle"] = MaxOf(idle, "footTrail");
            travelSummary["footTrailSweptOut"] = MaxOf(swept(travelOut), "footTrail");
            travelSummary["footTrailSweptBack"] = MaxOf(swept(travelBack), "footTrail");
            Func<JObject, bool> still = x => (int)x["samples"] >= 5 && (float)x["footFromHipSpread"] < 0.03f && (float)x["footTurnSpreadDegrees"] < 10f && (float)x["legTurnSpreadDegrees"] < 10f;
            Check("hover: travelling 3 m (to 0.25 m) each way, out and back, at 0.5 m the legs keep hanging in each direction with a modest rearward sweep (thighs within 20 degrees of straight down, knees bent at most 35 degrees, feet below the knees, trailing more than at rest and at most 0.35 m, every foot bone clear; with the sweep fully in, no walk cycle in position, roll or ankle) and the flyer stays at 0.5 m",
                move.IsFinished && back.IsFinished && move.Result.ToString() == "Success" && back.Result.ToString() == "Success" && Near(outward, 3f, 0.25f) && Near(returnLeg, 3f, 0.25f) && returned <= 0.25f
                && stanceHeld(travelOut) && stanceHeld(travelBack) && still(sweptOut) && still(sweptBack)
                && (float)travelSummary["footTrailSweptOut"] >= (float)travelSummary["footTrailIdle"] + 0.05f && (float)travelSummary["footTrailSweptBack"] >= (float)travelSummary["footTrailIdle"] + 0.05f, travelSummary);

            // 6. Combat: an attack at 0.5 m, and the stance's mechanical neutrality for reach and movement cost.
            yield return HoverCombat(flyer, clips);
        }

        private IEnumerator HoverCombat(UnitEntityData flyer, JObject clips)
        {
            var combat = new JObject();
            stages.Add(new JObject { ["label"] = "hover-combat", ["combat"] = combat });
            // Turn-based first: an enemy spawned beside the party may start combat on sight, and real-time combat would land
            // every flyer (s02 encounter, run 20261205T213308Z).
            EnableTurnBased();
            // To the camera's right: the flyer attacks side-on, so the folded legs show in profile (run 20261206T215602Z: lunging
            // away from the camera, the wings hid the upper legs).
            UnitEntityData target = SpawnEnemy(MeleeEnemyName, flyer.Position + Vector3.Cross(Vector3.up, AwayFromCamera(flyer)) * 1.3f);
            Check("hover combat setup: a kobold warrior spawned beside the flyer", target != null, combat);
            if (target == null) yield break;
            target.IsBrainActive = false; // a still target: the attack and the stance are what is observed
            RaiseHitPoints(target);
            RaiseHitPoints(flyer);
            attackLog = new AttackLog();
            EventBus.Subscribe(attackLog);
            StartCombat(target, flyer);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            Check("hover combat setup: native turn-based combat started with the flyer still at 0.5 m", TurnBasedReady() && product.OwnedAltitude(flyer) == HoverAltitude, combat);
            if (!TurnBasedReady()) yield break;

            TurnController turn = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                if (turn.Unit == flyer) break;
                yield return EndTurn(turn);
            }

            if (turn?.Unit != flyer) { Check("hover combat: the flyer's turn came", false, combat); yield break; }
            FrameCamera(flyer);
            yield return Seconds(1f);
            // The attack is the turn's first action (as in the S02 runs; run 20261206T193547Z issued it after four paid
            // altitude changes and it never started); reach and cost are compared on the next turn, before the landing.

            // The attack, recorded.
            var attack = new List<JObject>();
            int rulesBefore = attackLog.Records.Count;
            var command = new UnitAttack(target);
            // A rule is the issued attack's only when it is not an attack of opportunity and the issued command was running
            // on the flyer as it fired.
            attackLog.FromIssued = evt => !evt.IsAttackOfOpportunity && evt.Initiator == flyer && command.IsStarted && !command.IsFinished && flyer.Commands.Raw.Contains(command)
                && flyer.Commands.Raw.Count(c => c is UnitAttack) == 1; // the issued attack is the flyer's only attack command
            Func<int> rulesSoFar = () => attackLog.Records.Skip(rulesBefore).Count(r => r.InitiatorId == flyer.UniqueId && r.TargetId == target.UniqueId && r.FromIssuedCommand == true);
            // Each sample says whether the attack had started and whether its rule (the strike) had fired when it was captured.
            Action<JObject> phase = x =>
            {
                x["attackStarted"] = command.IsStarted;
                x["attackFinished"] = command.IsFinished;
                x["attackRulesSoFar"] = rulesSoFar();
            };
            flyer.Commands.Run(command);
            yield return Clip("05-hover-attack", 6f, flyer, attack, clips, () => command.IsFinished, false, false, phase);
            int rulesWhenFinished = rulesSoFar(); // the issued command's lifetime ends here
            yield return Clip("05-hover-attack", 1f, flyer, attack, clips, null, false, true, phase); // footage only
            // Credit bounded to the command's lifetime (HoverChecks.Attack; offline tests cover a rule seen only afterwards).
            List<AttackSample> tagged = attack.Select(x => new AttackSample
            {
                Started = (bool?)x["attackStarted"] == true, Finished = (bool?)x["attackFinished"] == true, RulesSoFar = (int?)x["attackRulesSoFar"] ?? 0,
                // In the lunge the hips may come down near the ground at 0.5 m: the legs may be drawn up for clearance, but
                // never into a seat, and every foot bone stays clear.
                StanceHeld = AppliedEveryFrame(new List<JObject> { x }) && F(x["ownedAltitude"]) == HoverAltitude && Near(F(x["entityAboveGround"]), HoverAltitude, 0.02f)
                    && HangingOrDrawnUp(x),
            }).ToList();
            AttackCredit credit = HoverChecks.Attack(tagged, rulesWhenFinished, attackLog.Records.Count - rulesBefore);
            List<JObject> swing = credit.SwingFrames.Select(i => attack[i]).ToList();
            JObject strike = credit.StrikeFrame >= 0 ? attack[credit.StrikeFrame] : null;
            JObject attackSummary = Summary(attack);
            List<AttackRuleRecord> rules = attackLog.Records.Skip(rulesBefore).Where(r => r.InitiatorId == flyer.UniqueId && r.TargetId == target.UniqueId).ToList();
            attackSummary["finished"] = command.IsFinished;
            attackSummary["started"] = command.IsStarted;
            attackSummary["result"] = command.Result.ToString();
            attackSummary["approachRadius"] = command.ApproachRadius;
            attackSummary["distance"] = GeometryUtils.MechanicsDistance(flyer.Position, target.Position);
            attackSummary["allRules"] = attackLog.Records.Count - rulesBefore;
            attackSummary["pelvisAboveEntityMin"] = MinOf(attack, "pelvisAboveEntity");
            attackSummary["pelvisAboveEntityMax"] = MaxOf(attack, "pelvisAboveEntity");
            attackSummary["rules"] = rules.Count;
            attackSummary["preRuleCommandFrames"] = swing.Count;
            // Measurements over the credited frames only (the pre-rule command frames and the first frame after the rule);
            // the clip's footage extends beyond them.
            JObject credited = Summary(strike == null ? swing : swing.Concat(new[] { strike }).ToList());
            foreach (string k in new[] { "feetClearanceMin", "feetClearanceMax", "kneeBendMin", "kneeBendMax", "thighFromDownMax", "footBonesClearanceMin", "foldMax", "footForwardMax", "footTurnSpreadDegrees" }) attackSummary["credited_" + k] = credited[k];
            // Every frame captured while the issued command was running (follow-through included): the stance must hold on
            // each, and the attack's measurements are reported over that same set.
            List<JObject> runningFrames = attack.Where(x => (bool?)x["attackStarted"] == true && (bool?)x["attackFinished"] != true).ToList();
            List<AttackSample> runningTagged = tagged.Where((t, i) => (bool?)attack[i]["attackStarted"] == true && (bool?)attack[i]["attackFinished"] != true).ToList();
            JObject running = Summary(runningFrames);
            attackSummary["running_footTurnSpreadDegrees"] = running["footTurnSpreadDegrees"];
            attackSummary["running_samples"] = running["samples"];
            attackSummary["running_stanceHeldEveryFrame"] = runningTagged.Count > 0 && runningTagged.All(t => t.StanceHeld);
            foreach (string k in new[] { "feetClearanceMin", "feetClearanceMax", "kneeBendMin", "kneeBendMax", "thighFromDownMax", "footBonesClearanceMin", "completeFootClearanceMin", "withheldFrames", "foldMax", "footForwardMax" }) attackSummary["running_" + k] = running[k];
            attackSummary["ruleInitiatorAboveGroundAtEntry"] = rules.FirstOrDefault()?.InitiatorAboveGroundAtEntry;
            attackSummary["strikeFrame"] = credit.StrikeFrame;
            attackSummary["strikeSample"] = strike;
            attackSummary["rulesWhenFinished"] = rulesWhenFinished;
            attackSummary["credit"] = credit.Credited ? "credited" : credit.Reason;
            attackSummary["hit"] = rules.FirstOrDefault()?.Hit;
            attackSummary["mechanicsDistance"] = rules.FirstOrDefault()?.MechanicsDistance;
            attackSummary["ruleInitiatorAboveGround"] = rules.FirstOrDefault()?.InitiatorAboveGround;
            stages.Add(new JObject { ["label"] = "hover-attack", ["summary"] = attackSummary });
            Check("hover combat: the flyer's attack at 0.5 m is observed with its rule while the legs keep hanging, drawn up no further than clearance needs and never into a seat (credit bounded to the issued command: its only rule, the pre-rule command frames and the first frame captured after the rule while it ran; this command's recorded result is in the summary)",
                command.IsFinished && command.IsStarted && rules.Count == 1 && rules[0].FromIssuedCommand == true && credit.Credited
                && Near(rules[0].InitiatorAboveGroundAtEntry, HoverAltitude, 0.02f) && Near(rules[0].InitiatorAboveGround, HoverAltitude, 0.02f) // at 0.5 m as the rule began and as it resolved
                && (bool)attackSummary["running_stanceHeldEveryFrame"]
                && attackSummary["running_footTurnSpreadDegrees"] != null && (float)attackSummary["running_footTurnSpreadDegrees"] < 10f, attackSummary);
            yield return EndTurn(turn);

            // The landing, recorded: back to the grounded stance.
            for (int attempt = 0; attempt < 6; attempt++)
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                if (turn.Unit == flyer) break;
                yield return EndTurn(turn);
            }

            if (turn?.Unit != flyer) { Check("hover combat: the flyer's next turn came", false, combat); yield break; }
            FrameCamera(flyer);
            yield return Seconds(1f);
            // Reach and movement cost with the stance on, then off: identical.
            var neutral = new JObject();
            combat["neutrality"] = neutral;
            // Each measurement records the flyer's own stance state and altitude: with the stance on it must be posed and
            // advancing, with it off its frame count must not move (a rig gone unsupported would otherwise make on and off
            // equal).
            long framesOnStart = product.HoverPoseFrames;
            yield return new WaitForEndOfFrame(); // ownership is read after the stance ran this frame (run 20261206T221428Z read it mid-frame)
            neutral["poseAtReachOnLow"] = PoseState(flyer);
            float reachOn = GeometryUtils.MechanicsDistance(flyer.Position, target.Position);
            // The engine's own reach decision (IsReach, both ways) at 0.5 m and, after the climb, at 1.5 m.
            neutral["reachWithStanceLow"] = NativeProbe.Reach(flyer, target);
            float cooldownBeforeOn = flyer.CombatState.Cooldown.MoveAction;
            CommandOutcome climbOn = Outcome(flyer, "ascend", neutral, "climbWithStance");
            float debitOn = flyer.CombatState.Cooldown.MoveAction - cooldownBeforeOn;
            yield return Seconds(0.7f);
            yield return new WaitForEndOfFrame(); // the reach query and the ownership read both after the stance ran this frame
            neutral["reachWithStanceHigh"] = NativeProbe.Reach(flyer, target);
            neutral["poseAtReachOnHigh"] = PoseState(flyer);
            Outcome(flyer, "descend", neutral, "descendWithStance");
            yield return Seconds(0.7f);
            long framesOnEnd = product.HoverPoseFrames;
            product.HoverPoseEnabled = false;
            yield return Seconds(0.3f);
            long framesOffStart = product.HoverPoseFrames;
            yield return new WaitForEndOfFrame(); // ownership is read after the stance ran this frame (run 20261206T221428Z read it mid-frame)
            neutral["poseAtReachOffLow"] = PoseState(flyer);
            float reachOff = GeometryUtils.MechanicsDistance(flyer.Position, target.Position);
            neutral["reachWithoutStanceLow"] = NativeProbe.Reach(flyer, target);
            float cooldownBeforeOff = flyer.CombatState.Cooldown.MoveAction;
            CommandOutcome climbOff = Outcome(flyer, "ascend", neutral, "climbWithoutStance");
            float debitOff = flyer.CombatState.Cooldown.MoveAction - cooldownBeforeOff;
            yield return Seconds(0.7f);
            yield return new WaitForEndOfFrame(); // the reach query and the ownership read both after the stance ran this frame
            neutral["reachWithoutStanceHigh"] = NativeProbe.Reach(flyer, target);
            neutral["poseAtReachOffHigh"] = PoseState(flyer);
            Outcome(flyer, "descend", neutral, "descendWithoutStance");
            yield return Seconds(0.7f);
            long framesOffEnd = product.HoverPoseFrames;
            product.HoverPoseEnabled = true;
            yield return Seconds(0.5f); // the stance blends in again over 0.3 s once switched back on
            neutral["poseFramesDuringOn"] = framesOnEnd - framesOnStart;
            neutral["poseFramesDuringOff"] = framesOffEnd - framesOffStart;
            // This flyer's own rig: posed with no failure and advancing between the two on-measurements, its leg rotations
            // held by the stance; frozen between the two off-measurements, with no write outstanding.
            Func<string, string> st = k => (string)neutral[k]["status"] ?? "";
            bool stanceToggled = framesOnEnd > framesOnStart && framesOffEnd == framesOffStart
                && new[] { "poseAtReachOnLow", "poseAtReachOnHigh" }.All(k => st(k).StartsWith("posed", StringComparison.Ordinal) && st(k).Contains("enabled=True") && !st(k).Contains("failed")
                    && ((string)neutral[k]["ownership"] ?? "").Contains(":owned"))
                && (long)neutral["poseAtReachOnHigh"]["rigFrames"] > (long)neutral["poseAtReachOnLow"]["rigFrames"]
                && new[] { "poseAtReachOffLow", "poseAtReachOffHigh" }.All(k => st(k).Contains("enabled=False") && !((string)neutral[k]["ownership"] ?? "").Contains(":owned"))
                && (long)neutral["poseAtReachOffHigh"]["rigFrames"] == (long)neutral["poseAtReachOffLow"]["rigFrames"]
                && new[] { "poseAtReachOnLow", "poseAtReachOffLow" }.All(k => (float?)neutral[k]["ownedAltitude"] == HoverAltitude && Near((float?)neutral[k]["entityAboveGround"], HoverAltitude, 0.02f))
                && new[] { "poseAtReachOnHigh", "poseAtReachOffHigh" }.All(k => (float?)neutral[k]["ownedAltitude"] == HoverAltitude + 1f && Near((float?)neutral[k]["entityAboveGround"], HoverAltitude + 1f, 0.02f)); // the entity measured at the claimed height
            neutral["stanceToggled"] = stanceToggled;
            neutral["reachDistanceWithStance"] = reachOn;
            neutral["reachDistanceWithoutStance"] = reachOff;
            neutral["engineDebitWithStance"] = debitOn;
            neutral["engineDebitWithoutStance"] = debitOff;
            bool reachSame = new[] { "Low", "High" }.All(h => SameReach(neutral["reachWithStance" + h], neutral["reachWithoutStance" + h]));
            neutral["reachDecisionsSame"] = reachSame;
            Check("hover combat: the stance changes neither the engine's reach decision (both ways, at 0.5 m and 1.5 m) nor the distance, nor the movement charged for a 1 m climb",
                reachSame && stanceToggled &&
                climbOn != null && climbOn.Accepted && climbOff != null && climbOff.Accepted
                && climbOn.AltitudeBefore == HoverAltitude && climbOn.AltitudeAfter == HoverAltitude + 1f && climbOff.AltitudeBefore == HoverAltitude && climbOff.AltitudeAfter == HoverAltitude + 1f
                && climbOn.SpentSeconds > 0f && Math.Abs(climbOn.SpentSeconds - climbOff.SpentSeconds) < 1e-5f && Math.Abs(debitOn - debitOff) < 1e-5f && Math.Abs(debitOn - climbOn.SpentSeconds) < 1e-4f
                && Math.Abs(reachOn - reachOff) < 1e-4f && product.OwnedAltitude(flyer) == HoverAltitude, neutral);

            var landing = new List<JObject>();
            var landed = new JObject();
            combat["landing"] = landed;
            // Restoration measured against the animator itself (Codex round 22): a recorder just before the stance (execution
            // order 31999) keeps each written bone's rotation as the frame's animation left it. While hovering, the stance
            // must differ from it on all six bones; after landing, all six must hold it exactly at the end of the frame (no
            // rotation left behind by the stance, which the feet's positions alone could miss).
            Transform landingAvatar = flyer.View.CharacterAvatar != null ? flyer.View.CharacterAvatar.transform : null;
            Transform[] landingBones = new[] { "L_Up_leg", "L_leg", "L_foot", "R_Up_leg", "R_leg", "R_foot" }.Select(n => landingAvatar == null ? null : Bone(landingAvatar, n)).ToArray();
            var recorder = flyer.View.gameObject.AddComponent<PreStanceRecorder>();
            recorder.Bones = landingBones;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removePreStanceRecorder", () => { if (recorder != null) UnityEngine.Object.Destroy(recorder); }));
            int hoverDifferFrames = 0;
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForEndOfFrame();
                if (recorder.Frame == Time.frameCount && landingBones.All(b => b != null)
                    && Enumerable.Range(0, landingBones.Length).All(k => !SameRotation(landingBones[k].localRotation, recorder.Seen[k]))) hoverDifferFrames++;
                yield return null;
            }

            landed["hoverFramesDifferingFromAnimator"] = hoverDifferFrames;
            // The clip opens on the hover (Codex round 14: a landing finished before the first capture would leave the
            // transition out), then the landing is issued and recorded to the grounded stance.
            yield return Clip("06-landing-grounded", 0.6f, flyer, landing, clips);
            List<JObject> beforeLanding = landing.ToList();
            CommandOutcome landOutcome = Outcome(flyer, "land", landed, "land");
            yield return Clip("06-landing-grounded", 3f, flyer, landing, clips, append: true);
            JObject landingSummary = Summary(landing.Skip(Math.Max(0, landing.Count - 8)).ToList());
            landingSummary["poseStatus"] = product.HoverPoseStatus(flyer);
            landingSummary["landAccepted"] = landOutcome?.Accepted;
            landingSummary["sourceAfterLanding"] = product.ActiveFlightSource(flyer);
            landingSummary["hoverFramesBeforeLanding"] = beforeLanding.Count;
            landingSummary["hoverFeetClearanceMinBeforeLanding"] = beforeLanding.Count > 0 ? beforeLanding.Min(x => F(x["feetClearance"])) : (float?)null;
            landingSummary["after"] = NativeProbe.Unit(flyer, product);
            stages.Add(new JObject { ["label"] = "hover-landing", ["summary"] = landingSummary });
            List<JObject> lastFrames = landing.Skip(Math.Max(0, landing.Count - 8)).ToList();
            // Each condition's inputs, per frame, so a failure names its cause (run 20261207T062732Z failed without them).
            landingSummary["openingFrames"] = new JArray(beforeLanding.Select(x => new JObject
            {
                ["frame"] = x["frame"], ["poseStatus"] = x["poseStatus"], ["valid"] = x["valid"], ["feetClearance"] = x["feetClearance"],
                ["kneeBendDegrees"] = x["kneeBendDegrees"], ["kneeBendMaxDegrees"] = x["kneeBendMaxDegrees"], ["thighFromDown"] = x["thighFromDown"],
                ["footBonesClearance"] = x["footBonesClearance"], ["footForward"] = x["footForward"],
            }));
            landingSummary["openingAppliedEveryFrame"] = AppliedEveryFrame(beforeLanding);
            landingSummary["lastFrames"] = new JArray(lastFrames.Select(x => new JObject
            {
                ["frame"] = x["frame"], ["valid"] = x["valid"], ["feetClearance"] = x["feetClearance"], ["feetClearanceHighest"] = x["feetClearanceHighest"],
                ["footForward"] = x["footForward"], ["footForwardLowest"] = x["footForwardLowest"],
            }));
            landingSummary["landedState"] = LandedState(flyer);
            int groundedAnimatorFrames = 0;
            var groundedMismatches = new JArray();
            for (int i = 0; i < 5; i++)
            {
                yield return new WaitForEndOfFrame();
                if (recorder.Frame == Time.frameCount && landingBones.All(b => b != null))
                {
                    string[] differing = Enumerable.Range(0, landingBones.Length).Where(k => !SameRotation(landingBones[k].localRotation, recorder.Seen[k])).Select(k => landingBones[k].name).ToArray();
                    if (differing.Length == 0) groundedAnimatorFrames++;
                    else groundedMismatches.Add(string.Join(",", differing));
                }

                yield return null;
            }

            UnityEngine.Object.Destroy(recorder);
            landingSummary["hoverFramesDifferingFromAnimator"] = hoverDifferFrames;
            landingSummary["groundedFramesHoldingAnimator"] = groundedAnimatorFrames;
            landingSummary["groundedMismatches"] = groundedMismatches;
            // After landing the feet are only required back at the floor, with the leading foot not behind the hip: the game's
            // own combat-ready stance may set the other foot well back (run 20261207T063539Z: 0.31 m forward and 0.28 m back,
            // stance off, clip reviewed), and the six rotations holding the animator's own values is the restoration proof.
            Check("hover: the landing clip opens on the hover stance (applied, legs hanging, feet trailing and clear) and, after landing, the flyer is on the ground in the ordinary stance (no stance applied: all six leg bones hold the animator's own rotations; both feet back at the floor)",
                // The stance itself on the opening frames (Codex round 16): applied that frame, the legs hanging and the feet
                // trailing as in the hover, not ordinary airborne legs that happen to clear the floor.
                // The release is this landing (Codex round 17): the command accepted, and the Wings still active after it.
                landOutcome != null && landOutcome.Accepted && product.ActiveFlightSource(flyer) == PlayBuff
                && beforeLanding.Count >= 2 && AppliedEveryFrame(beforeLanding)
                && beforeLanding.All(HangingOrDrawnUp)
                && LandedState(flyer) && product.HoverPoseStatus(flyer) == "not posed" && lastFrames.Count >= 5
                && lastFrames.All(x => (bool?)x["valid"] == true && F(x["feetClearance"]) >= -0.05f && F(x["feetClearanceHighest"]) < 0.2f && F(x["footForward"]) > -0.05f)
                && hoverDifferFrames == 3 && groundedAnimatorFrames == 5, landingSummary);
            yield return EndTurn(turn);
            JObject written = clips;
            Check("hover: the review clips were recorded without a capture error, with the leg mesh's renderer visibility flag set and every leg joint projected inside the crop in every captured frame (occlusion is judged by viewing the clips)", new[] { "01-grounded-idle", "02-hover-idle", "02b-hover-idle-3m", "03-hover-pose-off", "04-hover-travel", "05-hover-attack", "06-landing-grounded" }
                .All(n => (long?)written[n]?["bytes"] > 0 && (int?)written[n]?["frames"] >= 5 && string.IsNullOrEmpty((string)written[n]?["failure"])
                    && (int?)written[n]?["frames"] == (int?)written[n]?["samples"] && (int?)written[n]?["visibleFrames"] == (int?)written[n]?["samples"]
                    && (int?)written[n]?["legsInCropFrames"] == (int?)written[n]?["samples"]), written);
        }

        private IEnumerator HipsTooLow(UnitEntityData flyer, Func<Transform[]> liveLegs)
        {
            var stage = new JObject { ["label"] = "hover-hips-low" };
            stages.Add(stage);
            Transform avatar = flyer.View.CharacterAvatar != null ? flyer.View.CharacterAvatar.transform : null;
            Transform pelvis = Bone(avatar, "Pelvis");
            var lowered = flyer.View.gameObject.AddComponent<HipsLowered>();
            lowered.Pelvis = pelvis;
            var recorder = flyer.View.gameObject.AddComponent<PreStanceRecorder>();
            recorder.Resolve = liveLegs;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeHipsLowered", () =>
            {
                if (lowered != null) UnityEngine.Object.Destroy(lowered);
                if (recorder != null) UnityEngine.Object.Destroy(recorder);
            }));
            Action<JObject> againstAnimator = x =>
            {
                Transform[] bones = liveLegs();
                bool current = recorder != null && recorder.Frame == Time.frameCount && recorder.Seen != null && recorder.Bones != null
                    && bones.All(b => b != null) && Enumerable.Range(0, bones.Length).All(k => bones[k] == recorder.Bones[k]);
                x["animatorRecordCurrent"] = current;
                x["legsMatchAnimator"] = current && Enumerable.Range(0, bones.Length).All(k => SameRotation(bones[k].localRotation, recorder.Seen[k]));
                x["legsDifferFromAnimator"] = current && Enumerable.Range(0, bones.Length).All(k => !SameRotation(bones[k].localRotation, recorder.Seen[k]));
                x["pelvisLowered"] = lowered != null ? lowered.Drop : 0f;
            };
            var drawnUp = new List<JObject>();
            var withheld = new List<JObject>();
            var released = new List<JObject>();
            Func<List<JObject>, int, IEnumerator> take = (into, count) => SampleLegs(flyer, into, count, againstAnimator);

            lowered.Drop = 0.6f;
            yield return Seconds(0.8f); // the stance is on throughout; the fold follows the hips at once
            yield return take(drawnUp, 12);
            yield return Shot("pose-07-hips-lowered-legs-drawn-up");
            lowered.Drop = 1.0f;
            for (int i = 0; i < 3; i++) yield return null;
            yield return take(withheld, 12);
            yield return Shot("pose-08-hips-too-low-stance-withheld");
            lowered.Drop = 0f;
            UnityEngine.Object.Destroy(lowered);
            yield return Seconds(0.8f); // the stance blends in again from the animated legs
            yield return take(released, 8);
            UnityEngine.Object.Destroy(recorder);
            stage["drawnUp"] = Summary(drawnUp);
            stage["withheld"] = Summary(withheld);
            stage["released"] = Summary(released);
            stage["drawnUpFrames"] = new JArray(drawnUp.Select(Brief));
            stage["withheldFrames"] = new JArray(withheld.Select(Brief));
            stage["statusWhileWithheld"] = withheld.Count > 0 ? withheld[withheld.Count - 1]["poseStatus"] : null;
            Check("hover: with the hips lowered 0.6 m at 0.5 m (a test component moving the pelvis after the animation) the legs are drawn up, never into a seat, and every complete foot stays 5 cm clear of the surface on every frame",
                pelvis != null && drawnUp.Count >= 10 && AppliedEveryFrame(drawnUp) && drawnUp.All(x => HangingOrDrawnUp(x) && F(x["fold"]) > 0f && F(x["fold"]) < 0.999f
                    && F(x["completeFootClearance"]) >= FootClearMinimum - 0.005f && (bool?)x["legsDifferFromAnimator"] == true && (bool?)x["withheld"] != true), stage);
            Check("hover: with the hips lowered 1.0 m no fold can keep the feet clear and the stance is withheld: nothing is written (all six leg bones hold the animator's own rotations at the end of every frame, and the product reports the stance withheld on that frame); released, the legs hang free again with nothing drawn up",
                withheld.Count >= 10 && withheld.All(x => (bool?)x["withheld"] == true && (bool?)x["legsMatchAnimator"] == true && ((string)x["poseStatus"] ?? "").Contains("withheld:")
                    && F(x["ownedAltitude"]) == HoverAltitude && Near(F(x["entityAboveGround"]), HoverAltitude, 0.02f))
                && released.Count >= 5 && AppliedEveryFrame(released) && released.All(x => Hanging(x) && F(x["fold"]) == 0f && (bool?)x["withheld"] != true), stage);
        }

        private static JObject Brief(JObject x) => new JObject
        {
            ["frame"] = x["frame"], ["fold"] = x["fold"], ["withheld"] = x["withheld"], ["legsMatchAnimator"] = x["legsMatchAnimator"], ["completeFootClearance"] = x["completeFootClearance"],
            ["kneeBendMaxDegrees"] = x["kneeBendMaxDegrees"], ["thighFromDown"] = x["thighFromDown"], ["pelvisAboveEntity"] = x["pelvisAboveEntity"],
        };

        /// <summary>Leg samples at the end of consecutive frames, the camera kept on the unit, each annotated.</summary>
        private IEnumerator SampleLegs(UnitEntityData unit, List<JObject> into, int count, Action<JObject> annotate = null)
        {
            for (int i = 0; i < count; i++)
            {
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);
                yield return new WaitForEndOfFrame();
                JObject x = LegSample(unit);
                annotate?.Invoke(x);
                into.Add(x);
                yield return null;
            }
        }

        /// <summary>
        /// Test only: lowers the pelvis by <see cref="Drop"/> metres each frame after the animation and before the hover
        /// stance (execution orders 31998, 31999 for the recorder, 32000 for the stance), as an animation with low hips
        /// would. The animator's own value is put back when it did not rewrite the bone, so nothing accumulates.
        /// </summary>
        [DefaultExecutionOrder(31998)]
        private sealed class HipsLowered : MonoBehaviour
        {
            public Transform Pelvis;
            public float Drop;
            private Vector3 written, animated;
            private bool wrote;

            private void LateUpdate()
            {
                if (Pelvis == null) return;
                if (wrote && Pelvis.localPosition == written) Pelvis.localPosition = animated;
                else animated = Pelvis.localPosition;
                wrote = false;
                if (!(Drop > 0f)) return;
                Pelvis.position += Vector3.down * Drop;
                written = Pelvis.localPosition;
                wrote = true;
            }

            private void OnDestroy()
            {
                if (wrote && Pelvis != null && Pelvis.localPosition == written) Pelvis.localPosition = animated;
            }
        }

        private JObject PoseState(UnitEntityData unit) => new JObject
        {
            ["status"] = product.HoverPoseStatus(unit), ["frames"] = product.HoverPoseFrames, ["rigFrames"] = RigFrames(product.HoverPoseStatus(unit)),
            ["ownership"] = product.HoverPoseBoneOwnership(unit), ["ownedAltitude"] = product.OwnedAltitude(unit),
            ["entityAboveGround"] = NativeProbe.GroundBelow(unit.Position) is float g ? unit.Position.y - g : (float?)null,
        };

        private static KeyValuePair<string, Transform> Pair(string key, Transform value) => new KeyValuePair<string, Transform>(key, value);

        /// <summary>
        /// On every one of these captured frames this flyer's own rig applied the stance on that very frame: posed, enabled,
        /// no failure, and its applied-frame stamp equal to the captured frame.
        /// </summary>
        /// <summary>The product's documented blend-in time (HoverPose.BlendInSeconds).</summary>
        private const float BlendInSeconds = 0.3f;

        /// <summary>The result of <see cref="MeasureBlend"/>.</summary>
        private sealed class BlendMeasure
        {
            public int BaselineFrame = -1;
            public int Frames;
            public bool Consecutive;
            public float LargestStep;
            public List<float> Weights = new List<float>();
            public List<float> Times = new List<float>();
            public bool DurationMatched;
            public bool WeightRose;

            public void Write(JObject into, string prefix)
            {
                into[prefix + "BaselineFrame"] = BaselineFrame;
                into[prefix + "Frames"] = Frames;
                into[prefix + "FramesConsecutive"] = Consecutive;
                into[prefix + "LargestStepDegrees"] = LargestStep;
                into[prefix + "Weights"] = new JArray(Weights);
                into[prefix + "WeightRose"] = WeightRose;
                into[prefix + "Times"] = new JArray(Times);
                into[prefix + "DurationMatched"] = DurationMatched;
            }
        }

        /// <summary>
        /// A blend into the stance, every frame (Codex rounds 20 to 23): all six written bones' orientations (thighs, lower legs
        /// and feet) in the character's frame at the end of the frame before <paramref name="trigger"/> (the baseline) and at
        /// the end of every following frame for 1 s, with the largest change between consecutive frames (the frames' numbers
        /// checked consecutive) and the rig's own blend weight each frame, a positive one counted only with the rig's
        /// same-frame applied stamp. A snap would show as a single-frame jump far beyond the animation's own motion; the
        /// weight must start under half, rise through intermediate values and reach full, never falling.
        /// </summary>
        private IEnumerator MeasureBlend(UnitEntityData flyer, BlendMeasure result, Action trigger)
        {
            Transform avatar = flyer.View.CharacterAvatar != null ? flyer.View.CharacterAvatar.transform : null;
            Transform[] bones = new[] { "L_Up_leg", "L_leg", "L_foot", "R_Up_leg", "R_leg", "R_foot" }.Select(n => avatar == null ? null : Bone(avatar, n)).ToArray();
            Func<Quaternion[]> orientations = () =>
            {
                Quaternion inverse = Quaternion.Inverse(flyer.View.transform.rotation);
                return bones.Select(b => inverse * b.rotation).ToArray();
            };
            yield return new WaitForEndOfFrame();
            Quaternion[] previous = bones.Any(b => b == null) ? null : orientations();
            int previousFrame = Time.frameCount;
            result.BaselineFrame = previousFrame;
            yield return null;
            trigger();
            result.Consecutive = previous != null;
            for (float end = Time.realtimeSinceStartup + 1f; Time.realtimeSinceStartup < end && previous != null;)
            {
                yield return new WaitForEndOfFrame();
                if (bones.Any(b => b == null))
                {
                    result.Consecutive = false;
                    break;
                }

                Quaternion[] now = orientations();
                if (Time.frameCount != previousFrame + 1) result.Consecutive = false;
                previousFrame = Time.frameCount;
                result.LargestStep = Math.Max(result.LargestStep, now.Select((q, i) => Quaternion.Angle(previous[i], q)).Max());
                string status = product.HoverPoseStatus(flyer);
                float weight = StatusWeight(status);
                if (weight > 0f && !(status ?? "").Contains("appliedFrame=" + Time.frameCount + ";")) weight = -1f;
                result.Weights.Add(weight);
                result.Times.Add(Time.time); // the game time the stance's weight is computed from, this frame
                previous = now;
                result.Frames++;
                yield return null;
            }

            // The documented 0.3 s (Codex round 24): from the first frame (weight 0, the blend's start), every weight is the
            // elapsed game time over 0.3 s, capped at 1, to the status's three decimals.
            List<float> w = result.Weights, t = result.Times;
            result.DurationMatched = w.Count > 0 && w[0] == 0f && Enumerable.Range(0, w.Count).All(i => Math.Abs(w[i] - Math.Min(1f, (t[i] - t[0]) / BlendInSeconds)) <= 0.002f);
            result.WeightRose = w.Count > 0 && w[0] >= 0f && w[0] < 0.5f && w[w.Count - 1] == 1f
                && w.Any(x => x > 0f && x < 1f) && w.Zip(w.Skip(1), (a, b) => b >= a).All(x => x);
        }

        /// <summary>
        /// Records each given bone's local rotation just before the hover stance runs (execution order 32000), so after
        /// animation: the frame's animator output, against which the end of the frame is compared.
        /// </summary>
        [DefaultExecutionOrder(31999)]
        private sealed class PreStanceRecorder : MonoBehaviour
        {
            public Transform[] Bones;
            public Quaternion[] Seen;
            public int Frame = -1;

            /// <summary>When set, the bones are resolved again each frame (and <see cref="Bones"/> is what was recorded).</summary>
            public Func<Transform[]> Resolve;

            /// <summary>
            /// When set, each bone is given a mark rotation in Update, before the animator runs; <see cref="Written"/> says which
            /// bones no longer hold it just before the stance (the animator wrote them this frame).
            /// </summary>
            public bool Marking;
            public bool[] Written;
            private Transform[] marked;
            private Quaternion[] marks;
            private int markedFrame = -1;
            private static readonly Quaternion Mark = Quaternion.Euler(13.37f, 42.42f, 7.77f);

            /// <summary>Called by <see cref="AnimatorMark"/> at the start of the frame's updates.</summary>
            public void MarkNow()
            {
                if (!Marking) return;
                Transform[] bones = Resolve != null ? Resolve() : Bones;
                if (bones == null || bones.Any(b => b == null)) return;
                marked = bones;
                marks = new Quaternion[bones.Length];
                for (int k = 0; k < bones.Length; k++)
                {
                    bones[k].localRotation = Mark;
                    marks[k] = bones[k].localRotation; // as stored
                }

                markedFrame = Time.frameCount;
            }

            private void LateUpdate()
            {
                if (Resolve != null) Bones = Resolve();
                Written = Marking && markedFrame == Time.frameCount && marked != null && Bones != null && Bones.Length == marked.Length
                    ? Enumerable.Range(0, Bones.Length).Select(k => Bones[k] == marked[k] && Bones[k] != null && !SameRotation(Bones[k].localRotation, marks[k])).ToArray()
                    : null;
                if (Bones == null || Bones.Any(b => b == null)) return;
                Seen = Bones.Select(b => b.localRotation).ToArray();
                Frame = Time.frameCount;
            }
        }

        /// <summary>Marks the recorder's bones first among the frame's updates (execution order -32000), before animation.</summary>
        [DefaultExecutionOrder(-32000)]
        private sealed class AnimatorMark : MonoBehaviour
        {
            public PreStanceRecorder Recorder;

            private void Update() => Recorder?.MarkNow();
        }

        private static bool SameRotation(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        /// <summary>The rig's blend weight from the stance's status (0 before any rig; -1 when posed without one).</summary>
        private static float StatusWeight(string status)
        {
            if (status == "not posed") return 0f;
            return StatusValue(status, "weight=") ?? -1f;
        }

        /// <summary>A numeric field of the stance's status ("weight=", "fold=", "travel="), or null when it has none.</summary>
        private static float? StatusValue(string status, string key)
        {
            int at = status?.IndexOf(key, StringComparison.Ordinal) ?? -1;
            if (at < 0) return null;
            int stop = status.IndexOf(';', at);
            string value = stop < 0 ? status.Substring(at + key.Length) : status.Substring(at + key.Length, stop - at - key.Length);
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float w) ? w : (float?)null;
        }

        private static bool AppliedEveryFrame(List<JObject> frames)
        {
            foreach (JObject x in frames)
            {
                string status = (string)x["poseStatus"] ?? "";
                // The rig's own stamp of the last frame it applied the stance must be this captured frame.
                if (RigFrames(status) < 0 || !status.Contains("enabled=True") || status.Contains("failed") || x["frame"] == null
                    || !status.Contains("appliedFrame=" + (int)x["frame"] + ";")) return false;
            }

            return true;
        }

        /// <summary>This flyer's own posed-frame count from its stance status ("posed frames=N; ..."), or -1.</summary>
        private static long RigFrames(string status)
        {
            const string prefix = "posed frames=";
            if (status == null || !status.StartsWith(prefix, StringComparison.Ordinal)) return -1;
            int end = status.IndexOf(';');
            return long.TryParse(end < 0 ? status.Substring(prefix.Length) : status.Substring(prefix.Length, end - prefix.Length), out long n) ? n : -1;
        }

        /// <summary>The same native reach answer: IsReach both ways, distance and limit equal.</summary>
        private static bool SameReach(JToken on, JToken off)
        {
            if (on == null || off == null) return false;
            foreach (string way in new[] { "attackerToTarget", "targetToAttacker" })
            {
                JToken a = on[way], b = off[way];
                if (a?["isReach"] == null || b?["isReach"] == null || (bool)a["isReach"] != (bool)b["isReach"]) return false;
                if (Math.Abs((float)a["distanceTo"] - (float)b["distanceTo"]) > 1e-4f || Math.Abs((float)a["reachLimit"] - (float)b["reachLimit"]) > 1e-4f) return false;
            }

            return Math.Abs((float)on["mechanicsDistance"] - (float)off["mechanicsDistance"]) < 1e-4f;
        }

        /// <summary>The horizontal direction from the camera toward the scene (up the screen); the flyer's facing when unknown.</summary>
        private static Vector3 AwayFromCamera(UnitEntityData unit)
        {
            Camera camera = Game.Instance.UI.GetCameraRig()?.Camera;
            Vector3 forward = camera != null ? camera.transform.forward : unit.View.transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 1e-6f ? forward.normalized : unit.View.transform.forward;
        }

        /// <summary>Brings the camera close beside the flyer (zoomed in, looking across its facing).</summary>
        private static JObject FrameCamera(UnitEntityData unit)
        {
            var json = new JObject();
            try
            {
                CameraRig rig = Game.Instance.UI.GetCameraRig();
                if (rig == null) { json["rig"] = false; return json; }
                rig.ScrollToImmediately(unit.Position);
                // Zoomed fully in (run 20261206T193046Z: zoom 0 left the camera 38.5 m away; a side rotation also brought
                // trees between camera and flyer, so the default rotation is kept).
                rig.CameraZoom?.ForceSetZoomValue(1f);
                json["rig"] = true;
                json["yaw"] = unit.View.transform.eulerAngles.y;
                json["zoom"] = rig.CameraZoom?.CurrentNormalizePosition;
                if (rig.Camera != null) json["cameraDistance"] = Vector3.Distance(rig.Camera.transform.position, unit.Position);
            }
            catch (Exception exception)
            {
                json["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return json;
        }

        /// <summary>Records one clip (or appends to it) while sampling the legs every captured frame; saves it at the end.</summary>
        private IEnumerator Clip(string name, float seconds, UnitEntityData unit, List<JObject> samples, JObject clips, Func<bool> stop = null, bool follow = false, bool append = false, Action<JObject> annotate = null)
        {
            if (!clipRecorders.TryGetValue(name, out ClipRecorder recorder) || !append)
            {
                recorder = new ClipRecorder(480, 0.5f); // run 20261206T203606Z: a foot left a 0.4 crop during the attack
                clipRecorders[name] = recorder;
            }

            float began = Time.realtimeSinceStartup, end = began + seconds;
            // One full-resolution still per recording (the GIF is reduced to 252 colours): once the clip has run 0.8 s, or
            // half its length if that is sooner.
            bool stillTaken = false;
            float stillAfter = Math.Min(0.8f, seconds * 0.5f);
            while (Time.realtimeSinceStartup < end && (stop == null || !stop()))
            {
                if (!stillTaken && Time.realtimeSinceStartup - began >= stillAfter)
                {
                    stillTaken = true;
                    int number = clipStills.TryGetValue(name, out int taken) ? taken + 1 : 1;
                    clipStills[name] = number;
                    Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);
                    evidence.Shot("pose-" + name + (number > 1 ? "-" + number : ""));
                    yield return new WaitForEndOfFrame();
                    yield return null;
                }

                // Every clip keeps the camera on the flyer (runs 20261206T203606Z to 204806Z: after a single scroll the camera
                // drifted off it, leaving the flyer off screen, its animator culled, in the clips without follow).
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);
                int before = recorder.FrameCount;
                Rect? crop = null;
                yield return recorder.Capture(() => ScreenCentre(unit), r => crop = r); // waits for the end of the frame: the stance has been applied
                if (recorder.FrameCount > before)
                {
                    JObject sample = LegSample(unit, crop); // one sample per captured frame
                    annotate?.Invoke(sample);
                    samples.Add(sample);
                }
                yield return null;
                yield return null;
            }

            string path = Path.Combine(evidence.Directory, "clips", name + ".gif");
            long bytes = recorder.Save(path);
            evidence.WriteJson(Path.Combine("clips", name + "-samples.json"), new JArray(samples)); // the per-frame record
            clips[name] = new JObject
            {
                ["file"] = "clips/" + name + ".gif", ["frames"] = recorder.FrameCount, ["bytes"] = bytes, ["failure"] = recorder.Failure,
                ["samples"] = samples.Count, ["visibleFrames"] = samples.Count(x => (bool?)x["visible"] == true),
                ["legsInCropFrames"] = samples.Count(x => (bool?)x["legsInCrop"] == true),
            };
        }

        /// <summary>Where the unit's middle is on screen (0-1 in each axis), to centre the clip's crop on it.</summary>
        private static Vector2? ScreenCentre(UnitEntityData unit)
        {
            Camera camera = Game.Instance.UI.GetCameraRig()?.Camera;
            if (camera == null || unit?.View == null) return null;
            Vector3 p = camera.WorldToScreenPoint(unit.View.transform.position + Vector3.up * 1f);
            if (p.z <= 0f) return null;
            return new Vector2(p.x / Screen.width, p.y / Screen.height);
        }

        private readonly Dictionary<string, ClipRecorder> clipRecorders = new Dictionary<string, ClipRecorder>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> clipStills = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>The rendered legs and the unit's mechanical state, sampled at the end of a frame.</summary>
        private JObject LegSample(UnitEntityData unit, Rect? crop = null)
        {
            var s = new JObject { ["t"] = Math.Round(Time.realtimeSinceStartup, 3), ["valid"] = false };
            try
            {
                // The same bones the overlay uses: unique, active, under the character avatar.
                Transform root = unit.View.CharacterAvatar != null ? unit.View.CharacterAvatar.transform : null;
                Transform pelvis = Bone(root, "Pelvis"), lt = Bone(root, "L_Up_leg"), lc = Bone(root, "L_leg"), lf = Bone(root, "L_foot");
                Transform rt = Bone(root, "R_Up_leg"), rc = Bone(root, "R_leg"), rf = Bone(root, "R_foot");
                float? ground = NativeProbe.GroundBelow(unit.Position);
                s["entityY"] = unit.Position.y;
                s["entityX"] = unit.Position.x;
                s["entityZ"] = unit.Position.z;
                s["viewX"] = unit.View.transform.position.x;
                s["viewY"] = unit.View.transform.position.y;
                s["viewZ"] = unit.View.transform.position.z;
                s["carrierBits"] = FlightBits(unit.FlyHeight);
                s["poseStatus"] = product.HoverPoseStatus(unit);
                s["frame"] = Time.frameCount; // the captured frame (end of frame, after the stance)
                // Rendered: a visible skinned body mesh (the body itself, not only an attachment such as the wings).
                s["visible"] = unit.View.GetComponentsInChildren<SkinnedMeshRenderer>().Any(renderer => renderer.enabled && renderer.isVisible
                    && renderer.bones != null && renderer.bones.Any(b => b != null && (b.name == "L_leg" || b.name == "R_leg")));
                Transform pelvisBone = Bone(root, "Pelvis");
                if (pelvisBone != null) s["pelvisAboveEntity"] = pelvisBone.position.y - unit.Position.y;
                s["viewEntityDelta"] = Math.Abs(unit.View.transform.position.y - unit.Position.y);
                s["carrier"] = unit.FlyHeight;
                s["ownedAltitude"] = product.OwnedAltitude(unit);
                if (ground.HasValue) s["entityAboveGround"] = unit.Position.y - ground.Value;
                if (pelvis == null || lt == null || lc == null || lf == null || rt == null || rc == null || rf == null || !ground.HasValue) return s;
                // The overlay's own chain rule: thigh under the pelvis, lower leg under the thigh, foot under the lower leg.
                bool chains = pelvis != root && lt.IsChildOf(pelvis) && lc.IsChildOf(lt) && lf.IsChildOf(lc) && rt.IsChildOf(pelvis) && rc.IsChildOf(rt) && rf.IsChildOf(rc)
                    && lt != pelvis && rt != pelvis && lc != lt && rc != rt && lf != lc && rf != rc;
                s["chains"] = chains;
                if (!chains) return s;
                // The sampled legs are in the recorded crop: hips, knees and feet all project inside it.
                Camera camera = Game.Instance.UI.GetCameraRig()?.Camera;
                if (crop.HasValue && camera != null)
                    s["legsInCrop"] = new[] { lt, lc, lf, rt, rc, rf }.All(b =>
                    {
                        Vector3 p = camera.WorldToScreenPoint(b.position);
                        return p.z > 0f && crop.Value.Contains(new Vector2(p.x / Screen.width, p.y / Screen.height));
                    });
                Transform t = unit.View.transform;
                s["feetClearance"] = Math.Min(lf.position.y, rf.position.y) - ground.Value;
                s["kneeBendDegrees"] = Math.Min(Vector3.Angle(lc.position - lt.position, lf.position - lc.position), Vector3.Angle(rc.position - rt.position, rf.position - rc.position));
                s["footForward"] = Math.Max(Vector3.Dot(lf.position - lt.position, t.forward), Vector3.Dot(rf.position - rt.position, t.forward));
                // The hanging stance's own measures (Sprint 06), each leg and the worse of the two: how far the thigh and the
                // lower leg are from straight down, the larger knee bend, the feet below the knees, how far the further foot
                // trails its hip, and the lowest of every foot bone (ankles and toes) above the ground.
                s["thighFromDown"] = Math.Max(Vector3.Angle(lc.position - lt.position, Vector3.down), Vector3.Angle(rc.position - rt.position, Vector3.down));
                s["shinFromDown"] = Math.Max(Vector3.Angle(lf.position - lc.position, Vector3.down), Vector3.Angle(rf.position - rc.position, Vector3.down));
                s["kneeBendMaxDegrees"] = Math.Max(Vector3.Angle(lc.position - lt.position, lf.position - lc.position), Vector3.Angle(rc.position - rt.position, rf.position - rc.position));
                s["feetBelowKnees"] = lf.position.y < lc.position.y && rf.position.y < rc.position.y;
                s["footTrail"] = -Math.Min(Vector3.Dot(lf.position - lt.position, t.forward), Vector3.Dot(rf.position - rt.position, t.forward));
                s["footBonesClearance"] = new[] { lf, rf }.SelectMany(f => f.GetComponentsInChildren<Transform>(true)).Min(b => b.position.y) - ground.Value;
                // The complete feet (owner review of Sprint 06): each foot's lowest bone less the stance's own allowance for
                // the sole around the bones. (Grounded, the lowest foot bone lies within a centimetre of the surface the unit
                // stands on, so the allowance is on the safe side.) And whether the stance was withheld on this frame.
                s["completeFootClearance"] = (float)s["footBonesClearance"] - SoleBelowBone;
                s["withheld"] = ((string)s["poseStatus"] ?? "").Contains("withheldFrame=" + Time.frameCount + ";");
                s["fold"] = StatusValue((string)s["poseStatus"], "fold=");
                s["travelWeight"] = StatusValue((string)s["poseStatus"], "travel=");
                // Each foot separately (Codex round 18: the combined measures let one planted foot hide a raised one).
                s["feetClearanceHighest"] = Math.Max(lf.position.y, rf.position.y) - ground.Value;
                s["footForwardLowest"] = Math.Min(Vector3.Dot(lf.position - lt.position, t.forward), Vector3.Dot(rf.position - rt.position, t.forward));
                Vector3 l = t.InverseTransformVector(lf.position - pelvis.position), r = t.InverseTransformVector(rf.position - pelvis.position);
                s["leftFootLocal"] = NativeProbe.V(l);
                s["rightFootLocal"] = NativeProbe.V(r);
                // Each foot from its own hip, in the character's frame: a walk cycle moves this; the held stance does not (the
                // pelvis's own sway, which the pelvis-relative position above includes, does not move it).
                // Rotated into the character's frame without scaling, so the spread is in metres.
                s["leftFootFromHip"] = NativeProbe.V(Quaternion.Inverse(t.rotation) * (lf.position - lt.position));
                s["rightFootFromHip"] = NativeProbe.V(Quaternion.Inverse(t.rotation) * (rf.position - rt.position));
                // Each foot's orientation in the character's frame (the ankle's pitch and the leg's twist show here).
                // Every written leg bone's orientation in the character's frame: the thighs' and lower legs' roll, and the
                // ankles, show here even when the joint positions stay fixed.
                foreach (KeyValuePair<string, Transform> b in new[] { Pair("leftThighTurn", lt), Pair("leftCalfTurn", lc), Pair("leftFootTurn", lf),
                    Pair("rightThighTurn", rt), Pair("rightCalfTurn", rc), Pair("rightFootTurn", rf) })
                {
                    Quaternion q = Quaternion.Inverse(t.rotation) * b.Value.rotation;
                    s[b.Key] = new JArray(q.x, q.y, q.z, q.w);
                }
                s["valid"] = true;
            }
            catch (Exception exception)
            {
                s["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return s;
        }

        /// <summary>The one active transform with this name under the root, or null when there is none or more than one.</summary>
        private static Transform Bone(Transform root, string name)
        {
            if (root == null) return null;
            Transform[] matches = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).ToArray();
            return matches.Length == 1 && matches[0].gameObject.activeInHierarchy ? matches[0] : null;
        }

        private static int FlightBits(float value) => BitConverter.ToInt32(BitConverter.GetBytes(value), 0);

        private static float MinOf(List<JObject> samples, string key) => samples.Where(s => s[key] != null && s[key].Type != JTokenType.Null).Select(s => (float)s[key]).DefaultIfEmpty(float.NaN).Min();

        private static float MaxOf(List<JObject> samples, string key) => samples.Where(s => s[key] != null && s[key].Type != JTokenType.Null).Select(s => (float)s[key]).DefaultIfEmpty(float.NaN).Max();

        private static float AverageOf(List<JObject> samples, string key) => samples.Where(s => s[key] != null && s[key].Type != JTokenType.Null).Select(s => (float)s[key]).DefaultIfEmpty(float.NaN).Average();

        /// <summary>Per-phase summary; footLocalSpread is the largest movement of either foot relative to the pelvis.</summary>
        private static JObject Summary(List<JObject> samples)
        {
            float spread = 0f;
            foreach (string side in new[] { "leftFootLocal", "rightFootLocal" })
            {
                List<Vector3> points = samples.Where(s => s[side] != null).Select(s => new Vector3((float)s[side][0], (float)s[side][1], (float)s[side][2])).ToList();
                for (int i = 0; i < points.Count; i++)
                    for (int j = i + 1; j < points.Count; j++) spread = Math.Max(spread, Vector3.Distance(points[i], points[j]));
            }

            float fromHip = 0f;
            foreach (string side in new[] { "leftFootFromHip", "rightFootFromHip" })
            {
                List<Vector3> points = samples.Where(s => s[side] != null).Select(s => new Vector3((float)s[side][0], (float)s[side][1], (float)s[side][2])).ToList();
                for (int i = 0; i < points.Count; i++)
                    for (int j = i + 1; j < points.Count; j++) fromHip = Math.Max(fromHip, Vector3.Distance(points[i], points[j]));
            }

            float turn = 0f, legTurn = 0f;
            foreach (string side in new[] { "leftThighTurn", "leftCalfTurn", "rightThighTurn", "rightCalfTurn" })
            {
                List<Quaternion> turns = samples.Where(s => s[side] != null).Select(s => new Quaternion((float)s[side][0], (float)s[side][1], (float)s[side][2], (float)s[side][3])).ToList();
                for (int i = 0; i < turns.Count; i++)
                    for (int j = i + 1; j < turns.Count; j++) legTurn = Math.Max(legTurn, Quaternion.Angle(turns[i], turns[j]));
            }

            foreach (string side in new[] { "leftFootTurn", "rightFootTurn" })
            {
                List<Quaternion> turns = samples.Where(s => s[side] != null).Select(s => new Quaternion((float)s[side][0], (float)s[side][1], (float)s[side][2], (float)s[side][3])).ToList();
                for (int i = 0; i < turns.Count; i++)
                    for (int j = i + 1; j < turns.Count; j++) turn = Math.Max(turn, Quaternion.Angle(turns[i], turns[j]));
            }

            return new JObject
            {
                ["samples"] = samples.Count, ["valid"] = samples.Count(s => (bool?)s["valid"] == true), ["footTurnSpreadDegrees"] = turn, ["legTurnSpreadDegrees"] = legTurn, ["footFromHipSpread"] = fromHip,
                ["feetClearanceMin"] = MinOf(samples, "feetClearance"), ["feetClearanceMax"] = MaxOf(samples, "feetClearance"),
                ["kneeBendMin"] = MinOf(samples, "kneeBendDegrees"), ["footForwardMax"] = MaxOf(samples, "footForward"),
                ["kneeBendMax"] = MaxOf(samples, "kneeBendMaxDegrees"), ["thighFromDownMax"] = MaxOf(samples, "thighFromDown"), ["shinFromDownMax"] = MaxOf(samples, "shinFromDown"),
                ["footTrailMax"] = MaxOf(samples, "footTrail"), ["footBonesClearanceMin"] = MinOf(samples, "footBonesClearance"),
                ["foldMax"] = MaxOf(samples, "fold"), ["travelWeightMax"] = MaxOf(samples, "travelWeight"),
                ["completeFootClearanceMin"] = MinOf(samples, "completeFootClearance"), ["withheldFrames"] = samples.Count(x => (bool?)x["withheld"] == true),
                ["entityAboveGroundMin"] = MinOf(samples, "entityAboveGround"), ["entityAboveGroundMax"] = MaxOf(samples, "entityAboveGround"),
                ["viewEntityDeltaMax"] = MaxOf(samples, "viewEntityDelta"), ["footLocalSpread"] = spread,
                ["pelvisAboveEntityMin"] = MinOf(samples, "pelvisAboveEntity"), ["pelvisAboveEntityMax"] = MaxOf(samples, "pelvisAboveEntity"),
            };
        }
    }
}
