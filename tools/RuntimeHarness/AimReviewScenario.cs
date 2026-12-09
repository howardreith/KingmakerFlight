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

        /// <summary>What the area's navmesh offers for the route cases, found once out of combat.</summary>
        private sealed class AimTerrain
        {
            /// <summary>A point of the flyer's own navmesh graph in a region that does not connect to the flyer's, if the area has one.</summary>
            public Vector3? NaturalIsland;

            /// <summary>Pairs of navmesh points on either side of a gap in the navmesh (a natural obstacle), nearest first.</summary>
            public readonly List<KeyValuePair<Vector3, Vector3>> GapPairs = new List<KeyValuePair<Vector3, Vector3>>();

            /// <summary>The chosen pair: the flyer stands at Start, and its native route to Target bends around the obstacle.</summary>
            public bool PairChosen;
            public Vector3 Start, Target;

            /// <summary>Navmesh nodes the harness made unwalkable (test setup), to be restored.</summary>
            public readonly List<GraphNode> Blocked = new List<GraphNode>();
        }

        private static bool OnNavmesh(Vector3 sample) => (Node(sample) - sample).To2D().magnitude <= 0.35f;

        private void RestoreNavmesh(AimTerrain terrain)
        {
            if (terrain.Blocked.Count == 0) return;
            foreach (GraphNode node in terrain.Blocked) node.Walkable = true;
            terrain.Blocked.Clear();
            AstarPath.active.FloodFill();
        }

        /// <summary>
        /// The navmesh around the flyer: its graphs and their connected regions, a point of another region of the flyer's own
        /// graph (if any), and gaps in the navmesh along 24 rays (a point before each gap and one after it, with the game's
        /// own path between them).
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
            GraphNode other = null;
            float best = float.MaxValue;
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
                        if (node.GraphIndex != graphIndex || node.Area == area) return true;
                        float distance = ((Vector3)node.position - ground).To2D().magnitude;
                        if (distance < best)
                        {
                            best = distance;
                            other = node;
                        }

                        return true;
                    });
                    graphs.Add(new JObject { ["index"] = index, ["type"] = graph.GetType().Name, ["walkableNodes"] = nodes, ["regions"] = regions.Count });
                }

                index++;
            }

            survey["graphs"] = graphs;
            survey["ownGraph"] = graphIndex;
            survey["ownRegion"] = area;
            if (other != null)
            {
                terrain.NaturalIsland = (Vector3)other.position;
                survey["naturalIsland"] = new JObject { ["distance"] = best, ["region"] = other.Area };
            }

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
                        if (t < 3.5f) break;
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
            foreach (KeyValuePair<float, KeyValuePair<Vector3, Vector3>> entry in found.OrderBy(f => f.Key).Take(8))
            {
                Vector3 from = entry.Value.Key, to = entry.Value.Value;
                ABPath path = ABPath.Construct(from, to, null);
                AstarPath.StartPath(path, false);
                int frames = 0;
                for (; frames < 120 && path.CompleteState == PathCompleteState.NotCalculated; frames++) yield return null;
                bool complete = path.CompleteState == PathCompleteState.Complete && !path.error && path.vectorPath != null && path.vectorPath.Count >= 2;
                float endOff = complete ? (path.vectorPath[path.vectorPath.Count - 1] - to).To2D().magnitude : -1f;
                float traceOff = (ObstacleAnalyzer.TraceAlongNavmesh(from, to) - to).To2D().magnitude;
                gaps.Add(new JObject
                {
                    ["distance"] = entry.Key, ["before"] = new JArray(from.x, from.y, from.z), ["after"] = new JArray(to.x, to.y, to.z), ["straight"] = (to - from).To2D().magnitude,
                    ["pathState"] = path.CompleteState.ToString(), ["pathEndsAtPoint"] = complete && endOff <= 0.3f, ["straightTraceStopsShortBy"] = traceOff,
                });
                if (complete && endOff <= 0.3f) terrain.GapPairs.Add(entry.Value);
            }

            survey["gapsFound"] = found.Count;
            survey["gapsWithARouteAround"] = terrain.GapPairs.Count;
        }

        /// <summary>
        /// Test setup when the area's navmesh is one connected region: walls off the navmesh triangle at a point near the
        /// flyer (its neighbours made unwalkable, the game's own flood fill run), so the point is in a region of its own.
        /// </summary>
        private Vector3? MakeIsland(UnitEntityData a, Vector3 direction, AimTerrain terrain, JObject into)
        {
            Vector3 ground = GroundOf(a);
            GraphNode own = ObstacleAnalyzer.GetNearestNode(ground).node;
            foreach (float distance in new[] { 6f, 8f, 10f, 12f, 5f, 4f })
            {
                Vector3 sample = ground + direction * distance;
                if (!OnNavmesh(sample)) continue;
                GraphNode node = ObstacleAnalyzer.GetNearestNode(sample).node;
                if (node == null || ReferenceEquals(node, own)) continue;
                var neighbours = new List<GraphNode>();
                node.GetConnections(n => { if (n != null && n.Walkable) neighbours.Add(n); });
                if (neighbours.Count == 0 || neighbours.Any(n => ReferenceEquals(n, own))) continue;
                foreach (GraphNode neighbour in neighbours)
                {
                    neighbour.Walkable = false;
                    terrain.Blocked.Add(neighbour);
                }

                AstarPath.active.FloodFill();
                Vector3 point = (Vector3)node.position;
                into["island"] = new JObject
                {
                    ["kind"] = "test setup: the navmesh triangle at this point walled off (its " + neighbours.Count + " neighbours made unwalkable, the game's flood fill run)",
                    ["distance"] = (point - ground).To2D().magnitude, ["region"] = node.Area, ["flyerRegion"] = own.Area,
                    ["pinSnapsWithin"] = (Node(point) - point).To2D().magnitude,
                };
                return node.Area != own.Area ? point : (Vector3?)null;
            }

            into["island"] = "no navmesh triangle near the flyer could be walled off";
            return null;
        }

        /// <summary>
        /// Out of combat: a point in a navmesh region that does not connect to the flyer's is shown refused ("no route") and
        /// the click orders nothing; the next order, to a reachable point, is carried out.
        /// </summary>
        private IEnumerator AimUnreachable(UnitEntityData a, Vector3 direction, JObject record, AimTerrain terrain)
        {
            const string name = "aim route: a point in a navmesh region that does not connect to A's was shown and refused as no route, with nothing ordered; the next order, to a reachable point, was carried out";
            var unreachable = new JObject();
            record["unreachable"] = unreachable;
            Select(a);
            yield return Seconds(0.5f);
            Vector3? island = terrain.NaturalIsland;
            if (island.HasValue) unreachable["island"] = "a region of the area's own navmesh that does not connect to A's";
            else island = MakeIsland(a, direction, terrain, unreachable);
            if (!island.HasValue)
            {
                RestoreNavmesh(terrain);
                Check(name, false, unreachable);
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
            RestoreNavmesh(terrain);
            yield return Frames(3);
            Vector3 valid = Node(GroundOf(a) - direction * 3f);
            var then = new JObject();
            unreachable["thenValid"] = then;
            yield return AimTo(a, valid, 53f, then);
            yield return CommitAim(a, valid, 53f, then);
            yield return WaitArrived(a, valid, 15f);
            yield return Seconds(1.5f);
            then["arrived"] = Arrival(a, valid, 5f);
            bool refusedAsNoRoute = (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"] && ((string)unreachable["preview"]["label"] ?? "").Contains("no route")
                && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["commit"]["committed"] == 0 && ((string)unreachable["commit"]["lastOrder"] ?? "").Contains("no route")
                && (int)unreachable["moveOrders"] == 0 && (float)unreachable["moved"] < 0.05f && (long)unreachable["events"] == 0 && (bool)unreachable["measuredAt3"] && !(bool)unreachable["legPending"];
            Check(name, refusedAsNoRoute && (bool)then["preview"]["allowed"] && (int)then["commit"]["committed"] == 1 && (bool)then["arrived"]["atPoint"] && (bool)then["arrived"]["atHeight"], unreachable);
            if (ReachedStep(a, 5f)) yield return HeightOnly(a, -53f);
        }

        /// <summary>
        /// Out of combat, before the fight: flies the flyer (the product's own move order) to a point before a natural gap in
        /// the navmesh from which its previewed route to the point after the gap has at least three points within 6.5 m.
        /// </summary>
        private IEnumerator GoToObstacle(UnitEntityData a, JObject record, AimTerrain terrain)
        {
            var approach = new JArray();
            record["obstacleApproach"] = approach;
            foreach (KeyValuePair<Vector3, Vector3> pair in terrain.GapPairs.Take(3))
            {
                var attempt = new JObject();
                approach.Add(attempt);
                yield return AimTo(a, pair.Key, 0f, attempt, "fly");
                yield return CommitAim(a, pair.Key, 0f, attempt, "flyCommit");
                yield return WaitArrived(a, pair.Key, 40f);
                yield return Seconds(1f);
                attempt["fromStart"] = (a.Position - pair.Key).To2D().magnitude;
                if ((a.Position - pair.Key).To2D().magnitude > 0.6f) continue;
                yield return AimTo(a, pair.Value, 13f, attempt, "probe");
                float[] route = product.AimPreviewRoute;
                float? metres = product.AimRouteMetres;
                yield return ReleaseAim();
                attempt["routePoints"] = route == null ? 0 : route.Length / 3;
                attempt["routeMetres"] = metres;
                if (route != null && route.Length / 3 >= 3 && metres.HasValue && metres.Value <= 6.5f)
                {
                    terrain.PairChosen = true;
                    terrain.Start = pair.Key;
                    terrain.Target = pair.Value;
                    attempt["chosen"] = true;
                    yield break;
                }
            }
        }

        /// <summary>
        /// Test setup when no natural gap serves: one navmesh triangle between the flyer and a point 5 m away is made
        /// unwalkable (the game's own flood fill run), so the native route to that point has to go around it.
        /// </summary>
        private Vector3? MakeObstacle(UnitEntityData a, AimTerrain terrain, JObject into)
        {
            Vector3 ground = GroundOf(a);
            GraphNode own = ObstacleAnalyzer.GetNearestNode(ground).node;
            var tried = new JArray();
            into["obstacleSetup"] = tried;
            foreach (float reach in new[] { 5f, 6f, 7f, 4f })
            {
                for (int step = 0; step < 16; step++)
                {
                    float angle = step * Mathf.PI / 8f;
                    var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    bool open = true;
                    for (float t = 0.5f; t <= reach + 1f && open; t += 0.5f) open = OnNavmesh(ground + direction * t);
                    if (!open) continue;
                    Vector3 target = Node(ground + direction * reach);
                    GraphNode end = ObstacleAnalyzer.GetNearestNode(target).node;
                    GraphNode middle = ObstacleAnalyzer.GetNearestNode(ground + direction * (reach / 2f)).node;
                    if (middle == null || end == null || ReferenceEquals(middle, own) || ReferenceEquals(middle, end)) continue;
                    middle.Walkable = false;
                    terrain.Blocked.Add(middle);
                    AstarPath.active.FloodFill();
                    bool sameRegion = own.Area == end.Area;
                    tried.Add(new JObject { ["reach"] = reach, ["step"] = step, ["targetStillConnected"] = sameRegion });
                    if (sameRegion)
                    {
                        into["obstacle"] = "test setup: the navmesh triangle half-way to the point made unwalkable (the game's flood fill run); the area's navmesh has no gap that served";
                        return target;
                    }

                    RestoreNavmesh(terrain);
                }
            }

            return null;
        }

        /// <summary>
        /// Turn-based combat, on A's turn: an unreachable point is refused with nothing spent; then an order to a point
        /// behind an obstacle is walked as its route's segments, along the previewed route, and climbs on arrival, within
        /// the quote.
        /// </summary>
        private IEnumerator AimAroundObstacle(UnitEntityData a, TurnController turn, Vector3 direction, AimTerrain terrain, JObject combat)
        {
            float speed = a.CurrentSpeedMps;
            Select(a);
            yield return Seconds(0.5f);

            const string unreachableName = "aim combat: an unreachable point was shown and refused as no route in turn-based combat, with nothing ordered or spent";
            var unreachable = new JObject();
            combat["unreachable"] = unreachable;
            Vector3? island = terrain.NaturalIsland;
            if (island.HasValue) unreachable["island"] = "a region of the area's own navmesh that does not connect to A's";
            else island = MakeIsland(a, direction, terrain, unreachable);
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
                RestoreNavmesh(terrain);
                yield return Frames(3);
                Check(unreachableName,
                    (bool)unreachable["preview"]["active"] && !(bool)unreachable["preview"]["allowed"] && ((string)unreachable["preview"]["label"] ?? "").Contains("no route")
                    && (int)unreachable["commit"]["refused"] == 1 && (int)unreachable["moveOrders"] == 0 && (bool)unreachable["movementUnchanged"] && (float)unreachable["moved"] < 0.05f
                    && (bool)unreachable["heightUnchanged"], unreachable);
            }
            else
            {
                RestoreNavmesh(terrain);
                Check(unreachableName, false, unreachable);
            }

            const string name = "aim combat: an order to a point behind an obstacle was walked as its route's segments, along the previewed route, and climbed on arrival within the quote";
            var around = new JObject();
            combat["aroundObstacle"] = around;
            Vector3? point = null;
            if (terrain.PairChosen)
            {
                point = terrain.Target;
                around["obstacle"] = "a natural gap in the area's navmesh";
            }
            else
            {
                point = MakeObstacle(a, terrain, around);
            }

            if (!point.HasValue)
            {
                RestoreNavmesh(terrain);
                Check(name, false, around);
                yield break;
            }

            // The route as the product previews it (the budget set generously first), then exactly the quote left.
            SetRemainingMetres(a, turn, 12f);
            yield return AimTo(a, point.Value, 13f, around, "routeOnly");
            float metres = product.AimRouteMetres ?? 0f;
            yield return ReleaseAim();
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
            float highestWhileTravelling = 0f;
            for (float w = 0f; w < 25f && !((a.Position - point.Value).To2D().magnitude <= 0.3f && !a.View.MovementAgent.IsReallyMoving); w += 0.05f)
            {
                track.Add(a.Position);
                if ((a.Position - point.Value).To2D().magnitude > 0.3f) highestWhileTravelling = Math.Max(highestWhileTravelling, product.OwnedAltitude(a) ?? 0f);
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
            RestoreNavmesh(terrain);
            Check(name,
                previewPoints >= 3 && (bool)around["preview"]["allowed"] && (string)around["preview"]["sequence"] == "MoveThenClimb" && (int)around["commit"]["committed"] == 1
                && walked >= previewPoints - 1 && (float)around["maxDeviationFromPreviewRoute"] <= 0.3f && Math.Abs(highestWhileTravelling - (from ?? 0f)) < 0.01f
                && (float)around["arrival"]["horizontalFromPoint"] <= 0.3f && (bool)around["arrival"]["atHeight"]
                && spent <= quote + 0.01f && spent >= quote - 0.2f * Math.Max(1, previewPoints - 1) && (int)around["superseded"] == 0, around);
        }
    }
}
