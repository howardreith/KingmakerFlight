using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Harmony12;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Identifies which code path placed the traced unit at each scenario stage: every call of the engine's two position
    /// writers that apply the carrier (<c>UnitEntityView.ForcePlaceAboveGround</c> and <c>UnitMovementAgentBase.Move</c>)
    /// for that unit's view is counted against the current stage and attributed to its first caller outside the
    /// engine method itself (for example <c>KingmakerFlight.Native.UnitFlightBody.Place</c> or
    /// <c>Kingmaker.Controllers.Units.UnitMoveController.Tick</c>). Carrier changes are sampled per frame by the scenario.
    /// </summary>
    internal static class WriterTrace
    {
        private static readonly Dictionary<string, Dictionary<string, int>> stages = new Dictionary<string, Dictionary<string, int>>();
        private static UnitEntityView traced;
        private static string stage = "setup";

        public static void Install(HarmonyInstance harmony)
        {
            MethodInfo place = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround), BindingFlags.Instance | BindingFlags.Public);
            MethodInfo move = typeof(UnitMovementAgentBase).GetMethod(nameof(UnitMovementAgentBase.Move), BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Vector3) }, null);
            harmony.Patch(place, null, new HarmonyMethod(typeof(WriterTrace).GetMethod(nameof(AfterPlace), BindingFlags.Static | BindingFlags.NonPublic)));
            harmony.Patch(move, null, new HarmonyMethod(typeof(WriterTrace).GetMethod(nameof(AfterMove), BindingFlags.Static | BindingFlags.NonPublic)));
        }

        public static void Trace(UnitEntityView view) => traced = view;

        public static void Stage(string name) => stage = name;

        /// <summary>A copy of one stage's writer counts (empty when nothing was traced in that stage).</summary>
        public static Dictionary<string, int> Counts(string name) =>
            stages.TryGetValue(name, out Dictionary<string, int> writers) ? new Dictionary<string, int>(writers) : new Dictionary<string, int>();

        public static JObject Snapshot()
        {
            var result = new JObject();
            foreach (KeyValuePair<string, Dictionary<string, int>> entry in stages)
            {
                var writers = new JObject();
                foreach (KeyValuePair<string, int> writer in entry.Value) writers[writer.Key] = writer.Value;
                result[entry.Key] = writers;
            }

            return result;
        }

        private static void AfterPlace(UnitEntityView __instance)
        {
            if (traced != null && ReferenceEquals(__instance, traced)) Count("ForcePlaceAboveGround <- " + Caller());
        }

        private static void AfterMove(UnitMovementAgentBase __instance)
        {
            if (traced != null && __instance != null && ReferenceEquals(__instance.Unit, traced)) Count("UnitMovementAgentBase.Move <- " + Caller());
        }

        private static void Count(string writer)
        {
            if (!stages.TryGetValue(stage, out Dictionary<string, int> writers)) stages[stage] = writers = new Dictionary<string, int>();
            writers.TryGetValue(writer, out int count);
            writers[writer] = count + 1;
        }

        // Skips this trace, Harmony's patch wrapper and the patched engine method itself.
        private static string Caller()
        {
            StackFrame[] frames = new StackTrace(2, false).GetFrames() ?? new StackFrame[0];
            foreach (StackFrame frame in frames)
            {
                MethodBase method = frame.GetMethod();
                if (method == null || method.DeclaringType == null) continue;
                string type = method.DeclaringType.FullName ?? method.DeclaringType.Name;
                if (type.StartsWith("Harmony", System.StringComparison.Ordinal) || type.StartsWith("MonoMod", System.StringComparison.Ordinal)
                    || type.StartsWith("KingmakerFlight.RuntimeHarness.WriterTrace", System.StringComparison.Ordinal)) continue;
                if (method.Name == "ForcePlaceAboveGround" || (method.Name == "Move" && type.EndsWith("UnitMovementAgentBase", System.StringComparison.Ordinal))) continue;
                // Harmony's generated replacement of the patched engine method (for example "…ForcePlaceAboveGround_Patch1").
                if (method.Name.StartsWith("DMD<", System.StringComparison.Ordinal) || method.Name.Contains("_Patch")) continue;
                return type + "." + method.Name;
            }

            return "?";
        }
    }
}
