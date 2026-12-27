using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The second freeze's review, finding 1: a confirmation made while a moving flyer's preview finds its route again could
    /// still be lost. On the pad the button gate asked only whether the current quote was allowed, so the press never reached
    /// the held-click rule; with the mouse a route answer between the last draw and the click made the rule read "not
    /// searching" while the screen still showed the searching cue. The rule now reads what was last rendered (HeldOffer), and
    /// the pad's gate and the mouse's click ask it the same side-effect-free question. These tests drive the pad's gate with
    /// that answer and the rendered sequences the review names.
    /// </summary>
    public static class HeldOfferTests
    {
        // An allowed offer at t = 10.0, then the searching cue on the next frames.
        private static HeldOffer AllowedThenSearching(params float[] searchingFrames)
        {
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            foreach (float t in searchingFrames) offer.Rendered(RenderedCue.Searching, t);
            return offer;
        }

        private static PadDestinationInput ArmedPad()
        {
            var pad = new PadDestinationInput();
            pad.Sample(0f, false, false, false, false, false, false);
            return pad;
        }

        public static void APressOnTheSearchingCueSoonAfterAnAllowedOfferIsHeld()
        {
            var offer = AllowedThenSearching(10.05f, 10.1f);
            Assert.True(offer.Eligible(10.2f), "0.2 s after the last green offer, the searching cue on screen");
            // The pad's gate, given the same answer, lets the fresh press through (before the fix it was given only
            // "the current quote is allowed", which is false while the route is searched).
            var pad = ArmedPad();
            pad.Sample(0f, false, false, false, true, offer.Eligible(10.2f), false);
            Assert.True(pad.Confirm, "the pad's press reaches the rule");
            var before = ArmedPad();
            before.Sample(0f, false, false, false, true, false, false);
            Assert.True(!before.Confirm, "the old gate (current quote only) drops it");
        }

        public static void ARouteAnswerAfterTheLastDrawDoesNotTakeTheOfferAway()
        {
            // The mouse case: the callback finishes before the press without another draw. Nothing is rendered by the answer
            // itself, so the last rendered cue is still the searching one and the offer still stands.
            var offer = AllowedThenSearching(10.05f);
            Assert.True(offer.Eligible(10.15f), "the callback came at 10.1, the press at 10.15, no draw between");
            // The callback just after the press: the press was already decided on what was rendered.
            Assert.True(AllowedThenSearching(10.05f).Eligible(10.1f), "the callback after the press");
        }

        public static void APressOnTheSecondSearchingFrameIsHeldAndTheWindowIsHalfASecond()
        {
            var offer = AllowedThenSearching(10.016f, 10.033f);
            Assert.True(offer.Eligible(10.034f), "the second searching frame");
            Assert.True(offer.Eligible(10.5f), "exactly 0.5 s after the offer");
            Assert.True(!offer.Eligible(10.51f), "0.51 s after: approves nothing (the player is asked again)");
            Assert.True(!offer.Eligible(9.99f), "a press stamped before the offer cannot approve it");
        }

        public static void AnAllowedOfferOnScreenIsConfirmedAsItStandsNotHeld()
        {
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            Assert.True(!offer.Eligible(10.1f), "no searching cue since the offer: the ordinary confirmation applies");
            offer.Rendered(RenderedCue.Searching, 10.2f);
            offer.Rendered(RenderedCue.Allowed, 10.3f);
            Assert.True(!offer.Eligible(10.35f), "a fresh offer rendered again: confirmed as it stands");
        }

        public static void ARefusalOrAnotherCueOrAnEditEndsTheOffer()
        {
            var refused = AllowedThenSearching(10.05f);
            refused.Rendered(RenderedCue.Other, 10.1f);
            refused.Rendered(RenderedCue.Searching, 10.15f);
            Assert.True(!refused.Eligible(10.2f), "an explicit refusal rendered in between: the old approval is not reused");
            Assert.True(refused.AllowedAt == null, "the refused offer is gone");

            var edited = AllowedThenSearching(10.05f);
            edited.Edited();
            Assert.True(!edited.Eligible(10.1f), "a new edit (target or height): no earlier offer approves it");

            var none = new HeldOffer();
            none.Rendered(RenderedCue.Searching, 10f);
            Assert.True(!none.Eligible(10.1f), "searching with no allowed offer before it: nothing the player has seen");
        }

        public static void AHeldButtonConfirmsOnceAndAPressWhileACommitIsPendingIsIgnored()
        {
            var offer = AllowedThenSearching(10.05f);
            var pad = ArmedPad();
            pad.Sample(0f, true, false, false, true, offer.Eligible(10.1f), false);
            Assert.True(pad.Confirm, "the fresh press");
            pad.Sample(0f, true, false, false, false, offer.Eligible(10.12f), false);
            Assert.True(!pad.Confirm, "the same button still held: no second confirmation");
            pad.Sample(0f, false, false, false, true, offer.Eligible(10.14f), true);
            Assert.True(!pad.Confirm, "a press while the held click waits for its search does not renew it");
        }

        // A level order shown at 5 m on its terms (speed, source, flight, turn).
        private static AimQuote Shown(float cost) =>
            new AimQuote { FromHeight = 1.5f, ToHeight = 1.5f, Sequence = AimSequence.MoveOnly, Charged = true, CostMetres = cost, Terms = "3.048|Wings|7|12" };

        public static void AHeldPressIsDecidedByTheApprovalRuleOnTheTermsItSaw()
        {
            // Codex round 3, R2-F7: the pieces the native click uses, in its order: the press on the second searching frame takes
            // its snapshot and approves the offer last rendered; the search's answer is then judged against that approval. The
            // native adapter (FlightAim) runs the same calls; these drive every outcome the review names without the game.
            var offer = AllowedThenSearching(10.016f, 10.033f);
            float? at = offer.Take(10.04f);
            Assert.True(at == 10f, "the press on the second searching frame approves the offer rendered at 10.0");
            AimApproval approval = AimApproval.Of(Shown(5f));
            // The search answers after the press, then the frame draws it (the callback's draw cannot change the approval).
            offer.Rendered(RenderedCue.Allowed, 10.06f);
            Assert.Null(approval.Refusal(Shown(5f), 1.5f, false), "the same price: carried out on the one press");
            Assert.Null(approval.Refusal(Shown(4.8f), 1.5f, false), "a better price: carried out on the one press");
            Assert.True(approval.Refusal(Shown(5.3f), 1.5f, false) != null, "a dearer price: asked again, nothing done on the press");
            AimQuote otherTerms = Shown(5f);
            otherTerms.Terms = "2.032|Wings|7|12";
            Assert.Equal(AimApproval.TermsChanged, approval.Refusal(otherTerms, 1.5f, false), "a changed speed (or source, or turn): not carried out");
            Assert.Equal(AimApproval.HeightInstructed, approval.Refusal(Shown(5f), 1.5f, true), "a height key after the press (an edit): the newer instruction stands");
            Assert.Equal(AimApproval.HeightChanged, approval.Refusal(Shown(5f), 1.2f, false), "the flyer no longer at the approved height");
            // The search that does not answer by the press's deadline (1.5 s) ends it: nothing is judged or spent.
            Assert.True(RouteWindow.Expired(11.6f, 11.54f, 0f) && RouteWindow.Expired(11.5f, 11.54f, 11.55f), "past the deadline, or answered after it: expired");
            Assert.True(!RouteWindow.Expired(11.5f, 11.54f, 11.52f), "answered before the deadline: decided");
            // A refusal rendered in the frame of the press (the callback's explicit refusal): the press keeps its snapshot, and it
            // is the approval rule, not an exception, that decides the order.
            var refused = AllowedThenSearching(10.016f, 10.033f);
            float? kept = refused.Take(10.04f);
            refused.Rendered(RenderedCue.Other, 10.04f);
            Assert.True(kept == 10f && refused.Take(10.05f) == null, "the press holds; a later press approves nothing");
            // Outside the window, or with an allowed offer on screen, there is no hold: the press is an ordinary click.
            Assert.True(AllowedThenSearching(10.2f).Take(10.6f) == null, "0.6 s after the offer: an ordinary click, asked again");
        }

        public static void BothAdaptersDecideAFreshPressWithTheSameRule()
        {
            // Codex round 4, R2-F7: the mouse (shown = the label as the frame began) and the pad (shown = the quote on screen) pass
            // the same two facts to PressDecision; the held snapshot is HeldOffer.Take. The review's sequences, each for both.
            foreach (bool padAdapter in new[] { false, true })
            {
                string who = padAdapter ? "pad" : "mouse";
                var second = AllowedThenSearching(10.016f, 10.033f);
                Assert.True(PressDecision.Of(false, second.Take(10.034f)) == PressApproves.HeldOffer, who + ": the second searching frame holds the last offer");
                Assert.True(PressDecision.Of(false, AllowedThenSearching(10.05f).Take(10.5f)) == PressApproves.HeldOffer, who + ": 0.5 s after the offer: held");
                Assert.True(PressDecision.Of(false, AllowedThenSearching(10.05f).Take(10.51f)) == PressApproves.Nothing, who + ": 0.51 s after: nothing approved");
                Assert.True(PressDecision.Of(true, AllowedThenSearching().Take(10.1f)) == PressApproves.ShownOffer, who + ": an allowed offer on screen is confirmed as it stands");
                var refused = AllowedThenSearching(10.016f);
                refused.Rendered(RenderedCue.Other, 10.03f);
                Assert.True(PressDecision.Of(false, refused.Take(10.04f)) == PressApproves.Nothing, who + ": after a refusal rendered: nothing approved");
                var edited = AllowedThenSearching(10.016f);
                edited.Edited();
                Assert.True(PressDecision.Of(false, edited.Take(10.03f)) == PressApproves.Nothing, who + ": after an edit: nothing approved");
                // The pad's held button is PadDestinationInput's (AHeldButtonConfirmsOnceAndAPressWhileACommitIsPendingIsIgnored).
            }
        }

        public static void BothAdaptersRunTheSamePressToOrderOrchestration()
        {
            // Codex round 6, R2-F7: the orchestration both adapters call, driven with controlled renders and route answers.
            // The mouse passes "the label as the frame began", the pad "the quote on screen"; both call PressDecision, then
            // PressFlow.Approve at the press and PressFlow.Decide on the answer (FlightAim.Commit branches on it).
            AimQuote shown = Shown(5f);
            foreach (bool pad in new[] { false, true })
            {
                string who = pad ? "pad" : "mouse";
                // The press on the second searching frame, the callback just before it (no draw between) and just after it.
                foreach (float callbackAt in new[] { 10.035f, 10.045f })
                {
                    var offer = AllowedThenSearching(10.016f, 10.033f);
                    PressApproves press = PressDecision.Of(false, offer.Take(10.04f));
                    AimApproval? approval = PressFlow.Approve(press, Shown(9f), shown);
                    Assert.True(press == PressApproves.HeldOffer && approval.Value.CostMetres == 5f, who + ": held, approving the 5 m offer last rendered (callback at " + callbackAt + ")");
                    offer.Rendered(RenderedCue.Allowed, callbackAt);
                    Assert.True(PressFlow.Decide(false, true, approval.Value.Refusal(Shown(5f), 1.5f, false)) == PressOutcome.Commit, who + ": the same price: one order");
                    Assert.True(PressFlow.Decide(false, true, approval.Value.Refusal(Shown(4.8f), 1.5f, false)) == PressOutcome.Commit, who + ": a better price: one order");
                    Assert.True(PressFlow.Decide(false, true, approval.Value.Refusal(Shown(5.3f), 1.5f, false)) == PressOutcome.AskAgain, who + ": a dearer price: asked again, no order");
                    Assert.True(PressFlow.Decide(false, true, approval.Value.Refusal(Shown(5f), 1.5f, true)) == PressOutcome.Cancelled, who + ": a height key (an edit) after the press: cancelled");
                    Assert.True(PressFlow.Decide(false, false, null) == PressOutcome.Refused, who + ": the answer refused: no order");
                    Assert.True(PressFlow.Decide(true, true, null) == PressOutcome.Expired, who + ": no answer by the deadline: nothing spent");
                }
                // Either side of 0.5 s: held at 0.5 s, nothing approved after it.
                Assert.True(PressFlow.Approve(PressDecision.Of(false, AllowedThenSearching(10.05f).Take(10.5f)), Shown(9f), shown).HasValue, who + ": 0.5 s: held");
                Assert.True(!PressFlow.Approve(PressDecision.Of(false, AllowedThenSearching(10.05f).Take(10.51f)), Shown(9f), shown).HasValue, who + ": 0.51 s: nothing approved");
                // A refusal rendered before the press, and Stop (which ends the aim: no offer stands): nothing approved.
                var refused = AllowedThenSearching(10.016f);
                refused.Rendered(RenderedCue.Other, 10.03f);
                Assert.True(PressDecision.Of(false, refused.Take(10.04f)) == PressApproves.Nothing, who + ": after a refusal or a Stop: nothing approved");
                // A worse risk on the same price: asked again (a better chance is still the approved order).
                AimApproval risky = AimApproval.Of(PilotChecksTests.Sharp(PilotChecksTests.Fly(2, 0)));
                Assert.True(PressFlow.Decide(false, true, risky.Refusal(PilotChecksTests.Sharp(PilotChecksTests.Fly(2, -1)), 2f, false)) == PressOutcome.AskAgain, who + ": a worse chance: asked again");
                Assert.True(PressFlow.Decide(false, true, risky.Refusal(PilotChecksTests.Sharp(PilotChecksTests.Fly(4, 0)), 2f, false)) == PressOutcome.Commit, who + ": a better chance: one order");
            }
            // The pad's shown offer: confirmed as it stands; a pad press with nothing approved gives no approval at all.
            Assert.True(PressFlow.Approve(PressApproves.ShownOffer, shown, Shown(9f)).Value.CostMetres == 5f, "pad: the quote on screen");
            Assert.True(!PressFlow.Approve(PressApproves.Nothing, shown, Shown(9f)).HasValue, "pad: nothing");
        }

        public static void BothAdaptersOpenAndDriveTheSameConfirmationWindow()
        {
            // Codex round 7, R2-F7: the stateful confirmation both adapters open (the mouse's click, the pad's confirmation) and
            // the wait drives, with the route answer delivered on either side of the press and of the deadline.
            foreach (bool pad in new[] { false, true })
            {
                string who = pad ? "pad" : "mouse";
                // The answer to an earlier search came just before the press: the press asks again, so it does not count.
                var window = new ConfirmationWindow();
                window.Answered(9.99f);
                Assert.True(window.Open(10f, false), who + ": a press while playing asks for its route at once");
                window.Asked();
                Assert.True(!window.Expired(10.5f), who + ": waiting 0.5 s, no answer yet: not expired");
                window.Answered(10.6f);
                Assert.True(!window.Expired(10.7f), who + ": answered 0.6 s after the press: decided (PressFlow.Decide)");
                // An answer after the deadline: expired, nothing ordered.
                var late = new ConfirmationWindow();
                late.Open(10f, false);
                late.Asked();
                late.Answered(11.6f);
                Assert.True(late.Expired(11.6f), who + ": answered 1.6 s after the press: expired");
                Assert.True(PressFlow.Decide(late.Expired(11.6f), true, null) == PressOutcome.Expired, who + ": an expired answer orders nothing");
                // No answer by the deadline.
                var none = new ConfirmationWindow();
                none.Open(10f, false);
                none.Asked();
                Assert.True(none.Expired(11.5f), who + ": no answer by 1.5 s: expired");
                // A press while paused: the search waits for play, then gets a fresh 1.5 s.
                var paused = new ConfirmationWindow();
                Assert.True(!paused.Open(10f, true) && paused.ResumeSearch, who + ": paused: nothing asked, the search to resume");
                Assert.True(!paused.Resume(20f, true), who + ": still paused at 20 s: still waiting");
                Assert.True(paused.Resume(30f, false) && paused.Deadline == 31.5f, who + ": play resumed at 30 s: asked, deadline 31.5 s");
                paused.Asked();
                Assert.True(!paused.Expired(31f), who + ": the pause did not run the deadline out");
                // Paused again while waiting: the search resumes with play.
                paused.Pause();
                Assert.True(paused.ResumeSearch, who + ": paused while waiting: resumes with play");
            }
            // The pad's height-only confirmation needs no route: nothing to ask, nothing to resume.
            var vertical = new ConfirmationWindow();
            Assert.True(!vertical.Open(10f, true, false) && !vertical.ResumeSearch, "pad, height only: no route asked or resumed");
            // A destination order's redirect (RedirectRefusal) asks again on any change of the displayed risk, a better chance too.
            AimApproval redirect = AimApproval.Of(PilotChecksTests.Sharp(PilotChecksTests.Fly(2, 0)));
            string better = redirect.RedirectRefusal(PilotChecksTests.Sharp(PilotChecksTests.Fly(4, 0)), 2f, false, true, true);
            Assert.True(PressFlow.Decide(false, true, better) == PressOutcome.AskAgain, "a redirect with a better chance shown: asked again (" + better + ")");
            Assert.True(PressFlow.Decide(false, true, redirect.RedirectRefusal(PilotChecksTests.Sharp(PilotChecksTests.Fly(2, 0)), 2f, false, true, true)) == PressOutcome.Commit,
                "a redirect on the same terms: one order");
        }

        public static void APadPressJustOutsideTheWindowIsAnsweredNotDropped()
        {
            // Codex round 7, R7-F1: a green offer, then searching frames, then a fresh centred press 0.51 s after the offer.
            var offer = AllowedThenSearching(10.1f, 10.3f, 10.5f);
            var pad = ArmedPad();
            bool gate = PressDecision.Of(false, offer.Take(10.51f)) != PressApproves.Nothing;
            pad.Sample(0f, true, false, false, true, gate, false);
            Assert.True(!gate && !pad.Confirm && pad.Unapproved, "the press confirms nothing and is answered (press again)");
            // Held on the next frame: no new press, no second answer.
            pad.Sample(0f, true, false, false, false, gate, false);
            Assert.True(!pad.Confirm && !pad.Unapproved, "a held button is not a new press: no repeated answer");
            // Within the window it confirms as before.
            var inTime = ArmedPad();
            inTime.Sample(0f, true, false, false, true, PressDecision.Of(false, AllowedThenSearching(10.1f).Take(10.4f)) != PressApproves.Nothing, false);
            Assert.True(inTime.Confirm && !inTime.Unapproved, "0.3 s after the offer: confirmed, held for the search");
            // A press with the stick moved or a height step, or while a commit is pending, is not this.
            var edit = ArmedPad();
            edit.Sample(0.9f, true, false, false, true, false, false);
            Assert.True(!edit.Unapproved, "with the stick moved (an edit): not answered as a press");
            var pending = ArmedPad();
            pending.Sample(0f, true, false, false, true, false, true);
            Assert.True(!pending.Unapproved, "while a commit is pending: ignored as before");
        }

        public static void APadPressOnACompletedRefusalIsToldItsReasonNotToWait()
        {
            // Codex round 8, R8-F2: an expired searching cue and a completed refusal, each with a fresh centred press.
            var searching = AllowedThenSearching(10.1f, 10.3f, 10.5f);
            var pad = ArmedPad();
            pad.Sample(0f, true, false, false, true, PressDecision.Of(false, searching.Take(10.51f)) != PressApproves.Nothing, false);
            Assert.True(pad.Unapproved && PressFeedback.ForUnapproved(searching.LastCue, null) == PressFeedback.StillSearching, "the search: press again when the price shows");
            var refused = new HeldOffer();
            refused.Rendered(RenderedCue.Other, 10f);
            var pad2 = ArmedPad();
            pad2.Sample(0f, true, false, false, true, PressDecision.Of(false, refused.Take(10.1f)) != PressApproves.Nothing, false);
            string told = PressFeedback.ForUnapproved(refused.LastCue, "not enough movement left: 32.5 ft needed, 32.4 ft left");
            Assert.True(pad2.Unapproved && told == "cannot fly there: not enough movement left: 32.5 ft needed, 32.4 ft left.", "an unaffordable point: its reason (" + told + ")");
            Assert.True(PressFeedback.ForUnapproved(RenderedCue.Other, "no route to that point.") == "cannot fly there: no route to that point.", "no route: its reason");
            // Held: no second answer; neither press confirms anything (no order, roll or debit follows a press that confirms nothing).
            pad2.Sample(0f, true, false, false, false, false, false);
            Assert.True(!pad2.Unapproved && !pad2.Confirm && !pad.Confirm, "no repeat while held, nothing confirmed");
        }

        public static void ThePressKeepsItsSnapshotWhenTheSameFrameDrawsARefusalOrANewOffer()
        {
            // Codex round 3, R3-F1: the press on the second searching frame, then the route callback's explicit refusal drawn
            // in the same frame before the press was consumed. The offer is gone; the press's snapshot is not.
            var offer = AllowedThenSearching(10.016f, 10.033f);
            float? snapshot = offer.Take(10.04f);
            offer.Rendered(RenderedCue.Other, 10.04f);
            Assert.True(snapshot == 10f, "the press approves the offer rendered at 10.0");
            Assert.True(offer.AllowedAt == null && offer.Take(10.04f) == null, "the refusal ends the offer for any later press");
            // An allowed redraw after the press: the snapshot still names the offer the press saw, not the new one.
            var again = AllowedThenSearching(10.016f);
            float? seen = again.Take(10.03f);
            again.Rendered(RenderedCue.Allowed, 10.03f);
            Assert.True(seen == 10f && again.AllowedAt == 10.03f, "the press's offer is 10.0; the screen's is now 10.03");
            // An allowed callback before the press: the offer is on screen, so the press confirms it as it stands (no hold).
            Assert.True(AllowedThenSearching().Take(10.1f) == null, "an allowed offer on screen is not held");
            Assert.True(AllowedThenSearching(10.05f).Take(10.51f) == null, "outside the half second: no snapshot");
        }
    }
}
