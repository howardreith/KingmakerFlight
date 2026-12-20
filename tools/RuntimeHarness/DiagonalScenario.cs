using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S08-B native scenario ("s08-diagonal", run as "s08-diagonal-open"): one continuous flight out of combat. Input tier:
    /// injected gesture reads (Ctrl, pointer height, the pinned point); the flights themselves are the game's own moves.
    /// On level ground A flies 8 m forward from 0.5 m to 4.5 m and back, and around a corner of a natural obstacle; every
    /// rendered frame from the click on (after the product's own writes) the expected altitude at the distance actually
    /// flown along the route is compared with the flight controller's altitude and the carrier, and with the entity's and
    /// the rendered model's height above the ground under them at that frame; the final correction on arrival is read.
    /// Then the flight is stopped halfway (it must stay at the height reached beyond every old completion delay), paused and
    /// blocked (traced frame by frame from the trigger to the release), and stopped just short of its point. Then a press
    /// on A's Wings icon is held across a corner, held across the arrival, and discarded by a change of selection, and a
    /// blocked A is moved into the last 15 cm of its route without a new command. A short clip and a timestamped trace are
    /// written with the evidence.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float GlideStart = 0.5f, GlideTarget = 4.5f, GlideLength = 8f;

        // Four whole metres up from the gesture's start (the dead zone, then 40 pixels a metre).
        private const float GlideUpPixels = 135f;

        private IEnumerator Diagonal(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "diagonal", ["diagonal"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landDiagonalParticipants", () => LandIfHeld(a, b)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("unpauseDiagonal", () => { if (Game.Instance.IsPaused) Game.Instance.IsPaused = false; }));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2.5f);
            var setup = new JObject { ["aimReady"] = product.AimReady, ["atTakeoffHeight"] = ReachedStep(a, GlideStart) };
            record["setup"] = setup;

            // A straight, open 8 m course: the preview's route has two points and is 8 m long.
            Vector3 home = GroundOf(a), dir = Vector3.zero, far = Vector3.zero;
            foreach (Vector3 candidate in Directions(AwayFromCamera(a)))
            {
                Vector3 point = Node(home + candidate * GlideLength);
                if ((point - (home + candidate * GlideLength)).To2D().magnitude > 0.2f) continue;
                var probe = new JObject();
                yield return AimTo(a, point, GlideUpPixels, probe, "probe");
                float[] route = product.AimPreviewRoute;
                yield return ReleaseAim(4);
                if (route != null && route.Length == 6 && Math.Abs(((float?)probe["probe"]["routeMetres"] ?? 0f) - GlideLength) < 0.2f && (bool)probe["probe"]["allowed"])
                {
                    dir = candidate;
                    far = point;
                    setup["course"] = probe["probe"];
                    break;
                }
            }

            setup["courseFound"] = dir != Vector3.zero;
            Check("diagonal setup: A is airborne at 0.5 m out of combat with a straight, open 8 m course on level ground",
                product.AimReady && takeoff != null && takeoff.Accepted && (bool)setup["atTakeoffHeight"] && dir != Vector3.zero, setup);
            if (dir == Vector3.zero) yield break;

            var flights = new JObject();
            record["flights"] = flights;
            // A tooltip the desktop's resting pointer opened over the interface would cover part of the film (s08-aim-steady).
            record["hoverTooltipsClosed"] = ClipRecorder.CloseHoverTooltips();
            var clip = new ClipRecorder(480, 0.8f);

            // 1. Climb: 8 m forward, 0.5 m to 4.5 m (filmed).
            yield return Glide(a, home, far, GlideStart, GlideUpPixels, flights, "climb", clip);
            string clipPath = Path.Combine(evidence.Directory, "clips", "s08-diagonal-climb.gif");
            record["clip"] = new JObject { ["frames"] = clip.FrameCount, ["steps"] = flights["climb"]?["sampledFrames"], ["every"] = FilmEvery, ["bytes"] = clip.Save(clipPath), ["failure"] = clip.Failure };
            // Filming is judged apart from the flight itself: a climb that flew but left no clip did not film.
            JToken film = record["clip"];
            Check("diagonal film: the climb was filmed on every third of its sampled frames and its clip was written",
                AimSteadyRules.Filmed((int)film["frames"], (int?)film["steps"] ?? 0, FilmEvery, (long)film["bytes"], (string)film["failure"]), film);
            // 2. Descent: the same course back, 4.5 m to 0.5 m.
            yield return Glide(a, far, home, GlideTarget, -GlideUpPixels, flights, "descent", null);
            Check("diagonal climb and descent: over the straight 8 m course the altitude followed the distance flown (0.5, 1.5, 2.5, 3.5, 4.5 m at 0, 2, 4, 6, 8 m, and back), controller, carrier, entity and model together, with a small final correction",
                GlideFollowed(flights["climb"], GlideStart, GlideTarget) && GlideFollowed(flights["descent"], GlideTarget, GlideStart), flights);

            // 3. Around a corner: the distance is measured along the route's own pieces.
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDiagonalNavmesh", () => RestoreNavmesh(terrain)));
            yield return SurveyTerrain(a, record, terrain);
            var corner = new JObject();
            flights["corner"] = corner;
            KeyValuePair<Vector3, Vector3>? cornerPair = null;
            foreach (KeyValuePair<Vector3, Vector3> pair in terrain.GapPairs.Take(4))
            {
                var reach = new JObject();
                yield return FlyTo(a, pair.Key, reach);
                if ((float)reach["fromPoint"] > 0.3f) continue;
                Reset(a, GlideStart);
                yield return Seconds(1.5f);
                var probe = new JObject();
                yield return AimTo(a, pair.Value, GlideUpPixels, probe, "probe");
                float[] route = product.AimPreviewRoute;
                yield return ReleaseAim(4);
                if (route == null || route.Length / 3 < 3 || !(bool)probe["probe"]["allowed"]) continue;
                yield return Glide(a, GroundOf(a), pair.Value, GlideStart, GlideUpPixels, flights, "corner", null);
                cornerPair = pair;
                break;
            }

            Check("diagonal corner: around a natural obstacle the altitude followed the distance flown along the route's pieces, with no reset at the corners",
                flights["corner"] is JObject c && (int?)c["routePoints"] >= 3 && GlideFollowed(c, GlideStart, GlideTarget), flights["corner"]);

            // 4-7. Interruptions on the straight course: Stop halfway, a pause, a blocked move, a Stop just short.
            yield return BackHome(a, home);
            yield return Interrupted(a, home, far, flights, "stopHalfway", s => s >= GlideLength * 0.5f, i => Game.Instance.UI.SelectionManager.Stop(), null);
            yield return BackHome(a, home);
            yield return Interrupted(a, home, far, flights, "paused", s => s >= GlideLength * 0.5f, i => Game.Instance.IsPaused = true,
                i => Game.Instance.IsPaused = false);
            yield return BackHome(a, home);
            yield return Interrupted(a, home, far, flights, "blocked", s => s >= GlideLength * 0.5f, i => a.Descriptor.State.AddCondition(UnitCondition.CantMove, null),
                i => a.Descriptor.State.RemoveCondition(UnitCondition.CantMove));
            yield return BackHome(a, home);
            yield return Interrupted(a, home, far, flights, "shortOfArrival", s => s >= GlideLength - 0.3f, i => Game.Instance.UI.SelectionManager.Stop(), null);

            JObject stop = (JObject)flights["stopHalfway"], pause = (JObject)flights["paused"], block = (JObject)flights["blocked"], shortly = (JObject)flights["shortOfArrival"];
            Check("diagonal stop: stopped halfway, A stayed at the height reached (about 2.5 m) for 3 s beyond every old completion delay; stopped 30 cm short, no snap to 4.5 m",
                StayedAt(stop, 2.5f, 0.25f) && StayedAt(shortly, GlideStart + (GlideTarget - GlideStart) * (GlideLength - 0.3f) / GlideLength, 0.25f), new JObject { ["stop"] = stop, ["short"] = shortly });
            Check("diagonal pause: on every frame the engine reported paused, from the first one, nothing moved and the height did not change (under 1 mm), the first paused frame included; and after it the flight went on to 4.5 m at its point",
                pause != null && (bool?)pause["fired"] == true && (bool?)pause["traceCovered"] == true && (int?)pause["effectiveFrame"] >= 0 && (float?)pause["heightChangeWhileHeld"] < 0.001f
                    && (float?)pause["movedWhileHeld"] < 0.02f && (float?)pause["entryHeightChange"] < 0.001f && (bool?)pause["arrivedAfter"] == true, pause);
            Check("diagonal blocked: on every frame the engine reported A unable to move, from the first one, the height did not change (under 1 mm), the first blocked frame included; the order then went on or ended at the height reached, never jumped",
                block != null && (bool?)block["fired"] == true && (bool?)block["traceCovered"] == true && (int?)block["effectiveFrame"] >= 0 && (float?)block["heightChangeWhileHeld"] < 0.001f
                    && (float?)block["entryHeightChange"] < 0.001f && (float?)block["largestJumpAfter"] < 0.3f, block);

            // 8-11. A held press on A's Wings icon (review of S08-B on DESKTOP) and a displacement into the end while blocked.
            yield return HeldAndDisplaced(a, b, wingsA, home, far, cornerPair, flights);
            evidence.WriteJson("s08-diagonal-trace", record);
        }

        /// <summary>
        /// Per rendered frame, after every Update (and so after the product's own writes): the callback set while a trace runs.
        /// A callback that throws is stopped and its failure recorded, so the trace it was writing is judged as cut short.
        /// </summary>
        private sealed class FrameProbe : MonoBehaviour
        {
            public static Action Each;
            public static string Failure;

            private void LateUpdate()
            {
                try { Each?.Invoke(); }
                catch (Exception e)
                {
                    Each = null;
                    Failure = "frame " + Time.frameCount + ": " + e.GetType().Name + ": " + e.Message;
                }
            }
        }

        private static GameObject frameProbe;

        private void StartFrameProbe(Action each)
        {
            if (frameProbe == null)
            {
                frameProbe = new GameObject("FlightHarnessFrameProbe");
                frameProbe.AddComponent<FrameProbe>();
                scenarioCleanups.Add(new KeyValuePair<string, Action>("stopFrameProbe", () =>
                {
                    FrameProbe.Each = null;
                    if (frameProbe != null) UnityEngine.Object.Destroy(frameProbe);
                    frameProbe = null;
                }));
            }

            FrameProbe.Failure = null;
            FrameProbe.Each = each;
        }

        private static void StopFrameProbe() => FrameProbe.Each = null;

        // The segment the product's order is flying (from its leg state, "segment=K/N"), or -1.
        private int SegmentNow()
        {
            Match m = Regex.Match(product.AimLegState ?? "", @"segment=(\d+)/");
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }

        /// <summary>
        /// The held-press and displacement cases. (a) Discarded: a press on A's Wings icon during a climb, the selection
        /// changed to B (whose Wings sit in that bar position) and the button released there: the click is refused, and the
        /// press's hold on A's height must end with it. (b) Across a corner: a press held from a third of a cornered climb
        /// until A has passed a corner, then released without a click (the pointer leaves the button): no height written
        /// while held, and no jump after. (c) Across the arrival: a press held from halfway until the order ends: A stays at
        /// the height of the press through the arrival, and the press's own click then decides (it lands A). (d) A blocked
        /// halfway, moved into the last 15 cm of its route without a new command, then unblocked: only the last step's worth
        /// of the displacement may be credited, so the height must not rise towards 4.5 m.
        /// </summary>
        private IEnumerator HeldAndDisplaced(UnitEntityData a, UnitEntityData b, ActivatableAbility wingsA, Vector3 home, Vector3 far, KeyValuePair<Vector3, Vector3>? cornerPair, JObject flights)
        {
            var setup = new JObject();
            flights["heldSetup"] = setup;
            // The presses are Unity pointer events sent to the slot in the game's own process; the desktop's focus is only
            // observed, never taken (review of S08-B on DESKTOP).
            setup["gameForeground"] = NativeKeyboard.IsGameForeground();
            setup["pressPath"] = "in-process Unity pointer events on the action bar slot (ExecuteEvents); no foreground acquisition";
            ActivatableAbility wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            Select(a);
            yield return Seconds(0.5f);
            setup["aSlot"] = EnsureWingsSlot(a, wingsA);
            int indexA = WingsIndex(a, wingsA);
            Select(b);
            yield return Seconds(0.5f);
            setup["bSlot"] = EnsureWingsSlot(b, wingsB);
            if (indexA >= 0 && WingsIndex(b, wingsB) != indexA) b.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility { ActivatableAbility = wingsB, Unit = b }, indexA);
            Select(a);
            yield return Seconds(0.5f);

            // (a) A press discarded by a change of selection.
            yield return BackHome(a, home);
            var discarded = new JObject();
            flights["heldDiscarded"] = discarded;
            yield return HeldPress(a, b, wingsA, home, far, null, discarded, s => s >= GlideLength * 0.3f, "discard");

            // (b) A press held across a corner, released without a click.
            var cornered = new JObject();
            flights["heldCorner"] = cornered;
            if (cornerPair.HasValue)
            {
                var reach = new JObject();
                yield return FlyTo(a, cornerPair.Value.Key, reach);
                Reset(a, GlideStart);
                yield return Seconds(1.5f);
                yield return HeldPress(a, b, wingsA, cornerPair.Value.Key, cornerPair.Value.Value, null, cornered, s => s >= 0f, "corner");
            }

            // (d) A displacement into the end while blocked, and (e) a small shift while blocked (before (c), which lands A).
            yield return BackHome(a, home);
            var displaced = new JObject();
            flights["displacedIntoEnd"] = displaced;
            yield return DisplacedIntoEnd(a, home, far, displaced, GlideLength * 0.5f, 0f);
            yield return BackHome(a, home);
            var nudged = new JObject();
            flights["nudgedWhileBlocked"] = nudged;
            yield return DisplacedIntoEnd(a, home, far, nudged, GlideLength - 0.3f, 0.12f);

            // (g) A pause and a block between the move finishing and the arrival being processed; (h) a repeated block; (i) a
            // gradual shift while blocked.
            yield return BackHome(a, home);
            var pausedEnd = new JObject();
            flights["pausedAtArrival"] = pausedEnd;
            yield return HeldAtEnd(a, far, pausedEnd, true, false);
            yield return BackHome(a, home);
            var blockedEnd = new JObject();
            flights["blockedAtArrival"] = blockedEnd;
            yield return HeldAtEnd(a, far, blockedEnd, false, false);
            yield return BackHome(a, home);
            var shoved = new JObject();
            flights["shovedAsReleased"] = shoved;
            yield return ShiftCase(a, home, far, shoved, "shove");
            yield return BackHome(a, home);
            var opposing = new JObject();
            flights["opposingShifts"] = opposing;
            yield return ShiftCase(a, home, far, opposing, "opposing");
            yield return BackHome(a, home);
            var idle = new JObject();
            flights["shiftedBeforeMoving"] = idle;
            yield return ShiftCase(a, home, far, idle, "idle");
            yield return BackHome(a, home);
            var pausedFinished = new JObject();
            flights["pausedAfterMoveFinished"] = pausedFinished;
            yield return HeldAtEnd(a, far, pausedFinished, true, true);
            yield return BackHome(a, home);
            var blockedFinished = new JObject();
            flights["blockedAfterMoveFinished"] = blockedFinished;
            yield return HeldAtEnd(a, far, blockedFinished, false, true);
            yield return BackHome(a, home);
            var pausedRelease = new JObject();
            flights["heldReleasedWhilePaused"] = pausedRelease;
            yield return HeldPress(a, b, wingsA, home, far, null, pausedRelease, s => s >= GlideLength * 0.5f, "paused");
            yield return BackHome(a, home);
            var reblocked = new JObject();
            flights["reblocked"] = reblocked;
            yield return Reblocked(a, far, reblocked);
            yield return BackHome(a, home);
            var drifted = new JObject();
            flights["driftedWhileBlocked"] = drifted;
            yield return DisplacedIntoEnd(a, home, far, drifted, GlideLength - 0.3f, -0.12f);

            // (f) A press held to the last half metre and released there without a click, the order still pending.
            yield return BackHome(a, home);
            var late = new JObject();
            flights["heldLate"] = late;
            yield return HeldPress(a, b, wingsA, home, far, null, late, s => s >= GlideLength * 0.5f, "late");

            // (c) A press held across the arrival; its click decides.
            yield return BackHome(a, home);
            var arrival = new JObject();
            flights["heldArrival"] = arrival;
            yield return HeldPress(a, b, wingsA, home, far, null, arrival, s => s >= GlideLength * 0.5f, "arrival");

            float speed = a.CurrentSpeedMps;
            float lastStepRise = (GlideTarget - GlideStart) / GlideLength * (speed * 0.1f + 0.05f) + 0.03f;
            displaced["speedMps"] = speed;
            displaced["largestRiseAllowed"] = lastStepRise;
            Check("diagonal held press discarded: a press on A's Wings icon during a climb, released after the selection changed to B, was refused, and its hold on A's height ended with it (the climb went on from the height held to 4.5 m at its point, no frame from the release on changing it by more than the resumed slope allows)",
                HeldCovered(discarded) && (bool?)discarded["pressed"] == true && (int?)discarded["selectionRefusals"] == 1 && (float?)discarded["heightChangeWhileHeld"] < 0.001f
                    && (float?)discarded["largestFrameChangeAfter"] <= (float?)discarded["largestFrameChangeAllowed"] && Math.Abs(((float?)discarded["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, discarded);
            Check("diagonal held press corner: a press held across a corner of a cornered climb wrote no height while held, the corner included, and after its release without a click the climb went on to 4.5 m, no frame from the release on changing it by more than the resumed slope allows",
                HeldCovered(cornered) && (bool?)cornered["pressed"] == true && (bool?)cornered["passedCornerWhileHeld"] == true && (float?)cornered["heightChangeWhileHeld"] < 0.001f
                    && (float?)cornered["largestFrameChangeAfter"] <= (float?)cornered["largestFrameChangeAllowed"] && Math.Abs(((float?)cornered["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, cornered);
            Check("diagonal held press arrival: a press held from halfway through the arrival kept A at the height of the press (nothing written on the way or at arrival), the order ended at that height, and the press's own click then decided (it landed A)",
                (string)arrival["probeFailure"] == null && (bool?)arrival["pressed"] == true && (bool?)arrival["orderEndedWhileHeld"] == true && (float?)arrival["heightChangeWhileHeld"] < 0.001f
                    && ((string)arrival["lastOrder"] ?? "").Contains("a press on the Wings action held the height") && (bool?)arrival["landedByClick"] == true, arrival);
            Check("diagonal held press late: a press held to the last half metre and released there without a click, the order still pending, gained height after the release no faster than 2 m for each metre actually flown since (every pending frame), and the order's completion changed it by at most the 25 cm arrival correction",
                HeldCovered(late) && (bool?)late["pressed"] == true && (bool?)late["releasedPending"] == true && (float?)late["heightChangeWhileHeld"] < 0.001f
                    && (float?)late["resumedExcess"] <= 0.01f && (float?)late["completionChange"] <= 0.251f, late);
            Check("diagonal displaced into the end: a blocked A moved into the last 15 cm of its route without a new command earned no more than the last step's worth of height, and never the rest of the climb",
                (string)displaced["probeFailure"] == null && (bool?)displaced["moved"] == true && (float?)displaced["largestRise"] <= lastStepRise && (float?)displaced["heightAfter"] < GlideTarget - 1f, displaced);
            Check("diagonal nudged while blocked: A, stationary and unable to move 30 cm short of its point with the order pending, shifted 12 cm into the arrival radius without a new command, earned no progress and no height while blocked (under 1 mm), and the shift was never credited afterwards, the completion included (it added no more than the physical shortfall to the route's end)",
                (string)nudged["probeFailure"] == null && (bool?)nudged["moved"] == true && (bool?)nudged["pendingBeforeMove"] == true && (bool?)nudged["stationaryBeforeMove"] == true
                    && (float?)nudged["progressWhileBlocked"] < 0.001f && (float?)nudged["heightChangeWhileBlocked"] < 0.001f && (float?)nudged["shiftCredited"] <= 0.02f && ShiftedSettled(nudged), nudged);
            Check("diagonal drifted while blocked: the same 12 cm shift made gradually (150 steps of 0.8 mm while blocked) earned no progress and no height while blocked and was never credited afterwards, the completion included",
                (string)drifted["probeFailure"] == null && (bool?)drifted["moved"] == true && (bool?)drifted["stationaryBeforeMove"] == true
                    && (float?)drifted["progressWhileBlocked"] < 0.001f && (float?)drifted["heightChangeWhileBlocked"] < 0.001f && (float?)drifted["shiftCredited"] <= 0.02f && ShiftedSettled(drifted), drifted);
            // Amended scope (owner amendment of 2026-12-14): a shift made as a block clears may be credited up to one plausible
            // step at the boundary; the original requirement (nothing credited) failed in run 20261214T050236Z (11.8 cm) and that
            // run stays recorded as 25/27. Larger shifts, shifts during the block and ordinary movement keep their own checks.
            float shoveCredit = (float?)shoved["shiftCredited"] ?? float.NaN;
            float shoveStep = (float?)shoved["boundaryStep"] ?? 0f;
            var limitations = new JArray();
            result["knownLimitations"] = limitations;
            limitations.Add(new JObject
            {
                ["case"] = "diagonal shoved as released", ["amendment"] = "owner amendment of 2026-12-14",
                ["shiftMetres"] = shoved["shiftMetres"], ["creditedMetres"] = shoved["shiftCredited"], ["boundaryStepMetres"] = shoveStep,
                ["heightEffectMetres"] = float.IsNaN(shoveCredit) ? (float?)null : shoveCredit * (GlideTarget - GlideStart) / Math.Max(0.001f, (float?)shoved["routeMetres"] ?? 8f),
                ["bound"] = "speed × frame time + 1 cm, on the frame the block clears; speed-, frame- and slope-dependent, not a fixed cap",
            });
            Check("diagonal shoved as released (known limitation, owner amendment of 2026-12-14): A, stationary under a block halfway, shifted 12 cm forward in the same frame the block was cleared (before Flight's next look); the shift was credited at most one plausible step at the block's boundary (speed × frame time + 1 cm, recorded) and never more than the shift; A flew on and completed at the height its credited progress earns",
                (string)shoved["probeFailure"] == null && (bool?)shoved["moved"] == true && DiagonalRules.WithinBoundaryStep(shoveCredit, (float?)shoved["shiftMetres"] ?? 0f, shoveStep) && ShiftedSettled(shoved), shoved);
            Check("diagonal opposing shifts: A, stationary under a block halfway, moved 20 cm back and then 20 cm forward to the same point, kept the progress it had earned (never less), flew on and completed at 4.5 m",
                (string)opposing["probeFailure"] == null && (bool?)opposing["moved"] == true && (float?)opposing["progressLost"] <= 0.001f && ShiftedSettled(opposing)
                    && Math.Abs(((float?)opposing["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, opposing);
            // Judged only when the shift landed in its window (after the click, before the move began); otherwise it is reported
            // as not observed, with its measurements (owner amendment of 2026-12-14: the native case never reached its window;
            // the offline regression covers a shift seen while the agent is idle).
            if ((bool?)idle["shiftedBeforeMoving"] == true)
                Check("diagonal shifted before moving: A shifted 5 cm forward after the click and before its move began earned nothing for the shift and completed at the height its own flight earned",
                    (string)idle["probeFailure"] == null && (bool?)idle["moved"] == true && (float?)idle["shiftCredited"] <= 0.02f && ShiftedSettled(idle), idle);
            else
            {
                var idleRecord = new JObject { ["case"] = "diagonal shifted before moving", ["amendment"] = "owner amendment of 2026-12-14",
                    ["reason"] = "the shift did not land between the click and the move's start (the move had begun)" };
                foreach (string key in new[] { "shiftedBeforeMoving", "shiftMetres", "shiftCredited", "progressBefore", "progressAtEnd", "routeMetres", "heightAfter", "lastOrder", "probeFailure" })
                    idleRecord[key] = idle[key];
                result["notObserved"] = new JArray(idleRecord);
            }
            Check("diagonal reblocked: blocked twice on the way without being moved, A lost none of the distance it flew (its confirmed progress, measured at both releases, within one step of the distance flown) and arrived at 4.5 m; nothing was written while blocked",
                (string)reblocked["probeFailure"] == null && (int?)reblocked["blocks"] == 2 && (int?)reblocked["releasesMeasured"] == 2 && (float?)reblocked["largestProgressDeficit"] <= 0.2f && (float?)reblocked["heightChangeWhileBlocked"] < 0.001f
                    && Math.Abs(((float?)reblocked["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, reblocked);
            foreach (KeyValuePair<string, JObject> held in new[] { new KeyValuePair<string, JObject>("paused", pausedEnd), new KeyValuePair<string, JObject>("unable to move", blockedEnd) })
                Check("diagonal " + (held.Key == "paused" ? "paused" : "blocked") + " near the arrival: held (" + held.Key + ") within 20 cm of the route's end, nothing was written and the arrival was not processed while held, the order still pending; released, it arrived at 4.5 m",
                    (string)held.Value["probeFailure"] == null && (bool?)held.Value["fired"] == true && (float?)held.Value["heightChangeWhileHeld"] < 0.001f && (bool?)held.Value["pendingThroughHold"] == true
                        && Math.Abs(((float?)held.Value["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, held.Value);
            foreach (KeyValuePair<string, JObject> held in new[] { new KeyValuePair<string, JObject>("paused", pausedFinished), new KeyValuePair<string, JObject>("unable to move", blockedFinished) })
                Check("diagonal " + (held.Key == "paused" ? "paused" : "blocked") + " after the move finished: held (" + held.Key + ") on a frame the harness saw A's native move finished with the Flight order still pending, nothing was written and the arrival was not processed while held; released, the order completed at 4.5 m",
                    (string)held.Value["probeFailure"] == null && (bool?)held.Value["fired"] == true && (bool?)held.Value["moveFinishedAtHold"] == true && (float?)held.Value["heightChangeWhileHeld"] < 0.001f
                        && (bool?)held.Value["pendingThroughHold"] == true && Math.Abs(((float?)held.Value["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, held.Value);
            Check("diagonal held press released while paused: a press held from halfway, the game paused, the press released during the pause: nothing was written while paused, after the pause the climb gained height no faster than its resumed slope for each metre flown since the release, and the order completed at 4.5 m with at most the 25 cm arrival correction",
                HeldCovered(pausedRelease) && (bool?)pausedRelease["pressed"] == true && (bool?)pausedRelease["releasedWhilePaused"] == true && (float?)pausedRelease["heightChangeWhilePaused"] < 0.001f
                    && (float?)pausedRelease["resumedExcess"] <= 0.01f && (float?)pausedRelease["completionChange"] <= 0.251f && Math.Abs(((float?)pausedRelease["heightAfter"] ?? 0f) - GlideTarget) < 0.01f, pausedRelease);
        }

        // A held-press trace that ran to the order's completion: no probe failure, frames after the release, the last one not
        // pending (the completion write among the frames judged).
        private static bool HeldCovered(JObject flight) =>
            flight != null && (bool?)flight["traceComplete"] == true && (float?)flight["largestFrameChangeAfter"] is float largest && largest >= 0f && !float.IsInfinity(largest);

        // A shifted flight that completed as it should: arrived (not abandoned), its progress read at the end, its completion
        // no more than the physical shortfall to the route's end, and its final height the one its credited progress earns on
        // the straight course (review of S08-B on DESKTOP).
        private static bool ShiftedSettled(JObject flight) =>
            flight != null && ((string)flight["lastOrder"] ?? "").Contains("arrived at") && (float?)flight["progressAtEnd"] >= 0f && (float?)flight["routeMetres"] > 0f
            && (float?)flight["completionStep"] >= -0.001f && (float?)flight["completionStep"] <= (float?)flight["physicalShortfall"] + 0.02f
            && Math.Abs(((float?)flight["heightAfter"] ?? -9f) - (GlideStart + (GlideTarget - GlideStart) * Math.Min(1f, (float)flight["progressAtEnd"] / (float)flight["routeMetres"]))) <= 0.01f;

        /// <summary>
        /// The climb, held (paused, or CantMove) as the move finishes: the first frame the product reports the move finished
        /// with the order still pending, or the first within 20 cm of the route's end, whichever comes first. Held for 1 s of
        /// real time, every frame traced: no write and no arrival may happen while held. Then released, and watched to the
        /// order's end.
        /// </summary>
        private IEnumerator HeldAtEnd(UnitEntityData a, Vector3 to, JObject into, bool pause, bool requireFinished)
        {
            yield return AimTo(a, to, GlideUpPixels, into, "preview");
            float[] route = product.AimPreviewRoute;
            float length = RouteLength(route);
            yield return CommitAim(a, to, GlideUpPixels, into);
            // The native move's own finished state, read by the harness after the frame's updates (outside the product's
            // tick): the hold lands on the first frame it is finished with the order pending, or, for the proximity cases,
            // within 20 cm of the end.
            string on = null;
            bool finishedAtHold = false;
            for (float w = 0f; w < 15f && product.AimDescentPending && on == null; w += Time.unscaledDeltaTime)
            {
                yield return null;
                bool finished = product.AimMoveFinished(a) == true;
                if (finished && product.AimDescentPending)
                {
                    on = "the native move finished with the order pending";
                    finishedAtHold = true;
                }
                else if (!requireFinished && AlongRoute(route, a.Position) >= length - 0.2f) on = "within 20 cm of the route's end";
            }

            into["fired"] = on != null && product.AimDescentPending;
            into["triggeredOn"] = on;
            into["moveFinishedAtHold"] = finishedAtHold;
            // A missed trigger records nothing more (the probe is not started for it).
            if (into["fired"].Value<bool>() == false) yield break;
            float heldAt = product.OwnedAltitude(a) ?? -1f;
            into["heightAtEntry"] = heldAt;
            into["alongAtEntry"] = AlongRoute(route, a.Position);
            var trace = new JArray();
            into["trace"] = trace;
            bool holding = true, pendingThrough = true;
            float maxHeld = 0f;
            StartFrameProbe(() =>
            {
                float owned = product.OwnedAltitude(a) ?? -1f;
                if (holding)
                {
                    maxHeld = Math.Max(maxHeld, Math.Abs(owned - heldAt));
                    pendingThrough &= product.AimDescentPending;
                }

                if (trace.Count < 400) trace.Add(new JArray(Time.frameCount, holding, Math.Round(AlongRoute(route, a.Position), 3), Math.Round(owned, 4), product.AimDescentPending, product.AimMoveFinished(a)));
            });
            into["traceColumns"] = "frame, held, metres along the route, owned altitude, order pending, native move finished";
            if (pause) Game.Instance.IsPaused = true;
            else a.Descriptor.State.AddCondition(UnitCondition.CantMove, null);
            float until = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < until) yield return null;
            holding = false;
            if (pause) Game.Instance.IsPaused = false;
            else a.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
            for (float w = 0f; w < 10f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.3f);
            StopFrameProbe();
            into["probeFailure"] = FrameProbe.Failure;
            into["heightChangeWhileHeld"] = maxHeld;
            into["pendingThroughHold"] = pendingThrough;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["lastOrder"] = product.AimLastOrder;
            into["finalCorrection"] = product.AimLastGlideFinalCorrection;
        }

        /// <summary>
        /// The climb, blocked (CantMove) twice on the way, at 3 m and 5 m along, for half a second each and not moved: at each
        /// release the product's confirmed progress is compared with the distance flown; nothing may be written while blocked,
        /// and the flight must arrive at 4.5 m.
        /// </summary>
        private IEnumerator Reblocked(UnitEntityData a, Vector3 to, JObject into)
        {
            yield return AimTo(a, to, GlideUpPixels, into, "preview");
            float[] route = product.AimPreviewRoute;
            yield return CommitAim(a, to, GlideUpPixels, into);
            var trace = new JArray();
            into["trace"] = trace;
            into["traceColumns"] = "frame, can move, metres along the route, owned altitude, product progress, order pending, native movement seconds, Unity frame seconds";
            float blockedHeight = 0f, blockedChange = 0f;
            StartFrameProbe(() =>
            {
                float owned = product.OwnedAltitude(a) ?? -1f;
                bool canMove = a.Descriptor.State.CanMove;
                if (!canMove) blockedChange = Math.Max(blockedChange, Math.Abs(owned - blockedHeight));
                if (trace.Count < 400) trace.Add(new JArray(Time.frameCount, canMove, Math.Round(AlongRoute(route, a.Position), 3), Math.Round(owned, 4), Math.Round(GlideProgress(), 4), product.AimDescentPending, Game.Instance.TimeController.DeltaTime, Time.deltaTime));
            });
            int blocks = 0, measured = 0;
            float deficit = 0f;
            foreach (float at in new[] { 3f, 5f })
            {
                for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < at; w += Time.unscaledDeltaTime) yield return null;
                if (!product.AimDescentPending) break;
                blockedHeight = product.OwnedAltitude(a) ?? -1f;
                a.Descriptor.State.AddCondition(UnitCondition.CantMove, null);
                blocks++;
                yield return Seconds(0.5f);
                a.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
                yield return Frames(2);
                float progress = GlideProgress();
                if (progress >= 0f)
                {
                    measured++;
                    deficit = Math.Max(deficit, AlongRoute(route, a.Position) - progress);
                }
            }

            for (float w = 0f; w < 15f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.3f);
            StopFrameProbe();
            into["probeFailure"] = FrameProbe.Failure;
            into["blocks"] = blocks;
            into["releasesMeasured"] = measured;
            into["largestProgressDeficit"] = deficit;
            into["heightChangeWhileBlocked"] = blockedChange;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["lastOrder"] = product.AimLastOrder;
        }

        /// <summary>
        /// A climb from <paramref name="from"/> to <paramref name="to"/> with a press on A's Wings icon made when
        /// <paramref name="when"/>(distance along the route) first holds. "discard": the selection then changes to B and the
        /// button is released there (a refused click). "corner": held until A has passed a corner, then released without a
        /// click. "arrival": held until the order ends, then released with a click (which decides). Every frame from the
        /// press on is traced: owned altitude, distance along the route, segment and whether the order is still pending.
        /// </summary>
        private IEnumerator HeldPress(UnitEntityData a, UnitEntityData b, ActivatableAbility wingsA, Vector3 from, Vector3 to, ClipRecorder clip, JObject into, Func<float, bool> when, string kind)
        {
            Select(a);
            yield return Seconds(0.3f);
            ActionBarSlot slot = WingsSlot(a, wingsA);
            yield return AimTo(a, to, GlideUpPixels, into, "preview");
            float[] route = product.AimPreviewRoute;
            into["routePoints"] = route == null ? 0 : route.Length / 3;
            yield return CommitAim(a, to, GlideUpPixels, into);
            for (float w = 0f; w < 15f && product.AimDescentPending && !when(AlongRoute(route, a.Position)); w += Time.unscaledDeltaTime) yield return null;
            int refusals0 = product.WingsHeldSelectionRefusals;
            PointerEventData press = SlotDown(slot);
            into["pressed"] = press != null;
            float heldAt = product.OwnedAltitude(a) ?? -1f;
            into["heightAtPress"] = heldAt;
            into["alongAtPress"] = AlongRoute(route, a.Position);
            int segment0 = SegmentNow();
            into["segmentAtPress"] = segment0;
            var trace = new JArray();
            into["trace"] = trace;
            float maxHeld = 0f;
            bool holding = true;
            StartFrameProbe(() =>
            {
                float owned = product.OwnedAltitude(a) ?? -1f;
                if (holding) maxHeld = Math.Max(maxHeld, Math.Abs(owned - heldAt));
                trace.Add(new JArray(Time.frameCount, holding, Math.Round(AlongRoute(route, a.Position), 3), Math.Round(owned, 4), SegmentNow(), product.AimDescentPending));
            });
            into["traceColumns"] = "frame, press held, metres along the route, owned altitude, segment, order pending";

            float pausedHeight = 0f, pausedChange = 0f;
            if (kind == "discard")
            {
                yield return Seconds(0.3f);
                Select(b);
                Game.Instance.UI.SelectionManager.UnselectUnit(a);
                yield return Seconds(0.3f);
                into["slotShowsAtRelease"] = SlotState(slot);
                into["alongAtRelease"] = AlongRoute(route, a.Position);
                into["heightAtPointerUp"] = product.OwnedAltitude(a);
                holding = false;
                into["released"] = SlotRelease(slot, press);
            }
            else if (kind == "paused")
            {
                // Held a few frames, the game paused, the press released during the pause (pointer up, no click), then unpaused.
                yield return Frames(6);
                Game.Instance.IsPaused = true;
                pausedHeight = product.OwnedAltitude(a) ?? -1f;
                float until = Time.realtimeSinceStartup + 0.5f;
                while (Time.realtimeSinceStartup < until) yield return null;
                into["releasedWhilePaused"] = Game.Instance.IsPaused;
                into["alongAtRelease"] = AlongRoute(route, a.Position);
                into["heightAtPointerUp"] = product.OwnedAltitude(a);
                GameObject target = slot?.Button?.gameObject;
                holding = false;
                if (target != null && press != null) ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
                into["released"] = press != null;
                until = Time.realtimeSinceStartup + 0.5f;
                while (Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    pausedChange = Math.Max(pausedChange, Math.Abs((product.OwnedAltitude(a) ?? -1f) - pausedHeight));
                }

                Game.Instance.IsPaused = false;
                into["heightChangeWhilePaused"] = pausedChange;
            }
            else if (kind == "late")
            {
                float length = RouteLength(route);
                for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < length - 0.5f; w += Time.unscaledDeltaTime) yield return null;
                into["releasedPending"] = product.AimDescentPending;
                into["alongAtRelease"] = AlongRoute(route, a.Position);
                into["heightAtPointerUp"] = product.OwnedAltitude(a);
                GameObject target = slot?.Button?.gameObject;
                holding = false;
                if (target != null && press != null) ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
                into["released"] = press != null;
            }
            else if (kind == "corner")
            {
                for (float w = 0f; w < 10f && product.AimDescentPending && SegmentNow() <= segment0; w += Time.unscaledDeltaTime) yield return null;
                into["passedCornerWhileHeld"] = SegmentNow() > segment0;
                yield return Frames(10);
                // The pointer leaves the button: up without a click (the press is then released on the next frame).
                GameObject target = slot?.Button?.gameObject;
                into["alongAtRelease"] = AlongRoute(route, a.Position);
                into["heightAtPointerUp"] = product.OwnedAltitude(a);
                holding = false;
                if (target != null && press != null) ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
                into["released"] = press != null;
            }
            else
            {
                for (float w = 0f; w < 15f && product.AimDescentPending; w += Time.unscaledDeltaTime) yield return null;
                into["orderEndedWhileHeld"] = !product.AimDescentPending;
                into["lastOrder"] = product.AimLastOrder;
                yield return Frames(5);
                into["heightBeforeClick"] = product.OwnedAltitude(a);
                holding = false;
                into["released"] = SlotRelease(slot, press);
            }

            // At the release: the height held and the route left. The rest of the change is spread over the rest of the route
            // at most at the release slope limit, so a frame may change the height by that slope times one frame's travel (15 cm,
            // a long frame at the flyer's speed) and 3 cm; a jump is far more.
            float releasedAt = heldAt, length0 = RouteLength(route);
            float restAtRelease = Math.Max(0f, length0 - AlongRoute(route, a.Position));
            float slopeAfter = DiagonalRules.ReleaseSlope(releasedAt, GlideTarget, restAtRelease, length0 > 0f ? Math.Abs(GlideTarget - GlideStart) / length0 : 0f);
            into["restAtRelease"] = restAtRelease;
            into["slopeAfterRelease"] = slopeAfter;
            into["largestFrameChangeAllowed"] = slopeAfter * 0.15f + 0.03f;
            float highest = releasedAt;
            // The six-point obstacle route was still moving at the former ten-second cutoff. Keep observing its
            // completion and the frame after it. The existing completion and placement assertions still judge the result.
            for (float w = 0f; w < 25f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime)
            {
                yield return null;
                highest = Math.Max(highest, product.OwnedAltitude(a) ?? -1f);
            }

            // Kept running past the order's end, so the completion frame and its write are traced (review of S08-B on DESKTOP:
            // the probe once stopped before the frame that recorded the completion).
            yield return Seconds(0.3f);
            StopFrameProbe();
            into["probeFailure"] = FrameProbe.Failure;
            yield return Seconds(0.5f);
            into["heightChangeWhileHeld"] = maxHeld;
            // Every frame from the last held one on, so the release's own frame counts (review of S08-B on DESKTOP).
            var heldFlags = new List<bool>();
            var heights = new List<float>();
            var alongs = new List<float>();
            var pendings = new List<bool>();
            foreach (JArray row in trace)
            {
                heldFlags.Add((bool)row[1]);
                alongs.Add((float)row[2]);
                heights.Add((float)row[3]);
                pendings.Add((bool)row[5]);
            }

            into["traceComplete"] = DiagonalRules.HeldTraceComplete(FrameProbe.Failure, heldFlags.Contains(false), pendings.Count == 0 || pendings[pendings.Count - 1]);
            int lastPending = pendings.LastIndexOf(true), firstDone = lastPending + 1 < pendings.Count ? lastPending + 1 : -1;
            into["lastPendingFrame"] = lastPending >= 0 ? trace[lastPending] : null;
            into["firstCompletedFrame"] = firstDone >= 0 ? trace[firstDone] : null;
            into["completionChange"] = lastPending >= 0 && firstDone >= 0 && heights[firstDone] >= 0f ? Math.Abs(heights[firstDone] - heights[lastPending]) : (float?)null;
            // From where and how high A was at the pointer-up (review of S08-B on DESKTOP: not the last held sample).
            into["resumedExcess"] = into["alongAtRelease"] == null || into["heightAtPointerUp"] == null ? float.PositiveInfinity
                : DiagonalRules.ResumedExcess(heldFlags, pendings, alongs, heights, (float)into["alongAtRelease"], (float)into["heightAtPointerUp"], slopeAfter);

            into["selectionRefusals"] = product.WingsHeldSelectionRefusals - refusals0;
            into["heightAtRelease"] = releasedAt;
            into["riseAfterRelease"] = highest - releasedAt;
            into["largestFrameChangeAfter"] = DiagonalRules.LargestChangeFromRelease(heldFlags, heights);
            into["heightAfter"] = product.OwnedAltitude(a);
            into["landedByClick"] = kind == "arrival" && LandedUnit(a);
            into["lastClick"] = product.WingsLastClick;
            if (into["lastOrder"] == null) into["lastOrder"] = product.AimLastOrder;
            if (kind == "discard")
            {
                Select(a);
                yield return Seconds(0.3f);
            }
        }

        /// <summary>
        /// The climb, A blocked once it is <paramref name="blockAt"/> metres along (CantMove, test setup), held there until it
        /// stands still, then moved without a new command (the order intact): to 10 cm before the end of its route when
        /// <paramref name="shift"/> is 0, otherwise <paramref name="shift"/> metres forward. Held blocked for a second and
        /// unblocked. Every frame is traced: the movement agent's state, whether A can move, the distance along the route, the
        /// owned altitude, the product's progress and whether the order is pending.
        /// </summary>
        private IEnumerator DisplacedIntoEnd(UnitEntityData a, Vector3 from, Vector3 to, JObject into, float blockAt, float shift)
        {
            yield return AimTo(a, to, GlideUpPixels, into, "preview");
            float[] route = product.AimPreviewRoute;
            yield return CommitAim(a, to, GlideUpPixels, into);
            for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < blockAt; w += Time.unscaledDeltaTime) yield return null;
            a.Descriptor.State.AddCondition(UnitCondition.CantMove, null);
            yield return Seconds(0.5f);
            Vector3 still = a.Position;
            yield return Frames(5);
            into["stationaryBeforeMove"] = (a.Position - still).To2D().magnitude < 0.001f;
            float heightBlocked = product.OwnedAltitude(a) ?? -1f;
            float progressBlocked = GlideProgress();
            into["heightBlocked"] = heightBlocked;
            into["progressBlocked"] = progressBlocked;
            var trace = new JArray();
            into["trace"] = trace;
            into["traceColumns"] = "frame, agent moving, can move, metres along the route, owned altitude, product progress, order pending";
            float highest = heightBlocked, blockedChange = 0f, blockedProgress = 0f, alongAfterShift = 0f, creditedAfter = 0f;
            bool blocked = true, released = false;
            StartFrameProbe(() =>
            {
                float owned = product.OwnedAltitude(a) ?? -1f, progress = GlideProgress();
                highest = Math.Max(highest, owned);
                bool canMove = a.Descriptor.State.CanMove;
                if (blocked && !canMove)
                {
                    blockedChange = Math.Max(blockedChange, Math.Abs(owned - heightBlocked));
                    if (progress >= 0f && progressBlocked >= 0f) blockedProgress = Math.Max(blockedProgress, progress - progressBlocked);
                }

                // After the release, while the order is still pending: progress gained beyond the distance flown since the shift
                // (the completion's own bounded step, within the arrival radius, is judged apart).
                if (released && product.AimDescentPending && progress >= 0f && progressBlocked >= 0f)
                    creditedAfter = Math.Max(creditedAfter, progress - progressBlocked - Math.Max(0f, AlongRoute(route, a.Position) - alongAfterShift));

                bool moving = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
                if (trace.Count < 400) trace.Add(new JArray(Time.frameCount, moving, canMove, Math.Round(AlongRoute(route, a.Position), 3), Math.Round(owned, 4), Math.Round(progress, 4), product.AimDescentPending));
            });
            // Test setup: the position set as the game's teleport sets it, the order still pending: at once (a positive shift,
            // or 0 for 10 cm before the end), or gradually (a negative shift: 150 steps of equal size, one a frame).
            Vector3 dir = new Vector3(to.x - from.x, 0f, to.z - from.z).normalized;
            Vector3 near = shift > 0f ? a.Position + dir * shift : shift < 0f ? a.Position + dir * -shift : to - dir * 0.1f;
            into["pendingBeforeMove"] = product.AimDescentPending;
            into["shiftMetres"] = (new Vector3(near.x, 0f, near.z) - new Vector3(a.Position.x, 0f, a.Position.z)).magnitude;
            into["gradual"] = shift < 0f;
            into["alongBeforeMove"] = AlongRoute(route, a.Position);
            if (shift < 0f)
            {
                Vector3 start = a.Position;
                for (int k = 1; k <= 150; k++)
                {
                    Vector3 p = Vector3.Lerp(start, new Vector3(near.x, start.y, near.z), k / 150f);
                    a.Position = new Vector3(p.x, a.Position.y, p.z);
                    yield return null;
                }
            }
            else a.Position = new Vector3(near.x, a.Position.y, near.z);
            into["moved"] = (a.Position - near).To2D().magnitude < 0.05f;
            float alongAfter = AlongRoute(route, a.Position);
            alongAfterShift = alongAfter;
            into["alongAfterMove"] = alongAfter;
            yield return Seconds(1f);
            blocked = false;
            released = true;
            a.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
            float lastAlong = alongAfter, lastProgress = GlideProgress();
            for (float w = 0f; w < 5f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime)
            {
                yield return null;
                lastAlong = AlongRoute(route, a.Position);
                float pr = GlideProgress();
                if (pr >= 0f) lastProgress = pr;
            }

            yield return Seconds(0.5f);
            StopFrameProbe();
            // Credited for the shift: on the pending frames after the release, the progress gained since the block beyond the
            // distance flown after the shift; the completion's bounded step at the arrival is recorded apart.
            into["shiftCredited"] = progressBlocked < 0f ? 9f : creditedAfter;
            into["progressAtEnd"] = lastProgress;
            // What the flyer physically fell short of the route's end when it stopped: the most the arrival's completion may
            // add (review of S08-B on DESKTOP: the completed frame belongs in the displacement judgement).
            into["physicalShortfall"] = Math.Max(0f, RouteLength(route) - lastAlong);
            into["routeMetres"] = RouteLength(route);
            into["completionStep"] = lastProgress < 0f || progressBlocked < 0f ? (float?)null : (lastProgress - progressBlocked) - Math.Max(0f, lastAlong - alongAfter) - creditedAfter;
            into["probeFailure"] = FrameProbe.Failure;
            into["heightChangeWhileBlocked"] = blockedChange;
            into["progressWhileBlocked"] = blockedProgress;
            into["largestRise"] = highest - heightBlocked;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["lastOrder"] = product.AimLastOrder;
            into["glideState"] = product.AimGlideState;
        }

        /// <summary>
        /// Shifts of a flyer the review named (test setup: positions set as the game's teleport sets them), each on the
        /// straight climb with the order pending. "shove": blocked (CantMove) halfway and standing still, then shifted 12 cm
        /// forward and unblocked in the same frame, before the product's next look. "opposing": blocked halfway and still,
        /// shifted 20 cm back, a frame later 20 cm forward to the same point, then unblocked. "idle": right after the click,
        /// before the move has begun (the agent not yet moving), shifted 5 cm forward. Every frame traces the product's
        /// progress; the order is watched to its completion.
        /// </summary>
        private IEnumerator ShiftCase(UnitEntityData a, Vector3 from, Vector3 to, JObject into, string kind)
        {
            yield return AimTo(a, to, GlideUpPixels, into, "preview");
            float[] route = product.AimPreviewRoute;
            float length = RouteLength(route);
            Vector3 dir = new Vector3(to.x - from.x, 0f, to.z - from.z).normalized;
            // The idle case clicks by itself, so the shift can land between the order being given and the move beginning (the
            // move began 12 to 16 frames after the click in the earlier runs).
            if (kind != "idle") yield return CommitAim(a, to, GlideUpPixels, into);
            var trace = new JArray();
            into["trace"] = trace;
            into["traceColumns"] = "frame, can move, agent moving, metres along the route, owned altitude, product progress, order pending";
            float progressBefore = -1f, alongAfterShift = 0f, credited = 0f, lowest = float.MaxValue, boundaryStep = 0f;
            int framesAfterShift = 0;
            bool shifted = false;
            var boundary = new JArray();
            into["boundarySteps"] = boundary;
            into["boundaryStepsColumns"] = "frame, speed (m/s), native movement tick (s), speed × movement tick + 1 cm, Unity frame (s)";
            StartFrameProbe(() =>
            {
                float progress = GlideProgress();
                bool moving = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
                // The product's own bound for a step at a block's boundary (FlightAim.StepAllowanceMetres), on the first frames
                // after the shift: the accepted limitation is judged against it (owner amendment of 2026-12-14).
                if (shifted && framesAfterShift < 5)
                {
                    framesAfterShift++;
                    float speed = Math.Max(0f, a.CurrentSpeedMps), seconds = Math.Max(0f, Game.Instance.TimeController.DeltaTime);
                    float step = speed * seconds + 0.01f;
                    boundaryStep = Math.Max(boundaryStep, step);
                    boundary.Add(new JArray(Time.frameCount, Math.Round(speed, 4), Math.Round(seconds, 5), Math.Round(step, 4), Math.Round(Time.deltaTime, 5)));
                }

                if (shifted && product.AimDescentPending && progress >= 0f && progressBefore >= 0f)
                {
                    credited = Math.Max(credited, progress - progressBefore - Math.Max(0f, AlongRoute(route, a.Position) - alongAfterShift));
                    lowest = Math.Min(lowest, progress);
                }

                if (trace.Count < 500) trace.Add(new JArray(Time.frameCount, a.Descriptor.State.CanMove, moving, Math.Round(AlongRoute(route, a.Position), 3),
                    Math.Round(product.OwnedAltitude(a) ?? -1f, 4), Math.Round(progress, 4), product.AimDescentPending));
            });
            if (kind == "idle")
            {
                // Before the move begins: the first frame the order is pending while the flyer has not moved yet.
                AimInjector.ConfirmOnce = true;
                bool idleNow = false;
                for (int k = 0; k < 30 && !idleNow; k++)
                {
                    yield return null;
                    idleNow = product.AimDescentPending && !(a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving) && AlongRoute(route, a.Position) < 0.01f;
                }

                into["shiftedBeforeMoving"] = idleNow;
                progressBefore = GlideProgress();
                Vector3 p = a.Position + dir * 0.05f;
                a.Position = new Vector3(p.x, a.Position.y, p.z);
                alongAfterShift = AlongRoute(route, a.Position);
                shifted = true;
                into["moved"] = true;
                yield return ReleaseAim();
            }
            else
            {
                for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < length * 0.5f; w += Time.unscaledDeltaTime) yield return null;
                a.Descriptor.State.AddCondition(UnitCondition.CantMove, null);
                yield return Seconds(0.5f);
                progressBefore = GlideProgress();
                into["progressBlocked"] = progressBefore;
                Vector3 start = a.Position;
                if (kind == "shove")
                {
                    // Shifted and unblocked in the same frame: the product next looks with both changed.
                    Vector3 p = start + dir * 0.12f;
                    a.Position = new Vector3(p.x, a.Position.y, p.z);
                    alongAfterShift = AlongRoute(route, a.Position);
                    shifted = true;
                    a.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
                }
                else
                {
                    Vector3 back = start - dir * 0.2f;
                    a.Position = new Vector3(back.x, a.Position.y, back.z);
                    yield return null;
                    a.Position = new Vector3(start.x, a.Position.y, start.z);
                    alongAfterShift = AlongRoute(route, a.Position);
                    shifted = true;
                    yield return Seconds(0.3f);
                    a.Descriptor.State.RemoveCondition(UnitCondition.CantMove);
                }

                into["moved"] = true;
            }

            float lastAlong = alongAfterShift, lastProgress = GlideProgress();
            for (float w = 0f; w < 15f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (product.AimDescentPending) lastAlong = AlongRoute(route, a.Position);
                float pr = GlideProgress();
                if (pr >= 0f) lastProgress = pr;
            }

            yield return Seconds(0.3f);
            StopFrameProbe();
            into["probeFailure"] = FrameProbe.Failure;
            into["progressBefore"] = progressBefore;
            into["shiftCredited"] = progressBefore < 0f ? 9f : credited;
            into["shiftMetres"] = kind == "shove" ? 0.12f : kind == "idle" ? 0.05f : 0f;
            into["largestSampledBoundaryStep"] = boundaryStep;
            float releaseStep = Field(product.AimGlideState ?? "", "releaseStep=");
            into["boundaryStep"] = float.IsNaN(releaseStep) ? (float?)null : releaseStep;
            into["progressLost"] = progressBefore < 0f || lowest == float.MaxValue ? 9f : Math.Max(0f, progressBefore - lowest);
            into["progressAtEnd"] = lastProgress;
            into["routeMetres"] = length;
            into["physicalShortfall"] = Math.Max(0f, length - lastAlong);
            into["completionStep"] = lastProgress < 0f || progressBefore < 0f ? (float?)null : (lastProgress - progressBefore) - Math.Max(0f, lastAlong - alongAfterShift) - credited;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["lastOrder"] = product.AimLastOrder;
        }

        // The product's confirmed progress along the order's route (its trajectory state, "s=..."), or -1.
        private float GlideProgress()
        {
            Match m = Regex.Match(product.AimGlideState ?? "", @"s=([0-9.]+)");
            return m.Success ? float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1f;
        }

        private static IEnumerable<Vector3> Directions(Vector3 first)
        {
            for (int k = 0; k < 8; k++) yield return Quaternion.Euler(0f, 45f * k, 0f) * first;
        }

        // Test positioning: an explicit altitude (free out of combat).
        private void Reset(UnitEntityData a, float altitude) => product.TrySetAltitude(a, altitude);

        private IEnumerator BackHome(UnitEntityData a, Vector3 home)
        {
            var back = new JObject();
            yield return FlyTo(a, home, back);
            Reset(a, GlideStart);
            yield return Seconds(1.5f);
        }

        /// <summary>
        /// One combined order from <paramref name="from"/> to <paramref name="to"/>, sampled every rendered frame: the distance
        /// flown along the previewed route, the expected altitude there, and the controller's altitude, the carrier, the
        /// entity's and the model's height above the start's surface.
        /// </summary>
        private IEnumerator Glide(UnitEntityData a, Vector3 from, Vector3 to, float startAltitude, float pixels, JObject into, string name, ClipRecorder clip)
        {
            var flight = new JObject();
            into[name] = flight;
            yield return AimTo(a, to, pixels, flight, "preview");
            float[] route = product.AimPreviewRoute;
            flight["routePoints"] = route == null ? 0 : route.Length / 3;
            float target = (float?)flight["preview"]["target"] ?? startAltitude;
            float length = RouteLength(route);
            int writes0 = product.TrajectoryWrites;
            var samples = new JArray();
            flight["samples"] = samples;
            float worst = 0f, worstCarrier = 0f, worstEntity = 0f, worstView = 0f, worstEntityAll = 0f, worstViewAll = 0f;
            int probed = 0, travelling = 0, surfaceMissing = 0, surfaceSteps = 0, placementErrors = 0, firstFrame = -1, firstMovingFrame = -1;
            var stepFrames = new JArray();
            var placementFrames = new JArray();
            float firstAlong = -1f, firstMovingAlong = -1f, lastAlong = -1f;
            float began = Time.realtimeSinceStartup;
            // Every rendered frame from the click on, after the product's own writes (review of S08-B on DESKTOP: sampling
            // once began after the commit's waits, already 0.24 m into the climb). The flyer's own placement is measured
            // against the ground under it at that frame, not the start's.
            StartFrameProbe(() =>
            {
                probed++;
                float s = AlongRoute(route, a.Position);
                lastAlong = s;
                if (firstFrame < 0) { firstFrame = Time.frameCount; firstAlong = s; }
                if (firstMovingFrame < 0 && s > 0.01f) { firstMovingFrame = Time.frameCount; firstMovingAlong = s; }
                float expected = startAltitude + (target - startAltitude) * Mathf.Clamp01(length > 0f ? s / length : 1f);
                float owned = product.OwnedAltitude(a) ?? -1f, carrier = a.FlyHeight;
                float? surface = NativeProbe.GroundBelow(a.Position);
                float entity = surface.HasValue ? a.Position.y - surface.Value : float.NaN, model = surface.HasValue ? a.View.transform.position.y - surface.Value : float.NaN;
                // While travelling (not the first or last 15 cm, where the frame's lag and the arrival dominate).
                if (s > 0.15f && s < length - 0.15f)
                {
                    travelling++;
                    worst = Math.Max(worst, Math.Abs(owned - expected));
                    worstCarrier = Math.Max(worstCarrier, Math.Abs(carrier - owned));
                    // Every ground-present frame counts in the unfiltered maxima. A frame is set apart from the judged maxima only
                    // when the game's navmesh surface there, observed on its own, departs from the physics ground and the entity
                    // stands on it (a terrain step a walking unit meets too); an offset nothing observed explains counts
                    // (review of S08-B on DESKTOP: the residual alone cannot tell a step from a misplaced entity).
                    if (!surface.HasValue) surfaceMissing++;
                    else
                    {
                        worstEntityAll = Math.Max(worstEntityAll, Math.Abs(entity - expected));
                        worstViewAll = Math.Max(worstViewAll, Math.Abs(model - expected));
                        float lessCarrier = a.Position.y - carrier, modelLessCarrier = a.View.transform.position.y - carrier;
                        float? navmesh = NavmeshSurface(a.Position.x, a.Position.z, surface.Value);
                        float? footprint = FootprintGround(a);
                        // A step exempts a frame only when a surface explains both the entity's and the model's offsets.
                        string kind = DiagonalRules.PlacementOfFrame(lessCarrier, modelLessCarrier, surface.Value, navmesh, footprint);
                        if (kind == "step")
                        {
                            surfaceSteps++;
                            if (stepFrames.Count < 20) stepFrames.Add(new JArray(Time.frameCount, Math.Round(s, 3), Math.Round(lessCarrier - surface.Value, 3), navmesh.HasValue ? (JToken)Math.Round(navmesh.Value - surface.Value, 3) : JValue.CreateNull(),
                                footprint.HasValue ? (JToken)Math.Round(footprint.Value - surface.Value, 3) : JValue.CreateNull(), Math.Round(entity, 3), Math.Round(expected, 3)));
                        }
                        else
                        {
                            if (kind == "placement")
                            {
                                placementErrors++;
                                if (placementFrames.Count < 20) placementFrames.Add(new JArray(Time.frameCount, Math.Round(s, 3), Math.Round(lessCarrier - surface.Value, 3), navmesh.HasValue ? (JToken)Math.Round(navmesh.Value - surface.Value, 3) : JValue.CreateNull(),
                                    footprint.HasValue ? (JToken)Math.Round(footprint.Value - surface.Value, 3) : JValue.CreateNull(), Math.Round(modelLessCarrier - surface.Value, 3)));
                            }

                            worstEntity = Math.Max(worstEntity, Math.Abs(entity - expected));
                            worstView = Math.Max(worstView, Math.Abs(model - expected));
                        }
                    }
                }

                if (probed % 2 == 1 && samples.Count < 600)
                    samples.Add(new JArray(Math.Round(Time.realtimeSinceStartup - began, 3), Time.frameCount, Math.Round(s, 3), Math.Round(expected, 3), Math.Round(owned, 3), Math.Round(carrier, 3),
                        surface.HasValue ? (JToken)Math.Round(surface.Value, 3) : JValue.CreateNull(), surface.HasValue ? (JToken)Math.Round(entity, 3) : JValue.CreateNull(), surface.HasValue ? (JToken)Math.Round(model, 3) : JValue.CreateNull()));
            });
            yield return CommitAim(a, to, pixels, flight);
            // The clip is centred, in the recorder's own units (0-1 of the screen), on the flyer, the destination's marker and
            // its footprint together (review of S08-B on DESKTOP: pixels passed as fractions pushed the crop into a corner).
            Vector3 ring = to + Vector3.up * target;
            Func<Vector2?> centre = () =>
            {
                Camera camera = Camera.main;
                if (camera == null || Screen.width <= 0 || Screen.height <= 0) return null;
                Vector3 p1 = camera.WorldToScreenPoint(a.Position), p2 = camera.WorldToScreenPoint(ring), p3 = camera.WorldToScreenPoint(to);
                if (p1.z <= 0f || p2.z <= 0f || p3.z <= 0f) return null;
                return new Vector2((p1.x + p2.x + p3.x) / 3f / Screen.width, (p1.y + p2.y + p3.y) / 3f / Screen.height);
            };
            int frame = 0;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.4f); w += Time.unscaledDeltaTime, frame++)
            {
                yield return null;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + to) * 0.5f);
                // Filmed at the end of the frame just sampled (a capture waits for the end of the current frame).
                if (clip != null && frame % FilmEvery == 0) yield return clip.Capture(centre);
            }

            flight["sampledFrames"] = frame;
            yield return Seconds(0.5f);
            StopFrameProbe();
            flight["probeFailure"] = FrameProbe.Failure;
            flight["lastProbeAlong"] = lastAlong;
            flight["traceCovered"] = DiagonalRules.Covered(FrameProbe.Failure, lastAlong, length);
            flight["sampleColumns"] = "seconds, frame, metres along the route, expected altitude, controller altitude, carrier, ground under the flyer (null when no ground was found), entity above that ground, model above that ground";
            flight["sampling"] = "every rendered frame from the click (after the product's writes); every second frame kept, at most 600";
            flight["framesProbed"] = probed;
            flight["firstProbeFrame"] = firstFrame;
            flight["firstProbeAlong"] = firstAlong;
            flight["firstMovingFrame"] = firstMovingFrame;
            flight["firstMovingAlong"] = firstMovingAlong;
            flight["travellingFrames"] = travelling;
            flight["groundMissingWhileTravelling"] = surfaceMissing;
            flight["surfaceStepFrames"] = surfaceSteps;
            flight["placementErrorFrames"] = placementErrors;
            flight["surfaceStepColumns"] = "frame, metres along the route, entity less carrier minus physics ground, navmesh triangle plane minus physics ground, footprint ground minus physics ground, entity above physics ground, expected altitude";
            flight["placementErrors"] = placementFrames;
            flight["placementErrorColumns"] = "frame, metres along the route, entity less carrier minus physics ground, navmesh triangle plane minus physics ground, footprint ground minus physics ground, model less carrier minus physics ground";
            flight["surfaceSteps"] = stepFrames;
            flight["routeMetres"] = length;
            flight["target"] = target;
            flight["worstErrorWhileTravelling"] = worst;
            flight["worstCarrierMinusController"] = worstCarrier;
            flight["worstEntityAboveGroundMinusExpected"] = worstEntity;
            flight["worstModelAboveGroundMinusExpected"] = worstView;
            flight["worstEntityAboveGroundMinusExpectedUnfiltered"] = worstEntityAll;
            flight["worstModelAboveGroundMinusExpectedUnfiltered"] = worstViewAll;
            flight["atMarks"] = AtMarks(samples, length);
            flight["finalCorrection"] = product.AimLastGlideFinalCorrection;
            flight["productWorstError"] = product.AimLastGlideWorstError;
            flight["glideState"] = product.AimGlideState;
            flight["trajectoryWrites"] = product.TrajectoryWrites - writes0;
            flight["lastOrder"] = product.AimLastOrder;
            flight["arrived"] = Arrival(a, to, target);
            flight["heightAfter"] = product.OwnedAltitude(a);
        }

        // The highest ground under the unit's own footprint: a cast of its corpulence radius down from 2 m above it, on the same
        // layers as the engine's placement raycast; the entity's height only sets where the cast starts. Null when nothing is
        // hit.
        private static float? FootprintGround(UnitEntityData unit)
        {
            try
            {
                float radius = Math.Max(0.05f, unit.View.Corpulence);
                return Physics.SphereCast(unit.Position + Vector3.up * 2f, radius, Vector3.down, out RaycastHit hit, 100f, NativeProbe.GroundMask) ? hit.point.y : (float?)null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The game's navmesh surface height at (x, z): the plane of the navmesh triangle nearest the physics ground there, from
        // its own vertices, so it never echoes the height of the entity being judged (review of S08-B on DESKTOP: the nearest
        // node's clamped position kept the query's height, documented in NATIVE-CONTRACT.md). Null when no triangle is found.
        private static float? NavmeshSurface(float x, float z, float groundY)
        {
            // The nearest node to one query point can be a neighbouring triangle that does not contain (x, z); a few query heights
            // above the physics ground are tried, and only a triangle containing the point gives a height (never the entity's).
            try
            {
                foreach (float above in new[] { 0f, 0.25f, 0.5f })
                {
                    var node = ObstacleAnalyzer.GetNearestNode(new Vector3(x, groundY + above, z)).node as Pathfinding.MeshNode;
                    if (node == null || node.GetVertexCount() < 3) continue;
                    Vector3 v0 = (Vector3)node.GetVertex(0), v1 = (Vector3)node.GetVertex(1), v2 = (Vector3)node.GetVertex(2);
                    float? height = DiagonalRules.PlaneHeight(v0.x, v0.y, v0.z, v1.x, v1.y, v1.z, v2.x, v2.y, v2.z, x, z);
                    if (height.HasValue) return height;
                }

                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The expected altitude and the controller's at the samples nearest 0, 2, 4, 6 and 8 m (scaled to the route's length).
        private static JArray AtMarks(JArray samples, float length)
        {
            var marks = new JArray();
            foreach (float fraction in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            {
                JToken best = samples.OrderBy(t => Math.Abs((float)t[2] - fraction * length)).FirstOrDefault();
                if (best != null) marks.Add(new JObject { ["at"] = fraction * length, ["along"] = best[2], ["expected"] = best[3], ["controller"] = best[4], ["entityAboveGround"] = best[7], ["modelAboveGround"] = best[8] });
            }

            return marks;
        }

        private static bool GlideFollowed(JToken flight, float start, float target) =>
            flight is JObject f && (int?)f["commit"]?["committed"] == 1 && (string)f["preview"]?["sequence"] == "Diagonal" && (bool?)f["arrived"]?["atPoint"] == true
            && (bool?)f["arrived"]?["atHeight"] == true
            && Math.Abs(((float?)f["heightAfter"] ?? -9f) - target) < 0.01f && (float?)f["worstErrorWhileTravelling"] <= 0.15f && (float?)f["worstCarrierMinusController"] < 0.002f
            && (float?)f["worstEntityAboveGroundMinusExpected"] <= 0.15f && (float?)f["worstModelAboveGroundMinusExpected"] <= 0.15f
            && (bool?)f["traceCovered"] == true && (int?)f["travellingFrames"] > 20 && (int?)f["groundMissingWhileTravelling"] <= 0.1f * (int)f["travellingFrames"]
            && (int?)f["surfaceStepFrames"] <= Math.Max(3, 0.05f * (int)f["travellingFrames"]) && (float?)f["firstProbeAlong"] < 0.05f
            && Math.Abs((float?)f["finalCorrection"] ?? 9f) <= 0.25f && (int?)f["trajectoryWrites"] > 10
            && ((JArray)f["atMarks"]).Skip(1).Take(3).All(m => Math.Abs((float)m["controller"] - (float)m["expected"]) <= 0.15f);

        private static bool StayedAt(JObject flight, float expected, float tolerance) =>
            flight != null && (bool?)flight["fired"] == true && (float?)flight["jumpAtTrigger"] < 0.1f && (float?)flight["heightAtTrigger"] is float h && Math.Abs(h - expected) <= tolerance && (float?)flight["heightChangeAfter"] < 0.01f
            && ((string)flight["lastOrder"] ?? "").Contains("stopped");

        /// <summary>
        /// The climb on the straight course, with <paramref name="trigger"/> run when <paramref name="when"/>(distance along
        /// the route) first holds; with <paramref name="release"/> it is undone 1.5 s later (a pause, a block) and the flight
        /// watched to its end, otherwise the flyer is watched for 3 s (beyond every old completion delay).
        /// </summary>
        private IEnumerator Interrupted(UnitEntityData a, Vector3 from, Vector3 to, JObject into, string name, Func<float, bool> when, Action<int> trigger, Action<int> release)
        {
            var flight = new JObject();
            into[name] = flight;
            yield return AimTo(a, to, GlideUpPixels, flight, "preview");
            float[] route = product.AimPreviewRoute;
            yield return CommitAim(a, to, GlideUpPixels, flight);
            // Every frame from the trigger to the end is traced (review of S08-B on DESKTOP: the trigger's first two frames were
            // not observed): the engine's pause and movement state, the position and the owned altitude.
            var trace = new JArray();
            flight["trace"] = trace;
            flight["traceColumns"] = "frame, game paused, can move, agent moving, metres along the route, owned altitude, entity x, entity z";
            bool tracing = false;
            StartFrameProbe(() =>
            {
                if (!tracing || trace.Count >= 600) return;
                bool moving = a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving;
                trace.Add(new JArray(Time.frameCount, Game.Instance.IsPaused, a.Descriptor.State.CanMove, moving, Math.Round(AlongRoute(route, a.Position), 4),
                    Math.Round(product.OwnedAltitude(a) ?? -1f, 4), Math.Round(a.Position.x, 4), Math.Round(a.Position.z, 4)));
            });
            bool fired = false;
            int triggerFrame = -1;
            for (float w = 0f; w < 15f && !fired && product.AimDescentPending; w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (when(AlongRoute(route, a.Position)))
                {
                    flight["heightBeforeTrigger"] = product.OwnedAltitude(a);
                    tracing = true;
                    triggerFrame = Time.frameCount;
                    trigger(0);
                    fired = true;
                }
            }

            flight["fired"] = fired;
            flight["triggerFrame"] = triggerFrame;
            yield return Frames(2);
            float heightAt = product.OwnedAltitude(a) ?? -1f;
            Vector3 at = a.Position;
            flight["heightAtTrigger"] = heightAt;
            // No jump in the trigger's own frame either (a snap there would pass a later comparison).
            flight["jumpAtTrigger"] = flight["heightBeforeTrigger"] == null ? (float?)null : Math.Abs(heightAt - (float)flight["heightBeforeTrigger"]);
            flight["alongAtTrigger"] = AlongRoute(route, a.Position);
            int releaseFrame = -1;
            if (release == null)
            {
                yield return Seconds(3f);
                flight["heightChangeAfter"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAt);
            }
            else
            {
                // Real time while paused (the game's own time stands still).
                float until = Time.realtimeSinceStartup + 1.5f;
                while (Time.realtimeSinceStartup < until) yield return null;
                releaseFrame = Time.frameCount;
                release(0);
                float last = product.OwnedAltitude(a) ?? -1f, jump = 0f;
                for (float w = 0f; w < 15f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime)
                {
                    yield return null;
                    float now = product.OwnedAltitude(a) ?? -1f;
                    jump = Math.Max(jump, Math.Abs(now - last));
                    last = now;
                }

                yield return Seconds(0.5f);
                flight["largestJumpAfter"] = jump;
                flight["arrivedAfter"] = (a.Position - to).To2D().magnitude <= 0.6f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - GlideTarget) < 0.01f;
            }

            tracing = false;
            StopFrameProbe();
            flight["probeFailure"] = FrameProbe.Failure;
            flight["releaseFrame"] = releaseFrame;
            if (release != null)
            {
                // The hold is read from the engine's own state on each traced frame (paused, or unable to move), and judged from
                // the first held frame on, that frame's interval included (review of S08-B on DESKTOP: judging from the first
                // stationary frame hid a write between the first two paused frames). What changed between the trigger and the
                // first held frame is the frame already under way.
                bool pausedCase = name == "paused";
                var held = new List<bool>();
                var xs = new List<float>();
                var zs = new List<float>();
                var heights = new List<float>();
                int lastFrame = -1;
                foreach (JArray row in trace)
                {
                    int f = (int)row[0];
                    lastFrame = f;
                    if (releaseFrame >= 0 && f >= releaseFrame) break;
                    held.Add(pausedCase ? (bool)row[1] : !(bool)row[2]);
                    xs.Add((float)row[6]);
                    zs.Add((float)row[7]);
                    heights.Add((float)row[5]);
                }

                float[] interval = DiagonalRules.HeldInterval(held, xs, zs, heights);
                int first = (int)interval[0];
                flight["effectiveFrame"] = first < 0 ? -1 : (int)((JArray)trace[first])[0];
                flight["framesFromTriggerToEffect"] = first < 0 ? (int?)null : (int)((JArray)trace[first])[0] - triggerFrame;
                flight["entryHeightChange"] = first < 0 || flight["heightBeforeTrigger"] == null ? 9f : Math.Abs(heights[first] - (float)flight["heightBeforeTrigger"]);
                flight["heightChangeWhileHeld"] = first < 0 ? 9f : interval[1];
                flight["movedWhileHeld"] = first < 0 ? 9f : interval[2];
                flight["heldFrames"] = held.Count(h => h);
                // The trace must reach past the release (no probe failure, frames after it).
                flight["traceCovered"] = FrameProbe.Failure == null && lastFrame >= releaseFrame;
            }

            flight["lastOrder"] = product.AimLastOrder;
            flight["glideState"] = product.AimGlideState;
        }

        private static float RouteLength(float[] route)
        {
            float total = 0f;
            for (int i = 0; route != null && i + 5 < route.Length; i += 3) total += new Vector2(route[i + 3] - route[i], route[i + 5] - route[i + 2]).magnitude;
            return total;
        }

        // The distance along the route (x,y,z triples) of a position's nearest point on it (horizontal).
        private static float AlongRoute(float[] route, Vector3 position)
        {
            if (route == null || route.Length < 6) return 0f;
            float best = float.MaxValue, along = 0f, walked = 0f;
            var q = new Vector2(position.x, position.z);
            for (int i = 0; i + 5 < route.Length; i += 3)
            {
                var a = new Vector2(route[i], route[i + 2]);
                var b = new Vector2(route[i + 3], route[i + 5]);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                float d = (a + ab * t - q).magnitude;
                if (d < best)
                {
                    best = d;
                    along = walked + t * ab.magnitude;
                }

                walked += ab.magnitude;
            }

            return along;
        }
    }
}
