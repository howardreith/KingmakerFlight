namespace KingmakerFlight.RuntimeHarness
{
    // Freeze the traversal verdict while the order still belongs to the
    // game. Cleanup, a later landing or re-closing the door cannot fix it.
    internal static class DoorObservation
    {
        internal static bool Denied(bool alwaysClosed, float traceX, float furthestX, float doorX,
            bool finished, bool moving, bool queued)
        {
            return alwaysClosed && traceX < doorX && furthestX < doorX
                && finished && !moving && !queued;
        }
    }
}
