using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The moving landing's ledger (`pad moving land`): a pad order interrupted by Y settles twice, the glide's own account
    /// ("walked= route= base= extra= charged= arrivalWalk= bends= p= v= residual= outcome=reconciled") and then the landing's
    /// ("vertical=land quote= charged= height= outcome=arrived"), each recorded as it ends (FlightApi.RecordContinuousSettlement).
    /// The landing's record replaces the glide's as the last one, so the harness keeps every line of the trial and judges both
    /// (Codex round 14, R13-F1: the glide's account had been dropped). Exactly one of each, the glide's first; the glide reconciled
    /// with no residual and its walk equal to the walk the game debited; the landing at its shown price; and the turn's whole debit
    /// equal to the walk, the glide's other charges and the landing's charge, each to 2 mm.
    /// </summary>
    internal static class MovingLandLedger
    {
        public const float Tolerance = 0.002f;

        /// <summary>The number after "key=" in a settlement line, or NaN.</summary>
        public static float Field(string line, string key)
        {
            Match m = Regex.Match(line ?? "", "(?:^| )" + Regex.Escape(key) + "=(-?[0-9.]+)");
            return m.Success && float.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : float.NaN;
        }

        private static bool Near(float a, float b) => Math.Abs(a - b) <= Tolerance;

        /// <param name="lines">Every settlement line recorded during the trial, in order.</param>
        /// <param name="nativeWalk">The walk the game debited during the trial (turn time moved × speed).</param>
        /// <param name="shownLanding">The landing price shown when Y was pressed (the height then).</param>
        /// <param name="spend">The turn's whole debit over the trial.</param>
        public static List<string> Judge(IList<string> lines, float nativeWalk, float shownLanding, float spend)
        {
            var problems = new List<string>();
            lines = lines ?? new List<string>();
            List<int> glides = Enumerable.Range(0, lines.Count).Where(i => (lines[i] ?? "").StartsWith("walked=", StringComparison.Ordinal)).ToList();
            List<int> lands = Enumerable.Range(0, lines.Count).Where(i => (lines[i] ?? "").StartsWith("vertical=land ", StringComparison.Ordinal)).ToList();
            if (glides.Count != 1) problems.Add("glide accounts: " + glides.Count);
            if (lands.Count != 1) problems.Add("landing accounts: " + lands.Count);
            if (lines.Count != glides.Count + lands.Count) problems.Add("other settlements: " + (lines.Count - glides.Count - lands.Count));
            if (glides.Count != 1 || lands.Count != 1) return problems;
            string glide = lines[glides[0]], land = lines[lands[0]];
            if (glides[0] > lands[0]) problems.Add("the landing settled before the glide");
            if (!glide.EndsWith(" outcome=reconciled", StringComparison.Ordinal)) problems.Add("glide not reconciled");
            if (!Near(Field(glide, "residual"), 0f)) problems.Add("glide residual " + Field(glide, "residual"));
            if (!Near(Field(glide, "walked"), nativeWalk)) problems.Add("glide walked " + Field(glide, "walked") + " but the game debited " + nativeWalk);
            if (!land.EndsWith(" outcome=arrived", StringComparison.Ordinal)) problems.Add("landing did not arrive");
            if (!Near(Field(land, "quote"), shownLanding) || !Near(Field(land, "charged"), shownLanding)) problems.Add("landing not at its shown price " + shownLanding);
            float accounted = nativeWalk + Field(glide, "charged") + Field(glide, "arrivalWalk") + Field(glide, "bends") + Field(land, "charged");
            if (!Near(accounted, spend)) problems.Add("unexplained debit " + (spend - accounted));
            return problems;
        }
    }
}
