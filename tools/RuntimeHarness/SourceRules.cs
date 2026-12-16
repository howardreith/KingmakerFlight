using System;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The flight-source rules the scenarios are held to (owner amendment of 2026-12-14, F3; reviews R6 and R7 on PR #23):
    /// which scenarios may use the product's developer override, and whether a flyer's flight is still bound to the source
    /// it took off on. Pure, so the offline tests can hold them (the game's buffs and units are compared as plain objects,
    /// by identity).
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
        /// One airborne sample of a flyer's binding, against the buff its flight took off on (<paramref name="takeoffBuff"/>;
        /// null at the takeoff itself): "unbound" (its flight holds no source token), "foreign" (the bound buff belongs to
        /// another unit), "substituted" (the token now resolves to another buff than the takeoff's), "lost" (the token no
        /// longer resolves, or the buff is no longer one of the product's active, unsuppressed sources on the flyer: removed,
        /// ended or suppressed) or "bound". Identity, never names: two Red Wings buffs are two buffs.
        /// </summary>
        public static string Binding(object unit, bool hasToken, object boundBuff, object takeoffBuff, object boundOwner, bool boundIsActiveSource)
        {
            if (!hasToken) return "unbound";
            if (boundBuff == null) return "lost";
            if (unit == null || !ReferenceEquals(boundOwner, unit)) return "foreign";
            if (takeoffBuff != null && !ReferenceEquals(boundBuff, takeoffBuff)) return "substituted";
            return boundIsActiveSource ? "bound" : "lost";
        }

        /// <summary>
        /// A takeoff bound to its source: the flight is bound to a buff of the flyer's own that is the very buff the product's
        /// registry finds active on the flyer (<paramref name="activeBuff"/>, owned by <paramref name="activeOwner"/>).
        /// </summary>
        public static bool TakeoffBound(object unit, object activeBuff, object activeOwner, string binding, object boundBuff) =>
            binding == "bound" && activeBuff != null && ReferenceEquals(activeBuff, boundBuff) && unit != null && ReferenceEquals(activeOwner, unit);

        /// <summary>The longest a lost source's flight may take to complete its landing (seconds).</summary>
        public const float LossLandingSeconds = 5f;

        /// <summary>
        /// A flight whose source was lost completed its landing: the product recorded a new completed SourceLost release of
        /// this flyer and the flyer was measured grounded with nothing owned, within <see cref="LossLandingSeconds"/>. Flight
        /// letting go of the altitude alone (a pending placement, a foreign writer) is not a landing (review R7-F1).
        /// </summary>
        public static bool LossCompleted(float seconds, bool releasedSourceLost, bool grounded) => releasedSourceLost && grounded && seconds <= LossLandingSeconds;
    }
}
