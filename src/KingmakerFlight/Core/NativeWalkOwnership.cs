namespace KingmakerFlight.Core
{
    /// <summary>
    /// Pro F1 (2026-12-28): when the game's own walk stops being the one Flight holds as the player's, on the flyer's turn
    /// with the pilot and destination controls off. A later Ctrl return can hold the tracked walk while it is reviewed and
    /// replace it; a walk Flight no longer tracks is judged as a stationary flyer (a 10 cm path tolerance) and is neither
    /// held nor stopped at the handoff.
    /// <para>
    /// Retiring a course drops the tracked walk only when the course replaces it. Flight's own descent or landing for a low
    /// passage adapts that same walk (the walk is held while the flyer descends in place and then goes on), so the walk is
    /// still the player's afterwards; before this the descent's retirement dropped it, and the return that followed had no
    /// walk to hold. Another command, landing, the game's Stop, a finished walk and another turn or flight still end it
    /// (<c>NativeWalk.Current</c> and the command hook).
    /// </para>
    /// <para>
    /// A second plain ground click while the walk is under way is not observed: on the target build the game keeps the walk
    /// and runs no new move (s18-p1a, s18-p1b: four runs, both stacks), so nothing is transferred.
    /// </para>
    /// </summary>
    public static class NativeWalkOwnership
    {
        /// <summary>Whether a course's retirement keeps the tracked walk: only while Flight adapts that same walk.</summary>
        public static bool KeepsOnRetire(bool adaptingSameWalk) => adaptingSameWalk;
    }
}
