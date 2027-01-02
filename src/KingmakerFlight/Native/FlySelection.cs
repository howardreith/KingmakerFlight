using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Spells;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>Only level-up choices. Never edit shared lists, spellbooks, or a provider blueprint.</summary>
    internal static class FlySelection
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo preview = typeof(CharGenSpellsPhaseVM).GetField("PreviewSpellbook", PrivateInstance);
        private static readonly Dictionary<MethodInfo, HarmonyPatchType> hooks = new Dictionary<MethodInfo, HarmonyPatchType>();

        internal static void Install(HarmonyInstance harmony)
        {
            void Add(MethodInfo target, string callback, HarmonyPatchType kind)
            {
                var patch = new HarmonyMethod(typeof(FlySelection).GetMethod(callback, BindingFlags.Static | BindingFlags.NonPublic));
                hooks.Add(target, kind);
                harmony.Patch(target, kind == HarmonyPatchType.Prefix ? patch : null, kind == HarmonyPatchType.Postfix ? patch : null, null);
            }

            try
            {
                if (preview == null) throw new MissingFieldException("PreviewSpellbook");
                Add(typeof(SelectSpell).GetMethod(nameof(SelectSpell.Check)), nameof(Check), HarmonyPatchType.Postfix);
                Add(typeof(CharBSelectorLayer).GetMethod("SetupSpellSelectorView", PrivateInstance), nameof(Desktop), HarmonyPatchType.Prefix);
                Add(typeof(CharGenSpellsPhaseVM).GetMethod("GetSpellsCollection", PrivateInstance), nameof(Gamepad), HarmonyPatchType.Postfix);
            }
            catch
            {
                Remove(harmony);
                throw;
            }
        }

        internal static bool Remove(HarmonyInstance harmony)
        {
            foreach (var hook in hooks.ToArray())
            {
                try
                {
                    if (harmony.GetPatchedMethods().Contains(hook.Key))
                    {
                        harmony.Unpatch(hook.Key, hook.Value, harmony.Id);
                        if (harmony.GetPatchedMethods().Contains(hook.Key))
                        {
                            Patches info = harmony.GetPatchInfo(hook.Key);
                            if (info.Prefixes.Concat(info.Postfixes).Any(p => p.owner == harmony.Id)) continue;
                        }
                    }

                    hooks.Remove(hook.Key);
                }
                catch (Exception e) { Main.Log("Fly selection hook removal failed: " + e.Message); }
            }
            return hooks.Count == 0;
        }

        private static bool Blocked(Spellbook book, BlueprintAbility choice)
        {
            if (book == null || choice == null) return false;
            return FlySpellRules.DuplicateChoice(FlightApi.Active, FlySpell.Registration, FlySpell.Ability,
                    FlySpell.VerifiedProvider, choice, book.IsKnown)
                || FlySpellRules.DuplicateChoice(FlightApi.Active, FlySpell.MassRegistration, FlySpell.MassAbility,
                    FlySpell.MassProvider, choice, book.IsKnown)
                // Codex S25 R1-F2: Overland Flight, the same receiving-book rule.
                || FlySpellRules.DuplicateChoice(FlightApi.Active, FlySpell.OverlandRegistration, FlySpell.OverlandAbility,
                    FlySpell.OverlandProvider, choice, book.IsKnown);
        }

        // The game checks this action before spending the slot, including preview replay and commit.
        private static void Check(SelectSpell __instance, UnitDescriptor unit, ref bool __result)
        {
            if (__result && (ReferenceEquals(__instance.Spell, FlySpell.VerifiedProvider)
                || ReferenceEquals(__instance.Spell, FlySpell.MassProvider) || ReferenceEquals(__instance.Spell, FlySpell.OverlandProvider))
                && Blocked(unit?.GetSpellbook(__instance.Spellbook), __instance.Spell)) __result = false;
        }

        // FillSpellLevel creates a new dictionary even for the delayed fade-in path.
        private static void Desktop(CharBSelectorLayer __instance, Dictionary<BlueprintAbility, int> spellEntries)
        {
            var target = __instance.CurrentSpellSelectionData?.Spellbook;
            if (target != null && ((FlySpell.VerifiedProvider != null && spellEntries.ContainsKey(FlySpell.VerifiedProvider))
                || (FlySpell.MassProvider != null && spellEntries.ContainsKey(FlySpell.MassProvider))
                || (FlySpell.OverlandProvider != null && spellEntries.ContainsKey(FlySpell.OverlandProvider))))
                FilterDesktop(__instance.CharBuildController?.LevelUpController?.Preview?.GetSpellbook(target), spellEntries);
        }

        internal static void FilterDesktop(Spellbook book, Dictionary<BlueprintAbility, int> entries)
        {
            if (Blocked(book, FlySpell.VerifiedProvider)) entries.Remove(FlySpell.VerifiedProvider);
            if (Blocked(book, FlySpell.MassProvider)) entries.Remove(FlySpell.MassProvider);
            if (Blocked(book, FlySpell.OverlandProvider)) entries.Remove(FlySpell.OverlandProvider);
        }

        // The pad builds its own per-phase list of disposable view models.
        private static void Gamepad(CharGenSpellsPhaseVM __instance, List<CharGenSpellSelectorItemVM> __result)
        {
            var book = preview.GetValue(__instance) as Spellbook;
            for (int i = __result.Count - 1; i >= 0; --i)
            {
                var item = __result[i];
                if (!Blocked(book, item.Spell)) continue;
                __result.RemoveAt(i);
                item.Dispose();
            }
        }
    }
}
