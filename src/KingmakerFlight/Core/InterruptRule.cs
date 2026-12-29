namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 21 (C3): whether one of the game's interruptions of a character's commands ends Flight's order for it. The plain
    /// interruption and the hold always do. A predicated interruption ends it when it matched one of the character's commands, or
    /// when its predicate would stop a player's move that has not started yet (the game's own Stop is a predicated interruption of
    /// unstarted commands, and a cutscene's control lock one of non-cutscene commands; a Flight height order is such a player's
    /// order without a command of its own). An inactive brain's tick interrupts AI commands only (`cmd => cmd.AiAction != null`):
    /// with no AI command on the character it matched nothing and is not a Stop (before Sprint 21 it ended the height order).
    /// </summary>
    public static class InterruptRule
    {
        public static bool EndsFlightOrder(bool predicated, int matched, bool wouldStopAPlayersUnstartedMove) =>
            !predicated || matched > 0 || wouldStopAPlayersUnstartedMove;
    }
}
