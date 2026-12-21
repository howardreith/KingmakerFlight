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
            var data = new JObject { ["input"] = "injected pointer samples and native ground handler calls" };
            stages.Add(new JObject { ["label"] = "direct", ["direct"] = data });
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
            yield return Seconds(1.2f);
            data["baseAltitude"] = a.FlyHeight;
            data["distance"] = (far - home).To2D().magnitude;
            Check("direct setup: one Wings takeoff to minimum height on a measured course", !initial && !product.PilotEnabled
                && action != null && action.Accepted && ReachedStep(a, 0.5f) && (float)data["distance"] > 5f, data);

            product.SetDestinationControls(true);
            input.Ground = home;
            yield return Frames(5);
            int start = product.AimRouteRequests, red = 0, captions = 0;
            for (int i = 0; i < 36; i++)
            {
                input.X += 8;
                input.Ground = Vector3.Lerp(home, far, (i + 1) / 36f);
                yield return null;
                if (product.AimDrawnRefused) red++;
                string label = product.AimLabel ?? "";
                if (label.Contains("finding") || label.Contains("checking the route")) captions++;
            }
            data["sweepSearches"] = product.AimRouteRequests - start;
            data["red"] = red;
            data["pendingCaptions"] = captions;
            yield return Seconds(0.4f);
            data["afterPause"] = product.AimRouteRequests - start;
            int committed = product.AimOrdersCommitted, held = product.AimPointerTicksHeld;
            // No completed click follows these samples. The engine would keep the drag.
            input.Mouse = input.MouseHeld = true;
            yield return Frames(2);
            input.X += 40;
            yield return Frames(8);
            input.MouseHeld = false;
            yield return Frames(5);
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
            input.Mouse = true;
            yield return Frames(2);
            if (!input.MouseWasCaptured)
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, far, 0, false, false);
            yield return clip.Record(0.7f);
            data["outbound"] = (a.Position - home).To2D().magnitude;
            data["legAtReversal"] = product.AimLegCount;
            input.Ground = home;
            input.X -= 100;
            input.Mouse = true;
            yield return Frames(2);
            if (!input.MouseWasCaptured)
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, home, 0, false, false);
            yield return clip.Record(2.5f);
            data["returnMiss"] = (a.Position - home).To2D().magnitude;
            data["orders"] = product.AimOrdersCommitted - committed;
            data["last"] = product.AimLastOrder;
            data["frames"] = clip.FrameCount;
            data["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "direct.gif"));
            data["trace"] = new JArray(product.AimTrace);
            evidence.WriteJson("direct", data);
            Check("direct sweep: no speculative route, refusal or pending caption", (int)data["sweepSearches"] == 0 && red == 0 && captions == 0, data);
            Check("direct press: the game keeps the pointer and no order is issued before click resolution",
                !(bool)data["downClaimed"] && (int)data["pointerTicksSuppressed"] == 0 && (int)data["ordersDuringDrag"] == 0, data);
            Check("direct reversal: a moving flyer returned before the outbound order arrived", (int)data["orders"] == 2
                && (int)data["legAtReversal"] == 1 && (float)data["outbound"] > 0.75f && (float)data["returnMiss"] < 0.4f
                && product.AimLegCount == 0 && ReachedStep(a, 0.5f) && (long)data["bytes"] > 0 && clip.Failure == null, data);
        }
    }
}
