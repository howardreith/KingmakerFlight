using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-3 native checks added for the owner review (findings 2 to 5 and the movement evidence), part of "s05-aim".
    /// Same input tier as the rest of the scenario: injected gesture reads, no physical mouse. The game's own Stop is
    /// SelectionManager.Stop; the interface transition is the game's own inventory window (the service window event the
    /// inventory hotkey raises), which puts the game in its full-screen interface mode.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static Vector3 Node(Vector3 point) => ObstacleAnalyzer.GetNearestNode(point).clampedPosition;

        /// <summary>The flyer's ground point: its position less its owned height.</summary>
        private Vector3 GroundOf(UnitEntityData unit)
        {
            Vector3 ground = unit.Position;
            ground.y -= product.OwnedAltitude(unit) ?? 0f;
            return Node(ground);
        }

        /// <summary>The click while Ctrl is held: returns as soon as the order is committed or refused (Ctrl still held).</summary>
        private IEnumerator ClickAim(JObject into, string label)
        {
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused;
            AimInjector.ConfirmOnce = true;
            int frames = 0;
            bool pendingSeen = false;
            for (; frames < 90 && product.AimOrdersCommitted == committed && product.AimOrdersRefused == refused; frames++)
            {
                yield return null;
                pendingSeen |= product.AimCommitPending;
            }

            into[label] = new JObject
            {
                ["committed"] = product.AimOrdersCommitted - committed, ["refused"] = product.AimOrdersRefused - refused, ["frames"] = frames,
                ["routeSearchPendingSeen"] = pendingSeen, ["lastOrder"] = product.AimLastOrder,
            };
        }

        /// <summary>A height-only order above the flyer's own point (test positioning between cases).</summary>
        private IEnumerator HeightOnly(UnitEntityData unit, float pixels)
        {
            var scratch = new JObject();
            yield return AimTo(unit, unit.Position, pixels, scratch);
            yield return CommitAim(unit, unit.Position, pixels, scratch);
            yield return Seconds(2f);
        }

        // ------------------------------------------------------------------------------------------------ finding 2

        /// <summary>
        /// Whose order it is (Sprint 08: on the continuous flight): the game's Stop halfway, a newer order during the flight,
        /// Stop inside the arrival tolerance and a height key during the flight. Each must end the order, or its height
        /// following, where it is.
        /// </summary>
        private IEnumerator AimOwnership(UnitEntityData a, Vector3 forward, JObject record)
        {
            var own = new JObject();
            record["ownership"] = own;
            Select(a);
            yield return Seconds(0.5f);

            // Sprint 08 (revised expectations): out of combat a combined order is one continuous flight, so there is no delay
            // before a move after a climb any more. The same ownership is checked on the flight itself: the game's Stop
            // halfway, a newer order during it, Stop inside the arrival tolerance, and a height key during it.

            // (a) Stop halfway through a combined climb: the height reached stands, and nothing more of the order follows.
            var stop = new JObject();
            own["stopHalfway"] = stop;
            Vector3 start = a.Position;
            Vector3 target = Node(a.Position + forward * 4f);
            int superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, 53f, stop);
            int orders = MoveOrderCounter.Count;
            yield return ClickAim(stop, "click");
            float routeLength = (target - start).To2D().magnitude;
            for (float w = 0f; w < 8f && (a.Position - start).To2D().magnitude < routeLength * 0.5f; w += 0.02f) yield return Seconds(0.02f);
            stop["movedAtStop"] = (a.Position - start).To2D().magnitude;
            Game.Instance.UI.SelectionManager.Stop();
            yield return ReleaseAim();
            yield return Frames(2);
            float heightAtStop = product.OwnedAltitude(a) ?? 0f;
            stop["heightAtStop"] = heightAtStop;
            // Beyond every completion delay the old legs had (0.6 s before a move, the arrival's waits).
            yield return Seconds(3f);
            stop["heightAfter"] = product.OwnedAltitude(a);
            stop["moveOrders"] = MoveOrderCounter.Count - orders;
            stop["moved"] = (a.Position - start).To2D().magnitude;
            stop["lastOrder"] = product.AimLastOrder;
            stop["superseded"] = product.AimOrdersSuperseded - superseded;
            stop["supersededBy"] = product.AimLastSuperseded;
            stop["legPendingAfter"] = product.AimDescentPending;
            Check("aim ownership: the game's Stop pressed halfway through a combined climb ended the order at the height reached: no later height change and no further move",
                (string)stop["preview"]["sequence"] == "Diagonal" && (int)stop["click"]["committed"] == 1 && heightAtStop > 3.5f && heightAtStop < 4.6f
                && Math.Abs(((float?)stop["heightAfter"] ?? 0f) - heightAtStop) < 0.01f && (int)stop["moveOrders"] <= 1 && (float)stop["moved"] < routeLength - 0.5f
                && ((string)stop["lastOrder"] ?? "").Contains("stopped") && ((string)stop["lastOrder"] ?? "").Contains("height reached stands")
                && (int)stop["superseded"] == 1 && !(bool)stop["legPendingAfter"], stop);
            stop["back"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1.5f);

            // (b) A newer order during a combined climb: it replaces the order, whose height stops following at once.
            var newer = new JObject();
            own["newerOrderDuringFlight"] = newer;
            start = a.Position;
            target = Node(a.Position + forward * 4f);
            Vector3 elsewhere = Node(a.Position - forward * 2.5f);
            superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, 53f, newer);
            int movesBefore = MoveOrderCounter.Moves.Count;
            yield return ClickAim(newer, "click");
            for (float w = 0f; w < 5f && (a.Position - start).To2D().magnitude < 0.8f; w += 0.02f) yield return Seconds(0.02f);
            newer["legPendingAtOrder"] = product.AimDescentPending;
            float heightAtNewer = product.OwnedAltitude(a) ?? 0f;
            newer["heightAtNewerOrder"] = heightAtNewer;
            var walk = new UnitMoveTo(elsewhere, 0.3f);
            a.Commands.Run(walk);
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && !walk.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(2f);
            newer["flightMovesToItsTarget"] = MoveOrderCounter.Moves.Skip(movesBefore).Count(m => m.Key == a.UniqueId && (m.Value - target).To2D().magnitude < 0.5f);
            newer["walkResult"] = walk.Result.ToString();
            newer["fromNewerDestination"] = (a.Position - elsewhere).To2D().magnitude;
            newer["heightAfter"] = product.OwnedAltitude(a);
            newer["lastOrder"] = product.AimLastOrder;
            newer["superseded"] = product.AimOrdersSuperseded - superseded;
            newer["supersededBy"] = product.AimLastSuperseded;
            Check("aim ownership: a newer order given during a combined climb replaced it: its height stopped following, Flight ordered nothing more and A followed the newer order",
                (int)newer["click"]["committed"] == 1 && (bool)newer["legPendingAtOrder"] && (int)newer["flightMovesToItsTarget"] <= 1
                && (float)newer["fromNewerDestination"] < 0.6f && heightAtNewer > 3.01f && heightAtNewer < 4.99f
                && Math.Abs(((float?)newer["heightAfter"] ?? 0f) - heightAtNewer) < 0.05f
                && ((string)newer["lastOrder"] ?? "").Contains("replaced by a newer order") && (int)newer["superseded"] == 1, newer);
            newer["back"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1.5f);

            // (c) Stop inside the arrival tolerance of a combined descent: no snap to the target after the Stop.
            var near = new JObject();
            own["stopWithinArrivalTolerance"] = near;
            near["up"] = product.TrySetAltitude(a, 5f) ?? "ok";
            yield return Seconds(1.5f);
            target = Node(a.Position + forward * 3f);
            superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, -53f, near);
            yield return ClickAim(near, "click");
            yield return ReleaseAim();
            bool stopped = false;
            for (int frame = 0; frame < 1200 && !stopped; frame++)
            {
                float off = (a.Position - target).To2D().magnitude;
                if (off <= 0.15f)
                {
                    near["offAtStop"] = off;
                    near["legPendingAtStop"] = product.AimDescentPending;
                    near["movingAtStop"] = a.View.MovementAgent.IsReallyMoving;
                    near["legStateAtStop"] = product.AimLegState;
                    near["heightBeforeStop"] = product.OwnedAltitude(a);
                    Game.Instance.UI.SelectionManager.Stop();
                    stopped = true;
                }
                else
                {
                    yield return null;
                }
            }

            yield return Frames(2);
            float heightAtNearStop = product.OwnedAltitude(a) ?? 0f;
            near["heightAtStop"] = heightAtNearStop;
            yield return Seconds(2.5f);
            near["stopped"] = stopped;
            near["heightAfter"] = product.OwnedAltitude(a);
            near["fromTargetAfter"] = (a.Position - target).To2D().magnitude;
            near["lastOrder"] = product.AimLastOrder;
            near["superseded"] = product.AimOrdersSuperseded - superseded;
            near["supersededBy"] = product.AimLastSuperseded;
            Check("aim ownership: the game's Stop pressed inside the arrival tolerance of a combined descent ended the order at the height reached: no snap to the target afterwards",
                (string)near["preview"]["sequence"] == "Diagonal" && stopped && ((float?)near["offAtStop"] ?? 1f) <= 0.15f && ((bool?)near["legPendingAtStop"] ?? false)
                && heightAtNearStop < 4.9f && Math.Abs(((float?)near["heightAfter"] ?? 0f) - heightAtNearStop) < 0.01f
                && Math.Abs(heightAtNearStop - ((float?)near["heightBeforeStop"] ?? -9f)) < 0.03f
                && ((string)near["lastOrder"] ?? "").Contains("stopped") && (int)near["superseded"] == 1, near);
            near["back"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1.5f);

            // (d) A height key during a combined descent: the key's height stands, and the flight goes on level to its point.
            var key = new JObject();
            own["heightKeyDuringMove"] = key;
            key["up"] = product.TrySetAltitude(a, 5f) ?? "ok";
            yield return Seconds(1.5f);
            start = a.Position;
            // Away from the spot ahead where the area's scripted control lock stops a character (run 20261209T153322Z).
            target = Node(a.Position - forward * 4f);
            int supersededBeforeKey = product.AimOrdersSuperseded;
            yield return AimTo(a, target, -53f, key);
            yield return ClickAim(key, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 5f && (a.Position - start).To2D().magnitude < 0.5f; w += 0.02f) yield return Seconds(0.02f);
            key["movedAtKey"] = (a.Position - start).To2D().magnitude;
            key["heightBeforeKey"] = product.OwnedAltitude(a);
            key["keyCommand"] = product.Command(a, "ascend");
            yield return Seconds(0.3f);
            float heightAfterKey = product.OwnedAltitude(a) ?? 0f;
            key["heightAfterKey"] = heightAfterKey;
            yield return WaitArrived(a, target, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.5f);
            key["heightAtArrival"] = product.OwnedAltitude(a);
            key["fromPoint"] = (a.Position - target).To2D().magnitude;
            key["lastOrder"] = product.AimLastOrder;
            key["superseded"] = product.AimOrdersSuperseded - supersededBeforeKey;
            Check("aim ownership: a height key pressed during a combined descent kept its own height: the descent stopped following and A flew on level to the point",
                (string)key["preview"]["sequence"] == "Diagonal" && (int)key["click"]["committed"] == 1 && (float)key["movedAtKey"] >= 0.5f
                && heightAfterKey > ((float?)key["heightBeforeKey"] ?? 9f) + 0.5f && Math.Abs(((float?)key["heightAtArrival"] ?? 0f) - heightAfterKey) < 0.01f
                && (float)key["fromPoint"] <= 0.3f && ((string)key["lastOrder"] ?? "").Contains("arrived"), key);
            key["back"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1.5f);

            // (e) Stop while the click still waits for its route to be found again.
            var early = new JObject();
            own["stopWhileClickWaits"] = early;
            start = a.Position;
            target = Node(a.Position + forward * 3f);
            superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, 53f, early);
            int committedBefore = product.AimOrdersCommitted;
            orders = MoveOrderCounter.Count;
            AimInjector.ConfirmOnce = true;
            bool waitingSeen = false;
            for (int frame = 0; frame < 30 && !waitingSeen && product.AimOrdersCommitted == committedBefore; frame++)
            {
                yield return null;
                waitingSeen = product.AimCommitPending;
            }

            early["clickWaitingAtStop"] = waitingSeen;
            if (waitingSeen) Game.Instance.UI.SelectionManager.Stop();
            yield return Frames(5);
            early["aimActiveAfter"] = product.AimActive;
            yield return ReleaseAim();
            yield return Seconds(2f);
            early["committed"] = product.AimOrdersCommitted - committedBefore;
            early["moveOrders"] = MoveOrderCounter.Count - orders;
            early["moved"] = (a.Position - start).To2D().magnitude;
            early["measuredAt3"] = ReachedStep(a, 3f);
            early["lastOrder"] = product.AimLastOrder;
            early["superseded"] = product.AimOrdersSuperseded - superseded;
            early["legPending"] = product.AimDescentPending;
            Check("aim ownership: the game's Stop pressed while a click waited for its route cancelled it: nothing was committed, no climb, no move",
                (bool)early["preview"]["allowed"] && waitingSeen && (int)early["committed"] == 0 && !(bool)early["aimActiveAfter"] && (int)early["moveOrders"] == 0
                && (float)early["moved"] < 0.05f && (bool)early["measuredAt3"] && ((string)early["lastOrder"] ?? "").Contains("the character was stopped")
                && (int)early["superseded"] == 1 && !(bool)early["legPending"], early);
        }

        // ------------------------------------------------------------------------------------------------ finding 3

        private IEnumerator OpenInventory(JObject into, string label)
        {
            EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
            into[label + "ModeAtOnce"] = Game.Instance.CurrentMode.ToString();
            int frames = 0;
            for (; frames < 60 && Game.Instance.CurrentMode != GameModeType.FullScreenUi; frames++) yield return null;
            into[label + "Frames"] = frames;
            into[label + "Mode"] = Game.Instance.CurrentMode.ToString();
        }

        private IEnumerator CloseInventory(JObject into, string label)
        {
            if (Game.Instance.CurrentMode == GameModeType.FullScreenUi) EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
            int frames = 0;
            for (; frames < 60 && Game.Instance.CurrentMode == GameModeType.FullScreenUi; frames++) yield return null;
            if (Game.Instance.CurrentMode == GameModeType.FullScreenUi)
            {
                // The window did not close by its own event: the mode is ended directly so the scenario can go on (recorded).
                Game.Instance.StopMode(GameModeType.FullScreenUi);
                into[label + "ForcedModeStop"] = true;
                yield return Frames(5);
            }

            into[label + "Mode"] = Game.Instance.CurrentMode.ToString();
        }

        /// <summary>
        /// The gameplay-mode guard out of combat: the game's inventory window opened while the preview is shown clears it and
        /// frees the pointer; Ctrl pressed or kept down while it is open starts nothing; the gesture works again afterwards.
        /// And the interface under the pointer: Ctrl over it starts nothing, a click over it commits nothing.
        /// </summary>
        private IEnumerator AimModes(UnitEntityData a, Vector3 forward, JObject record)
        {
            var modes = new JObject();
            record["modes"] = modes;
            Select(a);
            yield return Seconds(0.5f);
            Vector3 target = Node(a.Position + forward * 3f);
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, orders = MoveOrderCounter.Count;
            Vector3 before = a.Position;
            yield return AimTo(a, target, 53f, modes);
            modes["previewDrawnBefore"] = product.AimPreviewDrawn;
            yield return OpenInventory(modes, "window");
            yield return Frames(5);
            modes["duringWindow"] = new JObject
            {
                ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing, ["previewDrawn"] = product.AimPreviewDrawn, ["message"] = product.PlayerMessage,
            };
            // Ctrl released and pressed again while the window is open.
            AimInjector.Modifier = false;
            yield return Frames(3);
            AimInjector.Modifier = true;
            yield return Frames(5);
            modes["shiftPressedInWindow"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing };
            yield return CloseInventory(modes, "closed");
            yield return Frames(5);
            modes["afterWindowCtrlStillHeld"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing };
            yield return ReleaseAim();
            yield return AimTo(a, target, 53f, modes, "again");
            yield return ReleaseAim();
            modes["committed"] = product.AimOrdersCommitted - committed;
            modes["refused"] = product.AimOrdersRefused - refused;
            modes["moveOrders"] = MoveOrderCounter.Count - orders;
            modes["moved"] = (a.Position - before).To2D().magnitude;
            Check("aim modes: opening the game's inventory window while the preview was shown cleared it and freed the pointer; Ctrl in or through the window started nothing; the gesture worked again afterwards",
                (bool)modes["preview"]["active"] && (bool)modes["previewDrawnBefore"] && (string)modes["windowMode"] == "FullScreenUi"
                && !(bool)modes["duringWindow"]["aimActive"] && !(bool)modes["duringWindow"]["capturing"] && !(bool)modes["duringWindow"]["previewDrawn"]
                && ((string)modes["duringWindow"]["message"] ?? "").Contains("left ordinary play")
                && !(bool)modes["shiftPressedInWindow"]["aimActive"] && !(bool)modes["shiftPressedInWindow"]["capturing"]
                && !(bool)modes["afterWindowCtrlStillHeld"]["aimActive"] && !(bool)modes["afterWindowCtrlStillHeld"]["capturing"]
                && (string)modes["closedMode"] != "FullScreenUi" && (bool)modes["again"]["active"]
                && (int)modes["committed"] == 0 && (int)modes["refused"] == 0 && (int)modes["moveOrders"] == 0 && (float)modes["moved"] < 0.05f, modes);

            // The interface under the pointer.
            var ui = new JObject();
            record["overInterface"] = ui;
            AimInjector.Modifier = false;
            AimInjector.OverUi = true;
            AimInjector.Ground = target;
            yield return Frames(3);
            AimInjector.Modifier = true;
            yield return Frames(5);
            ui["shiftOverInterface"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing };
            AimInjector.Modifier = false;
            AimInjector.OverUi = false;
            yield return Frames(3);
            yield return AimTo(a, target, 53f, ui);
            committed = product.AimOrdersCommitted;
            refused = product.AimOrdersRefused;
            orders = MoveOrderCounter.Count;
            AimInjector.OverUi = true;
            AimInjector.ConfirmOnce = true;
            yield return Frames(8);
            ui["clickOverInterface"] = new JObject
            {
                ["committed"] = product.AimOrdersCommitted - committed, ["refused"] = product.AimOrdersRefused - refused, ["moveOrders"] = MoveOrderCounter.Count - orders,
                ["aimStillActive"] = product.AimActive,
            };
            AimInjector.OverUi = false;
            yield return ReleaseAim();
            Check("aim modes: Ctrl pressed over the interface started nothing, and a click over the interface during an aim committed nothing",
                !(bool)ui["shiftOverInterface"]["aimActive"] && !(bool)ui["shiftOverInterface"]["capturing"] && (bool)ui["preview"]["active"]
                && (int)ui["clickOverInterface"]["committed"] == 0 && (int)ui["clickOverInterface"]["refused"] == 0 && (int)ui["clickOverInterface"]["moveOrders"] == 0
                && (bool)ui["clickOverInterface"]["aimStillActive"], ui);
        }

        /// <summary>
        /// Turn-based combat: the inventory window opened while a click waits for its route to be found again. The order must
        /// never be carried out: nothing ordered, nothing spent, the height and place unchanged.
        /// </summary>
        private IEnumerator AimWindowWhileConfirming(UnitEntityData a, TurnController turn, Vector3 forward, JObject combat)
        {
            var pending = new JObject();
            combat["windowWhileConfirming"] = pending;
            Vector3 target = Node(GroundOf(a) + forward * 3f);
            float remaining = turn.GetRemainingTime();
            Vector3 at = a.Position;
            float? height = product.OwnedAltitude(a);
            yield return AimTo(a, target, 13f, pending);
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, orders = MoveOrderCounter.Count;
            AimInjector.ConfirmOnce = true;
            bool seen = false;
            int frames = 0;
            for (; frames < 30 && !seen && product.AimOrdersCommitted == committed && product.AimOrdersRefused == refused; frames++)
            {
                yield return null;
                seen = product.AimCommitPending;
            }

            pending["routeSearchPendingAtTransition"] = seen;
            pending["framesToPending"] = frames;
            yield return OpenInventory(pending, "window");
            pending["committedWhenWindowOpen"] = product.AimOrdersCommitted - committed;
            yield return Frames(15);
            pending["duringWindow"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing, ["commitPending"] = product.AimCommitPending };
            yield return CloseInventory(pending, "closed");
            yield return ReleaseAim();
            yield return Seconds(1.5f);
            pending["committed"] = product.AimOrdersCommitted - committed;
            pending["refused"] = product.AimOrdersRefused - refused;
            pending["moveOrders"] = MoveOrderCounter.Count - orders;
            pending["moved"] = (a.Position - at).To2D().magnitude;
            pending["heightUnchanged"] = product.OwnedAltitude(a) == height;
            pending["movementUnchanged"] = turn.GetRemainingTime() == remaining;
            pending["legPending"] = product.AimDescentPending;
            Check("aim combat: the inventory window opened while a click waited for its route cancelled the order: nothing was ordered or spent, the height and place unchanged",
                (bool)pending["preview"]["allowed"] && seen && (string)pending["windowMode"] == "FullScreenUi" && (int)pending["committed"] == 0 && (int)pending["moveOrders"] == 0
                && !(bool)pending["duringWindow"]["aimActive"] && !(bool)pending["duringWindow"]["commitPending"] && (float)pending["moved"] < 0.05f
                && (bool)pending["heightUnchanged"] && (bool)pending["movementUnchanged"] && !(bool)pending["legPending"], pending);
        }

        // ------------------------------------------------------------------------------------------------ finding 4

        private JObject LabelOnScreen()
        {
            float[] rect = product.AimLabelRect;
            bool recent = Time.frameCount - product.AimLabelFrame <= 3;
            bool inside = rect != null && rect.Length == 4 && rect[0] >= 0f && rect[1] >= 0f && rect[0] + rect[2] <= Screen.width && rect[1] + rect[3] <= Screen.height;
            return new JObject
            {
                ["rect"] = rect == null ? null : new JArray(rect), ["screen"] = new JArray(Screen.width, Screen.height), ["drawnThisMoment"] = recent, ["whollyOnScreen"] = inside && recent,
                ["label"] = product.AimLabel,
            };
        }

        /// <summary>
        /// A point pinned near the screen's top edge (the pointer has 79 px of travel: 5 m) still reaches 9 m by pushing
        /// against the edge, with the pinned point unchanged and the label on screen, and the order arrives there; the same
        /// near the bottom edge down to the lowest height.
        /// </summary>
        private IEnumerator AimEdges(UnitEntityData a, Vector3 forward, JObject record)
        {
            var edges = new JObject();
            record["edges"] = edges;
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            float screenHeight = Screen.height;

            var top = new JObject();
            edges["top"] = top;
            Vector3 home = GroundOf(a);
            Vector3 pin = Node(home + forward * 3f);
            yield return AimTo(a, pin, 79f, top, "preview", screenHeight - 80f);
            top["targetAfterTravel"] = (float?)top["preview"]["target"];
            float waited = 0f;
            for (; waited < 6f && product.AimTarget != 9f; waited += 0.05f)
            {
                AimInjector.PointerY = Screen.height - 1f; // the top edge of the window as it is now
                yield return Seconds(0.05f);
            }

            top["secondsHeldAtEdge"] = waited;
            top["targetAtEdge"] = product.AimTarget;
            top["offsetPixels"] = product.AimOffset;
            top["pinAtEdge"] = product.AimGround == null ? null : new JArray(product.AimGround);
            top["pinUnchanged"] = product.AimGround != null && (new Vector3(product.AimGround[0], product.AimGround[1], product.AimGround[2]) - pin).To2D().magnitude < 0.01f;
            top["label"] = LabelOnScreen();
            top["screenHeightAtStartAndNow"] = new JArray(screenHeight, Screen.height);
            yield return Shot("a03-edge-top-9m");
            yield return CommitAim(a, pin, 79f, top);
            yield return WaitArrived(a, pin, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.5f);
            top["arrived"] = Arrival(a, pin, 9f);

            var bottom = new JObject();
            edges["bottom"] = bottom;
            yield return AimTo(a, home, -60f, bottom, "preview", 60f);
            bottom["targetAfterTravel"] = (float?)bottom["preview"]["target"];
            waited = 0f;
            for (; waited < 8f && product.AimTarget != 0.5f; waited += 0.05f) yield return Seconds(0.05f);
            bottom["secondsHeldAtEdge"] = waited;
            bottom["targetAtEdge"] = product.AimTarget;
            bottom["offsetPixels"] = product.AimOffset;
            bottom["pinUnchanged"] = product.AimGround != null && (new Vector3(product.AimGround[0], product.AimGround[1], product.AimGround[2]) - home).To2D().magnitude < 0.01f;
            bottom["label"] = LabelOnScreen();
            yield return CommitAim(a, home, -60f, bottom);
            yield return WaitArrived(a, home, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.5f);
            bottom["arrived"] = Arrival(a, home, 0.5f);
            bottom["lastOrder"] = product.AimLastOrder;
            bottom["finalGlideState"] = product.AimGlideState;
            Check("aim edges: a point pinned 80 px under the screen's top edge still reached 9.0 m, and one pinned 60 px over the bottom edge reached 0.5 m, by pushing against the edge; the pin never moved, the label stayed on screen, and both orders arrived",
                ((float?)top["targetAfterTravel"] ?? 0f) < 9f && (float?)top["targetAtEdge"] == 9f && (bool)top["pinUnchanged"] && (bool)top["label"]["whollyOnScreen"]
                && ((string)top["label"]["label"] ?? "").StartsWith("9.0 m") && (bool)top["arrived"]["atPoint"] && (bool)top["arrived"]["atHeight"]
                && ((float?)bottom["targetAfterTravel"] ?? 0f) > 0.5f && (float?)bottom["targetAtEdge"] == 0.5f && (bool)bottom["pinUnchanged"] && (bool)bottom["label"]["whollyOnScreen"]
                && (bool)bottom["arrived"]["atPoint"] && (bool)bottom["arrived"]["atHeight"], edges);

            // Test positioning: back to 3.0 m for the cases that follow.
            edges["restore"] = product.TrySetAltitude(a, 3f);
            yield return Seconds(2f);
            edges["restoredAt3"] = ReachedStep(a, 3f);
        }

        // ------------------------------------------------------------------------------------------ movement evidence

        /// <summary>What the area's navmesh offers for the route cases, found once out of combat.</summary>
        private sealed class AimTerrain
        {
            /// <summary>
            /// A point the game's pointer can give that the flyer's pathfinder cannot reach: the far side of a gap where the
            /// nearest navmesh node is not part of the flyer's walkable region (its own path to it ends somewhere else).
            /// </summary>
            public Vector3? Unreachable;

            /// <summary>Pairs of navmesh points on either side of a gap in the navmesh (a natural obstacle), nearest first.</summary>
            public readonly List<KeyValuePair<Vector3, Vector3>> GapPairs = new List<KeyValuePair<Vector3, Vector3>>();

            /// <summary>The chosen pair: from Start, the flyer's native route to Target bends around the obstacle.</summary>
            public bool PairChosen;
            public Vector3 Start, Target;

            /// <summary>Navmesh nodes whose links the harness cut (test setup), with the links as they were, to be restored.</summary>
            public readonly List<NodeLinks> Cut = new List<NodeLinks>();

            /// <summary>A node chosen to be cut off later, with its neighbours.</summary>
            public MeshNode PendingNode;
            public List<MeshNode> PendingNeighbours;
        }

        private sealed class NodeLinks
        {
            public MeshNode Node;
            public GraphNode[] Connections;
            public uint[] Costs;
            public int[] From, To;

            public static NodeLinks Of(MeshNode node) => new NodeLinks
            {
                Node = node, Connections = (GraphNode[])node.connections?.Clone(), Costs = (uint[])node.connectionCosts?.Clone(),
                From = (int[])node.connectionFrom?.Clone(), To = (int[])node.connectionTo?.Clone(),
            };

            public void Restore()
            {
                Node.connections = Connections;
                Node.connectionCosts = Costs;
                Node.connectionFrom = From;
                Node.connectionTo = To;
            }
        }

        // Through the pathfinder's own work queue, with its flood fill of the regions, and finished before returning.
        private static void InPathfinderQueue(Action change)
        {
            AstarPath.active.AddWorkItem(new AstarPath.AstarWorkItem(force =>
            {
                change();
                AstarPath.active.QueueWorkItemFloodFill();
                return true;
            }));
            AstarPath.active.FlushWorkItems(true, true);
        }

        private static void RestoreNavmesh(AimTerrain terrain)
        {
            if (terrain.Cut.Count == 0 || AstarPath.active == null) return;
            List<NodeLinks> saved = terrain.Cut.ToList();
            terrain.Cut.Clear();
            InPathfinderQueue(() => { foreach (NodeLinks links in saved) links.Restore(); });
        }

        /// <summary>
        /// Test setup, for an area whose navmesh is one connected region (every point the pointer can give is reachable):
        /// cuts the navmesh triangle at a point near the flyer off from its neighbours (their links removed both ways through
        /// the pathfinder's work queue, its regions flood-filled again), so the game's pathfinder cannot reach that point.
        /// The links are put back afterwards exactly as they were.
        /// </summary>
        private Vector3? MakeIsland(UnitEntityData a, Vector3 direction, AimTerrain terrain, JObject into, bool cutNow = true)
        {
            Vector3 ground = GroundOf(a);
            GraphNode own = ObstacleAnalyzer.GetNearestNode(ground).node;
            var tried = new JArray();
            into["islandSetup"] = tried;
            foreach (float distance in new[] { 6f, 8f, 10f, 12f, 5f, 4f })
            {
                Vector3 sample = ground + direction * distance;
                if (!OnNavmesh(sample)) continue;
                var node = ObstacleAnalyzer.GetNearestNode(sample).node as MeshNode;
                if (node == null || own == null || ReferenceEquals(node, own) || node.connections == null) continue;
                List<MeshNode> neighbours = node.connections.OfType<MeshNode>().ToList();
                if (neighbours.Count == 0 || neighbours.Count != node.connections.Length || neighbours.Any(n => ReferenceEquals(n, own))) continue;
                if (!cutNow)
                {
                    // Chosen now, cut off later (CutPendingIsland): the case pins the point while it is still connected.
                    terrain.PendingNode = node;
                    terrain.PendingNeighbours = neighbours;
                    into["islandSetup"] = new JObject { ["distance"] = distance, ["neighbours"] = neighbours.Count, ["pointRegionBeforeCut"] = node.Area, ["flyerRegion"] = own.Area };
                    return (Vector3)node.position;
                }

                terrain.Cut.Add(NodeLinks.Of(node));
                foreach (MeshNode neighbour in neighbours) terrain.Cut.Add(NodeLinks.Of(neighbour));
                InPathfinderQueue(() =>
                {
                    foreach (MeshNode neighbour in neighbours)
                    {
                        node.RemoveConnection(neighbour);
                        neighbour.RemoveConnection(node);
                    }
                });
                Vector3 point = (Vector3)node.position;
                bool cut = node.Area != own.Area;
                tried.Add(new JObject { ["distance"] = distance, ["neighbours"] = neighbours.Count, ["pointRegion"] = node.Area, ["flyerRegion"] = own.Area, ["cutOff"] = cut });
                if (cut)
                {
                    into["unreachablePoint"] = new JObject
                    {
                        ["kind"] = "test setup: the area's navmesh is one connected region, so the navmesh triangle at this point was cut off from its " + neighbours.Count
                            + " neighbours (links removed both ways through the pathfinder's work queue, regions flood-filled) and put back afterwards",
                        ["distance"] = (point - ground).To2D().magnitude, ["pinSnapsWithin"] = (Node(point) - point).To2D().magnitude,
                    };
                    return point;
                }

                RestoreNavmesh(terrain);
            }

            return null;
        }

        /// <summary>Cuts off the node chosen by MakeIsland(cutNow: false); true when it is then in a region of its own.</summary>
        private bool CutPendingIsland(UnitEntityData a, AimTerrain terrain, JObject into)
        {
            MeshNode node = terrain.PendingNode;
            List<MeshNode> neighbours = terrain.PendingNeighbours;
            terrain.PendingNode = null;
            terrain.PendingNeighbours = null;
            GraphNode own = ObstacleAnalyzer.GetNearestNode(GroundOf(a)).node;
            if (node == null || neighbours == null || own == null) return false;
            terrain.Cut.Add(NodeLinks.Of(node));
            foreach (MeshNode neighbour in neighbours) terrain.Cut.Add(NodeLinks.Of(neighbour));
            InPathfinderQueue(() =>
            {
                foreach (MeshNode neighbour in neighbours)
                {
                    node.RemoveConnection(neighbour);
                    neighbour.RemoveConnection(node);
                }
            });
            into["cut"] = new JObject
            {
                ["kind"] = "test setup: the pinned point's own navmesh triangle cut off from its " + neighbours.Count
                    + " neighbours while the preview was shown (links removed both ways through the pathfinder's work queue, regions flood-filled), and put back afterwards",
                ["pointRegion"] = node.Area, ["flyerRegion"] = own.Area,
            };
            return node.Area != own.Area;
        }

        private static bool OnNavmesh(Vector3 sample) => (Node(sample) - sample).To2D().magnitude <= 0.35f;

        /// <summary>
        /// The navmesh around the flyer: its graphs and their connected regions, and gaps in it along 24 rays (a point before
        /// each gap and one after it, with the game's own path between them and the graph the far point belongs to).
        /// </summary>
        private IEnumerator SurveyTerrain(UnitEntityData a, JObject record, AimTerrain terrain)
        {
            var survey = new JObject();
            record["terrain"] = survey;
            Vector3 ground = GroundOf(a);
            GraphNode own = ObstacleAnalyzer.GetNearestNode(ground).node;
            if (own == null || AstarPath.active == null)
            {
                survey["error"] = "no navmesh node under the flyer";
                yield break;
            }

            uint graphIndex = own.GraphIndex, area = own.Area;
            var graphs = new JArray();
            int index = 0;
            foreach (NavGraph graph in AstarPath.active.graphs)
            {
                if (graph != null)
                {
                    int nodes = 0;
                    var regions = new HashSet<uint>();
                    graph.GetNodes(node =>
                    {
                        if (!node.Walkable) return true;
                        nodes++;
                        regions.Add(node.Area);
                        return true;
                    });
                    graphs.Add(new JObject { ["index"] = index, ["type"] = graph.GetType().Name, ["walkableNodes"] = nodes, ["regions"] = regions.Count });
                }

                index++;
            }

            survey["graphs"] = graphs;
            survey["flyerGraph"] = graphIndex;
            survey["flyerRegion"] = area;

            var found = new List<KeyValuePair<float, KeyValuePair<Vector3, Vector3>>>();
            for (int step = 0; step < 24; step++)
            {
                float angle = step * Mathf.PI / 12f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float gapStart = -1f;
                for (float t = 1f; t <= 45f; t += 0.5f)
                {
                    bool on = OnNavmesh(ground + direction * t);
                    if (gapStart < 0f)
                    {
                        if (on) continue;
                        if (t < 7f) break; // room for the fight before the gap
                        gapStart = t;
                    }
                    else if (on)
                    {
                        Vector3 before = ground + direction * (gapStart - 1.5f), after = ground + direction * (t + 1f);
                        if (OnNavmesh(before) && OnNavmesh(after)) found.Add(new KeyValuePair<float, KeyValuePair<Vector3, Vector3>>(gapStart, new KeyValuePair<Vector3, Vector3>(Node(before), Node(after))));
                        break;
                    }
                    else if (t - gapStart > 6f)
                    {
                        break;
                    }
                }
            }

            var gaps = new JArray();
            survey["gaps"] = gaps;
            foreach (KeyValuePair<float, KeyValuePair<Vector3, Vector3>> entry in found.OrderBy(f => f.Key).Take(10))
            {
                Vector3 from = entry.Value.Key, to = entry.Value.Value;
                GraphNode far = ObstacleAnalyzer.GetNearestNode(to).node;
                ABPath path = ABPath.Construct(from, to, null);
                AstarPath.StartPath(path, false);
                int frames = 0;
                for (; frames < 120 && path.CompleteState == PathCompleteState.NotCalculated; frames++) yield return null;
                bool complete = path.CompleteState == PathCompleteState.Complete && !path.error && path.vectorPath != null && path.vectorPath.Count >= 2;
                float endOff = complete ? (path.vectorPath[path.vectorPath.Count - 1] - to).To2D().magnitude : -1f;
                bool reached = complete && endOff <= 0.3f;
                gaps.Add(new JObject
                {
                    ["distance"] = entry.Key, ["before"] = new JArray(from.x, from.y, from.z), ["after"] = new JArray(to.x, to.y, to.z), ["straight"] = (to - from).To2D().magnitude,
                    ["farPointGraph"] = far?.GraphIndex, ["farPointRegion"] = far?.Area, ["pathState"] = path.CompleteState.ToString(), ["pathEndsAtFarPoint"] = reached, ["pathEndsShortBy"] = endOff,
                });
                if (reached) terrain.GapPairs.Add(entry.Value);
                else if (!terrain.Unreachable.HasValue && complete && endOff > 1f)
                {
                    terrain.Unreachable = to;
                    survey["unreachablePoint"] = new JObject
                    {
                        ["point"] = new JArray(to.x, to.y, to.z), ["graph"] = far?.GraphIndex, ["flyerGraph"] = graphIndex,
                        ["why"] = "the far side of a gap in the flyer's navmesh; the game's path to it ends " + endOff.ToString("0.0") + " m away",
                    };
                }
            }

            survey["gapsFound"] = found.Count;
            survey["gapsWithARouteAround"] = terrain.GapPairs.Count;
        }

        /// <summary>
        /// Out of combat: a point the game's pathfinder cannot reach from the flyer is shown refused ("no route") and the
        /// click orders nothing; the next order, to a reachable point, is carried out.
        /// </summary>
        private IEnumerator AimUnreachable(UnitEntityData a, Vector3 direction, JObject record, AimTerrain terrain)
        {
            const string name = "aim route: a point the game's pathfinder cannot reach from A was shown and refused as no route, with nothing ordered; the next order, to a reachable point, was carried out";
            var unreachable = new JObject();
            record["unreachable"] = unreachable;
            Select(a);
            yield return Seconds(0.5f);
            Vector3? made = terrain.Unreachable ?? MakeIsland(a, -direction, terrain, unreachable);
            if (!made.HasValue)
            {
                RestoreNavmesh(terrain);
                unreachable["error"] = "no point the pathfinder cannot reach was found or could be set up";
                Check(name, false, unreachable);
                yield break;
            }

            Vector3 island = made.Value;
            Vector3 before = a.Position;
            long events = product.EventsRecorded;
            yield return AimTo(a, island, 53f, unreachable);
            yield return Shot("a05-no-route");
            yield return CommitAim(a, island, 53f, unreachable);
            yield return Seconds(1.5f);
            unreachable["moved"] = (a.Position - before).To2D().magnitude;
            unreachable["events"] = product.EventsRecorded - events;
            unreachable["measuredAt3"] = ReachedStep(a, 3f);
            unreachable["legPending"] = product.AimDescentPending;
            RestoreNavmesh(terrain);
            yield return Frames(3);
            Vector3 valid = Node(GroundOf(a) + direction * 3f);
            var then = new JObject();
            unreachable["thenValid"] = then;
            yield return AimTo(a, valid, 53f, then);
            yield return CommitAim(a, valid, 53f, then);
            yield return WaitArrived(a, valid, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.5f);
            then["arrived"] = Arrival(a, valid, 5f);
            bool refusedAsNoRoute = (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"] && ((string)unreachable["preview"]["label"] ?? "").Contains("no route")
                && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["commit"]["committed"] == 0 && ((string)unreachable["commit"]["lastOrder"] ?? "").Contains("no route")
                && (int)unreachable["moveOrders"] == 0 && (float)unreachable["moved"] < 0.05f && (long)unreachable["events"] == 0 && (bool)unreachable["measuredAt3"] && !(bool)unreachable["legPending"];
            Check(name, refusedAsNoRoute && (bool)then["preview"]["allowed"] && (int)then["commit"]["committed"] == 1 && (bool)then["arrived"]["atPoint"] && (bool)then["arrived"]["atHeight"], unreachable);
            if (ReachedStep(a, 5f)) yield return HeightOnly(a, -53f);
        }

        /// <summary>One out-of-combat flight by the product's own order (no height change), recorded with its route and track.</summary>
        private IEnumerator FlyTo(UnitEntityData a, Vector3 point, JObject into)
        {
            yield return AimTo(a, point, 0f, into, "fly");
            float[] route = product.AimPreviewRoute;
            int segments = product.AimSegmentsIssued;
            yield return CommitAim(a, point, 0f, into, "flyCommit");
            var track = new List<Vector3>();
            for (float w = 0f; w < 45f && (product.AimDescentPending || a.View.MovementAgent.IsReallyMoving || w < 0.5f); w += 0.05f)
            {
                track.Add(a.Position);
                yield return Seconds(0.05f);
            }

            yield return Seconds(0.5f);
            into["routePoints"] = route == null ? 0 : route.Length / 3;
            into["routeMetres"] = (float?)into["fly"]["routeMetres"];
            into["segmentsOrdered"] = product.AimSegmentsIssued - segments;
            into["fromPoint"] = (a.Position - point).To2D().magnitude;
            into["maxDeviationFromPreviewRoute"] = MaxDeviation(track, route);
            into["lastOrder"] = product.AimLastOrder;
            into["moveState"] = product.AimLastMoveState;
            into["supersededBy"] = (product.AimLastOrder ?? "").Contains("the order was") ? product.AimLastSuperseded : null;
        }

        /// <summary>
        /// Out of combat, before the fight: flies the flyer (the product's own move orders) to the point before a natural gap
        /// in the navmesh, checks that its previewed route to the point after the gap has at least three points within 9 m,
        /// and then to a point 4 m back from there, where the fight starts.
        /// </summary>
        private IEnumerator GoToObstacle(UnitEntityData a, JObject record, AimTerrain terrain)
        {
            const string name = "aim route: out of combat, orders along routes with several points arrived at their points along the previewed routes";
            var approach = new JArray();
            record["obstacleApproach"] = approach;
            var flights = new List<JObject>();
            foreach (KeyValuePair<Vector3, Vector3> pair in terrain.GapPairs.Take(4))
            {
                var attempt = new JObject();
                approach.Add(attempt);
                yield return FlyTo(a, pair.Key, attempt);
                flights.Add(attempt);
                if ((float)attempt["fromPoint"] > 0.3f) continue;
                yield return AimTo(a, pair.Value, 13f, attempt, "probe");
                float[] route = product.AimPreviewRoute;
                float? metres = product.AimRouteMetres;
                yield return ReleaseAim();
                attempt["probePoints"] = route == null ? 0 : route.Length / 3;
                attempt["probeMetres"] = metres;
                if (route == null || route.Length / 3 < 3 || !metres.HasValue || metres.Value > 9f) continue;
                // Around the gap and back, out of combat: a route with several points flown both ways.
                var there = new JObject();
                attempt["aroundTheGap"] = there;
                yield return FlyTo(a, pair.Value, there);
                flights.Add(there);
                var back = new JObject();
                attempt["backAroundTheGap"] = back;
                yield return FlyTo(a, pair.Key, back);
                flights.Add(back);
                if ((float)back["fromPoint"] > 0.3f) continue;
                // Owner review: an order that ends while its native move is running, on this several-point route.
                yield return AimAbandonWhileMoving(a, pair.Key, pair.Value, record);
                if ((GroundOf(a) - pair.Key).To2D().magnitude > 0.3f || !ReachedStep(a, 3f)) continue;
                // The fight starts 4 m back from the gap, on the line the flyer came along.
                Vector3 away = pair.Key - pair.Value;
                away.y = 0f;
                away.Normalize();
                Vector3 retreat = Node(pair.Key + away * 4f);
                var withdraw = new JObject();
                attempt["withdraw"] = withdraw;
                yield return FlyTo(a, retreat, withdraw);
                if ((float)withdraw["fromPoint"] > 0.3f) continue;
                terrain.PairChosen = true;
                terrain.Start = pair.Key;
                terrain.Target = pair.Value;
                attempt["chosen"] = true;
                break;
            }

            // A flight the game itself ended (the area's scripted control lock stops a character at one spot: its commands
            // are interrupted, and Flight ends the order) is not an arrival to judge; it is counted on its own.
            var stopped = flights.Where(f => (string)f["supersededBy"] != null).ToList();
            var bent = flights.Where(f => ((int?)f["routePoints"] ?? 0) >= 3 && (string)f["supersededBy"] == null).ToList();
            var summary = new JObject
            {
                ["flights"] = flights.Count, ["flightsWithSeveralPoints"] = bent.Count, ["flightsTheGameStopped"] = stopped.Count,
                ["stoppedBy"] = new JArray(stopped.Select(f => (string)f["supersededBy"]).Distinct()), ["attempts"] = approach,
                ["worstArrival"] = bent.Count == 0 ? (float?)null : bent.Max(f => (float)f["fromPoint"]),
                ["worstDeviation"] = bent.Count == 0 ? (float?)null : bent.Max(f => (float)f["maxDeviationFromPreviewRoute"]),
            };
            // Out of combat the flyer rounds its corners a little: the flown track is held to 0.5 m of the previewed route.
            Check(name, bent.Count >= 1 && stopped.All(f => ((string)f["lastOrder"] ?? "").Contains("the order was stopped"))
                && bent.All(f => (float)f["fromPoint"] <= 0.3f && (float)f["maxDeviationFromPreviewRoute"] <= 0.5f
                && (int)f["segmentsOrdered"] >= (int)f["routePoints"] - 1 && (int)f["flyCommit"]["committed"] == 1), summary);
        }

        /// <summary>
        /// An aimed order that ends while its own native move is running, on a route of several points around the gap:
        /// the game's inventory window opened after travel began, and a command queued (AddToQueue) during a segment. In
        /// both the running segment must stop, no later waypoint may be ordered, and no height change may follow.
        /// </summary>
        private IEnumerator AimAbandonWhileMoving(UnitEntityData a, Vector3 home, Vector3 far, JObject record)
        {
            var abandon = new JObject();
            record["abandonWhileMoving"] = abandon;
            Select(a);
            yield return Seconds(0.5f);

            // (a) The inventory window after travel began: a move with a descent from 5 m.
            var window = new JObject();
            abandon["windowDuringTravel"] = window;
            yield return HeightOnly(a, 53f);
            Vector3 start = a.Position;
            yield return AimTo(a, far, -53f, window);
            window["routePoints"] = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
            int segments = product.AimSegmentsIssued, stopped = product.AimMovesStoppedWithTheirOrder;
            yield return ClickAim(window, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && (a.Position - start).To2D().magnitude < 1f; w += 0.02f) yield return Seconds(0.02f);
            window["movedAtOpen"] = (a.Position - start).To2D().magnitude;
            window["segmentsAtOpen"] = product.AimSegmentsIssued - segments;
            window["legPendingAtOpen"] = product.AimDescentPending;
            window["moveStateAtOpen"] = product.AimLastMoveState;
            Vector3 atOpen = a.Position;
            float heightAtOpen = product.OwnedAltitude(a) ?? 0f;
            window["heightAtOpen"] = heightAtOpen;
            yield return OpenInventory(window, "window");
            yield return Frames(10);
            window["legPendingInWindow"] = product.AimDescentPending;
            window["moveStateInWindow"] = product.AimLastMoveState;
            window["movedInWindow"] = (a.Position - atOpen).To2D().magnitude;
            yield return CloseInventory(window, "closed");
            yield return Seconds(3f);
            window["movedAfterOpen"] = (a.Position - atOpen).To2D().magnitude;
            window["fromItsPoint"] = (a.Position - far).To2D().magnitude;
            window["segmentsAfterOpen"] = product.AimSegmentsIssued - segments - (int)window["segmentsAtOpen"];
            window["movesStoppedWithTheirOrder"] = product.AimMovesStoppedWithTheirOrder - stopped;
            // The height Flight holds (the character stops over the gap, where the terrain under it is not the floor).
            window["ownedHeightAfter"] = product.OwnedAltitude(a);
            window["movingAfter"] = a.View.MovementAgent.IsReallyMoving;
            window["moveStateAfter"] = product.AimLastMoveState;
            window["lastOrder"] = product.AimLastOrder;
            // Sprint 08 (revised expectation): the descent is flown along the way, so the height reached when the window opened
            // stands (before, the whole descent waited for the arrival and A stayed at 5.0 m).
            Check("aim abandon: the inventory window opened after an aimed order's move had begun stopped that move: it did not go on or resume, no later waypoint was ordered and no more of the descent was made",
                (string)window["preview"]["sequence"] == "Diagonal" && (int)window["routePoints"] >= 3 && (int)window["click"]["committed"] == 1 && (float)window["movedAtOpen"] >= 1f
                && (bool)window["legPendingAtOpen"] && (string)window["windowMode"] == "FullScreenUi" && !(bool)window["legPendingInWindow"]
                && ((string)window["moveStateInWindow"] ?? "").StartsWith("finished=True")
                && (float)window["movedAfterOpen"] <= 0.5f && (float)window["fromItsPoint"] > 1f && (int)window["segmentsAfterOpen"] == 0 && heightAtOpen < 4.99f
                && Math.Abs(((float?)window["ownedHeightAfter"] ?? 0f) - heightAtOpen) < 0.02f
                && !(bool)window["movingAfter"] && ((string)window["lastOrder"] ?? "").Contains("left ordinary play") && ((string)window["lastOrder"] ?? "").Contains("height reached stands"), window);
            var returning = new JObject();
            window["return"] = returning;
            yield return FlyTo(a, home, returning);
            // Back to 3.0 m (test positioning: an explicit altitude, free out of combat; the height reached is not whole).
            returning["lower"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1.5f);

            // (b) A command queued behind the running segment (AddToQueue does not itself stop the move).
            var queued = new JObject();
            abandon["queuedDuringSegment"] = queued;
            start = a.Position;
            yield return AimTo(a, far, 0f, queued);
            queued["routePoints"] = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
            segments = product.AimSegmentsIssued;
            stopped = product.AimMovesStoppedWithTheirOrder;
            int superseded = product.AimOrdersSuperseded;
            yield return ClickAim(queued, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && (a.Position - start).To2D().magnitude < 1f; w += 0.02f) yield return Seconds(0.02f);
            queued["movedAtQueue"] = (a.Position - start).To2D().magnitude;
            queued["segmentsAtQueue"] = product.AimSegmentsIssued - segments;
            queued["legPendingAtQueue"] = product.AimDescentPending;
            Vector3 atQueue = a.Position;
            var back = new UnitMoveTo(home, 0.3f);
            a.Commands.AddToQueue(back);
            int framesToStop = 0;
            for (; framesToStop < 60 && !(product.AimLastMoveState ?? "").StartsWith("finished=True"); framesToStop++) yield return null;
            queued["framesUntilFlightsMoveStopped"] = framesToStop;
            queued["movedTowardsItsPointAfterQueue"] = (atQueue - far).To2D().magnitude - (a.Position - far).To2D().magnitude;
            for (float w = 0f; w < 12f && !back.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.5f);
            queued["queuedCommandResult"] = back.Result.ToString();
            queued["fromHome"] = (a.Position - home).To2D().magnitude;
            queued["fromItsPoint"] = (a.Position - far).To2D().magnitude;
            queued["segmentsAfterQueue"] = product.AimSegmentsIssued - segments - (int)queued["segmentsAtQueue"];
            queued["movesStoppedWithTheirOrder"] = product.AimMovesStoppedWithTheirOrder - stopped;
            queued["superseded"] = product.AimOrdersSuperseded - superseded;
            queued["supersededBy"] = product.AimLastSuperseded;
            queued["legPending"] = product.AimDescentPending;
            queued["lastOrder"] = product.AimLastOrder;
            Check("aim abandon: a command queued during an aimed order's segment ended the order and stopped that segment at once: no later waypoint was ordered and the queued command ran",
                (int)queued["routePoints"] >= 3 && (int)queued["click"]["committed"] == 1 && (float)queued["movedAtQueue"] >= 1f && (bool)queued["legPendingAtQueue"]
                && framesToStop <= 5 && (float)queued["movedTowardsItsPointAfterQueue"] <= 0.3f && (int)queued["superseded"] == 1
                && (int)queued["segmentsAfterQueue"] == 0 && !(bool)queued["legPending"] && ((string)queued["lastOrder"] ?? "").Contains("replaced by a newer order")
                && (float)queued["fromItsPoint"] > 1f && (float)queued["fromHome"] <= 0.6f, queued);
            if ((GroundOf(a) - home).To2D().magnitude > 0.3f)
            {
                var again = new JObject();
                queued["return"] = again;
                yield return FlyTo(a, home, again);
            }
        }

        /// <summary>
        /// Turn-based combat, on A's turn: a point in another navmesh region is refused with nothing spent (the game's own
        /// turn-based route search draws a straight route to it: runs 20261209T141653Z and 142357Z; the product's region
        /// check refuses it); then an order to the point behind the gap is walked as its route's segments, in order, along
        /// the previewed route, climbing along the way (Sprint 08; before, on arrival), within the quote.
        /// </summary>
        private IEnumerator AimAroundObstacle(UnitEntityData a, TurnController turn, Vector3 islandDirection, AimTerrain terrain, JObject combat)
        {
            float speed = a.CurrentSpeedMps;
            Select(a);
            yield return Seconds(0.5f);

            // The destination's own node is what the region check judges, at the click as in the preview. The point is
            // pinned while its triangle is still connected (the preview allows it); the triangle is then cut off while Ctrl
            // is held; the click must refuse it. In turn-based combat the game's own search still draws a straight route to
            // such a triangle (runs 20261209T141653Z, 142357Z), so the refusal here is the region check's alone.
            const string unreachableName = "aim combat: a point whose own navmesh triangle was cut off after its preview was refused at the click as no route in turn-based combat, with nothing ordered or spent; a fresh preview refused it too";
            var unreachable = new JObject();
            combat["unreachable"] = unreachable;
            Vector3? island = MakeIsland(a, islandDirection, terrain, unreachable, cutNow: false);
            if (island.HasValue)
            {
                SetRemainingMetres(a, turn, 10f);
                float remainingBefore = turn.GetRemainingTime();
                Vector3 at = a.Position;
                float? height = product.OwnedAltitude(a);
                yield return AimTo(a, island.Value, 13f, unreachable, "previewWhileConnected");
                bool cut = CutPendingIsland(a, terrain, unreachable);
                yield return Frames(3);
                unreachable["previewAfterCutBeforeClick"] = product.AimLabel;
                yield return CommitAim(a, island.Value, 13f, unreachable);
                yield return Seconds(1f);
                unreachable["movementUnchanged"] = turn.GetRemainingTime() == remainingBefore;
                unreachable["moved"] = (a.Position - at).To2D().magnitude;
                unreachable["heightUnchanged"] = product.OwnedAltitude(a) == height;
                unreachable["legPending"] = product.AimDescentPending;
                yield return AimTo(a, island.Value, 13f, unreachable);
                yield return ReleaseAim();
                RestoreNavmesh(terrain);
                yield return Frames(3);
                Check(unreachableName,
                    cut && (bool)unreachable["previewWhileConnected"]["allowed"] && (string)unreachable["previewWhileConnected"]["sequence"] == "Diagonal"
                    && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["commit"]["committed"] == 0 && ((string)unreachable["commit"]["lastOrder"] ?? "").Contains("no route")
                    && (int)unreachable["moveOrders"] == 0 && (bool)unreachable["movementUnchanged"] && (float)unreachable["moved"] < 0.05f && (bool)unreachable["heightUnchanged"]
                    && !(bool)unreachable["legPending"] && (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"]
                    && ((string)unreachable["preview"]["label"] ?? "").Contains("no route"), unreachable);
            }
            else
            {
                RestoreNavmesh(terrain);
                Check(unreachableName, false, unreachable);
            }

            const string name = "aim combat: an order to a point behind a gap in the navmesh was walked as its route's segments, along the previewed route, and climbed on arrival within the quote";
            var around = new JObject();
            combat["aroundObstacle"] = around;
            if (!terrain.PairChosen)
            {
                around["error"] = "no gap in the area's navmesh served (see the terrain survey and the approach)";
                Check(name, false, around);
                yield break;
            }

            Vector3 point = terrain.Target;
            around["obstacle"] = "a natural gap in the area's navmesh";
            around["fromGapStartPoint"] = (GroundOf(a) - terrain.Start).To2D().magnitude;
            // The route as the product previews it (the budget set generously first), then exactly the quote left.
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.3f);
            yield return AimTo(a, point, 13f, around, "routeOnly");
            // In run 20261209T202734Z this first preview showed "no route" straight after the movement left was raised, and
            // the next preview found the 5.0 m route. The route is asked for once more if it is not there, and that is
            // recorded.
            around["routeOnlyRetried"] = false;
            if (!product.AimRouteMetres.HasValue)
            {
                around["routeOnlyRetried"] = true;
                yield return ReleaseAim();
                yield return Seconds(0.5f);
                yield return AimTo(a, point, 13f, around, "routeOnlySecondLook");
            }

            float metres = product.AimRouteMetres ?? 0f;
            yield return ReleaseAim();
            float? from = product.OwnedAltitude(a);
            float to = (from ?? 0f) + 1f;
            float quote = metres + 1f;
            SetRemainingMetres(a, turn, quote + 0.001f);
            around["quoteMetres"] = quote;
            around["remainingMetresSet"] = turn.GetRemainingTime() * speed;
            yield return AimTo(a, point, 13f, around);
            yield return Shot("a04-route-around-obstacle");
            float[] previewRoute = product.AimPreviewRoute;
            around["previewRoute"] = previewRoute == null ? null : new JArray(previewRoute);
            int previewPoints = previewRoute == null ? 0 : previewRoute.Length / 3;
            int segments = product.AimSegmentsIssued, superseded = product.AimOrdersSuperseded;
            int movesBefore = MoveOrderCounter.Moves.Count;
            float before = turn.GetRemainingTime();
            yield return CommitAim(a, point, 13f, around);
            var track = new List<Vector3>();
            float highestWhileTravelling = 0f;
            for (float w = 0f; w < 30f && (product.AimDescentPending || a.View.MovementAgent.IsReallyMoving || w < 0.5f); w += 0.05f)
            {
                track.Add(a.Position);
                if ((a.Position - point).To2D().magnitude > 0.3f) highestWhileTravelling = Math.Max(highestWhileTravelling, product.OwnedAltitude(a) ?? 0f);
                yield return Seconds(0.05f);
            }

            yield return Seconds(1f);
            float spent = (before - turn.GetRemainingTime()) * speed;
            int walked = product.AimSegmentsIssued - segments;
            around["previewPoints"] = previewPoints;
            around["segmentsOrdered"] = walked;
            around["spentMetres"] = spent;
            around["remainingMetres"] = turn.GetRemainingTime() * speed;
            around["maxDeviationFromPreviewRoute"] = MaxDeviation(track, previewRoute);
            around["highestOwnedHeightWhileTravelling"] = highestWhileTravelling;
            around["arrival"] = Arrival(a, point, to);
            around["lastOrder"] = product.AimLastOrder;
            around["legState"] = product.AimLegState;
            around["superseded"] = product.AimOrdersSuperseded - superseded;
            // The native move orders' own targets, in the order they were given (an order run again repeats its target):
            // exactly the previewed route's waypoints, one after another.
            var targets = new List<Vector3>();
            foreach (KeyValuePair<string, Vector3> move in MoveOrderCounter.Moves.Skip(movesBefore).Where(m => m.Key == a.UniqueId))
            {
                if (targets.Count == 0 || (targets[targets.Count - 1] - move.Value).To2D().magnitude > 0.05f) targets.Add(move.Value);
            }

            bool inOrder = previewPoints >= 2 && targets.Count == previewPoints - 1;
            for (int i = 0; inOrder && i < targets.Count; i++)
            {
                var waypoint = new Vector3(previewRoute[(i + 1) * 3], previewRoute[(i + 1) * 3 + 1], previewRoute[(i + 1) * 3 + 2]);
                inOrder = (targets[i] - waypoint).To2D().magnitude <= 0.1f;
            }

            around["moveTargets"] = new JArray(targets.Select(t => new JArray(t.x, t.y, t.z)));
            around["moveTargetsAreTheWaypointsInOrder"] = inOrder;
            Check(name,
                // Sprint 08 (revised expectation): the climb is flown along the way, so A is above its starting height while it
                // travels (before, it stayed at that height until the arrival).
                previewPoints >= 3 && (bool)around["preview"]["allowed"] && (string)around["preview"]["sequence"] == "Diagonal" && (int)around["commit"]["committed"] == 1
                && walked >= previewPoints - 1 && (float)around["maxDeviationFromPreviewRoute"] <= 0.3f && highestWhileTravelling > (from ?? 0f) + 0.05f
                && (float)around["arrival"]["horizontalFromPoint"] <= 0.3f && (bool)around["arrival"]["atHeight"]
                && spent <= quote + 0.01f && spent >= quote - 0.2f * Math.Max(1, previewPoints - 1) && (int)around["superseded"] == 0 && inOrder, around);
        }
    }
}
