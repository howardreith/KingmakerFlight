using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A press on a flight command first captures what its click would do, and only then, when that click would land the
    /// flight from its own source, takes a hold on the flight's height (Pro's W1 of Sprint 13: a press on the other
    /// source's action, refused, once held the height and froze a climb at its arrival). A capture that fails takes no
    /// hold (independent review of S08-B on DESKTOP: a failed capture once cleared the press and left the hold set).
    /// </summary>
    public static class HeldPressCapture
    {
        /// <summary>
        /// Runs <paramref name="capture"/>; if <paramref name="holds"/> accepts what it captured, runs
        /// <paramref name="acquire"/>. An exception from the capture goes on with no hold taken.
        /// </summary>
        public static T Capture<T>(Func<T> capture, Func<T, bool> holds, Action acquire)
        {
            T shown = capture();
            if (holds(shown)) acquire();
            return shown;
        }
    }
}
