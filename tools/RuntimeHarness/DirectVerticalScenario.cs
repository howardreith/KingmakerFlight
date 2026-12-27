using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Compare a prefix with an observer inside the original Tick body. This observes
        // suppression independently of any counter on the product's removed capture path.
        private static class PointerWitness
        {
            public static int Entries, Bodies;
            public static void Entry() => Entries++;
            public static bool Playing, Held;
            public static Vector2 Position;
            private static bool previous, down;

            public static void Body()
            {
                Bodies++;
                down = Playing && Held && !previous;
                previous = Playing && Held;
            }

            public static void End() { Playing = Held = previous = down = false; }

            // Only the two isolated scene methods below read the scripted coordinates.
            // Raycasts, elapsed time, thresholds, selection and click dispatch stay native.
            public static bool GetButton(string name) => Playing ? name == "MouseButton0" && Held : Input.GetButton(name);
            public static bool GetMouseButtonDown(int index) => Playing ? index == 0 && down : Input.GetMouseButtonDown(index);
            public static Vector2 Position2(Vector2 value) => Playing ? Position : value;
            public static Vector3 Position3(Vector3 value) => Playing ? (Vector3)Position : value;
            public static bool OverUi(bool value) => !Playing && value; // scripted world-only input

            private static Harmony12.CodeInstruction Call(string name) =>
                new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(PointerWitness).GetMethod(name));

            public static IEnumerable<Harmony12.CodeInstruction> Substitute(IEnumerable<Harmony12.CodeInstruction> instructions)
            {
                foreach (var instruction in instructions)
                {
                    var read = instruction.operand as MethodInfo;
                    if (read?.DeclaringType == typeof(Input) && (read.Name == nameof(GetButton) || read.Name == nameof(GetMouseButtonDown)))
                        instruction.operand = typeof(PointerWitness).GetMethod(read.Name);
                    yield return instruction;
                    if (read?.DeclaringType == typeof(Input) && read.Name == "get_mousePosition") yield return Call(nameof(Position3));
                    if (read?.DeclaringType == typeof(PointerController) && read.Name == "get_PointerPosition") yield return Call(nameof(Position2));
                    if (read?.DeclaringType == typeof(PointerController) && read.Name == "get_InGui") yield return Call(nameof(OverUi));
                }
            }

            public static IEnumerable<Harmony12.CodeInstruction> Observe(IEnumerable<Harmony12.CodeInstruction> instructions)
            {
                yield return Call(nameof(Body));
                foreach (var instruction in Substitute(instructions)) yield return instruction;
            }
        }

        // Patched once a scenario (R47: several cells may ask for the game's pointer).
        private bool pointerTicksListening;

        private void ListenForPointerTicks()
        {
            if (pointerTicksListening) return;
            pointerTicksListening = true;
            var tick = typeof(PointerController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            var box = typeof(Kingmaker.UI.Selection.MultiplySelection).GetMethod("DragBoxSelection");
            // Round 11 (s17-r12a to s17-r12c: the inTime outbound click made no move on f1a3cb9's product and on the extraction
            // alike): two more game methods read PointerController.InGui, which is the EventSystem's reading of the real mouse,
            // not of the scripted pointer. With the real mouse resting over the turn-based action bar, the path display cleared
            // the acting unit's path every frame (PathVisualizer.Update) and the turn controller never refreshed its prediction
            // (TurnController.Tick), so the game's own turn-based click had no path and did nothing. While the pointer is
            // scripted they read it as the scripted, world-only pointer, as PointerController.Tick already does.
            var pathDisplay = typeof(Kingmaker.TurnBasedMode.PathVisualizer).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            var turnTick = typeof(TurnBased.Controllers.TurnController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pointer witness", () =>
            {
                PointerWitness.End();
                pointerTicksListening = false;
                if (pathDisplay != null) harmony.Unpatch(pathDisplay, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                if (turnTick != null) harmony.Unpatch(turnTick, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                harmony.Unpatch(box, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                harmony.Unpatch(tick, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                harmony.Unpatch(tick, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
            }));
            harmony.Patch(box, null, null, new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Substitute))));
            foreach (var reader in new[] { pathDisplay, turnTick })
                if (reader != null) harmony.Patch(reader, null, null, new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Substitute))));
            harmony.Patch(tick, new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Entry))), null,
                new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Observe))));
        }

        private static void ScriptPoint(DestinationSample input, Vector2 at, bool pressed)
        {
            PointerWitness.Playing = true;
            PointerWitness.Position = at;
            PointerWitness.Held = pressed;
            input.X = at.x;
            input.Y = at.y;
            input.ResolveScreenHit = true;
            input.MouseHeld = pressed;
        }

        private static void EndScript(DestinationSample input)
        {
            input.ResolveScreenHit = input.MouseHeld = false;
            PointerWitness.End();
        }

        private static bool GroundPixel(Vector2 at)
        {
            if (!Game.GetCamera().pixelRect.Contains(at)) return false;
            Game.Instance.ClickEventsController.SelectClickObject(at, out var go, out var point, out var handler);
            return go != null && handler is ClickGroundHandler;
        }

        private static bool PointerFlag(string field) =>
            (bool)typeof(PointerController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(Game.Instance.ClickEventsController);

        private IEnumerator NativeThreshold(DestinationSample input, UnitEntityData flyer, UnitEntityData walker,
            Vector3 target, bool drag, JObject data)
        {
            var row = new JObject();
            data[drag ? "above" : "below"] = row;
            Vector2 start = Game.GetCamera().WorldToScreenPoint(target);
            Vector2 end = start + Vector2.right * (drag ? 5f : 3f);
            if (!GroundPixel(start)) { row["missingFloor"] = true; yield break; }
            int before = product.AimOrdersCommitted;
            ScriptPoint(input, start, true);
            yield return Frames(3);
            row["pressed"] = PointerFlag("m_MouseDown");
            row["beforeRelease"] = product.AimOrdersCommitted - before;
            ScriptPoint(input, end, true);
            yield return Seconds(.14f);
            yield return Frames(4);
            row["pixels"] = Vector2.Distance(start, end);
            row["drag"] = PointerFlag("m_MouseDrag");
            row["box"] = Game.Instance.UI.MultiSelection.HasActiveBox;
            if (drag)
            {
                Select(walker);
                yield return Frames(2);
                row["changedSelection"] = !Game.Instance.UI.SelectionManager.SelectedUnits.Contains(flyer);
            }
            row["held"] = product.AimOrdersCommitted - before;
            ScriptPoint(input, end, false);
            yield return Frames(2);
            row["released"] = !PointerFlag("m_MouseDown");
            EndScript(input);
            if (drag)
            {
                yield return Frames(4);
                row["orders"] = product.AimOrdersCommitted - before;
                row["pending"] = product.AimCommitPending;
                Select(flyer);
                yield return Frames(3);
            }
        }

        private JObject SampleHeight(UnitEntityData unit, Vector3 ground)
        {
            return new JObject
            {
                ["frame"] = Time.frameCount,
                ["game"] = Game.Instance.TimeController.GameTime.TotalSeconds,
                ["height"] = unit.FlyHeight,
                ["owner"] = product.OwnedAltitude(unit),
                ["entity"] = unit.Position.y - ground.y,
                ["view"] = unit.View.transform.position.y - ground.y,
                ["drift"] = (unit.Position - ground).To2D().magnitude,
                ["pose"] = product.HoverPoseStatus(unit)
            };
        }

        private IEnumerator VerticalPlay(UnitEntityData a, DestinationSample input, JObject data)
        {
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            var clip = new ClipRecorder(600, .7f);
            // R9: the vertical rows start from a flyer at rest, never from a leg still under way.
            Game.Instance.UI.SelectionManager.Stop();
            for (float e = Time.realtimeSinceStartup + 5f; (product.AimLegCount != 0 || product.AimCommitPending) && Time.realtimeSinceStartup < e;) yield return null;
            yield return Frames(5);
            var ground = GroundOf(a);
            var rows = new JArray();
            data["vertical"] = rows;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("vertical pause", () => Game.Instance.IsPaused = false));
            bool landed = false;
            foreach (bool enabled in new[] { false, true })
            {
                product.SetDestinationControls(enabled);
                input.X += 35;
                input.Y = Screen.height * .42f;
                input.Ground = ground;
                yield return Frames(6);
                foreach (float target in new[] { 1.37f, 2.65f, 4.20f })
                {
                    var heights = new JArray();
                    var row = new JObject { ["destinations"] = enabled, ["target"] = target, ["samples"] = heights };
                    rows.Add(row);
                    int searches = product.AimRouteRequests, orders = product.AimOrdersCommitted;
                    float from = a.FlyHeight;
                    row["from"] = from;
                    int wheel = input.WheelSamples;
                    input.Wheel = 1;
                    yield return Frames(3);
                    row["plainFree"] = input.WheelSamples == wheel + 1 && input.CameraAcceptedWheel && DestinationSample.CameraUnclaimed() && !product.DestinationExplicit;
                    input.Ctrl = true;
                    yield return Frames(3);
                    row["pinned"] = product.AimTarget;
                    input.Wheel = 1;
                    yield return Frames(3);
                    row["ctrlFree"] = input.WheelSamples == wheel + 2 && input.CameraAcceptedWheel && DestinationSample.CameraUnclaimed() && product.DestinationExplicit;
                    row["afterWheel"] = product.AimTarget;
                    float delta = target - from;
                    input.Y += (60f * delta + Math.Sign(delta) * 5f) * Screen.height / 1080f;
                    yield return Frames(4);
                    input.Ctrl = false;
                    yield return Frames(3);
                    input.Y += 1f;
                    yield return Frames(3);
                    row["ready"] = product.AimTarget;
                    row["beforeClick"] = product.AimOrdersCommitted - orders;
                    handler.OnClick(null, ground, 0, false, false);
                    bool stop = target > 4f, paused = false;
                    float end = Time.realtimeSinceStartup + 6f;
                    while (Time.realtimeSinceStartup < end)
                    {
                        yield return new WaitForEndOfFrame();
                        heights.Add(SampleHeight(a, ground));
                        if (heights.Count % 3 == 0) yield return clip.Capture();
                        if (stop && !paused && a.FlyHeight > (from + target) * .5f)
                        {
                            Game.Instance.IsPaused = true;
                            float at = a.FlyHeight;
                            yield return Frames(6);
                            row["pauseDrift"] = Math.Abs(a.FlyHeight - at);
                            Game.Instance.IsPaused = false;
                            Game.Instance.UI.SelectionManager.Stop();
                            row["atStop"] = a.FlyHeight;
                            paused = true;
                            yield return Seconds(.45f);
                            break;
                        }
                        if (product.AimOrdersCommitted != orders && product.AimLegCount == 0) break;
                    }
                    row["final"] = a.FlyHeight;
                    row["searches"] = product.AimRouteRequests - searches;
                    row["orders"] = product.AimOrdersCommitted - orders;
                    bool ok = (int)row["beforeClick"] == 0 && (int)row["orders"] == 1 && (int)row["searches"] == 0
                        && (bool)row["plainFree"] && (bool)row["ctrlFree"]
                        && Math.Abs(((float?)row["pinned"] ?? -1) - from) < .001f
                        && Math.Abs(((float?)row["afterWheel"] ?? -1) - from) < .001f
                        && Math.Abs(((float?)row["ready"] ?? -1) - target) < .002f && product.AimLegCount == 0
                        && heights.Any(h => (float)h["height"] > from + .01f && (float)h["height"] < target - .01f)
                        && heights.All(h => (float)h["drift"] <= .05f && Math.Abs((float)h["view"] - (float)h["entity"]) < .01f)
                        && (stop ? paused && (float)row["pauseDrift"] < .001f && a.FlyHeight < target - .01f
                            && Math.Abs(a.FlyHeight - (float)row["atStop"]) < .001f : ReachedStep(a, target));
                    Check("vertical order: one released fractional target, intermediate mechanical height and stable footprint", ok, row);
                }
                var landing = new JArray();
                data[enabled ? "landOn" : "landOff"] = landing;
                float start = a.FlyHeight;
                var action = Outcome(a, "land");
                for (float end = Time.realtimeSinceStartup + 6f; Time.realtimeSinceStartup < end;)
                {
                    yield return new WaitForEndOfFrame();
                    landing.Add(SampleHeight(a, ground));
                    if (landing.Count % 3 == 0) yield return clip.Capture();
                    if (product.AimLegCount == 0) break;
                }
                landed = action != null && action.Accepted && LandedState(a) && landing.Any(h =>
                    (float)h["height"] > .1f && (float)h["height"] < start - .1f);
                Check("vertical land: voluntary descent has intermediate mechanical heights and a grounded endpoint", landed, landing);
                if (!enabled)
                {
                    Outcome(a, "ascend");
                    yield return Seconds(1.2f);
                }
            }
            data["verticalBytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "vertical.gif"));
        }
    }
}
