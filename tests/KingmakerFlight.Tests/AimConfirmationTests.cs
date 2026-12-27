using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Codex rounds 10 and 11 (R2-F7, R11-F1): a moving flyer's confirmation through the production handling both devices run
    /// (AimConfirmation: the rendered offer, the press's one reading, the preview and verification requests and their
    /// callbacks, the redirect approval, the movement review hold, the cancellations and the decision with its effects),
    /// against a fake game. Each frame runs as its adapter runs it: the pad's as FlightPadDestinations.PreparePad does (the
    /// press's one reading, the button gate with the button's held state and its fresh edge, Back, the answer to an
    /// unapproved press, the early return while a press waits) and then FlightAim.Poll's PadFrame; the mouse's as
    /// FlightDestinations does (Escape and a click replacing a pending one in PrepareMouse, the click, then PollMouse's pending
    /// frame or preview). The fake supplies a controlled clock, a pathfinder whose callbacks are delivered when the test says
    /// and judged by the search window's own generation check (a replaced or timed-out search's answer is discarded), the
    /// preview's refresh when the flyer has moved off its route's start, a moving owner the test can change, and counted
    /// effects. The movement review hold is the aim's own RouteWindow, opened, renewed and ended by the production methods
    /// (OfferReview, the press's Recheck, the refusal's review, the timeout, an edit's Motion); the fake reads it through
    /// AimConfirmation.Holds, as the adapter's walk does. The counts are the fake's; the native cells observe the game's own.
    /// </summary>
    public static class AimConfirmationTests
    {
        private const float Frame = 1f / 60f;

        // The adapter's message on a timeout (FlightAim.TimeOut), after the character's name.
        private const string TimedOutMessage = "the route check timed out. Confirm again to fly.";

        private static AimQuote Price(float cost, ManeuverCost pilot = null) =>
            new AimQuote { FromHeight = 1.5f, ToHeight = 1.5f, Sequence = AimSequence.MoveOnly, Charged = true, CostMetres = cost, Terms = "3.048|Wings|7|12", Pilot = pilot };

        private static ManeuverCost SteepClimb() => ManeuverCost.Of(0f, 1.42f, 3.5f, (BendPlan)null);

        private sealed class Search
        {
            public int Generation;
            public string Route;
        }

        private sealed class Game : IAimWorld<string>
        {
            public readonly AimConfirmation<string, int> C;
            private readonly PadDestinationInput pad = new PadDestinationInput();
            public readonly Dictionary<string, AimQuote> Prices = new Dictionary<string, AimQuote>();
            public readonly List<string> Messages = new List<string>();
            public readonly bool PadDevice;
            public float Now { get; set; }
            public bool Paused { get; set; }
            public bool TurnBased { get; set; } = true;
            public object Owner = new object();
            public int Position;
            private bool displaced;

            // The pathfinder's outstanding searches, newest last; each answer is judged by the search window's generation.
            private readonly List<Search> searches = new List<Search>();
            public string NextRoute = "r1";
            public int PreviewRequests, VerifyRequests, Discarded;

            public int Draws, SearchingDraws, Holds, TimeOuts, RouteRefusals, TermsOffered, OrderCancels, Refusals, Rolls, Dispatches, ConfirmsAfterEnd;
            public float Charged;
            public bool RollPasses = true;
            public bool Ended { get; private set; }
            public string Cleared, PadFeedback;

            public Game(bool pad, float start)
            {
                PadDevice = pad;
                Now = start;
                C = new AimConfirmation<string, int>(r => r, new RouteWindow(start));
                // The pad's input starts neutral (armed), as it is before any press.
                this.pad.Sample(0f, false, false, false, false, false, false);
            }

            public bool Pad => PadDevice;
            public bool Waiting => C.Waiting;
            public bool HasRoute => C.Route != null;

            /// <summary>The moving order is held for review, as the adapter's walk asks it (FlightHandoff.Reviewing).</summary>
            public bool Holding => !Ended && Owner != null && C.Holds(Owner, Now);

            public void RequestRoute()
            {
                if (C.CommitRequested && !C.VerticalOnly && C.Window.Expired(Now)) return;
                C.Window.Asked();
                displaced = false;
                searches.Add(new Search { Generation = C.Search.Begin(), Route = NextRoute });
                C.Route = C.FoundRoute = null;
                C.RouteProblem = AimRoute.Pending;
                C.Waiting = true;
                if (C.CommitRequested) VerifyRequests++; else PreviewRequests++;
            }

            private void Answer(Search search)
            {
                searches.Remove(search);
                if (Ended || !C.Search.Accepts(search.Generation, true, C.Waiting)) { Discarded++; return; }
                if (!C.Answering(Now)) return;
                C.Route = C.FoundRoute = search.Route;
                C.RouteProblem = search.Route == null ? AimRoute.NoRoute : null;
            }

            /// <summary>The newest search's callback (late ones are judged as the agent's are).</summary>
            public void Deliver()
            {
                if (searches.Count > 0) Answer(searches[searches.Count - 1]);
            }

            /// <summary>The callback of a search a newer request replaced.</summary>
            public void DeliverReplaced()
            {
                if (searches.Count > 1) Answer(searches[0]);
            }

            public void ServeSearch() { }
            public bool RefreshMovingStart() => false;

            // FlightAim.TimeOut: the confirmation's timeout, the quote from where the flyer is, the message, the drawing.
            public void TimedOut()
            {
                TimeOuts++;
                C.TimeOut(Now);
                C.Quote = Requote();
                Messages.Add(TimedOutMessage);
                Draw();
            }

            public object MovingOwner => Owner;
            public float? Height => 1.5f;
            public bool Continuing => Owner != null && ReferenceEquals(C.ApprovedOwner, Owner);
            public bool HasDestination => true;
            public bool ExplicitDestination => false;
            public bool VerticalMoved => false;
            public bool CanAct => true;
            public bool PointerModeDefault => true;
            public bool SameApprovedPath() => C.Route != null && C.Route == C.ShownRoute;
            public int Count(string route) => 2;
            public string Copy(string route) => route;

            public AimQuote Requote() =>
                C.Route != null && Prices.TryGetValue(C.Route, out AimQuote price) ? price : new AimQuote { Refusal = C.RouteProblem ?? "no route to that point" };

            public AimQuote DecisionQuote() => Requote();
            public void FollowFlyer() { }

            public void Draw()
            {
                Draws++;
                C.Render(Position, Owner, 0f, Now);
                if (C.Offer.LastCue == RenderedCue.Searching) SearchingDraws++;
            }

            // FlightAim.PreviewRouteWhenStill: a flyer moved off its route's start asks again (a moving one keeps a search
            // already waiting; the fake's route never reconnects), and a due preview is asked.
            public void PreviewWhenStill()
            {
                if (C.VerticalOnly) return;
                if (displaced)
                {
                    bool moving = Owner != null;
                    if (moving && C.Waiting) return;
                    C.Search.StartMoved(Now, moving);
                    displaced = false;
                    C.Route = C.FoundRoute = null;
                    C.Waiting = C.QuoteShown = false;
                    C.RouteProblem = AimRoute.Pending;
                }
                if (!C.Waiting && C.Search.PreviewDue(Now, true, true)) RequestRoute();
            }

            /// <summary>The flyer moves off its route's start (the preview refreshes on its next frame).</summary>
            public void Moved()
            {
                Position++;
                displaced = true;
                SearchingDraws = 0;
            }

            /// <summary>A height nudge, as PreparePad makes it (the search window's Motion, then the confirmation's edit).</summary>
            public void Edit()
            {
                C.Search.Motion(Now);
                C.Edited();
            }

            public void RememberCommands() { }
            public void NoteHeld(float allowedAt) => Holds++;
            public void Trace(string note) { }
            public void Show(string message) => Messages.Add(message);
            public void Clear(string reason) { Ended = true; Cleared = reason ?? "cleared"; }
            public void CancelSuperseded() { Ended = true; Cleared = "superseded by a height instruction"; }
            public void CancelBy(string why) { Ended = true; Cleared = why; }
            public void SettleEndedOwner() { }
            public void RefuseRoute(string why) { RouteRefusals++; Messages.Add("cannot fly there: " + why); }
            public void OfferTerms() => TermsOffered++;
            public void ReleaseUnlessHeld() { }
            public void TargetAtHandoff() { }
            public void FollowOverFlyer() { }
            public void ResetRefreshes() { }
            public void Cancel(AimQuote quote, string problem) { OrderCancels++; Ended = true; }
            public void Refuse(AimQuote quote, string problem) { Refusals++; Messages.Add("cannot fly there: " + (problem ?? quote.Refusal)); }

            public bool Roll(AimQuote quote)
            {
                Rolls++;
                if (!RollPasses) Ended = true;
                return RollPasses;
            }

            public void Dispatch(AimQuote quote)
            {
                Dispatches++;
                Charged += quote.CostMetres;
                Ended = true;
            }

            // One frame of the pad as FlightPadDestinations.PreparePad and FlightAim.Poll run it: the press's one reading, the
            // button gate (the button's held state and its fresh edge; nothing while a press waits), Back (it cancels the
            // plan), the answer to an unapproved press, the early return while a press waits, then the frame. After the aim
            // ended the gate still samples the button, and a confirmation it would admit is counted.
            private void PadStep(bool down, bool held, bool back)
            {
                bool waiting = !Ended && C.CommitRequested;
                PressSnapshot? press = Ended ? (PressSnapshot?)null : C.PressAt(C.QuoteShown && C.Quote.Allowed, Owner, Now);
                if (!pad.Sample(0f, held || down || back, false, false, down, press?.Approved == true, waiting)) return;
                if (pad.Back(back, !Ended, 0f)) return;
                if (back || pad.Closing)
                {
                    if (!Ended) Clear(null);
                    return;
                }
                if (Ended)
                {
                    if (pad.Confirm) ConfirmsAfterEnd++;
                    return;
                }
                PadFeedback = C.PadUnapproved(pad) ?? PadFeedback;
                if (waiting)
                {
                    C.PadFrame(false, false, false, null, this);
                    return;
                }
                C.PadFrame(pad.Confirm, false, false, press, this);
            }

            // One frame of the mouse as FlightDestinations runs it: Escape recovers the destination input (the aim is cleared)
            // and a click while one is pending replaces that aim (PrepareMouse), the click (a completed click is one event,
            // whatever the button does after), then PollMouse's pending-click frame or its preview.
            private void MouseStep(bool click, bool escape)
            {
                if (Ended) return;
                if (escape) { Clear(null); return; }
                if (click)
                {
                    if (C.CommitRequested) { Clear(null); return; }
                    C.MouseConfirm(C.PressAt(C.QuoteShown && C.Quote.Allowed, Owner, Now), false, this);
                }
                if (C.CommitRequested) C.MouseFrame(this);
                else C.MousePreview(this);
            }

            /// <summary>One frame: a fresh press (the pad's button down, the mouse's click), the pad's button held, a cancel
            /// (the pad's Back, the mouse's Escape).</summary>
            public void Step(bool press = false, bool held = false, bool cancel = false)
            {
                Now += Frame;
                if (PadDevice) PadStep(press, held, cancel);
                else MouseStep(press, cancel);
            }
        }

        private static string Name(bool pad) => pad ? "pad" : "mouse";

        // Frames until the given time, or until the stop condition holds.
        private static void Pending(Game g, float until, bool held = false, System.Func<bool> stop = null)
        {
            while (g.Now < until - Frame / 2 && (stop == null || !stop())) g.Step(held: held);
        }

        /// <summary>A flyer under a moving order (turn-based), its first preview answered with <paramref name="price"/> and shown from 10.0 s.</summary>
        private static Game Shown(bool pad, AimQuote price)
        {
            var g = new Game(pad, 9.5f);
            g.Prices["r1"] = price;
            // The preview, after its dwell (bounded: a regression that never asks for it fails here, Codex round 12, R12-F1).
            Pending(g, 9.9f, stop: () => g.PreviewRequests > 0);
            Assert.True(g.PreviewRequests == 1, Name(pad) + ": the first preview is asked within its dwell");
            g.Deliver();
            Pending(g, 10f);
            Assert.True(g.C.Offer.LastCue == RenderedCue.Allowed && g.C.QuoteShown && g.Messages.Count == 0, Name(pad) + ": the price is shown");
            return g;
        }

        /// <summary>The price 5 m shown at 10.0 s, then the flyer moved off its route: the preview asks again on the next frame.</summary>
        private static Game Moving(bool pad)
        {
            var g = Shown(pad, Price(5f));
            g.Moved();
            return g;
        }

        public static void APressOnTheSecondSearchingFrameIsHeldAndCommitsOnce()
        {
            foreach (bool pad in new[] { true, false })
            {
                var g = Moving(pad);
                g.Step();
                g.Step();
                Assert.True(g.SearchingDraws == 2 && g.PreviewRequests == 2, Name(pad) + ": two searching frames, the preview asked again (" + g.SearchingDraws + ", " + g.PreviewRequests + ")");
                g.Step(press: true, held: true);
                Assert.True(g.Holds == 1 && g.C.CommitRequested && g.VerifyRequests == 1, Name(pad) + ": held, the verification asked");
                g.Step(held: true);
                g.Step(held: true);
                Assert.True(g.Dispatches == 0 && g.C.CommitRequested, Name(pad) + ": waits on its second pending frame");
                g.Deliver();
                g.Step(held: true);
                Assert.True(g.Dispatches == 1 && g.Charged == 5f && g.Rolls == 0 && g.Refusals == 0, Name(pad) + ": one dispatch at the shown price");
                // The button stays down after the order: the gate admits no further confirmation, nothing is asked or done again.
                Pending(g, g.Now + .5f, held: true);
                Assert.True(g.Dispatches == 1 && g.Holds == 1 && g.VerifyRequests == 1 && g.ConfirmsAfterEnd == 0 && !g.Holding,
                    Name(pad) + ": nothing repeated after it (" + g.ConfirmsAfterEnd + " confirmations admitted)");
            }
        }

        public static void EitherSideOfHalfASecond()
        {
            foreach (bool pad in new[] { true, false })
            {
                var inside = Moving(pad);
                Pending(inside, 10.49f);
                inside.Step(press: true);
                Assert.True(inside.Holds == 1 && inside.C.CommitRequested, Name(pad) + ": a press 0.49 s after the price is held");
                inside.Deliver();
                inside.Step();
                Assert.True(inside.Dispatches == 1, Name(pad) + ": and commits once");

                var beyond = Moving(pad);
                Pending(beyond, 10.51f);
                beyond.Step(press: true);
                Assert.True(beyond.Holds == 0, Name(pad) + ": a press 0.51 s after the price holds nothing");
                if (pad)
                    Assert.True(!beyond.C.CommitRequested && beyond.VerifyRequests == 0 && beyond.PadFeedback == PressFeedback.StillSearching,
                        "pad: nothing confirmed; the press is answered (" + beyond.PadFeedback + ")");
                beyond.Deliver();
                Pending(beyond, beyond.Now + .3f);
                Assert.True(beyond.Dispatches == 0 && beyond.Rolls == 0 && beyond.Charged == 0f, Name(pad) + ": nothing dispatched, rolled or charged");
                if (!pad)
                    Assert.True(beyond.TermsOffered == 1 && beyond.Messages.Contains("Check the movement cost and click again to fly."), "mouse: its unapproved click is asked to check the price and click again");
            }
        }

        public static void ThePreviewAnswerJustBeforeOrAfterThePress()
        {
            foreach (bool pad in new[] { true, false })
            {
                // Just before: the answer changes the route the press reads, but the screen still shows the search; the press
                // holds the offer last drawn, and the verification decides it.
                var before = Moving(pad);
                before.Step();
                before.Step();
                before.Deliver();
                Assert.True(before.C.Route == "r1" && before.C.Offer.LastCue == RenderedCue.Searching, Name(pad) + ": the preview's answer arrived after the last draw");
                before.Step(press: true);
                Assert.True(before.Holds == 1 && before.C.ShownRoute == "r1" && before.VerifyRequests == 1, Name(pad) + ": the press holds the drawn offer and asks to verify");
                before.Deliver();
                before.Step();
                Assert.True(before.Dispatches == 1, Name(pad) + ": one dispatch");

                // Just after: the preview's search was replaced by the verification's; its late callback changes nothing.
                var after = Moving(pad);
                after.Step();
                after.Step();
                after.Step(press: true);
                after.DeliverReplaced();
                Assert.True(after.Discarded == 1 && after.C.Waiting && after.C.Route == null, Name(pad) + ": the replaced preview's answer is discarded");
                after.Step();
                after.Deliver();
                after.Step();
                Assert.True(after.Dispatches == 1 && after.VerifyRequests == 1, Name(pad) + ": the verification's answer commits once");

                // A verification that finds another route than the one drawn: refused, nothing dispatched.
                var other = Moving(pad);
                other.Step();
                other.Step();
                other.NextRoute = "r2";
                other.Prices["r2"] = Price(5f);
                other.Step(press: true);
                other.Deliver();
                other.Step();
                Assert.True(other.Dispatches == 0 && (pad ? other.RouteRefusals == 1 : other.TermsOffered == 1), Name(pad) + ": another route is not the approved one");
            }
        }

        // A press on the shown price (no movement), its verification answered with <paramref name="answer"/>.
        private static Game Answered(bool pad, AimQuote answer, bool held = false)
        {
            var g = Shown(pad, Price(5f));
            g.Step(press: true, held: held);
            Assert.True(g.C.CommitRequested && g.VerifyRequests == 1, Name(pad) + ": the press asks to verify the shown route");
            g.Prices["r1"] = answer;
            g.Deliver();
            g.Step(held: held);
            return g;
        }

        public static void TheAnswersTermsDecide()
        {
            foreach (bool pad in new[] { true, false })
            {
                var cheaper = Answered(pad, Price(4.5f));
                Assert.True(cheaper.Dispatches == 1 && cheaper.Charged == 4.5f, Name(pad) + ": cheaper: one dispatch at its price");
                var dearer = Answered(pad, Price(5.1f));
                Assert.True(dearer.Dispatches == 0 && dearer.Rolls == 0 && dearer.Charged == 0f && (pad ? dearer.Refusals == 1 : dearer.TermsOffered == 1),
                    Name(pad) + ": dearer: a fresh approval is asked, nothing done");
                var risk = Answered(pad, Price(5f, SteepClimb()));
                Assert.True(risk.Dispatches == 0 && risk.Rolls == 0 && (pad ? risk.Refusals == 1 : risk.TermsOffered == 1), Name(pad) + ": a new check: asked again, never rolled");
                // The fresh approval: the new price is on screen; a fresh press commits it, once.
                Pending(dearer, dearer.Now + .1f);
                Assert.True(dearer.Dispatches == 0 && !dearer.C.Approval.HasValue, Name(pad) + ": the old approval is not reused");
                dearer.Step(press: true);
                dearer.Deliver();
                Pending(dearer, dearer.Now + .1f);
                Assert.True(dearer.Dispatches == 1 && dearer.Charged == 5.1f, Name(pad) + ": a fresh press on the new price commits once");
            }
        }

        public static void AShownCheckIsRolledOnceAndAFailureDoesNothingMore()
        {
            foreach (bool pad in new[] { true, false })
            {
                var g = Shown(pad, Price(5f, SteepClimb()));
                g.Step(press: true);
                g.Deliver();
                g.Step();
                Assert.True(g.Rolls == 1 && g.Dispatches == 1, Name(pad) + ": the shown check rolled once, then the order");
                var failed = Shown(pad, Price(5f, SteepClimb()));
                failed.RollPasses = false;
                failed.Step(press: true, held: true);
                failed.Deliver();
                Pending(failed, failed.Now + .3f, held: true);
                Assert.True(failed.Rolls == 1 && failed.Dispatches == 0 && failed.Charged == 0f && failed.ConfirmsAfterEnd == 0,
                    Name(pad) + ": a failed check: nothing dispatched or charged, never rolled again");
            }
        }

        public static void InvalidationsWhileThePressWaits()
        {
            foreach (bool pad in new[] { true, false })
            {
                // An owner change (the flyer is now under another order): not the approved order.
                var owner = Moving(pad);
                owner.Step();
                owner.Step();
                owner.Step(press: true);
                owner.Owner = new object();
                owner.Deliver();
                owner.Step();
                Assert.True(owner.Dispatches == 0 && (pad ? owner.Refusals == 1 : owner.TermsOffered == 1), Name(pad) + ": owner change: asked again, nothing done");

                // A height instruction since the press: it stands, the press is cancelled.
                var height = Moving(pad);
                height.Step();
                height.Step();
                height.Step(press: true);
                height.C.HeightInstructed = true;
                height.Deliver();
                height.Step();
                Assert.True(height.Ended && height.Dispatches == 0 && height.Rolls == 0, Name(pad) + ": a height instruction cancels it");

                // The game's Stop: the press is not carried out.
                var stop = Moving(pad);
                stop.Step();
                stop.Step();
                stop.Step(press: true);
                stop.C.Superseded = "stopped";
                stop.Deliver();
                stop.Step();
                Assert.True(stop.Ended && stop.Dispatches == 0, Name(pad) + ": Stop cancels it" + (pad ? " (" + stop.Cleared + ")" : ""));

                // No answer within the window: timed out with its message, nothing done; the late answer is discarded.
                var expiry = Moving(pad);
                expiry.Step();
                expiry.Step();
                expiry.Step(press: true);
                Pending(expiry, expiry.Now + 1.6f);
                Assert.True(expiry.TimeOuts == 1 && expiry.Messages.Contains(TimedOutMessage) && expiry.Dispatches == 0 && !expiry.C.CommitRequested
                    && !expiry.C.Approval.HasValue, Name(pad) + ": expired, told to confirm again");
                int discarded = expiry.Discarded;
                expiry.Deliver();
                expiry.Step();
                Assert.True(expiry.Discarded == discarded + 1 && expiry.Dispatches == 0 && expiry.Rolls == 0 && expiry.Charged == 0f, Name(pad) + ": its late answer is discarded");

                // The cancel while the press waits, through the device's own handling (the pad's Back in PreparePad, the
                // mouse's Escape in PrepareMouse): the aim ends; its answer then does nothing.
                var cancel = Moving(pad);
                cancel.Step();
                cancel.Step();
                cancel.Step(press: true);
                cancel.Step(cancel: true);
                cancel.Deliver();
                cancel.Step();
                Assert.True(cancel.Ended && cancel.Dispatches == 0 && cancel.Rolls == 0 && cancel.Charged == 0f, Name(pad) + ": cancelled (" + cancel.Cleared + ")");
            }
        }

        public static void AnEditOrASecondPressRenewsNoHold()
        {
            foreach (bool pad in new[] { true, false })
            {
                // An edit while the search runs ends the held offer: the press holds nothing, and its answer approves nothing.
                var edit = Moving(pad);
                edit.Step();
                edit.Edit();
                edit.Step();
                edit.Step(press: true);
                Assert.True(edit.Holds == 0 && edit.Dispatches == 0, Name(pad) + ": no hold after an edit");
                edit.Deliver();
                Pending(edit, edit.Now + .3f);
                edit.Deliver();
                Pending(edit, edit.Now + .3f);
                Assert.True(edit.Dispatches == 0 && edit.Rolls == 0 && edit.Charged == 0f, Name(pad) + ": the answers after the edit dispatch nothing");

                // A second press while the first waits: the pad's gate admits none; the mouse's click replaces the aim.
                var twice = Moving(pad);
                twice.Step();
                twice.Step();
                twice.Step(press: true);
                twice.Step(press: true);
                twice.Deliver();
                Pending(twice, twice.Now + .2f);
                Assert.True(twice.Holds == 1 && twice.VerifyRequests == 1, Name(pad) + ": one hold, one verification");
                Assert.True(pad ? twice.Dispatches == 1 : twice.Dispatches == 0 && twice.Ended, Name(pad) + (pad ? ": the first press commits once" : ": the replaced aim dispatches nothing"));
            }
        }

        /// <summary>
        /// Codex round 11 (R11-F1): the pad's fresh press on the green offer, on the frame the preview's refresh starts a new
        /// search (the flyer has moved off its route's start). The press keeps the offer shown when it was made and waits for
        /// the verification, which decides it on the route, owner, price and risk shown; a changed answer is refused with its
        /// reason, another route is refused, and no answer times out with the instruction to confirm again. Nothing is spent
        /// or rolled without approval. The mouse's click, taken before its frame, does the same.
        /// </summary>
        public static void APressOnTheFrameTheRefreshStartsKeepsTheShownOffer()
        {
            foreach (bool pad in new[] { true, false })
            {
                Game Pressed(string route = "r1")
                {
                    var g = Moving(pad);
                    g.NextRoute = route;
                    g.Step(press: true, held: true);
                    Assert.True(g.C.CommitRequested && g.VerifyRequests == 1 && g.Refusals == 0 && g.RouteRefusals == 0 && g.Messages.Count == 0 && g.Dispatches == 0,
                        Name(pad) + ": the press is kept for the verification (" + string.Join("; ", g.Messages.ToArray()) + ")");
                    return g;
                }

                var same = Pressed();
                same.Deliver();
                same.Step(held: true);
                Assert.True(same.Dispatches == 1 && same.Charged == 5f && same.Rolls == 0, Name(pad) + ": the matching answer: one dispatch at the shown price");

                var dearer = Pressed();
                dearer.Prices["r1"] = Price(5.1f);
                dearer.Deliver();
                dearer.Step(held: true);
                Assert.True(dearer.Dispatches == 0 && dearer.Rolls == 0 && dearer.Charged == 0f
                    && (pad ? dearer.Refusals == 1 && dearer.Messages[0].StartsWith("cannot fly there: ") : dearer.TermsOffered == 1),
                    Name(pad) + ": a dearer answer is refused with its reason (or offered again), nothing spent");

                var other = Pressed("r2");
                other.Prices["r2"] = Price(5f);
                other.Deliver();
                other.Step(held: true);
                Assert.True(other.Dispatches == 0 && other.Charged == 0f
                    && (pad ? other.RouteRefusals == 1 && other.Messages[0] == "cannot fly there: the route changed since the preview; check it again" : other.TermsOffered == 1),
                    Name(pad) + ": another route is refused with its reason");

                var expired = Pressed();
                Pending(expired, expired.Now + 1.6f, held: true);
                Assert.True(expired.TimeOuts == 1 && expired.Messages.Contains(TimedOutMessage) && expired.Dispatches == 0 && expired.Rolls == 0 && expired.Charged == 0f,
                    Name(pad) + ": no answer: timed out, told to confirm again");
                expired.Deliver();
                Pending(expired, expired.Now + .2f, held: true);
                Assert.True(expired.Dispatches == 0 && expired.Charged == 0f, Name(pad) + ": the late answer does nothing");
            }
        }

        // A press on the shown price (turn-based, moving), its verification dearer: the revised terms are offered and the moving
        // order is held for review (the pad's refusal keeps its allowed terms under review; the mouse offers them again).
        private static Game Reviewed(bool pad)
        {
            var g = Answered(pad, Price(5.1f));
            Assert.True(g.Holding && g.Dispatches == 0 && g.Rolls == 0 && g.Charged == 0f && (pad ? g.Refusals == 1 : g.TermsOffered == 1),
                Name(pad) + ": the revised terms hold the moving order for review");
            return g;
        }

        /// <summary>
        /// Codex round 11 (R2-F7): the movement review hold through both devices' sequences. A redirect's revised terms hold
        /// the moving order; it lapses on its own after 1.5 s; a fresh press renews it once for its verification; the timeout, an
        /// edit, the cancel, Stop and a height instruction end it and nothing renews it; a late answer then dispatches, rolls and
        /// spends nothing. Out of turn-based combat no hold is opened.
        /// </summary>
        public static void TheReviewHoldIsOpenedRenewedOnceAndEndedWithoutRenewal()
        {
            foreach (bool pad in new[] { true, false })
            {
                // Unanswered, it lapses after its 1.5 s and nothing is done.
                var lapse = Reviewed(pad);
                float openedAt = lapse.Now;
                Pending(lapse, openedAt + 1.45f);
                Assert.True(lapse.Holding, Name(pad) + ": still held within its 1.5 s");
                Pending(lapse, openedAt + 1.55f);
                Assert.True(!lapse.Holding && lapse.Dispatches == 0 && lapse.VerifyRequests == 1, Name(pad) + ": lapsed, nothing asked or done");

                // A fresh press renews it once, for its verification; with no answer the timeout ends it, and nothing renews it.
                var renewed = Reviewed(pad);
                openedAt = renewed.Now;
                Pending(renewed, openedAt + 1f);
                renewed.Step(press: true);
                Assert.True(renewed.C.CommitRequested && renewed.VerifyRequests == 2, Name(pad) + ": the fresh press asks to verify the revised terms");
                Pending(renewed, openedAt + 1.6f);
                Assert.True(renewed.Holding, Name(pad) + ": renewed past its first 1.5 s while the verification runs");
                Pending(renewed, openedAt + 2.6f);
                Assert.True(renewed.TimeOuts == 1 && renewed.Messages.Contains(TimedOutMessage) && !renewed.Holding, Name(pad) + ": the timeout ends it");
                renewed.Deliver();
                Pending(renewed, renewed.Now + .5f);
                Assert.True(!renewed.Holding && renewed.Dispatches == 0 && renewed.Rolls == 0 && renewed.Charged == 0f, Name(pad) + ": the late answer neither renews it nor does anything");

                // A fresh press whose verification answers in time: one dispatch at the revised price; the hold ends with the aim.
                var taken = Reviewed(pad);
                taken.Step(press: true, held: true);
                taken.Deliver();
                Pending(taken, taken.Now + .3f, held: true);
                Assert.True(taken.Dispatches == 1 && taken.Charged == 5.1f && !taken.Holding && taken.ConfirmsAfterEnd == 0, Name(pad) + ": one dispatch at the revised price");

                // An edit ends it; nothing after renews it.
                var edited = Reviewed(pad);
                edited.Step();
                edited.Edit();
                Assert.True(!edited.Holding, Name(pad) + ": an edit ends it");
                Pending(edited, edited.Now + .5f, held: true);
                Assert.True(!edited.Holding && edited.Dispatches == 0 && edited.Charged == 0f, Name(pad) + ": and nothing renews it");

                // The cancel (the pad's Back, the mouse's Escape) while the renewed verification waits: the aim and its hold end; the
                // answer then does nothing.
                var cancelled = Reviewed(pad);
                cancelled.Step(press: true);
                cancelled.Step(cancel: true);
                Assert.True(cancelled.Ended && !cancelled.Holding, Name(pad) + ": the cancel ends it (" + cancelled.Cleared + ")");
                cancelled.Deliver();
                Pending(cancelled, cancelled.Now + .3f);
                Assert.True(cancelled.Dispatches == 0 && cancelled.Rolls == 0 && cancelled.Charged == 0f && cancelled.Discarded == 1, Name(pad) + ": its answer is discarded");

                // Stop or a height instruction ends it at once.
                var stopped = Reviewed(pad);
                stopped.C.Superseded = "stopped";
                var instructed = Reviewed(pad);
                instructed.C.HeightInstructed = true;
                Assert.True(!stopped.Holding && !instructed.Holding, Name(pad) + ": Stop or a height instruction ends it");

                // The button held through the decision and after the revised terms: no further confirmation, no renewal.
                var held = Answered(pad, Price(5.1f), held: true);
                Pending(held, held.Now + 1.6f, held: true);
                Assert.True(!held.Holding && held.VerifyRequests == 1 && held.Dispatches == 0, Name(pad) + ": a held button confirms nothing more and renews nothing");

                // Out of turn-based combat the revised terms hold nothing.
                var g = Shown(pad, Price(5f));
                g.TurnBased = false;
                g.Step(press: true);
                g.Prices["r1"] = Price(5.1f);
                g.Deliver();
                g.Step();
                Assert.True(!g.Holding && g.Dispatches == 0, Name(pad) + ": real time: no hold");
            }
        }
    }
}
