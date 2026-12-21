using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class VerticalMotionTests
    {
        private sealed class Flight
        {
            public readonly FlightController Controller = new FlightController(FlightDefaults.Limits);
            public readonly FakeBody Body = new FakeBody("valerie");
            public readonly FakeBudget Budget = new FakeBudget { Speed = 3f };
            public readonly FlightControls Controls;
            public ControlContext Context;
            public VerticalMotion Order;
            public Func<string, float> TakeoffSpeed;

            public Flight(float? initial, float remaining = 18f, bool spell = false, bool combat = true)
            {
                Controls = new FlightControls(Controller, 0.5f, 1f);
                if (initial.HasValue) Assert.Null(Controller.TryTakeOff(Body, initial.Value, "source"), "fixture");
                Budget.Remaining = remaining / Budget.Speed;
                Context = new ControlContext
                {
                    InCombat = combat, TurnBased = combat, PartyControllable = true, Budget = combat ? Budget : null,
                    Source = "source", SourceRequired = true, AscentFactor = 2f, DescentFactor = spell ? 0.5f : 1f,
                    TakeoffClimbFactor = 2f,
                    BeginMotion = (body, quote, context) =>
                    {
                        Order = new VerticalMotion(Controller, body, quote, context.Source, context.Budget, Budget.Speed, TakeoffSpeed);
                        return new ControlResult(quote.Action, null, quote.From, quote.From, mode: context.Mode, pending: true);
                    },
                };
            }

            public void Fly(float? target)
            {
                var result = Controls.ExecuteTo(Body, target, Context);
                Assert.True(result.Accepted && result.Pending, "accepted pending order: " + result.Refusal);
            }

            public void Complete(int fps)
            {
                for (int i = 0; i < 20 * fps && !Order.Finished; i++) Order.Tick(1f / fps);
                Assert.True(Order.Finished, "bounded duration");
            }

            public float Used => Order.SpentSeconds * Budget.Speed;
        }

        public static void TimedKeyCompletionUsesTheActualDebitAndCurrentBalance()
        {
            foreach (string end in new[] { "arrive", "stop", "debit", "turn" })
            {
                var f = new Flight(1f, 2.5f);
                f.Fly(2f);
                f.Order.Tick(.5f * f.Order.Duration);
                if (end == "stop") f.Order.Stop();
                if (end == "debit") f.Budget.Spend(f.Body.Id, 1f / 3f);
                if (end == "turn") f.Budget.NextTurn(f.Body.Id);
                f.Complete(60);
                string text = FlightPanelText.KeyMessage(f.Order);
                float paid = end == "arrive" ? 2f : 1f;
                Assert.Near(paid, f.Order.SpentMetres, end);
                Assert.True(text.Contains(FlightPanelText.Feet(paid) + " of movement spent"), text);
                if (end == "turn") Assert.True(!text.Contains("left this turn"), "no balance from a fresh turn");
                else
                {
                    float left = end == "stop" ? 1.5f : .5f;
                    Assert.True(text.Contains(FlightPanelText.Feet(left) + " left this turn"), text);
                }
            }
        }

        public static void WingsRollbackWaitsForAcquisitionAndIgnoresLaterLandings()
        {
            foreach (string outcome in new[] { "stop", "disable", "refused", "land" })
            {
                var f = new Flight(null);
                f.Fly(.5f);
                var request = f.Order;
                for (int i = 0; i < 60; i++)
                {
                    request.Tick(0f);
                    Assert.Equal(WingsActivation.Wait, WingsAction.AfterSubmission(request, "source"), "paused");
                }
                if (outcome == "stop") request.Stop();
                if (outcome == "refused") { f.Budget.Speed = 1f; request.Tick(.01f); }
                if (outcome == "land")
                {
                    request.Tick(.01f);
                    Assert.Equal(WingsActivation.Keep, WingsAction.AfterSubmission(request, "source"), "first write");
                    Assert.Equal(WingsActivation.RollBack, WingsAction.AfterSubmission(request, "another"), "not this activation");
                    f.Complete(60);
                    f.Fly(null);
                    f.Complete(60);
                    Assert.Equal(WingsActivation.Keep, WingsAction.AfterSubmission(request, "source", true), "landed");
                }
                else
                {
                    Assert.Equal(WingsActivation.RollBack, WingsAction.AfterSubmission(request, "source", outcome == "disable"), outcome);
                    Assert.True(f.Body.Grounded && f.Budget.Spent.Count == 0, "unused activation");
                }
            }
        }

        public static void ADeferredTakeoffCannotChangeItsSourceOrIgnoreAChangedLoad()
        {
            foreach (bool combat in new[] { true, false })
            foreach (float speed in new[] { 0f, 2f, 3f })
            {
                var f = new Flight(null, combat: combat);
                f.Context.Source = "Wings#2";
                f.TakeoffSpeed = token => token == "Wings#2" ? speed : 3f;
                f.Fly(.5f);
                f.Order.Tick(.1f);
                if (speed == 3f)
                {
                    Assert.True(f.Order.Acquired && f.Body.NativeHeight > 0f, "active exact source");
                    Assert.Equal("Wings#2", f.Controls.SourceOf(f.Body.Id), "generic Wings choice retained");
                }
                else
                {
                    Assert.True(f.Order.Finished && !f.Order.Acquired && f.Body.Grounded, "lost or slowed before acquisition");
                    Assert.Equal(0, f.Budget.Spent.Count, "no payment on refusal");
                }
            }
        }

        public static void ExplicitFlySurvivesTheGroundedWingsSpeedOnTheFirstTick()
        {
            var f = new Flight(null, spell: true);
            f.Context.Source = "Fly#7";
            f.TakeoffSpeed = token => token == "Fly#7" ? 6f : 3f;
            f.Budget.Speed = 6f;
            f.Fly(.5f);
            // The button's temporary spell preference has ended. The grounded
            // generic speed would now come from Wings until the first placement.
            f.Budget.Speed = 3f;
            f.Order.Tick(.1f);
            Assert.True(f.Body.NativeHeight > 0 && !f.Order.Finished, "pending Fly took its first step: " + f.Order.Reason);
            f.Budget.Speed = 6f;
            f.Complete(60);
            Assert.Near(.5f / 6f, f.Order.SpentSeconds, "exact spell speed");
            Assert.Equal("Fly#7", f.Controls.SourceOf(f.Body.Id), "selected effect");
        }

        // Diagnostic run only. Emit a new order on a synthetic turn for each case,
        // with the actual controller, budget reader and placed height from the fixture.
        internal static void PrintSamples(System.IO.TextWriter output)
        {
            output.WriteLine("fps\tsource\taction\tframe\tseconds\theight_m\tplaced_m\tquote_m\tspent_m\tleft_m\tstate");
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (bool spell in new[] { false, true })
            {
                Sample("launch", null, .5f);
                Sample("climb", 1.25f, 3.5f);
                Sample("land", 4f, null);

                void Sample(string action, float? start, float? target)
                {
                    var f = new Flight(start, 18f, spell);
                    f.Fly(target);
                    for (int frame = 0; frame <= fps * 10; frame++)
                    {
                        if (frame > 0) f.Order.Tick(1f / fps);
                        if (frame % (fps / 4) == 0 || f.Order.Finished)
                        {
                            float left = f.Budget.Remaining * f.Budget.Speed;
                            string source = spell ? "Fly" : "Wings";
                            string state = f.Order.Reason ?? "moving";
                            output.WriteLine(FormattableString.Invariant(
                                $"{fps}\t{source}\t{action}\t{frame}\t{(double)frame / fps:F6}\t{f.Body.NativeHeight:F6}\t{f.Body.Elevation - f.Body.Surface:F6}\t{f.Order.Quote.CostMetres:F6}\t{f.Used:F6}\t{left:F6}\t{state}"));
                        }
                        if (!f.Order.Finished) continue;
                        Assert.Near(target ?? 0f, f.Body.NativeHeight, "sample finished at the wrong height");
                        Assert.Near(f.Order.Quote.CostMetres, f.Used, "sample price");
                        Assert.Near(18f - f.Used, f.Budget.Remaining * f.Budget.Speed, "sample turn balance");
                        return;
                    }
                    throw new InvalidOperationException("No terminal sample for " + action);
                }
            }
        }

        public static void ClimbAndDescentFollowTheMechanicalCarrierAtDifferentFrameRates()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (bool spell in new[] { false, true })
            {
                var f = new Flight(1.25f, 4.5f, spell);
                f.Fly(3.50f);
                Assert.Near(1.25f, f.Body.NativeHeight, "no teleport");
                for (int i = 0; i < fps / 2; i++)
                {
                    f.Order.Tick(1f / fps);
                    Assert.Near(f.Order.Height, f.Body.NativeHeight, "mechanics match");
                    Assert.Near(10f + f.Order.Height, f.Body.Elevation, "visible placement");
                    Assert.Near(2f * (f.Order.Height - 1.25f), f.Used, "earned movement");
                }
                Assert.True(f.Order.Height > 1.25f && f.Order.Height < 3.50f, "intermediate sample");
                f.Complete(fps);
                Assert.Equal("arrived", f.Order.Reason, "exact budget arrives");
                Assert.Near(3.5f, f.Body.NativeHeight, "target");
                Assert.Near(0f, f.Budget.Remaining, "full price");
                f.Order.Tick(1);
                Assert.Near(4.5f, f.Used, "no second charge");
                var shortFlight = new Flight(1.25f, 4.499f, spell);
                Assert.True(!shortFlight.Controls.ExecuteTo(shortFlight.Body, 3.50f, shortFlight.Context).Accepted, "short");
                Assert.Equal(0, shortFlight.Budget.Spent.Count, "free refusal");
            }
        }

        public static void PauseAndStopCannotFinishTheOldOrder()
        {
            var f = new Flight(1.37f);
            f.Fly(2.97f);
            f.Order.Tick(f.Order.Duration / 2);
            Assert.Near(2.17f, f.Body.NativeHeight, "halfway");
            f.Order.Tick(0);
            Assert.Near(1.6f, f.Used, "pause freezes spend");
            f.Order.Stop();
            f.Order.Tick(10);
            Assert.Near(2.17f, f.Body.NativeHeight, "stopped");
            Assert.Near(1.6f, f.Used, "one progress charge");
            f.Fly(4.2f);
            f.Budget.NextTurn("valerie");
            f.Order.Tick(1);
            Assert.Near(2.17f, f.Body.NativeHeight, "new turn");
            Assert.Near(6f, f.Budget.Remaining, "no late price");
        }

        public static void LandingChargesOnlyProgressAndTransfersAtExactHeight()
        {
            foreach (bool spell in new[] { false, true })
            {
                var f = new Flight(4, spell ? 2 : 4, spell);
                f.Fly(null);
                f.Order.Tick(f.Order.Duration / 2);
                Assert.Near(2f, f.Body.NativeHeight, "mid landing");
                Assert.True(f.Order.CanRedirect, "still high enough");
                Assert.Near(spell ? 1 : 2, f.Used, "half price");
                f.Order.Transfer();
                f.Order.Tick(30);
                Assert.Near(2f, f.Body.NativeHeight, "no old write");
                Assert.Near(spell ? 1 : 2, f.Used, "no charge during transfer");
                f.Fly(null);
                f.Order.Tick(0.85f * f.Order.Duration);
                Assert.True(f.Body.NativeHeight > 0 && f.Body.NativeHeight < 0.5f && !f.Order.CanRedirect, "flare");
                f.Order.Stop();
                f.Complete(60);
                Assert.True(!f.Controller.IsAirborne(f.Body.Id), "touchdown");
                Assert.Near(0f, f.Body.NativeHeight, "carrier restored");
                Assert.Near(0f, f.Budget.Remaining, "no landing fee");
            }
        }

        public static void PaidReversalKeepsOnlyTheRevisedPriceUntilTheSecondAnswer()
        {
            foreach (int fps in new[] { 24, 60, 144 })
            foreach (float from in new[] { 2f, 4f })
            foreach (float distance in new[] { 0f, 3f })
            {
                var f = new Flight(from);
                f.Fly(6f - from);
                var old = f.Order;
                var review = new RouteWindow(0);
                AimQuote Price() => AimPlan.Quote(old.Height, from, distance, null, CombatMode.TurnBased, true, 18);
                old.Tick(old.Duration / 2f);
                var first = AimApproval.Of(Price());
                old.Tick(1f / fps);
                var revised = Price();
                Assert.True(first.RedirectRefusal(revised, old.Height, false, true, false) != null, "higher price refused");
                float partial = old.SpentMetres, height = old.Height;
                review.Offer(old, .1f);
                old.Tick(.2f, review.Reviewing(old, .3f));
                review.Recheck(old, .3f);
                old.Tick(1f / fps, review.Reviewing(old, .3f + 1f / fps));
                Assert.Near(height, old.Height, "read and verify");
                Assert.Near(partial, old.SpentMetres, "no review debit");
                Assert.Null(AimApproval.Of(revised).RedirectRefusal(Price(), old.Height, false, true, false), "second confirmation");
                old.Stop();
                review.EndReview();
                f.Fly(from);
                f.Complete(fps);
                old.Tick(1f);
                Assert.Near(from, f.Body.NativeHeight, "reversed");
                Assert.Near(partial + revised.CostMetres - distance, 18 - f.Budget.Remaining * 3, "two vertical debits only");
            }
        }

        public static void EndingAReviewCannotReleaseAnotherHoldOrAdvanceTheEasingClock()
        {
            var f = new Flight(2f);
            var other = new Flight(2f);
            f.Fly(4f);
            other.Fly(4f);
            var review = new RouteWindow(0);
            review.Offer(f.Order, 0);
            f.Order.Tick(.4f, review.Reviewing(f.Order, .4f));
            other.Order.Tick(.1f, review.Reviewing(other.Order, .1f));
            Assert.True(other.Order.Height > 2f, "unrelated flyer");
            Assert.True(f.Order.Hold(), "independent UI hold");
            review.EndReview();
            f.Order.Tick(.2f, review.Reviewing(f.Order, .6f));
            Assert.Near(2f, f.Order.Height, "still held");
            f.Order.Resume();
            review.Offer(f.Order, 1f);
            f.Order.Tick(.1f, review.Reviewing(f.Order, 2.6f));
            Assert.Near(other.Order.Height, f.Order.Height, "no catch-up");
            review.Offer(f.Order, 3f);
            f.Budget.NextTurn(f.Body.Id);
            f.Order.Tick(.1f, review.Reviewing(f.Order, 3.1f));
            Assert.True(f.Order.Finished, "turn change interrupts even under review");
        }

        public static void ControllerLandKeepsTheRenderedPriceForThePressFrame()
        {
            foreach (bool combat in new[] { true, false })
            foreach (float from in new[] { 1f, 3f })
            {
                var f = new Flight(from, combat: combat);
                f.Fly(4f - from);
                var interrupted = f.Order;
                interrupted.Tick(interrupted.Duration * .5f);
                var rendered = f.Controls.Quote(f.Body, null, f.Context);
                interrupted.Tick(1f / 60f, landingPress: true);
                var actual = f.Controls.Quote(f.Body, null, f.Context);
                Assert.True(PadDestinationInput.SameLanding(rendered, actual), "land price changed before reading Y");
                float paid = interrupted.SpentSeconds;
                interrupted.Transfer();
                f.Fly(null);
                f.Complete(60);
                interrupted.Tick(1f);
                Assert.Near(paid, interrupted.SpentSeconds, "never debit interrupted motion again");
                Assert.True(f.Body.Grounded, "one touchdown");
                Assert.Near(combat ? (from < 2f ? 4f : 3f) : 0f, (paid + f.Order.SpentSeconds) * f.Budget.Speed, "interrupted step plus landing");
            }
        }

        public static void AHeldPressFreezesOneClimbAndARefusedLandingPreservesTheOrder()
        {
            var f = new Flight(4f, 2f);
            f.Fly(5f);
            var order = f.Order;
            order.Tick(order.Duration / 2f);
            Assert.True(order.Hold() && !order.Hold(), "only one holder");
            order.Tick(8f);
            Assert.Near(4.5f, f.Body.NativeHeight, "held at actual height");
            Assert.Near(1f, f.Used, "no charge during hold");
            var landing = f.Controls.Execute(f.Body, FlightCommand.Land, f.Context);
            Assert.True(!landing.Accepted && ReferenceEquals(order, f.Order), "unaffordable landing cannot take over");
            order.Resume();
            f.Complete(60);
            Assert.Near(5f, f.Body.NativeHeight, "old order resumes");
            Assert.Near(2f, f.Used, "one price");
            Assert.True(!order.Hold(), "completed order cannot be held");
        }

        public static void HoldingAnOrderCannotHideTurnLossOrACompetingDebit()
        {
            var f = new Flight(4f, 4f);
            f.Fly(null);
            f.Order.Tick(f.Order.Duration / 2f);
            Assert.True(f.Order.Hold(), "valid hover");
            f.Budget.Spend(f.Body.Id, .1f);
            f.Order.Tick(.1f);
            Assert.True(f.Order.Finished, "end a now-unaffordable landing");
            f.Order.Resume();
            f.Order.Tick(10f);
            Assert.Near(2f, f.Body.NativeHeight, "no late drop");
            Assert.Near(2f, f.Used, "only earned cost");
        }

        public static void PageUpRisesFromGroundAndExplorationCreatesNoBudget()
        {
            foreach (bool combat in new[] { false, true })
            {
                var f = new Flight(null, 0.5f, combat: combat);
                var result = f.Controls.Execute(f.Body, FlightCommand.Ascend, f.Context);
                Assert.True(result.Accepted && result.Pending, "PageUp accepted");
                f.Order.Tick(f.Order.Duration / 2);
                Assert.Near(0.25f, f.Body.NativeHeight, "rising");
                f.Complete(60);
                Assert.Near(0.5f, f.Body.NativeHeight, "minimum hover");
                Assert.Near(combat ? 0.5f : 0f, f.Used, "separate price");
                Assert.True(f.Budget.Spent.Count == 0 || combat, "no artificial movement");
            }
        }

        public static void ACombinedRisePaysTheMinimumFirstAndOnlyThenTheClimb()
        {
            foreach (bool spell in new[] { false, true })
            {
                var f = new Flight(null, 2.5f, spell);
                f.Fly(1.5f);
                Assert.Near(2.5f, f.Order.Quote.Metres, "half a metre plus a metre at climbing rate");
                f.Order.Tick(f.Order.Duration * .25f);
                Assert.True(f.Order.Height > 0f && f.Order.Height < .5f, "rising through the minimum");
                Assert.Near(f.Order.Height, f.Used, "initial rise is priced separately");
                f.Order.Tick(f.Order.Duration * .25f);
                Assert.Near(.75f, f.Body.NativeHeight, "at the first quarter metre of climb");
                Assert.Near(1f, f.Used, "actual minimum and earned climb");
                f.Order.Stop();
                f.Order.Tick(1f);
                Assert.Near(1f, f.Used, "no fee for the unflown remainder");
                f.Fly(1.5f);
                f.Complete(144);
                Assert.Near(0f, f.Budget.Remaining, "exact remaining price");
            }
        }

        public static void UnrelatedDebitAndUnpaidGlideCannotOverspend()
        {
            var f = new Flight(4, 4);
            f.Context.OutstandingMetres = 0.01f;
            Assert.True(!f.Controls.Execute(f.Body, FlightCommand.Land, f.Context).Accepted, "reserve the glide's earned price");
            Assert.Near(4f, f.Body.NativeHeight, "refusal leaves prior course alone");
            f.Context.OutstandingMetres = 0f;
            f.Fly(null);
            f.Order.Tick(f.Order.Duration / 2);
            f.Budget.Spend(f.Body.Id, 0.1f);
            f.Order.Tick(2);
            Assert.Near(2f, f.Body.NativeHeight, "stopped at last affordable height");
            Assert.Near(2f, f.Used, "no duplicate debit");
        }

        // The engine accumulates time used and subtracts that float from the action allowance.
        private sealed class Cooldown : IMovementBudget
        {
            public float Used;
            public bool IsActing(string id) => true;
            public object TurnIdentity(string id) => this;
            public float SpeedMetresPerSecond(string id) => 3f;
            public float RemainingSeconds(string id) => Math.Max(0f, 6f - Used);
            public void Spend(string id, float seconds) { Used += seconds; }
        }

        public static void ExactLastMoveSurvivesNativeCooldownRounding()
        {
            foreach (int fps in new[] { 24, 60, 144, 240 })
            foreach (float height in new[] { 0.5f, 1.37f, 4.2f, 9f })
            foreach (bool spell in new[] { false, true })
            {
                var f = new Flight(height, spell: spell);
                float price = height * (spell ? .5f : 1f);
                var budget = new Cooldown { Used = 6f - price / 3f };
                f.Context.Budget = budget;
                f.Fly(null);
                f.Complete(fps);
                string sample = "height " + height + " fps " + fps + " spell " + spell;
                Assert.Equal("arrived", f.Order.Reason, sample);
                Assert.True(f.Body.Grounded && budget.Used <= 6f, sample);
                Assert.Near(price, f.Used, sample);
                Assert.Near(6f, budget.Used, sample);
            }
        }

        public static void TimedQuotesCannotRetireAnOrderWithAShortBalance()
        {
            var f = new Flight(4f, 4f - .0001f);
            var quote = f.Controls.Quote(f.Body, null, f.Context);
            Assert.True(!quote.Allowed, "refuse a short balance up front");
            Assert.True(!f.Controls.ExecuteTo(f.Body, null, f.Context).Accepted, "do not replace an active order");
            Assert.Null(f.Order, "no callback");
            Assert.Near(4f, f.Body.NativeHeight, "keeps height");
        }

        public static void TerminalDescentPaysOnlyForTheGroundStoreIncludingRetries()
        {
            foreach (string retry in new[] { "write", "after", "placement" })
            {
                var f = new Flight(4f, 2f, true);
                f.Fly(null);
                f.Order.Tick(f.Order.Duration / 2f);
                if (retry == "write") f.Body.FailWrites = 1;
                if (retry == "after") f.Body.FailWritesAfterEffect = 1;
                if (retry == "placement") f.Body.FailPlacements = 1;
                f.Order.Tick(f.Order.Duration);
                Assert.Equal(1, f.Controller.PendingReleaseCount, retry);
                Assert.Near(retry == "placement" ? 2f : 1f, f.Used, "charge on confirmed store " + retry);
                for (int i = 0; i < 3; i++)
                {
                    f.Controller.Tick();
                    f.Order.Tick(1f);
                }
                Assert.True(f.Body.Grounded && f.Order.Finished, "complete " + retry);
                Assert.Near(2f, f.Used, "one full landing " + retry);
                Assert.Near(0f, f.Budget.Remaining, "actual spend " + retry);
                Assert.Equal(2, f.Budget.Spent.Count, "halfway and once at touchdown " + retry);
            }
        }

        public static void RecoveryAfterAnInterruptedLaunchOrTransferNeverBillsTouchdown()
        {
            var launch = new Flight(null, 4f);
            launch.Fly(.5f);
            launch.Order.Tick(launch.Order.Duration / 2f);
            launch.Order.Stop();
            launch.Complete(60);
            Assert.True(launch.Body.Grounded, "recover low launch");
            Assert.Near(.25f, launch.Used, "no landing fee for a stopped launch");

            foreach (string interruption in new[] { "transfer", "turn", "failed store" })
            {
                var f = new Flight(.5f, 4f);
                f.Fly(null);
                f.Order.Tick(f.Order.Duration / 2f);
                f.Budget.Speed = 2f;
                f.Order.Tick(.1f);
                if (interruption == "turn") f.Budget.NextTurn(f.Body.Id);
                if (interruption == "transfer") f.Order.Transfer();
                if (interruption == "failed store") f.Body.FailWrites = 1;
                f.Order.Tick(.1f);
                Assert.Near(.25f / 3f, f.Order.SpentSeconds, interruption);
                if (interruption != "failed store") continue;
                f.Controller.Tick();
                f.Order.Tick(.1f);
                Assert.Near(.5f / 3f, f.Order.SpentSeconds, "one payment after the confirmed retry");
            }
        }

        public static void LowPaidLandingSettlesTheAvailableOriginalTurnBalance()
        {
            var f = new Flight(.5f, .5f);
            f.Fly(null);
            f.Order.Tick(f.Order.Duration / 2f);
            Assert.Near(.25f, f.Body.NativeHeight, "inside the final half metre");
            Assert.Near(.25f, f.Used, "partial charge");
            f.Budget.Spend(f.Body.Id, .05f / f.Budget.Speed);
            f.Complete(60);
            Assert.True(f.Body.Grounded, "safe touchdown");
            Assert.Near(.45f, f.Used, "only the available landing balance");
            Assert.Near(0f, f.Budget.Remaining, "the independent spend stands");
        }

        public static void LowPaidLandingWithSpeedChangeChargesTheOriginalQuote()
        {
            var f = new Flight(.5f, 4f);
            f.Fly(null);
            f.Order.Tick(f.Order.Duration / 2f);
            f.Budget.Speed = 6f;
            f.Complete(60);
            Assert.True(f.Body.Grounded, "touchdown");
            Assert.Near(.5f / 3f, f.Order.SpentSeconds, "original speed and price");
        }

        public static void ADeferredLandingCannotBillAnotherTurnOrLostSourceOrOverdraw()
        {
            foreach (string loss in new[] { "turn", "source", "debit", "writer" })
            {
                var f = new Flight(4f, 4f);
                f.Fly(null);
                f.Order.Tick(f.Order.Duration / 2f);
                f.Body.FailWrites = 1;
                f.Order.Tick(f.Order.Duration);
                if (loss == "turn") f.Budget.NextTurn("valerie");
                if (loss == "source") f.Controller.OnSourceLost(f.Body.Id);
                if (loss == "debit") f.Budget.Spend(f.Body.Id, 1f / 3f);
                if (loss == "writer") f.Body.ForeignWrite(5f);
                f.Controller.Tick();
                f.Order.Tick(1f);
                Assert.True(f.Order.Finished && f.Controller.OwnedCount == 0, loss);
                Assert.Near(loss == "writer" ? 5f : 0f, f.Body.NativeHeight, loss);
                Assert.Near(loss == "debit" ? 3f : 2f, f.Used, "only earned and available movement " + loss);
                Assert.True(f.Budget.Remaining >= 0, loss);
            }
        }
    }
}
