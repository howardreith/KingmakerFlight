using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Ground hazards skip flying units (Sprint 02, charter M1). The engine decides area-effect membership in
    /// AreaEffectEntityData.ShouldUnitBeInside with a cylinder 100 m tall (effectively 2D), so a unit raised by Flight is
    /// "inside" every floor effect below it. A Harmony postfix makes that answer false for a unit Flight holds airborne,
    /// but only for the named ground-hazard area blueprints in <see cref="GroundHazards"/>. The unit then never enters, or
    /// exits on the engine's next membership update, so the effect's enter, round and buff components skip it. Grounded
    /// units, other area effects and units Flight does not hold are unaffected. Removal is confirmed like the other hooks.
    /// </summary>
    internal static class GroundHazardGuard
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo postfix = typeof(GroundHazardGuard).GetMethod(nameof(Postfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo membership;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Membership answers turned from inside to outside for an airborne unit.</summary>
        public static int Exclusions { get; private set; }

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            membership = typeof(AreaEffectEntityData).GetMethod("ShouldUnitBeInside", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(UnitEntityData) }, null);
            if (membership == null || membership.ReturnType != typeof(bool))
            {
                lifecycle.Unavailable("not installed: AreaEffectEntityData.ShouldUnitBeInside(UnitEntityData) not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(membership, null, new HarmonyMethod(postfix), null);
                bool listed = OwnPostfixPresent();
                lifecycle.Installed(listed, "postfix installed on AreaEffectEntityData.ShouldUnitBeInside" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() =>
            lifecycle.TryRemove(() => harmony.Unpatch(membership, HarmonyPatchType.Postfix, harmony.Id), OwnPostfixPresent);

        private static bool OwnPostfixPresent()
        {
            if (harmony == null || membership == null) return false;
            Patches info = harmony.GetPatchInfo(membership);
            return info != null && info.Postfixes.Any(patch => patch.owner == harmony.Id);
        }

        // Never lets a failure escape: on any error the engine's own answer stands.
        private static void Postfix(AreaEffectEntityData __instance, UnitEntityData unit, ref bool __result)
        {
            try
            {
                if (!__result || unit == null) return;
                string guid = __instance?.Blueprint?.AssetGuid;
                if (!GroundHazards.IsGroundHazard(guid) || !FlightApi.IsHeldAirborne(unit)) return;
                __result = false;
                Exclusions++;
            }
            catch (Exception)
            {
            }
        }
    }
}
