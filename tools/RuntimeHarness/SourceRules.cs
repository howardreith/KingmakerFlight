using System;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The flight-source rules the scenarios are held to (owner amendment of 2026-12-14, F3; review R6 on PR #23): which
    /// scenarios may use the product's developer override, and whether a flyer's flight is bound to its own active source.
    /// Pure, so the offline tests can hold them (the game's buffs and units are compared as plain objects, by identity).
    /// </summary>
    public static class SourceRules
    {
        /// <summary>
        /// The legacy scenarios whose wingless test flyer takes off: the Sprint 01 cases (elevation, teardown, deadline,
        /// unload interruption, controls) and the Sprint 02 reach, movement and encounter cases. The fixture tool and the
        /// surveys never take off and run without the override, as does everything from Sprint 03 on.
        /// </summary>
        private static readonly string[] WinglessTakeoffScenarios = { "s01a-", "s01b-", "s02-reach", "s02-movement", "s02-encounter" };

        /// <summary>Whether <paramref name="scenario"/> runs with the product's developer override AllowUnsourcedFlight on.</summary>
        public static bool UsesUnsourcedFlight(string scenario) =>
            scenario != null && WinglessTakeoffScenarios.Any(prefix => scenario.StartsWith(prefix, StringComparison.Ordinal));

        /// <summary>
        /// One airborne sample of a flyer's binding: "unbound" (its flight holds no source token), "stale" (the token no longer
        /// resolves to a buff, or the buff is no longer on the flyer: its source ended), "foreign" (the buff belongs to another
        /// unit) or "bound" (a buff of the flyer's own, still on it). Identity, never names: two flyers' Red Wings are two buffs.
        /// </summary>
        public static string Binding(object unit, bool hasToken, object boundBuff, object boundOwner, bool boundOnUnit)
        {
            if (!hasToken) return "unbound";
            if (boundBuff == null) return "stale";
            if (unit == null || !ReferenceEquals(boundOwner, unit)) return "foreign";
            return boundOnUnit ? "bound" : "stale";
        }

        /// <summary>
        /// A takeoff bound to its source: the flight is bound to a buff of the flyer's own that is the very buff the product's
        /// registry finds active on the flyer (<paramref name="activeBuff"/>, owned by <paramref name="activeOwner"/>).
        /// </summary>
        public static bool TakeoffBound(object unit, object activeBuff, object activeOwner, string binding, object boundBuff) =>
            binding == "bound" && activeBuff != null && ReferenceEquals(activeBuff, boundBuff) && unit != null && ReferenceEquals(activeOwner, unit);

        /// <summary>The longest a flight may stay airborne on an ended source before its source-lost landing (seconds).</summary>
        public const float StaleLandingSeconds = 5f;

        /// <summary>
        /// A stretch of airborne samples on an ended source is the source-lost landing in progress: acceptable only when it
        /// ended with the flyer landed, within <see cref="StaleLandingSeconds"/>.
        /// </summary>
        public static bool StaleStretchLanded(float seconds, bool endedLanded) => endedLanded && seconds <= StaleLandingSeconds;
    }
}
