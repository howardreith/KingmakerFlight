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
    /// injected gesture reads (Ctrl, pointer height, the pinned ground point), and in one case the game's own pointer moved
    /// by posted mouse messages to the game window, so the game's own cursor and pointer decals are exercised too. Every
    /// rendered frame of each sweep is counted by what the product drew (allowed, refused or the neutral cue) and why, with
    /// the game's own cursor changes and pointer decals recorded beside it (a separate renderer). The cases: a fresh press
    /// with an immediate slow sweep that crosses the current height, a rapid sweep, a near point, a vertical aim crossing
    /// the current height, both screen edges, camera motion, a flyer that drifts by 12 cm, a competing search on the
    /// flyer's own pathfinder (the game's click prediction asks the same agent), a genuinely unreachable point, and the
    /// recovery from it.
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
            yield return SteadySweep(a, under, true, i => AimPointerY + Triangle(i, 3f, 80f, 160f), 240, null, sweeps, "vertical", verticalClip);
            string clipPath = System.IO.Path.Combine(evidence.Directory, "clips", "s08-aim-vertical.gif");
            record["verticalClip"] = new JObject { ["frames"] = verticalClip.FrameCount, ["bytes"] = verticalClip.Save(clipPath), ["failure"] = verticalClip.Failure };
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
            // same agent): Flight's search is displaced and asked again. The first three are started in the very call in
            // which Flight asks (a postfix on the product's request, test instrumentation, as in s06-aim-handover): where
            // the pathfinder answers within the asking frame, a search started later in that frame finds nothing left to
            // displace and the case would not be exercised (run 20261213T162308Z).
            MethodInfo request = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "RequestRoute");
            record["routeRequestEntryFound"] = request != null;
            int displaced = OtherSearch.Fired;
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
                OtherSearch.Armed = 3;
            }

            yield return SteadySweep(a, far, true, i => AimPointerY + Triangle(i, 2f, 120f, 240f), 240,
                i => { if (i < 30 || (i >= 90 && i < 100)) CompetingSearch(a, Node(GroundOf(a) - forward * 4f)); }, sweeps, "competing");
            OtherSearch.Armed = 0;
            ((JObject)sweeps["competing"])["searchesDisplacedInTheAskingCall"] = OtherSearch.Fired - displaced;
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
            // The game's own pointer case counts only if Unity's pointer actually moved with the posted messages (review round
            // 3); otherwise it is recorded as not exercised.
            bool pointerMoved = sweeps["realPointer"] != null && (float?)sweeps["realPointer"]["gamePointerRangeY"] >= 100f;
            record["gamePointerMovedByPostedMoves"] = pointerMoved;
            string[] valid = pointerMoved ? new[] { "freshSlow", "rapid", "near", "edges", "camera", "drift", "competing", "realPointer" }
                : new[] { "freshSlow", "rapid", "near", "edges", "camera", "drift", "competing" };
            // Recovery measured from the route's answer (the product's trace): green within two frames of it.
            record["recoveryFramesAfterAnswer"] = FramesFromAnswerToAllowed(sweeps["recovery"]);
            // Not vacuous (independent review): most frames drawn allowed, the competing search really asked the agent, the
            // game's own pointer really moved, and the cursor trace was installed.
            JObject real = (JObject)sweeps["realPointer"], competing = (JObject)sweeps["competing"];
            Check("aim steady valid sweeps: no frame is drawn refused while Ctrl is held over reachable ground and only the height changes (slow, rapid, near, both screen edges, camera motion, a 12 cm drift, a competing search, the game's own pointer)",
                valid.All(n => sweeps[n] != null && (int)sweeps[n]["drawnFrames"] > 30 && (int)sweeps[n]["refusedFrames"] == 0 && (int)sweeps[n]["allowedFrames"] >= 0.8f * (int)sweeps[n]["drawnFrames"])
                    && valid.All(n => (int)sweeps[n]["undrawnFrames"] <= 2) && new[] { "freshSlow", "rapid", "near", "camera", "drift", "competing", "realPointer" }.All(n => TargetSpan(sweeps[n]) >= 2f)
                    && string.IsNullOrEmpty((string)record["cursorTraceInstall"]) && CompetingSearchFailure == null && competing != null && (int)competing["routeSearches"] >= 2 && (int?)competing["searchesDisplacedInTheAskingCall"] >= 1
                    && real != null && (int?)real["movesPosted"] >= 290, Pick(sweeps, valid));
            Check("aim steady routine refresh: the colour does not alternate in a valid sweep (at most one change, from the neutral cue to allowed, per search)",
                valid.All(n => sweeps[n] != null && (int)sweeps[n]["allowedToOther"] <= (int)sweeps[n]["routeSearches"] && (int)sweeps[n]["refusedFrames"] == 0), Pick(sweeps, valid));
            Check("aim steady vertical: an aim above the flyer that passes through its own height is never drawn refused for it (a neutral cue at its own height, allowed above and below)",
                sweeps["vertical"] != null && (int)sweeps["vertical"]["refusedFrames"] == 0 && (int)sweeps["vertical"]["allowedFrames"] > 30
                    && (int)sweeps["vertical"]["neutralFrames"] >= 1 && (int)sweeps["vertical"]["neutralAwayFromOwnHeight"] == 0, sweeps["vertical"]);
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

        // Frames from the last "route answered" to the first "drawn allowed" after it in a sweep's product trace, or null.
        private static int? FramesFromAnswerToAllowed(JToken sweep)
        {
            if (!(sweep?["productTrace"] is JArray trace)) return null;
            int answered = -1;
            foreach (JToken line in trace)
            {
                string text = (string)line ?? "";
                int frame = text.StartsWith("f", StringComparison.Ordinal) && int.TryParse(text.Substring(1, Math.Max(0, text.IndexOf(' ') - 1)), out int f) ? f : -1;
                if (text.Contains("route answered") && !text.Contains("no route")) answered = frame;
                else if (answered >= 0 && text.Contains("drawn allowed")) return frame - answered;
            }

            return null;
        }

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
                pointerMin = Math.Min(pointerMin, Input.mousePosition.y);
                pointerMax = Math.Max(pointerMax, Input.mousePosition.y);
                string state = !product.AimPreviewDrawn ? "none" : product.AimDrawnState ?? (product.AimDrawnRefused ? "refused" : "allowed");
                float? target = product.AimTarget;
                if (target.HasValue)
                {
                    minTarget = Math.Min(minTarget, target.Value);
                    maxTarget = Math.Max(maxTarget, target.Value);
                }

                if (state == "none") none++;
                else drawn++;
                if (state == "allowed") allowed++;
                else if (state == "refused") refused++;
                else if (state == "neutral")
                {
                    neutral++;
                    // The current-height cue is for the flyer's own height only.
                    if ((product.AimLabel ?? "").Contains("the current height") && target.HasValue && Math.Abs(target.Value - (product.OwnedAltitude(unit) ?? -9f)) > 0.01f) neutralAway++;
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
                if (clip != null && i % 3 == 0) yield return clip.Capture();
            }

            tally["renderedFrames"] = Time.frameCount - frame0;
            tally["drawnFrames"] = drawn;
            tally["allowedFrames"] = allowed;
            tally["refusedFrames"] = refused;
            tally["neutralFrames"] = neutral;
            tally["neutralAwayFromOwnHeight"] = neutralAway;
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
            string[] trace = product.AimTrace;
            if (trace != null) tally["productTrace"] = new JArray(trace.Skip(Math.Max(0, trace.Length - 40)).Cast<object>().ToArray());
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
