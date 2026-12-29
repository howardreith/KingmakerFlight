using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (C), the formation diagnosis: every interruption of a watched character's commands (InterruptAll in both
    /// forms and InterruptMove), with the frame, the caller chain, the game's cutscene lock and the cutscenes playing, and
    /// every change of the cutscene lock with its caller. The product records interruptions of airborne flyers only; this
    /// covers the walker too, so the game's own treatment of a grounded member is visible in the same frame.
    /// </summary>
    internal static class FormationProbe
    {
        public static readonly List<string> Events = new List<string>();

        /// <summary>
        /// Codex R4 (R1-F8): every command run for a watched member: "frame|unit id|Type#hash|target x,z" (a move's target), so
        /// each member's issued order is identified as it is issued, not inferred from a later sample.
        /// </summary>
        public static readonly List<string> Runs = new List<string>();
        /// <summary>
        /// Sprint 19 (Codex R1-F5): every real dispatch of an ability or attack for a watched unit, "frame|unit id|Type|ability|target
        /// id|caller", leaving out the game's click predictions (dispatched through PointerController.SimulateClick on a
        /// temporary list), so the command a player's click issued is known even when it ends in the same frame.
        /// </summary>
        public static readonly List<string> Orders = new List<string>();
        public static UnitEntityData[] Watched = new UnitEntityData[0];
        private static readonly List<MethodInfo> patched = new List<MethodInfo>();

        public static bool Install(HarmonyInstance harmony)
        {
            if (patched.Count != 0) return true;
            var prefix = new HarmonyMethod(typeof(FormationProbe).GetMethod(nameof(Interrupted), BindingFlags.Static | BindingFlags.NonPublic));
            foreach (MethodInfo m in typeof(UnitCommands).GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.Name == "InterruptAll" || m.Name == "InterruptMove"))
            {
                harmony.Patch(m, prefix, null);
                patched.Add(m);
            }
            MethodInfo run = typeof(UnitCommands).GetMethod("Run", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(UnitCommand) }, null);
            if (run != null)
            {
                harmony.Patch(run, new HarmonyMethod(typeof(FormationProbe).GetMethod(nameof(Ran), BindingFlags.Static | BindingFlags.NonPublic)), null);
                patched.Add(run);
            }
            MethodInfo lockMethod = typeof(Game).GetMethod("SetCutsceneLock", BindingFlags.Instance | BindingFlags.Public);
            if (lockMethod != null)
            {
                harmony.Patch(lockMethod, new HarmonyMethod(typeof(FormationProbe).GetMethod(nameof(Locking), BindingFlags.Static | BindingFlags.NonPublic)), null);
                patched.Add(lockMethod);
            }
            return patched.Count >= 3;
        }

        public static void Uninstall(HarmonyInstance harmony)
        {
            foreach (MethodInfo m in patched) harmony.Unpatch(m, HarmonyPatchType.Prefix, harmony.Id);
            patched.Clear();
            Watched = new UnitEntityData[0];
        }

        /// <summary>The cutscenes the game's state holds now ("name" or "name(paused)"), and the lock.</summary>
        public static string Scene()
        {
            try
            {
                var names = Game.Instance.State.Cutscenes.Where(c => c != null)
                    .Select(c => (c.Cutscene != null ? c.Cutscene.name : "?") + (c.Paused ? "(paused)" : "") + (c.IsFinished ? "(finished)" : "")).ToArray();
                return "lock=" + Game.Instance.CutsceneLock + " cutscenes=[" + string.Join(", ", names) + "] mode=" + Game.Instance.CurrentMode;
            }
            catch (Exception exception)
            {
                return "scene unreadable: " + exception.GetType().Name;
            }
        }

        private static string Caller()
        {
            StackFrame[] frames = new StackTrace(2, false).GetFrames() ?? new StackFrame[0];
            return string.Join(" < ", frames.Take(7).Select(f =>
            {
                MethodBase m = f.GetMethod();
                return m == null ? "?" : (m.DeclaringType?.Name ?? "?") + "." + m.Name;
            }).ToArray());
        }

        private static void Interrupted(UnitCommands __instance, MethodBase __originalMethod)
        {
            try
            {
                UnitEntityData unit = Watched.FirstOrDefault(u => u != null && ReferenceEquals(u.Commands, __instance));
                if (unit == null) return;
                UnitCommand move = unit.Commands.Move;
                Events.Add(Time.frameCount + " " + unit.CharacterName + " " + (__originalMethod?.Name ?? "interrupt") + " move=" + (move == null ? "none" : move.GetType().Name
                    + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(move) + (move.IsFinished ? "(done)" : "")) + " selected=" + Selected()
                    + " " + Scene() + " from " + Caller());
                if (Events.Count > 200) Events.RemoveAt(0);
            }
            catch (Exception) { }
        }

        private static void Ran(UnitCommands __instance, UnitCommand cmd)
        {
            try
            {
                UnitEntityData unit = Watched.FirstOrDefault(u => u != null && ReferenceEquals(u.Commands, __instance));
                if (unit == null || cmd == null) return;
                string target = cmd is UnitMoveTo move ? move.Target.x.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ","
                    + move.Target.z.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "-";
                // Codex R5 (R1-F8): with the selection and the caller of each dispatch.
                Runs.Add(Time.frameCount + "|" + unit.UniqueId + "|" + cmd.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(cmd) + "|" + target
                    + "|" + Selected() + "|" + Caller());
                if (Runs.Count > 400) Runs.RemoveAt(0);
                if (cmd is UnitUseAbility || cmd is UnitAttack)
                {
                    string caller = Caller();
                    if (!caller.Contains("SimulateClick"))
                    {
                        string ability = cmd is UnitUseAbility use ? use.Spell?.Blueprint?.name : null;
                        Orders.Add(Time.frameCount + "|" + unit.UniqueId + "|" + cmd.GetType().Name + "|" + (ability ?? "-") + "|" + (cmd.TargetUnit?.UniqueId ?? "-") + "|" + caller);
                        if (Orders.Count > 200) Orders.RemoveAt(0);
                    }
                }
            }
            catch (Exception) { }
        }

        private static void Locking(bool @lock)
        {
            try
            {
                Events.Add(Time.frameCount + " cutscene lock " + @lock + " " + Scene() + " at " + Positions() + " from " + Caller());
                if (Events.Count > 200) Events.RemoveAt(0);
            }
            catch (Exception) { }
        }

        // Where the watched members stand (x, z), for the trigger's place.
        private static string Positions() => string.Join(" ", Watched.Where(u => u != null)
            .Select(u => u.CharacterName + "(" + u.Position.x.ToString("0.00") + "," + u.Position.z.ToString("0.00") + ")").ToArray());

        public static string Selected()
        {
            try
            {
                return string.Join("+", Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName).ToArray());
            }
            catch (Exception)
            {
                return "?";
            }
        }
    }
}
