using System;
using System.Linq;
using System.Reflection;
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
    /// unload is refused, and flight stays unavailable, until Flight's own prefix is confirmed absent from the setter.
    /// </summary>
    internal static class CarrierWriteHook
    {
        // MonoMethod begins with two 16-bit fields: flags (MethodAttributes), then iflags (MethodImplAttributes).
        private const int MonoFlagsOffset = 0;
        private const int MonoImplFlagsOffset = 2;

        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo prefix = typeof(CarrierWriteHook).GetMethod(nameof(Prefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo setter;

        /// <summary>Installed with inlining verifiably disabled: every compiled call reaches the prefix.</summary>
        public static bool Ready => lifecycle.Ready;

        /// <summary>The installation or removal outcome, for logs and evidence.</summary>
        public static string Status => lifecycle.Status;

        /// <summary>Every setter call the prefix saw, on any unit, by any writer, Flight's own included.</summary>
        public static int CallsObserved { get; private set; }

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
                harmony.Patch(setter, new HarmonyMethod(prefix), null, null);
                lifecycle.Installed(inliningDisabled, "prefix installed on UnitEntityData.set_FlyHeight; " + inlining);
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
            lifecycle.TryRemove(() => harmony.Unpatch(setter, HarmonyPatchType.Prefix, harmony.Id), OwnPrefixPresent);

        /// <summary>Whether a prefix owned by Flight's Harmony id is on the setter, as Harmony's patch record lists it.</summary>
        private static bool OwnPrefixPresent()
        {
            if (harmony == null || setter == null) return false;
            Patches info = harmony.GetPatchInfo(setter);
            return info != null && info.Prefixes.Any(patch => patch.owner == harmony.Id);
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
                FlightApi.ObserveCarrierWrite(__instance, value);
            }
            catch (Exception)
            {
                // The controller's own upkeep still compares the carrier with the marked value it wrote.
            }
        }
    }
}
