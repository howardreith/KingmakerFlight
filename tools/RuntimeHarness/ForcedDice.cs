using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Harmony12;
using Kingmaker.RuleSystem.Rules;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Test instrumentation, in the harness only (the product never fixes a die): while armed, a d20 rule's result
    /// (RuleRollD20, as the Rulebook triggers it) is set to the queued values, then <see cref="Always"/> if set; otherwise
    /// it is left as rolled. It is a postfix on RuleRollDice.OnTrigger, after whatever rolled the die (the game, or a mod
    /// such as Call of the Wild that rolls d20s itself: run 20261212T012147Z showed a prefix on RuleRollD20.Roll never
    /// reached there). Every forced value is counted and recorded, so a scenario can tell which of its checks were fixed.
    /// </summary>
    internal static class ForcedDice
    {
        private static readonly Queue<int> queue = new Queue<int>();
        private static MethodInfo patched;

        /// <summary>A value every roll returns once the queue is empty (null: the game's own roll).</summary>
        public static int? Always;

        /// <summary>When set, only the d20s it accepts are fixed (the queue and <see cref="Always"/>); the others are the game's.</summary>
        public static Func<RuleRollD20, bool> Only;

        /// <summary>
        /// Flight's own checks (Sprint 18): a d20 rolled from the product's pilot (its order, climb, round and wing-hit checks),
        /// so an enemy's or the party's attack rolls in a live fight neither use up a queued value nor get a fixed one.
        /// </summary>
        public static bool FlightChecksOnly(RuleRollD20 roll)
        {
            foreach (StackFrame frame in new StackTrace(false).GetFrames() ?? new StackFrame[0])
            {
                if (frame.GetMethod()?.DeclaringType?.FullName == "KingmakerFlight.Native.FlightPilot") return true;
            }

            return false;
        }

        public static int Forced { get; private set; }

        public static int Natural { get; private set; }

        public static readonly List<int> Record = new List<int>();

        public static bool Install(HarmonyInstance harmony)
        {
            if (patched != null) return true;
            patched = typeof(RuleRollDice).GetMethod("OnTrigger", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (patched == null || resultField == null || overrideField == null) return false;
            harmony.Patch(patched, null, new HarmonyMethod(typeof(ForcedDice).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)));
            return true;
        }

        public static void Uninstall(HarmonyInstance harmony)
        {
            if (patched != null) harmony.Unpatch(patched, HarmonyPatchType.Postfix, harmony.Id);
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
            Only = null;
        }

        public static int Pending => queue.Count;

        /// <summary>Drops values queued for a roll that was not made (the case ended without it).</summary>
        public static int DropQueued()
        {
            int dropped = queue.Count;
            queue.Clear();
            return dropped;
        }

        private static readonly FieldInfo resultField = typeof(RuleRollDice).GetField("m_Result", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo overrideField = typeof(RuleRollDice).GetField("m_ResultOverride", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Postfix(RuleRollDice __instance)
        {
            if (!(__instance is RuleRollD20)) return;
            if (Only != null && !Only((RuleRollD20)__instance))
            {
                Natural++;
                return;
            }

            int? value = queue.Count > 0 ? queue.Dequeue() : Always;
            if (!value.HasValue)
            {
                Natural++;
                return;
            }

            resultField.SetValue(__instance, value.Value);
            overrideField.SetValue(__instance, (int?)value.Value);
            Forced++;
            Record.Add(value.Value);
        }
    }
}
