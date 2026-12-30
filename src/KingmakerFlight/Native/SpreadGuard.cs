using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 26 (H3): one scoped geometry decision for Glitterdust, shared by its preview and its delivery. The engine includes a
    /// flyer 3.5 m straight above the point (its range test halves vertical distance), though it is outside the 10 ft spread
    /// (s26-0, both stacks). Two postfixes remove, and only remove, a unit Flight holds airborne whose occupied space lies outside
    /// the spread (SpreadShape): on AbilityTargetsAround.Select (the units the cast affects, around the anchor unit's eye or the
    /// point, as the engine selects) and on AbilityData.WouldCurrentlyTarget (the highlight the player sees while aiming, at the
    /// aimed position). Only the Glitterdust ability is touched; grounded units, units Flight does not hold, other spells, line of
    /// sight, conditions, saves and resources stay the engine's. Removal is confirmed like the other hooks.
    /// </summary>
    internal static class SpreadGuard
    {
        /// <summary>The base game's Wizard 2 Glitterdust (s15 RESEARCH, the s26-0 inventory).</summary>
        internal const string GlitterdustGuid = "ce7dad2b25acf85429b6c9550787b2d9";

        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo selectPostfix = typeof(SpreadGuard).GetMethod(nameof(SelectPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo previewPostfix = typeof(SpreadGuard).GetMethod(nameof(PreviewPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo select, preview;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Airborne units removed from a Glitterdust cast, and from its aiming highlight.</summary>
        public static int Exclusions { get; private set; }
        public static int PreviewExclusions { get; private set; }

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            select = typeof(AbilityTargetsAround).GetMethod("Select", BindingFlags.Instance | BindingFlags.Public, null,
                new[] { typeof(AbilityExecutionContext), typeof(TargetWrapper) }, null);
            preview = typeof(AbilityData).GetMethod("WouldCurrentlyTarget", BindingFlags.Instance | BindingFlags.Public, null,
                new[] { typeof(Vector3), typeof(UnitEntityData) }, null);
            if (select == null || preview == null || preview.ReturnType != typeof(bool))
            {
                lifecycle.Unavailable("not installed: AbilityTargetsAround.Select or AbilityData.WouldCurrentlyTarget not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(select, null, new HarmonyMethod(selectPostfix), null);
                harmony.Patch(preview, null, new HarmonyMethod(previewPostfix), null);
                bool listed = OwnPostfixesPresent();
                lifecycle.Installed(listed, "postfixes installed on AbilityTargetsAround.Select and AbilityData.WouldCurrentlyTarget" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() => lifecycle.TryRemove(() =>
        {
            harmony.Unpatch(select, HarmonyPatchType.Postfix, harmony.Id);
            harmony.Unpatch(preview, HarmonyPatchType.Postfix, harmony.Id);
        }, OwnPostfixesPresent);

        private static bool OwnPostfixesPresent()
        {
            if (harmony == null || select == null || preview == null) return false;
            Patches a = harmony.GetPatchInfo(select), b = harmony.GetPatchInfo(preview);
            return a != null && b != null && a.Postfixes.Any(p => p.owner == harmony.Id) && b.Postfixes.Any(p => p.owner == harmony.Id);
        }

        /// <summary>The shared decision: false only for a unit Flight holds airborne whose occupied space is outside the spread.</summary>
        internal static bool Keeps(UnitEntityData unit, Vector3 centre)
        {
            if (unit == null || !FlightApi.IsHeldAirborne(unit)) return true;
            Vector3 feet = unit.Position;
            float body = unit.View != null ? unit.View.Corpulence : 0.5f;
            return SpreadShape.Inside(feet.x - centre.x, feet.z - centre.z, centre.y, feet.y, unit.EyePosition.y, body, SpreadShape.GlitterdustMetres);
        }

        private static bool IsGlitterdust(Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint) => blueprint != null && blueprint.AssetGuid == GlitterdustGuid;

        // Never lets a failure escape: on any error the engine's own answer stands.
        private static void SelectPostfix(AbilityExecutionContext context, TargetWrapper anchor, ref IEnumerable<TargetWrapper> __result)
        {
            try
            {
                if (__result == null || anchor == null || !IsGlitterdust(context?.AbilityBlueprint)) return;
                Vector3 centre = anchor.IsUnit ? anchor.Unit.EyePosition : anchor.Point;
                List<TargetWrapper> all = __result.ToList();
                List<TargetWrapper> kept = all.Where(t => t?.Unit == null || Keeps(t.Unit, centre)).ToList();
                Exclusions += all.Count - kept.Count;
                __result = kept;
            }
            catch (Exception)
            {
            }
        }

        private static void PreviewPostfix(AbilityData __instance, Vector3 targetPos, UnitEntityData unit, ref bool __result)
        {
            try
            {
                if (!__result || !IsGlitterdust(__instance?.Blueprint) || Keeps(unit, targetPos)) return;
                __result = false;
                PreviewExclusions++;
            }
            catch (Exception)
            {
            }
        }
    }
}
