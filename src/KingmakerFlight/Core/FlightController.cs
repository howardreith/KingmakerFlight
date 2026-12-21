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

        /// <summary>
        /// True while one of the engine's own height writers is acting on this unit (for example a pit holding it, or a
        /// flight ability moving it). Such a writer may write any value, including exactly the one this controller wrote,
        /// so the carrier's value alone cannot reveal it.
        /// </summary>
        bool NativeWriterActive { get; }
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
        CombatStarted,
        CombatModeChanged,
        Fault,

        /// <summary>The unit's flight source (its Wings buff) ended or was suppressed while it flew.</summary>
        SourceLost,

        /// <summary>
        /// The flyer failed the Fly check its turn's end needed under the maneuverability pilot (Sprint 07): a controlled
        /// landing through the ordinary release, free of movement.
        /// </summary>
        FlyCheckFailed,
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
        private static long nextSerial;

        /// <summary>
        /// When the latched loss was first seen: true if Flight's own ground store for this landing had already taken effect,
        /// false if not, null if that could not be read (then decided later from the carrier).
        /// </summary>
        public bool? LatchedGroundStore { get; internal set; }

        /// <summary>The flight's source ended during one of Flight's own operations: consumed before this record acts again.</summary>
        public bool SourceLossLatched { get; internal set; }

        /// <summary>A pending paid landing's source ended while the carrier could not be read: paid or free is decided next.</summary>
        public bool LostSourceUndecided { get; internal set; }

        /// <summary>Unique for each flight (each takeoff), never reused: a later flight on the same source differs.</summary>
        public long Serial { get; }
        internal readonly FlightRevision Revision = new FlightRevision();

        internal FlightRecord(IFlightBody body, float baseline)
        {
            Serial = System.Threading.Interlocked.Increment(ref nextSerial);
            Body = body;
            Baseline = baseline;
            Altitude = baseline;
            Requested = baseline;
        }

        public IFlightBody Body { get; }

        /// <summary>The carrier value found at takeoff; every release restores exactly this.</summary>
        public float Baseline { get; }

        /// <summary>
        /// The carrier value this controller's last completed write set (confirmed, whatever placement did after): the
        /// marked value <see cref="FlightController.CarrierValue"/> of <see cref="Requested"/> while airborne, or the
        /// baseline once a restore completed.
        /// </summary>
        public float Altitude { get; internal set; }

        /// <summary>The altitude last requested and written (the player-facing value; the carrier holds its marked form).</summary>
        public float Requested { get; internal set; }

        /// <summary>
        /// A carrier write whose outcome is unknown because it threw: the carrier may hold this value or the value it held
        /// before the write (<see cref="Altitude"/>, or the value observed just before a restore attempt). Null whenever
        /// the last write completed.
        /// </summary>
        public float? UnknownWrite { get; internal set; }

        /// <summary>
        /// The carrier value of ours observed immediately before the restore write now in flight or last failed; null
        /// until a restore is attempted and again once one completes. While set it replaces <see cref="Altitude"/> as the
        /// value the carrier held before the uncertain write, so a value of ours that an earlier uncertain write left in
        /// the carrier stays recognised as ours across a restore write that threw.
        /// </summary>
        internal float? ObservedBeforeRestore { get; set; }

        /// <summary>
        /// The value of the first carrier write by another writer observed while this record existed (reported by the
        /// native setter hook through <see cref="FlightController.ObserveCarrierWrite"/>), whatever value it wrote: a
        /// copy-back of the carrier's own value, or exactly the marked value this controller wrote, included. Once set,
        /// the carrier is never again treated as ours: nothing is written or placed for this unit.
        /// </summary>
        public float? ForeignWriteSeen { get; internal set; }

        /// <summary>A write or placement of this controller failed; the unit is released as a fault.</summary>
        public bool Faulted { get; internal set; }

        /// <summary>
        /// How the record's release finished (Codex round 9): true when this controller restored the carrier and placed
        /// the unit, false when it yielded to another writer or the entity went, null while unfinished or when the record
        /// was removed without a release. Set once, by whichever release pass finished it (a queued pass included).
        /// </summary>
        public bool? RestoredByFlight { get; internal set; }

        /// <summary>
        /// A disable or unload requested from inside an operation while this record's paid landing was under way (Codex round
        /// 12): kept on the record until a retry decides whether Flight's ground store had taken effect (the landing stays
        /// paid) or not (it becomes this free release), however many retries that takes.
        /// </summary>
        internal ReleaseReason? InterruptedBy { get; set; }

        /// <summary>Set once a release has begun; the record stays until the carrier and placement are both restored.</summary>
        public ReleaseReason? Releasing { get; internal set; }

        /// <summary>The start of this flight's release has been announced (FlightController.ReleaseStarting, once per flight).</summary>
        internal bool ReleaseStartAnnounced { get; set; }

        /// <summary>The carrier is restored but the engine has not yet placed the unit (no view, or placement failed).</summary>
        public bool PlacementPending { get; internal set; }

        /// <summary>
        /// The movement charge of the ordinary paid landing this release carries out, if any: settled once when this
        /// controller's restore write completes, cancelled if the record ends without it.
        /// </summary>
        public DescentCharge Charge { get; internal set; }

        /// <summary>
        /// The flight source this flight took off with (its Wings buff), or null for an unsourced developer flight. It
        /// belongs to this record, so it ends with this flight.
        /// </summary>
        public string Source { get; internal set; }

        /// <summary>
        /// Whether the carrier holds exactly the value it last verifiably held from this controller (the last completed
        /// write, or the value of ours observed just before a restore attempt), or (only while a write's outcome is
        /// unknown) the value of that write. The carrier is a float field that reads back the exact value written, so any
        /// other value, however close, and any earlier value of ours, belongs to another writer.
        /// </summary>
        internal bool HoldsOurValue(float native)
        {
            // An observed write by another writer settles it, even when it left exactly our value (a copy-back).
            if (ForeignWriteSeen.HasValue) return false;
            float before = ObservedBeforeRestore ?? Altitude;
            return native == before || (UnknownWrite.HasValue && native == UnknownWrite.Value);
        }

        /// <summary>How another writer's hold on the carrier was recognised, for the release event.</summary>
        internal string ForeignDetail(float native) =>
            ForeignWriteSeen.HasValue
                ? native.ToString("0.###") + "; a write by another writer was observed (" + ForeignWriteSeen.Value.ToString("0.###") + ")"
                : native.ToString("0.###");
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
    /// to take off over a foreign height or while a native writer acts on the unit, and if the carrier changes under it or
    /// a native writer starts acting on the unit (even at exactly this controller's value), it relinquishes ownership
    /// without writing. Every release restores exactly the carrier value found at takeoff and keeps the unit's record
    /// until the carrier and the engine's placement are both restored, retrying each frame if a step fails or the view is
    /// missing.
    /// </summary>
    public sealed class FlightController
    {
        /// <summary>Geometric tolerance for position measurements only; carrier values are always compared exactly.</summary>
        public const float Tolerance = 0.001f;

        private readonly Dictionary<string, FlightRecord> owned = new Dictionary<string, FlightRecord>(StringComparer.Ordinal);

        public FlightController(AltitudeLimits limits)
        {
            Limits = limits ?? throw new ArgumentNullException(nameof(limits));
        }

        public AltitudeLimits Limits { get; }

        public event Action<FlightEvent> Changed;

        /// <summary>
        /// Raised once per flight, the first time its record enters the releasing state: whatever starts the release (a
        /// landing, a release of every flight, a lost source, a fault, a release queued from inside another operation), and
        /// whether or not the restoration then completes. Whoever must stop acting on the flight at once (an aimed order)
        /// listens here; "released" and "release-pending" on <see cref="Changed"/> remain the outcome and diagnostic
        /// events. The event's kind is "release-starting" and its detail the release reason.
        /// </summary>
        public event Action<FlightEvent> ReleaseStarting;

        // The one place a record enters (or changes its reason within) the releasing state.
        private void MarkReleasing(FlightRecord record, ReleaseReason reason)
        {
            record.Revision.Invalidate();
            record.Releasing = reason;
            if (record.ReleaseStartAnnounced) return;
            record.ReleaseStartAnnounced = true;
            try
            {
                ReleaseStarting?.Invoke(new FlightEvent(record.Body.Id, "release-starting", record.Altitude, reason.ToString()));
            }
            catch (Exception)
            {
                // A failing listener must not abort the release; the record's state already says it is releasing.
            }
        }

        /// <summary>Units this controller still holds, including releases that have not completed.</summary>
        public int OwnedCount => owned.Count;

        /// <summary>
        /// True while this controller needs the setter hook's reports and store gate: it owns a flight, or a takeoff is
        /// watching its not yet owned unit (Codex round 21: a native filter on owned flights alone dropped the first
        /// takeoff's reports).
        /// </summary>
        public bool ObservesWrites => owned.Count > 0 || takeoffCandidate != null;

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

        /// <summary>
        /// Whether this controller currently holds the unit airborne: a record that is not releasing and on which no write
        /// by another writer has been observed. A record the setter hook already marked as taken over stays until the next
        /// tick or request relinquishes it, but from the moment of the observation it is not reported as owned.
        /// </summary>
        public bool IsAirborne(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) && !record.Releasing.HasValue && !record.ForeignWriteSeen.HasValue;

        /// <summary>The requested altitude of an airborne unit (its carrier holds the marked form, <see cref="CarrierValue"/>).</summary>
        public float? OwnedAltitude(string unitId) => IsAirborne(unitId) ? owned[unitId].Requested : (float?)null;

        /// <summary>
        /// The carrier value this controller writes for a requested altitude: the requested value with the lowest bit of
        /// its IEEE-754 representation flipped, one unit in the last place (about 2.4e-7 m at 3 m, far below placement and
        /// rendering resolution). A writer that assigns the altitude itself (exactly 3 m, say) leaves a different bit
        /// pattern, so ownership, recognised only by the exact pattern this controller wrote, is not mistaken for that
        /// write (R3-F3). Defined for the positive finite altitudes the limits allow.
        /// </summary>
        public static float CarrierValue(float altitude)
        {
            int bits = BitConverter.ToInt32(BitConverter.GetBytes(altitude), 0) ^ 1;
            return BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
        }

        public FlightRecord Find(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) ? record : null;

        /// <summary>Carrier writes by other writers observed on owned units (the setter hook's reports, ours excluded).</summary>
        public int ForeignWritesObserved { get; private set; }

        // The single setter invocation this controller is making now: its unit and exact bits, until the hook reports it.
        private SelfWrite selfWrite;

        /// <summary>The unit a takeoff is preparing, watched for any carrier write until it is owned or refused.</summary>
        private string takeoffCandidate;

        private bool candidateWritten;

        /// <summary>Set when a landing in the current command was turned into the free SourceLost release.</summary>
        private bool landTurnedFree;

        /// <summary>Set when a landing in the current command was turned into a queued disable or unload release.</summary>
        private bool landReleasedFree;

        /// <summary>
        /// Reports a carrier write, as the native setter hook sees every call to it. Exactly one report is this
        /// controller's own: the first call, during its own write, on the same unit with exactly the bits it is writing.
        /// Every other call is another writer's, whatever its value: a second call with the same bits (a copy-back made
        /// from inside the setter call, before Flight's write returns), a call on another unit during Flight's write, and
        /// any call outside it. On a unit this controller owns such a call marks the record; from then on the unit is not
        /// reported as owned and the carrier is never treated as ours, so the write in progress places nothing and
        /// reports no success, and the next tick, landing or release relinquishes ownership without a write or a
        /// placement. Calls on units this controller does not own are ignored.
        /// </summary>
        public void ObserveCarrierWrite(string unitId, float value)
        {
            if (unitId == null) return;
            if (selfWrite != null && !selfWrite.Reported && string.Equals(selfWrite.UnitId, unitId, StringComparison.Ordinal) && Bits(value) == selfWrite.Bits)
            {
                selfWrite.Reported = true;
                return;
            }

            // Another writer's call on the unit Flight is writing now: its bits decide whether Flight's own store, still to
            // come in this invocation, may proceed (AllowCarrierStore).
            if (selfWrite != null && string.Equals(selfWrite.UnitId, unitId, StringComparison.Ordinal)) selfWrite.ForeignBits = Bits(value);
            // A write on the unit a takeoff is preparing (not yet owned): that takeoff's carrier check no longer holds.
            if (takeoffCandidate != null && string.Equals(takeoffCandidate, unitId, StringComparison.Ordinal)) candidateWritten = true;
            if (!owned.TryGetValue(unitId, out FlightRecord record)) return;
            record.Revision.Invalidate();
            ForeignWritesObserved++;
            if (!record.ForeignWriteSeen.HasValue) record.ForeignWriteSeen = value;
        }

        /// <summary>
        /// The setter's store gate, asked inside every setter invocation immediately before it stores the value, after every
        /// callback that runs ahead of the store (any prefix, whatever its order). False only for this controller's own
        /// store, while its write is in progress, when the most recent call by another writer observed on that unit during
        /// the write carried different bits: that value was stored first, and storing Flight's would overwrite it. The
        /// other writer's bits then stay in the carrier, nothing is written back and the write reports a takeover
        /// (<see cref="ObserveCarrierWrite"/> marked the record). Every other store proceeds: another writer's, and Flight's
        /// own when no other writer called or the other writer stored exactly Flight's bits (the carrier then holds them).
        /// </summary>
        public bool AllowCarrierStore(string unitId, float value)
        {
            SelfWrite self = selfWrite;
            if (self == null || unitId == null || !string.Equals(self.UnitId, unitId, StringComparison.Ordinal) || Bits(value) != self.Bits) return true;
            if (!self.ForeignBits.HasValue || self.ForeignBits.Value == self.Bits) return true;
            CarrierStoresWithheld++;
            return false;
        }

        /// <summary>Stores of Flight's own value withheld by <see cref="AllowCarrierStore"/> to keep another writer's value.</summary>
        public int CarrierStoresWithheld { get; private set; }

        /// <summary>This controller's own carrier write: one setter invocation, recognised by <see cref="ObserveCarrierWrite"/>.</summary>
        private void WriteOwn(IFlightBody body, float value)
        {
            SelfWrite outer = selfWrite; // restored afterwards, should a foreign call during the write reach this controller
            selfWrite = new SelfWrite(body.Id, Bits(value));
            operationDepth++;
            try
            {
                body.WriteCarrier(value);
            }
            finally
            {
                operationDepth--;
                selfWrite = outer;
            }
        }

        private static int Bits(float value) => BitConverter.ToInt32(BitConverter.GetBytes(value), 0);

        /// <summary>
        /// Flight's own operations under way (a takeoff, altitude change, landing, release pass or carrier write): a source
        /// loss reached from inside one, through another writer's hook, is latched on the flight's record and consumed before
        /// that record can complete a command, retry or settle a charge.
        /// </summary>
        private int operationDepth;

        private T Guard<T>(Func<T> operation)
        {
            operationDepth++;
            try { return operation(); }
            finally { operationDepth--; }
        }

        /// <summary>
        /// A public command: refused (<paramref name="refused"/>) when issued from inside another of Flight's operations
        /// (another writer's hook calling back into Flight), so it can never act on, or consume the latch of, a flight the
        /// outer operation is still completing.
        /// </summary>
        private T Command<T>(Func<T> operation, T refused)
        {
            if (operationDepth > 0) return refused;
            T result = Guard(operation);
            // A release pass requested from inside the operation (another writer's hook disabling or unloading Flight) runs
            // now that it has unwound.
            // A landing the disable interrupted carries it on its record (InterruptedBy; Codex rounds 11 and 12), so this pass
            // and any later retry decide paid or free from Flight's ground store. A request queued again during the pass (a
            // placement callback releasing again) is already on the records; it is drained here too and never left armed for a
            // later command (Codex round 13).
            for (int pass = 0; pass < 4 && queuedRelease.HasValue; pass++)
            {
                ReleaseReason reason = queuedRelease.Value;
                queuedRelease = null;
                Guard(() => ReleaseRecords(reason));
            }

            queuedRelease = null;

            return result;
        }

        /// <summary>
        /// Whether a flight source token is still active for a unit (set by the native layer); a takeoff re-checks its exact
        /// source before the first write.
        /// </summary>
        public Func<IFlightBody, string, bool> SourceStillActive { get; set; }

        /// <summary>The held flight's exact source is known and no longer active (re-checked inside a guarded command).</summary>
        private bool SourceGone(FlightRecord record) =>
            record.Source != null && SourceStillActive != null && !SafeSourceCheck(record.Body, record.Source);

        private bool SafeSourceCheck(IFlightBody body, string source)
        {
            try { return SourceStillActive(body, source); }
            catch (Exception) { return false; } // unconfirmable: not active
        }

        /// <summary>A release pass requested while an operation was under way, run when it unwinds.</summary>
        private ReleaseReason? queuedRelease;

        /// <summary>One of Flight's operations is under way (a command issued now would be refused).</summary>
        public bool Busy => operationDepth > 0;

        /// <summary>The refusal of a command issued from inside another Flight operation.</summary>
        public const string NestedCommand = "another Flight operation is in progress";

        /// <summary>The exact IEEE-754 bits of a carrier value.</summary>
        public static int FloatBits(float value) => Bits(value);

        private sealed class SelfWrite
        {
            public SelfWrite(string unitId, int bits)
            {
                UnitId = unitId;
                Bits = bits;
            }

            public string UnitId { get; }
            public int Bits { get; }
            public bool Reported { get; set; }

            /// <summary>The bits of the most recent other-writer call on this unit during the write.</summary>
            public int? ForeignBits { get; set; }
        }

        /// <summary>
        /// Another writer's call reached the setter during this controller's own write: the unit is relinquished at once,
        /// with nothing placed, and the caller reports the refusal instead of success.
        /// </summary>
        private string RelinquishDuringWrite(FlightRecord record, string operation)
        {
            Forget(record);
            float native = record.Body.NativeHeight;
            Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.ForeignWriter + " wrote during Flight's " + operation + ": " + record.ForeignDetail(native) + "; nothing placed");
            return "another writer took the unit's height during the " + operation + "; left unchanged";
        }

        /// <summary>
        /// The refusal a takeoff to <paramref name="altitude"/> would meet now, decided from reads only: nothing is written
        /// and nothing is owned. Null when <see cref="TryTakeOff(IFlightBody, float, string)"/> would attempt the write, with the
        /// same refusals in the same order. A change after this read (another writer, the source ending) can still refuse
        /// the takeoff itself.
        /// </summary>
        public string TakeOffPrecheck(IFlightBody body, float altitude, string source = null)
        {
            if (Busy) return NestedCommand;
            if (body == null || !body.Exists || !body.CanPlace) return "the unit is not in the loaded scene";
            if (owned.TryGetValue(body.Id, out FlightRecord existing))
                return existing.ForeignWriteSeen.HasValue ? "another writer holds the unit's height; Flight's control is ending"
                    : existing.Releasing.HasValue ? "the unit's previous landing has not finished" : "the unit is already airborne";
            if (!Limits.Contains(altitude)) return OutsideLimits(altitude);
            if (body.NativeWriterActive) return "a native writer (a pit or a flight ability) is acting on the unit's height";
            float baseline;
            try { baseline = body.NativeHeight; }
            catch (Exception) { return UnreadableHeight; } // the takeoff itself would fail at this read
            if (!(baseline == 0f)) return "another writer holds the unit's height (" + baseline.ToString("0.###") + " m)";
            // The exact source the takeoff would be granted for (a source a quote has seen but not yet bound is checked when
            // the command binds it).
            if (source != null && source != PreviewSource && SourceStillActive != null && !SafeSourceCheck(body, source)) return SourceEndedDuring;
            return (body as IFloorClearance)?.CheckHeight(altitude);
        }

        /// <summary>
        /// The source a quote passes for an active source it has seen but not bound to a flight (binding allocates the
        /// exact instance's token, which a quote must not do). The command binds and checks it.
        /// </summary>
        public const string PreviewSource = "(active source, bound by the command)";

        /// <summary>The refusal of a command on a flight another effect has taken over.</summary>
        public const string AnotherEffectEnded = "another effect holds the unit's height; flight control has ended";

        /// <summary>
        /// The refusal an altitude change to <paramref name="altitude"/> would meet now, from reads only (see
        /// <see cref="TakeOffPrecheck"/>); null when <see cref="TrySetAltitude"/> would attempt it.
        /// </summary>
        public string AltitudePrecheck(IFlightBody body, float altitude)
        {
            if (Busy) return NestedCommand;
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return "the unit is not airborne";
            if (record.SourceLossLatched || SourceGone(record)) return SourceEndedDuring;
            if (!Limits.Contains(altitude)) return OutsideLimits(altitude);
            // Verify's conditions, read without acting on them: the command would release the flight instead.
            if (!record.Body.Exists || record.Body.NativeWriterActive || !record.Body.CanPlace || record.Faulted) return "the unit's flight was released";
            bool? ours = HoldsOurValueNow(record);
            if (!ours.HasValue) return UnreadableHeight;
            return ours.Value ? (record.Body as IFloorClearance)?.CheckHeight(altitude) : "the unit's flight was released";
        }

        /// <summary>
        /// The refusal a landing would meet now, from reads only (see <see cref="TakeOffPrecheck"/>); null when
        /// <see cref="Land(IFlightBody, DescentCharge, out string)"/> would land the unit (now, or over later frames while it
        /// cannot be placed).
        /// </summary>
        public string LandPrecheck(IFlightBody body)
        {
            if (Busy) return NestedCommand;
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return "the unit is not airborne";
            if (record.SourceLossLatched || SourceGone(record)) return SourceEndedDuring;
            // Release's conditions for leaving the unit to another writer, read without acting on them.
            if (!record.Body.Exists || record.Body.NativeWriterActive) return AnotherEffectEnded;
            if (record.PlacementPending) return null;
            bool? ours = HoldsOurValueNow(record);
            if (!ours.HasValue) return UnreadableHeight;
            return ours.Value ? (record.Body as IFloorClearance)?.CheckLanding() : AnotherEffectEnded;
        }

        /// <summary>
        /// The quote's refusal when the unit's height cannot be read: the command itself would fail at that read (its fault
        /// handling then releases every flight), so the order is not offered.
        /// </summary>
        public const string UnreadableHeight = "the unit's height cannot be read";

        /// <summary>Whether the carrier holds Flight's value; null when it cannot be read.</summary>
        /// <summary>
        /// Whether a held flight's source has ended (latched, or no longer active), read without acting on it: the per-frame
        /// source check, and every command's preparation, would release the flight for free.
        /// </summary>
        public bool SourceLost(IFlightBody body) =>
            body != null && owned.TryGetValue(body.Id, out FlightRecord record) && !record.Releasing.HasValue && !record.ForeignWriteSeen.HasValue
            && (record.SourceLossLatched || SourceGone(record));

        private static bool? HoldsOurValueNow(FlightRecord record)
        {
            try { return record.HoldsOurValue(record.Body.NativeHeight); }
            catch (Exception) { return null; }
        }

        /// <summary>Raises a grounded unit. Returns null on success, otherwise why it was refused (nothing written).</summary>
        public string TryTakeOff(IFlightBody body, float altitude) => TryTakeOff(body, altitude, null);

        /// <summary>A takeoff on a flight source (recorded on the flight; see <see cref="OnSourceLost"/>).</summary>
        public string TryTakeOff(IFlightBody body, float altitude, string source) => Command(() => TakeOff(body, altitude, source), NestedCommand);

        // Only a timed takeoff can acquire the carrier below hover height. Validate its
        // complete destination and the first step before publishing ownership.
        internal string BeginRise(IFlightBody body, float target, float first, string source) =>
            Command(() => TakeOff(body, first, source, target), NestedCommand);

        private string TakeOff(IFlightBody body, float altitude, string source, float? risingTo = null)
        {
            if (body == null || !body.Exists || !body.CanPlace) return "the unit is not in the loaded scene";
            if (owned.TryGetValue(body.Id, out FlightRecord existing))
                return existing.ForeignWriteSeen.HasValue ? "another writer holds the unit's height; Flight's control is ending"
                    : existing.Releasing.HasValue ? "the unit's previous landing has not finished" : "the unit is already airborne";
            if (!Limits.Contains(risingTo ?? altitude) || !(altitude > 0f) || altitude > (risingTo ?? altitude))
                return OutsideLimits(altitude);
            float baseline;
            // From the first carrier read until the flight is owned, any write on this unit is observed (Codex rounds 15
            // and 16): a hook in any of the reads or lookups below that writes a height stops the takeoff.
            takeoffCandidate = body.Id;
            candidateWritten = false;
            try
            {
                if (body.NativeWriterActive) return "a native writer (a pit or a flight ability) is acting on the unit's height";
                // An unreadable height is this takeoff's refusal, as its quote shows (Pro's #9 rereview): nothing is written
                // or owned yet, so it must not reach the native guard, which would release every other flyer as a fault.
                try { baseline = body.NativeHeight; }
                catch (Exception) { return UnreadableHeight; }
                // The carrier reads back exactly what was written: any value but an exact zero, however small, is another
                // writer's height (and NaN is never ground).
                if (!(baseline == 0f)) return "another writer holds the unit's height (" + baseline.ToString("0.###") + " m)";
                string floorRefusal = (body as IFloorClearance)?.CheckHeight(risingTo ?? altitude);
                if (risingTo.HasValue && floorRefusal == null) floorRefusal = (body as IFloorClearance)?.CheckHeight(altitude);
                if (floorRefusal != null) return floorRefusal;
                // The exact source this takeoff was granted for, re-checked after the carrier read (and any hook in it).
                if (source != null && SourceStillActive != null && !SafeSourceCheck(body, source)) return SourceEndedDuring;
                // A native writer started by a hook in that lookup.
                if (body.NativeWriterActive) return "a native writer started acting on the unit's height during the takeoff";
                // After the last external call: a write observed on the unit, or a disable or unload requested during any of
                // them (Pro rereview of bf341e0), is honoured before the flight is created or anything is written.
                if (candidateWritten) return "another writer wrote the unit's height during the takeoff; left unchanged";
                if (queuedRelease.HasValue) return ReleasedDuring;
            }
            finally
            {
                takeoffCandidate = null;
            }

            // Pro S12 F4: a save begun before this flight cannot account for it.
            SaveCustody.Acquiring();
            var record = new FlightRecord(body, baseline) { Source = source };
            owned[body.Id] = record;
            if (!Apply(record, altitude)) return RelinquishDuringWrite(record, "takeoff");
            Raise(body.Id, "takeoff", altitude, null);
            if (record.Releasing.HasValue)
            {
                // Flight was disabled or unloaded during this command: the queued release proceeds and the command is refused.
                TryRelease(record, record.Releasing.Value);
                return ReleasedDuring;
            }

            if (record.SourceLossLatched || SourceGone(record))
            {
                // The source ended during this takeoff (latched by a source check, or found gone now, after the write): the
                // flight is released for free, and the command is refused (so it is never charged).
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            // A write by another writer, a disable or unload, or a source loss latched by a nested check, during that last
            // lookup (Codex rounds 17 and 18): refused, never charged.
            if (record.SourceLossLatched)
            {
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            if (record.ForeignWriteSeen.HasValue) return RelinquishDuringWrite(record, "takeoff");
            if (record.Releasing.HasValue)
            {
                TryRelease(record, record.Releasing.Value);
                return ReleasedDuring;
            }

            return null;
        }

        /// <summary>The refusal of a command during which Flight was disabled or unloaded.</summary>
        public const string ReleasedDuring = "Flight released the unit during the command";

        /// <summary>The refusal of a command during which the flight's source ended.</summary>
        public const string SourceEndedDuring = "the flight source ended during the command; the unit is released";

        /// <summary>Changes an owned unit's altitude within limits. Returns null on success, otherwise the refusal.</summary>
        public string TrySetAltitude(IFlightBody body, float altitude) => Command(() => SetAltitude(body, altitude, false), NestedCommand);

        /// <summary>
        /// The owner's height write for a magical descent (Sprint 13 stage C): as <see cref="TrySetAltitude"/>, with every
        /// guard (ownership, the source, the floor, another writer), except that it may go below the player's minimum height,
        /// down to the ground, so the descent is continuous to contact. Never used for an order or a key.
        /// </summary>
        public string TryDescendTo(IFlightBody body, float altitude) => Command(() => SetAltitude(body, altitude, true), NestedCommand);

        /// <summary><see cref="TryDescendTo"/>'s answer when the floor's clearance is reached below the minimum height: contact.</summary>
        public const string DescentContact = "the ground is reached";

        /// <summary>The height below which a magical descent's floor-clearance refusal is contact (one frame's step and more).</summary>
        public const float DescentContactMetres = 0.15f;

        private string SetAltitude(IFlightBody body, float altitude, bool descent)
        {
            if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return "the unit is not airborne";
            // A latched loss, or the exact source no longer active after the command's preparation: the free release, and
            // this altitude change is refused (never charged).
            if (record.SourceLossLatched || SourceGone(record))
            {
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            if (descent ? altitude < 0f || altitude > Limits.Maximum : !Limits.Contains(altitude)) return OutsideLimits(altitude);
            if (!Verify(record)) return "the unit's flight was released";
            string floorRefusal = (record.Body as IFloorClearance)?.CheckHeight(altitude);
            // A magical descent's write within a few centimetres of the support that the floor's clearance refuses has reached
            // the ground only when the landing there is itself verified (the support under the character, nothing in the way of
            // its placement); a general obstruction, or a missing or unsafe floor at any height, is a refusal like any other
            // (Codex R1-F6).
            if (floorRefusal != null)
                return descent && altitude <= DescentContactMetres && floorRefusal == FloorSafety.Blocked && (record.Body as IFloorClearance)?.CheckLanding() == null
                    ? DescentContact : floorRefusal;
            // Re-checked at the write boundary: a hook in the carrier read may have ended the source without calling Flight
            // (Codex round 16).
            if (SourceGone(record))
            {
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            // Another writer's height written during that lookup (Codex round 17) is left as it is.
            if (record.ForeignWriteSeen.HasValue) return RelinquishDuringWrite(record, "altitude change");
            if (!Apply(record, altitude)) return RelinquishDuringWrite(record, "altitude change");
            Raise(body.Id, "altitude", altitude, null);
            if (record.Releasing.HasValue)
            {
                TryRelease(record, record.Releasing.Value);
                return ReleasedDuring;
            }

            // And at the charge boundary: the caller charges only a null result.
            if (record.SourceLossLatched || SourceGone(record))
            {
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            // A write by another writer, a disable or unload, or a source loss latched by a nested check, during that last
            // lookup (Codex rounds 17 and 18): refused, never charged.
            if (record.SourceLossLatched)
            {
                HandleSourceLost(record);
                return SourceEndedDuring;
            }

            if (record.ForeignWriteSeen.HasValue) return RelinquishDuringWrite(record, "altitude change");
            if (record.Releasing.HasValue)
            {
                TryRelease(record, record.Releasing.Value);
                return ReleasedDuring;
            }

            return null;
        }

        /// <summary>
        /// Returns an owned unit to the ground. True only when this controller restored the unit's carrier and placement
        /// now. False when the unit was not airborne; when a step failed (the record stays and later frames finish it);
        /// or when another writer had taken the carrier (its height and placement are left as they are and ownership is
        /// relinquished) or the entity was gone.
        /// A <paramref name="charge"/> (an ordinary paid descent) stays with the record until its outcome is known: it is
        /// settled exactly once when this controller's restore write completes, now or on a later frame after a write that
        /// threw, and cancelled if another writer takes the height or the entity goes first.
        /// </summary>
        public bool Land(IFlightBody body, DescentCharge charge = null) => Land(body, charge, out string _);

        /// <summary>
        /// As <see cref="Land(IFlightBody, DescentCharge)"/>; <paramref name="freeRelease"/> is the refusal to report when the
        /// landing was turned into a free release (<see cref="SourceEndedDuring"/> or <see cref="ReleasedDuring"/>): the
        /// charge is then cancelled and the caller reports no charge. Null for the ordinary landing.
        /// </summary>
        public bool Land(IFlightBody body, DescentCharge charge, out string freeRelease)
        {
            string lost = null;
            FlightRecord landing = null;
            bool restored = Command(() =>
            {
                landTurnedFree = false;
                landReleasedFree = false;
                if (body == null || !owned.TryGetValue(body.Id, out FlightRecord record) || record.Releasing.HasValue) return false;
                landing = record;
                if (record.SourceLossLatched || SourceGone(record))
                {
                    lost = SourceEndedDuring;
                    charge?.Cancel();
                    HandleSourceLost(record); // the free SourceLost release; this landing is not charged
                    return false;
                }

                // A disable or unload requested during that lookup (Codex round 18): its own free release lands the unit,
                // and this landing is refused before the charge is attached.
                if (record.Releasing.HasValue)
                {
                    lost = ReleasedDuring;
                    charge?.Cancel();
                    TryRelease(record, record.Releasing.Value);
                    return false;
                }

                // The carrier must be readable before the charge is attached and the record marked Landed (Codex rounds 3 and
                // 4): a landing whose height cannot be read is refused, charging nothing, and the flight stays held for the
                // per-frame upkeep to judge. Read inside the command, so a getter hook cannot issue a nested command.
                float? carrierRead = null;
                if (!record.PlacementPending)
                {
                    try { carrierRead = record.Body.NativeHeight; } // the recorded body, which Release restores (Codex round 6)
                    catch (Exception)
                    {
                        lost = UnreadableHeight;
                        charge?.Cancel();
                        return false;
                    }

                    // A hook in that read may have disabled Flight or ended the source: honoured before the charge.
                    if (record.Releasing.HasValue)
                    {
                        lost = ReleasedDuring;
                        charge?.Cancel();
                        TryRelease(record, record.Releasing.Value);
                        return false;
                    }
                }

                // Only a voluntary descent needs a fresh corridor. ReleaseAll,
                // source loss, a delayed write and a foreign takeover keep their
                // existing restoration contract and never buy a new descent.
                if (carrierRead.HasValue && record.HoldsOurValue(carrierRead.Value)
                    && !record.ForeignWriteSeen.HasValue && record.Body is IFloorClearance floor
                    && record.Body.Exists && !record.Body.NativeWriterActive)
                {
                    lost = floor.CheckLanding();
                    if (lost != null)
                    {
                        charge?.Cancel();
                        return false;
                    }
                }

                record.Charge = charge;
                // The restore uses that one read (Codex round 5): no second read can fail after the landing is committed.
                bool done = Release(record, ReleaseReason.Landed, carrierRead) == ReleaseOutcome.Restored;
                if (landTurnedFree) lost = SourceEndedDuring;
                else if (landReleasedFree) lost = ReleasedDuring;
                return done;
            }, false);
            // A release pass queued during the landing may have finished the record after the command's own decision
            // (Codex round 10): finished as a free release (its source ended, or Flight was disabled or unloaded, and the
            // charge cancelled), the landing is reported as that free release, never as an accepted paid landing.
            // It also outranks a transient read error of the landing's own (Codex round 11), and is reported as soon as the
            // conversion is known, even with its placement still pending (Codex round 12).
            if ((lost == null || lost == UnreadableHeight) && landing != null && landing.Releasing.HasValue && landing.Releasing.Value != ReleaseReason.Landed)
                lost = landing.Releasing.Value == ReleaseReason.SourceLost ? SourceEndedDuring : ReleasedDuring;
            freeRelease = lost;
            return restored;
        }

        /// <summary>
        /// The flight's source has ended (Sprint 03). A held flight is released as <see cref="ReleaseReason.SourceLost"/>.
        /// A release already under way (a pending landing) continues as the same release, relabelled SourceLost, and any
        /// landing charge not yet settled is cancelled: a descent the source no longer pays for is free. Either way the
        /// controller's ordinary restore and foreign-writer rules apply. Returns true while the release is pending.
        /// </summary>
        public bool OnSourceLost(string unitId) => OnSourceLost(unitId, null);

        /// <summary>
        /// The flyer failed the Fly check its turn's end needed (Sprint 07): its flight, only the one with this serial, is
        /// released as <see cref="ReleaseReason.FlyCheckFailed"/> through the ordinary release (the restore and
        /// foreign-writer rules apply, and it is never charged). A release already under way continues as it is. Not made
        /// from inside one of Flight's own operations (false: the caller tries again later). Returns true while the
        /// release is pending or already under way, false when there was nothing to release or it completed now.
        /// </summary>
        public bool OnFlyCheckFailed(string unitId, long? flight)
        {
            if (unitId == null || !owned.TryGetValue(unitId, out FlightRecord record)) return false;
            if (flight.HasValue && record.Serial != flight.Value) return false;
            if (record.Releasing.HasValue) return true;
            if (operationDepth > 0) return false;
            Command(() => TryRelease(record, ReleaseReason.FlyCheckFailed) == ReleaseOutcome.Pending, false);
            return owned.TryGetValue(unitId, out FlightRecord still) && ReferenceEquals(still, record);
        }

        /// <summary>The serial of the unit's current flight, or null when it is not owned.</summary>
        public long? FlightSerial(string unitId) => unitId != null && owned.TryGetValue(unitId, out FlightRecord record) ? record.Serial : (long?)null;

        /// <summary>
        /// As <see cref="OnSourceLost(string)"/>, applied only to the flight with this serial (a check that examined one
        /// flight must not release a replacement that took off meanwhile).
        /// </summary>
        public bool OnSourceLost(string unitId, long? flight)
        {
            if (unitId == null || !owned.TryGetValue(unitId, out FlightRecord record) || record.Source == null) return false;
            if (flight.HasValue && record.Serial != flight.Value) return false;
            // Reached from inside one of Flight's own operations (another writer's hook running a source check): latched on
            // the record and consumed before the record completes a command, retries or settles a charge.
            if (operationDepth > 0)
            {
                // Only the first observation counts (a later check in a postfix or a retry must not reclassify it): whether
                // Flight's own ground store had already taken effect then; unknown when the carrier could not be read.
                if (!record.SourceLossLatched)
                {
                    record.Revision.Invalidate();
                    record.SourceLossLatched = true;
                    record.LatchedGroundStore = record.PlacementPending ? true : GroundStoreTookEffect(record);
                }

                return true;
            }

            // Through Command (Codex round 14, low): a release requested by a hook during this release is drained before
            // returning, never left armed; pending is judged after that drain.
            Command(() => HandleSourceLost(record), false);
            return owned.TryGetValue(unitId, out FlightRecord still) && ReferenceEquals(still, record);
        }

        private bool HandleSourceLost(FlightRecord record)
        {
            // A loss latched earlier keeps its first observation: consumed here instead of a new reading.
            bool latched = record.SourceLossLatched;
            bool? observed = record.LatchedGroundStore;
            record.SourceLossLatched = false;
            record.Source = null; // handled once
            if (latched && record.Releasing == ReleaseReason.Landed && !record.PlacementPending)
            {
                if (observed == false)
                {
                    record.Charge?.Cancel();
                    MarkReleasing(record, ReleaseReason.SourceLost);
                    return TryRelease(record, ReleaseReason.SourceLost) == ReleaseOutcome.Pending;
                }

                // Taken effect or unknown: decided from the carrier, and a confirmed store goes to placement without a write.
                record.LostSourceUndecided = true;
                return TryRelease(record, ReleaseReason.Landed) == ReleaseOutcome.Pending;
            }

            if (!record.Releasing.HasValue) return TryRelease(record, ReleaseReason.SourceLost) == ReleaseOutcome.Pending;
            // A pending paid landing is decided inside Release, after its existence and native-writer checks and before any
            // restore or charge: paid if Flight's own ground store already took effect, free (SourceLost) if not, pending
            // while that cannot be read. A landing with only placement left stays the paid Landed release.
            if (record.Releasing.Value == ReleaseReason.Landed && !record.PlacementPending)
            {
                record.LostSourceUndecided = true;
                return TryRelease(record, ReleaseReason.Landed) == ReleaseOutcome.Pending;
            }

            return true;
        }

        /// <summary>
        /// An outstanding uncertain restore whose own ground store reached the carrier (a later restore settles it once): only
        /// Flight's confirmed ownership counts. A ground value another writer stored (any observed foreign write) is not
        /// Flight's, and the release then yields to it as usual.
        /// </summary>
        private static bool? GroundStoreTookEffect(FlightRecord record)
        {
            if (!record.UnknownWrite.HasValue || record.UnknownWrite.Value != record.Baseline || record.ForeignWriteSeen.HasValue) return false;
            float height;
            try { height = record.Body.NativeHeight; }
            catch (Exception) { return null; } // unreadable: undecided, not free
            // Attribution rechecked after the read: a getter hook that wrote the ground value itself is another writer's.
            if (record.ForeignWriteSeen.HasValue) return false;
            return height == record.Baseline;
        }

        /// <summary>Per-frame upkeep: finishes pending releases, drops vanished units and yields to foreign writers.</summary>
        public void Tick() => Command(() =>
        {
            TickRecords();
            return true;
        }, false);

        private void TickRecords()
        {
            if (owned.Count == 0) return;
            foreach (FlightRecord record in Snapshot())
            {
                if (record.SourceLossLatched && !record.Releasing.HasValue)
                {
                    HandleSourceLost(record); // consumed before anything else touches this flight
                    continue;
                }

                if (record.Releasing.HasValue)
                {
                    TryRelease(record, record.Releasing.Value);
                    continue;
                }

                try
                {
                    Verify(record);
                }
                catch (Exception exception)
                {
                    // Other units carry on. A release that began here stays pending with its reason set; otherwise the
                    // unit's state could not be read, so ownership can no longer be confirmed and it is released as a
                    // fault on the following frames (each attempt still yields to a foreign writer).
                    if (record.Releasing.HasValue)
                    {
                        RaiseSafely(record.Body.Id, "release-pending", record.Altitude, record.Releasing.Value + "; release step failed: " + exception.Message);
                    }
                    else if (!record.Faulted)
                    {
                        record.Faulted = true;
                        RaiseSafely(record.Body.Id, "fault", record.Altitude, "upkeep failed: " + exception.Message);
                    }
                }
            }
        }

        /// <summary>
        /// Releases every owned unit (disable, unload, area change, fault). Each record is handled independently; returns
        /// how many could not be completed now (their records stay, and later ticks retry them).
        /// </summary>
        public int ReleaseAll(ReleaseReason reason)
        {
            if (operationDepth > 0) return QueueReleaseAll(reason);
            Command(() => ReleaseRecords(reason), 0);
            // Counted after the command's drain (Codex round 14, low): a queued pass may have finished records this pass left
            // pending. Every record left is a release still pending.
            return owned.Count;
        }

        private int ReleaseRecords(ReleaseReason reason)
        {
            int unresolved = 0;
            foreach (FlightRecord record in Snapshot())
            {
                // A pending paid landing interrupted by this release (a direct disable or unload included; Codex round 13) is
                // decided by the same ground-store check: paid if Flight's ground store had taken effect, otherwise free.
                if (record.Releasing == ReleaseReason.Landed && reason != ReleaseReason.Landed && !record.InterruptedBy.HasValue) record.InterruptedBy = reason;
                if (TryRelease(record, record.Releasing ?? reason) == ReleaseOutcome.Pending) unresolved++;
            }

            return unresolved;
        }

        /// <summary>
        /// A release pass requested from inside another Flight operation (another writer's hook disabling Flight): every held
        /// flight is marked for release with this reason; the outer operation and later ticks complete them. Returns how many
        /// are pending.
        /// </summary>
        private int QueueReleaseAll(ReleaseReason reason)
        {
            foreach (FlightRecord record in Snapshot())
            {
                if (!record.Releasing.HasValue) MarkReleasing(record, reason);
                else if (record.Releasing.Value == ReleaseReason.Landed && !record.InterruptedBy.HasValue) record.InterruptedBy = reason;
            }
            if (!queuedRelease.HasValue) queuedRelease = reason;
            // At least one pending: the operation under way may be creating a flight (an unload asked now must wait for it).
            return Math.Max(1, owned.Count);
        }

        /// <summary>
        /// One record's release, isolated from the others: a fault (for example a carrier read that throws) leaves the
        /// record pending with its release reason set, so later ticks finish it.
        /// </summary>
        private ReleaseOutcome TryRelease(FlightRecord record, ReleaseReason reason)
        {
            bool first = !record.Releasing.HasValue;
            try
            {
                return Release(record, reason);
            }
            catch (Exception exception)
            {
                if (!record.Releasing.HasValue) MarkReleasing(record, reason);
                if (first) RaiseSafely(record.Body.Id, "release-pending", record.Altitude, reason + "; release step failed: " + exception.Message);
                return ReleaseOutcome.Pending;
            }
        }

        private bool Verify(FlightRecord record)
        {
            if (!record.Body.Exists)
            {
                Forget(record);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.BodyInvalid + "; entity gone, nothing written");
                return false;
            }

            if (record.Body.NativeWriterActive)
            {
                // A native writer acts on the unit: it owns the carrier whatever value it holds (possibly exactly ours), so
                // nothing is written or placed, even on a view loss or a fault.
                Forget(record);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.ForeignWriter + " active: a native writer is acting on the unit's height, left unchanged");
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
                Forget(record);
                Raise(record.Body.Id, "released", record.Altitude, ReleaseReason.ForeignWriter + " wrote " + record.ForeignDetail(native));
                return false;
            }

            return true;
        }

        /// <summary>
        /// Restores the carrier and placement. <see cref="ReleaseOutcome.Pending"/> leaves the record for later frames;
        /// every other outcome finishes and removes it, and only <see cref="ReleaseOutcome.Restored"/> means this
        /// controller put the unit back on the ground.
        /// </summary>
        /// <param name="carrierRead">The carrier value the caller has just read inside the same command (a landing), used
        /// instead of reading it again; null reads it here.</param>
        private ReleaseOutcome Release(FlightRecord record, ReleaseReason reason, float? carrierRead = null)
        {
            ReleaseOutcome outcome = ReleaseOnce(record, reason, carrierRead);
            if (outcome != ReleaseOutcome.Pending && !record.RestoredByFlight.HasValue) record.RestoredByFlight = outcome == ReleaseOutcome.Restored;
            return outcome;
        }

        private ReleaseOutcome ReleaseOnce(FlightRecord record, ReleaseReason reason, float? carrierRead)
        {
            bool first = !record.Releasing.HasValue;
            MarkReleasing(record, reason);
            IFlightBody body = record.Body;
            if (!body.Exists)
            {
                Forget(record);
                Raise(body.Id, "released", record.Altitude, reason + "; entity gone, nothing written");
                return ReleaseOutcome.Dropped;
            }

            if (body.NativeWriterActive)
            {
                // A native writer acting on the unit has taken over, whatever value the carrier holds: neither the carrier
                // nor the placement is touched (as for a foreign value).
                Forget(record);
                Raise(body.Id, "released", record.Altitude, reason + "; a native writer is acting on the unit's height, left unchanged");
                return ReleaseOutcome.Yielded;
            }

            if (record.SourceLossLatched)
            {
                // A source loss latched during an operation is consumed before this retry can restore or charge, classified
                // by its first observation: free when Flight's ground store had not yet taken effect, paid when it had,
                // decided from the carrier only when that was unknown.
                record.SourceLossLatched = false;
                record.Source = null;
                if (reason == ReleaseReason.Landed && !record.PlacementPending)
                {
                    if (record.LatchedGroundStore == false)
                    {
                        record.Charge?.Cancel();
                        reason = ReleaseReason.SourceLost;
                        MarkReleasing(record, reason);
                        landTurnedFree = true;
                    }
                    else
                    {
                        // Unknown at the observation, or known taken effect: the carrier decides now (confirmed: placement
                        // and settlement with no further write).
                        record.LostSourceUndecided = true;
                    }
                }
            }

            if (record.LostSourceUndecided && reason == ReleaseReason.Landed && !record.PlacementPending)
            {
                // The source ended during this paid landing: decided only now, after the checks above.
                bool? achieved = GroundStoreTookEffect(record);
                if (!achieved.HasValue) return ReleaseOutcome.Pending; // unreadable: nothing written, nothing charged
                record.LostSourceUndecided = false;
                if (achieved == false)
                {
                    record.Charge?.Cancel(); // a descent the source no longer pays for is free
                    reason = ReleaseReason.SourceLost;
                    MarkReleasing(record, reason);
                    landTurnedFree = true;
                }
                else
                {
                    // Flight's own ground store is confirmed: the descent is achieved; placement follows with no further write
                    // and the charge settles once, now.
                    record.Altitude = record.Baseline;
                    record.UnknownWrite = null;
                    record.ObservedBeforeRestore = null;
                    record.PlacementPending = true;
                    SettleCharge(record);
                }
            }

            if (!record.PlacementPending)
            {
                float native = carrierRead ?? body.NativeHeight;
                if (!record.HoldsOurValue(native))
                {
                    Forget(record);
                    Raise(body.Id, "released", record.Altitude, reason + "; carrier held by another writer (" + record.ForeignDetail(native) + "), left unchanged");
                    return ReleaseOutcome.Yielded;
                }

                // A paid landing whose source is found gone at the write boundary (a hook in the carrier read may have ended
                // it without calling Flight; Codex round 16) is the free SourceLost release: its charge is cancelled.
                // A retry after a restore write that threw: if that write had stored ground (the carrier holds exactly Flight's
                // ground value), the descent was achieved, whatever is found next (Codex rounds 17 and 20).
                bool storedEarlier = reason == ReleaseReason.Landed && record.UnknownWrite.HasValue && record.UnknownWrite.Value == record.Baseline
                    && native == record.Baseline;
                bool achievedEarlier = false;
                if (reason == ReleaseReason.Landed && !record.SourceLossLatched && SourceGone(record))
                {
                    record.Source = null;
                    // Found gone now: an achieved descent stays paid; otherwise the landing is free.
                    if (storedEarlier)
                    {
                        achievedEarlier = true;
                    }
                    else
                    {
                        record.Charge?.Cancel();
                        reason = ReleaseReason.SourceLost;
                        MarkReleasing(record, reason);
                        landTurnedFree = true;
                    }
                }

                // A disable or unload requested during that lookup (Codex round 19): unless Flight's ground store had already
                // taken effect, the landing becomes that free release (its charge cancelled) and is reported as refused.
                ReleaseReason? interrupt = record.InterruptedBy ?? queuedRelease;
                if (reason == ReleaseReason.Landed && interrupt.HasValue && storedEarlier) achievedEarlier = true;
                if (reason == ReleaseReason.Landed && interrupt.HasValue && !achievedEarlier)
                {
                    record.Charge?.Cancel();
                    reason = interrupt.Value;
                    MarkReleasing(record, reason);
                    landReleasedFree = true;
                }

                if (interrupt.HasValue) record.InterruptedBy = null; // decided: paid (stored earlier) or this free release

                // A write by another writer observed during that lookup (Codex round 17): its height is left as it is.
                if (record.ForeignWriteSeen.HasValue)
                {
                    Forget(record);
                    Raise(body.Id, "released", record.Altitude, reason + "; another writer wrote before Flight's restore (" + record.ForeignDetail(native) + "), left unchanged");
                    return ReleaseOutcome.Yielded;
                }

                // A retry that finds Flight's earlier, unconfirmed ground write in effect (the carrier holds exactly that
                // ground value and no other writer was seen) does not write again (Codex round 7: a read that fails after
                // every write would otherwise loop): the release, paid or free, proceeds to placement.
                if (record.UnknownWrite.HasValue && record.UnknownWrite.Value == record.Baseline && native == record.Baseline) achievedEarlier = true;

                if (achievedEarlier)
                {
                    // An earlier restore write stored ground and then threw: the descent was achieved before the loss was
                    // found; placement follows with no further write, and the charge settles once, now.
                    record.Altitude = record.Baseline;
                    record.UnknownWrite = null;
                    record.ObservedBeforeRestore = null;
                    record.PlacementPending = true;
                    SettleCharge(record);
                }
                else
                {
                    // The carrier verifiably holds a value of ours now: if the restore write throws, the carrier holds either
                    // this value or the baseline, and both stay recognised as ours.
                    record.ObservedBeforeRestore = native;
                    record.UnknownWrite = record.Baseline;
                    try
                    {
                        WriteOwn(body, record.Baseline);
                    }
                    catch (Exception exception)
                    {
                        if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; carrier restore failed: " + exception.Message);
                        return ReleaseOutcome.Pending;
                    }

                    // The write returned, but it took effect only if no other writer called the setter during it (otherwise the
                    // store gate may have withheld Flight's store, as for a nested copy-back) and the carrier now holds the
                    // ground value. Anything else is another writer's height: left as it is, nothing placed, nothing charged.
                    float stored;
                    try { stored = body.NativeHeight; }
                    catch (Exception exception)
                    {
                        // The write's outcome cannot be confirmed (Codex round 6): pending, as for a write that threw; the
                        // retry decides it from the carrier (UnknownWrite holds the ground value written).
                        if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; carrier read after the restore failed: " + exception.Message);
                        return ReleaseOutcome.Pending;
                    }

                    if (record.ForeignWriteSeen.HasValue || stored != record.Baseline)
                    {
                        Forget(record);
                        Raise(body.Id, "released", record.Altitude, reason + "; another writer wrote during Flight's restore (" + record.ForeignDetail(stored) + "), nothing placed");
                        return ReleaseOutcome.Yielded;
                    }

                    record.Altitude = record.Baseline;
                    record.UnknownWrite = null;
                    record.ObservedBeforeRestore = null;
                    record.PlacementPending = true;
                    if (record.SourceLossLatched)
                    {
                        // The source was lost during this very restore write: the landing stays paid only if Flight's ground store
                        // had already taken effect when the loss was seen; otherwise it is the free SourceLost release.
                        record.SourceLossLatched = false;
                        record.Source = null;
                        // Unknown at the observation: the verified readback above (Flight's own ground store, no foreign write)
                        // resolves it as taken effect.
                        if (reason == ReleaseReason.Landed && record.LatchedGroundStore == false)
                        {
                            record.Charge?.Cancel();
                            reason = ReleaseReason.SourceLost;
                            MarkReleasing(record, reason);
                            landTurnedFree = true;
                        }
                    }

                    SettleCharge(record); // the descent is achieved: Flight's own ground write took effect
                }
            }

            float current;
            bool canPlace;
            try
            {
                // A replacement can be ineligible precisely because a foreign
                // writer set a nonzero height. Ownership is independent of
                // having a view on which we can finish our own restoration.
                current = body.NativeHeight;
                canPlace = current == record.Altitude && !record.ForeignWriteSeen.HasValue && body.CanPlace;
            }
            catch (Exception exception)
            {
                // Unreadable before placement (Codex round 7): pending, with the restore (and any settled charge) kept.
                if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; placement state unreadable: " + exception.Message);
                return ReleaseOutcome.Pending;
            }

            if (current != record.Altitude || record.ForeignWriteSeen.HasValue)
            {
                // Another writer took the carrier while placement was pending (a different value, or an observed write of
                // any value, the baseline included): its value and placement are its own.
                Forget(record);
                Raise(body.Id, "released", record.Altitude, reason + "; carrier taken by another writer (" + record.ForeignDetail(current) + ") before placement, left unchanged");
                return ReleaseOutcome.Yielded;
            }

            if (!canPlace)
            {
                if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; carrier restored, placement waits for the unit to return to the scene");
                return ReleaseOutcome.Pending;
            }

            try
            {
                body.Place();
            }
            catch (Exception exception)
            {
                if (first) Raise(body.Id, "release-pending", record.Altitude, reason + "; placement failed: " + exception.Message);
                return ReleaseOutcome.Pending;
            }

            Forget(record);
            // Recorded before the notification (Codex round 10), which cannot fail the completed restore (Codex round 11): a
            // subscriber that throws neither hides it nor turns it into a fault that releases the other flights.
            record.RestoredByFlight = true;
            RaiseSafely(body.Id, "released", record.Altitude, reason.ToString());
            return ReleaseOutcome.Restored;
        }

        /// <summary>
        /// Writes the marked carrier for an altitude and places the unit. False, with nothing placed, when another
        /// writer's setter call was observed on this unit during the write (the caller relinquishes the unit).
        /// </summary>
        private bool Apply(FlightRecord record, float altitude)
        {
            record.Revision.Invalidate();
            float carrier = CarrierValue(altitude);
            record.UnknownWrite = carrier;
            try
            {
                WriteOwn(record.Body, carrier);
            }
            catch
            {
                record.Faulted = true; // the carrier may hold the old or the new value
                throw;
            }

            record.Altitude = carrier; // the write completed: only this exact value is ours from now on
            record.Requested = altitude;
            record.UnknownWrite = null;
            if (record.ForeignWriteSeen.HasValue) return false; // another writer's call during the write: never place over it
            try
            {
                record.Body.Place();
            }
            catch
            {
                record.Faulted = true;
                throw;
            }

            return true;
        }

        /// <summary>Removes a finished record; a landing charge still pending (the descent did not happen) is cancelled.</summary>
        private void Forget(FlightRecord record)
        {
            record.Revision.Invalidate();
            owned.Remove(record.Body.Id);
            record.Charge?.Cancel();
        }

        /// <summary>Settles the record's landing charge once; a failure to spend is reported, never retried.</summary>
        private void SettleCharge(FlightRecord record)
        {
            DescentCharge charge = record.Charge;
            if (charge == null) return;
            try
            {
                charge.Settle();
            }
            catch (Exception exception)
            {
                RaiseSafely(record.Body.Id, "charge-failed", record.Altitude, "the landing's movement could not be spent: " + exception.Message);
                return;
            }

            if (charge.State == DescentChargeState.Forfeited)
                RaiseSafely(record.Body.Id, "charge-forfeited", record.Altitude, "the descent completed after the turn that ordered it ended; no turn was charged");
        }

        private string OutsideLimits(float altitude) =>
            "altitude " + altitude.ToString("0.###") + " m is outside " + Limits.Minimum.ToString("0.###") + "-" + Limits.Maximum.ToString("0.###") + " m";

        private List<FlightRecord> Snapshot() => new List<FlightRecord>(owned.Values);

        private void Raise(string unitId, string kind, float altitude, string detail) => Changed?.Invoke(new FlightEvent(unitId, kind, altitude, detail));

        /// <summary>Reports a fault already being handled; a failing subscriber must not abort the other records.</summary>
        private void RaiseSafely(string unitId, string kind, float altitude, string detail)
        {
            try
            {
                Raise(unitId, kind, altitude, detail);
            }
            catch (Exception)
            {
                // The fault is still reflected in the record's state, which later frames act on.
            }
        }

        /// <summary>How one release attempt ended.</summary>
        private enum ReleaseOutcome
        {
            /// <summary>Not finished: the record stays and later frames retry it.</summary>
            Pending,

            /// <summary>This controller restored the carrier and placement; the record is removed.</summary>
            Restored,

            /// <summary>Another writer holds the carrier; its value and placement were left alone and ownership relinquished.</summary>
            Yielded,

            /// <summary>The entity is gone; nothing was written and the record is removed.</summary>
            Dropped,
        }
    }
}
