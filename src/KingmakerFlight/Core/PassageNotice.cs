namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 20 (B2): the combat log line for one of the game's own moves held for a low passage. It names what Flight does (a
    /// descent to the height the passage allows, or a landing where no hover fits) and what Flight charges for it in
    /// turn-based combat: the movement already debited, or the movement a landing will be charged as it settles. The move
    /// itself stays the game's, which charges its own walk.
    /// </summary>
    public static class PassageNotice
    {
        private const float MetresPerFoot = 0.3048f;

        public static string Line(string who, float? low, float chargedMetres, float dueMetres)
        {
            string what = low.HasValue
                ? who + " descends to " + low.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " m to pass the low passage"
                : who + " lands to walk through the low passage";
            if (chargedMetres > 0.0005f) return what + " (" + Feet(chargedMetres) + " ft of movement for the " + (low.HasValue ? "descent" : "landing") + ").";
            if (dueMetres > 0.0005f) return what + " (" + Feet(dueMetres) + " ft of movement charged as it lands).";
            return what + ".";
        }

        private static string Feet(float metres) => (metres / MetresPerFoot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }
}
