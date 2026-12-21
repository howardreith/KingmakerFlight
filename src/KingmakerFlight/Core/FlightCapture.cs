using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace KingmakerFlight.Core
{
    // A counter belongs to a single record, never to a reusable unit id.
    // Only this signal crosses to the worker. Neither the body nor the
    // controller's mutable dictionary is consulted during serialization.
    internal sealed class FlightRevision
    {
        private long revision;
        internal long Read() => Interlocked.Read(ref revision);
        internal void Invalidate() => Interlocked.Increment(ref revision);
    }

    // One save operation's custody from the header capture to the seal. A
    // takeoff on any controller, even the first or one that lands again
    // before the copy, irreversibly invalidates every operation begun before
    // it. The roster at the seal can match the header and still hide one.
    public sealed class SaveCustody
    {
        private static readonly FlightRevision acquisitions = new FlightRevision();
        private readonly long acquired = acquisitions.Read();
        private readonly List<FlightCapture> flyers = new List<FlightCapture>();

        // Before the new record exists or its carrier is written.
        internal static void Acquiring() => acquisitions.Invalidate();

        public int Count => flyers.Count;
        public void Add(FlightCapture capture) => flyers.Add(capture ?? throw new ArgumentNullException(nameof(capture)));

        public void RequireCurrent()
        {
            if (acquisitions.Read() != acquired) throw new InvalidDataException("A flight began during save.");
            foreach (var flyer in flyers) flyer.RequireCurrent();
        }

        // The precommit decision for the whole group, after every native
        // buffer is frozen. Null when nobody was flying: the archive stays native.
        public byte[] Seal(IList<FlightSnapshot> rows, string header, string player, string party, AltitudeLimits limits)
        {
            RequireCurrent();
            if (flyers.Count == 0 && rows.Count == 0) return null;
            if (rows.Count != flyers.Count || player == null || party == null)
                throw new InvalidDataException("Missing grounded party records.");
            var payload = FlightSnapshot.Encode(rows, header, player, party);
            FlightSnapshot.Decode(payload, header, player, party, limits);
            RequireCurrent();
            return payload;
        }
    }

    public sealed class FlightCapture
    {
        private readonly FlightRevision owner;
        private readonly long revision;
        private readonly float x, airborneY, z, carrier;

        // Disabling commands is not the end of custody. Conversely an
        // inactive mod with no units has no say in the game's saves.
        public static bool MaySave(FlightController controller, bool active) =>
            controller == null || controller.OwnedCount == 0 ||
            (active && !controller.Busy && controller.PendingReleaseCount == 0);

        public FlightCapture(FlightRecord record, float x, float airborneY, float z, float carrier)
        {
            owner = record.Revision;
            revision = owner.Read();
            this.x = x;
            this.airborneY = airborneY;
            this.z = z;
            this.carrier = carrier;
            if (record.Releasing.HasValue || record.PlacementPending || record.Faulted || record.SourceLossLatched ||
                record.UnknownWrite.HasValue || record.ForeignWriteSeen.HasValue || record.Charge != null ||
                record.Baseline != 0 || !record.HoldsOurValue(carrier))
                throw new InvalidOperationException("Flight ownership is unresolved.");
            Validate(x, airborneY, z, carrier);
        }

        public void RequireCurrent()
        {
            if (owner.Read() != revision) throw new InvalidDataException("Flight changed during save.");
        }

        // Validate the current position of every entity, even a second copy
        // outside the party graph. PreviousPosition may be historical.
        public void Validate(float currentX, float currentY, float currentZ, float currentCarrier)
        {
            RequireCurrent();
            double dx = (double)currentX - x, dz = (double)currentZ - z;
            const float limit = .05f;
            if (currentCarrier != carrier || !(dx * dx + dz * dz <= (double)limit * limit) ||
                !(Math.Abs((double)currentY - airborneY) <= limit))
                throw new InvalidDataException("Serialized flight differs from its captured position or carrier.");
        }
    }
}
