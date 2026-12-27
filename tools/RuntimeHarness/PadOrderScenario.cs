using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Supply stick vectors where Flight reads Rewired. No pointer, world point,
        // Flight plan, selected path or walk command is supplied by this adapter.
        private static class PadAxes
        {
            public static Vector2 Left, Right;
            public static int LeftReads, RightReads;

            public static bool Before(int xAxisActionId, int yAxisActionId, ref Vector2 __result)
            {
                if (GamePad.Instance.CurrentInputLayer?.ContextName != "KingmakerFlight") return true;
                if (xAxisActionId == 0 && yAxisActionId == 1)
                {
                    __result = Left;
                    if (Left != Vector2.zero) LeftReads++;
                    return false;
                }
                if (xAxisActionId == 2 && yAxisActionId == 3)
                {
                    __result = Right;
                    if (Right != Vector2.zero) RightReads++;
                    return false;
                }
                return true;
            }
        }

        private void InjectPadAxes()
        {
            var read = Type.GetType("Rewired.Player, Rewired_Core", true).GetMethod("GetAxis2D", new[] { typeof(int), typeof(int) });
            harmony.Patch(read, new HarmonyMethod(typeof(PadAxes).GetMethod(nameof(PadAxes.Before))), null);
            var requestRoute = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetMethod("RequestRoute", BindingFlags.Static | BindingFlags.NonPublic);
            harmony.Patch(requestRoute, null, null, new HarmonyMethod(typeof(RouteReplay).GetMethod(nameof(RouteReplay.Observe))));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("padAxes", () =>
            {
                PadAxes.Left = PadAxes.Right = Vector2.zero;
                VirtualPad.EndHold();
                harmony.Unpatch(read, HarmonyPatchType.Prefix, harmony.Id);
                harmony.Unpatch(requestRoute, HarmonyPatchType.Transpiler, harmony.Id);
                RouteReplay.Callback = null;
                product.SetDestinationControls(false);
            }));
            product.SetDestinationControls(true);
        }

        private IEnumerator PadExploration(UnitEntityData a)
        {
            InjectPadAxes();
            var detail = new JObject { ["focused"] = Application.isFocused, ["tier"] = VirtualPad.Tier };
            yield return VirtualPad.Press(PadOpen);
            bool tap = !product.GamepadModeOpen && !product.GamepadLayerHeld;
            VirtualPad.BeginHold(PadOpen);
            yield return Seconds(0.8f);
            bool opened = product.GamepadModeOpen;
            yield return VirtualPad.Press(PadBack);
            bool protectedRelease = !product.GamepadModeOpen && product.GamepadLayerHeld;
            VirtualPad.EndHold();
            yield return Frames(6);
            bool released = !product.GamepadLayerHeld;
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            yield return VirtualPad.Press(PadUp);
            yield return Frames(6);
            bool planned = product.PanelPlannedAltitude == 0.5f && !product.AimActive;
            yield return VirtualPad.Press(PadOk);
            yield return Seconds(1f);
            detail["tap"] = tap;
            detail["opened"] = opened;
            detail["held"] = protectedRelease;
            detail["released"] = released;
            detail["planned"] = planned;
            detail["takeoff"] = product.OwnedAltitude(a);
            detail["enabled"] = product.DestinationControls;
            detail["readout"] = new JArray(product.ReadoutLines());
            Check("pad entry: tap, held close, release, grounded takeoff", tap && opened && protectedRelease && released
                && planned && product.GamepadModeOpen && ReachedStep(a, 0.5f) && product.DestinationControls, detail);

            int orders = product.AimOrdersCommitted, moves = PadMoves.Count;
            Vector3 start = a.Position;
            PadAxes.Left = Vector2.right * 0.1f;
            yield return Frames(6);
            PadAxes.Left = Vector2.zero;
            bool drift = !product.AimActive;
            Vector2 before = RewiredCursorController.CursorPos;
            RouteReplay.Callback = null;
            yield return AimWithStick(a, 2.8f);
            float[] first = product.AimGround;
            Delegate answer = RouteReplay.Callback;
            long generation = product.DestinationGeneration;
            var trial = new JObject { ["drift"] = drift, ["focus"] = Application.isFocused, ["label"] = product.AimLabel,
                ["cursor"] = RewiredCursorController.CursorPos.ToString(), ["cursorBefore"] = before.ToString(),
                ["allowed"] = product.AimAllowed, ["generation"] = generation, ["tier"] = "injected Rewired axis and button reads" };
            yield return AimWithStick(a, 4f);
            float[] point = product.AimGround;
            bool valid = product.AimAllowed && product.AimRouteLinePoints == 0 && product.AimPreviewDrawn
                && product.DestinationGeneration > generation && point != null && first != null && !SameDestination(first, point);
            long next = product.DestinationGeneration;
            var discards = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetField("routeCallbacksDiscarded", BindingFlags.NonPublic | BindingFlags.Static);
            int baseline = (int)discards.GetValue(null);
            answer?.DynamicInvoke(new Pathfinding.ForcedPath(new List<Vector3> { a.Position, a.Position }));
            bool stale = (int)discards.GetValue(null) == baseline + 1 && SameDestination(point, product.AimGround) && product.DestinationGeneration == next;
            Vector3 camera = Game.GetCamera().transform.position;
            PadAxes.Right = Vector2.up * 0.55f;
            yield return Frames(10);
            PadAxes.Right = Vector2.zero;
            yield return Frames(4);
            float pan = Vector3.Distance(camera, Game.GetCamera().transform.position);
            bool stable = SameDestination(point, product.AimGround) && next == product.DestinationGeneration;
            yield return VirtualPad.Press(PadBack);
            yield return Frames(5);
            trial["newGeneration"] = next;
            trial["valid"] = valid;
            trial["staleDiscarded"] = stale;
            trial["stable"] = stable;
            trial["cameraMetres"] = pan;
            trial["leftReads"] = PadAxes.LeftReads;
            trial["rightReads"] = PadAxes.RightReads;
            trial["movement"] = (a.Position - start).To2D().magnitude;
            trial["moves"] = PadMoves.Count - moves;
            trial["afterCancelOpen"] = product.GamepadModeOpen;
            Check("pad cursor: exploration aim, retarget, camera, stale answer and free cancel", drift && valid && stable && stale
                && pan > 0.1f && PadAxes.RightReads > 0 && PadAxes.LeftReads > 6 && product.GamepadModeOpen && !product.AimActive
                && moves == PadMoves.Count && orders == product.AimOrdersCommitted && (float)trial["movement"] < 0.01f, trial);
            yield return PadPendingCancel(a);
            if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
            yield return Frames(5);
            bool closed = !product.GamepadModeOpen && !product.GamepadLayerHeld;
            VirtualPad.BeginHold(PadOpen);
            yield return Seconds(0.8f);
            yield return VirtualPad.Press(PadUp);
            bool vertical = product.AimSequenceName == "VerticalOnly" && product.AimAllowed;
            var overlay = new InputLayer { ContextName = "FlightHarnessModal" };
            var pushed = GamePad.Instance.PushLayer(overlay);
            bool retired;
            try
            {
                yield return Frames(5);
                retired = !product.AimActive && !product.GamepadModeOpen && product.GamepadLayerHeld;
            }
            finally { pushed.Dispose(); }
            VirtualPad.EndHold();
            yield return Frames(6);
            Check("pad forced close: overlay retires flight and protects the held release", closed && vertical && retired
                && !product.GamepadLayerHeld && !product.GamepadModeOpen && !product.AimActive && product.AimOrdersCommitted == orders,
                new JObject { ["closed"] = closed, ["vertical"] = vertical, ["retired"] = retired, ["layer"] = GamePad.Instance.CurrentInputLayer?.ContextName });
        }

        private IEnumerator PadPendingCancel(UnitEntityData a)
        {
            int commits = product.AimOrdersCommitted, moves = PadMoves.Count;
            bool installed = InstallRouteAnswerDelay();
            RouteAnswer.Withheld = true;
            PadAxes.Left = Vector2.right * 0.7f;
            yield return Frames(12);
            PadAxes.Left = Vector2.zero;
            yield return Frames(2);
            string hint = PadLines();
            bool neutral = product.AimDrawnState == "neutral" && !product.AimAllowed && hint.Contains("B cancel") && !hint.Contains("A fly");
            RouteAnswer.Withheld = false;
            yield return VirtualPad.Press(PadBack);
            yield return Frames(5);
            yield return AimWithStick(a, 2.5f);
            bool first = product.AimAllowed;
            long generation = product.DestinationGeneration;
            PadAxes.Left = Vector2.right * 0.8f;
            yield return VirtualPad.Press(PadOk);
            PadAxes.Left = Vector2.zero;
            yield return Seconds(0.5f);
            bool changed = product.AimAllowed && generation != product.DestinationGeneration && !product.AimCommitPending
                && commits == product.AimOrdersCommitted;
            yield return VirtualPad.Press(PadUp);
            yield return VirtualPad.Press(PadDown);
            yield return Frames(4);
            bool level = product.AimAllowed && product.AimSequenceName == "MoveOnly" && product.AimTarget == 0.5f;
            int answers = RouteAnswer.Calls;
            RouteAnswer.Withheld = true;
            bool waiting;
            try
            {
                yield return VirtualPad.Press(PadOk);
                for (int i = 0; i < 15 && RouteAnswer.Calls == answers; i++) yield return null;
                waiting = product.AimCommitPending && RouteAnswer.Calls > answers;
                yield return VirtualPad.Press(PadBack);
            }
            finally { RouteAnswer.Withheld = false; }
            yield return Frames(5);
            Check("pad pending: retarget plus confirm is preview only and B cancels an actual route wait",
                installed && neutral && first && changed && level && waiting && !product.AimActive && product.GamepadModeOpen
                && commits == product.AimOrdersCommitted && moves == PadMoves.Count && ReachedStep(a, 0.5f),
                new JObject { ["neutral"] = neutral, ["hint"] = hint, ["first"] = first, ["changed"] = changed, ["level"] = level, ["waiting"] = waiting,
                    ["commits"] = product.AimOrdersCommitted - commits, ["moves"] = PadMoves.Count - moves });
        }

        private static float PadDistance(UnitEntityData actor, float[] ground)
        {
            if (ground == null) return -1f;
            return (new Vector3(ground[0], ground[1], ground[2]) - actor.Position).To2D().magnitude;
        }

        private IEnumerator AimWithStick(UnitEntityData a, float minimum)
        {
            // A feedback loop stops holding the axis when the preview is far enough.
            // The product alone chooses the hit and path from the native screen cursor.
            PadAxes.Left = (Game.Instance.Player.IsInCombat ? Vector2.up : Vector2.right) * 0.72f;
            for (int i = 0; i < 100; i++)
            {
                yield return null;
                if (PadDistance(a, product.AimGround) >= minimum) break;
            }
            PadAxes.Left = Vector2.zero;
            yield return Seconds(0.65f);
        }

        private IEnumerator PadCombatOrders(UnitEntityData a, TurnController turn, bool pilot)
        {
            var film = new ClipRecorder(800, 1f);
            ClipRecorder.CloseHoverTooltips();
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            yield return Frames(6);
            SetRemainingMetres(a, turn, 12f);
            Func<float> balance = () => turn.GetRemainingTime() * a.CurrentSpeedMps;
            int baseline = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            if (request.Scenario == "s09-pad-floor-open" || request.Scenario == "s13-fly-pad-open")
            {
                var roof = new GameObject("Flight lab pad roof");
                roof.transform.position = a.Position + Vector3.up * 2.5f;
                roof.AddComponent<BoxCollider>().size = new Vector3(2f, 0.1f, 2f);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("padRoof", () =>
                {
                    if (roof != null) UnityEngine.Object.Destroy(roof);
                }));
                yield return Frames(5);
                int writes = product.TrajectoryWrites, settled = product.Settlements;
                yield return VirtualPad.Press(PadUp);
                yield return Frames(6);
                var blocked = new JObject { ["label"] = product.AimLabel, ["target"] = product.AimTarget, ["hint"] = PadLines() };
                bool red = product.AimTarget == 1.5f && product.AimDrawnRefused && !product.AimAllowed
                    && (product.AimLabel ?? "").Contains("floor");
                yield return VirtualPad.Press(PadOk);
                yield return Frames(8);
                bool roofRefused = product.AimDrawnRefused && product.AimOrdersCommitted == baseline;
                yield return VirtualPad.Press(PadBack);
                yield return Frames(6);
                roof.SetActive(false);
                UnityEngine.Object.Destroy(roof);
                blocked["remaining"] = balance();
                blocked["opened"] = product.GamepadModeOpen;
                blocked["roofRefused"] = roofRefused;
                blocked["orders"] = product.AimOrdersCommitted - baseline;
                Check("floor pad: refused roof, cancel, same mode", red && roofRefused && product.GamepadModeOpen
                    && !product.AimActive && !product.AimCommitPending && !product.AimDescentPending && Near(balance(), 12f)
                    && ReachedStep(a, 0.5f) && baseline == product.AimOrdersCommitted && moves == PadMoves.Count
                    && settled == product.Settlements && writes == product.TrajectoryWrites && rolls == product.PilotCheckCounts[0], blocked);
            }

            yield return VirtualPad.PressTogether(PadUp, PadOk);
            yield return Frames(6);
            bool simultaneous = product.AimAllowed && product.AimTarget == 1.5f && ReachedStep(a, 0.5f) && product.AimOrdersCommitted == baseline
                && !product.PanelPlannedAltitude.HasValue && Math.Abs(balance() - 12f) < 0.001f;
            SetRemainingMetres(a, turn, 0.1f);
            yield return VirtualPad.Press(PadOk);
            yield return Frames(4);
            string redHint = PadLines();
            bool refused = product.AimDrawnRefused && !product.AimAllowed && !redHint.Contains("A fly") && redHint.Contains("B cancel")
                && Math.Abs(balance() - 0.1f) < 0.001f;
            var detail = new JObject { ["simultaneous"] = simultaneous, ["redHint"] = redHint, ["refused"] = refused, ["reason"] = product.AimLabel, ["focused"] = Application.isFocused };
            SetRemainingMetres(a, turn, 12f);
            yield return Frames(6);
            bool recovered = product.AimAllowed && product.AimTarget == 1.5f;
            detail["recovered"] = recovered;
            Check("pad approval: edit plus confirm only previews, stale approval refused then recovered", simultaneous && refused && recovered
                && baseline == product.AimOrdersCommitted && moves == PadMoves.Count && rolls == product.PilotCheckCounts[0], detail);

            yield return VirtualPad.Press(PadBack);
            bool cancelled = product.GamepadModeOpen && !product.AimActive && product.AimOrdersCommitted == baseline
                && Math.Abs(balance() - 12f) < 0.002f && rolls == product.PilotCheckCounts[0] && moves == PadMoves.Count;
            yield return VirtualPad.Press(PadUp);
            yield return Frames(6);
            Check("pad fresh vertical: cancel and edit again", cancelled && product.AimAllowed && product.AimTarget == 1.5f
                && product.AimSequenceName == "VerticalOnly", new JObject { ["cancelled"] = cancelled, ["line"] = product.AimLabel });
            foreach (string kind in new[] { "VerticalOnly", "MoveOnly", "Diagonal" })
            {
                // Separate budget fixtures. Never adjust the balance during an order.
                if (kind != "VerticalOnly")
                {
                    SetRemainingMetres(a, turn, 12f);
                    yield return Frames(5);
                }
                float height = product.OwnedAltitude(a) ?? -1f;
                float budget = balance();
                baseline = product.AimOrdersCommitted;
                moves = PadMoves.Count;
                rolls = product.PilotCheckCounts[0];
                int segments = product.AimSegmentsIssued, settlements = product.Settlements;
                bool vertical = kind == "VerticalOnly", combined = kind == "Diagonal";
                Vector3 origin = a.Position;
                if (!vertical)
                {
                    yield return AimWithStick(a, combined ? 3.6f : 3f);
                    yield return film.Record(0.45f);
                }
                if (combined)
                {
                    yield return VirtualPad.Press(PadUp);
                    yield return Frames(5);
                }
                float[] goal = product.AimGround;
                float distance = PadDistance(a, goal);
                // The pathfinder may bend around an obstacle. Price every displayed
                // ground segment independently of the endpoint displacement and quote.
                float[] route = product.AimPreviewRoute;
                int shownLegs = vertical ? 0 : (route?.Length ?? 0) / 3 - 1;
                float path = RouteLength(route);
                // The Wings' prices since 0.1.5 (twice the rise, 74875ce3), or the spell's: 1 m straight up 2 either way; a
                // combined climb of 1 m beside a path of at least 1 m H + 2 with the pilot off, max(H, 1) + 1 = H + 1 with it on.
                float expected = flySpellPrices
                    ? (vertical ? SpellUpPrice(0f, 1f, pilot) : combined ? SpellUpPrice(path, 1f, pilot) : path)
                    : vertical ? 2f : path + (combined ? (pilot ? 1f : 2f) : 0f);
                float target = kind == "MoveOnly" ? height : height + 1f;
                float quote = product.AimCostMetres ?? -1f;
                bool shown = product.AimPreviewDrawn && product.AimAllowed && product.AimSequenceName == kind
                    && (vertical || product.AimRouteLinePoints >= 2) && Math.Abs((product.AimTarget ?? -1f) - target) < 0.001f;
                var order = new JObject { ["kind"] = kind, ["pilot"] = pilot, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel,
                    ["shown"] = shown, ["routePoints"] = product.AimRouteLinePoints, ["path"] = path, ["shownLegs"] = shownLegs,
                    ["expected"] = expected, ["quote"] = quote, ["start"] = height,
                    ["target"] = target, ["distance"] = distance, ["frame"] = film.FrameCount, ["available"] = budget,
                    ["actorScreen"] = Game.GetCamera().WorldToScreenPoint(a.Position).ToString(),
                    ["cursor"] = RewiredCursorController.CursorPos.ToString(), ["hit"] = goal == null ? null : new JArray(goal),
                    ["tier"] = VirtualPad.Tier, ["padLayer"] = GamePad.Instance.CurrentInputLayer?.ContextName };
                yield return film.Record(0.7f);
                order["beforeConfirm"] = balance();
                order["forecast"] = Forecast(order, budget, quote, vertical);
                order["previewRolls"] = product.PilotCheckCounts[0] - rolls;
                order["previewMoves"] = PadMoves.Count - moves;
                yield return VirtualPad.Press(PadOk);
                for (int i = 0; i < 60 && baseline == product.AimOrdersCommitted; i++) yield return null;
                bool marker = product.AimOrderMarker != null;
                yield return null;
                marker &= product.AimOrderMarker != null;
                yield return film.Record(vertical ? 1f : 2.5f);
                for (int i = 0; i < 90 && (product.AimOrderMarker != null || a.View.MovementAgent.IsReallyMoving); i++)
                    yield return Seconds(0.1f);
                yield return Seconds(0.4f);
                bool complete = product.AimOrderMarker == null && !product.AimCommitPending && !a.View.MovementAgent.IsReallyMoving;
                float travel = (a.Position - origin).To2D().magnitude;
                float spend = budget - balance();
                float error = vertical ? travel : PadDistance(a, goal);
                int commands = PadMoves.Count - moves;
                int legs = product.AimSegmentsIssued - segments;
                order["markers"] = marker;
                order["complete"] = complete;
                order["end"] = product.OwnedAltitude(a);
                order["travel"] = travel;
                order["error"] = error;
                order["spent"] = spend;
                order["remaining"] = balance();
                order["orders"] = product.AimOrdersCommitted - baseline;
                order["commands"] = commands;
                order["segments"] = legs;
                order["settlements"] = product.Settlements - settlements;
                order["rolls"] = product.PilotCheckCounts[0] - rolls;
                order["sameTurn"] = ReferenceEquals(CurrentTurn, turn);
                order["message"] = product.PlayerMessage;
                order["receipt"] = product.LastSettlement;
                Check("pad order " + kind + ": one displayed approval and matching native execution",
                    shown && (bool)order["forecast"] && marker && complete && (bool)order["sameTurn"] && Math.Abs(budget - 12f) < 0.002f
                    && Math.Abs((float)order["beforeConfirm"] - budget) < 0.002f
                    && (int)order["previewRolls"] == 0 && (int)order["previewMoves"] == 0 && Math.Abs(quote - expected) < 0.05f
                    && Math.Abs(spend - quote) < (kind == "MoveOnly" ? (flySpellPrices ? 0.17f : 0.15f) : 0.01f) && (int)order["orders"] == 1
                    && commands == legs && legs == shownLegs && (vertical ? commands == 0 : commands > 0 && distance > 2f && path >= distance - 0.01f)
                    && error >= 0f && error < 0.15f
                    && (int)order["rolls"] == (vertical && pilot ? 1 : 0) && ReachedStep(a, target)
                    && (int)order["settlements"] == (combined || vertical ? 1 : 0), order);
                if (!complete) yield break;
            }
            long bytes = film.Save(Path.Combine(evidence.Directory, "clips", "s09-pad.gif"));
            Check("pad film: three native orders captured", film.Failure == null && film.FrameCount > 15 && bytes > 0,
                new JObject { ["frames"] = film.FrameCount, ["bytes"] = bytes });
            if (pilot)
            {
                yield return PadBend(a, turn);
                yield return PadHeldFailure(a, turn);
            }
            // Give this separate landing case room to pay even after a long final step.
            SetRemainingMetres(a, turn, 6f);
            yield return Frames(4);
            float beforeLanding = balance();
            float from = product.OwnedAltitude(a) ?? -1f;
            int ordersBeforeLanding = product.AimOrdersCommitted;
            // The landing's cost in the turn's movement time at the flight's speed: on the spell the ground speed after the
            // landing is the character's own, so the balance in metres at the current speed is no measure of it (run
            // 20261218T225618Z: 2.375 m "left" was 4.75 m at the spell's speed). Waited for until the landing completes.
            float flightSpeed = a.CurrentSpeedMps, secondsBeforeLanding = turn.GetRemainingTime();
            yield return VirtualPad.Press((int)RewiredActionType.Func02);
            for (int i = 0; i < 30 && !LandedState(a); i++) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            float landingSpent = (secondsBeforeLanding - turn.GetRemainingTime()) * flightSpeed;
            float landingPrice = flySpellPrices ? SpellDownPrice(0f, 2.5f, pilot) : 2.5f;
            Check("pad landing: explicit Land returned the flyer to ground without a destination order",
                ReferenceEquals(turn, CurrentTurn) && from > 0f && LandedState(a) && product.AimOrdersCommitted == ordersBeforeLanding
                && !product.AimActive && Math.Abs(from - 2.5f) < 0.002f && Math.Abs(beforeLanding - 6f) < 0.002f
                && Math.Abs(landingSpent - landingPrice) < 0.002f && product.GamepadModeOpen,
                new JObject { ["from"] = from, ["budget"] = beforeLanding, ["after"] = balance(), ["flightSpeed"] = flightSpeed, ["groundSpeed"] = a.CurrentSpeedMps,
                    ["landingSpent"] = landingSpent, ["landingPrice"] = landingPrice, ["message"] = product.PlayerMessage });
            yield return VirtualPad.Press(PadBack);
            yield return Frames(6);
            Check("pad exit: native input returned", !product.GamepadModeOpen && !product.GamepadLayerHeld
                && GamePad.Instance.CurrentInputLayer?.ContextName == "InGameMainInputContext", InputState());
        }
    }
}
