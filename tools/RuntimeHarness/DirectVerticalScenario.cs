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
            public static void Body() => Bodies++;

            public static IEnumerable<Harmony12.CodeInstruction> Observe(IEnumerable<Harmony12.CodeInstruction> instructions)
            {
                yield return new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(PointerWitness).GetMethod(nameof(Body)));
                foreach (var instruction in instructions) yield return instruction;
            }
        }

        private void ListenForPointerTicks()
        {
            var tick = typeof(PointerController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pointer witness", () =>
            {
                harmony.Unpatch(tick, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                harmony.Unpatch(tick, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
            }));
            harmony.Patch(tick, new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Entry))), null,
                new Harmony12.HarmonyMethod(typeof(PointerWitness).GetMethod(nameof(PointerWitness.Observe))));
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
                    input.Ctrl = true;
                    yield return Frames(3);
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
