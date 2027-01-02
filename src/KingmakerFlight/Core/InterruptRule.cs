namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 21 (C3): whether one of the game's interruptions of a character's commands is handled as an interruption of Flight's
    /// work for it. The plain interruption and the hold always are. A predicated interruption is when it actually removed one of
    /// the character's commands, or when it is the player's Stop or a cutscene's control lock (each known from its own hook) (the game's Stop is a predicated interruption of unstarted
    /// commands; a Flight order has no command of its own for it to remove). An inactive brain's tick interrupts AI commands only
    /// (`cmd => cmd.AiAction != null`): with no AI command on the character it removed nothing and is not a Stop (before Sprint 21
    /// it ended the height order). Codex R1-F1: Flight never runs the game's predicate; what was removed is observed after the
    /// game's own interruption.
    /// </summary>
    public static class InterruptRule
    {
        public static bool EndsFlightOrder(bool predicated, int removed, bool playersStopOrControlLock) =>
            !predicated || removed > 0 || playersStopOrControlLock;
    }
}
