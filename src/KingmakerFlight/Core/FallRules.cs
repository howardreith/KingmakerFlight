using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 23 (E1, E2): the first genuine fall, behind its own option (off by default). With the maneuverability pilot on, a
    /// flyer held up by physical wings that fails the DC 10 check after a hit to the wings by five or more falls instead of
    /// dropping 10 ft (one event cannot cause both). The fall is its height above the floor beneath; it deals 1d6 per complete
    /// 10 ft (3.048 m) fallen, at most 20d6, once, through the game's own damage, after the flyer is on the ground (so the
    /// damage cannot start another wing check). A miss by one to four keeps the 10 ft drop; the option off keeps every path as
    /// before; any doubt keeps the safe landing.
    /// </summary>
    public static class FallRules
    {
        public const float TenFeetMetres = 3.048f;
        public const int MaxDice = 20;
        public const int FallMargin = 5;

        /// <summary>Whether a failed wing check is a fall: the option on and the check missed by five or more.</summary>
        public static bool Falls(bool option, int total, int dc) => option && total <= dc - FallMargin;

        /// <summary>
        /// The dice for a fall of <paramref name="metres"/>: one per complete 10 ft, at most 20. Exact at the game's unit
        /// boundaries: 3.047999 m is none, 3.048 m one, 6.096 m two, 9.000 m two.
        /// </summary>
        public static int Dice(float metres)
        {
            if (float.IsNaN(metres) || metres <= 0f) return 0;
            // The distance to the micrometre, divided exactly (a float holds 9.144 m as 9.1439991 m: a plain division gave 2 dice).
            decimal micrometres = (decimal)Math.Round((double)metres, 6);
            int dice = (int)decimal.Floor(micrometres / 3.048m);
            return Math.Min(MaxDice, Math.Max(0, dice));
        }

        /// <summary>The combat log line for a fall.</summary>
        public static string Line(string who, int missedBy, float metres, int dice, bool protectedFall) =>
            who + " misses the Fly check by " + missedBy + " after a hit to the wings and falls " + metres.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " m"
            + (protectedFall ? "; Feather Fall: no damage." : dice == 0 ? "; less than 10 ft: no damage." : ": " + dice + "d6 falling damage.");
    }
}
