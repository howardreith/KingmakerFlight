using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A unit's native height carrier, seen without game types. Altitude is metres above the unit's reference surface
    /// (the ground the engine's own placement raycast finds under it); world elevation is the engine's business. The
    /// carrier lives on the entity for its whole lifetime; placing the unit at surface + carrier needs it to be in the
    /// scene with a view, which can be unavailable while the entity survives (out of the scene, or a view rebuilt).
    /// </summary>
    public interface IFlightBody
    {
        /// <summary>Stable identity of the unit in the loaded game.</summary>
        string Id { get; }

        /// <summary>True while the unit's entity has not been destroyed (its carrier can still be written).</summary>
        bool Exists { get; }

        /// <summary>True while the unit is in the scene with a view the engine can place.</summary>
        bool CanPlace { get; }

        /// <summary>The native carrier's current value, whoever wrote it.</summary>
        float NativeHeight { get; }

        /// <summary>Writes the native carrier on the entity.</summary>
        void WriteCarrier(float metres);

        /// <summary>Has the engine place the unit on its reference surface at the current carrier value (needs a view).</summary>
        void Place();
    }

    public enum ReleaseReason
    {
        Landed,
        Disabled,
        Unloaded,
        AreaUnloading,
        BodyInvalid,
        ViewLost,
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

    /// <summary>One owned unit: what this controller wrote to its carrier and what it must restore.</summary>
    public sealed class FlightRecord
    {
        internal FlightRecord(IFlightBody body, float baseline)
        {
            Body = body;
            Baseline = baseline;
            Altitude = baseline;
        }

        public IFlightBody Body { get; }

        /// <summary>The carrier value found at takeoff; every release restores exactly this.</summary>
        public float Baseline { get; }

        /// <summary>The carrier value this controller's last completed write set (confirmed, whatever placement did after).</summary>
        public float Altitude { get; internal set; }

        /// <summary>
        /// A carrier write whose outcome is unknown because it threw: the carrier may hold this value or
        /// <see cref="Altitude"/>. Null whenever the last write completed.
        /// </summary>
        public float? UnknownWrite { get; internal set; }

        /// <summary>A write or placement of this controller failed; the unit is released as a fault.</summary>
        public bool Faulted { get; internal set; }

        /// <summary>Set once a release has begun; the record stays until the carrier and placement are both restored.</summary>
        public ReleaseReason? Releasing { get; internal set; }

        /// <summary>The carrier is restored but the engine has not yet placed the unit (no view, or placement failed).</summary>
        public bool PlacementPending { get; internal set; }

        /// <summary>
        /// Whether the carrier holds exactly the value this controller's last completed write set, or (only while a write's
        /// outcome is unknown) the value of that write. The carrier is a float field that reads back the exact value
        /// written, so any other value, however close, and any earlier value of ours, belongs to another writer.
        /// </summary>
        internal bool HoldsOurValue(float native) => native == Altitude || (UnknownWrite.HasValue && native == UnknownWrite.Value);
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
    /// writer of their native height while it owns them. It never overrides a value another writer put there: it refuses
    /// to take off over a foreign height, and if the carrier changes under it, it relinquishes ownership. Every release
    /// restores exactly the carrier value found at takeoff and keeps the unit's record until the carrier and the
    /// engine's placement are both restored, retrying each frame if a step fails or the view is missing.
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

        /// <summary>Units this controller still holds, including releases that have not completed.</summary>
        public int OwnedCount => owned.Count;

        public IEnumerable<FlightRecord> Owned => owned.Values;

        /// <summary>Releases begun but not yet complete (carrier or placement still to restore).</summary>
        public int PendingReleaseCount
        {
            get
            {
                int count = 0;
                foreach (FlightRecord record in owned.Values) if (record.Releasing.HasValue) count++;
                return count;
            }
        }

        public bool IsAirborne(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) && !record.Releasing.HasValue;

        public float? OwnedAltitude(string unitId) => IsAirborne(unitId) ? owned[unitId].Altitude : (float?)null;

        public FlightRecord Find(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) ? record : null;

        /// <summary>Raises a grounded unit. Returns null on success, otherwise why it was refused (nothing written).</summary>
        public string TryTakeOff(IFlightBody body, float altitude)
        {
            if (body == null || !body.Exists || !body.CanPlace) return "the unit is not in the loaded scene";
            if (owned.TryGetValue(body.Id, out FlightRecord existing)) return existing.Releasing.HasValue ? "the unit's previous landing has not finished" : "the unit is already airborne";
            if (!Limits.Contains(altitude)) return OutsideLimits(altitude);
            float baseline = body.NativeHeight;
            if (Math.Abs(baseline) > Tolerance) return "another writer holds the unit's height (" + baseline.ToString("0.###") + " m)";
            var record = new FlightRecord(body, baseline);
            owned[body.Id] = record;
            Apply(record, altitude);
            Raise(body.Id, "takeoff", altitude, null);
            return null;
        }

        /// <summary>Changes an owned unit's altitude within limits. Returns null on success, otherwise the refusal.</summary>
        public string TrySetAltitude(IFlightBody body, float altitude)
        {
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return "the unit is not airborne";
            if (!Limits.Contains(altitude)) return OutsideLimits(altitude);
            if (!Verify(record)) return "the unit's flight was released";
            Apply(record, altitude);
            Raise(body.Id, "altitude", altitude, null);
            return null;
        }

        /// <summary>
        /// Returns an owned unit to the ground. True when the landing completed; false when the unit was not airborne or
        /// a step failed, in which case the record stays and later frames finish it.
        /// </summary>
        public bool Land(IFlightBody body)
        {
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return false;
            return Release(record, ReleaseReason.Landed);
        }

        /// <summary>Per-frame upkeep: finishes pending releases, drops vanished units and yields to foreign writers.</summary>
        public void Tick()
        {
            if (owned.Count == 0) return;
            foreach (FlightRecord record in Snapshot())
            {
                if (record.Releasing.HasValue) Release(record, record.Releasing.Value);
                else Verify(record);
            }
        }

        /// <summary>
        /// Releases every owned unit (disable, unload, area change, fault). Each record is handled independently; returns
        /// how many could not be completed now (their records stay, and later ticks retry them).
        /// </summary>
        public int ReleaseAll(ReleaseReason reason)
        {
            int unresolved = 0;
            foreach (FlightRecord record in Snapshot())
            {
                if (!Release(record, record.Releasing ?? reason)) unresolved++;
            }

            return unresolved;
        }

        private bool Verify(FlightRecord record)
        {
            if (!record.Body.Exists)
            {
                owned.Remove(record.Body.Id);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.BodyInvalid + "; entity gone, nothing written");
                return false;
            }

            if (!record.Body.CanPlace)
            {
                // The entity survives out of the scene or without a view: restore its carrier now; placement follows
                // when it can be placed again.
                Release(record, ReleaseReason.ViewLost);
                return false;
            }

            if (record.Faulted)
            {
                Release(record, ReleaseReason.Fault);
                return false;
            }

            float native = record.Body.NativeHeight;
            if (!record.HoldsOurValue(native))
            {
                // Another writer (for example a jump/flight ability or a pit) took the carrier: never fight it.
                owned.Remove(record.Body.Id);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.ForeignWriter + " wrote " + native.ToString("0.###"));
                return false;
            }

            return true;
        }

        /// <summary>Restores the carrier and placement; true when the record is finished and removed.</summary>
        private bool Release(FlightRecord record, ReleaseReason reason)
        {
            bool first = !record.Releasing.HasValue;
            record.Releasing = reason;
            IFlightBody body = record.Body;
            if (!body.Exists)
            {
                owned.Remove(body.Id);
                Raise(body.Id, "released", record.Altitude, reason + "; entity gone, nothing written");
                return true;
            }

            if (!record.PlacementPending)
            {
                float native = body.NativeHeight;
                if (!record.HoldsOurValue(native))
                {
                    owned.Remove(body.Id);
                    Raise(body.Id, "released", record.Altitude, reason + "; carrier held by another writer (" + native.ToString("0.###") + "), left unchanged");
                    return true;
                }

                try
                {
                    record.UnknownWrite = record.Baseline;
                    body.WriteCarrier(record.Baseline);
                }
                catch (Exception exception)
                {
                    if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; carrier restore failed: " + exception.Message);
                    return false;
                }

                record.Altitude = record.Baseline;
                record.UnknownWrite = null;
                record.PlacementPending = true;
            }

            if (!body.CanPlace)
            {
                if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; carrier restored, placement waits for the unit to return to the scene");
                return false;
            }

            if (body.NativeHeight != record.Altitude)
            {
                // Another writer took the carrier while placement was pending: its value and placement are its own.
                owned.Remove(body.Id);
                Raise(body.Id, "released", record.Altitude, reason + "; carrier taken by another writer (" + body.NativeHeight.ToString("0.###") + ") before placement, left unchanged");
                return true;
            }

            try
            {
                body.Place();
            }
            catch (Exception exception)
            {
                if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; placement failed: " + exception.Message);
                return false;
            }

            owned.Remove(body.Id);
            Raise(body.Id, "released", record.Altitude, reason.ToString());
            return true;
        }

        private static void Apply(FlightRecord record, float altitude)
        {
            record.UnknownWrite = altitude;
            try
            {
                record.Body.WriteCarrier(altitude);
            }
            catch
            {
                record.Faulted = true; // the carrier may hold the old or the new value
                throw;
            }

            record.Altitude = altitude; // the write completed: only this value is ours from now on
            record.UnknownWrite = null;
            try
            {
                record.Body.Place();
            }
            catch
            {
                record.Faulted = true;
                throw;
            }
        }

        private string OutsideLimits(float altitude) =>
            "altitude " + altitude.ToString("0.###") + " m is outside " + Limits.Minimum.ToString("0.###") + "-" + Limits.Maximum.ToString("0.###") + " m";

        private List<FlightRecord> Snapshot() => new List<FlightRecord>(owned.Values);

        private void Raise(string unitId, string kind, float altitude, string detail) => Changed?.Invoke(new FlightEvent(unitId, kind, altitude, detail));
    }
}
