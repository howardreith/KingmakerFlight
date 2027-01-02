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
    /// sight, conditions, saves and resources stay the engine's. Under a centre in mid-air (a point on a flyer) every recipient is
    /// judged by its space. Removal is confirmed like the other hooks: both owned postfixes absent; a partial installation is undone.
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
                bool listed = BothPresent();
                lifecycle.Installed(listed, "postfixes installed on AbilityTargetsAround.Select and AbilityData.WouldCurrentlyTarget" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                // Codex S26 R1-F4: a partial installation is undone (each target on its own); the postfixes act only when Ready.
                string rollback = "";
                try { UnpatchEach(); }
                catch (Exception cleanup) { rollback = "; rollback failed: " + cleanup.GetType().Name + ": " + cleanup.Message; }
                // Codex S26 R2 (R1-F4): recorded whatever the rollback did: removal stays uncertain and is retried on unload.
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message + rollback);
            }
        }

        // Codex S26 R1-F4: removal is confirmed only when neither owned postfix remains (each target unpatched on its own);
        // readiness needs both present.
        internal static bool Remove() => lifecycle.TryRemove(UnpatchEach, AnyPresent);

        private static void UnpatchEach()
        {
            if (harmony == null) return;
            Exception failure = null;
            foreach (MethodInfo target in new[] { select, preview })
            {
                if (target == null) continue;
                try { harmony.Unpatch(target, HarmonyPatchType.Postfix, harmony.Id); }
                catch (Exception exception) { failure = failure ?? exception; }
            }
            if (failure != null) throw failure;
        }

        private static bool Owned(MethodInfo target)
        {
            if (harmony == null || target == null) return false;
            Patches info = harmony.GetPatchInfo(target);
            return info != null && info.Postfixes.Any(p => p.owner == harmony.Id);
        }

        private static bool BothPresent() => Owned(select) && Owned(preview);

        private static bool AnyPresent() => Owned(select) || Owned(preview);

        /// <summary>The shared decision: false only for a unit Flight holds airborne whose occupied space is outside the spread.</summary>
        internal static bool Keeps(UnitEntityData unit, Vector3 centre)
        {
            if (unit == null || !FlightApi.Active) return true;
            // Codex S26 R1-F2, R2-F1: while Flight is active, a body Flight holds airborne, or any body under a centre in mid-air
            // (more than 0.25 m above the floor below it) while Flight holds a flyer, is judged by the space it occupies; any other
            // recipient of a centre on the floor, and every recipient while Flight is disabled, stays the engine's.
            if (!FlightApi.IsHeldAirborne(unit) && !(FlightApi.OwnedCount > 0 && Elevated(centre))) return true;
            Vector3 feet = unit.Position;
            float body = unit.View != null ? unit.View.Corpulence : 0.5f;
            return SpreadShape.Inside(feet.x - centre.x, feet.z - centre.z, centre.y, feet.y, unit.EyePosition.y, body, SpreadShape.GlitterdustMetres);
        }

        /// <summary>A centre more than 0.25 m above the floor below it (or with none), by the engine's ground raycast.</summary>
        internal static bool Elevated(Vector3 centre) =>
            !Physics.Raycast(centre + Vector3.up * 0.05f, Vector3.down, out RaycastHit floor, 100f, FloorProbe.Ground) || floor.distance - 0.05f > MidAirMetres;

        /// <summary>How far above the floor a centre counts as in mid-air (the s26 casts: 0.00-0.02 on the floor, 3.50 on a flyer).</summary>
        internal const float MidAirMetres = 0.25f;

        private static bool IsGlitterdust(Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint) => blueprint != null && blueprint.AssetGuid == GlitterdustGuid;

        // Never lets a failure escape: on any error the engine's own answer stands.
        private static void SelectPostfix(AbilityExecutionContext context, TargetWrapper anchor, ref IEnumerable<TargetWrapper> __result)
        {
            try
            {
                if (!lifecycle.Ready || __result == null || anchor == null || !IsGlitterdust(context?.AbilityBlueprint)) return;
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
                if (!lifecycle.Ready || !__result || !IsGlitterdust(__instance?.Blueprint) || Keeps(unit, targetPos)) return;
                __result = false;
                PreviewExclusions++;
            }
            catch (Exception)
            {
            }
        }
    }
}
