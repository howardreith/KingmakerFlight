using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 (S17-5), `s17-cost-open`: what Flight costs a frame, by system, out of combat with a Wings flyer selected:
    /// grounded and idle, hovering and idle, and flying a destination order. Each window samples Flight's own systems
    /// (the product's FrameCost, open only during the window) and the frame time and collections of the whole game. A steady
    /// cost while hovering idle is a defect: the hover window must cost Flight no more time than the grounded one by more
    /// than a small margin and must allocate nothing a frame.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float CostWindowSeconds = 10f;

        private IEnumerator QualifyCost(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "resolved ground clicks, destination controls on" };
            stages.Add(new JObject { ["label"] = "cost", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("cost", () =>
            {
                try { product.StopFrameCost(); } catch (Exception) { }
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
            var input = new DestinationSample();
            StartInjector();
            AimInjector.Destination = input;
            yield return Seconds(1f);

            var windows = new JObject();
            record["windows"] = windows;
            // 1 · Grounded and idle.
            yield return CostWindow("grounded idle", windows, () => true);
            // 2 · Hovering and idle at 2 m.
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            record["climb"] = product.TrySetAltitude(a, 2f);
            yield return Seconds(3f);
            record["hovering"] = ReachedStep(a, 2f);
            yield return CostWindow("hover idle", windows, () => true);
            // 3 · Flying destination orders back and forth (12 m legs) for the window.
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 home = GroundOf(a);
            int legs = 0;
            bool outward = true;
            IEnumerator Order()
            {
                Vector3 end = outward ? home + forward * 12f : home;
                outward = !outward;
                end.y = FloorAt(end, home.y);
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(end);
                input.X = screen.x;
                input.Y = screen.y;
                input.Ground = end;
                yield return Seconds(.3f);
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, end, 0, false, false);
                legs++;
            }
            yield return Order();
            yield return CostWindow("flying", windows, () => product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true, () => Order());
            record["legs"] = legs;
            AimInjector.Destination = null;

            bool measured = new[] { "grounded idle", "hover idle", "flying" }.All(k => windows[k] is JObject w && (int)w["frames"] >= 100 && (int)w["flightFrames"] >= 100);
            Check("cost measured: Flight's own per-system cost and the game's frame time over 10 s grounded idle, 10 s hovering idle and 10 s flying",
                measured && (bool)record["hovering"], record);
            if (!measured) yield break;
            var ground = (JObject)windows["grounded idle"];
            var hover = (JObject)windows["hover idle"];
            float extraMs = (float)hover["flightMsPerFrame"] - (float)ground["flightMsPerFrame"];
            record["hoverExtraMsPerFrame"] = extraMs;
            // Pro review R42 (Q3 as answered): the 0.05 ms bar is withdrawn; time is reported per system and no budget is set
            // here. Work that must run every frame to hold a flyer (the carrier write, the pose) is expected. The defect is work
            // that repeats an answer that cannot have changed (a route sample, a path request, an identity rebuild, a readout
            // text built again), seen as allocation while nothing changes. The readout is judged on its own line.
            var hoverSystems = (JObject)hover["systems"];
            double readoutBytes = hoverSystems["gui readout"] is JObject r ? (double)r["bytesPerFrame"] : 0.0;
            double otherBytes = hoverSystems.Properties().Where(p => p.Name != "gui readout").Sum(p => (double)p.Value["bytesPerFrame"]);
            record["hoverReadoutBytesPerFrame"] = readoutBytes;
            record["hoverOtherBytesPerFrame"] = otherBytes;
            Check("cost readout: hovering idle, the readout allocates nothing while its text is unchanged", readoutBytes < 1.0, record);
            Check("cost hover repeats: hovering idle, Flight's other systems allocate nothing a frame (no answer that cannot have changed is worked out again)",
                otherBytes < 1.0, record);
        }

        // One sampling window: the product's per-system sample open for the window, and the game's frame times.
        private IEnumerator CostWindow(string name, JObject windows, Func<bool> keepGoing, Func<IEnumerator> again = null)
        {
            var window = new JObject();
            windows[name] = window;
            var frameMs = new List<float>();
            int gen0 = GC.CollectionCount(0);
            long heap = GC.GetTotalMemory(false);
            int firstFrame = Time.frameCount;
            product.StartFrameCost();
            float until = Time.realtimeSinceStartup + CostWindowSeconds;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                frameMs.Add(Time.unscaledDeltaTime * 1000f);
                if (again != null && !keepGoing()) yield return again();
            }
            product.StopFrameCost();
            string[] report = (string[])product.Optional("FrameCostReport") ?? new string[0];
            int flightFrames = (int?)product.Optional("FrameCostFrames") ?? 0;
            // Frames the window spanned (the flying window's orders wait inside it, so the sampled list is shorter).
            window["frames"] = Time.frameCount - firstFrame;
            window["sampledFrames"] = frameMs.Count;
            window["flightFrames"] = flightFrames;
            window["gameMsMean"] = frameMs.Count == 0 ? 0f : frameMs.Average();
            var sorted = frameMs.OrderBy(x => x).ToList();
            window["gameMsP95"] = sorted.Count == 0 ? 0f : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * .95f))];
            window["gen0Collections"] = GC.CollectionCount(0) - gen0;
            window["heapGrowth"] = GC.GetTotalMemory(false) - heap;
            var systems = new JObject();
            double totalMs = 0.0, totalBytes = 0.0;
            foreach (string line in report)
            {
                string[] parts = line.Split('|');
                if (parts.Length != 5) continue;
                double ms = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                double max = double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                long bytes = long.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture);
                totalMs += ms;
                totalBytes += bytes;
                systems[parts[0]] = new JObject
                {
                    ["calls"] = int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                    ["msPerFrame"] = flightFrames == 0 ? 0.0 : ms / flightFrames,
                    ["maxMs"] = max,
                    ["bytesPerFrame"] = flightFrames == 0 ? 0.0 : (double)bytes / flightFrames,
                };
            }
            window["systems"] = systems;
            window["flightMsPerFrame"] = flightFrames == 0 ? 0f : (float)(totalMs / flightFrames);
            window["flightBytesPerFrame"] = flightFrames == 0 ? 0f : (float)(totalBytes / flightFrames);
        }
    }
}
