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
        private readonly Func<IntPtr, bool> postPair;

        /// <param name="gameWindow">The game's main window handle (zero when it has none).</param>
        /// <param name="windowProcess">The process owning a window handle.</param>
        /// <param name="gameProcess">The game's process id.</param>
        /// <param name="postPair">Posts key-down then key-up to that window; returns whether both were queued.</param>
        public KeyPress(Func<IntPtr> gameWindow, Func<IntPtr, int> windowProcess, int gameProcess, Func<IntPtr, bool> postPair)
        {
            this.gameWindow = gameWindow;
            this.windowProcess = windowProcess;
            this.gameProcess = gameProcess;
            this.postPair = postPair;
        }

        /// <summary>The window the pair was posted to, or null when nothing was sent.</summary>
        public IntPtr? RecipientWindow { get; private set; }

        /// <summary>The process owning the recipient window.</summary>
        public int? RecipientProcess { get; private set; }

        public bool Sent { get; private set; }

        /// <summary>Posts the pair to the game's window if that window belongs to the game; returns whether it was sent.</summary>
        public bool Press()
        {
            if (Sent) return false;
            IntPtr window = gameWindow();
            if (window == IntPtr.Zero) return false;
            int owner = windowProcess(window);
            if (owner != gameProcess) return false;
            Sent = postPair(window);
            if (Sent)
            {
                RecipientWindow = window;
                RecipientProcess = owner;
            }

            return Sent;
        }
    }
}
