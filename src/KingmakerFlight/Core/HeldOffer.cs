namespace KingmakerFlight.Core
{
    /// <summary>What the preview last rendered, as the held-click rule reads it (Pro review of the second freeze, finding 1).</summary>
    public enum RenderedCue
    {
        /// <summary>An allowed offer: a price the player can confirm.</summary>
        Allowed,

        /// <summary>The neutral cue while the route is found again ("finding the route...").</summary>
        Searching,

        /// <summary>Anything else: a refusal, another neutral reason, or nothing drawn.</summary>
        Other,
    }

    /// <summary>What a fresh press approves (Codex round 4, R2-F7): the offer on screen as it stands, the last allowed offer held for
    /// its search, or nothing.</summary>
    public enum PressApproves
    {
        ShownOffer,
        HeldOffer,
        Nothing,
    }

    /// <summary>
    /// The one decision both adapters make for a fresh press (the mouse's click in FlightAim, the pad's button gate and its
    /// confirmation in FlightPadDestinations and FlightDestinations): an allowed offer on screen is confirmed as it stands;
    /// otherwise a held snapshot (<see cref="HeldOffer.Take"/>, the owner still the offer's) approves the last allowed offer and
    /// waits for its search; otherwise the press approves nothing and the order, if any, is decided as refused or asked again.
    /// </summary>
    public static class PressDecision
    {
        public static PressApproves Of(bool shownAllowed, float? heldSince) =>
            shownAllowed ? PressApproves.ShownOffer : heldSince.HasValue ? PressApproves.HeldOffer : PressApproves.Nothing;
    }

    /// <summary>
    /// The stateful part of a confirmation (Codex round 7, R2-F7), which the mouse's click (FlightAim) and the pad's confirmation
    /// (FlightDestinations) open and the wait (FlightAim.AwaitVerification) drives: the deadline (1.5 s from the press), the
    /// search to resume once play resumes (a press while paused), and when the route answer came. An answer after the deadline,
    /// or no answer by it, has expired: nothing is ordered or spent.
    /// </summary>
    public sealed class ConfirmationWindow
    {
        public const float Seconds = 1.5f;

        public float Deadline;
        public bool ResumeSearch;
        public float AnsweredAt;

        /// <summary>A press approved an order at <paramref name="now"/>: true when its route is to be asked now; while paused,
        /// the search waits for play (a height-only order needs no route).</summary>
        public bool Open(float now, bool paused, bool needsRoute = true)
        {
            Deadline = now + Seconds;
            ResumeSearch = needsRoute && paused;
            return needsRoute && !paused;
        }

        /// <summary>The wait, once play resumed after a paused press: true when the search is to be asked now (a fresh deadline).</summary>
        public bool Resume(float now, bool paused)
        {
            if (!ResumeSearch || paused) return false;
            ResumeSearch = false;
            Deadline = now + Seconds;
            return true;
        }

        /// <summary>Paused while waiting: the search resumes with play.</summary>
        public void Pause() => ResumeSearch = true;

        public void Asked() => AnsweredAt = 0f;

        public void Answered(float now) => AnsweredAt = now;

        public bool Expired(float now) => RouteWindow.Expired(now, Deadline, AnsweredAt);
    }

    /// <summary>
    /// What the player is told when a fresh pad press approved nothing (Codex rounds 7 and 8, R7-F1, R8-F2): while the searching
    /// cue is on screen (the price shown too long ago), to press again when the price shows; on a completed refusal, the
    /// refusal's own reason (an unaffordable or unreachable point gives no further price to wait for).
    /// </summary>
    public static class PressFeedback
    {
        public const string StillSearching = "still finding the route; press again when the price shows.";

        public static string ForUnapproved(RenderedCue lastRendered, string refusal) =>
            lastRendered == RenderedCue.Searching ? StillSearching
            : "cannot fly there: " + (string.IsNullOrEmpty(refusal) ? "no valid destination there" : refusal.TrimEnd('.')) + ".";
    }

    /// <summary>What an approved order does once its route is back (the commit).</summary>
    public enum PressOutcome
    {
        Commit,
        AskAgain,
        Cancelled,
        Refused,
        Expired,
    }

    /// <summary>
    /// The press-to-order orchestration both adapters run (Codex round 6, R2-F7): at the press, <see cref="Approve"/> turns
    /// <see cref="PressDecision"/>'s answer into the approval the order is settled against (the shown offer's, the held offer's,
    /// or none); once the route is back, <see cref="Decide"/> turns the approval's verdict on the order as it would now be
    /// dispatched into what happens: carried out, asked again (a dearer price or a worse risk), cancelled (a newer height
    /// instruction), refused, or expired (no answer by the deadline). The mouse (FlightAim) and the pad (FlightDestinations)
    /// call both; the commit (FlightAim.Commit) branches on Decide.
    /// </summary>
    public static class PressFlow
    {
        public static AimApproval? Approve(PressApproves decision, AimQuote shown, AimQuote held) =>
            decision == PressApproves.ShownOffer ? AimApproval.Of(shown)
            : decision == PressApproves.HeldOffer ? AimApproval.Of(held)
            : (AimApproval?)null;

        public static PressOutcome Decide(bool expired, bool answerAllowed, string approvalProblem) =>
            expired ? PressOutcome.Expired
            : approvalProblem != null && AimApproval.Cancels(approvalProblem) ? PressOutcome.Cancelled
            : approvalProblem != null ? PressOutcome.AskAgain
            : !answerAllowed ? PressOutcome.Refused
            : PressOutcome.Commit;
    }

    /// <summary>
    /// The offer a confirmation made during a route search approves (R46, then the second freeze's review). The question is
    /// asked of what was last rendered, never of the route data now: a route answer that arrives after the last draw and
    /// before the press must not take the old offer away (the mouse case), and a press while the searching cue shows must
    /// reach the rule at all (the pad case, whose button gate asked only whether the current quote was allowed). The
    /// answer is side-effect free, so the pad's gate and the mouse's click ask the same question; the caller captures it
    /// before it draws the frame or replaces route data. An offer is eligible only while the searching cue is the last thing
    /// rendered and the allowed offer before it was on screen within <see cref="AimApproval.HeldClickWindow"/>. A refusal
    /// or another cue rendered in between, or a new edit, ends it; an allowed offer rendered again is confirmed as it stands.
    /// </summary>
    public sealed class HeldOffer
    {
        private float? allowedAt;
        private bool searchingSinceAllowed;

        /// <summary>When the last allowed offer was rendered (real time), if one still stands.</summary>
        public float? AllowedAt => allowedAt;

        /// <summary>The cue the preview rendered last (Codex round 8, R8-F2: the pad's answer to an unapproved press reads it).</summary>
        public RenderedCue LastCue { get; private set; } = RenderedCue.Other;

        /// <summary>One rendered frame of the preview.</summary>
        public void Rendered(RenderedCue cue, float now)
        {
            LastCue = cue;
            switch (cue)
            {
                case RenderedCue.Allowed:
                    allowedAt = now;
                    searchingSinceAllowed = false;
                    break;
                case RenderedCue.Searching:
                    searchingSinceAllowed = allowedAt.HasValue;
                    break;
                default:
                    allowedAt = null;
                    searchingSinceAllowed = false;
                    break;
            }
        }

        /// <summary>A new edit (target, height or endpoint changed): no earlier offer approves it.</summary>
        public void Edited()
        {
            allowedAt = null;
            searchingSinceAllowed = false;
        }

        /// <summary>Whether a fresh confirmation at <paramref name="now"/> approves the last allowed offer and waits for the search.</summary>
        public bool Eligible(float now) =>
            searchingSinceAllowed && AimApproval.HoldsForSearch(true, allowedAt, now);

        /// <summary>
        /// The press's own snapshot: when the offer it approves was rendered allowed, or null when it approves none. Taken once,
        /// before the frame replaces route data or draws; a refusal or a new offer rendered after the press changes the
        /// offer, never the snapshot (Codex round 3, R3-F1: the timestamp was read again after the redraw, and a refusal
        /// drawn in between had cleared it).
        /// </summary>
        public float? Take(float now) => Eligible(now) ? allowedAt : null;
    }
}
