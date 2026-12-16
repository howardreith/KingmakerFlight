using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    // Research-only observation of the exact hit returned to each native
    // placement call. Repeating a ray after the unit moves can select a
    // different surface. Preserve every argument, return value and out hit.
    internal static class PlacementProbe
    {
        public static UnitEntityView Watch;
        public static JArray Trace;
        public static string Phase;
        private static string writer;
        private static int replaced;

        public static void Install(HarmonyInstance patches)
        {
            var view = typeof(UnitEntityView);
            var agent = typeof(UnitMovementAgentBase);
            var vector = typeof(Vector3);
            HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(PlacementProbe).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static));
            var place = view.GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround), Type.EmptyTypes);
            var move = agent.GetMethod("Move", new[] { vector, vector, typeof(float) });
            var step = agent.GetMethod("Move", new[] { vector });
            var check = agent.GetMethod("MoveChecked", new[] { vector });
            replaced = 0;
            patches.Patch(place, Hook(nameof(Standing)), Hook(nameof(End)), Hook(nameof(Observe)));
            if (replaced < 1) throw new InvalidOperationException("No placement ray found");
            replaced = 0;
            patches.Patch(move, null, null, Hook(nameof(Observe)));
            if (replaced != 2) throw new InvalidOperationException("Unexpected move probes");
            patches.Patch(step, Hook(nameof(Moving)), Hook(nameof(End)));
            patches.Patch(check, Hook(nameof(Moving)), Hook(nameof(End)));
        }

        private static void Standing(UnitEntityView __instance) =>
            writer = ReferenceEquals(__instance, Watch) ? "place" : null;

        private static void Moving(UnitMovementAgentBase __instance) =>
            writer = Watch != null && ReferenceEquals(__instance.Unit, Watch) ? "move" : null;

        private static void End() => writer = null;

        private static IEnumerable<CodeInstruction> Observe(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                var method = instruction.operand as MethodInfo;
                if (method != null && method.DeclaringType == typeof(Physics)
                    && (method.Name == "Raycast" || method.Name == "SphereCast"))
                {
                    Type[] types = method.GetParameters().Select(p => p.ParameterType).ToArray();
                    var hook = typeof(PlacementProbe).GetMethod(method.Name, types);
                    if (hook == null || method.ReturnType != hook.ReturnType)
                        throw new InvalidOperationException("Unknown cast signature");
                    instruction.operand = hook;
                    replaced++;
                }
                yield return instruction;
            }
        }

        public static bool Raycast(Vector3 start, Vector3 direction, out RaycastHit hit, float range, int mask)
        {
            bool found = Physics.Raycast(start, direction, out hit, range, mask);
            if (writer != null) Record("ray", start, found, hit, mask);
            return found;
        }

        public static bool SphereCast(Vector3 start, float radius, Vector3 direction, out RaycastHit hit, float range, int mask)
        {
            bool found = Physics.SphereCast(start, radius, direction, out hit, range, mask);
            if (writer != null) Record("sphere", start, found, hit, mask);
            return found;
        }

        private static void Record(string kind, Vector3 start, bool found, RaycastHit hit, int mask)
        {
            if (Trace == null) return;
            Trace.Add(new JObject
            {
                ["frame"] = Time.frameCount, ["phase"] = Phase, ["writer"] = writer, ["cast"] = kind,
                ["origin"] = NativeProbe.V(start), ["mask"] = mask, ["hit"] = found,
                ["surface"] = found ? hit.collider?.name : null, ["instance"] = found ? hit.collider?.GetInstanceID() : null,
                ["y"] = found ? (float?)hit.point.y : null, ["distance"] = found ? (float?)hit.distance : null,
            });
        }
    }
}
