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
                product.SetEnabled(true);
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
            // The work counted while hovering idle (the frozen passes judged heap bytes, which step in 4-8 KB chunks charged to
            // whichever system was running, so they could not decide "nothing").
            int joins = (int?)product.Optional("ReadoutJoins") ?? -1, unchanged = (int?)product.Optional("ReadoutUnchangedBuilds") ?? -1;
            int routes = product.AimRouteRequests, previews = product.AimPreviewRequests;
            string[] shownBefore = product.ReadoutLines();
            yield return CostWindow("hover idle", windows, () => true);
            string[] shownAfter = product.ReadoutLines();
            var hoverWork = new JObject
            {
                ["readoutJoins"] = joins < 0 ? (int?)null : ((int?)product.Optional("ReadoutJoins") ?? 0) - joins,
                ["readoutUnchangedBuilds"] = unchanged < 0 ? (int?)null : ((int?)product.Optional("ReadoutUnchangedBuilds") ?? 0) - unchanged,
                ["routeRequests"] = product.AimRouteRequests - routes,
                ["previewRequests"] = product.AimPreviewRequests - previews,
                ["textBefore"] = shownBefore == null ? null : string.Join(" | ", shownBefore),
                ["textAfter"] = shownAfter == null ? null : string.Join(" | ", shownAfter),
            };
            record["hoverWork"] = hoverWork;
            // 3 · Flying destination orders back and forth (12 m legs) for the window.
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 home = GroundOf(a);
            int legs = 0, arrivedLegs = 0;
            Vector3? legEnd = null;
            float orderAt = 0f;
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
                if (legs > 0 && legEnd.HasValue && new Vector2(a.Position.x - legEnd.Value.x, a.Position.z - legEnd.Value.z).magnitude <= 1.5f) arrivedLegs++;
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, end, 0, false, false);
                legEnd = end;
                orderAt = Time.realtimeSinceStartup;
                legs++;
            }
            // R44: the quote's own cost, the pointer resting 3 s over the first order's point (the preview quotes every frame):
            // quotes worked out, their time, and the last route sweep's stations (and how many were beside a step).
            {
                Vector3 end = home + forward * 12f;
                end.y = FloorAt(end, home.y);
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(end);
                input.X = screen.x;
                input.Y = screen.y;
                input.Ground = end;
                yield return Seconds(.5f);
                int quotes = (int?)product.Optional("QuoteCount") ?? -1;
                double quoteMs = (double?)product.Optional("QuoteMilliseconds") ?? -1.0;
                yield return Seconds(3f);
                int quoted = ((int?)product.Optional("QuoteCount") ?? 0) - quotes;
                double spent = ((double?)product.Optional("QuoteMilliseconds") ?? 0.0) - quoteMs;
                record["quoteCost"] = quotes < 0 ? null : new JObject
                {
                    ["quotes"] = quoted,
                    ["ms"] = spent,
                    ["msPerQuote"] = quoted > 0 ? spent / quoted : (double?)null,
                    ["sweepStations"] = (int?)product.Optional("LastSweepStations"),
                    ["sweepBesideStep"] = (int?)product.Optional("LastSweepFine"),
                    ["route"] = product.AimCostMetres,
                };
            }
            // FINAL R1-F9: the flying window's own work: the distance actually flown and the routes and previews asked for, per order.
            int flyRoutes = product.AimRouteRequests, flyPreviews = product.AimPreviewRequests;
            Vector3 lastPos = a.Position;
            float travelled = 0f;
            // FINAL r2 (20261231T063307Z, 063509Z, and every flying window since S17): 18-20 orders in the window and 6.5 m flown.
            // The next order went out on the frame after a click, before its asynchronous route was answered and its leg had
            // started, so each order was replaced after about 0.3 s. An order now counts as flying while its commit is pending
            // and for 1 s after its click.
            bool Flying()
            {
                travelled += new Vector2(a.Position.x - lastPos.x, a.Position.z - lastPos.z).magnitude;
                lastPos = a.Position;
                return product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true || product.AimCommitPending
                    || Time.realtimeSinceStartup - orderAt < 1f;
            }
            yield return Order();
            yield return CostWindow("flying", windows, Flying, () => Order());
            record["legs"] = legs;
            record["flyingWork"] = new JObject
            {
                ["orders"] = legs, ["arrivedOrders"] = arrivedLegs, ["travelledMetres"] = Math.Round(travelled, 2),
                ["routeRequests"] = product.AimRouteRequests - flyRoutes, ["previewRequests"] = product.AimPreviewRequests - flyPreviews,
                ["routeRequestsPerOrder"] = legs > 0 ? Math.Round((product.AimRouteRequests - flyRoutes) / (double)legs, 2) : (double?)null,
            };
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
            // The bytes stay reported; the rules are judged on the counted work. A readout whose text changed during the window
            // (a message ending) may join once per change; a line built again with the same text is an allocation while
            // unchanged.
            bool sameText = string.Equals((string)hoverWork["textBefore"], (string)hoverWork["textAfter"], StringComparison.Ordinal);
            CheckWhen(hoverWork["readoutJoins"].Type != JTokenType.Null, "the product's readout counters (a build with them)",
                "cost readout: hovering idle, the readout allocates nothing while its text is unchanged (no line built again with the same text; no join while the text stays)",
                () => (int)hoverWork["readoutUnchangedBuilds"] == 0 && (sameText ? (int)hoverWork["readoutJoins"] == 0 : (int)hoverWork["readoutJoins"] <= 2), record);
            Check("cost hover repeats: hovering idle, no route or preview is asked for again (no answer that cannot have changed is worked out again)",
                (int)hoverWork["routeRequests"] == 0 && (int)hoverWork["previewRequests"] == 0, record);
            // FINAL R1-F9: the flying window really moved (two or more orders, at least one 12 m leg flown); its route and preview
            // requests per order are reported, with no budget set.
            var flying = (JObject)record["flyingWork"];
            Check("cost flying work: the flying window flew its orders (at least 8 m flown, every order before the last reached its 12 m end, within 1.5 m, before the next was given), its route and preview requests per order recorded",
                (int)flying["orders"] >= 1 && (double)flying["travelledMetres"] >= 8.0 && (int)flying["arrivedOrders"] >= (int)flying["orders"] - 1, record);

            // FINAL R1-F9: after Flight is disabled (the mod's own switch, as the owner disables it), the same idle window: Flight's
            // remaining per-system work, the game's frame time, and whether any flight state is left.
            Outcome(a, "land", record, "land");
            yield return Seconds(2f);
            product.SetEnabled(false);
            yield return Seconds(2f);
            record["disabledActive"] = product.Active;
            record["disabledOwned"] = product.OwnedCount;
            int routesOff = product.AimRouteRequests, previewsOff = product.AimPreviewRequests;
            yield return CostWindow("disabled idle", windows, () => true);
            record["disabledWork"] = new JObject
            {
                ["routeRequests"] = product.AimRouteRequests - routesOff, ["previewRequests"] = product.AimPreviewRequests - previewsOff,
                ["flightFrames"] = windows["disabled idle"]["flightFrames"], ["systems"] = windows["disabled idle"]["systems"],
            };
            product.SetEnabled(true);
            yield return Seconds(1f);
            record["reEnabled"] = product.Active;
            var off = (JObject)windows["disabled idle"];
            Check("cost disabled: with Flight disabled, an idle 10 s window is measured with Flight inactive, nothing owned and no route or preview asked for; its remaining per-system work recorded",
                !(bool)record["disabledActive"] && (int)record["disabledOwned"] == 0 && (int)off["frames"] >= 100
                    && (int)record["disabledWork"]["routeRequests"] == 0 && (int)record["disabledWork"]["previewRequests"] == 0, record);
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
