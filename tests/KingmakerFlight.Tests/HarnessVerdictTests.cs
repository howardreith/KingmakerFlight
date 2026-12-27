using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The harness's rules for the moving landing's ledger (<see cref="MovingLandLedger"/>, Codex round 14, R13-F1) and for the
    /// disable cell's paced order and teleport pin (<see cref="DisableVerdicts"/>, R13-F2): a valid record passes and each
    /// missing or wrong observation fails.
    /// </summary>
    public static class HarnessVerdictTests
    {
        private const string Glide = "walked=2.3000 route=5.8000 base=7.8000 extra=2.0000 charged=0.7500 arrivalWalk=0.0000 bends=0.0000 p=1.0000 v=1.0000 residual=0.0000 outcome=reconciled";
        private const string Land = "vertical=land quote=1.7500 charged=1.7500 height=0.0000 outcome=arrived";

        // The walk 2.3, the glide's earned height 0.75 and the landing 1.75: 4.8 in all.
        private static List<string> Problems(params string[] lines) => MovingLandLedger.Judge(lines, 2.3f, 1.75f, 4.8f);

        public static void TheMovingLandingsTwoAccountsReconcile()
        {
            Assert.True(Problems(Glide, Land).Count == 0, "the glide's and the landing's accounts reconcile: " + string.Join("; ", Problems(Glide, Land)));
            Assert.True(Problems(Land).Count > 0, "a missing glide account");
            Assert.True(Problems(Glide, Glide, Land).Count > 0, "a duplicate glide account");
            Assert.True(Problems(Glide).Count > 0, "a missing landing account");
            Assert.True(Problems(Land, Glide).Count > 0, "the landing settled first");
            Assert.True(Problems(Glide.Replace("residual=0.0000", "residual=0.0400"), Land).Count > 0, "a nonzero residual");
            Assert.True(MovingLandLedger.Judge(new[] { Glide, Land }, 2.3f, 1.75f, 4.9f).Count > 0, "a 0.10 m unexplained debit");
            Assert.True(MovingLandLedger.Judge(new[] { Glide, Land }, 2.4f, 1.75f, 4.9f).Count > 0, "a walk the glide did not account for");
            Assert.True(Problems(Glide, Land.Replace("charged=1.7500", "charged=1.8500")).Count > 0, "a landing charged above its shown price");
            Assert.True(Problems(Glide, Land, "vertical=altitude quote=1.0000 charged=1.0000 height=2.0000 outcome=arrived").Count > 0, "another settlement");
            Assert.True(float.IsNaN(MovingLandLedger.Field(Land, "walked")) && MovingLandLedger.Field(Glide, "walked") == 2.3f, "fields by key");
        }

        private static DisableVerdicts.Recovery Recovered() => new DisableVerdicts.Recovery
        {
            ActiveWhenDisabled = false, ActiveAfter = true, LandedAfter = .1f, MovedWhileDisabled = 0f, TakeoffAccepted = true, TakeoffHeight = .5f,
        };

        public static void TheDisabledPacedOrderEndsAndFlightRecovers()
        {
            // The order's point 2 m to the side (x = -2); the opponent ahead (+z).
            float[] order = { -2f, 0f }, at = { -.5f, 0f };
            List<float[]> Path(params float[][] legs)
            {
                // 0.1 s samples along straight legs between the given points, starting where Flight was disabled.
                var path = new List<float[]>();
                float[] from = at;
                foreach (float[] to in legs)
                {
                    for (int i = 1; i <= 10; i++)
                        path.Add(new[] { from[0] + (to[0] - from[0]) * i / 10f, from[1] + (to[1] - from[1]) * i / 10f });
                    from = to;
                }
                return path;
            }
            List<string> P(DisableVerdicts.Recovery r, float before, float after, List<float[]> path, int legs, params string[] commands) =>
                DisableVerdicts.PacedOrder(r, before, after, order, at, path, legs, commands);
            var still = Path(at);
            Assert.True(P(Recovered(), .64f, -1f, still, 0).Count == 0, "the paced order ends, the override goes, a takeoff works");
            Assert.True(P(Recovered(), .64f, -1f, Path(new[] { -.4f, 2.3f }), 0, "UnitAttack").Count == 0,
                "interrupted, then the game's own attack walks it 2.3 m toward the opponent");
            Assert.True(P(Recovered(), .64f, -1f, Path(new[] { -1.9f, 0f }, new[] { -.4f, 2.3f }), 0, "UnitAttack").Count > 0,
                "the order runs on toward its point before an unrelated attack moves the flyer away (net progress negative)");
            Assert.True(P(Recovered(), .64f, -1f, null, 0).Count > 0, "no sampled interval: no cancellation shown");
            Assert.True(P(Recovered(), -1f, -1f, still, 0).Count > 0, "no override before");
            Assert.True(P(Recovered(), .64f, .64f, still, 0).Count > 0, "the override left");
            Assert.True(P(Recovered(), .64f, -1f, Path(new[] { -1.9f, 0f }), 0).Count > 0, "the order ran on to its point after disabling");
            Assert.True(P(Recovered(), .64f, -1f, still, 1).Count > 0, "a flight leg left");
            Assert.True(P(Recovered(), .64f, -1f, still, 0, "UnitAttack", "UnitMoveTo").Count > 0, "a move command at some sample");
            var grounded = Recovered(); grounded.TakeoffAccepted = false;
            Assert.True(P(grounded, .64f, -1f, still, 0).Count > 0, "no takeoff after enabling");
            var low = Recovered(); low.TakeoffHeight = null;
            Assert.True(P(low, .64f, -1f, still, 0).Count > 0, "a takeoff that never got up");
        }

        public static void TheDisabledPinIsGoneAndAnUnpinnedCastArrives()
        {
            const string pinnedState = "Flight Tester|6.22|(-8.92, 0.70, -1.68)|16.24|5.73|pinned";
            const string pointer = "Flight Tester|1.50|(-8.92, 0.70, -1.68)|16.24|3.00|pointer";
            DisableVerdicts.Cast Arrived() => new DisableVerdicts.Cast { Casts = 1, Result = "Success", Offset = .02f, AboveFloor = .5f, Owned = .5f };
            List<string> P(string atDisable, string whileDisabled, string afterEnable, DisableVerdicts.Cast cast) =>
                DisableVerdicts.TeleportPin(Recovered(), atDisable, 6.22f, whileDisabled, afterEnable, .5f, cast);
            Assert.True(P(pinnedState, null, null, Arrived()).Count == 0, "pinned, gone while disabled and after, the cast at 0.5 m");
            Assert.True(P(pointer, null, null, Arrived()).Count > 0, "an aim height that was never pinned");
            Assert.True(P(pinnedState, pinnedState, null, Arrived()).Count > 0, "the pin survived the disable");
            Assert.True(P(pinnedState, null, pinnedState, Arrived()).Count > 0, "a pin after enabling");
            Assert.True(P(pinnedState, null, null, new DisableVerdicts.Cast { Casts = 0, Result = "Fail", Offset = 3f, AboveFloor = .5f, Owned = .5f }).Count > 0,
                "a failed cast with the altitude unchanged");
            Assert.True(P(pinnedState, null, null, new DisableVerdicts.Cast { Casts = 1, Result = "Success", Offset = 3f, AboveFloor = .5f, Owned = .5f }).Count > 0,
                "a cast that did not reach its point");
            Assert.True(P(pinnedState, null, null, new DisableVerdicts.Cast { Casts = 1, Result = "Success", Offset = .02f, AboveFloor = 6.22f, Owned = 6.22f }).Count > 0,
                "arrived at the pinned height");
            Assert.True(P(pinnedState, null, null, null).Count > 0, "no cast");
        }

        public static void ThePadPassageNeedsTheCursorInTheBackRoomAndACrossingOfTheDoorway()
        {
            float[] doorSide = { 0f, -2f }, doorway = { 0f, 0f }, backRoom = { 0f, 2f };
            Assert.True(DoorwayCrossing.InBackRoom(new[] { .3f, 1.8f }, doorSide, doorway, backRoom, 1.5f), "a cursor in the back room");
            Assert.True(!DoorwayCrossing.InBackRoom(new[] { 0f, -.4f }, doorSide, doorway, backRoom, 1.5f), "a cursor that missed (the door side)");
            Assert.True(!DoorwayCrossing.InBackRoom(new[] { 4f, 2f }, doorSide, doorway, backRoom, 1.5f), "a cursor beyond the line but far from the point");
            var through = new List<float[]> { new[] { 0f, -1.5f }, new[] { .1f, -.3f }, new[] { .1f, .4f }, new[] { 0f, 1.9f } };
            Assert.True(DoorwayCrossing.ThroughTheDoorway(through, doorSide, doorway, backRoom) && DoorwayCrossing.Lateral(through, doorSide, doorway, backRoom) < .2f, "through the doorway");
            var round = new List<float[]> { new[] { 0f, -1.5f }, new[] { 3f, -1f }, new[] { 3f, 1f }, new[] { 0f, 1.9f } };
            Assert.True(!DoorwayCrossing.ThroughTheDoorway(round, doorSide, doorway, backRoom), "round by another opening, ending at the same place");
            var never = new List<float[]> { new[] { 0f, 1.2f }, new[] { 0f, 1.9f } };
            Assert.True(DoorwayCrossing.Lateral(never, doorSide, doorway, backRoom) == null && !DoorwayCrossing.ThroughTheDoorway(never, doorSide, doorway, backRoom), "no crossing");
            // The cell's traversal rule (R13-F3): the crossing, and a low lintel walked under at it.
            List<float[]> P(params float[][] p) => new List<float[]>(p);
            var throughPath = P(new[] { 0f, -1.5f }, new[] { 0f, -.4f }, new[] { 0f, .3f }, new[] { 0f, 1.9f });
            var roundPath = P(new[] { 0f, -1.5f }, new[] { 3f, -1f }, new[] { 3f, 1f }, new[] { 0f, 1.9f });
            var lintelAtDoor = new List<float> { -1f, 1.1f, 1.12f, -1f };
            var onFoot = new List<bool> { false, true, true, true };
            Assert.True(DoorwayCrossing.Traversal(throughPath, lintelAtDoor, onFoot, doorSide, doorway, backRoom), "a valid traversal");
            Assert.True(!DoorwayCrossing.Traversal(roundPath, new List<float> { 1.1f, -1f, -1f, -1f }, new List<bool> { true, true, true, true }, doorSide, doorway, backRoom),
                "round the opening, with a low grounded overhead elsewhere (at the start)");
            Assert.True(!DoorwayCrossing.Traversal(roundPath, lintelAtDoor, onFoot, doorSide, doorway, backRoom),
                "round the opening 3 m sideways, with the very observations of the valid traversal (Codex round 16)");
            Assert.True(!DoorwayCrossing.Traversal(P(new[] { 0f, 1.2f }, new[] { 0f, 1.9f }), new List<float> { 1.1f, 1.1f }, new List<bool> { true, true }, doorSide, doorway, backRoom),
                "no crossing");
            Assert.True(!DoorwayCrossing.Traversal(throughPath, new List<float> { -1f, -1f, -1f, -1f }, onFoot, doorSide, doorway, backRoom),
                "no lintel observed (unshown)");
            Assert.True(!DoorwayCrossing.Traversal(throughPath, lintelAtDoor, new List<bool> { false, false, false, true }, doorSide, doorway, backRoom),
                "under the lintel only while airborne");
            // The doorway observed by its lintel: walked under an overhead of 1.6 m or less, between the two rooms.
            var overheads = new List<float> { -1f, 2.9f, 1.1f, 1.12f, -1f };
            var walking = new List<bool> { false, false, true, true, true };
            Assert.True(DoorwayCrossing.UnderLowLintel(overheads, walking, 1.6f), "walked under the low lintel");
            Assert.True(!DoorwayCrossing.UnderLowLintel(new List<float> { -1f, 2.9f, 2.8f, -1f }, new List<bool> { false, true, true, true }, 1.6f), "round by a high opening");
            Assert.True(!DoorwayCrossing.UnderLowLintel(overheads, new List<bool> { false, false, false, false, true }, 1.6f), "under the lintel only while airborne");
        }
    }
}
