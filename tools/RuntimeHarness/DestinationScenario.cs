using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.TurnBasedMode;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // One frame at the product's input boundary. Ground is supplied only for an injected native movement hit.
        // The product still finds, approves and executes the route and charges the real game turn.
        private sealed class DestinationSample
        {
            public Vector3? Ground;
            public float X = 160f, Y = 150f;
            public bool Ctrl, Shift, Ui, Focused = true, Mouse, Enter, Escape, MouseHeld, EnterHeld, EscapeHeld;
            public int Wheel, Page;
            public bool MouseWasCaptured, ResolveScreenHit;
            public int ClicksSent;
            public TurnController TurnOnClick;
            public bool StepModeOnClick;
            public bool CameraAcceptedWheel, UiAcceptedSubmit;
            public int WheelSamples;
            internal static bool CameraUnclaimed()
            {
                var method = typeof(Kingmaker.View.CameraZoom).GetMethod("UpdateInputFromMouse", BindingFlags.NonPublic | BindingFlags.Instance);
                if (method == null) return false;
                var hooks = Harmony12.HarmonyInstance.Create("howardreith.kingmaker.flight.runtimeharness.scenario");
                if (!hooks.GetPatchedMethods().Contains(method)) return true;
                var info = hooks.GetPatchInfo(method);
                return info != null && !info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Any(p => p.owner == "KingmakerFlight");
            }

            // Read the actual predicates installed on the game camera and UI module while this
            // sample is pending. This witnesses ownership at the hook, not hardware delivery.
            private static bool GameHookAllows(ProductAccess product, string method)
            {
                var bindings = product.Assembly.GetType("KingmakerFlight.Native.DestinationBindings", true);
                return (bool)bindings.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            }
            public void Send(ProductAccess product)
            {
                PageKeys.Steps = Page;
                product.DestinationInject(X, Y, ResolveScreenHit ? Array.Empty<float>() : Ground.HasValue ? new[] { Ground.Value.x, Ground.Value.y, Ground.Value.z } : null,
                    Wheel, Page, Ctrl, Shift, Ui, Focused, Mouse, Mouse || MouseHeld, Enter, Enter || EnterHeld, Escape, Escape || EscapeHeld);
                if (Mouse)
                {
                    ClicksSent++;
                    TurnOnClick = CurrentTurn;
                    StepModeOnClick = TurnOnClick?.EnabledFiveFootStep == true;
                    MouseWasCaptured = product.AimCapturing;
                }
                if (Wheel != 0)
                {
                    WheelSamples++;
                    // Historical builds have a conditional prefix. Current Flight must
                    // leave CameraZoom alone. Neither check measures physical zoom.
                    var bindings = product.Assembly.GetType("KingmakerFlight.Native.DestinationBindings", true);
                    CameraAcceptedWheel = bindings.GetMethod("ZoomPrefix", BindingFlags.NonPublic | BindingFlags.Static) != null
                        ? GameHookAllows(product, "ZoomPrefix") : CameraUnclaimed();
                }
                if (Enter || Escape) UiAcceptedSubmit = GameHookAllows(product, "SubmitPrefix");
                Wheel = Page = 0;
                Mouse = Enter = Escape = false;
            }
        }

        // Substitute only the Unity key-down read in the first reader. Both readers run in
        // the normal host Update, including the synchronous takeoff between them.
        private static class PageKeys
        {
            public static int Steps;
            public static int Reads;

            public static bool KeyDown(KeyCode key)
            {
                if (key != KeyCode.PageUp && key != KeyCode.PageDown) return Input.GetKeyDown(key);
                bool down = Steps == (key == KeyCode.PageUp ? 1 : -1);
                if (down) Reads++;
                return down;
            }

            public static IEnumerable<Harmony12.CodeInstruction> UseSample(IEnumerable<Harmony12.CodeInstruction> instructions)
            {
                var read = typeof(Input).GetMethod("GetKeyDown", new[] { typeof(KeyCode) });
                foreach (var instruction in instructions)
                {
                    if (Equals(instruction.operand, read)) instruction.operand = typeof(PageKeys).GetMethod(nameof(KeyDown));
                    yield return instruction;
                }
            }
        }

        // Keep a copy of the actual completion delegate passed to FindPath. The original
        // request runs normally. A synthetic duplicate answer arrives after B is approved.
        private static class RouteReplay
        {
            public static Delegate Callback;
            public static void Remember(Delegate callback) => Callback = callback;

            public static IEnumerable<Harmony12.CodeInstruction> Observe(IEnumerable<Harmony12.CodeInstruction> instructions)
            {
                foreach (var instruction in instructions)
                {
                    yield return instruction;
                    if (instruction.operand is ConstructorInfo ctor && typeof(Delegate).IsAssignableFrom(ctor.DeclaringType))
                    {
                        yield return new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Dup);
                        yield return new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(RouteReplay).GetMethod(nameof(Remember)));
                    }
                }
            }
        }

        private void ObserveRouteCallbacks()
        {
            var requestRoute = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetMethod("RequestRoute", BindingFlags.Static | BindingFlags.NonPublic);
            harmony.Patch(requestRoute, null, null, new Harmony12.HarmonyMethod(typeof(RouteReplay).GetMethod(nameof(RouteReplay.Observe))));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopRouteReplay", () =>
            {
                harmony.Unpatch(requestRoute, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                RouteReplay.Callback = null;
            }));
        }

        private void StartDestinationInput()
        {
            StartInjector();
            var poll = product.Assembly.GetType("KingmakerFlight.Native.FlightInput", true)
                .GetMethod("Poll", BindingFlags.Static | BindingFlags.NonPublic);
            harmony.Patch(poll, null, null, new Harmony12.HarmonyMethod(typeof(PageKeys).GetMethod(nameof(PageKeys.UseSample))));
            ObserveRouteCallbacks();
            bool previouslyEnabled = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDestinationInput", () =>
            {
                harmony.Unpatch(poll, Harmony12.HarmonyPatchType.Transpiler, harmony.Id);
                AimInjector.Destination = null;
                product.SetDestinationControls(previouslyEnabled);
            }));
            product.SetDestinationControls(true);
        }

        private IEnumerator DestinationExploration(UnitEntityData a)
        {
            StartDestinationInput();
            var sample = new DestinationSample { Ui = true };
            AimInjector.Destination = sample;
            var film = new ClipRecorder(800, 1f);
            ClipRecorder.CloseHoverTooltips();
            yield return Frames(8);
            int handled = product.HandledKeys, commits = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            var key = new JObject { ["grounded"] = LandedState(a), ["ordinaryExploration"] = !Game.Instance.Player.IsInCombat };
            sample.Page = 1;
            yield return Seconds(1f);
            key["firstReaderEdges"] = PageKeys.Reads;
            key["handled"] = product.HandledKeys - handled;
            key["altitude"] = product.OwnedAltitude(a);
            key["explicitAfterRelease"] = product.DestinationExplicit;
            key["targetAfterRelease"] = product.AimTarget;
            bool single = ReachedStep(a, 0.5f) && !product.DestinationExplicit && !product.AimCommitPending;
            yield return film.Record(0.5f);
            sample.Enter = true;
            yield return Seconds(1f);
            key["enterFree"] = sample.UiAcceptedSubmit;
            key["ordersAfterEnter"] = product.AimOrdersCommitted - commits;
            key["rolls"] = product.PilotCheckCounts[0] - rolls;
            sample.Escape = true;
            yield return Frames(4);
            key["escapeFree"] = sample.UiAcceptedSubmit;
            Check("destination takeoff: one ground PageUp, one key command, no extra plan, roll or submit claim",
                (bool)key["grounded"] && (bool)key["ordinaryExploration"] && single && (int)key["firstReaderEdges"] == 1
                && (int)key["handled"] == 1 && (bool)key["enterFree"] && (bool)key["escapeFree"]
                && (int)key["ordersAfterEnter"] == 0 && (int)key["rolls"] == 0 && ReachedStep(a, 0.5f), key);

            // Isolate the next measurement if the unintended Enter actually climbed.
            if (!ReachedStep(a, 0.5f))
            {
                product.TrySetAltitude(a, 0.5f);
                yield return Seconds(1f);
            }
            Vector3 origin = GroundOf(a);
            Vector3 floor = Node(origin + AwayFromCamera(a) * 6f);
            sample.Ui = false;
            sample.Ground = floor;
            sample.X += 20f;
            yield return Seconds(0.8f);
            var move = new JObject { ["level"] = product.AimSequenceName, ["start"] = product.OwnedAltitude(a),
                ["allowed"] = product.AimAllowed, ["height"] = product.AimTarget, ["routeLine"] = product.AimRouteLinePoints };
            yield return film.Record(0.4f);
            commits = product.AimOrdersCommitted;
            int moves = MoveOrderCounter.Count;
            sample.Mouse = true;
            for (int i = 0; i < 70 && product.AimOrdersCommitted == commits; i++) yield return null;
            int frame = Time.frameCount;
            move["confirmation"] = product.AimOrderMarker != null;
            yield return null;
            move["frameDelta"] = Time.frameCount - frame;
            move["nextPreview"] = product.AimDrawnState;
            move["nextLabel"] = product.AimLabel;
            move["nextConfirmation"] = product.AimOrderMarker != null;
            bool quiet = !product.AimActive && !product.AimPreviewDrawn;
            for (int i = 0; i < 4; i++)
            {
                yield return film.Capture();
                quiet &= !product.AimActive && !product.AimPreviewDrawn;
            }
            move["quiet"] = quiet;
            sample.X += 18f;
            sample.Ground = Node(origin + AwayFromCamera(a) * 4f);
            yield return Frames(3);
            move["deliberatePreview"] = product.AimDrawnState;
            move["deliberateLabel"] = product.AimLabel;
            bool busy = product.AimDrawnRefused && (product.AimLabel ?? "").Contains("previous flight order");
            sample.Ui = true;
            sample.Ground = null;
            yield return film.Record(2.5f);
            for (int i = 0; i < 120 && (product.AimOrderMarker != null || a.View.MovementAgent.IsReallyMoving); i++)
                yield return Seconds(0.1f);
            move["markerEnd"] = product.AimLastOrderMarkerEnd;
            move["error"] = (GroundOf(a) - floor).To2D().magnitude;
            move["altitude"] = product.OwnedAltitude(a);
            move["orders"] = product.AimOrdersCommitted - commits;
            move["moves"] = MoveOrderCounter.Count - moves;
            move["frames"] = film.FrameCount;
            move["bytes"] = film.Save(Path.Combine(evidence.Directory, "clips", "s09-exploration.gif"));
            Check("destination exploration: the accepted level order shows only confirmation until deliberate intent",
                (bool)move["allowed"] && (string)move["level"] == "MoveOnly" && (int)move["routeLine"] == 0
                && (bool)move["confirmation"] && (bool)move["nextConfirmation"] && (int)move["frameDelta"] == 1 && quiet && busy
                && (int)move["orders"] == 1 && (int)move["moves"] == 1 && (float)move["error"] < 0.15f
                && ReachedStep(a, 0.5f) && film.FrameCount > 8 && film.Failure == null && (long)move["bytes"] > 0, move);

            sample.Page = 1;
            yield return Frames(5);
            var keys = new JObject { ["freshTarget"] = product.AimTarget, ["sequence"] = product.AimSequenceName };
            bool fresh = product.DestinationExplicit && product.AimAllowed && product.AimSequenceName == "VerticalOnly"
                && Math.Abs((product.AimTarget ?? 0f) - 1.5f) < 0.01f;
            sample.Page = -1;
            yield return Frames(4);
            keys["neutral"] = product.AimDrawnState;
            keys["hint"] = product.AimLabel;
            Check("destination height hint: airborne PageUp previews over the flyer and minimum PageDown names the active controls",
                fresh && product.AimDrawnState == "neutral" && (product.AimLabel ?? "").Contains("Page")
                && product.HandledKeys == handled + 1 && ReachedStep(a, 0.5f), keys);
            sample.Escape = true;
            yield return Frames(4);
            yield return DestinationFallback(a, sample);
            a.Position = new Vector3(origin.x, a.Position.y, origin.z);
            Focus(a);
            yield return Seconds(0.5f);
        }

        private IEnumerator DestinationFallback(UnitEntityData a, DestinationSample sample)
        {
            // Simulate a failed aim installation on this isolated product instance. Keep the
            // saved option on and the installed input bindings in place for both key edges.
            var state = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetField("lifecycle", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var ready = state.GetType().GetProperty("Ready");
            bool original = (bool)ready.GetValue(state, null);
            var detail = new JObject { ["enabledBefore"] = product.DestinationControls };
            int commands = product.HandledKeys;
            try
            {
                ready.SetValue(state, false, null);
                detail["effectiveWithAimUnavailable"] = product.DestinationControls;
                sample.Page = 1;
                yield return Seconds(1f);
                detail["up"] = product.OwnedAltitude(a);
                sample.Page = -1;
                yield return Seconds(1f);
                detail["down"] = product.OwnedAltitude(a);
                detail["commands"] = product.HandledKeys - commands;
            }
            finally { ready.SetValue(state, original, null); }
            detail["enabledAfter"] = product.DestinationControls;
            Check("destination fallback: the original Page keys still work when aim readiness fails",
                original && (bool)detail["enabledBefore"] && !(bool)detail["effectiveWithAimUnavailable"]
                && (int)detail["commands"] == 2 && (float?)detail["up"] == 1.5f && (float?)detail["down"] == 0.5f
                && (bool)detail["enabledAfter"] && !product.DestinationExplicit, detail);
        }

        // The 6 m forward and 1 m up order's price: H + V on the Wings (Sprint 8); on the Fly spell H + 2V with the pilot off and
        // max(H, V) + V with it on (Sprint 13 D round 3).
        private float CombinedPrice(bool pilot) => flySpellPrices ? SpellUpPrice(6f, 1f, pilot) : 7f;

        private IEnumerator FirstWheelEdit(UnitEntityData a, TurnController turn, Vector3 home, Vector3 dir, DestinationSample sample, bool pilot)
        {
            yield return CombatPosition(a, turn, home, GlideStart);
            Vector3 far = Node(home + dir * 6f);
            sample.Ui = false;
            sample.Ground = home;
            sample.X += 20f;
            yield return Frames(6);
            long near = product.DestinationGeneration;
            var edit = new JObject { ["nearHover"] = product.AimDrawnState, ["nearGeneration"] = near };
            sample.Ground = far;
            sample.X += 20f;
            sample.Ctrl = true;
            sample.Wheel = 1;
            yield return Frames(3);
            sample.Ctrl = false;
            yield return Seconds(0.6f);
            edit["nearEditSequence"] = product.AimSequenceName;
            edit["nearEditGeneration"] = product.DestinationGeneration;
            bool nearMoved = near > 0 && near != product.DestinationGeneration && product.AimSequenceName == "Diagonal"
                && product.AimAllowed && SameDestination(product.AimGround, new[] { far.x, far.y, far.z });
            sample.Escape = true;
            yield return Frames(4);

            int committed = product.AimOrdersCommitted, moves = MoveOrderCounter.Count;
            float budget = turn.GetRemainingTime() * a.CurrentSpeedMps;
            Vector3 previous = Node(home + dir * 4f);
            RouteReplay.Callback = null;
            sample.Ground = previous;
            sample.X += 20f;
            yield return Seconds(0.6f);
            var film = new ClipRecorder(800, 1f);
            yield return film.Record(0.7f);
            long old = product.DestinationGeneration;
            Delegate previousAnswer = RouteReplay.Callback;
            edit["hoverGeneration"] = old;
            edit["hoverQuote"] = product.AimCostMetres;
            bool hovered = product.AimAllowed && product.AimSequenceName == "MoveOnly"
                && SameDestination(product.AimGround, new[] { previous.x, previous.y, previous.z });
            sample.Ground = far;
            sample.X += 20f;
            sample.Ctrl = true;
            sample.Wheel = 1;
            yield return Frames(2);
            float[] pinned = product.AimGround;
            long next = product.DestinationGeneration;
            edit["wheelGeneration"] = next;
            edit["detentFrame"] = film.FrameCount;
            yield return film.Record(0.5f);
            edit["releaseFrame"] = film.FrameCount;
            sample.Ctrl = false;
            yield return Seconds(0.8f);
            var discarded = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetField("routeCallbacksDiscarded", BindingFlags.NonPublic | BindingFlags.Static);
            int before = (int)discarded.GetValue(null);
            float? approved = product.AimAllowed ? product.AimCostMetres : null;
            previousAnswer?.DynamicInvoke(new Pathfinding.ForcedPath(new List<Vector3> { a.Position, previous }));
            edit["discardedOldAnswer"] = (int)discarded.GetValue(null) == before + 1;
            yield return Frames(2);
            bool sameQuote = approved.HasValue && approved == product.AimCostMetres;
            edit["sequence"] = product.AimSequenceName;
            edit["quote"] = product.AimCostMetres;
            edit["target"] = product.AimTarget;
            edit["pinned"] = pinned == null ? null : new JArray(pinned);
            edit["far"] = new JArray(far.x, far.y, far.z);
            bool shown = product.DestinationExplicit && product.AimAllowed && SameDestination(pinned, product.AimGround)
                && SameDestination(pinned, new[] { far.x, far.y, far.z }) && next == product.DestinationGeneration;
            yield return film.Record(0.8f);
            edit["enterFrame"] = film.FrameCount;
            edit["approved"] = shown && sameQuote;
            int settledBeforeWheel = product.Settlements;
            sample.Enter = true;
            yield return film.Record(3.6f);
            yield return Seconds(0.8f);
            edit["frames"] = film.FrameCount;
            edit["bytes"] = film.Save(Path.Combine(evidence.Directory, "clips", "s09-moving-wheel.gif"));
            edit["endpointError"] = (GroundOf(a) - far).To2D().magnitude;
            edit["spent"] = budget - turn.GetRemainingTime() * a.CurrentSpeedMps;
            edit["available"] = budget;
            edit["remaining"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
            edit["settled"] = product.Settlements - settledBeforeWheel;
            edit["lastOrder"] = product.AimLastOrder;
            edit["end"] = product.OwnedAltitude(a);
            edit["orders"] = product.AimOrdersCommitted - committed;
            edit["moves"] = MoveOrderCounter.Count - moves;
            // The order's account (walked, charged, residual): on the spell its debit has run over the quote by up to 9 cm
            // (runs 20261218T230212Z, 225618Z) where the Wings settle exactly; the receipt shows where.
            edit["receipt"] = product.LastSettlement;
            Check("destination first wheel: the moving detent replaces the near or 4 m hover with a newly approved 6 m route",
                film.Failure == null && film.FrameCount >= 10 && (long)edit["bytes"] > 0
                && nearMoved && hovered && old > 0 && next > old && shown && (bool)edit["discardedOldAnswer"]
                && sameQuote && (string)edit["sequence"] == "Diagonal"
                && Math.Abs(((float?)edit["hoverQuote"] ?? 0f) - 4f) < 0.05f && Math.Abs(((float?)edit["quote"] ?? 0f) - CombinedPrice(pilot)) < 0.05f
                && Math.Abs((float)edit["spent"] - CombinedPrice(pilot)) < 0.05f && (int)edit["orders"] == 1 && (int)edit["moves"] == 1
                && (float)edit["endpointError"] < 0.15f && ReachedStep(a, 1.5f), edit);
        }

        private IEnumerator DestinationCases(UnitEntityData a, UnitEntityData b, UnitEntityData enemy, TurnController turn, Vector3 home, Vector3 dir, bool pilot, JObject record)
        {
            var sample = new DestinationSample();
            AimInjector.Destination = sample;
            record["destinationControls"] = product.DestinationControls;
            record["inputTier"] = "product input injection; native movement and real turn debits; physical input unobserved";
            PadMoves.Watch(a, harmony);
            int actorMoves = PadMoves.Count;
            int injected = product.AimInjectedFrames, game = product.AimGameFrames;
            var film = new ClipRecorder(800, 1f);
            ClipRecorder.CloseHoverTooltips();
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            Vector3 floor = Node(home + dir * 4f);
            sample.Ground = floor;
            sample.X += 20f; // the user aims after the new turn and fixture positioning
            yield return Seconds(1f);
            float start = product.OwnedAltitude(a) ?? -1f;
            Func<float> available = () => turn.GetRemainingTime() * a.CurrentSpeedMps;
            float budget = available();
            float movementTime = turn.TimeMoved;
            int committed = product.AimOrdersCommitted, moves = MoveOrderCounter.Count, rolls = product.PilotCheckCounts[0];
            var level = new JObject { ["quote"] = product.AimCostMetres, ["shown"] = product.AimAllowed, ["sequence"] = product.AimSequenceName };
            bool levelForecast = Forecast(level, budget, product.AimCostMetres ?? -1f, false);
            sample.Enter = true; // automatic feedback must not take a keyboard confirm
            yield return Frames(4);
            bool hoverIgnoredEnter = product.AimOrdersCommitted == committed && !product.DestinationExplicit && sample.UiAcceptedSubmit;
            level["nativeSubmitAllowedOnHover"] = sample.UiAcceptedSubmit;
            yield return film.Record(0.45f);
            sample.Mouse = sample.MouseHeld = true;
            yield return Frames(2);
            sample.MouseHeld = false;
            yield return Frames(2);
            sample.Mouse = true;
            yield return Frames(2);
            level["doubleClick"] = true;
            sample.Shift = true;
            yield return Frames(2);
            sample.Shift = false;
            yield return film.Record(2.4f);
            yield return Seconds(1f);
            level["end"] = product.OwnedAltitude(a);
            level["lastOrder"] = product.AimLastOrder;
            level["available"] = budget;
            level["spent"] = budget - available();
            level["nativeWalkDebit"] = (turn.TimeMoved - movementTime) * a.CurrentSpeedMps;
            level["travel"] = (GroundOf(a) - home).To2D().magnitude;
            level["remaining"] = available();
            level["committed"] = product.AimOrdersCommitted - committed;
            level["moves"] = MoveOrderCounter.Count - moves;
            Check("destination level: one displayed ground move at the current height, hover Enter ignored by Flight",
                levelForecast && PadMoves.Count - actorMoves == 1 && product.DestinationControls && hoverIgnoredEnter && (bool)level["shown"] && (string)level["sequence"] == "MoveOnly"
                && Math.Abs(((float?)level["quote"] ?? -1f) - 4f) < 0.05f && Math.Abs((float)level["travel"] - 4f) < 0.15f
                && Math.Abs((float)level["spent"] - (float)level["nativeWalkDebit"]) < 0.002f && Math.Abs((float)level["spent"] - 4f) < 0.15f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start) < 0.001f
                && (int)level["moves"] == 1 && (int)level["committed"] == 1 && product.PilotCheckCounts[0] == rolls, level);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            start = product.OwnedAltitude(a) ?? -1f;
            budget = available();
            committed = product.AimOrdersCommitted; moves = MoveOrderCounter.Count; rolls = product.PilotCheckCounts[0];
            sample.Ui = true; sample.Ground = null; sample.Page = 1;
            actorMoves = PadMoves.Count;
            yield return Frames(5);
            bool cancelledVertical = product.DestinationExplicit && product.AimAllowed;
            sample.Escape = true;
            yield return Frames(5);
            cancelledVertical &= !product.AimActive && !sample.UiAcceptedSubmit && committed == product.AimOrdersCommitted
                && Math.Abs(budget - available()) < 0.002f && product.PilotCheckCounts[0] == rolls;
            sample.Page = 1;
            yield return Frames(5);
            var vertical = new JObject { ["sequence"] = product.AimSequenceName, ["target"] = product.AimTarget, ["quote"] = product.AimCostMetres,
                ["available"] = budget, ["previewSpend"] = budget - available(), ["previewRolls"] = product.PilotCheckCounts[0] - rolls };
            vertical["cancelledFirst"] = cancelledVertical;
            bool shown = cancelledVertical && Forecast(vertical, budget, product.AimCostMetres ?? -1f, true)
                && product.AimAllowed && product.DestinationExplicit && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start) < 0.001f;
            yield return film.Record(0.5f);
            sample.Enter = sample.EnterHeld = true;
            yield return Frames(5);
            sample.EnterHeld = false;
            yield return film.Record(0.8f);
            shown &= PadMoves.Count == actorMoves;
            vertical["approved"] = shown;
            vertical["end"] = product.OwnedAltitude(a);
            vertical["flightOwnedSubmit"] = !sample.UiAcceptedSubmit;
            vertical["spent"] = budget - available(); vertical["remaining"] = available();
            vertical["rolled"] = product.PilotCheckCounts[0] - rolls;
            vertical["moves"] = MoveOrderCounter.Count - moves; vertical["committed"] = product.AimOrdersCommitted - committed;
            // 1 m straight up: the Wings 1 (pilot off) or 2 (on); the Fly spell 2 either way.
            float verticalPrice = flySpellPrices ? SpellUpPrice(0f, 1f, pilot) : pilot ? 2f : 1f;
            Check("destination vertical: PageUp over the toolbar, then Enter, used only the displayed vertical approval",
                shown && !sample.UiAcceptedSubmit && (string)vertical["sequence"] == "VerticalOnly" && Math.Abs(((float?)vertical["quote"] ?? -1f) - verticalPrice) < 0.01f
                && Math.Abs((float)vertical["previewSpend"]) < 0.001f && (int)vertical["previewRolls"] == 0
                && (int)vertical["committed"] == 1 && (int)vertical["moves"] == 0 && (int)vertical["rolled"] == (pilot ? 1 : 0)
                && Math.Abs((float)vertical["spent"] - verticalPrice) < 0.002f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - start - 1f) < 0.001f, vertical);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            yield return FirstWheelEdit(a, turn, home, dir, sample, pilot);
            yield return CombatPosition(a, turn, home, GlideStart);
            sample.Ui = false; sample.Ground = floor; sample.X += 20f;
            yield return Seconds(0.6f);
            budget = available(); rolls = product.PilotCheckCounts[0]; committed = product.AimOrdersCommitted;
            sample.Wheel = 1;
            yield return Frames(3);
            bool plainWheelPassed = sample.CameraAcceptedWheel && !product.DestinationExplicit;
            yield return film.Record(0.4f);
            sample.Ctrl = true; sample.Wheel = 1;
            yield return Frames(4);
            bool heightWheelOwned = !sample.CameraAcceptedWheel && product.DestinationExplicit;
            float[] pinned = product.AimGround;
            yield return film.Record(0.45f);
            sample.Ctrl = false;
            sample.ResolveScreenHit = true;
            var camera = Game.GetCamera();
            Vector3 screenBeforePan = camera.WorldToScreenPoint(a.Position);
            Game.Instance.UI.GetCameraRig().ScrollToImmediately(home + dir * 2f);
            yield return Frames(6);
            float panPixels = (camera.WorldToScreenPoint(a.Position) - screenBeforePan).magnitude;
            bool pinnedDuringPan = panPixels > 2f && SameDestination(pinned, product.AimGround);
            Focus(a); yield return Frames(4);
            sample.ResolveScreenHit = false;
            sample.X += 2f; sample.Ground = Node(home + dir * 6f);
            yield return Frames(5);
            bool stable = pinnedDuringPan && SameDestination(pinned, product.AimGround);
            yield return film.Record(0.45f);
            sample.Ui = true; sample.X += 100f; sample.Ground = null; yield return Frames(3);
            sample.Ui = false; sample.X += 40f; sample.Ground = Node(home + dir * 6f); yield return Frames(3);
            stable &= SameDestination(pinned, product.AimGround);
            sample.Ctrl = true;
            yield return Frames(3);
            sample.Ctrl = false;
            stable &= SameDestination(pinned, product.AimGround);
            sample.X += 12f; yield return Seconds(0.8f);
            var combined = new JObject { ["target"] = product.AimTarget, ["quote"] = product.AimCostMetres, ["sequence"] = product.AimSequenceName,
                ["latchedAcrossInjectedGroundChangeJitterAndUi"] = stable, ["available"] = budget, ["previewSpend"] = budget - available() };
            combined["actualCameraPanPixels"] = panPixels;
            combined["columnRetainedDuringCameraPan"] = pinnedDuringPan;
            combined["nativeZoomAllowedPlainWheel"] = plainWheelPassed;
            combined["nativeZoomBlockedCtrlWheel"] = heightWheelOwned;
            actorMoves = PadMoves.Count;
            bool display = Forecast(combined, budget, product.AimCostMetres ?? -1f, false)
                && product.AimAllowed && product.DestinationExplicit && !SameDestination(pinned, product.AimGround);
            yield return film.Record(0.5f);
            int settlements = product.Settlements; moves = MoveOrderCounter.Count;
            sample.Mouse = sample.MouseHeld = true; yield return Frames(5); sample.MouseHeld = false;
            yield return film.Record(3.6f); yield return Seconds(0.8f);
            combined["approved"] = display;
            combined["end"] = product.OwnedAltitude(a);
            combined["lastOrder"] = product.AimLastOrder;
            combined["endpointError"] = (GroundOf(a) - sample.Ground.Value).To2D().magnitude;
            combined["spent"] = budget - available(); combined["remaining"] = available();
            combined["committed"] = product.AimOrdersCommitted - committed; combined["moves"] = MoveOrderCounter.Count - moves;
            combined["settled"] = product.Settlements - settlements; combined["receipt"] = product.LastSettlement;
            Check("destination combined: the latched column survived release, jitter and UI, retargeted at height and flew once",
                PadMoves.Count - actorMoves == 1 && stable && display && plainWheelPassed && heightWheelOwned && (string)combined["sequence"] == "Diagonal" && Math.Abs(((float?)combined["quote"] ?? -1f) - CombinedPrice(pilot)) < 0.06f
                && Math.Abs((float)combined["previewSpend"]) < 0.001f && Math.Abs((float)combined["spent"] - CombinedPrice(pilot)) < 0.05f
                && (int)combined["committed"] == 1 && (int)combined["moves"] == 1 && (int)combined["settled"] == 1 && product.PilotCheckCounts[0] == rolls
                && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < 0.01f && (GroundOf(a) - sample.Ground.Value).To2D().magnitude < 0.15f, combined);
            string file = Path.Combine(evidence.Directory, "clips", "s09-destination-controls.gif");
            var clip = new JObject { ["frames"] = film.FrameCount, ["bytes"] = film.Save(file), ["failure"] = film.Failure };
            Check("destination film: rendered level, toolbar vertical, retained height preview and combined flight", film.FrameCount >= 10 && (long)clip["bytes"] > 0 && film.Failure == null, clip);

            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            sample.Ground = null; sample.Ui = true;
            sample.Page = 1; yield return Frames(6);
            committed = product.AimOrdersCommitted; rolls = product.PilotCheckCounts[0]; moves = MoveOrderCounter.Count;
            bool before = product.DestinationExplicit && product.AimAllowed;
            SetRemainingMetres(a, turn, 0.1f); sample.Enter = true; yield return Frames(5);
            bool refused = !product.AimAllowed && product.AimOrdersCommitted == committed && Math.Abs(available() - 0.1f) < 0.002f;
            SetRemainingMetres(a, turn, 12f); yield return Frames(6);
            bool recovered = product.AimAllowed && product.DestinationExplicit;
            sample.Escape = sample.EscapeHeld = true; yield return Frames(4); sample.EscapeHeld = false; yield return Frames(3);
            bool canceled = !product.AimActive && product.AimOrdersCommitted == committed && Math.Abs(available() - 12f) < 0.002f;
            sample.Page = 1; yield return Frames(4);
            bool newPlan = product.DestinationExplicit;
            sample.Focused = false; sample.EnterHeld = true; yield return Frames(3);
            sample.Focused = true; yield return Frames(3); sample.EnterHeld = false; yield return Frames(3);
            var ownership = new JObject { ["allowedBeforeChange"] = before, ["refusedAtClick"] = refused, ["recovered"] = recovered, ["canceled"] = canceled,
                ["newPlan"] = newPlan, ["focusLossClearedPlan"] = !product.AimActive, ["commits"] = product.AimOrdersCommitted - committed,
                ["rolls"] = product.PilotCheckCounts[0] - rolls, ["moves"] = MoveOrderCounter.Count - moves, ["remaining"] = available() };
            Check("destination ownership: changed approval refused, recovered preview canceled, interrupted input never committed",
                before && refused && recovered && canceled && newPlan && !product.AimActive && (int)ownership["commits"] == 0 && (int)ownership["moves"] == 0
                && (int)ownership["rolls"] == 0 && Math.Abs(available() - 12f) < 0.002f, ownership);
            sample.Ui = false; sample.Ground = floor; sample.X += 20f;
            yield return Frames(4);
            int clicks = sample.ClicksSent;
            sample.Shift = true; sample.Mouse = true; yield return Frames(3);
            bool stepPassed = !sample.MouseWasCaptured;
            sample.Shift = false; sample.Ui = true; sample.Mouse = true; yield return Frames(3);
            bool uiPassed = !sample.MouseWasCaptured;
            sample.Ui = false; sample.Ground = null; sample.Mouse = true; yield return Frames(3);
            bool otherPassed = !sample.MouseWasCaptured;
            Check("destination other input: Flight left Shift, UI and non-movement hits unclaimed",
                stepPassed && uiPassed && otherPassed && sample.ClicksSent - clicks == 3 && product.AimOrdersCommitted == committed,
                new JObject { ["shiftPassed"] = stepPassed, ["uiPassed"] = uiPassed, ["otherHitPassed"] = otherPassed });
            bool delayInstalled = InstallRouteAnswerDelay();
            yield return DelayedRefusal(a, turn, sample, floor);
            var cancellations = new JArray();
            foreach (string transition in new[] { "Escape", "selection", "inventory", "ability targeting" })
            {
                var receipt = new JObject { ["transition"] = transition };
                cancellations.Add(receipt);
                Select(a);
                sample.Ui = false; sample.Ground = floor; sample.X += 25f;
                yield return Seconds(0.8f);
                long generation = product.DestinationGeneration;
                bool allowed = product.AimAllowed;
                int ordersBefore = product.AimOrdersCommitted, movesBefore = MoveOrderCounter.Count;
                int answers = RouteAnswer.Calls;
                RouteAnswer.Withheld = true;
                sample.Mouse = true;
                for (int i = 0; i < 30 && !(product.AimCommitPending && RouteAnswer.Calls > answers); i++) yield return null;
                bool waiting = product.AimCommitPending && product.DestinationGeneration == generation && RouteAnswer.Calls > answers;
                if (transition == "Escape") sample.Escape = true;
                else if (transition == "selection") Select(b);
                else if (transition == "inventory") yield return OpenInventory(receipt, "opened");
                else Game.Instance.ClickEventsController.SetPointerMode(PointerMode.Ability);
                yield return Frames(5);
                receipt["cleared"] = !product.AimCommitPending && product.DestinationGeneration != generation;
                RouteAnswer.Withheld = false;
                if (transition == "selection") Select(a);
                if (transition == "inventory") yield return CloseInventory(receipt, "closed");
                if (transition == "ability targeting") Game.Instance.ClickEventsController.ClearPointerMode();
                yield return Frames(10);
                receipt["wasAllowed"] = allowed; receipt["observedDelayedRequest"] = waiting;
                receipt["generation"] = generation; receipt["afterGeneration"] = product.DestinationGeneration;
                receipt["commits"] = product.AimOrdersCommitted - ordersBefore; receipt["moves"] = MoveOrderCounter.Count - movesBefore;
                receipt["passed"] = delayInstalled && generation > 0 && waiting && allowed && (bool)receipt["cleared"]
                    && product.DestinationGeneration != generation && (int)receipt["commits"] == 0 && (int)receipt["moves"] == 0
                    && (transition != "inventory" || (string)receipt["openedMode"] == "FullScreenUi");
            }
            Check("destination delayed routes: Escape, selection, inventory and ability targeting retired each waiting generation",
                cancellations.Count == 4 && System.Linq.Enumerable.All(cancellations, row => (bool)row["passed"]), cancellations);
            yield return NativeDestinationHandover(a, enemy, home, dir, pilot, sample, record);
            record["injectedReads"] = product.AimInjectedFrames - injected; record["gameReads"] = product.AimGameFrames - game;
            Check("destination input tier: delivered at the product input boundary on each frame", (int)record["injectedReads"] > 50 && (int)record["gameReads"] == 0, record);
        }

        // Screen samples use the actual game raycast. The ground step and enemy click handlers
        // are dispatched explicitly because product-level input injection does not drive Unity's mouse.
        private IEnumerator NativeDestinationHandover(UnitEntityData a, UnitEntityData enemy, Vector3 home, Vector3 dir, bool pilot,
            DestinationSample sample, JObject record)
        {
            TurnController turn = null;
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            // Previous cases have moved on this turn. Start the step on a genuinely fresh
            // turn, then use the same public movement modifier the game binds to Shift.
            TurnController previousTurn = turn;
            yield return EndTurn(previousTurn);
            turn = null;
            yield return FlyerTurn(a, previousTurn, t => turn = t);
            if (turn == null || !ReferenceEquals(turn, CurrentTurn))
            {
                Check("destination native handover: a fresh flyer turn was observed", false, record);
                yield break;
            }
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            int committed = product.AimOrdersCommitted;
            var detail = new JObject();
            record["nativeHandover"] = detail;
            Vector3 stepOrigin = GroundOf(a);
            Vector3 stepPoint = stepOrigin, screen = Vector3.zero;
            bool floorFound = false;
            foreach (Vector3 direction in Directions(dir))
            {
                Vector3 candidate = Node(stepOrigin + direction * 1.4f);
                Vector3 projected = Game.GetCamera().WorldToScreenPoint(candidate);
                Game.Instance.ClickEventsController.SelectClickObject(projected, out var surface, out var hitPoint, out var hitHandler);
                float distance = (hitPoint - stepOrigin).To2D().magnitude;
                if (!(hitHandler is ClickGroundHandler) || distance < 0.8f || distance > TurnController.MetersOfFiveFootStep) continue;
                floorFound = true;
                stepPoint = hitPoint;
                screen = projected;
                break;
            }
            detail["floorFound"] = floorFound;
            detail["requestedStepMetres"] = (stepPoint - stepOrigin).To2D().magnitude;
            detail["engineStepLimitMetres"] = TurnController.MetersOfFiveFootStep;
            sample.ResolveScreenHit = true;
            sample.Ui = false;
            sample.X = screen.x; sample.Y = screen.y;
            bool previousModifier = turn.ModifyMovementLimitValue;
            detail["stepAvailableAtStart"] = turn.HasFiveFootStep();
            float stepBefore = turn.MetersMovedByFiveFootStep;
            bool stepMode = false, stepPassed = false;
            float travel = 0f;
            try
            {
                turn.ModifyMovementLimit(true);
                stepMode = turn.EnabledFiveFootStep;
                yield return Frames(4);
                Game.Instance.ClickEventsController.SelectClickObject(screen, out var target, out var at, out var handler);
                detail["stepHandler"] = handler?.GetType().Name;
                sample.Mouse = true;
                yield return Frames(3);
                detail["sameTurnOnClick"] = ReferenceEquals(turn, sample.TurnOnClick);
                detail["stepModeOnClick"] = sample.StepModeOnClick;
                stepPassed = floorFound && stepMode && sample.StepModeOnClick && ReferenceEquals(turn, sample.TurnOnClick)
                    && handler is ClickGroundHandler && !sample.MouseWasCaptured;
                Vector3 from = a.Position;
                // Kingmaker's turn-based ground handler consumes its cached cursor path. Prime that
                // native prediction from our sampled floor point in the same call as the native click.
                // The desktop hardware pointer has not moved to the injected screen coordinate.
                if (stepPassed)
                {
                    turn.ActionsStates.ApproachRadius = 0f;
                    turn.ActionsStates.ApproachPoint = stepPoint;
                    PathVisualizer.Instance.CalculatePathForCommand(turn.ActionsStates, true, true);
                    var predicted = PathVisualizer.Instance.CurrentPathForUnit(a.View);
                    bool hasPath = predicted?.vectorPath != null && predicted.vectorPath.Count > 0;
                    float error = hasPath ? (predicted.vectorPath.Last() - stepPoint).To2D().magnitude : -1f;
                    detail["nativePredictionError"] = error;
                    stepPassed = hasPath && error >= 0f && error < 0.15f && handler.OnClick(target, at, 0, false, false);
                }
                yield return Seconds(2f);
                travel = (a.Position - from).To2D().magnitude;
                detail["metresFromStepPoint"] = (a.Position - stepPoint).To2D().magnitude;
            }
            finally { turn.ModifyMovementLimit(previousModifier); }
            detail["nativeStepMode"] = stepMode;
            detail["stepPassed"] = stepPassed;
            detail["stepTravel"] = travel;
            float stepMetres = turn.MetersMovedByFiveFootStep - stepBefore;
            detail["nativeStepMetres"] = stepMetres;
            bool restricted = true;
            if (pilot)
            {
                sample.ResolveScreenHit = false;
                sample.Ui = true; sample.Ground = null; sample.Page = 1;
                yield return Frames(5);
                float beforeEnter = turn.GetRemainingTime();
                detail["afterStepLabel"] = product.AimLabel;
                restricted = product.DestinationExplicit && !product.AimAllowed && (product.AimLabel ?? "").Contains("five-foot step");
                sample.Enter = true; yield return Frames(4);
                restricted &= Math.Abs(turn.GetRemainingTime() - beforeEnter) < 0.001f && product.AimOrdersCommitted == committed;
                sample.Escape = true; yield return Frames(3);
                sample.Ui = false; sample.ResolveScreenHit = true;
            }
            // An edited horizontal order can also be confirmed with Enter.
            // Even with pilot pricing off, the completed native step owns this turn.
            sample.Ui = false; sample.ResolveScreenHit = false;
            sample.X += 36f;
            sample.Ground = Node(GroundOf(a) + dir * 3f);
            sample.Ctrl = true; sample.Wheel = 1;
            yield return Frames(5);
            sample.Ctrl = false;
            yield return Frames(4);
            float left = turn.GetRemainingTime();
            int rolled = product.PilotCheckCounts[0];
            float? atStep = product.OwnedAltitude(a);
            Vector3 afterStep = a.Position;
            detail["editedAfterStep"] = product.AimLabel;
            detail["editedDistance"] = PadDistance(a, product.AimGround);
            bool blocked = product.DestinationExplicit && !product.AimAllowed && (float)detail["editedDistance"] > 1f
                && (product.AimLabel ?? "").Contains("after a five-foot step");
            sample.Enter = true;
            yield return Frames(6);
            restricted &= blocked && ReferenceEquals(CurrentTurn, turn) && product.AimOrdersCommitted == committed
                && Math.Abs(turn.GetRemainingTime() - left) < 0.001f && product.PilotCheckCounts[0] == rolled
                && product.OwnedAltitude(a) == atStep && (a.Position - afterStep).To2D().magnitude < 0.01f;
            sample.Escape = true; yield return Frames(4);
            sample.Ground = null; sample.ResolveScreenHit = true;
            detail["afterStepRestrictionHeld"] = restricted;
            previousTurn = turn;
            yield return EndTurn(previousTurn);
            yield return FlyerTurn(a, previousTurn, t => turn = t);
            Select(a); Focus(enemy);
            yield return Seconds(1f);
            // Find the enemy's own collider using the game's normal click priority.
            IClickEventHandler chosen = null;
            GameObject hit = null;
            Vector3 atEnemy = Vector3.zero;
            foreach (float up in new[] { 0.6f, 1f, 0.3f, 1.4f })
            {
                screen = Game.GetCamera().WorldToScreenPoint(enemy.View.transform.position + Vector3.up * up);
                Game.Instance.ClickEventsController.SelectClickObject(screen, out hit, out atEnemy, out chosen);
                if (chosen is ClickUnitHandler && hit != null && hit.GetComponent<Kingmaker.View.UnitEntityView>()?.EntityData == enemy) break;
                chosen = null;
            }
            sample.X = screen.x; sample.Y = screen.y;
            sample.Page = 1; yield return Frames(4);
            bool explicitAtAttack = product.DestinationExplicit;
            sample.Mouse = true; yield return Frames(2);
            bool passed = !sample.MouseWasCaptured && !product.DestinationExplicit;
            bool handled = passed && chosen != null && chosen.OnClick(hit, atEnemy, 0, false, false);
            bool hasAttack = a.Commands.Raw.Any(cmd => cmd is UnitAttack || (cmd != null && cmd.GetType().Name == "UnitUseAbility"));
            detail["enemyHandler"] = chosen?.GetType().Name;
            detail["explicitAtAttack"] = explicitAtAttack;
            detail["attackPassed"] = passed;
            detail["nativeHandled"] = handled;
            detail["attackCommand"] = hasAttack;
            detail["flightCommits"] = product.AimOrdersCommitted - committed;
            Check("destination native handover: native five-foot movement and the world enemy click retained game ownership",
                (bool)detail["stepAvailableAtStart"] && stepPassed && travel > 0.5f
                && travel <= TurnController.MetersOfFiveFootStep + 0.02f && Math.Abs(travel - stepMetres) < 0.15f
                && (float)detail["metresFromStepPoint"] <= 0.35f && restricted && explicitAtAttack && passed && handled && hasAttack
                && product.AimOrdersCommitted == committed, detail);
            sample.ResolveScreenHit = false;
        }

        private static bool SameDestination(float[] first, float[] second) =>
            first != null && second != null && first.Length == 3 && second.Length == 3 &&
            Math.Abs(first[0] - second[0]) < 0.01f && Math.Abs(first[2] - second[2]) < 0.01f;
    }
}
