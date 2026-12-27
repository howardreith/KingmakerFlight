using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 17 (S17-5), lab only: Flight's own per-frame cost by system while a sample is open. Closed (the default),
    /// nothing is timed, read or allocated. Wall time comes from the high-resolution timer; allocation is the growth of the
    /// managed heap across the system (a collection inside it reads as none, so the figure is a lower bound).
    /// </summary>
    internal static class FrameCost
    {
        internal struct Mark
        {
            internal long Ticks;
            internal long Heap;
        }

        private sealed class Entry
        {
            internal long Calls, Ticks, MaxTicks, Bytes;
        }

        private static readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private static int lastFrame = -1;

        internal static bool Sampling { get; private set; }

        /// <summary>Frames in which any system was timed since the sample opened.</summary>
        internal static int Frames { get; private set; }

        internal static void Start()
        {
            entries.Clear();
            Frames = 0;
            lastFrame = -1;
            Sampling = true;
        }

        internal static void Stop() => Sampling = false;

        internal static Mark Begin() =>
            Sampling ? new Mark { Ticks = Stopwatch.GetTimestamp(), Heap = GC.GetTotalMemory(false) } : default(Mark);

        internal static void End(string system, Mark mark)
        {
            if (!Sampling || mark.Ticks == 0) return;
            long ticks = Stopwatch.GetTimestamp() - mark.Ticks;
            long heap = GC.GetTotalMemory(false) - mark.Heap;
            if (!entries.TryGetValue(system, out Entry entry)) entries[system] = entry = new Entry();
            entry.Calls++;
            entry.Ticks += ticks;
            if (ticks > entry.MaxTicks) entry.MaxTicks = ticks;
            if (heap > 0) entry.Bytes += heap;
            int frame = UnityEngine.Time.frameCount;
            if (frame != lastFrame)
            {
                lastFrame = frame;
                Frames++;
            }
        }

        /// <summary>One line per system: "name|calls|total ms|max ms|bytes".</summary>
        internal static string[] Report()
        {
            double perMs = Stopwatch.Frequency / 1000.0;
            return entries.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => e.Key + "|" + e.Value.Calls + "|"
                + (e.Value.Ticks / perMs).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "|"
                + (e.Value.MaxTicks / perMs).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "|" + e.Value.Bytes).ToArray();
        }
    }
}
