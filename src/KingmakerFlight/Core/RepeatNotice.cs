namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 19 (A2, "avoid AI spam"): in real-time combat the party AI re-issues a character's automatic ability every few
    /// frames after a refusal, and each new approach met the same refusal; the same sentence was shown 45 times in one cell
    /// (run 20261229T085221Z). A notice identical to the one last shown for the same character within its display time is not
    /// shown again; the refusal itself still applies every time.
    /// </summary>
    public static class RepeatNotice
    {
        /// <summary>Whether to show <paramref name="text"/> now, given the last notice shown for that character and when.</summary>
        public static bool Show(string lastText, float lastAt, string text, float now, float window) =>
            text == null || lastText != text || !(now - lastAt < window);
    }
}
