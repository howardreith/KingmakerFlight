using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Inject the ambiguous button frame separately from a completed game click. No OS input.
        private IEnumerator DirectFlight(UnitEntityData a, UnitEntityData walker)
        {
            var data = new JObject { ["input"] = "injected in-scene cursor, native Tick and selection, resolved ground call on reversal" };
            stages.Add(new JObject { ["label"] = "direct", ["record"] = data });
            ListenForPointerTicks();
            var wing = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wing != null && !wing.IsOn) wing.IsOn = true;
            bool initial = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("direct", () =>
            {
                AimInjector.Destination = null;
                product.SetDestinationControls(initial);
                LandIfHeld(a, walker);
            }));
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            StartInjector();
            var input = new DestinationSample();
            AimInjector.Destination = input;
            var home = GroundOf(a);
            var dir = AwayFromCamera(a);
            var far = Node(home + dir * 7f);
            var action = Outcome(a, "ascend", data, "takeoff");
            var takeoff = new JArray();
            data["rise"] = takeoff;
            for (float end = Time.realtimeSinceStartup + 1.2f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                takeoff.Add(SampleHeight(a, home));
            }
            data["baseAltitude"] = a.FlyHeight;
            data["distance"] = (far - home).To2D().magnitude;
            Check("direct setup: one Wings takeoff to minimum height on a measured course", !initial && !product.PilotEnabled
                && takeoff.Any(row => (float)row["height"] > .01f && (float)row["height"] < .49f)
                && action != null && action.Accepted && ReachedStep(a, 0.5f) && (float)data["distance"] > 5f, data);

            product.SetDestinationControls(true);
            input.Ground = home;
            yield return Frames(5);
            int start = product.AimRouteRequests, previews = product.AimPreviewRequests, red = 0, captions = 0;
            var sweep = new ClipRecorder(720, .8f);
            var sweepFrames = new JArray();
            data["sweep"] = sweepFrames;
            for (int i = 0; i < 36; i++)
            {
                input.X += 8;
                input.Ground = Vector3.Lerp(home, far, (i + 1) / 36f);
                yield return null;
                if (i % 3 == 0) yield return sweep.Capture();
                sweepFrames.Add(new JObject { ["drawn"] = product.AimPreviewDrawn, ["label"] = product.AimLabel,
                    ["state"] = product.AimDrawnState, ["searches"] = product.AimRouteRequests - start });
                if (product.AimDrawnRefused) red++;
                string label = product.AimLabel ?? "";
                if (label.Contains("finding") || label.Contains("checking the route")) captions++;
            }
            data["sweepBytes"] = sweep.Save(Path.Combine(evidence.Directory, "clips", "sweep.gif"));
            data["sweepSearches"] = product.AimRouteRequests - start;
            data["red"] = red;
            data["pendingCaptions"] = captions;
            yield return Seconds(0.4f);
            data["afterPause"] = product.AimRouteRequests - start;
            int committed = product.AimOrdersCommitted, held = product.AimPointerTicksHeld;
            // No completed click follows these samples. The engine would keep the drag.
            int entries = PointerWitness.Entries, bodies = PointerWitness.Bodies;
            yield return NativeThreshold(input, a, walker, far, true, data);
            data["pointerEntries"] = PointerWitness.Entries - entries;
            data["pointerBodies"] = PointerWitness.Bodies - bodies;
            data["downClaimed"] = input.MouseWasCaptured;
            data["pointerTicksSuppressed"] = product.AimPointerTicksHeld - held;
            data["ordersDuringDrag"] = product.AimOrdersCommitted - committed;
            Game.Instance.UI.SelectionManager.Stop();
            input.Escape = true;
            yield return Frames(5);
            // Use the same starting point for the filmed leg on both products.
            if ((a.Position - home).To2D().magnitude > 0.25f)
            {
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, home, 0, false, false);
                yield return Seconds(3f);
            }
            input.X += 40;
            input.Ground = far;
            yield return Seconds(0.4f);
            var clip = new ClipRecorder(720, 0.8f);
            ClipRecorder.CloseHoverTooltips();
            yield return clip.Record(0.5f);
            committed = product.AimOrdersCommitted;
            yield return NativeThreshold(input, a, walker, far, false, data);
            yield return clip.Record(0.7f);
            data["outbound"] = (a.Position - home).To2D().magnitude;
            data["legAtReversal"] = product.AimLegCount;
            data["below"]["orders"] = product.AimOrdersCommitted - committed;
            input.Ground = home;
            input.X -= 100;
            input.Mouse = true;
            yield return Frames(2);
            if (!input.MouseWasCaptured)
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, home, 0, false, false);
            yield return clip.Record(2.5f);
            data["arrivedBeforeVertical"] = ReachedStep(a, .5f) && product.AimLegCount == 0;
            data["returnMiss"] = (a.Position - home).To2D().magnitude;
            data["orders"] = product.AimOrdersCommitted - committed;
            data["previews"] = product.AimPreviewRequests - previews;
            data["executionSearches"] = product.AimRouteRequests - start - (int)data["previews"];
            data["last"] = product.AimLastOrder;
            data["frames"] = clip.FrameCount;
            data["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "direct.gif"));
            data["trace"] = new JArray(product.AimTrace);
            yield return VerticalPlay(a, input, data);
            evidence.WriteJson("direct", data);
            Check("direct sweep: no speculative route, refusal or pending caption", (int)data["sweepSearches"] == 0 && red == 0 && captions == 0
                && (int)data["afterPause"] == 0 && (int)data["previews"] == 0 && (int)data["executionSearches"] >= 2
                && sweepFrames.All(row => (bool)row["drawn"] && (string)row["state"] == "neutral")
                && (long)data["sweepBytes"] > 0, data);
            Check("direct press: the game keeps the pointer and no order is issued before click resolution",
                (int)data["pointerEntries"] >= 2 && (int)data["pointerEntries"] == (int)data["pointerBodies"]
                && !(bool)data["downClaimed"] && (int)data["pointerTicksSuppressed"] == 0 && (int)data["ordersDuringDrag"] == 0
                && (bool?)data["above"]["drag"] == true && (bool?)data["above"]["changedSelection"] == true
                && (bool?)data["below"]["drag"] == false && (int?)data["below"]["orders"] == 1, data);
            Check("direct reversal: a moving flyer returned before the outbound order arrived", (int)data["orders"] == 2
                && (int)data["legAtReversal"] == 1 && (float)data["outbound"] > 0.75f && (float)data["returnMiss"] < 0.4f
                && (bool)data["arrivedBeforeVertical"] && (long)data["bytes"] > 0 && clip.Failure == null, data);
        }
    }
}
