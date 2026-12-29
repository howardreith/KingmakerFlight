using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Controllers.Brain;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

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
    /// <para>
    /// The guard also corrects the AI's own scoring of an attack involving a unit Flight holds airborne. AiAction.ScorePath
    /// paths to the target and multiplies the action's score by 1e-5 when the straight-line (3D) distance from the path's
    /// end to the target exceeds the action's range plus 0.5 m. The rules measure that distance with
    /// GeometryUtils.MechanicsDistance instead. For a flyer at 3 m beside a melee enemy, the rules allow the attack (3 m counts
    /// as 1.5 m) but the 3D check scores it as worthless, so the enemy's AI never chose the flyer (runs 20261206T005857Z
    /// and 20261206T012606Z: the warrior walked to a grounded ally 10 m and 17 m away instead). A transpiler replaces
    /// that one distance with the engine's mechanics distance, only when Flight holds the AI unit or its target airborne.
    /// When the height alone keeps the target beyond the action's range (the attack the guard would refuse), the option is
    /// scored 0, as the engine scores an option it has no path for: the 1e-5 factor alone left the impossible attack able
    /// to outscore every real option, so a grounded warrior under a flyer at 5 m chose it, was refused, and ended its turn,
    /// round after round (runs 20261206T033905Z and 20261206T034840Z). All other AI scoring is unchanged.
    /// </para>
    /// <para>
    /// ScorePath runs for every unit-targeted AI action in turn-based combat, not only attacks, so the correction applies
    /// only to an option the pinned engine will carry out as a weapon attack (<see cref="AiPathScoring"/>): a
    /// BlueprintAiAttack, with no available auto-use ability and no magus spell queued before the attack. Spells, touches
    /// and every other action keep the engine's distance and score, whoever is airborne.
    /// </para>
    /// </summary>
    internal static class ReachGuard
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo prefix = typeof(ReachGuard).GetMethod(nameof(Prefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo transpiler = typeof(ReachGuard).GetMethod(nameof(ScorePathTranspiler), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo pathEndDistance = typeof(ReachGuard).GetMethod(nameof(PathEndDistance), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo approach;
        private static MethodInfo scorePath;
        private static bool scorePathRewritten;

        // BlueprintAiAttack is internal to the game assembly: it is identified by its full name, resolved at install.
        private const string AttackBlueprintName = "Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack";
        private static Type attackBlueprint;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Attacks refused for vertical reach since load.</summary>
        public static int Refusals { get; private set; }

        /// <summary>AI path scores measured with the mechanics distance because Flight held a participant airborne.</summary>
        public static int AiScoresCorrected { get; private set; }

        /// <summary>AI attack options scored 0 because the height alone keeps the target out of the action's range.</summary>
        public static int AiOptionsExcluded { get; private set; }

        /// <summary>AI options involving an airborne unit left unchanged because they are not weapon attacks.</summary>
        public static int AiOtherActionsUnchanged { get; private set; }

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            approach = typeof(UnitCommand).GetMethod(nameof(UnitCommand.TickApproaching), BindingFlags.Instance | BindingFlags.Public);
            scorePath = typeof(AiAction).GetMethod(nameof(AiAction.ScorePath), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            attackBlueprint = typeof(AiAction).Assembly.GetType(AttackBlueprintName, false);
            if (approach == null || scorePath == null || attackBlueprint == null)
            {
                lifecycle.Unavailable("not installed: " + (approach == null ? "UnitCommand.TickApproaching" : scorePath == null ? "AiAction.ScorePath" : AttackBlueprintName)
                    + " not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(approach, new HarmonyMethod(prefix), null, null);
                harmony.Patch(scorePath, null, null, new HarmonyMethod(transpiler));
                bool listed = OwnPatchesPresent();
                // The AI correction must have found its one distance; otherwise the guard is incomplete and flight stays
                // unavailable (the patches are listed, so removal is still confirmed as usual).
                lifecycle.Installed(listed && scorePathRewritten, "prefix installed on UnitCommand.TickApproaching; AI path-score distance "
                    + (scorePathRewritten ? "corrected in AiAction.ScorePath" : "NOT found in AiAction.ScorePath") + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() =>
            lifecycle.TryRemove(() =>
            {
                harmony.Unpatch(approach, HarmonyPatchType.Prefix, harmony.Id);
                if (scorePath != null) harmony.Unpatch(scorePath, HarmonyPatchType.Transpiler, harmony.Id);
            }, AnyOwnPatchPresent);

        private static bool OwnPatchesPresent() => OwnPrefixPresent() && OwnTranspilerPresent();

        private static bool AnyOwnPatchPresent() => OwnPrefixPresent() || OwnTranspilerPresent();

        private static bool OwnPrefixPresent()
        {
            if (harmony == null || approach == null) return false;
            Patches info = harmony.GetPatchInfo(approach);
            return info != null && info.Prefixes.Any(patch => patch.owner == harmony.Id);
        }

        private static bool OwnTranspilerPresent()
        {
            if (harmony == null || scorePath == null) return false;
            Patches info = harmony.GetPatchInfo(scorePath);
            return info != null && info.Transpilers.Any(patch => patch.owner == harmony.Id);
        }

        /// <summary>
        /// Rewrites the one path-end distance in AiAction.ScorePath: "(pathEnd - target.Position).magnitude" becomes
        /// PathEndDistance(ref delta, context). The site is identified as the only Vector3.magnitude call whose operand was
        /// produced by Vector3.op_Subtraction within the three preceding instructions; anything else leaves the method
        /// unchanged and the guard incomplete.
        /// </summary>
        private static IEnumerable<CodeInstruction> ScorePathTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = instructions.ToList();
            MethodInfo magnitude = typeof(Vector3).GetProperty(nameof(Vector3.magnitude)).GetGetMethod();
            MethodInfo subtraction = typeof(Vector3).GetMethod("op_Subtraction", new[] { typeof(Vector3), typeof(Vector3) });
            var sites = new List<int>();
            for (int i = 3; i < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Call || !Equals(list[i].operand, magnitude)) continue;
                if (list.Skip(i - 3).Take(3).Any(c => c.opcode == OpCodes.Call && Equals(c.operand, subtraction))) sites.Add(i);
            }

            scorePathRewritten = sites.Count == 1;
            if (!scorePathRewritten) return list;
            int site = sites[0];
            var context = new CodeInstruction(OpCodes.Ldarg_1) { labels = list[site].labels };
            list[site] = new CodeInstruction(OpCodes.Call, pathEndDistance);
            list.Insert(site, context);
            return list;
        }

        // Called in place of Vector3.magnitude for the path-end distance (see ScorePathTranspiler). Never throws: on any
        // error the vanilla distance is returned.
        private static float PathEndDistance(ref Vector3 delta, DecisionContext context)
        {
            float vanilla = delta.magnitude;
            try
            {
                UnitEntityData actor = context?.Unit;
                UnitEntityData target = context?.Target?.Unit;
                if (actor == null || target == null || !FlightApi.HoldsAirborne(actor, target)) return vanilla;
                if (!IsWeaponAttack(context, actor))
                {
                    AiOtherActionsUnchanged++;
                    return vanilla;
                }

                // The height alone keeps the target beyond the action's range from any ground point (the guard would
                // refuse the attack): the option is impossible, scored 0 as the engine scores an option with no path.
                // Otherwise the 1e-5 factor leaves it able to outscore every real option and the AI picks it, is
                // refused, and ends its turn (runs 20261206T033905Z and T034840Z: three such turns in a row).
                bool outOfReach = FlightApi.AttackReachRefusal(actor, target, delta.y, context.ActionRangeWithCorpulence) != null;
                AiPathDecision decision = AiPathScoring.Decide(true, true, outOfReach);
                AiScoresCorrected++;
                if (decision == AiPathDecision.Exclude)
                {
                    AiOptionsExcluded++;
                    context.CurrentScore = 0f;
                }

                return GeometryUtils.MechanicsDistance(delta, Vector3.zero);
            }
            catch (Exception)
            {
                return vanilla;
            }
        }

        /// <summary>
        /// The option becomes a UnitAttack in the pinned engine: a BlueprintAiAttack (BlueprintAiAttack.CreateCommand casts
        /// an available auto-use ability instead) whose attack command is not replaced by magus spell combat
        /// (UnitAttack.CreateAttackCommand). Throws to the caller's catch (vanilla) on any error.
        /// </summary>
        private static bool IsWeaponAttack(DecisionContext context, UnitEntityData actor)
        {
            object blueprint = context.Action?.Blueprint;
            bool isAttack = blueprint != null && attackBlueprint.IsInstanceOfType(blueprint);
            if (!isAttack) return false;
            bool autoUse = actor.GetAvailableAutoUseAbility() != null;
            UnitPartMagus magus = actor.Get<UnitPartMagus>();
            bool magusFirst = magus != null && !magus.IsCastMagusSpellInThisRound && magus.SpellCombat != null && magus.SpellCombat.Active
                && magus.SpellForCastBeforeAttack != null;
            return AiPathScoring.IsWeaponAttack(isAttack, autoUse, magusFirst);
        }

        // Never lets a failure escape into the game's command loop: on any error the engine's approach runs unchanged.
        /// <summary>Stale turn-based paths cleared before an airborne flyer's approach followed them (owner item 4; the lab).</summary>
        internal static int StalePathsCleared { get; private set; }

        /// <summary>
        /// Sprint 16 continuation (Pro review R2, owner item 4): in turn-based combat the game's approach (to attack or cast)
        /// follows the path its turn-based path display last computed for the acting unit (PathVisualizer.CurrentPathForUnit),
        /// not a path to its own target. With Flight's destination controls holding the pointer for a flyer, that stored path
        /// can lead to the last point aimed at instead of the enemy: the flyer walked part of it and the cast was given up,
        /// silently (Acid Splash on an enemy did nothing). Before an airborne flyer's approach starts, a stored path that does
        /// not end within the command's approach radius of its target (the game's own test, IsCurrentPathForPoint) is cleared,
        /// and the game then paths to the approach point itself. A path cut short by the turn's movement is the game's and is
        /// kept.
        /// </summary>
        private static void FreshApproachPath(UnitCommand command)
        {
            if (command == null || command.IsStarted || command.IsFinished || command.ForcedPath != null || !command.ShouldUnitApproach) return;
            UnitEntityData executor = command.Executor;
            if (executor?.View == null || !FlightApi.IsHeldAirborne(executor) || !TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return;
            var visualizer = Kingmaker.TurnBasedMode.PathVisualizer.Instance;
            if (visualizer == null || visualizer.CurrentPathForUnit(executor.View) == null) return;
            if (visualizer.IsCurrentPathForPoint(executor.Position, command.ApproachPoint, command.ApproachRadius)) return;
            visualizer.ClearPath();
            StalePathsCleared++;
        }

        /// <summary>Player approaches refused because the move action could not afford them (see <see cref="ApproachBudget"/>).</summary>
        public static int SpentApproachesRefused { get; private set; }

        /// <summary>Of those, the approaches stopped on the way as the move action ran out (Codex R1-F2).</summary>
        public static int SpentApproachesStopped { get; private set; }

        // Sprint 19 (A2): on the acting airborne flyer's own turn, a player's attack or ability that acts with the standard action
        // and needs more travel to its approach radius than the move action has left is refused before it moves, or stopped on
        // the way as the move action runs out (the engine would spend the standard action on the approach and then have
        // nothing to act with). The travel is the horizontal
        // distance to the target less the command's approach radius, as the engine's own approach measured it (run
        // 20261229T044955Z: 11.644 m to a 10.144 m radius, 1.51 m travelled). Real time, AI orders and grounded characters
        // are left to the engine.
        private static bool RefuseSpentApproach(UnitCommand cmd)
        {
            if (!(cmd is UnitUseAbility) && !(cmd is UnitAttack)) return false;
            if (cmd.IsStarted || cmd.IsFinished || !cmd.ShouldUnitApproach || cmd.AiAction != null) return false;
            if (cmd.Type != UnitCommand.CommandType.Standard) return false;
            UnitEntityData executor = cmd.Executor;
            UnitEntityData target = cmd.TargetUnit;
            if (executor == null || target == null || !executor.IsDirectlyControllable || !FlightApi.IsHeldAirborne(executor)) return false;
            if (!TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return false;
            if (Kingmaker.Game.Instance.TurnBasedCombatController?.CurrentTurn?.Unit != executor) return false;
            // The character's own standard order (the engine ticks approaches from its unit controller, never inside a click
            // prediction's temporary list).
            if (!ReferenceEquals(executor.Commands.Standard, cmd)) return false;
            float travel = new Vector2(target.Position.x - executor.Position.x, target.Position.z - executor.Position.z).magnitude - cmd.ApproachRadius;
            float moveLeft = executor.IsMoveActionRestricted() ? 0f : Math.Max(0f, 3f - executor.CombatState.Cooldown.MoveAction) * executor.CurrentSpeedMps;
            // Codex R1-F2: the next tick's travel (two frames of game time at the unit's speed, for a frame that runs long).
            float nextStep = executor.CurrentSpeedMps * Time.deltaTime * 2f;
            string refusal = ApproachBudget.Refusal(travel, moveLeft, nextStep, executor.HasStandardAction(), true);
            if (refusal == null) return false;
            SpentApproachesRefused++;
            if (refusal.StartsWith("the move action ran out", StringComparison.Ordinal)) SpentApproachesStopped++;
            string what = cmd is UnitUseAbility use ? use.Spell?.Blueprint?.Name ?? "the ability" : "the attack";
            FlightApi.ReportApproachRefused(executor, target, RuntimeHelpers.GetHashCode(cmd), what, refusal);
            cmd.Interrupt();
            return true;
        }

        private static bool Prefix(UnitCommand __instance)
        {
            try { FreshApproachPath(__instance); }
            catch (Exception) { }
            // Codex R1-F1: an attack the height alone keeps out of reach is refused for that reason first, whatever the
            // movement left; only an attack in vertical reach (and an ability) is then measured against the move action.
            try
            {
                if (RefuseVerticalReach(__instance)) return false;
            }
            catch (Exception) { }
            try
            {
                if (RefuseSpentApproach(__instance)) return false;
            }
            catch (Exception) { }
            return true;
        }

        private static bool RefuseVerticalReach(UnitCommand cmd)
        {
            if (!(cmd is UnitAttack attack) || attack.IsStarted || attack.IsFinished) return false;
            UnitEntityData executor = attack.Executor;
            UnitEntityData target = attack.TargetUnit;
            if (executor == null || target == null || !attack.ShouldUnitApproach) return false;
            string refusal = FlightApi.AttackReachRefusal(executor, target, attack.ApproachPoint.y - executor.Position.y, attack.ApproachRadius);
            if (refusal == null) return false;
            Refusals++;
            if (executor.IsInCombat) executor.CombatState.AIData.UnreachableUnits.Add(target);
            // A player's own order (a party member under direct control, not an AI decision) is answered on the
            // player's display; AI refusals only reach the diagnostics.
            bool playerIssued = executor.IsDirectlyControllable && attack.AiAction == null;
            FlightApi.ReportAttackRefused(executor, target, RuntimeHelpers.GetHashCode(attack), playerIssued, refusal);
            attack.Interrupt();
            return true;
        }
    }
}
