using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A Wings press takes a hold on the pressed character's flight height before it captures what the button shows; if
    /// that capture fails, the press is discarded and the hold it took must end with it (independent review of S08-B on
    /// DESKTOP: a failed capture once cleared the press and left the hold set).
    /// </summary>
    public static class HeldPressCapture
    {
        /// <summary>
        /// Runs <paramref name="acquire"/>, then <paramref name="capture"/>; if the capture throws, runs
        /// <paramref name="release"/> and lets the exception go on.
        /// </summary>
        public static T Capture<T>(Action acquire, Action release, Func<T> capture)
        {
            acquire();
            try
            {
                return capture();
            }
            catch
            {
                release();
                throw;
            }
        }
    }
}
