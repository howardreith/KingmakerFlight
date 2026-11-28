using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A unit's native height carrier, seen without game types. Altitude is metres above the unit's reference surface
    /// (the ground the engine's own placement raycast finds under it); world elevation is the engine's business.
    /// </summary>
    public interface IFlightBody
    {
        /// <summary>Stable identity of the unit in the loaded game.</summary>
        string Id { get; }

        /// <summary>True while the unit is in the loaded scene with a view that can be placed.</summary>
        bool IsValid { get; }

        /// <summary>The native carrier's current value, whoever wrote it.</summary>
        float NativeHeight { get; }

        /// <summary>Writes the native carrier and re-places the unit on its reference surface at that height.</summary>
        void ApplyHeight(float metres);
    }

    public enum ReleaseReason
    {
        Landed,
        Disabled,
        Unloaded,
        AreaUnloading,
        BodyInvalid,
        ForeignWriter,
        Fault,
    }

    public sealed class AltitudeLimits
    {
        public AltitudeLimits(float minimum, float maximum)
        {
            if (!(minimum > 0f) || !(maximum >= minimum)) throw new ArgumentOutOfRangeException(nameof(maximum), "Require 0 < minimum <= maximum.");
            Minimum = minimum;
            Maximum = maximum;
        }

        public float Minimum { get; }
        public float Maximum { get; }

        public bool Contains(float altitude) => altitude >= Minimum && altitude <= Maximum;
    }

    /// <summary>One owned airborne unit: the altitude this controller wrote to its carrier.</summary>
    public sealed class FlightRecord
    {
        internal FlightRecord(IFlightBody body, float altitude)
        {
            Body = body;
            Altitude = altitude;
        }

        public IFlightBody Body { get; }
        public float Altitude { get; internal set; }

        /// <summary>A write of this controller threw part-way: the carrier may hold its partial value, so it stays ours.</summary>
        public bool WriteInterrupted { get; internal set; }
    }

    public sealed class FlightEvent
    {
        public FlightEvent(string unitId, string kind, float altitude, string detail)
        {
            UnitId = unitId;
            Kind = kind;
            Altitude = altitude;
            Detail = detail;
        }

        public string UnitId { get; }
        public string Kind { get; }
        public float Altitude { get; }
        public string Detail { get; }

        public override string ToString() => Kind + " " + UnitId + " altitude=" + Altitude.ToString("0.###") + (Detail == null ? "" : " (" + Detail + ")");
    }

    /// <summary>
    /// The single authoritative flight state: which units this mod holds airborne and at what altitude. It is the only
    /// writer of their native height while it owns them. It never overrides a value another writer put there: it
    /// refuses to take off over a foreign height, and if the carrier changes under it, it relinquishes ownership.
    /// Every release it performs restores only what it wrote.
    /// </summary>
    public sealed class FlightController
    {
        public const float Tolerance = 0.001f;

        private readonly Dictionary<string, FlightRecord> owned = new Dictionary<string, FlightRecord>(StringComparer.Ordinal);

        public FlightController(AltitudeLimits limits)
        {
            Limits = limits ?? throw new ArgumentNullException(nameof(limits));
        }

        public AltitudeLimits Limits { get; }

        public event Action<FlightEvent> Changed;

        public int OwnedCount => owned.Count;

        public IEnumerable<FlightRecord> Owned => owned.Values;

        public bool IsAirborne(string unitId) => unitId != null && owned.ContainsKey(unitId);

        public float? OwnedAltitude(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) ? record.Altitude : (float?)null;

        /// <summary>Raises a grounded unit. Returns null on success, otherwise why it was refused (nothing written).</summary>
        public string TryTakeOff(IFlightBody body, float altitude)
        {
            if (body == null || !body.IsValid) return "the unit is not in the loaded scene";
            if (owned.ContainsKey(body.Id)) return "the unit is already airborne";
            if (!Limits.Contains(altitude)) return "altitude " + altitude.ToString("0.###") + " m is outside " + Limits.Minimum.ToString("0.###") + "-" + Limits.Maximum.ToString("0.###") + " m";
            if (Math.Abs(body.NativeHeight) > Tolerance) return "another writer holds the unit's height (" + body.NativeHeight.ToString("0.###") + " m)";
            var record = new FlightRecord(body, altitude);
            owned[body.Id] = record;
            Apply(record, altitude);
            Raise(body.Id, "takeoff", altitude, null);
            return null;
        }

        /// <summary>Changes an owned unit's altitude within limits. Returns null on success, otherwise the refusal.</summary>
        public string TrySetAltitude(IFlightBody body, float altitude)
        {
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record)) return "the unit is not airborne";
            if (!Limits.Contains(altitude)) return "altitude " + altitude.ToString("0.###") + " m is outside " + Limits.Minimum.ToString("0.###") + "-" + Limits.Maximum.ToString("0.###") + " m";
            if (!Verify(record)) return "the unit's flight was released";
            record.Altitude = altitude;
            Apply(record, altitude);
            Raise(body.Id, "altitude", altitude, null);
            return null;
        }

        /// <summary>Returns an owned unit to the ground and releases it. False when it was not owned.</summary>
        public bool Land(IFlightBody body)
        {
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record)) return false;
            Release(record, ReleaseReason.Landed);
            return true;
        }

        /// <summary>Per-frame ownership check: drops units that left the scene and yields to foreign writers.</summary>
        public void Tick()
        {
            if (owned.Count == 0) return;
            foreach (FlightRecord record in Snapshot()) Verify(record);
        }

        /// <summary>Releases every owned unit (disable, unload, area change, fault), restoring what this controller wrote.</summary>
        public void ReleaseAll(ReleaseReason reason)
        {
            foreach (FlightRecord record in Snapshot()) Release(record, reason);
        }

        private bool Verify(FlightRecord record)
        {
            if (!record.Body.IsValid)
            {
                owned.Remove(record.Body.Id);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.BodyInvalid.ToString());
                return false;
            }

            if (record.WriteInterrupted)
            {
                Release(record, ReleaseReason.Fault);
                return false;
            }

            float native = record.Body.NativeHeight;
            if (Math.Abs(native - record.Altitude) > Tolerance)
            {
                // Another writer (for example a jump/flight ability or a pit) took the carrier: never fight it.
                owned.Remove(record.Body.Id);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.ForeignWriter + " wrote " + native.ToString("0.###"));
                return false;
            }

            return true;
        }

        private void Release(FlightRecord record, ReleaseReason reason)
        {
            owned.Remove(record.Body.Id);
            string detail = reason.ToString();
            if (!record.Body.IsValid)
            {
                detail += "; unit no longer in scene, nothing written";
            }
            else if (!record.WriteInterrupted && Math.Abs(record.Body.NativeHeight - record.Altitude) > Tolerance)
            {
                detail += "; carrier held by another writer (" + record.Body.NativeHeight.ToString("0.###") + "), left unchanged";
            }
            else
            {
                record.Body.ApplyHeight(0f);
            }

            Raise(record.Body.Id, "released", record.Altitude, detail);
        }

        private static void Apply(FlightRecord record, float altitude)
        {
            try
            {
                record.Body.ApplyHeight(altitude);
            }
            catch
            {
                record.WriteInterrupted = true;
                throw;
            }
        }

        private List<FlightRecord> Snapshot() => new List<FlightRecord>(owned.Values);

        private void Raise(string unitId, string kind, float altitude, string detail) => Changed?.Invoke(new FlightEvent(unitId, kind, altitude, detail));
    }
}
