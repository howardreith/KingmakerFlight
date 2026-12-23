using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 (owner item 10): the one clearance decision for a flyer over a support point. It combines what the airspace
    /// check leaves above the normal maximum (reviewed room grants, the conservative indoor band, the actual body height) with
    /// the support lift the route sweep adds, less a small precision margin, so a height offered here is never refused by
    /// the route sweep or the per-tick check at that point. Every control asks this one decision: the Ctrl drag, Page edits,
    /// the controller, level clicks, each formation slot and the final validation.
    /// </summary>
    public struct Headroom
    {
        /// <summary>Kept below the measured limit so float and contact noise never turn an accepted height into a refusal.</summary>
        public const float Margin = 0.02f;

        /// <summary>Even the minimum hover does not fit: only a grounded endpoint is legal here.</summary>
        public bool GroundOnly { get; private set; }

        /// <summary>The highest legal altitude when it is below the normal maximum; null when the normal maximum fits.</summary>
        public float? Cap { get; private set; }

        /// <summary>Whether the decision could be made at all (no floor or no airspace reading: the route sweep decides).</summary>
        public bool Known { get; private set; }

        /// <summary>The quiet label for a target held at the cap.</summary>
        public string Reason { get; private set; }

        public static Headroom Unknown => default(Headroom);

        /// <summary>
        /// From the airspace remaining above the normal maximum (negative: how far the maximum is too high) and the support
        /// lift at that point. A non-finite remainder is an unknown decision.
        /// </summary>
        public static Headroom From(AltitudeLimits limits, float remainingAtMaximum, float lift, string reason)
        {
            if (limits == null || float.IsNaN(remainingAtMaximum) || float.IsNegativeInfinity(remainingAtMaximum) || float.IsNaN(lift)) return Unknown;
            var headroom = new Headroom { Known = true, Reason = reason ?? "indoor limit" };
            if (float.IsPositiveInfinity(remainingAtMaximum)) return headroom;
            // Floor to whole centimetres: the label never promises a height the sweep would refuse.
            // (A hundredth of a millimetre absorbs float rounding of the inputs, never a real centimetre.)
            double highest = Math.Floor(((double)limits.Maximum + remainingAtMaximum - Math.Max(0f, lift) - Margin) * 100.0 + 1e-3) / 100.0;
            if (highest >= limits.Maximum) return headroom;
            if (highest < limits.Minimum) headroom.GroundOnly = true;
            else headroom.Cap = (float)highest;
            return headroom;
        }

        /// <summary>The altitude range the controls may offer here.</summary>
        public AltitudeLimits Limits(AltitudeLimits normal) =>
            GroundOnly ? new AltitudeLimits(normal.Minimum, normal.Minimum) : Cap.HasValue ? new AltitudeLimits(normal.Minimum, Math.Min(normal.Maximum, Cap.Value)) : normal;

        /// <summary>A requested altitude brought within the legal range (a ground-only point keeps the minimum; its order lands or walks).</summary>
        public float Clamp(float altitude) => Cap.HasValue && altitude > Cap.Value ? Cap.Value : altitude;

        /// <summary>Whether a target is held at the cap (the label says so instead of refusing).</summary>
        public bool AtCap(float altitude) => Cap.HasValue && altitude >= Cap.Value - 0.005f;

        /// <summary>"1.18 m · indoor limit", or "ground only · not enough headroom to hover", or null.</summary>
        public string Label(float altitude) =>
            GroundOnly ? "ground only · not enough headroom to hover"
            : AtCap(altitude) ? Cap.Value.ToString("0.00") + " m · " + Reason : null;
    }
}
