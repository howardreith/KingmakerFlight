using System;
using System.Runtime.CompilerServices;

namespace KingmakerFlight.Core
{
    // Native overwrites, even within one slot, have distinct savers.
    // A weak key cannot keep a canceled operation alive. Only the job bound
    // to the calling operation may consume or drop its pending payload.
    public sealed class WriteOperations<TSaver, TJob>
        where TSaver : class
        where TJob : class
    {
        private readonly ConditionalWeakTable<TSaver, TJob> jobs = new ConditionalWeakTable<TSaver, TJob>();
        private WeakReference<TJob> serializing;

        public TJob Serializing
        {
            get
            {
                lock (jobs) return serializing != null && serializing.TryGetTarget(out var job) ? job : null;
            }
        }

        public void Prepare(TSaver saver, TJob job)
        {
            if (job == null) throw new ArgumentNullException(nameof(job));
            lock (jobs) jobs.Add(saver, job);
        }

        public bool Find(TSaver saver, out TJob job)
        {
            lock (jobs) return jobs.TryGetValue(saver, out job);
        }

        public void Start(TSaver saver, TJob job)
        {
            lock (jobs)
            {
                if (!Find(saver, out var own) || !ReferenceEquals(job, own))
                    throw new InvalidOperationException("Stale save operation.");
                serializing = new WeakReference<TJob>(job);
            }
        }

        // Every header, even one with nobody flying, holds the copy and seal
        // checks until its seal or the end of its worker (Pro S12 F5).
        public bool Header(TSaver saver, out TJob job)
        {
            lock (jobs)
            {
                if (!Find(saver, out job)) return false;
                serializing = new WeakReference<TJob>(job);
                return true;
            }
        }

        // Full unload removes those hooks. Not while a flight is owned or a
        // headed write has yet to pass them.
        public bool MayRemoveHooks(int ownedFlights) => ownedFlights == 0 && Serializing == null;

        public void Cancel(TSaver saver)
        {
            lock (jobs)
            {
                if (!Find(saver, out var job)) return;
                if (ReferenceEquals(Serializing, job)) serializing = null;
                jobs.Remove(saver);
            }
        }

        // Take before invoking user code. Even a nested or late callback or an
        // exception in the zip writer cannot reuse this payload.
        public bool Consume(TSaver saver, Action<TJob> write)
        {
            TJob job;
            lock (jobs)
            {
                if (!Find(saver, out job)) return false;
                Cancel(saver);
            }

            write(job);
            return true;
        }
    }
}
