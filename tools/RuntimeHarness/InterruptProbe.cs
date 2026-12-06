using System;
using System.Collections.Generic;
using System.Reflection;
using Harmony12;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Diagnostics only: while installed, records who interrupts or force-finishes one watched command (the call stack of
    /// UnitCommand.Interrupt and UnitCommand.ForceFinish on that instance). Removed right after the observation.
    /// </summary>
    internal static class InterruptProbe
    {
        private static UnitCommand watched;
        private static readonly List<JObject> calls = new List<JObject>();
        private static readonly MethodInfo interrupt = typeof(UnitCommand).GetMethod("Interrupt", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(bool) }, null);
        private static readonly MethodInfo forceFinish = typeof(UnitCommand).GetMethod("ForceFinish", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void Watch(HarmonyInstance harmony, UnitCommand command)
        {
            watched = command;
            calls.Clear();
            if (interrupt != null) harmony.Patch(interrupt, new HarmonyMethod(typeof(InterruptProbe).GetMethod(nameof(BeforeInterrupt), BindingFlags.Static | BindingFlags.NonPublic)), null);
            if (forceFinish != null) harmony.Patch(forceFinish, new HarmonyMethod(typeof(InterruptProbe).GetMethod(nameof(BeforeForceFinish), BindingFlags.Static | BindingFlags.NonPublic)), null);
        }

        public static JArray Stop(HarmonyInstance harmony)
        {
            if (interrupt != null) harmony.Unpatch(interrupt, HarmonyPatchType.Prefix, harmony.Id);
            if (forceFinish != null) harmony.Unpatch(forceFinish, HarmonyPatchType.Prefix, harmony.Id);
            watched = null;
            return new JArray(calls);
        }

        private static void BeforeInterrupt(UnitCommand __instance) => Record(__instance, "Interrupt");

        private static void BeforeForceFinish(UnitCommand __instance, UnitCommand.ResultType result) => Record(__instance, "ForceFinish(" + result + ")");

        private static void Record(UnitCommand command, string kind)
        {
            try
            {
                if (watched == null || !ReferenceEquals(command, watched) || calls.Count >= 8) return;
                calls.Add(new JObject { ["kind"] = kind, ["frame"] = UnityEngine.Time.frameCount, ["stack"] = Environment.StackTrace });
            }
            catch (Exception)
            {
            }
        }
    }
}
