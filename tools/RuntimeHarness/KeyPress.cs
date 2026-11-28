using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// One OS key press delivered as a single atomic unit: key-down and key-up are injected together in one call, and only
    /// while the game's own window holds the foreground, so the pair is never split across a focus change, no key is ever
    /// left down, and no event is delivered to another application. The recipient (the foreground process at injection)
    /// is recorded. Pure logic, also covered by the offline tests.
    /// </summary>
    internal sealed class KeyPress
    {
        private readonly Func<int> foregroundProcess;
        private readonly int gameProcess;
        private readonly Func<bool> sendPair;

        /// <param name="foregroundProcess">The process id owning the foreground window now.</param>
        /// <param name="gameProcess">The game's process id.</param>
        /// <param name="sendPair">Injects key-down and key-up in one call; returns whether both were accepted.</param>
        public KeyPress(Func<int> foregroundProcess, int gameProcess, Func<bool> sendPair)
        {
            this.foregroundProcess = foregroundProcess;
            this.gameProcess = gameProcess;
            this.sendPair = sendPair;
        }

        /// <summary>The process the pair went to, or null when nothing was sent.</summary>
        public int? Recipient { get; private set; }

        public bool Sent { get; private set; }

        /// <summary>Sends the pair if the game holds the foreground; returns whether it was sent.</summary>
        public bool Press()
        {
            if (Sent) return false;
            int foreground = foregroundProcess();
            if (foreground != gameProcess) return false;
            Sent = sendPair();
            if (Sent) Recipient = foreground;
            return Sent;
        }
    }
}
