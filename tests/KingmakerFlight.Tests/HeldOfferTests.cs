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
