using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 23 (E1): what one change of a flyer's lift was, for the damage-free observer. Every path Flight has today resolves
    /// without a fall: a release restores the takeoff height (an ordinary landing, a failed check's safe landing, a lost source,
    /// a disable, an unload, a fault), the Fly spell's expiry or dispel ends its protected descent, and a failed wing check drops
    /// 10 ft or touches down. The category names which, and "no fall" is part of every name: a fall needs positive evidence the
    /// observer does not yet accept (the mission's rule), so an unrecognised cause is classified as harmless, never as a fall.
    /// </summary>
    public static class LiftEvents
    {
        /// <param name="releaseDetail">The release's detail as Flight records it (it starts with the release reason), or null for a
        /// change that is not a release.</param>
        /// <param name="inProtectedDescent">The flight was in the Fly spell's protected descent.</param>
        /// <param name="stepDownMetres">How far the flyer was lowered in one step (a wing drop is 3.048 m).</param>
        public static string Category(string releaseDetail, bool inProtectedDescent, float stepDownMetres)
        {
            string reason = releaseDetail?.Split(' ', ':', '(')[0] ?? "";
            switch (reason)
            {
                case "Landed": return "ordinary landing; no fall";
                case "FlyCheckFailed": return "failed check, safe landing; no fall";
                case "SourceLost": return inProtectedDescent ? "protected descent ended; no fall" : "source lost, safe restore; no fall";
                case "Disabled":
                case "Unloaded":
                case "AreaUnloading":
                case "ViewLost":
                case "Fault":
                case "BodyInvalid":
                case "ForeignWriter":
                    return "harmless recovery (" + reason + "); no fall";
            }
            if (releaseDetail == null && stepDownMetres >= 3.0f) return "wing drop of 10 ft; no fall";
            if (releaseDetail == null && stepDownMetres > 0.5f) return "lowered in one step; no fall";
            return "unknown provenance, treated as harmless; no fall";
        }

        /// <summary>A category the observer records as a fall: none today (the mission requires positive evidence each time).</summary>
        public static bool IsFall(string category) => category != null && !category.EndsWith("no fall", StringComparison.Ordinal);
    }
}
