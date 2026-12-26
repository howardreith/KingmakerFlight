using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Codex round 10 (R2-F7): a moving flyer's confirmation through the production handling both devices now run
    /// (AimConfirmation: the rendered offer, the press's one reading, the pad's button gate and its answer to an unapproved
    /// press, the preview and verification requests and their callbacks, the redirect approval, the cancellations and the
    /// decision with its effects), against a fake game: a controlled clock, a pathfinder whose callbacks are delivered when the
    /// test says (a replaced search's answer discarded, as the agent's generation check does), a moving owner the test can
    /// change, and counted effects. The counts are the fake's; the native cells observe the game's own.
    /// </summary>
    public static class AimConfirmationTests
    {
        private const float Frame = 1f / 60f;

        private static AimQuote Price(float cost, ManeuverCost pilot = null) =>
            new AimQuote { FromHeight = 1.5f, ToHeight = 1.5f, Sequence = AimSequence.MoveOnly, Charged = true, CostMetres = cost, Terms = "3.048|Wings|7|12", Pilot = pilot };

        private static ManeuverCost SteepClimb() => ManeuverCost.Of(0f, 1.42f, 3.5f, (BendPlan)null);

        private sealed class Game : IAimWorld<string>
        {
            public readonly AimConfirmation<string, int> C = new AimConfirmation<string, int>(r => r);
            private readonly PadDestinationInput pad = new PadDestinationInput();
            public readonly Dictionary<string, AimQuote> Prices = new Dictionary<string, AimQuote>();
            public readonly List<string> Messages = new List<string>();
            public bool PadDevice;
            public float Now { get; set; }
            public bool Paused { get; set; }
            public object Owner = new object();
            public int Position;

            // The pathfinder: a newer request replaces the older one, whose callback is then discarded.
            private int generation, answering = -1, staleGeneration = -1;
            private string answerRoute, staleRoute;
            public string NextRoute = "r1";
            public int PreviewRequests, VerifyRequests, StaleDiscarded;

            public int Draws, SearchingDraws, Holds, TimeOuts, RouteRefusals, TermsOffered, OrderCancels, Refusals, Rolls, Dispatches;
            public float Charged;
            public bool RollPasses = true;
            public bool Ended { get; private set; }
            public string Cleared, PadFeedback;

            // The pad's input starts neutral (armed), as it is before any press.
            public Game() { pad.Sample(0f, false, false, false, false, false, false); }

            public bool Waiting => C.Waiting;
            public bool HasRoute => C.Route != null;

            public void RequestRoute()
            {
                if (C.CommitRequested && !C.VerticalOnly && C.Window.Expired(Now)) return;
                if (C.Waiting) { staleGeneration = answering; staleRoute = answerRoute; }
                C.Window.Asked();
                C.Route = C.FoundRoute = null;
                C.RouteProblem = AimRoute.Pending;
                C.Waiting = true;
                generation++;
                if (C.CommitRequested) VerifyRequests++; else PreviewRequests++;
                answering = generation;
                answerRoute = NextRoute;
            }

            /// <summary>The agent's callback for the current search (a preview's or the verification's).</summary>
            public void Deliver()
            {
                if (answering != generation || !C.Answering(Now)) return;
                C.Route = C.FoundRoute = answerRoute;
                C.RouteProblem = answerRoute == null ? AimRoute.NoRoute : null;
                answering = -1;
            }

            /// <summary>The callback of a search a newer request replaced: discarded, nothing changes.</summary>
            public void DeliverReplaced()
            {
                if (staleGeneration < 0 || staleGeneration == generation) return;
                StaleDiscarded++;
                staleGeneration = -1;
            }

            public void ServeSearch() { }
            public bool RefreshMovingStart() => false;

            public void TimedOut()
            {
                TimeOuts++;
                C.Expire();
                C.Quote = Requote();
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

            // The production preview asks again when the flyer moved off its route; the test moves it with Moved.
            public void PreviewWhenStill()
            {
                if (!C.Waiting && C.Route == null && C.RouteProblem == AimRoute.Pending) RequestRoute();
            }

            public void Moved()
            {
                Position++;
                SearchingDraws = 0;
                C.Route = C.FoundRoute = null;
                C.Waiting = C.QuoteShown = false;
                C.RouteProblem = AimRoute.Pending;
            }

            public void EndReview() { }
            public void Recheck(object owner) { }
            public void RememberCommands() { }
            public void NoteHeld(float allowedAt) => Holds++;
            public void Trace(string note) { }
            public void Show(string message) => Messages.Add(message);
            public void Clear(string reason) { Ended = true; Cleared = reason ?? "cleared"; }
            public void CancelSuperseded() { Ended = true; Cleared = "superseded by a height instruction"; }
            public void CancelBy(string why) { Ended = true; Cleared = why; }
            public void SettleEndedOwner() { }
            public void ReviewRedirect() { }
            public void RefuseRoute(string why) { RouteRefusals++; Messages.Add(why); }
            public void OfferTerms() => TermsOffered++;
            public void ReleaseUnlessHeld() { }
            public void TargetAtHandoff() { }
            public void FollowOverFlyer() { }
            public void ResetRefreshes() { }
            public void Cancel(AimQuote quote, string problem) { OrderCancels++; Ended = true; }
            public void Refuse(AimQuote quote, string problem) { Refusals++; Messages.Add(problem ?? quote.Refusal); }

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
            // button gate (a fresh edge; nothing while a commit is pending), the answer to an unapproved press, the frame.
            private void PadStep(bool confirmDown, bool cancel)
            {
                PressSnapshot press = C.PressAt(C.QuoteShown && C.Quote.Allowed, Owner, Now);
                if (!pad.Sample(0f, confirmDown, false, false, confirmDown, press.Approved, C.CommitRequested)) return;
                PadFeedback = C.PadUnapproved(pad) ?? PadFeedback;
                C.PadFrame(pad.Confirm, false, cancel, press, this);
            }

            // One frame of the mouse as FlightDestinations runs it: a ground click (a click while one is pending replaces that
            // aim: PrepareMouse clears it), then PollMouse's pending-click frame or its preview.
            private void MouseStep(bool click)
            {
                if (click)
                {
                    if (C.CommitRequested) { Clear("a new click replaced the pending one"); return; }
                    C.MouseConfirm(C.PressAt(C.QuoteShown && C.Quote.Allowed, Owner, Now), false, this);
                }
                if (C.CommitRequested) C.MouseFrame(this);
                else C.MousePreview(this);
            }

            public void Step(bool press = false, bool cancel = false)
            {
                Now += Frame;
                if (Ended) return;
                if (PadDevice) PadStep(press, cancel);
                else MouseStep(press);
            }
        }

        /// <summary>
        /// A moving flyer (one owner) with the price 5 m shown at 10.0 s, then moved off its route at 10.0 s: the preview asks
        /// again (its answer is delivered only when the test says) and the searching cue is drawn from the next frame.
        /// </summary>
        private static Game Moving(bool pad)
        {
            var g = new Game { PadDevice = pad, Now = 9.9f - Frame };
            g.Prices["r1"] = Price(5f);
            g.Step();                    // asks the preview
            g.Deliver();
            while (g.Now < 10f - Frame / 2) g.Step();
            Assert.True(g.C.Offer.LastCue == RenderedCue.Allowed && g.C.QuoteShown, (pad ? "pad" : "mouse") + ": the price is shown");
            g.Moved();
            return g;
        }

        private static string Name(bool pad) => pad ? "pad" : "mouse";

        private static void Pending(Game g, float until)
        {
            while (g.Now < until - Frame / 2 && !g.Ended) g.Step();
        }

        public static void APressOnTheSecondSearchingFrameIsHeldAndCommitsOnce()
        {
            foreach (bool pad in new[] { true, false })
            {
                var g = Moving(pad);
                g.Step();
                g.Step();
                Assert.True(g.SearchingDraws == 2 && g.PreviewRequests == 2, Name(pad) + ": two searching frames, the preview asked again (" + g.SearchingDraws + ", " + g.PreviewRequests + ")");
                g.Step(press: true);
                Assert.True(g.Holds == 1 && g.C.CommitRequested && g.VerifyRequests == 1, Name(pad) + ": held, the verification asked");
                g.Step();
                g.Step();
                Assert.True(g.Dispatches == 0 && g.C.CommitRequested, Name(pad) + ": waits on its second pending frame");
                g.Deliver();
                g.Step();
                Assert.True(g.Dispatches == 1 && g.Charged == 5f && g.Rolls == 0 && g.Refusals == 0, Name(pad) + ": one dispatch at the shown price");
                Pending(g, g.Now + .5f);
                Assert.True(g.Dispatches == 1 && g.Holds == 1 && g.VerifyRequests == 1, Name(pad) + ": nothing repeated after it");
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
                Assert.True(after.StaleDiscarded == 1 && after.C.Waiting && after.C.Route == null, Name(pad) + ": the replaced preview's answer is discarded");
                after.Step();
                after.Deliver();
                after.Step();
                Assert.True(after.Dispatches == 1 && after.VerifyRequests == 1, Name(pad) + ": the verification's answer commits once");

                // A verification that finds another route than the one drawn: refused, nothing dispatched.
                var other = Moving(pad);
                other.Step();
                other.Step();
                other.Step(press: true);
                other.NextRoute = "r2";
                other.Prices["r2"] = Price(5f);
                other.C.Waiting = false;
                other.RequestRoute(); // the verification asked again (a retry) finds another route
                other.Deliver();
                other.Step();
                Assert.True(other.Dispatches == 0 && (pad ? other.RouteRefusals == 1 : other.TermsOffered == 1), Name(pad) + ": another route is not the approved one");
            }
        }

        private static Game Answered(bool pad, AimQuote answer)
        {
            var g = Moving(pad);
            g.Step();
            g.Step();
            g.Step(press: true);
            g.Prices["r1"] = answer;
            g.Deliver();
            g.Step();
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
                var g = new Game { PadDevice = pad, Now = 9.9f };
                g.Prices["r1"] = Price(5f, SteepClimb());
                g.Step();
                g.Deliver();
                Pending(g, 10.2f);
                g.Step(press: true);
                g.Deliver();
                g.Step();
                Assert.True(g.Rolls == 1 && g.Dispatches == 1, Name(pad) + ": the shown check rolled once, then the order");
                var failed = new Game { PadDevice = pad, Now = 9.9f, RollPasses = false };
                failed.Prices["r1"] = Price(5f, SteepClimb());
                failed.Step();
                failed.Deliver();
                Pending(failed, 10.2f);
                failed.Step(press: true);
                failed.Deliver();
                Pending(failed, failed.Now + .3f);
                Assert.True(failed.Rolls == 1 && failed.Dispatches == 0 && failed.Charged == 0f, Name(pad) + ": a failed check: nothing dispatched or charged, never rolled again");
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

                // No answer within the window: timed out, nothing done; the hold is not renewed.
                var expiry = Moving(pad);
                expiry.Step();
                expiry.Step();
                expiry.Step(press: true);
                Pending(expiry, expiry.Now + 1.6f);
                Assert.True(expiry.TimeOuts == 1 && expiry.Dispatches == 0 && !expiry.C.CommitRequested && !expiry.C.Approval.HasValue, Name(pad) + ": expired");
                expiry.Step(press: true);
                Assert.True(expiry.Holds == 1, Name(pad) + ": a press after the expiry holds nothing again");
            }
            // The pad's cancel while the press waits (the mouse's Escape is taken before its frame, by PrepareMouse).
            var cancel = Moving(true);
            cancel.Step();
            cancel.Step();
            cancel.Step(press: true);
            cancel.Step(cancel: true);
            cancel.Deliver();
            cancel.Step();
            Assert.True(cancel.Ended && cancel.Cleared == "flight order cancelled" && cancel.Dispatches == 0, "pad: cancelled");
        }

        public static void AnEditOrASecondPressRenewsNoHold()
        {
            foreach (bool pad in new[] { true, false })
            {
                // An edit while the search runs ends the hold: the press holds nothing.
                var edit = Moving(pad);
                edit.Step();
                edit.C.Edited();
                edit.Step();
                edit.Step(press: true);
                Assert.True(edit.Holds == 0 && edit.Dispatches == 0, Name(pad) + ": no hold after an edit");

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
    }
}
