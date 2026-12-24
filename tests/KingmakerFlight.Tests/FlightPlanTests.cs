using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FlightPlanTests
    {
        public static void TheShippedConfigurationTakesOffToTheMinimumHover()
        {
            // The product's Main passes exactly these to its controller, controls and panel plan (review of S06-B: the
            // tests built their own limits and takeoff height, so a product put back to 3 m would have passed them).
            Assert.Equal(0.5f, FlightDefaults.Limits.Minimum, "the minimum airborne height is not lowered");
            Assert.Equal(9f, FlightDefaults.Limits.Maximum, "the maximum is unchanged");
            Assert.Equal(FlightDefaults.Limits.Minimum, FlightDefaults.TakeoffAltitude, "the takeoff height is the minimum itself");
            Assert.Equal(1f, FlightDefaults.Step, "the altitude step is unchanged");
        }

        private const string Wings = "BuffWingsDraconicRed";

        private static FlightControls NewControls() => new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 3f, 1f);

        private static FlightPlan NewPlan() => new FlightPlan(new AltitudeLimits(0.5f, 9f), 3f, 1f);

        private static ControlContext Out(string source = Wings) =>
            new ControlContext { PartyControllable = true, InCombat = false, Source = source, SourceRequired = true };

        private static ControlContext Turn(FakeBudget budget, string source = Wings) =>
            new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, Source = source, SourceRequired = true };

        /// <summary>One situation: how to reach it, and the order to quote and then carry out.</summary>
        private sealed class Case
        {
            public string Name;
            public Func<FlightControls, FakeBody, FakeBudget, ControlContext> Arrange;
            public float? Target;

            /// <summary>Whether the flight source is still active (the controller's source check), for source cases.</summary>
            public bool[] SourceActive;
        }

        private static IEnumerable<Case> Cases()
        {
            ControlContext TakeOff(FlightControls c, FakeBody b, FakeBudget g, float altitude)
            {
                ControlResult r = c.ExecuteTo(b, altitude, Out());
                Assert.True(r.Accepted, "arrange takeoff: " + r);
                return Out();
            }

            yield return new Case { Name = "takeoff out of combat", Arrange = (c, b, g) => Out(), Target = 5f };
            yield return new Case { Name = "takeoff without wings", Arrange = (c, b, g) => Out(null), Target = 3f };
            yield return new Case { Name = "takeoff not controllable", Arrange = (c, b, g) => new ControlContext { PartyControllable = false, Source = Wings, SourceRequired = true }, Target = 3f };
            yield return new Case { Name = "takeoff outside the limits", Arrange = (c, b, g) => Out(), Target = 12f };
            yield return new Case { Name = "takeoff over another writer's height", Arrange = (c, b, g) => { b.NativeHeight = 2f; return Out(); }, Target = 3f };
            yield return new Case { Name = "takeoff while a native writer acts", Arrange = (c, b, g) => { b.NativeWriterActive = true; return Out(); }, Target = 3f };
            yield return new Case { Name = "takeoff out of the scene", Arrange = (c, b, g) => { b.InScene = false; return Out(); }, Target = 3f };
            yield return new Case { Name = "takeoff on the unit's turn", Arrange = (c, b, g) => Turn(g), Target = 3f };
            yield return new Case { Name = "takeoff beyond the movement left", Arrange = (c, b, g) => { g.Remaining = 1.5f; return Turn(g); }, Target = 6f };
            yield return new Case { Name = "takeoff on another unit's turn", Arrange = (c, b, g) => { g.ActingId = "kobold"; return Turn(g); }, Target = 3f };
            yield return new Case { Name = "takeoff in real-time combat", Arrange = (c, b, g) => new ControlContext { PartyControllable = true, InCombat = true, TurnBased = false, Source = Wings, SourceRequired = true }, Target = 3f };
            yield return new Case { Name = "climb out of combat", Arrange = (c, b, g) => TakeOff(c, b, g, 3f), Target = 7f };
            yield return new Case { Name = "descend out of combat", Arrange = (c, b, g) => TakeOff(c, b, g, 5f), Target = 0.5f };
            yield return new Case { Name = "same altitude", Arrange = (c, b, g) => TakeOff(c, b, g, 4f), Target = 4f };
            yield return new Case { Name = "climb outside the limits", Arrange = (c, b, g) => TakeOff(c, b, g, 4f), Target = 9.5f };
            yield return new Case { Name = "climb on the unit's turn", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); return Turn(g); }, Target = 5f };
            yield return new Case { Name = "climb beyond the movement left", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); g.Remaining = 0.5f; return Turn(g); }, Target = 6f };
            yield return new Case { Name = "land out of combat", Arrange = (c, b, g) => TakeOff(c, b, g, 3f), Target = null };
            yield return new Case { Name = "land on the unit's turn", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); return Turn(g); }, Target = null };
            yield return new Case { Name = "land beyond the movement left", Arrange = (c, b, g) => { TakeOff(c, b, g, 6f); g.Remaining = 1f; return Turn(g); }, Target = null };
            yield return new Case { Name = "land on another unit's turn", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); g.ActingId = "kobold"; return Turn(g); }, Target = null };
            yield return new Case { Name = "land when grounded", Arrange = (c, b, g) => Out(), Target = null };
            // The controller's own checks for a held flight, read by the quote (Codex round 1).
            yield return new Case { Name = "climb while a native writer acts", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); b.NativeWriterActive = true; return Out(); }, Target = 4f };
            yield return new Case { Name = "land while a native writer acts", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); b.NativeWriterActive = true; return Out(); }, Target = null };
            yield return new Case { Name = "climb over another writer's height", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); b.NativeHeight = 7f; return Out(); }, Target = 4f };
            yield return new Case { Name = "land over another writer's height", Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); b.NativeHeight = 7f; return Out(); }, Target = null };
            var climbSource = new[] { true };
            yield return new Case { Name = "climb after the source ended", SourceActive = climbSource, Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); climbSource[0] = false; return Out(); }, Target = 4f };
            var landSource = new[] { true };
            yield return new Case { Name = "land after the source ended", SourceActive = landSource, Arrange = (c, b, g) => { TakeOff(c, b, g, 3f); landSource[0] = false; return Out(); }, Target = null };
            yield return new Case { Name = "takeoff on a source that has ended", SourceActive = new[] { false }, Arrange = (c, b, g) => Out(), Target = 3f };
        }

        public static void AQuoteIsTheOrdersOwnDecisionAndChangesNothing()
        {
            int allowed = 0, refused = 0;
            foreach (Case item in Cases())
            {
                FlightControls controls = NewControls();
                if (item.SourceActive != null)
                {
                    bool[] active = item.SourceActive;
                    controls.Controller.SourceStillActive = (b, s) => active[0];
                }

                var body = new FakeBody("valerie");
                var budget = new FakeBudget();
                ControlContext context = item.Arrange(controls, body, budget);
                int writes = body.Writes, placements = body.Placements, spends = budget.Spent.Count;
                float? before = controls.Controller.OwnedAltitude("valerie");

                FlightQuote quote = controls.Quote(body, item.Target, context);
                Assert.Equal(writes, body.Writes, item.Name + ": the quote wrote nothing");
                Assert.Equal(placements, body.Placements, item.Name + ": the quote placed nothing");
                Assert.Equal(spends, budget.Spent.Count, item.Name + ": the quote spent nothing");
                Assert.Equal(before, controls.Controller.OwnedAltitude("valerie"), item.Name + ": the quote changed no altitude");

                ControlResult result = controls.ExecuteTo(body, item.Target, context);
                Assert.Equal(quote.Refusal, result.Refusal, item.Name + ": the quote's refusal is the order's");
                Assert.Equal(quote.Action, result.Action, item.Name + ": the quote's action is the order's");
                if (result.Accepted)
                {
                    allowed++;
                    Assert.Near(quote.Charged ? quote.CostSeconds : 0f, result.SpentSeconds, item.Name + ": the quoted cost is what was spent");
                    Assert.Equal(item.Target, result.Altitude, item.Name + ": the order reached the quoted altitude");
                }
                else
                {
                    refused++;
                    Assert.Equal(0, budget.Spent.Count - spends, item.Name + ": a refused order spends nothing");
                }
            }

            // Sprint 16: a takeoff in real-time combat is allowed (owner item 7).
            Assert.True(allowed == 8 && refused == 21, "every case decided as expected: " + allowed + " allowed, " + refused + " refused");
        }

        public static void AQuotedTurnBasedOrderShowsItsCostAndTheMovementLeft()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f }; // 18 m left
            FlightQuote quote = controls.Quote(body, 5f, Turn(budget));
            Assert.True(quote.Allowed && quote.Charged, "takeoff quoted: " + quote.Refusal);
            Assert.Near(5f, quote.Metres, "metres");
            Assert.Near(5f / 3f, quote.CostSeconds, "seconds");
            Assert.Near(5f, quote.CostMetres, "cost as walking distance");
            Assert.Near(18f, quote.RemainingMetres, "walking distance left");
            Assert.Equal("Take off to 5.0 m", FlightPanelText.Order(quote), "order line");
            Assert.Equal("Costs 16.4 ft of movement; 59.1 ft left this turn.", FlightPanelText.Cost(quote), "cost line");

            budget.Remaining = 1f; // 3 m left
            FlightQuote tooFar = controls.Quote(body, 5f, Turn(budget));
            Assert.True(!tooFar.Allowed, "refused beyond the movement left");
            Assert.Contains("not enough movement left", FlightPanelText.Cost(tooFar), "refusal shown");
            Assert.Equal("Free out of combat.", FlightPanelText.Cost(controls.Quote(body, 5f, Out())), "free out of combat");
        }

        public static void AnEarlierRefusalIsQuotedWithoutReadingOrShowingACost()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            FlightQuote wingless = controls.Quote(body, 3f, Turn(budget, null));
            Assert.Equal(FlightControls.NoSource, wingless.Refusal, "the missing source is the refusal");
            Assert.True(!wingless.Charged && wingless.CostSeconds == 0f && wingless.RemainingSeconds == 0f, "no cost read or shown before it");
            controls.ExecuteTo(body, 3f, Out());
            FlightQuote same = controls.Quote(body, 3f, Turn(budget));
            Assert.True(!same.Charged && same.Refusal.StartsWith("already flying at 3.0 m"), "the same altitude is refused before any cost: " + same.Refusal);
        }

        public static void APreviewSourceIsAcceptedByTheQuoteAndBoundOnlyByTheCommand()
        {
            FlightControls controls = NewControls();
            int checks = 0;
            controls.Controller.SourceStillActive = (b, s) => { checks++; return s == Wings; };
            var body = new FakeBody("valerie");
            FlightQuote quote = controls.Quote(body, 3f, Out(FlightController.PreviewSource));
            Assert.True(quote.Allowed, "a seen, unbound source quotes the takeoff: " + quote.Refusal);
            Assert.Equal(0, checks, "the quote did not check an unbound source");
            ControlResult result = controls.ExecuteTo(body, 3f, Out());
            Assert.True(result.Accepted && checks > 0, "the command bound and checked the exact source");
        }

        public static void TheApprovedCostIsChargedEvenIfTheChangeAltersTheSpeed()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            body.SetterHook = (id, value) => budget.Speed = 1f; // a callback during the write slows the unit
            ControlResult takeoff = controls.ExecuteTo(body, 3f, Turn(budget));
            Assert.True(takeoff.Accepted, "takeoff: " + takeoff);
            Assert.Near(1f, takeoff.SpentSeconds, "the approved cost (3 m at 3 m/s), not one re-read at the slower speed");
            budget.Speed = 3f;
            body.SetterHook = (id, value) => budget.Speed = 0.5f;
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(land.Accepted, "landing: " + land);
            Assert.Near(1f, land.SpentSeconds, "the landing charge decided from the same reading as its affordability");
        }

        public static void AnUnreadableHeightRefusesTheLandingBeforeAnyCharge()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            body.FailReads = 1;
            FlightQuote quote = controls.Quote(body, null, Turn(budget));
            Assert.Equal(FlightController.UnreadableHeight, quote.Refusal, "the quote refuses an unreadable height");
            body.FailReads = 1;
            ControlResult result = controls.ExecuteTo(body, null, Turn(budget));
            Assert.Equal(FlightController.UnreadableHeight, result.Refusal, "the landing refuses it too");
            Assert.Equal(0, budget.Spent.Count, "and nothing is charged");
            Assert.True(controls.Controller.IsAirborne("valerie"), "the flight is still held");
        }

        public static void AnUnreadableHeightRefusesTheTakeoffWithoutFaultingTheOtherFlyer()
        {
            // Pro's #9 rereview: a grounded character whose height cannot be read is quoted a refusal, and Confirm still
            // sent the takeoff; its own read threw, and the native guard then landed every flyer.
            FlightControls controls = NewControls();
            var flyer = new FakeBody("valerie");
            Assert.True(controls.ExecuteTo(flyer, 3f, Out()).Accepted, "the other flyer takes off");
            var grounded = new FakeBody("amiri");
            var budget = new FakeBudget { ActingId = "amiri", Remaining = 6f, Speed = 3f };
            grounded.FailReads = 1;
            FlightQuote quote = controls.Quote(grounded, 3f, Turn(budget));
            Assert.Equal(FlightController.UnreadableHeight, quote.Refusal, "the quote refuses an unreadable height");
            grounded.FailReads = 1;
            ControlResult result = controls.ExecuteTo(grounded, 3f, Turn(budget));
            Assert.Equal(FlightController.UnreadableHeight, result.Refusal, "the takeoff refuses it too, without throwing");
            Assert.Equal(0, budget.Spent.Count, "nobody spends movement");
            Assert.True(!controls.Controller.IsAirborne("amiri") && grounded.Placements == 0, "nothing is written or owned for the refused character");
            Assert.True(controls.Controller.IsAirborne("valerie"), "the other flyer stays airborne");
            Assert.Near(3f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "at its height");
        }

        public static void AFailedReadAfterTheRestoreLeavesTheLandingPendingForThatFlyerOnly()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var other = new FakeBody("linzi");
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted && controls.ExecuteTo(other, 3f, Out()).Accepted, "two flyers");
            bool armed = false;
            body.SetterHook = (id, value) => { if (value == 0f) armed = true; }; // the read after every ground write fails
            body.OnRead = () =>
            {
                if (!armed) return;
                armed = false;
                throw new System.InvalidOperationException("read after restore failed");
            };
            ControlResult land = controls.ExecuteTo(body, null, Out());
            Assert.True(land.Accepted && land.Pending, "the landing is pending, not an error: " + land);
            Assert.True(controls.Controller.IsAirborne("linzi"), "the other flyer is untouched");
            for (int frame = 0; frame < 5 && controls.Controller.Find("valerie") != null; frame++) controls.Controller.Tick();
            FlightRecord left = controls.Controller.Find("valerie");
            Assert.True(left == null, "the retries finished the landing: " + (left == null ? "" : "releasing=" + left.Releasing + " pending=" + left.PlacementPending + " carrier=" + body.NativeHeight + " placements=" + body.Placements + " writes=" + body.Writes));
            Assert.Near(0f, body.NativeHeight, "grounded");
            Assert.Equal(1, body.Placements - 1, "placed once on the ground, without writing again");
        }

        /// <summary>
        /// A paid landing whose restore took effect (charge settled) and whose placement failed while a disable was queued:
        /// the queued pass finishes the record, and the landing is reported by how that pass ended (Codex rounds 8 and 9).
        /// </summary>
        private static ControlResult LandWithQueuedPass(bool foreignWriteInGap, out FakeBudget budget, out FakeBody body)
        {
            FlightControls controls = NewControls();
            body = new FakeBody("valerie");
            budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            FakeBody flyer = body;
            flyer.FailPlacements = 1;
            flyer.AfterFailedPlacement = () =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled); // queued: the landing's command is running
                if (foreignWriteInGap) flyer.ForeignWrite(2f);
            };
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            return land;
        }

        public static void ALandingFinishedByAQueuedPassIsReportedByHowThatPassEnded()
        {
            ControlResult restored = LandWithQueuedPass(false, out FakeBudget paid, out FakeBody grounded);
            Assert.True(restored.Accepted && !restored.Pending && restored.Refusal == null, "restored by the queued pass: the landing completed: " + restored);
            Assert.Near(0f, grounded.NativeHeight, "grounded");
            Assert.Equal(1, paid.Spent.Count, "paid once");
            Assert.Near(1f, restored.SpentSeconds, "the landing's cost reported as spent");

            ControlResult yielded = LandWithQueuedPass(true, out FakeBudget charged, out FakeBody taken);
            Assert.Equal(FlightController.AnotherEffectEnded, yielded.Refusal, "yielded to another writer by the queued pass: another effect, not landed: " + yielded);
            Assert.Near(2f, taken.NativeHeight, "the other writer's height is left as it is");
            Assert.Equal(1, charged.Spent.Count, "the restore took effect on this turn and was paid");
            Assert.Near(1f, yielded.SpentSeconds, "the movement already spent is reported as spent");
            // And said: the receipt goes with whatever was charged, also when the order did not end as a landing.
            Assert.True(restored.Receipt.Charged && yielded.Receipt.Charged, "both outcomes carry the receipt of what was charged");
            Assert.Near(3f, yielded.Receipt.SpentMetres, "3 m of descent, at the speed it was decided on");
            Assert.True(FlightPanelText.KeyMessage(yielded).Contains("(9.8 ft of movement spent; "), "the key's message says so: " + FlightPanelText.KeyMessage(yielded));
        }

        public static void ALandingTurnedIntoAQueuedFreeReleaseIsReportedAsThatRelease()
        {
            // Codex round 10: the first ground write queues a disable, ends the source and throws before storing; the queued
            // pass finishes the record as a free release after the landing's own decision.
            FlightControls controls = NewControls();
            var active = new[] { true };
            controls.Controller.SourceStillActive = (b, s) => active[0];
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            body.BeforeSetterStore = () =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                active[0] = false;
            };
            body.FailWrites = 1;
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            Assert.True(land.Refusal == FlightController.SourceEndedDuring || land.Refusal == FlightController.ReleasedDuring, "reported as the free release, not an accepted landing: " + land);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.Near(0f, land.SpentSeconds, "no movement reported as spent");
            Assert.Near(0f, body.NativeHeight, "grounded by the free release");
        }

        public static void ACompletedLandingIsNotHiddenByAThrowingReleaseListener()
        {
            // Codex round 10: the queued pass grounds the unit and a listener throws on its "released" notification.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            controls.Controller.Changed += e => { if (e.Kind == "released") throw new System.InvalidOperationException("listener failed"); };
            body.FailPlacements = 1;
            body.AfterFailedPlacement = () => controls.Controller.ReleaseAll(ReleaseReason.Disabled);
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            Assert.Near(0f, body.NativeHeight, "grounded");
            Assert.True(land.Accepted && !land.Pending && land.Refusal == null, "a completed landing is reported as completed, never as another effect: " + land);
            Assert.Equal(1, budget.Spent.Count, "paid once");
        }

        public static void ADisableQueuedByAGroundWriteThatDidNotStoreMakesTheLandingFree()
        {
            // Codex round 11: the ground setter queues a disable and throws before storing; the Wings stay active. The queued
            // retry is the disable's free release, not a paid landing.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            body.BeforeSetterStore = () => controls.Controller.ReleaseAll(ReleaseReason.Disabled);
            body.FailWrites = 1;
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            Assert.Equal(FlightController.ReleasedDuring, land.Refusal, "reported as the disable's free release: " + land);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.Near(0f, body.NativeHeight, "grounded by the free release");
        }

        public static void ADisableQueuedByTheLandingsReadOutranksItsReadError()
        {
            // Codex round 11: the landing's carrier read queues a disable and then throws; the queued pass grounds the unit.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            bool armed = true;
            body.OnRead = () =>
            {
                if (!armed || !controls.Controller.Busy) return;
                armed = false;
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                throw new System.InvalidOperationException("read failed");
            };
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(!armed, "the landing's own read was the one that failed");
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            Assert.Equal(FlightController.ReleasedDuring, land.Refusal, "reported as the free release, not as an unreadable height: " + land);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
        }

        public static void AThrowingReleaseListenerNeitherFailsAPaidLandingNorReleasesOtherFlyers()
        {
            // Codex round 11: an ordinary paid landing whose "released" notification throws.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var other = new FakeBody("linzi");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted && controls.ExecuteTo(other, 3f, Out()).Accepted, "two flyers");
            controls.Controller.Changed += e => { if (e.Kind == "released") throw new System.InvalidOperationException("listener failed"); };
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(land.Accepted && !land.Pending && land.Refusal == null, "the landing completed: " + land);
            Assert.Equal(1, budget.Spent.Count, "paid once");
            Assert.True(controls.Controller.IsAirborne("linzi"), "the other flyer is untouched");
        }

        public static void AnInterruptingDisableSurvivesAFailedRetry()
        {
            // Codex round 12: the ground setter queues a disable and throws before storing, and the queued pass's carrier read
            // fails once. The later retry is still the disable's free release.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            bool armed = false;
            body.BeforeSetterStore = () =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                armed = true;
            };
            body.FailWrites = 1;
            body.OnRead = () =>
            {
                if (!armed) return;
                armed = false;
                throw new System.InvalidOperationException("read failed");
            };
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(!armed, "the queued pass's read failed");
            for (int frame = 0; frame < 5 && controls.Controller.Find("valerie") != null; frame++) controls.Controller.Tick();
            Assert.True(controls.Controller.Find("valerie") == null, "the retries finished the release: " + land);
            Assert.Equal(0, budget.Spent.Count, "the disable's release charged nothing");
            Assert.Near(0f, body.NativeHeight, "grounded");
        }

        public static void ALandingConvertedToAFreeReleaseIsReportedEvenWithPlacementPending()
        {
            // Codex round 12: the queued pass converts the landing to the disable's free release, restores the carrier and
            // then fails placement.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            body.BeforeSetterStore = () =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                body.FailPlacements = 1;
            };
            body.FailWrites = 1;
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.Equal(FlightController.ReleasedDuring, land.Refusal, "reported as the free release while placement is pending: " + land);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            for (int frame = 0; frame < 5 && controls.Controller.Find("valerie") != null; frame++) controls.Controller.Tick();
            Assert.True(controls.Controller.Find("valerie") == null, "placed on a later frame");
            Assert.Equal(0, budget.Spent.Count, "still nothing charged");
        }

        public static void ADirectDisableOfAnUnstoredPaidLandingChargesNothing()
        {
            // Codex round 13: the paid landing's ground write throws before storing; Flight is then disabled directly.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            body.FailWrites = 1;
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(land.Pending, "the landing is pending: " + land);
            controls.Controller.ReleaseAll(ReleaseReason.Disabled);
            for (int frame = 0; frame < 5 && controls.Controller.Find("valerie") != null; frame++) controls.Controller.Tick();
            Assert.True(controls.Controller.Find("valerie") == null, "released");
            Assert.Near(0f, body.NativeHeight, "grounded");
            Assert.Equal(0, budget.Spent.Count, "the disable's release charged nothing");
        }

        public static void AReleaseRequestedDuringTheQueuedPassIsNotLeftArmed()
        {
            // Codex round 13: a placement callback in the queued pass releases again; afterwards a takeoff is not refused.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            Assert.True(controls.ExecuteTo(body, 3f, Out()).Accepted, "takeoff");
            bool again = false;
            body.BeforeSetterStore = () =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                again = true;
            };
            body.FailWrites = 1;
            body.OnPlace = () =>
            {
                if (!again) return;
                again = false;
                controls.Controller.ReleaseAll(ReleaseReason.Unloaded);
            };
            controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(controls.Controller.Find("valerie") == null, "the queued pass finished the record");
            body.OnPlace = null;
            ControlResult takeoff = controls.ExecuteTo(body, 3f, Out());
            Assert.True(takeoff.Accepted, "a later takeoff is not refused by a stale release request: " + takeoff);
        }

        public static void ASourceWithoutADisplayNameIsMadeReadable()
        {
            Assert.Equal("Wings Draconic Red", FlightPanelText.Readable("BuffWingsDraconicRed"), "blueprint name");
            Assert.Equal("Wings", FlightPanelText.Readable(null), "no name");
            Assert.Equal("Wings Mutagen", FlightPanelText.Readable("BuffWingsMutagen"), "mutagen");
        }

        public static void ExecuteToTakesOffToTheChosenAltitudeAndChargesItsHeight()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            ControlResult result = controls.ExecuteTo(body, 5f, Turn(budget));
            Assert.True(result.Accepted && result.Action == "takeoff", "takeoff to 5 m: " + result);
            Assert.Near(5f, body.NativeHeight, "carrier at the chosen altitude");
            Assert.Near(5f / 3f, result.SpentSeconds, "five metres charged");
            ControlResult down = controls.ExecuteTo(body, 2f, Turn(budget));
            Assert.True(down.Accepted && down.Action == "altitude", "descent to 2 m: " + down);
            Assert.Near(1f, down.SpentSeconds, "three metres charged");
            ControlResult land = controls.ExecuteTo(body, null, Turn(budget));
            Assert.True(land.Accepted && land.Action == "land", "landing: " + land);
            Assert.Near(2f / 3f, land.SpentSeconds, "two metres charged for the landing");
        }

        public static void ThePlanStepsWithinTheLimitsAndCancelsWithoutAnOrder()
        {
            FlightPlan plan = NewPlan();
            plan.Follow("valerie", null);
            Assert.True(!plan.Lower(), "nothing lower than the ground");
            Assert.True(plan.Raise(), "first raise plans the takeoff");
            Assert.Equal((float?)3f, plan.Target, "takeoff altitude planned");
            Assert.True(plan.Cancel() && !plan.Pending, "cancelled");
            Assert.True(!plan.Cancel(), "nothing left to cancel");

            plan.Follow("valerie", 3f);
            for (int i = 0; i < 10; i++) plan.Raise();
            Assert.Equal((float?)9f, plan.Target, "raised to the maximum");
            Assert.True(!plan.Raise(), "no change at the maximum");
            for (int i = 0; i < 12; i++) plan.Lower();
            Assert.Equal((float?)0.5f, plan.Target, "lowered to the minimum, not the ground");
            Assert.True(plan.Cancel() && !plan.Pending, "cancelled again");

            plan.Follow("valerie", 4f);
            Assert.True(!plan.Pending, "a new altitude starts without a plan");
            plan.Raise();
            Assert.Equal((float?)5f, plan.Target, "one step above the held altitude");
            Assert.True(plan.Lower() && !plan.Pending, "back to the held altitude is no plan");
            plan.Lower();
            Assert.Equal((float?)3f, plan.Target, "one step below");
        }

        public static void ThePlansFirstRaiseFromTheGroundIsTheMinimumHeightAndTheNextOneStepAbove()
        {
            // The product's own configuration (charter 1.2): the takeoff height is the limits' minimum itself.
            var plan = new FlightPlan(FlightDefaults.Limits, FlightDefaults.TakeoffAltitude, FlightDefaults.Step);
            plan.Follow("valerie", null);
            Assert.True(plan.Raise(), "the first raise plans the takeoff");
            Assert.Equal((float?)0.5f, plan.Target, "the takeoff is planned at the minimum airborne height");
            // Review of S06-B: Take off, Higher, Confirm (or D-pad up twice, A) took off straight to 1.5 m.
            Assert.True(!plan.Raise(), "a second raise before confirming changes nothing");
            Assert.Equal((float?)0.5f, plan.Target, "a takeoff is never planned above the takeoff height");
            for (int i = 0; i < 10; i++) plan.Raise();
            Assert.Equal((float?)0.5f, plan.Target, "however often it is raised from the ground");
            Assert.True(!plan.Lower() && plan.Target == 0.5f, "nothing lower than the takeoff height can be planned from the ground");

            // After that takeoff: the panel follows the unit at 0.5 m.
            plan.Follow("valerie", 0.5f);
            Assert.True(!plan.Pending, "the confirmed takeoff leaves no plan");
            Assert.True(!plan.Lower() && !plan.Pending, "at the minimum there is nothing lower to plan (landing is its own order)");
            plan.Raise();
            Assert.Equal((float?)1.5f, plan.Target, "the next raise is the ordinary one-metre step");
        }

        public static void ThePlanIsDiscardedWhenTheUnitOrItsAltitudeChanges()
        {
            FlightPlan plan = NewPlan();
            plan.Follow("valerie", 3f);
            plan.Raise();
            Assert.True(!plan.Follow("valerie", 3f) && plan.Pending, "the same unit at the same altitude keeps the plan");
            Assert.True(plan.Follow("valerie", 3.5f) && !plan.Pending, "another altitude discards it");
            plan.Raise();
            Assert.True(plan.Follow("linzi", 3.5f) && !plan.Pending, "another unit discards it");
            plan.Raise();
            Assert.True(plan.Follow("linzi", null) && !plan.Pending, "a landing discards it");
            Assert.True(!plan.Follow(null, null), "no unit: nothing to discard");
        }

        public static void ThePlanRejectsAnInvalidConfiguration()
        {
            bool threw = false;
            try { new FlightPlan(new AltitudeLimits(0.5f, 9f), 12f, 1f); }
            catch (ArgumentOutOfRangeException) { threw = true; }
            Assert.True(threw, "takeoff altitude outside the limits");
            threw = false;
            try { new FlightPlan(new AltitudeLimits(0.5f, 9f), 3f, 0f); }
            catch (ArgumentOutOfRangeException) { threw = true; }
            Assert.True(threw, "zero step");
        }
    }
}
