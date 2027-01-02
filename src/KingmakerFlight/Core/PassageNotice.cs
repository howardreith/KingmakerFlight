namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 20 (B2): the combat log line for one of the game's own moves held for a low passage, written once Flight's descent or
    /// landing for it has settled (Codex R1-F1: the order's receipt is empty while it is pending). It names what Flight did (a
    /// descent to the height the passage allows, or a landing where no hover fits), whether it stopped short and where, and the
    /// movement Flight charged for it in turn-based combat. The move itself stays the game's, which charges its own walk.
    /// </summary>
    public static class PassageNotice
    {
        private const float MetresPerFoot = 0.3048f;

        /// <param name="ended">The order's outcome: "arrived", or why it ended short.</param>
        /// <param name="height">The height the flyer was left at.</param>
        public static string Line(string who, float? low, float chargedMetres, string ended, float height)
        {
            string what = low.HasValue
                ? who + " descends to " + Metres(low.Value) + " m to pass the low passage"
                : who + " lands to walk through the low passage";
            string cost = chargedMetres > 0.0005f ? Feet(chargedMetres) + " ft of movement for the " + (low.HasValue ? "descent" : "landing") : null;
            bool shortOf = ended != null && ended != "arrived";
            if (shortOf)
                return what + " (stopped at " + Metres(height) + " m: " + ended + (cost != null ? "; " + cost : "") + ").";
            return cost != null ? what + " (" + cost + ")." : what + ".";
        }

        private static string Metres(float m) => m.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        private static string Feet(float metres) => (metres / MetresPerFoot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }
}
