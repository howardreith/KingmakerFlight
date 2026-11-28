using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// One OS key press as a balanced pair. The key-down is sent only while the game holds the foreground; once a down
    /// was sent, the matching key-up is always sent (even after focus moved or the operation was cancelled), so a key is
    /// never left down. A key-up without a preceding down is never sent. Pure logic, also covered by the offline tests.
    /// </summary>
    internal sealed class KeyPress : IDisposable
    {
        private readonly Func<bool> isForeground;
        private readonly Func<bool, bool> send;

        /// <param name="isForeground">Whether the game window holds the foreground now.</param>
        /// <param name="send">Sends key-down (true) or key-up (false); returns whether the event was delivered.</param>
        public KeyPress(Func<bool> isForeground, Func<bool, bool> send)
        {
            this.isForeground = isForeground;
            this.send = send;
        }

        public bool DownSent { get; private set; }
        public bool UpSent { get; private set; }

        /// <summary>True when no key was left down.</summary>
        public bool Balanced => !DownSent || UpSent;

        public bool Down()
        {
            if (DownSent || !isForeground()) return false;
            DownSent = send(true);
            return DownSent;
        }

        public void Up()
        {
            if (DownSent && !UpSent) UpSent = send(false);
        }

        public void Dispose() => Up();
    }
}
