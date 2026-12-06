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
            // GreaseArea: the Grease spell's area effect (cylinder, 10 ft), as the installed game names it
            // (s02-survey run 20261205T211640Z on Assembly-CSharp 3b6450ff).
            "d46313be45054b248a1f1656ddb38614",
        };

        public static IEnumerable<string> Guids => guids;

        public static bool IsGroundHazard(string assetGuid) => assetGuid != null && guids.Contains(assetGuid);
    }
}
