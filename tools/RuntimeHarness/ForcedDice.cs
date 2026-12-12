using System.Collections.Generic;
using System.Reflection;
using Harmony12;
using Kingmaker.RuleSystem.Rules;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Test instrumentation, in the harness only (the product never fixes a die): while armed, the game's own d20
    /// (RuleRollD20.Roll) returns the queued values, then <see cref="Always"/> if set; otherwise it rolls as usual. Every
    /// forced value is counted and recorded, so a scenario can tell which of its checks were fixed.
    /// </summary>
    internal static class ForcedDice
    {
        private static readonly Queue<int> queue = new Queue<int>();
        private static MethodInfo patched;

        /// <summary>A value every roll returns once the queue is empty (null: the game's own roll).</summary>
        public static int? Always;

        public static int Forced { get; private set; }

        public static int Natural { get; private set; }

        public static readonly List<int> Record = new List<int>();

        public static bool Install(HarmonyInstance harmony)
        {
            if (patched != null) return true;
            patched = typeof(RuleRollD20).GetMethod("Roll", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (patched == null) return false;
            harmony.Patch(patched, new HarmonyMethod(typeof(ForcedDice).GetMethod(nameof(Prefix), BindingFlags.Static | BindingFlags.NonPublic)), null);
            return true;
        }

        public static void Uninstall(HarmonyInstance harmony)
        {
            if (patched != null) harmony.Unpatch(patched, HarmonyPatchType.Prefix, harmony.Id);
            patched = null;
            Clear();
        }

        public static void Queue(params int[] values)
        {
            foreach (int value in values) queue.Enqueue(value);
        }

        public static void Clear()
        {
            queue.Clear();
            Always = null;
        }

        public static int Pending => queue.Count;

        private static bool Prefix(ref int __result)
        {
            int? value = queue.Count > 0 ? queue.Dequeue() : Always;
            if (!value.HasValue)
            {
                Natural++;
                return true;
            }

            __result = value.Value;
            Forced++;
            Record.Add(value.Value);
            return false;
        }
    }
}
