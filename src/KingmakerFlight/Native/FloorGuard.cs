using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>Prevent unsupported placement before the movement agent
    /// writes its transform. Never edit the carrier or replace the agent.</summary>
    internal static class FloorGuard
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly FieldInfo index = typeof(UnitMovementAgent).GetField("m_NextPointIndex", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo forceMode = typeof(UnitMovementAgent).GetField("m_IsInForceMode", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo tick = typeof(UnitMovementAgent).GetMethod("TickMovement", new[] { typeof(float) });
        private static readonly MethodInfo move = typeof(UnitMovementAgentBase).GetMethod("Move", new[] { typeof(Vector3) });
        private static readonly MethodInfo check = typeof(UnitMovementAgentBase).GetMethod("MoveChecked", new[] { typeof(Vector3) });
        private static readonly MethodInfo place = typeof(UnitEntityView).GetMethod("ForcePlaceAboveGround", Type.EmptyTypes);
        private static readonly MethodInfo[] methods = { tick, move, check, place };
        private static HarmonyInstance harmony;

        internal static bool Ready => lifecycle.Ready;
        internal static string Status => lifecycle.Status;

        internal static void Install(string id)
        {
            if (!lifecycle.CanInstall) return;
            if (index == null || methods.Any(m => m == null))
            {
                lifecycle.Unavailable("missing movement or placement entry");
                return;
            }

            try
            {
                HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(FloorGuard).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static));
                harmony = harmony ?? HarmonyInstance.Create(id);
                harmony.Patch(tick, Hook(nameof(BeforeTick)), Hook(nameof(AfterTick)));
                harmony.Patch(move, Hook(nameof(BeforeShift)), Hook(nameof(AfterShift)));
                harmony.Patch(check, Hook(nameof(BeforeShift)), Hook(nameof(AfterShift)));
                harmony.Patch(place, Hook(nameof(CanPlace)), null, Hook(nameof(Standing)));
                bool ready = methods.All(m => Owns(m, true));
                lifecycle.Installed(ready, ready ? "floor guard ready" : "floor patch missing");
            }
            catch (Exception e)
            {
                lifecycle.InstallFailed("floor guard unavailable: " + e.Message);
            }
        }

        private static bool Owns(MethodInfo method, bool all)
        {
            Patches info = harmony?.GetPatchInfo(method);
            if (info == null) return false;
            bool first = info.Prefixes.Any(p => p.owner == harmony.Id);
            bool second = (method == place ? info.Transpilers : info.Postfixes).Any(p => p.owner == harmony.Id);
            return all ? first && second : first || second;
        }

        internal static bool Remove() => lifecycle.TryRemove(() =>
        {
            foreach (MethodInfo method in methods)
            {
                harmony.Unpatch(method, HarmonyPatchType.Prefix, harmony.Id);
                harmony.Unpatch(method, method == place ? HarmonyPatchType.Transpiler : HarmonyPatchType.Postfix, harmony.Id);
            }
        }, () => methods.Any(m => Owns(m, false)));

        internal static UnitFlightBody Body(UnitEntityData unit)
        {
            if (unit == null || FlightApi.Controller == null || FlightApi.Controller.OwnedCount == 0) return null;
            FlightRecord record = FlightApi.Controller.Find(unit.UniqueId);
            if (record == null || record.ForeignWriteSeen.HasValue || !(record.Body is UnitFlightBody body)
                || !ReferenceEquals(body.Unit, unit) || body.NativeWriterActive || unit.FlyHeight != record.Altitude) return null;
            return body;
        }

        private static UnitFlightBody Owner(UnitEntityView view)
        {
            UnitFlightBody body = view == null ? null : Body(view.EntityData);
            return body != null && ReferenceEquals(body.Unit.View, view) ? body : null;
        }

        // Start only the standing placement calculation at the low reference.
        // It is a local value, not a transform write. The game's ray, height
        // addition and simultaneous entity/view placement still run once.
        private static IEnumerable<CodeInstruction> Standing(IEnumerable<CodeInstruction> instructions)
        {
            var getter = typeof(Transform).GetProperty("position").GetGetMethod();
            bool injected = false;
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (injected || !getter.Equals(instruction.operand)) continue;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, typeof(FloorGuard).GetMethod(nameof(Anchor), BindingFlags.NonPublic | BindingFlags.Static));
                injected = true;
            }
            if (!injected) throw new InvalidOperationException("Standing origin not found");
        }

        private static bool CanPlace(UnitEntityView __instance)
        {
            UnitFlightBody body = Owner(__instance);
            if (body == null) return true;
            return body.ResolveSupport();
        }

        private static Vector3 Anchor(Vector3 position, UnitEntityView view)
        {
            UnitFlightBody body = Owner(view);
            // ForcePlaceAboveGround casts from +1 m. Keep its origin
            // identical to the verified +0.55 m support query.
            if (body?.Support != null) position.y = body.Support.Value - 0.45f;
            return position;
        }

        // TickMovement debits time before it attempts a shift. Recheck the
        // remaining path before that tick, including native untargeted moves.
        // The agent whose movement tick is under way and where it stood when the tick began (TickMovement is synchronous).
        private static UnitMovementAgent tickAgent;
        private static Vector3 tickStart;

        private static bool BeforeTick(UnitMovementAgent __instance)
        {
            UnitFlightBody body = Owner(__instance.Unit);
            if (body == null) return true;
            string refusal = __instance.IsReallyMoving ? Recheck(body, __instance) : null;
            if (refusal != null)
            {
                // One of the game's own moves (no order of Flight's) is adapted to a low passage instead of stopped: held
                // while the flyer descends or lands for it (Pro review R2/R3).
                refusal = FlightAim.NativePassage(body, __instance.Path?.vectorPath, Math.Max(0, (int)index.GetValue(__instance)), refusal);
                if (refusal == null) return false;
            }
            if (refusal == null)
            {
                if (FlightAim.ReviewingWalk(body.Unit) && ReferenceEquals(__instance, body.Unit.View?.AgentASP)
                    && forceMode?.GetValue(__instance) is bool forced && !forced)
                {
                    FlightAim.NoteHandoffTick(body.Unit, "held", __instance.transform.position);
                    return false;
                }
                FlightAim.NoteHandoffTick(body.Unit, "tick-begin", __instance.transform.position);
                FlightAim.WalkTick(body.Unit, true, __instance.transform.position);
                tickStart = __instance.transform.position;
                tickAgent = __instance;
                return true;
            }
            body.StopReason = refusal;
            return false;
        }

        internal static string Recheck(UnitFlightBody body, UnitMovementAgent agent)
        {
            var path = agent?.Path?.vectorPath;
            if (path == null || path.Count == 0) return null;
            int first = Math.Max(0, (int)index.GetValue(agent));
            return FlightAim.CheckRemaining(body, path, first);
        }

        private static void AfterTick(UnitMovementAgent __instance)
        {
            UnitFlightBody body = Owner(__instance.Unit);
            if (body == null) return;
            FlightAim.WalkTick(body.Unit, false, __instance.transform.position);
            FlightAim.NoteHandoffTick(body.Unit, "tick-end", __instance.transform.position);
            // The stopping step of a walk a height change interrupted, measured in this tick with its own delta (Codex R1-F4).
            if (ReferenceEquals(tickAgent, __instance))
                FlightAim.StoppingTick(body.Unit, tickStart, __instance.transform.position, Kingmaker.Game.Instance?.TimeController?.DeltaTime ?? 0f);
            tickAgent = null;
            if (body.StopReason == null) return;
            string why = body.StopReason;
            body.StopReason = null;
            // Stop only outside the tick. A shift can be followed by more
            // native reads of the current path before TickMovement returns.
            __instance.Stop();
            FlightAim.FloorStop(body.Unit, why);
        }

        private static bool BeforeShift(UnitMovementAgentBase __instance, Vector3 shift)
        {
            UnitFlightBody body = Owner(__instance.Unit);
            if (body == null) return true;
            if (body.StopReason != null) return false;
            try { body.StopReason = FloorProbe.Shift(body, shift); }
            catch (Exception) { body.StopReason = FloorSafety.Missing; }
            return body.StopReason == null;
        }

        private static void AfterShift(UnitMovementAgentBase __instance)
        {
            UnitFlightBody body = Owner(__instance.Unit);
            if (body == null || body.StopReason != null || !body.Support.HasValue) return;
            if (FloorProbe.Low(__instance.transform.position, body.Support.Value, out RaycastHit low))
                body.Support = low.point.y;
        }
    }
}
