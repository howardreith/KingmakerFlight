using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Codex round 9 (R2-F7, R9-F1): a moving flyer's confirmation run through the production sequence the adapters now call
    /// (PressSnapshot at the press, ConfirmationSequence.Await each frame, ConfirmationSequence.Decide on the answer) with a
    /// controlled clock, a route agent whose callback is scheduled, and counted effects (route requests, timeouts,
    /// cancellations, refusals, rolls, dispatches and the movement charged). Each case is run for the pad (whose button gate
    /// admits the press on the snapshot's answer) and the mouse (whose click reaches the decision directly).
    /// </summary>
    public static class ConfirmationSequenceTests
    {
        private const float Frame = 1f / 60f;

        private sealed class Lab : IConfirmationHost, IOrderEffects
        {
            public readonly ConfirmationWindow Window = new ConfirmationWindow();
            public float Now { get; set; }
            public bool Paused { get; set; }
            public bool Waiting { get; private set; }
            public bool HasRoute { get; private set; }
            public float? DeliverAt;
            public bool RollPasses = true;
            public float Cost;
            public int Requests, Serves, TimeOuts, Cancels, Refusals, Rolls, Dispatches, PendingFrames;
            public float Charged;
            public PressOutcome? Outcome;
            public bool Admitted;
            public PressSnapshot Press;

            public void RequestRoute()
            {
                Requests++;
                Waiting = true;
                HasRoute = false;
                Window.Asked();
            }

            // The agent's callback: the route arrives once its scheduled time has come.
            public void ServeSearch()
            {
                Serves++;
                if (Waiting && DeliverAt.HasValue && Now >= DeliverAt.Value)
                {
                    Waiting = false;
                    HasRoute = true;
                    Window.Answered(Now);
                }
            }

            public void Deliver()
            {
                Waiting = false;
                HasRoute = true;
            }

            public bool RefreshMovingStart() => false;
            public void TimedOut() => TimeOuts++;
            public void Cancel(AimQuote quote, string problem) => Cancels++;
            public void Refuse(AimQuote quote, string problem) => Refusals++;

            public bool Roll(AimQuote quote)
            {
                Rolls++;
                return RollPasses;
            }

            public void Dispatch(AimQuote quote)
            {
                Dispatches++;
                Charged += Cost;
            }
        }

        // A level order shown at 5 m on its terms.
        private static AimQuote Quote(float cost, ManeuverCost pilot = null) =>
            new AimQuote { FromHeight = 1.5f, ToHeight = 1.5f, Sequence = AimSequence.MoveOnly, Charged = true, CostMetres = cost, Terms = "3.048|Wings|7|12", Pilot = pilot };

        private static ManeuverCost SteepClimb() => ManeuverCost.Of(0f, 1.42f, 3.5f, (BendPlan)null);

        /// <summary>
        /// The allowed offer rendered at 10.0, then the searching cue every frame until the press at <paramref name="pressAt"/>;
        /// the adapter's processing reads nothing more until <paramref name="processAt"/>, when the window opens; the route
        /// answers at <paramref name="deliverAt"/> (null: never); the answer's terms are <paramref name="answer"/>.
        /// </summary>
        private static Lab Run(bool pad, float pressAt, float processAt, float? deliverAt, AimQuote shown, AimQuote answer,
            bool deliveredBeforePress = false, bool rollPasses = true)
        {
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            for (float t = 10f + Frame; t < pressAt - .0001f; t += Frame) offer.Rendered(RenderedCue.Searching, t);
            var lab = new Lab { Now = pressAt, DeliverAt = deliverAt, RollPasses = rollPasses, Cost = answer.CostMetres };
            if (deliveredBeforePress) lab.Deliver(); // the answer came between the last draw and the press
            // The press: its one reading (the cue on screen is the searching one, so no shown offer is allowed).
            lab.Press = PressSnapshot.Take(offer, false, true, pressAt);
            if (pad)
            {
                var input = new PadDestinationInput();
                input.Sample(0f, false, false, false, false, false, false);
                input.Sample(0f, false, false, false, true, lab.Press.Approved, false);
                lab.Admitted = input.Confirm;
            }
            else lab.Admitted = true;
            // The processing crosses on (the snapshot is carried; the clock is not read again for eligibility).
            lab.Now = processAt;
            AimApproval? approval = lab.Admitted ? PressFlow.Approve(lab.Press.Approves, shown, shown) : null;
            if (approval == null) return lab;
            if (lab.Window.Open(lab.Now, lab.Paused)) lab.RequestRoute();
            while (ConfirmationSequence.Await(lab.Window, lab))
            {
                if (lab.TimeOuts > 0) return lab;
                lab.PendingFrames++;
                lab.Now += Frame;
            }
            string problem = answer.Allowed ? approval.Value.Refusal(answer, answer.FromHeight, false) : null;
            approval = null; // one press, one decision
            lab.Outcome = ConfirmationSequence.Decide(answer, problem, true, lab);
            return lab;
        }

        private static string Name(bool pad) => pad ? "pad" : "mouse";

        public static void APressJustInsideTheWindowCommitsOnceWhenProcessingCrossesTheCutoff()
        {
            foreach (bool pad in new[] { true, false })
            {
                var lab = Run(pad, 10.49f, 10.51f, 10.49f + 6 * Frame, Quote(5f), Quote(5f));
                Assert.True(lab.Press.Approves == PressApproves.HeldOffer && lab.Admitted, Name(pad) + ": the press at 0.49 s holds the offer");
                Assert.True(lab.PendingFrames >= 2 && lab.Requests == 1, Name(pad) + ": waits through the second pending frame, one route request (" + lab.PendingFrames + " frames, " + lab.Requests + " requests)");
                Assert.True(lab.Outcome == PressOutcome.Commit && lab.Dispatches == 1 && lab.Rolls == 0 && lab.Charged == 5f, Name(pad) + ": one commitment, charged its price");
                Assert.True(lab.Refusals == 0 && lab.Cancels == 0 && lab.TimeOuts == 0, Name(pad) + ": nothing else");
            }
            // The hazard R9-F1 names: a second reading at the processing time would have found the window closed.
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            offer.Rendered(RenderedCue.Searching, 10.1f);
            Assert.True(offer.Take(10.49f).HasValue && !offer.Take(10.51f).HasValue, "a re-read at 10.51 s would have dropped the press");
        }

        public static void APressJustBeyondTheWindowApprovesNothingAndIsToldToPressAgain()
        {
            foreach (bool pad in new[] { true, false })
            {
                var lab = Run(pad, 10.51f, 10.52f, 10.6f, Quote(5f), Quote(5f));
                Assert.True(lab.Press.Approves == PressApproves.Nothing, Name(pad) + ": the press at 0.51 s approves nothing");
                Assert.True(lab.Requests == 0 && lab.Dispatches == 0 && lab.Rolls == 0 && lab.Charged == 0f && lab.Outcome == null, Name(pad) + ": no route asked, nothing ordered, rolled or charged");
            }
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            offer.Rendered(RenderedCue.Searching, 10.5f);
            var input = new PadDestinationInput();
            input.Sample(0f, false, false, false, false, false, false);
            input.Sample(0f, false, false, false, true, PressSnapshot.Take(offer, false, true, 10.51f).Approved, false);
            Assert.True(input.Unapproved && PressFeedback.ForUnapproved(offer.LastCue, null) == PressFeedback.StillSearching, "the pad's fresh press is answered: press again when the price shows");
        }

        public static void TheRouteAnsweringJustBeforeOrJustAfterThePressCommitsOnce()
        {
            foreach (bool pad in new[] { true, false })
            {
                var before = Run(pad, 10.3f, 10.3f, 10.3f + Frame, Quote(5f), Quote(5f), deliveredBeforePress: true);
                Assert.True(before.Outcome == PressOutcome.Commit && before.Dispatches == 1 && before.Requests == 1, Name(pad) + ": an answer just before the press: the press asks once more and commits once");
                var after = Run(pad, 10.3f, 10.3f, 10.3f + Frame, Quote(5f), Quote(5f));
                Assert.True(after.Outcome == PressOutcome.Commit && after.Dispatches == 1 && after.Requests == 1 && after.PendingFrames == 1, Name(pad) + ": an answer the frame after: one pending frame, one commitment");
            }
        }

        public static void TheAnswersTermsDecideTheCommitment()
        {
            foreach (bool pad in new[] { true, false })
            {
                var cheaper = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f), Quote(4.5f));
                Assert.True(cheaper.Outcome == PressOutcome.Commit && cheaper.Dispatches == 1 && cheaper.Charged == 4.5f, Name(pad) + ": a cheaper answer commits once, at its own price");
                var dearer = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f), Quote(5.1f));
                Assert.True(dearer.Outcome == PressOutcome.AskAgain && dearer.Refusals == 1 && dearer.Dispatches == 0 && dearer.Rolls == 0 && dearer.Charged == 0f, Name(pad) + ": a higher price asks for a fresh approval, nothing done");
                var risk = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f), Quote(5f, SteepClimb()));
                Assert.True(risk.Outcome == PressOutcome.AskAgain && risk.Rolls == 0 && risk.Dispatches == 0, Name(pad) + ": a check the label did not show asks again, never rolled");
                var refused = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f), new AimQuote { Refusal = "not enough movement left" });
                Assert.True(refused.Outcome == PressOutcome.Refused && refused.Refusals == 1 && refused.Dispatches == 0, Name(pad) + ": a refused answer is refused, nothing done");
            }
        }

        public static void AShownCheckIsRolledOnceAndAFailureDispatchesNothing()
        {
            foreach (bool pad in new[] { true, false })
            {
                var passed = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f, SteepClimb()), Quote(5f, SteepClimb()));
                Assert.True(passed.Outcome == PressOutcome.Commit && passed.Rolls == 1 && passed.Dispatches == 1, Name(pad) + ": the shown check, rolled once, then the order");
                var failed = Run(pad, 10.3f, 10.3f, 10.4f, Quote(5f, SteepClimb()), Quote(5f, SteepClimb()), rollPasses: false);
                Assert.True(failed.Outcome == PressOutcome.Refused && failed.Rolls == 1 && failed.Dispatches == 0 && failed.Charged == 0f, Name(pad) + ": a failed check: nothing dispatched or charged");
            }
        }

        public static void AnAnswerAfterTheWindowTimesOutWithoutRollOrCharge()
        {
            foreach (bool pad in new[] { true, false })
            {
                var lab = Run(pad, 10.3f, 10.3f, 10.3f + 1.6f, Quote(5f, SteepClimb()), Quote(5f, SteepClimb()));
                Assert.True(lab.TimeOuts == 1 && lab.Outcome == null && lab.Rolls == 0 && lab.Dispatches == 0 && lab.Requests == 1, Name(pad) + ": timed out once; nothing rolled, ordered or charged");
                var never = Run(pad, 10.3f, 10.3f, null, Quote(5f), Quote(5f));
                Assert.True(never.TimeOuts == 1 && never.Dispatches == 0, Name(pad) + ": no answer: timed out");
            }
        }

        public static void AHeldButtonAfterTheDecisionReusesNothing()
        {
            // After one commitment the button still down (or the same click) makes no second press: the pad's gate admits only a
            // fresh edge, and the decision consumed the approval, so nothing is requested, rolled, dispatched or charged again.
            var offer = new HeldOffer();
            offer.Rendered(RenderedCue.Allowed, 10f);
            var input = new PadDestinationInput();
            input.Sample(0f, false, false, false, false, false, false);
            input.Sample(0f, false, false, false, true, PressSnapshot.Take(offer, true, true, 10.1f).Approved, false);
            Assert.True(input.Confirm, "the fresh press");
            input.Sample(0f, true, false, false, false, PressSnapshot.Take(offer, true, true, 10.2f).Approved, true);
            Assert.True(!input.Confirm && !input.Unapproved, "held while its commit is pending: no second press");
            input.Sample(0f, true, false, false, false, PressSnapshot.Take(offer, true, true, 10.3f).Approved, false);
            Assert.True(!input.Confirm, "still held after the commitment: no second press");
            var lab = Run(true, 10.3f, 10.3f, 10.4f, Quote(5f), Quote(5f));
            Assert.True(lab.Dispatches == 1 && lab.Requests == 1, "one press, one route request, one commitment");
        }
    }
}
