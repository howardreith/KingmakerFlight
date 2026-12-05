using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Refuses an attack that vertical separation keeps out of reach (see <see cref="AttackReach"/>). A Harmony prefix on
    /// UnitCommand.TickApproaching (the approach step every command runs before it may start, for the player and the AI,
    /// in real time and turn-based combat) checks an attack that has not started and still needs to approach. If Flight
    /// holds the attacker or the target airborne and the height difference alone keeps the target beyond the command's
    /// approach radius, the command is interrupted before it moves. In combat the target is also marked unreachable for
    /// the attacker's AI (CombatAiData.UnreachableUnits, the engine's own record of a failed approach, cleared each
    /// round), so the AI chooses another target or action. Attacks in reach, ranged attacks with range to spare, and
    /// attacks between grounded units run exactly as before. Removal is confirmed like the carrier hook's.
    /// </summary>
    internal static class ReachGuard
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo prefix = typeof(ReachGuard).GetMethod(nameof(Prefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo approach;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Attacks refused for vertical reach since load.</summary>
        public static int Refusals { get; private set; }

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            approach = typeof(UnitCommand).GetMethod(nameof(UnitCommand.TickApproaching), BindingFlags.Instance | BindingFlags.Public);
            if (approach == null)
            {
                lifecycle.Unavailable("not installed: UnitCommand.TickApproaching not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(approach, new HarmonyMethod(prefix), null, null);
                bool listed = OwnPrefixPresent();
                lifecycle.Installed(listed, "prefix installed on UnitCommand.TickApproaching" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() =>
            lifecycle.TryRemove(() => harmony.Unpatch(approach, HarmonyPatchType.Prefix, harmony.Id), OwnPrefixPresent);

        private static bool OwnPrefixPresent()
        {
            if (harmony == null || approach == null) return false;
            Patches info = harmony.GetPatchInfo(approach);
            return info != null && info.Prefixes.Any(patch => patch.owner == harmony.Id);
        }

        // Never lets a failure escape into the game's command loop: on any error the engine's approach runs unchanged.
        private static bool Prefix(UnitCommand __instance)
        {
            try
            {
                if (!(__instance is UnitAttack attack) || attack.IsStarted || attack.IsFinished) return true;
                UnitEntityData executor = attack.Executor;
                UnitEntityData target = attack.TargetUnit;
                if (executor == null || target == null || !attack.ShouldUnitApproach) return true;
                string refusal = FlightApi.AttackReachRefusal(executor, target, attack.ApproachPoint.y - executor.Position.y, attack.ApproachRadius);
                if (refusal == null) return true;
                Refusals++;
                if (executor.IsInCombat) executor.CombatState.AIData.UnreachableUnits.Add(target);
                // A player's own order (a party member under direct control, not an AI decision) is answered on the
                // player's display; AI refusals only reach the diagnostics.
                bool playerIssued = executor.IsDirectlyControllable && attack.AiAction == null;
                FlightApi.ReportAttackRefused(executor, target, RuntimeHelpers.GetHashCode(attack), playerIssued, refusal);
                attack.Interrupt();
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }
}
