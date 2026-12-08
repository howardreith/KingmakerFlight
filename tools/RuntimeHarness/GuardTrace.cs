using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Records who raises and lowers the turn-based controller's WaitingForUI guard (a runtime observation for the
    /// gamepad scenario: in the game's gamepad mode combat began with the guard held twice and never released, run
    /// 20261208T045609Z). Each change of that one guard is recorded with the calling methods (declaring type and name),
    /// nothing else. Small operators may be inlined by the JIT, so an empty trace proves nothing.
    /// </summary>
    internal static class GuardTrace
    {
        public static readonly JArray Events = new JArray();
        private static bool installed;

        public static string Install(HarmonyInstance harmony)
        {
            if (installed) return null;
            try
            {
                Type guard = typeof(CountingGuard);
                Patch(harmony, guard.GetMethod("op_Increment", BindingFlags.Public | BindingFlags.Static), nameof(Increment));
                Patch(harmony, guard.GetMethod("op_Decrement", BindingFlags.Public | BindingFlags.Static), nameof(Decrement));
                Patch(harmony, guard.GetMethod("SetValue", BindingFlags.Public | BindingFlags.Instance), nameof(SetValue));
                Patch(harmony, guard.GetProperty("Value").GetSetMethod(), nameof(SetValue));
                Patch(harmony, guard.GetMethod("Reset", BindingFlags.Public | BindingFlags.Instance), nameof(Reset));
                installed = true;
                return null;
            }
            catch (Exception exception)
            {
                return exception.GetType().Name + ": " + exception.Message;
            }
        }

        private static void Patch(HarmonyInstance harmony, MethodInfo target, string prefix)
        {
            if (target == null) return;
            harmony.Patch(target, new HarmonyMethod(typeof(GuardTrace).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic)), null);
        }

        private static bool IsTurnBasedWait(CountingGuard guard)
        {
            try { return guard != null && ReferenceEquals(guard, Game.Instance?.TurnBasedCombatController?.WaitingForUI); }
            catch (Exception) { return false; }
        }

        private static void Record(string kind, CountingGuard guard, object value)
        {
            if (Events.Count >= 64) return;
            var frames = new StackTrace(2, false).GetFrames() ?? new StackFrame[0];
            Events.Add(new JObject
            {
                ["t"] = Math.Round(UnityEngine.Time.unscaledTime, 2),
                ["kind"] = kind,
                ["countBefore"] = guard.GuardCount,
                ["value"] = value == null ? null : JToken.FromObject(value),
                ["callers"] = new JArray(frames.Take(8).Select(f => f.GetMethod()).Where(m => m != null).Select(m => m.DeclaringType?.FullName + "." + m.Name)),
            });
        }

        private static void Increment(CountingGuard guard)
        {
            if (IsTurnBasedWait(guard)) Record("increment", guard, null);
        }

        private static void Decrement(CountingGuard guard)
        {
            if (IsTurnBasedWait(guard)) Record("decrement", guard, null);
        }

        private static void SetValue(CountingGuard __instance, bool value)
        {
            if (IsTurnBasedWait(__instance)) Record("set", __instance, value);
        }

        private static void Reset(CountingGuard __instance)
        {
            if (IsTurnBasedWait(__instance)) Record("reset", __instance, null);
        }
    }
}
