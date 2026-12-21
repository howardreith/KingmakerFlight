using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
                var operations = new WriteOperations<object, SaveCustody>();
                using (var destination = new MemoryStream())
                {
                    string Hash() => FlightSnapshot.Digest(Convert.ToBase64String(destination.ToArray()));
                    FlightSnapshot ReadSlot() => FlightSnapshot.Decode(destination.ToArray(), "header", "player", "party",
                        c.Limits)[0];
                    object Begin(params FlightCapture[] captures)
                    {
                        var saver = new object();
                        var custody = new SaveCustody();
                        foreach (var capture in captures) custody.Add(capture);
                        operations.Prepare(saver, custody);
                        operations.Start(saver, custody);
                        return saver;
                    }

                    // The production precommit decides; the test only stores its result.
                    void Replace(object saver, params FlightSnapshot[] party)
                    {
                        Assert.True(operations.Consume(saver, custody =>
                        {
                            var staged = custody.Seal(party, "header", "player", "party", c.Limits);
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

        // One disposable slot: the staged party JSON (carrier and world Y per
        // unit) and the optional resume member.
        private sealed class Slot
        {
            public string Party;
            public byte[] Member;
            public string Hash => FlightSnapshot.Digest(Party + "|" + (Member == null ? "" : Convert.ToBase64String(Member)));
            public int Resumes(AltitudeLimits limits) =>
                Member == null ? 0 : FlightSnapshot.Decode(Member, "header", "player", "party", limits).Count;
        }

        // A write in the game's order: header capture, main-thread frames,
        // staged party JSON, copy projection of listed flyers only (unlisted
        // ids may be another mod's genuine height), then the production seal.
        private static bool Write(FlightController c, Slot slot, Body[] party,
            Action afterHeader = null, Action afterStage = null, Action afterCopy = null)
        {
            var custody = new SaveCustody();
            var listed = new List<Body>();
            var captures = new List<FlightCapture>();
            var rows = new List<FlightSnapshot>();
            foreach (var b in party)
            {
                if (c.Find(b.Id) == null) continue;
                var capture = Capture(c, b);
                custody.Add(capture);
                listed.Add(b);
                captures.Add(capture);
                var row = Flyer(b.Id, (40 + rows.Count).ToString());
                row.Height = c.Find(b.Id).Requested;
                rows.Add(row);
            }

            afterHeader?.Invoke();
            var staged = new Dictionary<string, float[]>();
            foreach (var b in party) staged[b.Id] = new[] { b.NativeHeight, b.Y };
            afterStage?.Invoke();
            try
            {
                for (int i = 0; i < listed.Count; i++)
                {
                    float[] s = staged[listed[i].Id];
                    captures[i].Validate(0, s[1], 0, s[0]);
                    staged[listed[i].Id] = new[] { 0f, 1.4f };
                }
                afterCopy?.Invoke();
                byte[] member = custody.Seal(rows, "header", "player", "party", c.Limits);
                slot.Party = string.Join(";", staged.Select(p => p.Key + "=" + p.Value[0].ToString("R") + "@" + p.Value[1].ToString("R")));
                slot.Member = member;
                return true;
            }
            catch (InvalidDataException) { return false; }
        }

        private static Body Raised(FlightController c, string id, float height)
        {
            var b = new Body(id);
            Assert.Null(c.TryTakeOff(b, height, "red-" + id), "takeoff " + id);
            b.Place();
            return b;
        }

        public static void AFlightBegunDuringASaveCannotReachTheSlot()
        {
            var limits = new AltitudeLimits(.5f, 9);
            foreach (string sequence in new[] { "late-first", "two-late", "two-late-and-land", "after-copy", "replacement-controller" })
            {
                var c = new FlightController(limits);
                var slot = new Slot();
                var u = new Body("U");
                var b = new Body("B");
                Body[] party = { u, b };
                if (sequence != "late-first")
                {
                    Assert.Null(c.TryTakeOff(u, 2.5f, "red-U"), "U");
                    u.Place();
                }
                Assert.True(Write(c, slot, party), sequence + ": prior slot");
                string prior = slot.Hash;
                int resumes = slot.Resumes(limits);
                void LateB()
                {
                    Assert.Null(c.TryTakeOff(b, sequence == "late-first" ? 2.5f : 1.5f, "red-B"), sequence + ": late takeoff");
                    b.Place();
                }

                bool rejected;
                if (sequence == "two-late-and-land")
                {
                    int count = 0;
                    rejected = !Write(c, slot, party, LateB, () =>
                    {
                        Assert.True(c.Land(b), "late flyer lands before the copy");
                        count = c.OwnedCount;
                    });
                    Assert.True(count == 1 && c.Find("U") != null && c.Find("B") == null && b.Y == 1.4f, "same roster as at the header");
                }
                else if (sequence == "after-copy") rejected = !Write(c, slot, party, afterCopy: LateB);
                else if (sequence == "replacement-controller")
                    rejected = !Write(c, slot, party, () => Raised(new FlightController(limits), "X", 2.5f));
                else rejected = !Write(c, slot, party, LateB);
                Assert.True(rejected, sequence + ": rejected before publication");
                Assert.True(slot.Hash == prior && slot.Resumes(limits) == resumes, sequence + ": prior slot intact and readable");

                // Nothing is held: another flight starts at once and the next save carries every flyer.
                var d = Raised(c, "D", 2f);
                Assert.True(Write(c, slot, new[] { u, b, d }), sequence + ": next save");
                Assert.True(slot.Hash != prior && slot.Resumes(limits) == c.OwnedCount, sequence + ": every flyer has a resume row");
                Assert.True(!slot.Party.Contains("@2.9") && !slot.Party.Contains("@3.9") && !slot.Party.Contains("@3.4"),
                    sequence + ": no airborne Y in party data");
            }
        }

        public static void GroundedOneAndTwoFlyerSavesAndForeignHeightsStillSave()
        {
            var limits = new AltitudeLimits(.5f, 9);
            var c = new FlightController(limits);
            var slot = new Slot();
            var foreign = new Body("F") { Carrier = 1.25f, Y = 2.65f };
            var a = new Body("A");
            var b = new Body("B");
            Body[] party = { a, b, foreign };
            Assert.True(Write(c, slot, party) && slot.Member == null, "grounded save stays native");
            // A refused takeoff over another writer's height writes nothing and acquires nothing.
            Assert.True(Write(c, slot, party, () => Assert.True(c.TryTakeOff(foreign, 2.5f, "red-F") != null, "foreign height refused")),
                "refused takeoff leaves the save valid");
            Assert.True(c.TryTakeOff(a, 2.5f, "red-A") == null, "first flyer");
            a.Place();
            Assert.True(Write(c, slot, party) && slot.Resumes(limits) == 1, "one flyer");
            Assert.True(c.TryTakeOff(b, 1.5f, "red-B") == null, "second flyer");
            b.Place();
            Assert.True(Write(c, slot, party) && slot.Resumes(limits) == 2, "two flyers");
            Assert.True(slot.Party.Contains("F=1.25@2.65") && slot.Party.Contains("A=0@1.4") && slot.Party.Contains("B=0@1.4"),
                "listed flyers grounded, foreign carrier and position unchanged");
        }

        // FlightPersistence's job: custody is created at the header, copy
        // failures are recorded and the seal makes the final decision.
        private sealed class Job
        {
            public SaveCustody Custody;
            public bool CopyRejected;
        }

        private static Job Headed(WriteOperations<object, Job> jobs, object saver, FlightController c, params Body[] party)
        {
            Assert.True(jobs.Header(saver, out var job), "a prepared operation is headed");
            job.Custody = new SaveCustody();
            foreach (var b in party)
                if (c.Find(b.Id) != null) job.Custody.Add(Capture(c, b));
            return job;
        }

        private static void Copied(Job job)
        {
            try { job.Custody.RequireCurrent(); }
            catch (InvalidDataException) { job.CopyRejected = true; }
        }

        // True when the operation published, false when its seal rejected it.
        private static bool Sealed(WriteOperations<object, Job> jobs, object saver, FlightController c, int rows)
        {
            bool published = false;
            Assert.True(jobs.Consume(saver, job =>
            {
                try
                {
                    if (job.CopyRejected) throw new InvalidDataException("copy rejected");
                    var flyers = new FlightSnapshot[rows];
                    for (int i = 0; i < rows; i++) flyers[i] = Flyer("U" + i, (60 + i).ToString());
                    job.Custody.Seal(flyers, "header", "player", "party", c.Limits);
                    published = true;
                }
                catch (InvalidDataException) { }
            }), "the seal hook is still installed and runs once");
            return published;
        }

        // Main.OnUnload's order: refuse while a write is headed, release and
        // shut down, then remove the hooks only if the production decision allows.
        private static bool Unloaded(FlightController c, WriteOperations<object, Job> jobs)
        {
            if (!jobs.MayRemoveHooks(0)) return false;
            c.ReleaseAll(ReleaseReason.Unloaded);
            return c.PendingReleaseCount == 0 && jobs.MayRemoveHooks(c.OwnedCount);
        }

        public static void FullUnloadWaitsForEveryHeadedWrite()
        {
            foreach (string sequence in new[] { "before-copy", "before-seal", "grounded", "flyer-at-header", "disable", "aborted-worker" })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var jobs = new WriteOperations<object, Job>();
                var saver = new object();
                var u = new Body("U");
                var b = new Body("B");
                Assert.True(jobs.MayRemoveHooks(0), sequence + ": nothing headed");
                if (sequence == "flyer-at-header")
                {
                    Assert.Null(c.TryTakeOff(u, 2.5f, "red-U"), "U");
                    u.Place();
                }
                jobs.Prepare(saver, new Job());
                var unheaded = new object();
                jobs.Prepare(unheaded, new Job());
                Assert.True(jobs.MayRemoveHooks(0), sequence + ": a prepared slot without a header holds nothing");
                var job = Headed(jobs, saver, c, u);
                bool late = sequence != "grounded" && sequence != "flyer-at-header";
                if (late)
                {
                    Assert.Null(c.TryTakeOff(b, 2.5f, "red-B"), sequence + ": late takeoff");
                    b.Place();
                }
                if (sequence == "before-seal") Copied(job);
                Assert.True(!jobs.MayRemoveHooks(0) && !Unloaded(c, jobs), sequence + ": unload refused while the write is headed");
                Assert.True(c.OwnedCount == (late ? 1 : sequence == "flyer-at-header" ? 1 : 0), sequence + ": a refused unload releases nothing");
                if (sequence != "flyer-at-header")
                {
                    // Removal's own decision, even with every flight released (FlightPersistence.Remove).
                    // An ordinary disable releases the same way and never removes the hooks.
                    c.ReleaseAll(sequence == "disable" ? ReleaseReason.Disabled : ReleaseReason.Unloaded);
                    Assert.True(!jobs.MayRemoveHooks(c.OwnedCount), sequence + ": every flight released, the hooks still stay");
                }
                jobs.Cancel(unheaded);
                Assert.True(!jobs.MayRemoveHooks(0), sequence + ": another operation ending leaves this one held");
                if (sequence == "aborted-worker")
                {
                    // The worker failed before Copy or Seal: SerializeAndSaveThread's postfix drops it.
                    jobs.Cancel(saver);
                    Assert.True(!jobs.Consume(saver, x => { }), "a late callback finds nothing");
                }
                else
                {
                    if (sequence != "before-seal") Copied(job);
                    bool published = Sealed(jobs, saver, c, sequence == "flyer-at-header" ? 1 : 0);
                    Assert.True(published == !late, sequence + (late ? ": the late flight cannot publish" : ": the refused unload left the save intact"));
                }
                Assert.True(jobs.MayRemoveHooks(0) && Unloaded(c, jobs), sequence + ": the retried unload succeeds once the write ended");
            }
        }

        public static void TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce()
        {
            foreach (bool late in new[] { false, true })
            {
                var c = new FlightController(new AltitudeLimits(.5f, 9));
                var jobs = new WriteOperations<object, Job>();
                var notice = new PendingNotice();
                var saver = new object();
                jobs.Prepare(saver, new Job());
                var job = Headed(jobs, saver, c);
                if (late) Assert.Null(c.TryTakeOff(new Body("B"), 2.5f, "red-B"), "late takeoff after the header");
                bool refusedInside = false, consumedAgain = true, rejected = false;
                try
                {
                    // FlightPersistence.Seal: the refusal is posted inside the write.
                    Assert.True(jobs.Consume(saver, x =>
                    {
                        refusedInside = !jobs.MayRemoveHooks(0) && !Unloaded(c, jobs);
                        consumedAgain = jobs.Consume(saver, y => { });
                        try { x.Custody.Seal(new FlightSnapshot[0], "header", "player", "party", c.Limits); }
                        catch (InvalidDataException error)
                        {
                            notice.Post("Flight save rejected before commit. " + error.Message);
                            throw;
                        }
                    }), "the seal runs once");
                }
                catch (InvalidDataException) { rejected = true; }
                Assert.True(refusedInside, (late ? "rejecting" : "publishing") + " seal: unload refused while it runs");
                Assert.True(!consumedAgain, "a repeated callback cannot consume the payload");
                Assert.True(rejected == late, "only the late flight is rejected");
                Assert.True(late || c.OwnedCount == 0, "the refused unload released nothing");

                // Unload before the next host tick: Main.OnUnload takes the refusal before its teardown.
                Assert.True(jobs.MayRemoveHooks(0), "the write ended, published or not");
                string reported = notice.Take();
                Assert.True(late ? reported.EndsWith("A flight began during save.") : reported == null, "reported before teardown");
                Assert.Null(notice.Take(), "reported once");
                Assert.True(Unloaded(c, jobs), "the retried unload succeeds");
                jobs.Cancel(saver);
                Assert.True(!jobs.Consume(saver, x => { }), "the worker's end finds nothing left to consume");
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
