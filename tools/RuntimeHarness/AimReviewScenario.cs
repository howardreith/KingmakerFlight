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

        /// <summary>The click while Shift is held: returns as soon as the order is committed or refused (Shift still held).</summary>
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
        /// Whose order it is: the game's Stop while the move after a climb is still to be ordered, a newer order in that
        /// same window, and Stop inside the arrival tolerance of a move with a descent. Each must end the order there.
        /// </summary>
        private IEnumerator AimOwnership(UnitEntityData a, Vector3 forward, JObject record)
        {
            var own = new JObject();
            record["ownership"] = own;
            Select(a);
            yield return Seconds(0.5f);

            // (a) Stop during the delay before the move.
            var stop = new JObject();
            own["stopDuringDelay"] = stop;
            Vector3 start = a.Position;
            Vector3 target = Node(a.Position + forward * 4f);
            int superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, 53f, stop);
            int orders = MoveOrderCounter.Count;
            yield return ClickAim(stop, "click");
            stop["legPendingAtStop"] = product.AimDescentPending;
            stop["movedAtStop"] = (a.Position - start).To2D().magnitude;
            Game.Instance.UI.SelectionManager.Stop();
            yield return ReleaseAim();
            yield return Seconds(3f);
            stop["moveOrders"] = MoveOrderCounter.Count - orders;
            stop["moved"] = (a.Position - start).To2D().magnitude;
            stop["measuredAt5"] = ReachedStep(a, 5f);
            stop["lastOrder"] = product.AimLastOrder;
            stop["superseded"] = product.AimOrdersSuperseded - superseded;
            stop["supersededBy"] = product.AimLastSuperseded;
            stop["legPendingAfter"] = product.AimDescentPending;
            Check("aim ownership: the game's Stop pressed before the move after a climb was ordered ended the order: no move was ever ordered, A stayed where it was at 5.0 m",
                (string)stop["preview"]["sequence"] == "ClimbThenMove" && (int)stop["click"]["committed"] == 1 && (bool)stop["legPendingAtStop"] && (int)stop["moveOrders"] == 0
                && (float)stop["moved"] < 0.05f && (bool)stop["measuredAt5"] && ((string)stop["lastOrder"] ?? "").Contains("stopped") && ((string)stop["lastOrder"] ?? "").Contains("move was not made")
                && (int)stop["superseded"] == 1 && !(bool)stop["legPendingAfter"], stop);
            yield return HeightOnly(a, -53f);

            // (b) A newer order during the delay.
            var newer = new JObject();
            own["newerOrderDuringDelay"] = newer;
            start = a.Position;
            target = Node(a.Position + forward * 4f);
            Vector3 elsewhere = Node(a.Position - forward * 2.5f);
            superseded = product.AimOrdersSuperseded;
            yield return AimTo(a, target, 53f, newer);
            int movesBefore = MoveOrderCounter.Moves.Count;
            yield return ClickAim(newer, "click");
            newer["legPendingAtOrder"] = product.AimDescentPending;
            var walk = new UnitMoveTo(elsewhere, 0.3f);
            a.Commands.Run(walk);
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && !walk.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(2f);
            newer["flightMovesToItsTarget"] = MoveOrderCounter.Moves.Skip(movesBefore).Count(m => m.Key == a.UniqueId && (m.Value - target).To2D().magnitude < 0.5f);
            newer["walkResult"] = walk.Result.ToString();
            newer["fromNewerDestination"] = (a.Position - elsewhere).To2D().magnitude;
            newer["fromFlightTarget"] = (a.Position - target).To2D().magnitude;
            newer["startFromFlightTarget"] = (start - target).To2D().magnitude;
            newer["measuredAt5"] = ReachedStep(a, 5f);
            newer["lastOrder"] = product.AimLastOrder;
            newer["superseded"] = product.AimOrdersSuperseded - superseded;
            newer["supersededBy"] = product.AimLastSuperseded;
            Check("aim ownership: a newer order given before the move after a climb was ordered replaced it: Flight ordered no move to its own target and A followed the newer order",
                (int)newer["click"]["committed"] == 1 && (bool)newer["legPendingAtOrder"] && (int)newer["flightMovesToItsTarget"] == 0
                && (float)newer["fromFlightTarget"] > (float)newer["startFromFlightTarget"] + 1f && (bool)newer["measuredAt5"]
                && ((string)newer["lastOrder"] ?? "").Contains("replaced by a newer order") && (int)newer["superseded"] == 1, newer);
            yield return HeightOnly(a, -53f);

            // (c) Stop inside the arrival tolerance of a move with a descent.
            var near = new JObject();
            own["stopWithinArrivalTolerance"] = near;
            yield return HeightOnly(a, 53f);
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
                    near["heightAtStop"] = product.OwnedAltitude(a);
                    near["legStateAtStop"] = product.AimLegState;
                    Game.Instance.UI.SelectionManager.Stop();
                    stopped = true;
                }
                else
                {
                    yield return null;
                }
            }

            yield return Seconds(2.5f);
            near["stopped"] = stopped;
            near["fromTargetAfter"] = (a.Position - target).To2D().magnitude;
            near["measuredAt5"] = ReachedStep(a, 5f);
            near["lastOrder"] = product.AimLastOrder;
            near["superseded"] = product.AimOrdersSuperseded - superseded;
            near["supersededBy"] = product.AimLastSuperseded;
            Check("aim ownership: the game's Stop pressed inside the arrival tolerance of a move with a descent ended the order: the descent was not made and nothing was charged for it",
                (string)near["preview"]["sequence"] == "MoveThenDescend" && stopped && ((float?)near["offAtStop"] ?? 1f) <= 0.15f && ((bool?)near["legPendingAtStop"] ?? false)
                && (bool)near["measuredAt5"] && ((string)near["lastOrder"] ?? "").Contains("stopped") && ((string)near["lastOrder"] ?? "").Contains("descent was not made")
                && (int)near["superseded"] == 1, near);
            yield return HeightOnly(a, -53f);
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
        /// frees the pointer; Shift pressed or kept down while it is open starts nothing; the gesture works again afterwards.
        /// And the interface under the pointer: Shift over it starts nothing, a click over it commits nothing.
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
            // Shift released and pressed again while the window is open.
            AimInjector.Modifier = false;
            yield return Frames(3);
            AimInjector.Modifier = true;
            yield return Frames(5);
            modes["shiftPressedInWindow"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing };
            yield return CloseInventory(modes, "closed");
            yield return Frames(5);
            modes["afterWindowShiftStillHeld"] = new JObject { ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing };
            yield return ReleaseAim();
            yield return AimTo(a, target, 53f, modes, "again");
            yield return ReleaseAim();
            modes["committed"] = product.AimOrdersCommitted - committed;
            modes["refused"] = product.AimOrdersRefused - refused;
            modes["moveOrders"] = MoveOrderCounter.Count - orders;
            modes["moved"] = (a.Position - before).To2D().magnitude;
            Check("aim modes: opening the game's inventory window while the preview was shown cleared it and freed the pointer; Shift in or through the window started nothing; the gesture worked again afterwards",
                (bool)modes["preview"]["active"] && (bool)modes["previewDrawnBefore"] && (string)modes["windowMode"] == "FullScreenUi"
                && !(bool)modes["duringWindow"]["aimActive"] && !(bool)modes["duringWindow"]["capturing"] && !(bool)modes["duringWindow"]["previewDrawn"]
                && ((string)modes["duringWindow"]["message"] ?? "").Contains("left ordinary play")
                && !(bool)modes["shiftPressedInWindow"]["aimActive"] && !(bool)modes["shiftPressedInWindow"]["capturing"]
                && !(bool)modes["afterWindowShiftStillHeld"]["aimActive"] && !(bool)modes["afterWindowShiftStillHeld"]["capturing"]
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
            Check("aim modes: Shift pressed over the interface started nothing, and a click over the interface during an aim committed nothing",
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
            for (; waited < 6f && product.AimTarget != 9f; waited += 0.05f) yield return Seconds(0.05f);
            top["secondsHeldAtEdge"] = waited;
            top["targetAtEdge"] = product.AimTarget;
            top["offsetPixels"] = product.AimOffset;
            top["pinAtEdge"] = product.AimGround == null ? null : new JArray(product.AimGround);
            top["pinUnchanged"] = product.AimGround != null && (new Vector3(product.AimGround[0], product.AimGround[1], product.AimGround[2]) - pin).To2D().magnitude < 0.01f;
            top["label"] = LabelOnScreen();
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

        /// <summary>The navmesh around the flyer: its connected regions, and the nearest walkable node of another region.</summary>
        private Vector3? SurveyOtherRegion(UnitEntityData a, JObject into)
        {
            Vector3 ground = GroundOf(a);
            GraphNode own = ObstacleAnalyzer.GetNearestNode(ground).node;
            if (own == null || AstarPath.active == null)
            {
                into["error"] = "no navmesh node under the flyer";
                return null;
            }

            uint area = own.Area;
            var counts = new Dictionary<uint, int>();
            GraphNode other = null;
            float best = float.MaxValue;
            foreach (NavGraph graph in AstarPath.active.graphs)
            {
                if (graph == null) continue;
                graph.GetNodes(node =>
                {
                    if (!node.Walkable) return true;
                    counts[node.Area] = counts.TryGetValue(node.Area, out int n) ? n + 1 : 1;
                    if (node.Area == area) return true;
                    float distance = ((Vector3)node.position - ground).To2D().magnitude;
                    if (distance < best)
                    {
                        best = distance;
                        other = node;
                    }

                    return true;
                });
            }

            into["ownRegion"] = area;
            into["ownRegionNodes"] = counts.TryGetValue(area, out int ownCount) ? ownCount : 0;
            into["regions"] = counts.Count;
            into["otherRegionNodes"] = counts.Where(kv => kv.Key != area).Sum(kv => kv.Value);
            if (other == null) return null;
            Vector3 point = (Vector3)other.position;
            into["otherRegion"] = other.Area;
            into["otherRegionPoint"] = new JArray(point.x, point.y, point.z);
            into["otherRegionDistance"] = best;
            return point;
        }

        /// <summary>
        /// Out of combat: a point in a navmesh region that does not connect to the flyer's is shown refused ("no route") and
        /// the click orders nothing; the next order, to a reachable point, is carried out.
        /// </summary>
        private IEnumerator AimUnreachable(UnitEntityData a, Vector3 forward, JObject record, Action<Vector3?> found)
        {
            var unreachable = new JObject();
            record["unreachable"] = unreachable;
            Select(a);
            yield return Seconds(0.5f);
            Vector3? island = SurveyOtherRegion(a, unreachable);
            found(island);
            if (!island.HasValue)
            {
                Check("aim route: a point in a navmesh region that does not connect to A's was shown and refused as no route, with nothing ordered; the next order, to a reachable point, was carried out", false, unreachable);
                yield break;
            }

            Vector3 before = a.Position;
            long events = product.EventsRecorded;
            yield return AimTo(a, island.Value, 53f, unreachable);
            yield return Shot("a05-no-route");
            yield return CommitAim(a, island.Value, 53f, unreachable);
            yield return Seconds(1.5f);
            unreachable["moved"] = (a.Position - before).To2D().magnitude;
            unreachable["events"] = product.EventsRecorded - events;
            unreachable["measuredAt3"] = ReachedStep(a, 3f);
            unreachable["legPending"] = product.AimDescentPending;
            Vector3 valid = Node(GroundOf(a) + forward * 3f);
            var then = new JObject();
            unreachable["thenValid"] = then;
            yield return AimTo(a, valid, 53f, then);
            yield return CommitAim(a, valid, 53f, then);
            yield return WaitArrived(a, valid, 15f);
            yield return Seconds(1.5f);
            then["arrived"] = Arrival(a, valid, 5f);
            Check("aim route: a point in a navmesh region that does not connect to A's was shown and refused as no route, with nothing ordered; the next order, to a reachable point, was carried out",
                (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"] && ((string)unreachable["preview"]["label"] ?? "").Contains("no route")
                && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["commit"]["committed"] == 0 && ((string)unreachable["commit"]["lastOrder"] ?? "").Contains("no route")
                && (int)unreachable["moveOrders"] == 0 && (float)unreachable["moved"] < 0.05f && (long)unreachable["events"] == 0 && (bool)unreachable["measuredAt3"] && !(bool)unreachable["legPending"]
                && (bool)then["preview"]["allowed"] && (int)then["commit"]["committed"] == 1 && (bool)then["arrived"]["atPoint"] && (bool)then["arrived"]["atHeight"], unreachable);
            yield return HeightOnly(a, -53f);
        }

        /// <summary>
        /// Looks, through the product's own preview, for a pinned point near the flyer whose straight line is blocked on the
        /// navmesh and whose native route has at least three points (two segments) within 9 m.
        /// </summary>
        private IEnumerator FindRouteAroundObstacle(UnitEntityData a, JObject into, Action<Vector3?, float> found)
        {
            Vector3 ground = GroundOf(a);
            var tried = new JArray();
            into["candidates"] = tried;
            int blocked = 0, sampled = 0;
            foreach (float radius in new[] { 3f, 4f, 5f, 6f, 7f, 8f })
            {
                for (int step = 0; step < 16; step++)
                {
                    float angle = step * Mathf.PI / 8f;
                    Vector3 sample = ground + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    Vector3 candidate = Node(sample);
                    sampled++;
                    if ((candidate - sample).To2D().magnitude > 0.4f) continue; // not on the navmesh there
                    Vector3 reach = ObstacleAnalyzer.TraceAlongNavmesh(ground, candidate);
                    if ((reach - candidate).To2D().magnitude <= 0.3f) continue; // the straight line is open
                    blocked++;
                    if (tried.Count >= 16) continue;
                    var probe = new JObject();
                    yield return AimTo(a, candidate, 13f, probe, "p");
                    float[] route = product.AimPreviewRoute;
                    float? metres = product.AimRouteMetres;
                    yield return ReleaseAim();
                    int points = route == null ? 0 : route.Length / 3;
                    tried.Add(new JObject
                    {
                        ["radius"] = radius, ["step"] = step, ["point"] = new JArray(candidate.x, candidate.y, candidate.z), ["routePoints"] = points, ["routeMetres"] = metres,
                        ["label"] = (string)probe["p"]["label"],
                    });
                    if (points >= 3 && metres.HasValue && metres.Value <= 9f)
                    {
                        into["sampled"] = sampled;
                        into["straightLineBlocked"] = blocked;
                        found(candidate, metres.Value);
                        yield break;
                    }
                }
            }

            into["sampled"] = sampled;
            into["straightLineBlocked"] = blocked;
            found(null, 0f);
        }

        /// <summary>
        /// Turn-based combat, on A's turn: an unreachable point is refused with nothing spent; then an order to a point
        /// behind an obstacle is walked as its route's segments, along the previewed route, and climbs on arrival, within
        /// the quote.
        /// </summary>
        private IEnumerator AimAroundObstacle(UnitEntityData a, TurnController turn, Vector3? island, JObject combat)
        {
            float speed = a.CurrentSpeedMps;
            Select(a);
            yield return Seconds(0.5f);

            var unreachable = new JObject();
            combat["unreachable"] = unreachable;
            if (island.HasValue)
            {
                SetRemainingMetres(a, turn, 8f);
                float remaining = turn.GetRemainingTime();
                Vector3 at = a.Position;
                float? height = product.OwnedAltitude(a);
                yield return AimTo(a, island.Value, 13f, unreachable);
                yield return CommitAim(a, island.Value, 13f, unreachable);
                yield return Seconds(1f);
                unreachable["movementUnchanged"] = turn.GetRemainingTime() == remaining;
                unreachable["moved"] = (a.Position - at).To2D().magnitude;
                unreachable["heightUnchanged"] = product.OwnedAltitude(a) == height;
                Check("aim combat: an unreachable point was shown and refused as no route in turn-based combat, with nothing ordered or spent",
                    (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"] && ((string)unreachable["preview"]["label"] ?? "").Contains("no route")
                    && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["moveOrders"] == 0 && (bool)unreachable["movementUnchanged"] && (float)unreachable["moved"] < 0.05f
                    && (bool)unreachable["heightUnchanged"], unreachable);
            }
            else
            {
                Check("aim combat: an unreachable point was shown and refused as no route in turn-based combat, with nothing ordered or spent", false, unreachable);
            }

            var around = new JObject();
            combat["aroundObstacle"] = around;
            const string name = "aim combat: an order to a point behind an obstacle was walked as its route's segments, along the previewed route, and climbed on arrival within the quote";
            Vector3? point = null;
            float metres = 0f;
            yield return FindRouteAroundObstacle(a, around, (p, m) => { point = p; metres = m; });
            if (!point.HasValue)
            {
                Check(name, false, around);
                yield break;
            }

            float? from = product.OwnedAltitude(a);
            float to = (from ?? 0f) + 1f;
            float quote = metres + 1f;
            SetRemainingMetres(a, turn, quote + 0.001f);
            around["quoteMetres"] = quote;
            around["remainingMetresSet"] = turn.GetRemainingTime() * speed;
            yield return AimTo(a, point.Value, 13f, around);
            yield return Shot("a04-route-around-obstacle");
            float[] previewRoute = product.AimPreviewRoute;
            around["previewRoute"] = previewRoute == null ? null : new JArray(previewRoute);
            int previewPoints = previewRoute == null ? 0 : previewRoute.Length / 3;
            int segments = product.AimSegmentsIssued, superseded = product.AimOrdersSuperseded;
            float before = turn.GetRemainingTime();
            yield return CommitAim(a, point.Value, 13f, around);
            var track = new List<Vector3>();
            float lowest = float.MaxValue, highestWhileTravelling = 0f;
            for (float w = 0f; w < 25f && !((a.Position - point.Value).To2D().magnitude <= 0.3f && !a.View.MovementAgent.IsReallyMoving); w += 0.05f)
            {
                track.Add(a.Position);
                float h = product.OwnedAltitude(a) ?? 0f;
                lowest = Math.Min(lowest, h);
                if ((a.Position - point.Value).To2D().magnitude > 0.3f) highestWhileTravelling = Math.Max(highestWhileTravelling, h);
                yield return Seconds(0.05f);
            }

            for (float w = 0f; w < 5f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
            float spent = (before - turn.GetRemainingTime()) * speed;
            int walked = product.AimSegmentsIssued - segments;
            around["previewPoints"] = previewPoints;
            around["segmentsOrdered"] = walked;
            around["spentMetres"] = spent;
            around["remainingMetres"] = turn.GetRemainingTime() * speed;
            around["maxDeviationFromPreviewRoute"] = MaxDeviation(track, previewRoute);
            around["highestOwnedHeightWhileTravelling"] = highestWhileTravelling;
            around["arrival"] = Arrival(a, point.Value, to);
            around["lastOrder"] = product.AimLastOrder;
            around["legState"] = product.AimLegState;
            around["superseded"] = product.AimOrdersSuperseded - superseded;
            around["supersededBy"] = product.AimLastSuperseded;
            Check(name,
                previewPoints >= 3 && (bool)around["preview"]["allowed"] && (string)around["preview"]["sequence"] == "MoveThenClimb" && (int)around["commit"]["committed"] == 1
                && walked >= previewPoints - 1 && (float)around["maxDeviationFromPreviewRoute"] <= 0.3f && Math.Abs(highestWhileTravelling - (from ?? 0f)) < 0.01f
                && (float)around["arrival"]["horizontalFromPoint"] <= 0.3f && (bool)around["arrival"]["atHeight"]
                && spent <= quote + 0.01f && spent >= quote - 0.2f * Math.Max(1, previewPoints - 1) && (int)around["superseded"] == 0, around);
        }
    }
}
