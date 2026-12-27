using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 (S17-4), `s17-pad-passage`: the owner's pictured course given with the controller. In the tavern, out of
    /// combat, in the game's gamepad mode with destination controls on: a Wings flyer at 0.5 m beside the low inner doorway,
    /// flight mode opened with the open button, the game's own cursor steered by the left stick onto the back room, and
    /// Confirm. The gamepad order shares the mouse's commit and course launch (FlightAim's Commit with state.Pad), so it must
    /// be planned and carried as the mouse's `passage pictured` is: one order, the course done, the flyer within a metre of
    /// the point, no clearance refusal. The stick and the buttons are injected Rewired reads; no pointer, world point or
    /// Flight plan is supplied.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PadPassage(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected Rewired stick and button reads; the game's own cursor and ground hit" };
            stages.Add(new JObject { ["label"] = "pad-passage", ["record"] = record });
            PadMoves.Watch(a, harmony);
            record["buttonInjection"] = VirtualPad.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("padPassage", () => LandIfHeld(a, b)));
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("pad passage setup: tavern loaded", false, record); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backRoom = Floor("TV2");
            var selection = Kingmaker.UI._ConsoleUI.Models.UnitSelectionManager.Instance;
            bool linked = selection != null && selection.IsLinked(a);
            record["linkedBefore"] = linked;
            if (linked) selection.UnlinkUnit(a);

            // The pictured start: the nearest point beside the doorway where a takeoff fits (as the mouse's cell).
            var tries = new JArray();
            record["tries"] = tries;
            float? fromDoorway = null;
            foreach (float d in new[] { .8f, 1.2f, 1.6f, 2f, 2.5f })
            {
                Vector3 outside = doorway + (doorSide - doorway).normalized * d;
                if (Beneath(outside, doorway.y, out RaycastHit outsideHit)) outside = outsideHit.point;
                yield return WorldStart(a, outside, "pad passage");
                var up = Outcome(a, "ascend");
                tries.Add(d + ": " + (up?.Accepted == true ? "ok" : up?.Refusal));
                yield return Seconds(1.5f);
                if (product.OwnedAltitude(a).HasValue) { fromDoorway = d; break; }
            }
            record["fromDoorway"] = fromDoorway;
            InjectPadAxes();
            Select(a);
            Focus(a);
            yield return Seconds(.6f);
            bool ready = Game.Instance.IsControllerGamepad && product.GamepadAvailable && (string)record["buttonInjection"] == null
                && RewiredCursorController.Instance != null && product.DestinationControls && fromDoorway.HasValue && ReachedStep(a, .5f);
            record["gamepad"] = Game.Instance.IsControllerGamepad;
            Check("pad passage setup: the game's gamepad mode in the tavern, a Wings flyer at 0.5 m beside the low doorway, destination controls on",
                ready, record);
            if (!ready) yield break;

            yield return VirtualPad.Hold(PadOpen, .75f);
            yield return Frames(6);
            record["opened"] = product.GamepadModeOpen;
            var steer = new JObject();
            record["steer"] = steer;
            yield return SteerCursorTo(a, backRoom, steer);
            float[] aimed = product.AimGround;
            record["aimGround"] = aimed == null ? null : new JArray(aimed.Cast<object>().ToArray());
            record["aimToPoint"] = aimed == null ? -1f : new Vector2(aimed[0] - backRoom.x, aimed[2] - backRoom.z).magnitude;
            // In the back room: beyond the doorway on the back room's side (s17-h11: the game's cursor came to rest 0.89 m from the
            // lab's point, on the back room's floor).
            Vector3 aimPoint = aimed == null ? doorSide : new Vector3(aimed[0], aimed[1], aimed[2]);
            record["aimInBackRoom"] = aimed != null && (float)record["aimToPoint"] <= 1.5f
                && Vector3.Dot((aimPoint - doorway).To2D(), (backRoom - doorway).To2D()) > 0f
                && (aimPoint - doorSide).To2D().magnitude > (doorway - doorSide).To2D().magnitude;
            record["drawnLabel"] = product.AimLabel;
            record["drawnAllowed"] = product.AimAllowed;
            // The game's own cursor at the confirmation, on the floor, measured apart from Flight's snapped point (R13-F3).
            float[] XZ(Vector3 v) => new[] { v.x, v.z };
            Vector2 cursor = RewiredCursorController.CursorPos;
            Vector3? cursorGround = Physics.Raycast(Game.GetCamera().ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f)), out RaycastHit cursorHit, 200f, NativeProbe.GroundMask)
                ? cursorHit.point : (Vector3?)null;
            record["labPoint"] = new JArray(backRoom.x, backRoom.y, backRoom.z);
            record["cursorAtConfirm"] = cursor.ToString();
            record["cursorGround"] = cursorGround.HasValue ? new JArray(cursorGround.Value.x, cursorGround.Value.y, cursorGround.Value.z) : null;
            record["cursorToPoint"] = cursorGround.HasValue ? (cursorGround.Value - backRoom).To2D().magnitude : -1f;
            record["cursorToAim"] = cursorGround.HasValue && aimed != null ? (cursorGround.Value - aimPoint).To2D().magnitude : -1f;
            record["cursorInBackRoom"] = cursorGround.HasValue && DoorwayCrossing.InBackRoom(XZ(cursorGround.Value), XZ(doorSide), XZ(doorway), XZ(backRoom), 1.5f);
            int committed = product.AimOrdersCommitted, moves = PadMoves.Count;
            Vector3 start = a.Position;
            var path = new List<float[]>();
            var overheads = new List<float>();
            var walking = new List<bool>();
            float lowest = float.MaxValue;
            yield return VirtualPad.Press(PadOk);
            var seen = new JArray();
            record["messages"] = seen;
            yield return PlaytestSettle(a, 20f, seen, () =>
            {
                path.Add(XZ(a.Position));
                lowest = Math.Min(lowest, product.OwnedAltitude(a) ?? 0f);
                Vector3 feet = a.Position + Vector3.up * .05f;
                overheads.Add(Physics.Raycast(feet, Vector3.up, out RaycastHit above, 4f, NativeProbe.GroundMask) ? above.distance + .05f : -1f);
                walking.Add(!product.OwnedAltitude(a).HasValue);
            });
            float? lateral = DoorwayCrossing.Lateral(path, XZ(doorSide), XZ(doorway), XZ(backRoom));
            record["pathSamples"] = path.Count;
            record["crossingLateral"] = lateral;
            // Through the doorway: the line between the rooms crossed toward the back room, and the low lintel walked under
            // (s17-r14a: the lab's doorway point is an estimate; the flyer crossed its line 1.55-1.60 m from it).
            bool crossed = lateral.HasValue;
            bool lintel = DoorwayCrossing.UnderLowLintel(overheads, walking, 1.6f);
            float lowestOverhead = overheads.Where(o => o > 0f).DefaultIfEmpty(-1f).Min();
            record["crossedLine"] = crossed;
            record["underLowLintel"] = lintel;
            record["lowestOverhead"] = lowestOverhead;
            // The traversal's one rule, shared with the offline tests (R13-F3).
            record["throughDoorway"] = DoorwayCrossing.Traversal(path, overheads, walking, XZ(doorSide), XZ(doorway), XZ(backRoom));
            record["lowestOnTheWay"] = lowest == float.MaxValue ? -1f : lowest;
            record["committed"] = product.AimOrdersCommitted - committed;
            record["moves"] = PadMoves.Count - moves;
            record["message"] = product.PlayerMessage;
            record["stage"] = (string)product.Optional("LandWalkStage");
            record["passage"] = (string)product.Optional("PassageDecision");
            // As the mouse's cell: the rest from the ordered point (here, where the game's cursor aimed).
            record["rest"] = (a.Position - aimPoint).To2D().magnitude;
            record["restFromLabPoint"] = (a.Position - backRoom).To2D().magnitude;
            record["restFromCursor"] = cursorGround.HasValue ? (a.Position - cursorGround.Value).To2D().magnitude : -1f;
            record["moved"] = (a.Position - start).To2D().magnitude;
            record["height"] = product.OwnedAltitude(a);
            if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
            if (linked) selection.LinkUnit(a);
            // The aim must have reached the back room for the order to be the pictured one.
            CheckWhen((bool)record["aimInBackRoom"] && (bool)record["cursorInBackRoom"] && (bool)record["drawnAllowed"],
                "the stick brought the game's cursor onto the back room (the cursor's own floor point and Flight's point both there) and the order was allowed",
                "pad passage: a controller order beside the low doorway into the back room is carried as the mouse's pictured course (one order, through the doorway, the course done, within a metre, no clearance refusal)",
                () => (int)record["committed"] == 1 && (string)record["stage"] == "done" && (float)record["rest"] < 1f && (bool)record["throughDoorway"]
                    && !seen.Any(m => ((string)m).Contains("clearance")), record);
        }

        // The left stick moves the game's own cursor (Flight reads Rewired); a feedback loop holds it toward the point's place on
        // screen until the aimed ground is within 0.3 m of the point. The stick's screen directions are measured first (one
        // short nudge on each axis), so the loop does not assume the cursor's axis signs.
        private IEnumerator SteerCursorTo(UnitEntityData a, Vector3 point, JObject row)
        {
            Vector2 Cursor() => RewiredCursorController.CursorPos;
            Vector2 c0 = Cursor();
            PadAxes.Left = Vector2.right * .4f;
            yield return Frames(6);
            PadAxes.Left = Vector2.zero;
            yield return Frames(2);
            Vector2 c1 = Cursor();
            PadAxes.Left = Vector2.up * .4f;
            yield return Frames(6);
            PadAxes.Left = Vector2.zero;
            yield return Frames(2);
            Vector2 c2 = Cursor();
            float sx = Math.Sign(c1.x - c0.x), sy = Math.Sign(c2.y - c1.y);
            row["signs"] = new JArray(sx, sy);
            row["cursorStart"] = c0.ToString();
            if (sx == 0f || sy == 0f) { row["result"] = "the stick did not move the cursor"; yield break; }
            int frames = 0;
            float best = float.MaxValue;
            for (; frames < 400; frames++)
            {
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(point);
                Vector2 delta = new Vector2(screen.x, screen.y) - Cursor();
                float[] ground = product.AimGround;
                float off = ground == null ? float.MaxValue : new Vector2(ground[0] - point.x, ground[2] - point.z).magnitude;
                best = Math.Min(best, off);
                if (off <= .3f || (ground == null && delta.magnitude < 4f)) break;
                float speed = Mathf.Clamp(delta.magnitude / 200f, .12f, .6f);
                Vector2 dir = delta.normalized * speed;
                PadAxes.Left = new Vector2(dir.x * sx, dir.y * sy);
                yield return null;
            }
            PadAxes.Left = Vector2.zero;
            yield return Seconds(.65f);
            row["frames"] = frames;
            row["closest"] = best == float.MaxValue ? -1f : best;
            row["cursorEnd"] = Cursor().ToString();
        }
    }
}
