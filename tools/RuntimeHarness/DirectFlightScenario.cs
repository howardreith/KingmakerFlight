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
        private IEnumerator StopWingsBeforeRise(UnitEntityData a, UnitEntityData walker,
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings, JObject data)
        {
            var rows = new JArray();
            data["wingsStop"] = rows;
            Select(a);
            data["wingSlot"] = EnsureWingsSlot(a, wings);
            Select(walker);
            yield return Seconds(.6f);
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(walker);
            yield return Seconds(.6f);
            foreach (bool preEnabled in new[] { false, true })
            {
                wings.IsOn = preEnabled;
                yield return Seconds(1f);
                var slot = WingsSlot(a, wings);
                int clicks = product.WingsClicksHandled, costs = product.Settlements;
                var row = new JObject { ["before"] = wings.IsOn, ["input"] = "slot down/up/click and selection Stop" };
                rows.Add(row);
                row["released"] = SlotRelease(slot, SlotDown(slot));
                float limit = Time.realtimeSinceStartup + 2f;
                // TickVertical skips the frame that created the order. Stop on that exact frame.
                while (product.WingsTakeoffPending(a) && product.AimLegCount == 0 && Time.realtimeSinceStartup < limit)
                    yield return null;
                row["submitted"] = product.AimLegCount;
                row["height"] = a.FlyHeight;
                row["activationOwned"] = product.WingsTakeoffPending(a);
                row["click"] = product.WingsLastClick;
                Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(1f);
                row["after"] = wings.IsOn;
                row["grounded"] = LandedState(a);
                row["finished"] = !product.WingsTakeoffPending(a) && product.AimLegCount == 0;
                row["clicks"] = product.WingsClicksHandled - clicks;
                row["settlements"] = product.Settlements - costs;
                bool ok = (bool)row["before"] == preEnabled && (int)row["submitted"] == 1 && (float)row["height"] == 0
                    && (bool)row["activationOwned"] != preEnabled && wings.IsOn == preEnabled
                    && (bool)row["grounded"] && (bool)row["finished"] && (int)row["clicks"] == 1;
                Check("direct Wings Stop: restore just the unacquired activation", ok, row);
                if (!ok) yield break;
            }
            yield return WingsBeforeRecognition(a, walker, wings, data);
        }

        private static UnitEntityData hiddenWings;
        private static int hiddenReads;

        // Delay only recognition of this activation. Leave the real slot,
        // ability, game commands and movement writer running.
        private static bool RecognizeWings(object entry)
        {
            if (hiddenWings == null || !ReferenceEquals(entry.GetType().GetField("Unit").GetValue(entry), hiddenWings))
                return true;
            hiddenReads++;
            return false;
        }

        private IEnumerator WingsBeforeRecognition(UnitEntityData a, UnitEntityData other,
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings, JObject data)
        {
            var rows = new JArray();
            data["recognition"] = rows;
            var method = product.Assembly.GetType("KingmakerFlight.Native.WingsActionBar")
                .GetMethod("AppliedToken", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var prefix = typeof(ElevationScenario).GetMethod(nameof(RecognizeWings),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            harmony.Patch(method, new Harmony12.HarmonyMethod(prefix));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("Wings recognition", () =>
            {
                hiddenWings = null;
                harmony.Unpatch(method, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
            }));
            foreach (string action in new[] { "stop", "walk", "acquire" })
            {
                wings.IsOn = false;
                yield return Seconds(1f);
                var real = a.Commands;
                var start = GroundOf(a);
                Vector3 point = action == "walk" ? Node(start + AwayFromCamera(a) * 3f) : start;
                int costs = product.Settlements, clicks = product.WingsClicksHandled;
                var row = new JObject { ["action"] = action, ["before"] = wings.IsOn };
                rows.Add(row);
                hiddenWings = a;
                hiddenReads = 0;
                float began = Time.realtimeSinceStartup;
                try
                {
                    var slot = WingsSlot(a, wings);
                    row["release"] = SlotRelease(slot, SlotDown(slot));
                    yield return Frames(2);
                    row["hidden"] = hiddenReads;
                    row["activated"] = wings.IsOn;
                    row["pending"] = product.WingsTakeoffPending(a);
                    row["submitted"] = product.AimLegCount;
                    row["height"] = a.FlyHeight;
                    other.Commands.InterruptAll();
                    var temporary = typeof(Kingmaker.UnitLogic.Commands.UnitCommands).GetNestedType("Temporary",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    var make = temporary.GetConstructors(System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                        .First(x => x.GetParameters().Length == 2);
                    using ((IDisposable)make.Invoke(new object[] { null, a }))
                        row["temporary"] = !ReferenceEquals(real, a.Commands);
                    row["restored"] = ReferenceEquals(real, a.Commands);
                    if (action == "stop") Game.Instance.UI.SelectionManager.Stop();
                    if (action == "walk")
                        Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, point, 0, false, false);
                }
                finally { hiddenWings = null; }
                row["elapsed"] = Time.realtimeSinceStartup - began;
                float peak = 0f;
                int launches = 0;
                bool active = false;
                do
                {
                    yield return new WaitForEndOfFrame();
                    peak = Mathf.Max(peak, a.FlyHeight);
                    if (product.AimLegCount != 0 && !active) launches++;
                    active = product.AimLegCount != 0;
                } while (Time.realtimeSinceStartup < began + 3f);
                row["launches"] = launches;
                row["peak"] = peak;
                row["distance"] = (GroundOf(a) - start).To2D().magnitude;
                row["miss"] = (GroundOf(a) - point).To2D().magnitude;
                row["clicks"] = product.WingsClicksHandled - clicks;
                row["settlements"] = product.Settlements - costs;
                if (action == "acquire")
                {
                    row["acquired"] = ReachedStep(a, .5f);
                    Outcome(a, "land");
                    yield return Seconds(1f);
                }
                row["after"] = wings.IsOn;
                row["grounded"] = LandedState(a);
                row["finished"] = !product.WingsTakeoffPending(a) && product.AimLegCount == 0;
                bool ok = (bool)row["pending"] && (int)row["submitted"] == 0 && (bool)row["finished"]
                    && (bool)row["grounded"] && wings.IsOn == (action == "acquire") && (float)row["miss"] < .5f
                    && (action == "acquire" ? (bool)row["acquired"] : peak == 0);
                Check("direct Wings before recognition: " + action, ok, row);
                if (!ok) yield break;
            }
        }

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

            yield return NativeLevelReversal(a, input, home, far, data);
            if (!ReachedStep(a, .5f) || (GroundOf(a) - home).To2D().magnitude > .4f) yield break;
            Focus(a);
            yield return Seconds(.4f);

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
                    ["guide"] = new JArray(product.AimPreviewGuide ?? new float[0]),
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
            // Sprint 16 continuation (R9): the outbound leg is given game time to clear the flyer's own 0.5 m column before
            // the return click (a fixed real-time wait left 0.5 game-s under the recorder's frame cost, so the return
            // landed in the column and was refused as "where the character is").
            yield return clip.Record(4f, 3, () => (a.Position - home).To2D().magnitude >= 1.5f);
            data["outbound"] = (a.Position - home).To2D().magnitude;
            data["legAtReversal"] = product.AimLegCount;
            data["below"]["orders"] = product.AimOrdersCommitted - committed;
            input.Ground = home;
            input.X -= 100;
            input.Mouse = true;
            yield return Frames(2);
            if (!input.MouseWasCaptured)
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, home, 0, false, false);
            yield return clip.Record(8f, 3, () => product.AimLegCount == 0 && !product.AimCommitPending && ReachedStep(a, .5f)
                && (a.Position - home).To2D().magnitude < .4f);
            yield return Frames(4);
            data["arrivedBeforeVertical"] = ReachedStep(a, .5f) && product.AimLegCount == 0;
            data["returnMiss"] = (a.Position - home).To2D().magnitude;
            data["orders"] = product.AimOrdersCommitted - committed;
            data["previews"] = product.AimPreviewRequests - previews;
            data["executionSearches"] = product.AimRouteRequests - start - (int)data["previews"];
            data["last"] = product.AimLastOrder;
            data["frames"] = clip.FrameCount;
            data["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "direct.gif"));
            data["trace"] = new JArray(product.AimTrace);
            if (ReachedStep(a, .5f) && product.AimLegCount == 0)
                yield return DelayedCourses(a, input, home, far, data);
            yield return VerticalPlay(a, input, data);
            if (LandedState(a) && wing != null)
                yield return StopWingsBeforeRise(a, walker, wing, data);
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

        // Intercept only in the private harness. Claim each path until every replay is over.
        private IEnumerator DelayedCourses(UnitEntityData unit, DestinationSample input, Vector3 home, Vector3 far, JObject data)
        {
            ObserveRouteCallbacks();
            var row = new JObject { ["input"] = "game ground clicks, controlled path delivery, one synthetic null result" };
            data["redirects"] = row;
            row["hook"] = InstallRouteAnswerDelay();
            if (!(bool)row["hook"]) { Check("direct replay: no delay hook", false, row); yield break; }
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            var clip = new ClipRecorder(720, .8f);
            var paths = new List<Pathfinding.Path>();
            var replies = new List<Delegate>();
            int orders = product.AimOrdersCommitted;
            int refused = product.AimOrdersRefused;
            IEnumerator Request(Vector3 point)
            {
                int count = paths.Count;
                input.X += 40f;
                input.Ground = point;
                yield return Frames(2);
                RouteReplay.Callback = null;
                RouteAnswer.Withheld = true;
                RouteAnswer.Capture = answer =>
                {
                    if (paths.Count != count || answer == null || answer.error || RouteReplay.Callback == null ||
                        answer.CompleteState != PathCompleteState.Complete || answer.vectorPath == null || answer.vectorPath.Count < 2) return;
                    answer.Claim(row);
                    paths.Add(answer);
                    replies.Add(RouteReplay.Callback);
                };
                handler.OnClick(null, point, 0, false, false);
                float limit = Time.realtimeSinceStartup + .8f;
                while (paths.Count == count && Time.realtimeSinceStartup < limit) yield return null;
                RouteAnswer.Capture = null;
                RouteAnswer.Withheld = false;
            }
            try
            {
                // A is valid. A failed answer must leave it moving.
                yield return Request(far);
                if (paths.Count != 1) yield break;
                replies[0].DynamicInvoke(paths[0]);
                float end = Time.realtimeSinceStartup + 1.5f;
                while ((unit.Position - home).To2D().magnitude < 1.35f && Time.realtimeSinceStartup < end)
                    yield return clip.Record(.1f);
                var moving = unit.Commands.Move;
                var from = unit.Position;
                yield return Request(home);
                if (paths.Count != 2) yield break;
                replies[1].DynamicInvoke(new object[] { null });
                yield return clip.Record(.14f);
                row["continued"] = moving != null && !moving.IsFinished && ReferenceEquals(moving, unit.Commands.Move)
                    && product.AimOrdersCommitted == orders + 1;
                row["progress"] = (unit.Position - from).To2D().magnitude;
                row["refused"] = product.AimOrdersRefused - refused;
                // Withhold B. Deliver C, then replay the real callbacks of B and A in reverse.
                yield return Request(Node(Vector3.Lerp(home, far, .84f)));
                if (paths.Count != 3) yield break;
                row["waitingB"] = product.AimCommitPending;
                row["generationB"] = product.DestinationGeneration;
                yield return Request(home);
                if (paths.Count != 4) yield break;
                row["generationC"] = product.DestinationGeneration;
                row["waitingC"] = product.AimCommitPending && product.AimLegCount == 1 && product.AimOrdersCommitted == orders + 1;
                replies[3].DynamicInvoke(paths[3]);
                row["acceptedC"] = product.AimRouteState;
                replies[2].DynamicInvoke(paths[2]);
                replies[0].DynamicInvoke(paths[0]);
                row["afterReplay"] = product.AimRouteState;
                yield return Frames(3);
                for (end = Time.realtimeSinceStartup + 6f; product.AimLegCount > 0 && Time.realtimeSinceStartup < end;)
                    yield return clip.Record(.15f);
                yield return Frames(8);
                row["miss"] = (unit.Position - home).To2D().magnitude;
                row["height"] = unit.FlyHeight;
                row["orders"] = product.AimOrdersCommitted - orders;
                row["settled"] = !product.AimCommitPending && product.AimLegCount == 0;
                row["trace"] = new JArray(product.AimTrace);
            }
            finally
            {
                RouteAnswer.Capture = null;
                RouteAnswer.Withheld = false;
                foreach (var path in paths) path.Release(row);
                row["paths"] = paths.Count;
                row["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "redirects.gif"));
                Check("direct replay: only A and C ran, failed replacement left A in motion", clip.Failure == null
                    && (int?)row["orders"] == 2 && (bool?)row["continued"] == true && (float?)row["miss"] < .4f, row);
            }
        }

        private IEnumerator NativeLevelReversal(UnitEntityData unit, DestinationSample input, Vector3 home, Vector3 far, JObject data)
        {
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            var row = new JObject();
            data["nativeLevel"] = row;
            var clip = new ClipRecorder(720, .8f);
            int requests = product.AimRouteRequests, orders = product.AimOrdersCommitted, marks = product.AimOrderMarkersShown;
            row["optionsOff"] = !product.DestinationControls && !product.PilotEnabled && !product.SpellFlightOption;
            input.Ground = far;
            yield return Frames(3);
            row["groundClickMark"] = handler.OnClick(null, far, 0, false, false);
            yield return Frames(3);
            var move = unit.Commands.Move;
            row["native"] = move != null && move.CreatedByPlayer && !move.IsFinished;
            row["groundMoveMark"] = move?.ShowTargetMarker;
            row["marks"] = product.AimOrderMarkersShown - marks;
            var live = product.AimOrderMarkerLive;
            if (live?.Length == 17) row["lines"] = new JArray(live);
            // Since Sprint 16 (C1) the confirmation is the game's own four-part indicator at the aerial endpoint.
            var clover = (float[])product.Optional("OrderCloverLive");
            if (clover != null)
            {
                row["clover"] = new JArray(clover);
                // The floor under the indicator itself (the game's formation helper places the move's target, which on a
                // slope is not at the clicked point's height).
                var over = new Vector3(clover[2], clover[3] + 1f, clover[4]);
                row["cloverGround"] = Physics.Raycast(over, Vector3.down, out RaycastHit under, 4f, NativeProbe.GroundMask) ? under.point.y : far.y;
            }
            row["orders"] = product.AimOrdersCommitted - orders;
            row["searches"] = product.AimRouteRequests - requests;
            for (float end = Time.realtimeSinceStartup + 2f; Time.realtimeSinceStartup < end && (unit.Position - home).To2D().magnitude < 1.7f;)
                yield return clip.Record(.12f);
            var at = unit.Position;
            row["outbound"] = (at - home).To2D().magnitude;
            row["before"] = unit.FlyHeight;
            input.Ground = home;
            input.X -= 90;
            bool prior = Game.Instance.IsPaused;
            try
            {
                Game.Instance.IsPaused = true;
                yield return Frames(3);
                handler.OnClick(null, home, 0, false, false);
                yield return Frames(8);
                row["held"] = Game.Instance.IsPaused && !prior && product.AimCommitPending && move != null &&
                    !move.IsFinished && ReferenceEquals(move, unit.Commands.Move);
                row["pauseDrift"] = Vector3.Distance(at, unit.Position);
                row["pausedSearches"] = product.AimRouteRequests - requests;
                row["pausedOrders"] = product.AimOrdersCommitted - orders;
            }
            finally { Game.Instance.IsPaused = prior; }
            yield return clip.Record(.5f);
            for (float end = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < end &&
                (product.AimCommitPending || product.AimLegCount != 0);) yield return clip.Record(.15f);
            yield return Frames(5);
            row["miss"] = (unit.Position - home).To2D().magnitude;
            row["after"] = unit.FlyHeight;
            row["returnOrders"] = product.AimOrdersCommitted - orders;
            row["returnSearches"] = product.AimRouteRequests - requests;
            row["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "native-level.gif"));
            Check("native level: one aerial confirmation and a paused redirect from a running native move",
                (bool)row["native"] && (bool)row["held"] && (int)row["marks"] == 1 && (int)row["returnOrders"] == 1
                && ReachedStep(unit, .5f) && (float)row["miss"] < .4f && (long)row["bytes"] > 0 && clip.Failure == null, row);
        }
    }
}
