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

        /// <summary>One rendered frame of the preview.</summary>
        public void Rendered(RenderedCue cue, float now)
        {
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
