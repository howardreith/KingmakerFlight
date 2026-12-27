using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A confirmation's eligibility, read once at the press (Codex round 9, R9-F1): what it approves and since when the held
    /// offer stood. Both adapters carry this one reading through their processing; a later read of the clock in the same
    /// press could otherwise cross the held-click cutoff and drop a press that qualified.
    /// </summary>
    public struct PressSnapshot
    {
        public PressApproves Approves;
        public float? HeldSince;

        public bool Approved => Approves != PressApproves.Nothing;

        /// <param name="holdable">Whether a held offer can stand at all (an allowed route drawn for the moving owner now).</param>
        public static PressSnapshot Take(HeldOffer offer, bool shownAllowed, bool holdable, float now)
        {
            float? since = holdable ? offer.Take(now) : null;
            return new PressSnapshot { Approves = PressDecision.Of(shownAllowed, since), HeldSince = since };
        }
    }

    /// <summary>The game side of a confirmation's wait for its route (the route agent, the clock, the pause).</summary>
    public interface IConfirmationHost
    {
        float Now { get; }
        bool Paused { get; }

        /// <summary>A route search is outstanding.</summary>
        bool Waiting { get; }

        bool HasRoute { get; }

        /// <summary>Ask for the route again (it is answered later, through the agent's callback).</summary>
        void RequestRoute();

        /// <summary>Give the route agent's callback its chance and retry a search it did not take.</summary>
        void ServeSearch();

        /// <summary>A moving flyer's start was refreshed and its route asked again: wait.</summary>
        bool RefreshMovingStart();

        /// <summary>The check did not come back in time: nothing is done and the player is told to confirm again.</summary>
        void TimedOut();
    }

    /// <summary>What a decided confirmation does in the game: each effect happens at most once per press.</summary>
    public interface IOrderEffects
    {
        void Cancel(AimQuote quote, string problem);

        void Refuse(AimQuote quote, string problem);

        /// <summary>The order's one Fly check; false when it failed or could not be made (nothing is then carried out).</summary>
        bool Roll(AimQuote quote);

        /// <summary>The order given: its movement is then charged as it is flown.</summary>
        void Dispatch(AimQuote quote);
    }

    /// <summary>
    /// The confirmation's sequence after the press, shared by the mouse and the pad (Codex rounds 2 to 10, R2-F7): the wait for
    /// the route under the window (asked once, resumed after a pause, expired after <see cref="ConfirmationWindow.Seconds"/>
    /// unless its answer came in time), then one decision on the answer, which cancels, refuses or rolls and dispatches. Both
    /// devices reach these two steps through <see cref="AimConfirmation{TRoute,TPoint}"/>, which the game and the tests drive.
    /// </summary>
    public static class ConfirmationSequence
    {
        /// <summary>One frame of the wait: true while it waits (or after it timed out); false when the route is back in time.</summary>
        public static bool Await(ConfirmationWindow window, IConfirmationHost host)
        {
            if (window.ResumeSearch)
            {
                if (!window.Resume(host.Now, host.Paused)) return true;
                host.RequestRoute();
            }
            if (!window.Expired(host.Now))
            {
                if (host.Paused) { window.Pause(); return true; }
                host.ServeSearch();
                if (!window.Expired(host.Now))
                {
                    if (host.Waiting) return true;
                    if (host.HasRoute && host.RefreshMovingStart()) return true;
                    if (!window.Expired(host.Now)) return false;
                }
            }
            host.TimedOut();
            return true;
        }

        /// <summary>
        /// The decision on the answer: a cancelling problem cancels; any other problem, a refused answer, or an order that
        /// can no longer act refuses; otherwise the order's check is rolled (when it has one) and, unless it fails, the order is
        /// dispatched.
        /// </summary>
        public static PressOutcome Decide(AimQuote answer, string problem, bool canAct, IOrderEffects effects)
        {
            PressOutcome outcome = PressFlow.Decide(false, answer.Allowed, problem);
            if (outcome == PressOutcome.Cancelled)
            {
                effects.Cancel(answer, problem);
                return outcome;
            }
            if (outcome != PressOutcome.Commit || !canAct)
            {
                effects.Refuse(answer, problem);
                return outcome == PressOutcome.Commit ? PressOutcome.Refused : outcome;
            }
            if (answer.Pilot?.CheckDc != null && !effects.Roll(answer)) return PressOutcome.Refused;
            effects.Dispatch(answer);
            return PressOutcome.Commit;
        }
    }
}
