using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 (owner item 7), Pro review R12: a maneuver a flyer failed stays unavailable until the flyer has completed one
    /// round of combat time after the failure, whatever the combat mode in between: in turn-based combat its own turn ending
    /// while combat stays turn-based, in real-time combat its six-second round (RoundClock) completing. Switching between the
    /// modes completes no round, so flipping modes never resets a turn's risk; leaving combat clears everything.
    /// </summary>
    public sealed class ManeuverLockout
    {
        private readonly Dictionary<string, int> rounds = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, int>> failed = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);

        private int Round(string unit) => rounds.TryGetValue(unit, out int n) ? n : 0;

        /// <summary>The unit failed this maneuver (its key, as the pilot's plan names it) in its current round.</summary>
        public void Fail(string unit, string maneuverKey)
        {
            if (unit == null || maneuverKey == null) return;
            if (!failed.TryGetValue(unit, out Dictionary<string, int> keys)) failed[unit] = keys = new Dictionary<string, int>(StringComparer.Ordinal);
            keys[maneuverKey] = Round(unit);
        }

        /// <summary>The unit completed a round of combat time (see the class summary for what counts).</summary>
        public void RoundCompleted(string unit)
        {
            if (unit == null) return;
            rounds[unit] = Round(unit) + 1;
            failed.Remove(unit);
        }

        /// <summary>The maneuvers still unavailable to the unit.</summary>
        public ICollection<string> Active(string unit) =>
            unit != null && failed.TryGetValue(unit, out Dictionary<string, int> keys) ? (ICollection<string>)new List<string>(keys.Keys) : new string[0];

        public bool HasFailed(string unit, string maneuverKey) =>
            unit != null && maneuverKey != null && failed.TryGetValue(unit, out Dictionary<string, int> keys) && keys.ContainsKey(maneuverKey);

        /// <summary>Out of combat (or a lost flight): nothing is carried.</summary>
        public void Clear(string unit = null)
        {
            if (unit == null) failed.Clear();
            else failed.Remove(unit);
        }

        /// <summary>The failures a check is judged against: this record's and a turn record's (either may be null).</summary>
        public static ICollection<string> Union(ICollection<string> a, ICollection<string> b)
        {
            var all = new HashSet<string>(StringComparer.Ordinal);
            if (a != null) foreach (string k in a) all.Add(k);
            if (b != null) foreach (string k in b) all.Add(k);
            return new List<string>(all);
        }
    }

    /// <summary>
    /// Sprint 16 (owner item 7), Pro review R11: real time pays an order's height and turns in elapsed game time. The order's
    /// price is what the same order costs in turn-based combat (the pilot's maneuver cost, or the source's ordinary rates);
    /// flown in the time that price takes at the flyer's speed, a combined order's route is flown at the matching fraction of
    /// that speed. A vertical-only order already takes its price's time (a climb at half speed, a descent at full).
    /// </summary>
    public static class RealTimePace
    {
        /// <summary>The fraction of its speed a real-time order's route is flown at, or null when its route pays for itself.</summary>
        public static float? Fraction(float routeMetres, float priceMetres)
        {
            if (!(routeMetres > 0.05f) || !(priceMetres > routeMetres + 0.01f)) return null;
            return Math.Max(0.1f, routeMetres / priceMetres);
        }

        /// <summary>The game seconds the order takes at that pace (for the lab and the measurement).</summary>
        public static float Seconds(float routeMetres, float priceMetres, float speedMetresPerSecond) =>
            speedMetresPerSecond > 0f ? Math.Max(routeMetres, priceMetres) / speedMetresPerSecond : 0f;
    }

    /// <summary>
    /// Pro review R16: a point teleport's pinned target stays within the ability's range in three dimensions (the game
    /// measures it on the floor alone). The highest arrival altitude above the target floor that keeps the aerial point
    /// within range of the caster; unbounded when the floor point itself is out of range (the game then refuses it).
    /// </summary>
    public static class PointTeleportReach
    {
        public static float HighestArrival(float range, float flatMetres, float casterY, float floorY)
        {
            if (!(flatMetres < range)) return float.PositiveInfinity;
            return casterY + (float)Math.Sqrt(range * range - flatMetres * flatMetres) - floorY;
        }
    }
}
