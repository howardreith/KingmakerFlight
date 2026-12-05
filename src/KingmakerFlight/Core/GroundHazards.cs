using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// The ground-hazard area effects a unit Flight holds airborne does not occupy (see the native GroundHazardGuard),
    /// named by blueprint identity. Sprint 02 names exactly the hazards it qualifies; every other area effect keeps the
    /// engine's own membership.
    /// </summary>
    public static class GroundHazards
    {
        private static readonly HashSet<string> guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Filled from the s02-survey record of the installed game (blueprint name and AssetGuid).
        };

        public static IEnumerable<string> Guids => guids;

        public static bool IsGroundHazard(string assetGuid) => assetGuid != null && guids.Contains(assetGuid);
    }
}
