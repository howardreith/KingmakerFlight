using System;
using System.IO;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FlightSnapshotTests
    {
        private static FlightSnapshot Flyer(string unit, string reference) => new FlightSnapshot
        {
            Unit = unit, Area = "area", Part = "part", Scene = "map/support", Surface = "floor",
            Source = "red", Reference = reference, EndTicks = long.MaxValue,
            X = 20.25f, Y = 1.408f, Z = 10.75f, Height = 2.5f, Radius = .5f
        };

        private static byte[] Save(params FlightSnapshot[] rows) => FlightSnapshot.Encode(rows, "header", "player", "party");
        private static bool Reject(byte[] data, string header = "header", string player = "player", string party = "party")
        {
            try { FlightSnapshot.Decode(data, header, player, party, new AltitudeLimits(.5f, 9f)); return false; }
            catch (InvalidDataException) { return true; }
        }

        private sealed class Body : IFlightBody
        {
            public Body(string id) { Id = id; }
            public string Id { get; }
            public bool Exists => true;
            public bool CanPlace { get; set; } = true;
            public bool NativeWriterActive => false;
            public float Carrier, Y = 1.4f;
            public bool Unreadable;
            public float NativeHeight => Unreadable ? throw new IOException() : Carrier;
            public void WriteCarrier(float metres) => Carrier = metres;
            public void Place() => Y = 1.4f + Carrier;
        }

        private static FlightCapture Capture(FlightController controller, Body b) =>
            new FlightCapture(controller.Find(b.Id), 0, b.Y, 0, b.NativeHeight);

        private static void Refused(Action operation, string label)
        {
            bool rejected = false;
            try { operation(); }
            catch (InvalidDataException) { rejected = true; }
            Assert.True(rejected, label);
        }

        public static void DisableProtectsTheSlotUntilBothCarrierAndPositionAreGrounded()
        {
            foreach (var reason in new[] { ReleaseReason.Disabled, ReleaseReason.Unloaded })
            foreach (bool readFailure in new[] { false, true })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var unit = new Body("A");
                Assert.True(FlightCapture.MaySave(c, false), "inactive session");
                Assert.Null(c.TryTakeOff(unit, 2.5f, "red"), "takeoff");
                var pending = Capture(c, unit);
                Assert.True(FlightCapture.MaySave(c, true), "initial admission");
                unit.Unreadable = readFailure;
                unit.CanPlace = readFailure;
                Assert.True(c.ReleaseAll(reason) == 1 && c.PendingReleaseCount == 1, "unfinished release");
                Assert.True(Math.Abs(unit.Y - 3.9f) < .001f &&
                    (readFailure ? unit.Carrier > 2.49f : unit.Carrier == 0), "unsafe native representation");
                Assert.True(!FlightCapture.MaySave(c, false) && !FlightCapture.MaySave(c, true), "pending, even if re-enabled");
                Refused(pending.RequireCurrent, "operation in progress");
                unit.Unreadable = false;
                unit.CanPlace = true;
                c.Tick();
                Assert.True(unit.Carrier == 0 && unit.Y == 1.4f && c.OwnedCount == 0 &&
                    FlightCapture.MaySave(c, false), "first successful retry permits an ordinary save");
                Refused(pending.RequireCurrent, "old operation remains invalid");
            }
        }

        public static void ProjectionUsesTheCurrentThreeDimensionalPositionOnEveryCopy()
        {
            var c = new FlightController(new AltitudeLimits(.5f, 9));
            var unit = new Body("A");
            Assert.Null(c.TryTakeOff(unit, 2.5f, "red"), "takeoff");
            unit.Y += .024f; // legitimate contact lift relative to the reference floor
            var saved = Capture(c, unit);
            void Match(float x, float y, float z) => saved.Validate(x, y, z, unit.Carrier);
            Match(.05f, unit.Y, 0);
            Match(.03f, unit.Y + .049f, .04f);
            Match(0, unit.Y, 0);
            Refused(() => Match(0, unit.Y + 6, 0), "conflicting second representation upstairs");
            Refused(() => Match(0, unit.Y - 6, 0), "downstairs");
            Refused(() => Match(.04f, unit.Y, .04f), "radial drift");
            Refused(() => Match(.06f, unit.Y, 0), "single axis");
            Refused(() => Match(0, unit.Y - .051f, 0), "vertical drift");
            foreach (float v in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity })
            {
                Refused(() => Match(v, unit.Y, 0), "nonfinite X");
                Refused(() => Match(0, v, 0), "nonfinite Y");
                Refused(() => Match(0, unit.Y, v), "nonfinite Z");
            }
        }

        public static void AnInvalidPartyMemberCannotReplaceTheLastGoodSlot()
        {
            foreach (bool reacquire in new[] { false, true })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var a = new Body("A");
                var b = new Body("B");
                Assert.Null(c.TryTakeOff(a, 2.5f, "red-A"), "A");
                Assert.Null(c.TryTakeOff(b, 2.5f, "red-B"), "B");
                var operations = new WriteOperations<object, FlightCapture[]>();
                using (var destination = new MemoryStream())
                {
                    string Hash() => FlightSnapshot.Digest(Convert.ToBase64String(destination.ToArray()));
                    FlightSnapshot ReadSlot() => FlightSnapshot.Decode(destination.ToArray(), "header", "player", "party",
                        c.Limits)[0];
                    object Begin(params FlightCapture[] captures)
                    {
                        var saver = new object();
                        operations.Prepare(saver, captures);
                        operations.Start(saver, captures);
                        return saver;
                    }

                    void Replace(object saver, params FlightSnapshot[] party)
                    {
                        Assert.True(operations.Consume(saver, captures =>
                        {
                            var staged = Save(party);
                            foreach (var row in captures) row.RequireCurrent();
                            destination.SetLength(0);
                            destination.Write(staged, 0, staged.Length);
                        }), "one commit attempt");
                    }

                    var first = Capture(c, a);
                    var other = Capture(c, b);
                    Replace(Begin(other), Flyer("B", "13"));
                    string original = Hash();
                    var pending = Begin(first, other);
                    first.Validate(0, a.Y, 0, a.Carrier);
                    if (reacquire)
                    {
                        Assert.True(c.Land(a), "retire old flight");
                        Assert.Null(c.TryTakeOff(a, 2.5f, "red-A"), "new flight on same unit");
                    }
                    else c.ObserveCarrierWrite(a.Id, a.Carrier);
                    other.Validate(0, b.Y, 0, b.Carrier);
                    Refused(() => Replace(pending, Flyer("A", "12"), Flyer("B", "13")), "one invalidated member rejects the entire publication");
                    Assert.True(!operations.Consume(pending, x => destination.SetLength(0)) &&
                        Hash() == original && ReadSlot().Unit == "B" && ReadSlot().Reference == "13", "previous slot survived and reloaded");
                    if (!reacquire)
                    {
                        float originalHeight = a.Carrier;
                        c.Tick();
                        Assert.True(c.Find(a.Id) == null && a.Carrier == originalHeight, "foreign writer untouched");
                    }
                    Replace(Begin(Capture(c, b)), Flyer("B", "28"));
                    Assert.True(Hash() != original && ReadSlot().Unit == "B" && ReadSlot().Reference == "28", "next operation replaces the same slot");
                }
            }
        }

        public static void RepeatedAndFailedArchiveCallbacksCannotLeakIntoAnotherWrite()
        {
            var jobs = new WriteOperations<object, FlightSnapshot>();
            var slotA = new object();
            var next = new object();
            var sameSlot = new object();
            var a = Flyer("a", "18");
            var b = Flyer("b", "9");
            jobs.Prepare(slotA, a);
            jobs.Start(slotA, a);
            jobs.Prepare(next, b);
            jobs.Start(next, b);
            jobs.Cancel(slotA);
            int writes = 0;
            Assert.True(jobs.Serializing == b && !jobs.Consume(slotA, x => writes++), "late callback of a canceled save");
            Assert.True(jobs.Consume(next, x =>
            {
                Assert.True(x == b && !jobs.Consume(next, y => writes++), "repeated callback");
                writes++;
            }) && writes == 1 && jobs.Serializing == null, "one completion");
            jobs.Prepare(sameSlot, a);
            jobs.Start(sameSlot, a);
            bool failed = false;
            try
            {
                jobs.Consume(sameSlot, x =>
                {
                    Assert.True(x == a, "only the new snapshot");
                    throw new IOException("injected archive failure before commit");
                });
            }
            catch (IOException) { failed = true; }
            Assert.True(failed && jobs.Serializing == null && !jobs.Consume(sameSlot, x => writes++) && writes == 1,
                "failure left no pending writer");
        }

        public static void OnlyTheNativeLoadCounterMayVary()
        {
            string Header(string id, int times) => FlightSnapshot.HeaderDigest("{\"GameId\":\"" + id + "\",\"LoadedTimes\":" + times + "}");
            Assert.True(Header("a", 0) == Header("a", 14) && Header("a", 0) != Header("b", 1), "one volatile counter");
        }

        public static void OptionalDataIsBoundToOneNativeSnapshot()
        {
            var a = Flyer("A", "51");
            var b = Flyer("B", "19");
            b.Height = 1.5f;
            var bytes = Save(a, b);
            var rows = FlightSnapshot.Decode(bytes, "header", "player", "party", new AltitudeLimits(.5f, 9f));
            Assert.True(rows.Count == 2 && rows[0].Reference == "51" && rows[1].Height == 1.5f, "independent members");
            Assert.True(Reject(bytes, "old") && Reject(bytes, player: "old") && Reject(bytes, party: "old"), "stale native state");
            bytes[0]++;
            Assert.True(Reject(bytes), "altered version");
            bytes[0]--;
            bytes[55]++;
            Assert.True(Reject(bytes), "damaged identity");
            Array.Resize(ref bytes, 18);
            Assert.True(Reject(bytes), "truncation");
        }

        public static void AmbiguousOrInvalidRowsCannotCreateAnOwner()
        {
            var a = Flyer("A", "51");
            Assert.True(Reject(Save(a, Flyer("B", "51"))) && Reject(Save(a, Flyer("A", "17"))), "duplicate source or unit");
            foreach (float h in new[] { 0f, float.NaN, float.PositiveInfinity, 9.01f })
            {
                a.Height = h;
                Assert.True(Reject(Save(a)), "invalid height");
            }
        }

        public static void TheRestoreColumnMustStillBeTheSavedColumn()
        {
            var a = Flyer("A", "51");
            bool Match(float y, string part = "part", string floor = "floor", float x = 20.25f) =>
                a.Matches("area", part, "map/support", floor, x, y, 10.75f, .5f);
            Assert.True(Match(1.41f) && !Match(1.459f) && !Match(1.41f, "other") && !Match(1.41f, floor: "upper")
                && !Match(1.41f, x: 20.31f) && !Match(float.NaN), "different support");
        }
    }
}
