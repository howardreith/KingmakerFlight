using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S08-A native scenario ("s08-aim-steady", run as "s08-aim-steady-open"): what the aimed destination looks like, frame
    /// by frame, while the player holds Ctrl over reachable ground out of combat and changes the height. Input tier:
    /// injected gesture reads (Ctrl, pointer height, the pinned ground point). In one case mouse-move messages are also
    /// posted to the game window; that sweep counts as the game's own pointer only if Unity's pointer travelled far enough
    /// and was at the posted points (both axes). It did not move vertically in any run so far (0 px on both machines, the
    /// vertical axis being the only one recorded before the horizontal one was added), and the game's own pointer and
    /// cursor path is then recorded as not exercised, with the measured travel, and named so in the check. Every rendered frame of each sweep is counted by what the product drew
    /// (allowed, refused, the neutral cue, or nothing) and why, with the game's own cursor changes and pointer decals
    /// recorded beside it (a separate renderer). The cases: a fresh press with an immediate slow sweep that crosses the
    /// current height, a rapid sweep, a near point, a vertical aim crossing the current height (filmed), both screen
    /// edges, camera motion, a flyer that drifts by 12 cm, a competing search on the flyer's own pathfinder that displaces
    /// Flight's search through its retry limit (the game's click prediction asks the same agent), a genuinely unreachable
    /// point, and the recovery from it. The judgements that need nothing of the game are AimSteadyRules.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator AimSteady(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "aim-steady", ["aimSteady"] = record });
            EnsureMoveOrderCounter();
            record["cursorTraceInstall"] = CursorTrace.Install(harmony);
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landAimSteadyParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2.5f);
            var setup = new JObject { ["aimReady"] = product.AimReady, ["takeoff"] = record["takeoff"] };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Check("aim steady setup: the mouse aim is installed and A is airborne at 3.0 m on its Wings, out of combat",
                product.AimReady && takeoff != null && takeoff.Accepted && ClimbedToStageAltitude(setup), setup);
            if (!(bool)setup["measuredAt3"]) yield break;

            Vector3 forward = AwayFromCamera(a);
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreAimSteadyNavmesh", () => RestoreNavmesh(terrain)));
            yield return SurveyTerrain(a, record, terrain);
            Vector3 far = Node(GroundOf(a) + forward * 8f), near = Node(GroundOf(a) + forward * 1.6f), under = GroundOf(a);
            var sweeps = new JObject();
            record["sweeps"] = sweeps;
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((GroundOf(a) + far) * 0.5f);
            yield return Seconds(0.5f);

            // 1. A fresh press on a distant point, the pointer moving at once: slowly up four metres, down through the
            // current height to the lowest, and back (2 pixels a frame; a metre is 40 pixels).
            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 2f, 160f, 300f), 560, null, sweeps, "freshSlow");
            // 2. Rapid: 25 pixels a frame over the same range, on the press already held.
            yield return SteadySweep(a, far, false, i => AimPointerY + Triangle(i, 25f, 160f, 300f), 120, null, sweeps, "rapid");
            yield return ReleaseAim(6);
            // 3. A near point (1.6 m ahead), fresh press, slow sweep.
            yield return SteadySweep(a, near, true, i => AimPointerY + Triangle(i, 3f, 120f, 240f), 300, null, sweeps, "near");
            yield return ReleaseAim(6);
            // 4. Straight up and down above the flyer: the target crosses the flyer's own height.
            // Filmed (the case that flashed most on 0.1.3): every third frame, around the marker. A tooltip the desktop's
            // pointer opened by resting over the action bar would cover half of it (run 20261213T162308Z).
            record["hoverTooltipsClosed"] = ClipRecorder.CloseHoverTooltips();
            var verticalClip = new ClipRecorder(360, 0.5f);
            yield return SteadySweep(a, under, true, i => AimPointerY + Triangle(i, 3f, 80f, 160f), VerticalSteps, null, sweeps, "vertical", verticalClip);
            string clipPath = System.IO.Path.Combine(evidence.Directory, "clips", "s08-aim-vertical.gif");
            record["verticalClip"] = new JObject { ["frames"] = verticalClip.FrameCount, ["steps"] = VerticalSteps, ["every"] = FilmEvery, ["bytes"] = verticalClip.Save(clipPath), ["failure"] = verticalClip.Failure };
            yield return ReleaseAim(6);
            // 5. The screen's edges: held at the top edge (the target keeps rising), then at the bottom.
            yield return SteadySweep(a, far, true, i => i < 150 ? Screen.height - 1f : 1f, 300, null, sweeps, "edges");
            yield return ReleaseAim(6);
            // 6. The camera moving while the height changes (the pinned point must stay where it is).
            Vector3 camera0 = (GroundOf(a) + far) * 0.5f;
            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 2f, 120f, 240f), 300,
                i => Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(camera0 + side * (float)Math.Sin(i * 0.05f) * 3f), sweeps, "camera");
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(camera0);
            yield return ReleaseAim(6);
            // 7. The flyer displaced by 12 cm during the sweep (beyond the 10 cm the route is kept for): the route is redone.
            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 2f, 120f, 240f), 300,
                i => { if (i == 120) a.Position = a.Position + side * 0.12f; }, sweeps, "drift");
            yield return ReleaseAim(6);
            // 8. Another search on the flyer's own pathfinder right after the press (as the game's click prediction asks the
            // same agent): Flight's search and every immediate repeat of it are displaced, one more than its retry limit,
            // which is the case that drew a red "no route" on 0.1.3 (run 20261213T054005Z). Flight must then show the busy
            // cue, ask again by itself under the same press, and turn green, with no frame drawn refused. The competing
            // searches are started in the very call in which Flight asks (a postfix on the product's request, test
            // instrumentation, as in s06-aim-handover): where the pathfinder answers within the asking frame, a search
            // started later in that frame finds nothing left to displace (run 20261213T162308Z).
            MethodInfo request = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "RequestRoute");
            record["routeRequestEntryFound"] = request != null;
            int displaced = OtherSearch.Fired, retryLimit = product.AimRouteRetryLimit;
            if (request != null)
            {
                OtherSearch.Unit = a;
                OtherSearch.Point = Node(GroundOf(a) - forward * 4f);
                OtherSearch.Armed = 0;
                harmony.Patch(request, null, new HarmonyMethod(typeof(OtherSearch).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeAimSteadyOtherSearch", () =>
                {
                    OtherSearch.Armed = 0;
                    harmony.Unpatch(request, HarmonyPatchType.Postfix, harmony.Id);
                }));
                OtherSearch.Armed = retryLimit + 1;
            }

            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 2f, 120f, 240f), 240,
                i => { if (i < 30 || (i >= 90 && i < 100)) CompetingSearch(a, Node(GroundOf(a) - forward * 4f)); }, sweeps, "competing");
            OtherSearch.Armed = 0;
            ((JObject)sweeps["competing"])["searchesDisplacedInTheAskingCall"] = OtherSearch.Fired - displaced;
            ((JObject)sweeps["competing"])["retryLimit"] = retryLimit;
            ((JObject)sweeps["competing"])["otherSearchError"] = OtherSearch.LastError;
            yield return ReleaseAim(6);
            // 9. The game's own pointer moved over the screen as a player's hand moves it (posted to the game window), the
            // gesture's height following the same pointer.
            var moves = new NativeMouse.Click();
            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 3f, 160f, 300f), 300,
                i => NativeMouse.Move(AimPointerX, AimPointerY + Triangle(i, 3f, 160f, 300f), moves), sweeps, "realPointer");
            ((JObject)sweeps["realPointer"])["movesPosted"] = moves.MovesPosted;
            ((JObject)sweeps["realPointer"])["gameForeground"] = NativeKeyboard.IsGameForeground();
            yield return ReleaseAim(6);
            // 10. A point the flyer cannot reach (its node is cut off from the flyer's region: found, or made by cutting the
            // navmesh links around a node, test setup restored at cleanup), then a reachable one.
            var island = new JObject();
            record["island"] = island;
            Vector3? unreachable = terrain.Unreachable ?? MakeIsland(a, -forward, terrain, island) ?? MakeIsland(a, side, terrain, island);
            island["found"] = unreachable.HasValue;
            if (unreachable.HasValue)
            {
                yield return SteadySweep(a, unreachable.Value, true, i => AimPointerY + Triangle(i, 3f, 80f, 160f), 180, null, sweeps, "invalid");
                yield return ReleaseAim(6);
                yield return SteadySweep(a, far, true, i => AimPointerY + 45f, 90, null, sweeps, "recovery");
                yield return ReleaseAim(6);
            }

            record["cursorEvents"] = CursorTrace.Summary();
            record["competingSearchFailure"] = CompetingSearchFailure;
            // The posted mouse moves count as the game's own pointer only if Unity's pointer travelled far enough and followed
            // the posted path on nearly every frame (review rounds 3 on DATA and 2 on DESKTOP). Otherwise that sweep is not
            // among the valid sweeps, the check says so in its own name, and the record gives the measured travel.
            JObject real = (JObject)sweeps["realPointer"], competing = (JObject)sweeps["competing"];
            bool pointerMoved = AimSteadyRules.PointerExercised((int?)real?["movesPosted"] ?? 0, (float?)real?["gamePointerRangeX"] ?? 0f, (float?)real?["gamePointerRangeY"] ?? 0f,
                (int?)real?["pointerAtPostedPointFrames"] ?? 0, (int?)real?["frames"] ?? 0, out string pointerPath);
            record["gamePointerMovedByPostedMoves"] = pointerMoved;
            record["gamePointerPath"] = pointerPath;
            string[] valid = pointerMoved ? new[] { "freshSlow", "rapid", "near", "edges", "camera", "drift", "competing", "realPointer" }
                : new[] { "freshSlow", "rapid", "near", "edges", "camera", "drift", "competing" };
            // Recovery measured from the recovery sweep's own route answer (its own trace lines, never an earlier sweep's) to
            // the first frame on which the harness read the endpoint ring's own renderer painted the allowed colour: green
            // within two frames. The product's own "drawn allowed" line is kept as a diagnostic (it comes before the paint).
            JToken recoverySweep = sweeps["recovery"];
            int[] recovery = recoverySweep == null ? null : AimSteadyRules.Recovery(TraceLines(recoverySweep), (int)recoverySweep["startFrame"],
                ((JArray)recoverySweep["ringAllowedFrames"]).Select(f => (int)f));
            if (recoverySweep != null) record["recoveryProductDrawnAllowedFrame"] = AimSteadyRules.ProductDrawnAllowed(TraceLines(recoverySweep), (int)recoverySweep["startFrame"]);
            if (recovery != null)
            {
                record["recoveryAnswerFrame"] = recovery[0];
                record["recoveryAllowedFrame"] = recovery[1];
                record["recoveryFramesAfterAnswer"] = recovery[1] - recovery[0];
            }

            // Not vacuous (independent review): most frames drawn allowed, the competing search displaced Flight's search
            // through its retry limit and the aim came back by itself, the mouse moves were posted, and the cursor trace
            // was installed.
            bool competed = competing != null && AimSteadyRules.CompetingExercised((int?)competing["searchesDisplacedInTheAskingCall"] ?? 0, (int?)competing["retryLimit"] ?? 4,
                (int)competing["routeSearches"], (int)competing["neutralBusyFrames"], (int)competing["refusedFrames"], (string)competing["lastState"]);
            record["competingSearchExercised"] = competed;
            Check("aim steady valid sweeps: no frame is drawn refused while Ctrl is held over reachable ground and only the height changes (slow, rapid, near, both screen edges, camera motion, a 12 cm drift, a competing search through the retry limit"
                    + (pointerMoved ? ", the game's own pointer following the posted moves)" : "; injected gesture reads only: the game's own pointer is not exercised, see the recorded pointer travel)"),
                valid.All(n => sweeps[n] != null && (int)sweeps[n]["drawnFrames"] > 30 && (int)sweeps[n]["refusedFrames"] == 0 && (int)sweeps[n]["allowedFrames"] >= 0.8f * (int)sweeps[n]["drawnFrames"])
                    && valid.All(n => (int)sweeps[n]["undrawnFrames"] <= 2) && new[] { "freshSlow", "rapid", "near", "camera", "drift", "competing", "realPointer" }.All(n => TargetSpan(sweeps[n]) >= 2f)
                    && string.IsNullOrEmpty((string)record["cursorTraceInstall"]) && CompetingSearchFailure == null && competed
                    && real != null && (int?)real["movesPosted"] >= 290, Pick(sweeps, valid));
            Check("aim steady routine refresh: the colour does not alternate in a valid sweep (at most one change, from the neutral cue to allowed, per search)",
                valid.All(n => sweeps[n] != null && (int)sweeps[n]["allowedToOther"] <= (int)sweeps[n]["routeSearches"] && (int)sweeps[n]["refusedFrames"] == 0), Pick(sweeps, valid));
            JToken vertical = sweeps["vertical"];
            Check("aim steady vertical: an aim above the flyer that passes through its own height is never drawn refused for it (the marker missing on at most two frames across the sweep; the current-height cue on every neutral frame, at the flyer's own altitude with the marker at its measured height; allowed above and below the flyer with the marker on the aimed side)",
                vertical != null && AimSteadyRules.VerticalHolds((int)vertical["refusedFrames"], (int)vertical["allowedAbove"], (int)vertical["allowedBelow"], (int)vertical["allowedMisplaced"],
                    (int)vertical["neutralFrames"], (int)vertical["neutralAtOwnHeight"], (int)vertical["undrawnFrames"]), vertical);
            // Filming is judged apart from what the aim showed (the 0.1.3 comparison fails the aim checks and still films).
            JToken film = record["verticalClip"];
            Check("aim steady film: the vertical sweep was filmed on every third of its frames and its clip was written",
                film != null && AimSteadyRules.Filmed((int)film["frames"], (int)film["steps"], (int)film["every"], (long)film["bytes"], (string)film["failure"]), film);
            // The counts above are per rendered frame only if every step of a sweep took exactly one, filmed or not.
            Check("aim steady sampling: every step of every sweep was one rendered frame, the filmed sweep included",
                sweeps["vertical"] != null && sweeps.Properties().All(s => (int?)s.Value["renderedFrames"] == (int?)s.Value["frames"]),
                new JObject(sweeps.Properties().Select(s => new JProperty(s.Name, new JObject { ["frames"] = s.Value["frames"], ["renderedFrames"] = s.Value["renderedFrames"] }))));
            Check("aim steady invalid: an unreachable point is drawn refused with its reason on every frame once the search answers, and a reachable point right after it is drawn allowed",
                unreachable.HasValue && sweeps["invalid"] != null && (int)sweeps["invalid"]["refusedFrames"] > 30 && (int)sweeps["invalid"]["allowedFrames"] == 0
                    && (int)sweeps["invalid"]["refusedToOther"] == 0 && ((JObject)sweeps["invalid"]["reasons"]).Properties().Where(r => r.Name.StartsWith("refused", StringComparison.Ordinal)).All(r => r.Name.Contains(AimNoRoute))
                    && sweeps["recovery"] != null && (int)sweeps["recovery"]["allowedFrames"] > 30 && (int)sweeps["recovery"]["refusedFrames"] == 0 && (int?)record["recoveryFramesAfterAnswer"] <= 2,
                new JObject { ["invalid"] = sweeps["invalid"], ["recovery"] = sweeps["recovery"], ["unreachable"] = unreachable.HasValue });
        }

        // A triangle wave: from 0 up to +top at the given pixels a frame, down to -bottom, and back to 0, repeated.
        private static float Triangle(int frame, float perFrame, float top, float bottom)
        {
            float period = 2f * (top + bottom);
            float d = (frame * perFrame) % period;
            if (d <= top) return d;
            if (d <= top + top + bottom) return top - (d - top);
            return -bottom + (d - top - top - bottom);
        }

        private static JObject Pick(JObject from, string[] names)
        {
            var picked = new JObject();
            foreach (string n in names) picked[n] = from[n];
            return picked;
        }

        private static string CompetingSearchFailure;

        private const string AimNoRoute = "no route to that point";

        // The filmed vertical sweep: its steps, and one captured frame for every third of them.
        private const int VerticalSteps = 240, FilmEvery = 3;

        // A sweep's own product trace lines (those written from its first frame on), or none.
        private static IEnumerable<string> TraceLines(JToken sweep) =>
            sweep?["productTrace"] is JArray trace ? trace.Select(line => (string)line ?? "") : Enumerable.Empty<string>();

        // How far the target travelled in a sweep (metres; 0 when unknown).
        private static float TargetSpan(JToken sweep) => sweep?["targetRange"] is JArray r && r.Count == 2 ? (float)r[1] - (float)r[0] : 0f;

        private static JObject Counts(Dictionary<string, int> counts)
        {
            var json = new JObject();
            foreach (KeyValuePair<string, int> entry in counts) json[entry.Key] = entry.Value;
            return json;
        }

        // Another search on the unit's own movement agent (its pathfinder serves one search at a time).
        private static void CompetingSearch(UnitEntityData unit, Vector3 point)
        {
            try { unit.View?.AgentASP?.FindPath(point, path => { }, null, false, 0); }
            catch (Exception exception) { CompetingSearchFailure = exception.GetType().Name + ": " + exception.Message; }
        }

        /// <summary>
        /// One sweep: optionally a fresh press of Ctrl on <paramref name="ground"/>, then <paramref name="frames"/> frames with
        /// the gesture's pointer at <paramref name="pointer"/>(frame). Each rendered frame is counted by what the product
        /// drew (allowed, refused, the neutral cue, or nothing), with the reasons for refused and neutral frames, the colour
        /// changes, the route searches asked, the target's range, the flyer's drift and the game's own cursor and decal
        /// changes in the window.
        /// </summary>
        private IEnumerator SteadySweep(UnitEntityData unit, Vector3 ground, bool freshPress, Func<int, float> pointer, int frames, Action<int> each, JObject into, string name, ClipRecorder clip = null)
        {
            StartInjector();
            if (freshPress)
            {
                AimInjector.Modifier = false;
                AimInjector.PointerY = pointer(0);
                ground.y = unit.Position.y - (product.OwnedAltitude(unit) ?? 0f);
                AimInjector.Ground = ground;
                yield return Frames(3);
                AimInjector.Modifier = true;
            }

            var tally = new JObject { ["fresh"] = freshPress, ["frames"] = frames };
            into[name] = tally;
            int drawn = 0, allowed = 0, refused = 0, neutral = 0, none = 0, allowedToOther = 0, refusedToOther = 0, changes = 0;
            int neutralAtOwnHeight = 0, neutralBusy = 0, allowedAbove = 0, allowedBelow = 0, allowedMisplaced = 0, atPostedPoint = 0;
            var observedAllowed = new JArray();
            var ringAllowed = new JArray();
            var ringStates = new Dictionary<string, int>();
            float pointerMinX = float.MaxValue, pointerMaxX = float.MinValue;
            bool reportsState = product.ReportsAimDrawnState;
            string last = null;
            var reasons = new Dictionary<string, int>();
            var firstOdd = new JArray();
            int searches0 = product.AimRouteRequests, cursor0 = CursorTrace.Count, frame0 = Time.frameCount;
            Vector3 from = unit.Position;
            float drift = 0f, minTarget = float.MaxValue, maxTarget = float.MinValue, height = product.OwnedAltitude(unit) ?? 0f;
            float pointerMin = float.MaxValue, pointerMax = float.MinValue;
            int neutralAway = 0;
            for (int i = 0; i < frames; i++)
            {
                AimInjector.PointerY = pointer(i);
                each?.Invoke(i);
                yield return null;
                drift = Math.Max(drift, (unit.Position - from).To2D().magnitude);
                // Unity's own pointer, both axes, against the point the posted sweep sends (AimPointerX, the step's height).
                float unityPointerX = Input.mousePosition.x, unityPointerY = Input.mousePosition.y;
                pointerMin = Math.Min(pointerMin, unityPointerY);
                pointerMax = Math.Max(pointerMax, unityPointerY);
                pointerMinX = Math.Min(pointerMinX, unityPointerX);
                pointerMaxX = Math.Max(pointerMaxX, unityPointerX);
                if (AimSteadyRules.AtPostedPoint(unityPointerX, unityPointerY, AimPointerX, pointer(i), AimPointerX, i > 0 ? pointer(i - 1) : 0f, i > 0)) atPostedPoint++;
                // The endpoint ring as its own renderer shows it (the painted colour), for the recovery's end.
                ProductAccess.RingReading ringNow = product.AimPreviewRing;
                string ringState = ringNow == null ? "unreadable" : AimSteadyRules.RingState(ringNow.Present, ringNow.Active, ringNow.Points, ringNow.R, ringNow.G, ringNow.B);
                ringStates[ringState] = ringStates.TryGetValue(ringState, out int seenRing) ? seenRing + 1 : 1;
                if (ringState == "allowed" && ringAllowed.Count < 60) ringAllowed.Add(Time.frameCount);
                // A product that reports its drawn state and reports none has drawn nothing (its ring has no live points);
                // only the 0.1.3 comparison, which has no such report, is judged by the refusal colour.
                string state = AimSteadyRules.DrawnState(product.AimPreviewDrawn, reportsState, reportsState ? product.AimDrawnState : null, product.AimDrawnRefused);
                float? target = product.AimTarget;
                if (target.HasValue)
                {
                    minTarget = Math.Min(minTarget, target.Value);
                    maxTarget = Math.Max(maxTarget, target.Value);
                }

                // What is drawn and measured: the endpoint ring's own height (its line renderer's points) against the
                // flyer's position as the engine places it, and the sampled aimed height against the flyer's own altitude.
                float[] live = product.AimPreviewLive;
                float? markerY = live != null && live.Length > 9 && live[2] > 0f ? live[9] : (float?)null;
                float? ownAltitude = product.OwnedAltitude(unit);
                if (state == "none") none++;
                else drawn++;
                if (state == "allowed")
                {
                    allowed++;
                    if (observedAllowed.Count < 60) observedAllowed.Add(Time.frameCount);
                    string side = AimSteadyRules.AllowedSide(target, ownAltitude, markerY, unit.Position.y);
                    if (side == "above") allowedAbove++;
                    else if (side == "below") allowedBelow++;
                    else allowedMisplaced++;
                }
                else if (state == "refused") refused++;
                else if (state == "neutral")
                {
                    neutral++;
                    // The current-height cue is for the flyer's own altitude and height only; the busy cue is the agent's.
                    string kind = AimSteadyRules.NeutralKind(product.AimLabel, target, ownAltitude, markerY, unit.Position.y);
                    if (kind == "current-height") neutralAtOwnHeight++;
                    else if (kind == "current-height-away") neutralAway++;
                    else if (kind == "busy") neutralBusy++;
                }
                if (last != null && state != last)
                {
                    changes++;
                    if (last == "allowed") allowedToOther++;
                    if (last == "refused") refusedToOther++;
                }

                if (state == "refused" || state == "neutral")
                {
                    string label = product.AimLabel ?? "";
                    string key = state + ": " + (label.Length > 140 ? label.Substring(0, 140) : label).Replace("\n", " / ");
                    reasons[key] = reasons.TryGetValue(key, out int n) ? n + 1 : 1;
                }

                if ((state == "refused" || (last != null && state != last)) && firstOdd.Count < 12)
                    firstOdd.Add(new JObject { ["i"] = i, ["frame"] = Time.frameCount, ["state"] = state, ["target"] = target, ["label"] = product.AimLabel, ["routeState"] = product.AimRouteState, ["searches"] = product.AimRouteRequests - searches0 });
                last = state;
                // Filmed at the end of the frame just counted: a capture waits for the end of the current frame, so taken
                // before the step's own frame it would count that frame twice and drop the step's pointer position.
                if (clip != null && i % FilmEvery == 0) yield return clip.Capture();
            }

            tally["startFrame"] = frame0;
            tally["renderedFrames"] = Time.frameCount - frame0;
            tally["lastState"] = last;
            tally["drawnFrames"] = drawn;
            tally["allowedFrames"] = allowed;
            tally["refusedFrames"] = refused;
            tally["neutralFrames"] = neutral;
            tally["neutralAtOwnHeight"] = neutralAtOwnHeight;
            tally["neutralAwayFromOwnHeight"] = neutralAway;
            tally["neutralBusyFrames"] = neutralBusy;
            tally["allowedAbove"] = allowedAbove;
            tally["allowedBelow"] = allowedBelow;
            tally["allowedMisplaced"] = allowedMisplaced;
            tally["observedAllowedFrames"] = observedAllowed;
            tally["pointerAtPostedPointFrames"] = atPostedPoint;
            tally["gamePointerRangeX"] = pointerMaxX >= pointerMinX ? pointerMaxX - pointerMinX : 0f;
            tally["ringAllowedFrames"] = ringAllowed;
            tally["ringStates"] = Counts(ringStates);
            tally["gamePointerRangeY"] = pointerMax >= pointerMin ? pointerMax - pointerMin : 0f;
            tally["undrawnFrames"] = none;
            tally["colourChanges"] = changes;
            tally["allowedToOther"] = allowedToOther;
            tally["refusedToOther"] = refusedToOther;
            tally["routeSearches"] = product.AimRouteRequests - searches0;
            tally["targetRange"] = minTarget > maxTarget ? null : new JArray(minTarget, maxTarget);
            tally["flyerHeight"] = height;
            tally["flyerDriftMetres"] = drift;
            tally["reasons"] = Counts(reasons);
            tally["changesAndRefusals"] = firstOdd;
            tally["gameCursorEvents"] = CursorTrace.Between(cursor0, frame0, Time.frameCount);
            // The product's trace lines of this sweep only (from its first frame on; the first 60 of them).
            string[] trace = product.AimTrace;
            if (trace != null)
            {
                string[] own = trace.Where(line => AimSteadyRules.FrameOf(line) >= frame0).ToArray();
                tally["productTrace"] = new JArray(own.Take(60).Cast<object>().ToArray());
            }
        }

        /// <summary>
        /// The game's own cursor and pointer decals, recorded where the game sets them (Harmony prefixes, test
        /// instrumentation): the cursor texture set (CursorController's implementation) and the click pointer decals
        /// (ClickPointerManager). A separate renderer from Flight's preview; recorded, never changed.
        /// </summary>
        private static class CursorTrace
        {
            private static readonly List<JObject> events = new List<JObject>();
            private static bool installed;

            public static int Count => events.Count;

            public static string Install(HarmonyInstance harmony)
            {
                if (installed) return null;
                try
                {
                    Type impl = typeof(Kingmaker.UI.CursorController).GetNestedType("CursorImpl", BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo set = impl?.GetMethod("SetCursor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (set != null) harmony.Patch(set, new HarmonyMethod(typeof(CursorTrace).GetMethod(nameof(CursorSet), BindingFlags.Static | BindingFlags.NonPublic)), null);
                    Type pointers = typeof(Kingmaker.UI.ClickPointerManager);
                    foreach (string method in new[] { "AddPointer", "AddPreviewPointer", "ShowPreviewArrow", "CancelPreview" })
                    {
                        MethodInfo target = pointers.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (target != null) harmony.Patch(target, new HarmonyMethod(typeof(CursorTrace).GetMethod("Decal" + method, BindingFlags.Static | BindingFlags.NonPublic)), null);
                    }

                    installed = true;
                    return set == null ? "cursor implementation not found; decals only" : null;
                }
                catch (Exception exception)
                {
                    return exception.GetType().Name + ": " + exception.Message;
                }
            }

            private static void CursorSet(Texture2D texture, bool forbidden)
            {
                if (events.Count < 20000) events.Add(new JObject { ["frame"] = Time.frameCount, ["kind"] = "cursor", ["texture"] = (texture == null ? "null" : texture.name) + (forbidden ? " (forbidden)" : "") });
            }

            private static void Decal(string method)
            {
                if (events.Count < 20000) events.Add(new JObject { ["frame"] = Time.frameCount, ["kind"] = "decal", ["method"] = method });
            }

            private static void DecalAddPointer() => Decal("AddPointer");

            private static void DecalAddPreviewPointer() => Decal("AddPreviewPointer");

            private static void DecalShowPreviewArrow() => Decal("ShowPreviewArrow");

            private static void DecalCancelPreview() => Decal("CancelPreview");

            public static JObject Between(int fromIndex, int fromFrame, int toFrame)
            {
                List<JObject> window = events.Skip(fromIndex).Where(e => (int)e["frame"] >= fromFrame && (int)e["frame"] <= toFrame).ToList();
                var textures = window.Where(e => (string)e["kind"] == "cursor").GroupBy(e => (string)e["texture"] ?? "null").ToDictionary(g => g.Key, g => g.Count());
                var decals = window.Where(e => (string)e["kind"] == "decal").GroupBy(e => (string)e["method"] ?? "?").ToDictionary(g => g.Key, g => g.Count());
                int textureChanges = 0;
                string previous = null;
                foreach (JObject e in window.Where(e => (string)e["kind"] == "cursor"))
                {
                    string t = (string)e["texture"];
                    if (previous != null && t != previous) textureChanges++;
                    previous = t;
                }

                return new JObject { ["cursorSets"] = Counts(textures), ["cursorTextureChanges"] = textureChanges, ["decals"] = Counts(decals) };
            }

            public static JObject Summary() => Between(0, 0, int.MaxValue);
        }
    }
}
