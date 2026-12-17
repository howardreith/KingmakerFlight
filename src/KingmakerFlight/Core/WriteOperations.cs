using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace KingmakerFlight.Core
{
    // A save worker cannot log or show UI. It posts its refusal while its
    // write still holds off unload, and the main thread takes it once.
    public sealed class PendingNotice
    {
        private string text;
        public void Post(string message) => Interlocked.Exchange(ref text, message);
        public string Take() => Interlocked.Exchange(ref text, null);
    }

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
        // exception in the zip writer cannot reuse this payload. The write
        // stays in progress, holding off unload, until the callback has
        // finished, whether it published or threw (Codex R2-F1).
        public bool Consume(TSaver saver, Action<TJob> write)
        {
            TJob job;
            lock (jobs)
            {
                if (!Find(saver, out job)) return false;
                jobs.Remove(saver);
            }

            try { write(job); }
            finally
            {
                lock (jobs)
                    if (ReferenceEquals(Serializing, job)) serializing = null;
            }
            return true;
        }
    }
}
