using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// One OS key press confined to the game: key-down and key-up are posted as window messages to the game's own window
    /// handle (never to whatever holds the focus), and only after the handle is confirmed to belong to the game process,
    /// so no event can reach another application whatever the focus does. The recipient window and process are
    /// recorded; receipt is established separately by the game's observed reaction. Pure logic, also covered offline.
    /// </summary>
    internal sealed class KeyPress
    {
        private readonly Func<IntPtr> gameWindow;
        private readonly Func<IntPtr, int> windowProcess;
        private readonly int gameProcess;
        private readonly Func<IntPtr, int> postEvents;
        private readonly Func<bool> gameForeground;

        /// <param name="gameWindow">The game's main window handle (zero when it has none).</param>
        /// <param name="windowProcess">The process owning a window handle.</param>
        /// <param name="gameProcess">The game's process id.</param>
        /// <param name="postEvents">Posts key-down, then (only if that was queued) key-up to that window; returns how many
        /// of the two events were queued (0, 1 or 2).</param>
        /// <param name="gameForeground">Whether the game held the foreground (observed at the press; optional).</param>
        public KeyPress(Func<IntPtr> gameWindow, Func<IntPtr, int> windowProcess, int gameProcess, Func<IntPtr, int> postEvents, Func<bool> gameForeground = null)
        {
            this.gameWindow = gameWindow;
            this.windowProcess = windowProcess;
            this.gameProcess = gameProcess;
            this.postEvents = postEvents;
            this.gameForeground = gameForeground;
        }

        /// <summary>Events queued to the game's window by this press: 0 (nothing dispatched), 1 (partial) or 2.</summary>
        public int EventsPosted { get; private set; }

        /// <summary>Some but not all events were dispatched: a failed press, never a skipped one.</summary>
        public bool Partial => EventsPosted == 1;

        /// <summary>Whether the game held the foreground when the press was dispatched (null when not observed).</summary>
        public bool? ForegroundAtPress { get; private set; }

        /// <summary>The press's outcome: not_run (zero events dispatched), pass (both queued) or fail (partial).</summary>
        public string Status => EventsPosted == 0 ? "not_run" : EventsPosted == 2 ? "pass" : "fail";

        /// <summary>The window the pair was posted to, or null when nothing was sent.</summary>
        public IntPtr? RecipientWindow { get; private set; }

        /// <summary>The process owning the recipient window.</summary>
        public int? RecipientProcess { get; private set; }

        public bool Sent { get; private set; }

        /// <summary>Posts the pair to the game's window if that window belongs to the game; returns whether it was sent.</summary>
        public bool Press()
        {
            if (Sent || EventsPosted > 0) return false;
            IntPtr window = gameWindow();
            if (window == IntPtr.Zero) return false;
            int owner = windowProcess(window);
            if (owner != gameProcess) return false;
            ForegroundAtPress = gameForeground?.Invoke();
            EventsPosted = Math.Max(0, Math.Min(2, postEvents(window)));
            if (EventsPosted > 0)
            {
                RecipientWindow = window;
                RecipientProcess = owner;
            }

            Sent = EventsPosted == 2;
            return Sent;
        }
    }
}
