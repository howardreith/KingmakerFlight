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
            byte[] previous = Save(b);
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
            Assert.True(!Reject(previous), "the previous snapshot remains readable");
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
