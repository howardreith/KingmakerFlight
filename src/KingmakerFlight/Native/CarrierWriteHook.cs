using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Attribution of every write to the native carrier (R3-F3): a Harmony prefix on the setter of
    /// <see cref="UnitEntityData.FlyHeight"/> reports each call to the controller, which treats any write it did not make
    /// on a unit it owns as another writer's, whatever the value (a copy-back of the carrier's own value, or exactly the
    /// marked value Flight wrote). The setter is a trivial auto-property setter (8 bytes of IL) that the Mono JIT would
    /// inline into its callers, where a detour of the setter is never reached, so inlining is disabled on it first, at
    /// load, before gameplay compiles its callers: Mono reads that flag from the method's implementation flags. The
    /// runtime layout is confirmed (the method's attribute and implementation flags read where reflection reports them)
    /// before the flag is written, and the write is confirmed through reflection afterwards. Flight accepts takeoff only
    /// while the hook is <see cref="Ready"/>. Removal is part of unload success (<see cref="CarrierHookLifecycle"/>): the
    /// unload is refused, and flight stays unavailable, until Flight's own patches are confirmed absent from the setter.
    /// <para>
    /// The setter's body is also transpiled: immediately before its store it asks the controller's store gate
    /// (FlightController.AllowCarrierStore), which withholds only Flight's own store when another writer's call on the
    /// unit, made from a callback running ahead of the store, already stored different bits during Flight's write. The
    /// body runs after every prefix, whatever their order, so another writer's value stored there is never overwritten by
    /// Flight's outer store. Callbacks running after the store (postfixes) write after Flight and are left as they are.
    /// </para>
    /// </summary>
    internal static class CarrierWriteHook
    {
        // MonoMethod begins with two 16-bit fields: flags (MethodAttributes), then iflags (MethodImplAttributes).
        private const int MonoFlagsOffset = 0;
        private const int MonoImplFlagsOffset = 2;

        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo prefix = typeof(CarrierWriteHook).GetMethod(nameof(Prefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo transpiler = typeof(CarrierWriteHook).GetMethod(nameof(Transpiler), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo storeGate = typeof(CarrierWriteHook).GetMethod(nameof(StoreAllowed), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo setter;

        /// <summary>Installed with inlining verifiably disabled: every compiled call reaches the prefix.</summary>
        public static bool Ready => lifecycle.Ready;

        /// <summary>The installation or removal outcome, for logs and evidence.</summary>
        public static string Status => lifecycle.Status;

        /// <summary>Every setter call the prefix saw, on any unit, by any writer, Flight's own included.</summary>
        public static int CallsObserved { get; private set; }

        /// <summary>Stores the transpiled gate saw (each setter invocation that reached its store), Flight's own included.</summary>
        public static int StoresGated { get; private set; }

        // Set by the transpiler when it placed the gate ahead of exactly one store of the backing field.
        private static bool gateInserted;

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return; // installed, or a prefix of Flight's may still be on the setter
            setter = typeof(UnitEntityData).GetProperty(nameof(UnitEntityData.FlyHeight), BindingFlags.Instance | BindingFlags.Public)?.GetSetMethod(true);
            if (setter == null)
            {
                lifecycle.Unavailable("not installed: UnitEntityData.FlyHeight has no setter (nothing patched)");
                return;
            }

            try
            {
                string inlining = DisableInlining(setter, out bool inliningDisabled);
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                gateInserted = false;
                harmony.Patch(setter, new HarmonyMethod(prefix), null, new HarmonyMethod(transpiler));
                bool prefixListed = OwnPatchListed(info => info.Prefixes);
                bool gateListed = OwnPatchListed(info => info.Transpilers);
                string gate = gateInserted && gateListed ? "store gate inserted before the setter's store"
                    : "store gate not confirmed (inserted " + gateInserted + ", listed " + gateListed + ")";
                lifecycle.Installed(inliningDisabled && prefixListed && gateInserted && gateListed,
                    "prefix installed on UnitEntityData.set_FlyHeight" + (prefixListed ? "" : " (not listed)") + "; " + gate + "; " + inlining);
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        /// <summary>
        /// Removes Flight's prefix and confirms it is absent (the inlining flag stays: it only costs a call). False while
        /// removal is not confirmed: the loader's unload is refused and can be retried; new flight is unavailable from
        /// the first attempt on.
        /// </summary>
        internal static bool Remove() =>
            lifecycle.TryRemove(() => harmony.Unpatch(setter, HarmonyPatchType.All, harmony.Id), OwnPatchPresent);

        /// <summary>Whether a prefix or transpiler owned by Flight's Harmony id is on the setter, as Harmony lists them.</summary>
        private static bool OwnPatchPresent() => OwnPatchListed(info => info.Prefixes) || OwnPatchListed(info => info.Transpilers);

        private static bool OwnPatchListed(Func<Patches, IEnumerable<Patch>> kind)
        {
            if (harmony == null || setter == null) return false;
            Patches info = harmony.GetPatchInfo(setter);
            return info != null && kind(info).Any(patch => patch.owner == harmony.Id);
        }

        /// <summary>
        /// Places the store gate ahead of the setter's single store of its backing field: <c>if (!StoreAllowed(this,
        /// value)) return;</c>. Anything but exactly one such store leaves the body unchanged and the hook not ready.
        /// </summary>
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            List<CodeInstruction> code = instructions.ToList();
            List<int> stores = Enumerable.Range(0, code.Count)
                .Where(i => code[i].opcode == OpCodes.Stfld && code[i].operand is FieldInfo field && field.DeclaringType == typeof(UnitEntityData) && field.FieldType == typeof(float))
                .ToList();
            // The auto-property setter: ldarg.0, ldarg.1, stfld <FlyHeight>k__BackingField, ret.
            if (stores.Count != 1 || stores[0] < 2 || code[stores[0] - 2].opcode != OpCodes.Ldarg_0 || code[stores[0] - 1].opcode != OpCodes.Ldarg_1) return code;
            int start = stores[0] - 2;
            Label store = generator.DefineLabel();
            var gate = new List<CodeInstruction>
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call, storeGate),
                new CodeInstruction(OpCodes.Brtrue, store),
                new CodeInstruction(OpCodes.Ret),
            };
            gate[0].labels.AddRange(code[start].labels); // any branch to the store now reaches the gate first
            code[start].labels.Clear();
            code[start].labels.Add(store);
            code.InsertRange(start, gate);
            gateInserted = true;
            return code;
        }

        // Fails open: an error never stops the game's store.
        private static bool StoreAllowed(UnitEntityData unit, float value)
        {
            try
            {
                StoresGated++;
                return FlightApi.AllowCarrierStore(unit, value);
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static string DisableInlining(MethodBase method, out bool disabled)
        {
            disabled = false;
            if (Type.GetType("Mono.Runtime") == null) return "not the Mono runtime: inlining left as is (unsupported)";
            if ((method.MethodImplementationFlags & MethodImplAttributes.NoInlining) != 0)
            {
                disabled = true;
                return "inlining already disabled";
            }

            IntPtr handle = method.MethodHandle.Value;
            ushort flags = (ushort)Marshal.ReadInt16(handle, MonoFlagsOffset);
            ushort implFlags = (ushort)Marshal.ReadInt16(handle, MonoImplFlagsOffset);
            if (flags != (ushort)method.Attributes || implFlags != (ushort)method.MethodImplementationFlags)
                return "runtime method layout not recognised (flags 0x" + flags.ToString("X4") + "/0x" + implFlags.ToString("X4") + "): inlining left as is";

            Marshal.WriteInt16(handle, MonoImplFlagsOffset, (short)(implFlags | (ushort)MethodImplAttributes.NoInlining));
            disabled = (method.MethodImplementationFlags & MethodImplAttributes.NoInlining) != 0;
            return disabled ? "inlining disabled (verified through reflection)" : "inlining flag written but not confirmed";
        }

        // Never lets a failure escape into the game's setter; the write itself always proceeds.
        private static void Prefix(UnitEntityData __instance, float value)
        {
            try
            {
                CallsObserved++;
                FlightPersistence.Observe(__instance, value);
                FlightApi.ObserveCarrierWrite(__instance, value);
            }
            catch (Exception)
            {
                // The controller's own upkeep still compares the carrier with the marked value it wrote.
            }
        }
    }
}
