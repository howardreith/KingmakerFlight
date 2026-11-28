using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The pass/fail rules of the native checks, separated from game access so the offline tests can show each rule
    /// failing on a no-op, a refused transition or a missing measurement. Every rule requires its precondition to have
    /// been observed: a check never passes because something was not measured.
    /// </summary>
    internal static class ScenarioChecks
    {
        public const float HeightTolerance = 0.05f;
        public const float GroundTolerance = 0.1f;

        /// <summary>A transition to <paramref name="expected"/> was accepted and the unit was measured there.</summary>
        public static bool ReachedAltitude(string refusal, float? measuredAboveSurface, float expected) =>
            refusal == null && measuredAboveSurface.HasValue && Math.Abs(measuredAboveSurface.Value - expected) <= HeightTolerance;

        /// <summary>The unit was measured on its surface with an empty carrier.</summary>
        public static bool Grounded(float? carrier, float? measuredAboveSurface) =>
            carrier.HasValue && Math.Abs(carrier.Value) <= 0.002f && measuredAboveSurface.HasValue && Math.Abs(measuredAboveSurface.Value) <= GroundTolerance;

        /// <summary>
        /// A grounded move order: the unit moved, every sampled frame found the ground under it, at least
        /// <paramref name="minSamples"/> frames were sampled, it stayed on the surface, it stopped near the target and the
        /// carrier stayed empty.
        /// </summary>
        public static bool GroundedMove(bool moved, bool stopped, int samples, int framesWithoutGround, float maxDistanceFromSurface, float travelled, float remaining, float carrier, int minSamples = 10) =>
            moved && stopped && samples >= minSamples && framesWithoutGround == 0 && maxDistanceFromSurface <= 0.15f && travelled > 1f && remaining < 0.6f && Math.Abs(carrier) <= 0.002f;

        /// <summary>An idle hold: enough samples, unit idle throughout, no drift, no entity/view split, carrier unchanged.</summary>
        public static bool Hold(int samples, bool movedDuringHold, float entityYRange, float maxEntityViewDelta, float maxCarrierError, float? ownedAltitude, float altitude, int minSamples = 30) =>
            samples >= minSamples && !movedDuringHold && entityYRange < 0.01f && maxEntityViewDelta < 0.01f && maxCarrierError < 0.001f && ownedAltitude.HasValue && Math.Abs(ownedAltitude.Value - altitude) < 0.002f;

        /// <summary>Each sweep point was accepted and measured at its labelled altitude.</summary>
        public static bool SweepMeasured(IList<SweepPoint> points, IEnumerable<float> expectedAltitudes) =>
            points != null && points.Count > 0 && expectedAltitudes.All(a => points.Any(p => Math.Abs(p.Label - a) < 0.001f && ReachedAltitude(p.Refusal, p.MeasuredAboveSurface, a)));

        /// <summary>
        /// The native melee query changes with altitude: both directions answered at every point, they agree, the lowest
        /// point is in reach and the highest is not.
        /// </summary>
        public static bool ReachChangesWithAltitude(IList<SweepPoint> points) =>
            points != null && points.Count >= 2 && points.All(p => p.FlyerReaches.HasValue && p.ReferenceReaches.HasValue && p.FlyerReaches == p.ReferenceReaches)
            && points.First().FlyerReaches == true && points.Last().FlyerReaches == false;

        /// <summary>
        /// The product released this unit because its area unloaded, after the reload began, and the reloaded unit is
        /// grounded and unowned.
        /// </summary>
        public static bool AreaUnloadReleased(IList<string> eventsSinceReload, string unitId, bool wasAirborne, float? reloadedCarrier, bool reloadedOwned) =>
            wasAirborne && eventsSinceReload != null && eventsSinceReload.Any(e => e.Contains("released " + unitId + " ") && e.Contains("AreaUnloading"))
            && reloadedCarrier.HasValue && Math.Abs(reloadedCarrier.Value) <= 0.002f && !reloadedOwned;

        internal sealed class SweepPoint
        {
            public float Label;
            public string Refusal;
            public float? MeasuredAboveSurface;
            public bool? FlyerReaches;
            public bool? ReferenceReaches;
        }
    }
}
