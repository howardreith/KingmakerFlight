using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S08-B native scenario ("s08-diagonal", run as "s08-diagonal-open"): one continuous flight out of combat. Input tier:
    /// injected gesture reads (Ctrl, pointer height, the pinned point); the flights themselves are the game's own moves.
    /// On level ground A flies 8 m forward from 0.5 m to 4.5 m and back, and around a corner of a natural obstacle; every
    /// rendered frame the expected altitude at the distance actually flown along the route is compared with the flight
    /// controller's altitude, the carrier, the entity and the rendered model, and the final correction on arrival is read.
    /// Then the flight is stopped halfway (it must stay at the height reached beyond every old completion delay), paused,
    /// blocked, and stopped just short of its point. A short clip and a timestamped trace are written with the evidence.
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
            var clip = new ClipRecorder(480, 0.7f);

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
            Check("diagonal pause: while the game was paused halfway nothing changed (no progress, no height), and after it the flight went on to 4.5 m at its point",
                pause != null && (bool?)pause["fired"] == true && (float?)pause["heightChangeWhileHeld"] < 0.005f && (float?)pause["movedWhileHeld"] < 0.02f && (bool?)pause["arrivedAfter"] == true, pause);
            Check("diagonal blocked: while A could not move halfway the height did not change; the order then went on or ended at the height reached, never jumped",
                block != null && (bool?)block["fired"] == true && (float?)block["heightChangeWhileHeld"] < 0.005f && (float?)block["largestJumpAfter"] < 0.3f, block);
            evidence.WriteJson("s08-diagonal-trace", record);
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
            float surface = GroundOf(a).y;
            yield return AimTo(a, to, pixels, flight, "preview");
            float[] route = product.AimPreviewRoute;
            flight["routePoints"] = route == null ? 0 : route.Length / 3;
            float target = (float?)flight["preview"]["target"] ?? startAltitude;
            float length = RouteLength(route);
            int writes0 = product.TrajectoryWrites;
            yield return CommitAim(a, to, pixels, flight);
            var samples = new JArray();
            flight["samples"] = samples;
            float worst = 0f, worstModel = 0f, worstCarrier = 0f;
            float began = Time.realtimeSinceStartup;
            int frame = 0;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.4f); w += Time.unscaledDeltaTime, frame++)
            {
                yield return null;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(a.Position);
                float s = AlongRoute(route, a.Position);
                float expected = startAltitude + (target - startAltitude) * Mathf.Clamp01(length > 0f ? s / length : 1f);
                float owned = product.OwnedAltitude(a) ?? -1f, carrier = a.FlyHeight, entity = a.Position.y - surface, model = a.View.transform.position.y - surface;
                // While travelling (not the first or last 15 cm, where the frame's lag and the arrival dominate).
                if (s > 0.15f && s < length - 0.15f)
                {
                    worst = Math.Max(worst, Math.Abs(owned - expected));
                    worstCarrier = Math.Max(worstCarrier, Math.Abs(carrier - owned));
                    worstModel = Math.Max(worstModel, Math.Abs(model - entity));
                }

                if (frame % 4 == 0 && samples.Count < 400)
                    samples.Add(new JArray(Math.Round(Time.realtimeSinceStartup - began, 3), Math.Round(s, 3), Math.Round(expected, 3), Math.Round(owned, 3), Math.Round(carrier, 3), Math.Round(entity, 3), Math.Round(model, 3)));
                // Filmed at the end of the frame just sampled (a capture waits for the end of the current frame): taken
                // before the step's own frame it would sample that frame twice and count its time twice.
                if (clip != null && frame % FilmEvery == 0) yield return clip.Capture(() => (Vector2?)new Vector2(Screen.width / 2f, Screen.height / 2f));
            }

            flight["sampledFrames"] = frame;
            yield return Seconds(0.5f);
            flight["sampleColumns"] = "seconds, metres along the route, expected altitude, controller altitude, carrier, entity above surface, model above surface";
            flight["routeMetres"] = length;
            flight["target"] = target;
            flight["worstErrorWhileTravelling"] = worst;
            flight["worstCarrierMinusController"] = worstCarrier;
            flight["worstModelMinusEntity"] = worstModel;
            flight["atMarks"] = AtMarks(samples, length);
            flight["finalCorrection"] = product.AimLastGlideFinalCorrection;
            flight["productWorstError"] = product.AimLastGlideWorstError;
            flight["glideState"] = product.AimGlideState;
            flight["trajectoryWrites"] = product.TrajectoryWrites - writes0;
            flight["lastOrder"] = product.AimLastOrder;
            flight["arrived"] = Arrival(a, to, target);
            flight["heightAfter"] = product.OwnedAltitude(a);
        }

        // The expected altitude and the controller's at the samples nearest 0, 2, 4, 6 and 8 m (scaled to the route's length).
        private static JArray AtMarks(JArray samples, float length)
        {
            var marks = new JArray();
            foreach (float fraction in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            {
                JToken best = samples.OrderBy(t => Math.Abs((float)t[1] - fraction * length)).FirstOrDefault();
                if (best != null) marks.Add(new JObject { ["at"] = fraction * length, ["along"] = best[1], ["expected"] = best[2], ["controller"] = best[3], ["model"] = best[6] });
            }

            return marks;
        }

        private static bool GlideFollowed(JToken flight, float start, float target) =>
            flight is JObject f && (int?)f["commit"]?["committed"] == 1 && (string)f["preview"]?["sequence"] == "Diagonal" && (bool?)f["arrived"]?["atPoint"] == true
            && (bool?)f["arrived"]?["atHeight"] == true
            && Math.Abs(((float?)f["heightAfter"] ?? -9f) - target) < 0.01f && (float?)f["worstErrorWhileTravelling"] <= 0.15f && (float?)f["worstCarrierMinusController"] < 0.002f
            && (float?)f["worstModelMinusEntity"] < 0.05f && Math.Abs((float?)f["finalCorrection"] ?? 9f) <= 0.25f && (int?)f["trajectoryWrites"] > 10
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
            bool fired = false;
            for (float w = 0f; w < 15f && !fired && product.AimDescentPending; w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (when(AlongRoute(route, a.Position)))
                {
                    flight["heightBeforeTrigger"] = product.OwnedAltitude(a);
                    trigger(0);
                    fired = true;
                }
            }

            flight["fired"] = fired;
            yield return Frames(2);
            float heightAt = product.OwnedAltitude(a) ?? -1f;
            Vector3 at = a.Position;
            flight["heightAtTrigger"] = heightAt;
            // No jump in the trigger's own frame either (a snap there would pass a later comparison).
            flight["jumpAtTrigger"] = flight["heightBeforeTrigger"] == null ? (float?)null : Math.Abs(heightAt - (float)flight["heightBeforeTrigger"]);
            flight["alongAtTrigger"] = AlongRoute(route, a.Position);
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
                flight["heightChangeWhileHeld"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAt);
                flight["movedWhileHeld"] = (a.Position - at).To2D().magnitude;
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
