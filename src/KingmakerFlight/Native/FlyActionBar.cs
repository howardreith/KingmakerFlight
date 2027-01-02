using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>What the Fly spell's speed depends on: the flyer's armor and load (PF1 Fly: 40 ft in medium or heavy armor or with a medium or heavy load).</summary>
    internal static class FlyLoad
    {
        /// <summary>Medium or heavy body armor (its proficiency group).</summary>
        internal static bool MediumOrHeavyArmor(UnitEntityData unit)
        {
            ArmorProficiencyGroup? group = unit?.Body?.Armor?.MaybeArmor?.Blueprint?.ProficiencyGroup;
            return group == ArmorProficiencyGroup.Medium || group == ArmorProficiencyGroup.Heavy;
        }

        /// <summary>A medium or heavy load (the character's own encumbrance).</summary>
        internal static bool MediumOrHeavyLoad(UnitEntityData unit)
        {
            Encumbrance? load = unit?.Descriptor?.Encumbrance;
            return load == Encumbrance.Medium || load == Encumbrance.Heavy || load == Encumbrance.Overload;
        }

        internal static bool Overloaded(UnitEntityData unit) => unit?.Descriptor?.Encumbrance == Encumbrance.Overload;

        /// <summary>The spell's fly speed for this flyer now: 60 ft, or 40 ft (the reduction applies once).</summary>
        internal static int SpeedFeet(UnitEntityData unit) => FlySpellRules.FlySpeedFeet(MediumOrHeavyArmor(unit), MediumOrHeavyLoad(unit));
    }

    /// <summary>
    /// The recipient's Fly command on the action bar (Sprint 13). It exists only while it is shown: the game's bar asks the
    /// character's UI settings for each of its slots (UnitUISettings.GetSlot), and for a character with a live Fly spell (or
    /// flying on one) the first empty slot answers with this command. It is never stored in the character's slots, so
    /// nothing of Flight's is ever written into a save, no duplicate appears after loading, and every slot the player
    /// filled stays as it was (the command moves to the next empty slot). Dragging it is refused.
    /// </summary>
    internal sealed class FlyCommandSlot : MechanicActionBarSlot
    {
        internal FlyCommandSlot(UnitEntityData unit, Buff effect, SpellSource spell)
        {
            Unit = unit;
            Effect = effect;
            Spell = spell;
        }

        /// <summary>The exact Fly effect this command takes off on (a recast is a new effect and a new command).</summary>
        internal Buff Effect { get; }

        internal SpellSource Spell { get; }

        public override void OnClick()
        {
            base.OnClick();
            FlyActionBar.Click(this);
        }

        public override bool IsActive() => FlyActionBar.Lit(this);

        protected override void UpdateSlotInternal(ActionBarSlot slot)
        {
            bool lit = FlyActionBar.Lit(this);
            if (slot.ActiveMark != null && slot.ActiveMark.gameObject.activeSelf != lit) slot.ActiveMark.gameObject.SetActive(lit);
        }

        public override int GetResource() => -1;

        public override object GetContentData() => null;

        public override Sprite GetIcon() => (Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint(Spell.AbilityGuid) as BlueprintAbility)?.Icon;

        public override Sprite GetDecorationSprite() => null;

        public override Color GetDecorationColor() => Color.white;

        public override string GetTitle() => "Fly";

        public override string GetDescription() => FlyActionBar.Hint(this) ?? "";

        public override bool IsCasting() => false;
    }

    internal static class FlyActionBar
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static HarmonyInstance harmony;
        private static MethodInfo getSlot, setSlot, baseSpeed, dragSlot;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Fly command clicks Flight handled since load (diagnostics and native tests): "unit|decision|outcome".</summary>
        public static string LastClick { get; private set; }

        public static int ClicksHandled { get; private set; }

        /// <summary>Drags of the command that were refused (it is never stored).</summary>
        public static int StoresRefused { get; private set; }

        private static IEnumerable<KeyValuePair<MethodInfo, HarmonyPatchType>> Targets() => new[]
        {
            new KeyValuePair<MethodInfo, HarmonyPatchType>(getSlot, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(setSlot, HarmonyPatchType.Prefix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(baseSpeed, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(dragSlot, HarmonyPatchType.Prefix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(endDrag, HarmonyPatchType.Prefix),
        };

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            getSlot = typeof(UnitUISettings).GetMethod("GetSlot", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int), typeof(UnitEntityData) }, null);
            setSlot = typeof(UnitUISettings).GetMethod("SetSlot", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(MechanicActionBarSlot), typeof(int) }, null);
            baseSpeed = typeof(UnitEntityData).GetProperty("BaseSpeedMps", BindingFlags.Instance | BindingFlags.Public)?.GetGetMethod();
            dragSlot = typeof(ActionBarSlot).GetMethod("SetDragSlot", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Kingmaker.UI.DragNDrop.DragNDropManager) }, null);
            endDrag = typeof(ActionBarIndexSlot).GetMethod("EndDrag", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(UnityEngine.EventSystems.PointerEventData) }, null);
            if (getSlot == null || setSlot == null || baseSpeed == null || dragSlot == null || endDrag == null || indexField == null || selectedSlotField == null)
            {
                lifecycle.Unavailable("not installed: the bar's GetSlot or SetSlot, or the unit's base speed, was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(getSlot, null, new HarmonyMethod(typeof(FlyActionBar).GetMethod(nameof(GetSlotPostfix), BindingFlags.NonPublic | BindingFlags.Static)), null);
                harmony.Patch(setSlot, new HarmonyMethod(typeof(FlyActionBar).GetMethod(nameof(SetSlotPrefix), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                harmony.Patch(baseSpeed, null, new HarmonyMethod(typeof(FlyActionBar).GetMethod(nameof(BaseSpeedPostfix), BindingFlags.NonPublic | BindingFlags.Static)), null);
                harmony.Patch(dragSlot, new HarmonyMethod(typeof(FlyActionBar).GetMethod(nameof(DragPrefix), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                harmony.Patch(endDrag, new HarmonyMethod(typeof(FlyActionBar).GetMethod(nameof(EndDragPrefix), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                bool listed = Targets().All(t => Owned(t.Key, t.Value));
                lifecycle.Installed(listed, "the Fly command's bar slot, its store guard and the spell's airborne speed installed" + (listed ? "" : " (not all listed)"));
            }
            catch (Exception exception)
            {
                UnpatchEach();
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() => lifecycle.TryRemove(UnpatchEach, () => Targets().Any(t => Owned(t.Key, t.Value)));

        private static void UnpatchEach()
        {
            if (harmony == null) return;
            foreach (KeyValuePair<MethodInfo, HarmonyPatchType> target in Targets())
            {
                try { if (target.Key != null) harmony.Unpatch(target.Key, target.Value, harmony.Id); }
                catch (Exception exception) { Main.Log("Fly command: a patch could not be removed: " + exception.Message); }
            }

            commands.Clear();
            RefreshBars();
        }

        private static bool Owned(MethodInfo method, HarmonyPatchType type)
        {
            if (harmony == null || method == null) return false;
            Patches info = harmony.GetPatchInfo(method);
            if (info == null) return false;
            return (type == HarmonyPatchType.Prefix ? info.Prefixes : info.Postfixes).Any(p => p.owner == harmony.Id);
        }

        // --- the slot ------------------------------------------------------------------------------------------------------

        // One command per character and exact effect, kept while shown: a recast (a new effect) gets a new command.
        private static readonly Dictionary<string, FlyCommandSlot> commands = new Dictionary<string, FlyCommandSlot>(StringComparer.Ordinal);

        /// <summary>Whether Flight handles this command now: Flight enabled, a character the player controls.</summary>
        internal static bool Handles(FlyCommandSlot slot) => slot != null && FlightApi.Active && FlightInput.PartyControllable(slot.Unit);

        /// <summary>
        /// The Fly effect the character's command is for: the one it flies on while airborne on a Fly effect; otherwise the
        /// effect a takeoff on the spell would choose (the most time left). Null when there is none to show.
        /// </summary>
        internal static Buff EffectFor(UnitEntityData unit)
        {
            if (unit == null) return null;
            string token = FlightApi.SourcedFlightOf(unit);
            Buff flying = token == null ? null : FlightSourceRegistry.BuffFor(token);
            if (token != null && flying == null) return null;
            return FlightSourceRegistry.SpellEffect(unit,
                SpellSources.IsSpellBuff(flying?.Blueprint?.AssetGuid) ? flying : null);
        }

        /// <summary>The command shown for the character now, or null.</summary>
        internal static FlyCommandSlot CommandFor(UnitEntityData unit)
        {
            if (unit == null || !FlightApi.Active || !FlySpell.FlightAdmitted || !FlightInput.PartyControllable(unit)) return null;
            if (FlyDescent.Descending(unit)) return FlyDescent.DisplayFor(unit);
            Buff effect = EffectFor(unit);
            SpellSource spell = FlySpell.SourceOf(effect);
            if (spell == null) return null;
            if (commands.TryGetValue(unit.UniqueId, out FlyCommandSlot existing) && ReferenceEquals(existing.Effect, effect)) return existing;
            var command = new FlyCommandSlot(unit, effect, spell);
            commands[unit.UniqueId] = command;
            return command;
        }

        /// <summary>
        /// The bar index the command shows in: the first slot the player left empty; on a bar with no empty slot at all, the
        /// bar's last slot, drawn over (Codex R1-F5: the command stays reachable, and that slot's own stored shortcut is kept
        /// and shows again when the spell ends or a slot is freed); -1 when the bar is not built.
        /// </summary>
        internal static int IndexFor(UnitEntityData unit) => IndexFor(unit, out bool _);

        internal static int IndexFor(UnitEntityData unit, out bool overlay)
        {
            overlay = false;
            MechanicActionBarSlot[] slots = unit?.UISettings?.Slots;
            if (slots == null || slots.Length == 0) return -1;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == null || slots[i] is MechanicActionBarSlotEmpty) return i;
            overlay = true;
            return slots.Length - 1;
        }

        private static void GetSlotPostfix(UnitUISettings __instance, int index, UnitEntityData unit, ref MechanicActionBarSlot __result)
        {
            try
            {
                if (unit == null || !ReferenceEquals(unit.UISettings, __instance)) return;
                if (index != IndexFor(unit, out bool overlay)) return;
                // An empty place, or (a full bar) the last place drawn over: its stored shortcut is not touched.
                if (!overlay && !(__result == null || __result is MechanicActionBarSlotEmpty)) return;
                FlyCommandSlot command = CommandFor(unit);
                if (command != null) __result = command;
            }
            catch (Exception)
            {
            }
        }

        // The command is never stored in a character's slots (it would write Flight's type into the save): where the game
        // would store it (another slot dropped on it swaps it back), an empty slot is stored instead, and the command moves to
        // the first empty slot.
        private static void SetSlotPrefix(ref MechanicActionBarSlot slot)
        {
            if (!(slot is FlyCommandSlot command)) return;
            StoresRefused++;
            slot = new MechanicActionBarSlotEmpty { Unit = command.Unit };
        }

        private static MethodInfo endDrag;
        private static readonly FieldInfo indexField = typeof(ActionBarIndexSlot).GetField("m_Index", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo selectedSlotField = typeof(ActionBarSlot).GetField("Selected", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Drops refused onto the command drawn over a full bar's last slot.</summary>
        public static int DropsRefused { get; private set; }

        // On a full bar the command is drawn over the last slot (IndexFor). A drop there would store the dragged shortcut over
        // that slot's own hidden one and swap the command (stored as empty) into the drag's origin, losing both bindings: the
        // drop is refused and nothing is stored (Codex R1-F5).
        private static bool EndDragPrefix(ActionBarIndexSlot __instance)
        {
            try
            {
                ActionBarIndexSlot target = Kingmaker.UI.DragNDrop.DragNDropManager.DropTarget?.transform.GetComponent<ActionBarIndexSlot>();
                if (target == null || !(selectedSlotField.GetValue(target) is UnitEntityData unit)) return true;
                int place = IndexFor(unit, out bool overlay);
                if (!overlay || CommandFor(unit) == null || (int)indexField.GetValue(target) != place) return true;
                DropsRefused++;
                __instance.TryToSet(__instance.MechanicSlot);
                return false;
            }
            catch (Exception)
            {
                return true;
            }
        }

        // The command itself cannot be dragged (a drop would copy another slot over its place).
        private static bool DragPrefix(ActionBarSlot __instance, ref bool __result)
        {
            if (!(__instance?.MechanicSlot is FlyCommandSlot)) return true;
            __result = false;
            return false;
        }

        private static void BaseSpeedPostfix(UnitEntityData __instance, ref float __result)
        {
            try
            {
                float? fly = FlightApi.FlySpellSpeed(__instance);
                if (fly.HasValue) __result = fly.Value;
            }
            catch (Exception)
            {
            }
        }

        // The characters whose command was showing at the last check, with its place: a change of effect or of place (a
        // shortcut put where it was) redraws the bar of a shown character.
        private static readonly Dictionary<string, KeyValuePair<Buff, int>> shown = new Dictionary<string, KeyValuePair<Buff, int>>(StringComparer.Ordinal);

        /// <summary>Per frame: when a character's command appears, changes effect or goes, the bars showing it are redrawn.</summary>
        internal static void Tick()
        {
            if (!lifecycle.Ready || Game.Instance?.Player == null) return;
            bool changed = false;
            var now = new Dictionary<string, KeyValuePair<Buff, int>>(StringComparer.Ordinal);
            foreach (UnitEntityData unit in Game.Instance.Player.Party)
            {
                FlyCommandSlot command = CommandFor(unit);
                if (command == null) continue;
                var place = new KeyValuePair<Buff, int>(command.Effect, IndexFor(unit));
                now[unit.UniqueId] = place;
                if (!shown.TryGetValue(unit.UniqueId, out KeyValuePair<Buff, int> before) || !ReferenceEquals(before.Key, place.Key) || before.Value != place.Value) changed = true;
            }

            if (shown.Keys.Any(k => !now.ContainsKey(k))) changed = true;
            foreach (string gone in commands.Keys.Where(k => !now.ContainsKey(k)).ToList()) commands.Remove(gone);
            shown.Clear();
            foreach (KeyValuePair<string, KeyValuePair<Buff, int>> entry in now) shown[entry.Key] = entry.Value;
            if (changed) RefreshBars();
        }

        private static readonly FieldInfo selectedField = typeof(ActionBarSlots).GetField("m_Selected", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Redraws every action bar for the character it shows (the game's own Set), so the command appears or goes.</summary>
        internal static void RefreshBars()
        {
            try
            {
                foreach (ActionBarSlots bar in UnityEngine.Object.FindObjectsOfType<ActionBarSlots>())
                {
                    if (selectedField?.GetValue(bar) is UnitEntityData selected) bar.Set(selected);
                }
            }
            catch (Exception exception)
            {
                Main.Log("Fly command: the bar could not be redrawn: " + exception.Message);
            }
        }

        // --- the click -----------------------------------------------------------------------------------------------------

        private static readonly Dictionary<string, KeyValuePair<float, string>> busyUntil = new Dictionary<string, KeyValuePair<float, string>>(StringComparer.Ordinal);

        private static string Transition(UnitEntityData unit) =>
            unit != null && busyUntil.TryGetValue(unit.UniqueId, out KeyValuePair<float, string> entry) && Time.realtimeSinceStartup < entry.Key ? entry.Value : null;

        /// <summary>The facts a click on the command is decided on.</summary>
        internal static FlyClickState State(FlyCommandSlot slot)
        {
            UnitEntityData unit = slot.Unit;
            string token = FlightApi.SourcedFlightOf(unit);
            bool landing = FlightApi.LandingPending(unit);
            string transition = Transition(unit);
            Buff effect = slot.Effect;
            bool active = !FlyDescent.Descending(unit) && effect != null && ReferenceEquals(FlightSourceRegistry.SpellEffect(unit, effect), effect);
            return new FlyClickState
            {
                FlightActive = FlightApi.Active && FlightApi.Controls != null,
                PartyControllable = FlightInput.PartyControllable(unit),
                Airborne = FlightApi.IsHeldAirborne(unit),
                OnThisEffect = token != null && ReferenceEquals(FlightSourceRegistry.BuffFor(token), effect),
                TransitionPending = landing || transition != null,
                PendingWhat = landing ? "landing" : transition,
                EffectActive = active,
                SecondsLeft = active ? effect.TimeLeft.TotalSeconds : 0,
                LoadRefusal = FlySpellRules.LoadRefusal(FlyLoad.Overloaded(unit)),
                Descending = FlyDescent.Descending(unit),
                SpellName = SpellNameOf(FlySpell.SourceOf(effect)),
            };
        }

        // Sprint 25: the hint names the spell the command flies on.
        private static string SpellNameOf(SpellSource source) =>
            source == null ? "Fly" : SpellSources.IsOverland(source) ? "Overland Flight"
            : source == SpellSources.FlightMass || source == SpellSources.CallOfTheWildMass ? "Mass Fly" : "Fly";

        /// <summary>The quote of the order a click would give now (a takeoff on this effect, or the landing).</summary>
        private static FlightQuote QuoteFor(FlyCommandSlot slot, FlyClickState state) =>
            FlightSourceRegistry.WithPreferred(slot.Effect, () => FlightApi.Quote(slot.Unit, state.Airborne ? (float?)null : Main.TakeoffAltitude));

        /// <summary>What a click would do now: the order, its starting height and its cost (a held press is bound to it).</summary>
        internal static WingsPress Snapshot(FlyCommandSlot slot)
        {
            FlyClickState state = State(slot);
            var shownPress = new WingsPress { Decision = FlyAction.Decide(state, out string _), From = FlightApi.OwnedAltitude(slot.Unit),
                Terms = FlightSourceRegistry.WithPreferred(slot.Effect, () => FlightApi.OrderTerms(slot.Unit)),
                Descent = state.Descending ? MagicalDescent.Refusal : null };
            if (shownPress.Decision != WingsClick.TakeOff && shownPress.Decision != WingsClick.Land) return shownPress;
            FlightQuote quote = QuoteFor(slot, state);
            shownPress.Allowed = quote.Allowed;
            shownPress.Charged = quote.Charged;
            shownPress.CostMetres = quote.CostMetres;
            return shownPress;
        }

        internal static bool Lit(FlyCommandSlot slot) => slot != null && FlightApi.Active && State(slot).OnThisEffect && FlightApi.IsHeldAirborne(slot.Unit);

        /// <summary>The next click's order and cost (or refusal), with the spell's time left.</summary>
        internal static string Hint(FlyCommandSlot slot)
        {
            if (slot == null) return null;
            FlyClickState state = State(slot);
            WingsClick decision = FlyAction.Decide(state, out string _);
            FlightQuote quote = decision == WingsClick.TakeOff || decision == WingsClick.Land ? QuoteFor(slot, state) : default(FlightQuote);
            return FlyAction.Hint(state, quote);
        }

        /// <summary>A click on the command (the slot's own click, or a test through the same path).</summary>
        internal static void Click(FlyCommandSlot slot)
        {
            UnitEntityData unit = slot?.Unit;
            if (!Handles(slot)) return;
            ClicksHandled++;
            if (!WingsActionBar.GestureHolds(slot, () => Snapshot(slot), out string held))
            {
                Report(unit, "HeldChanged", held);
                return;
            }

            FlyClickState state = State(slot);
            WingsClick decision = FlyAction.Decide(state, out string refusal);
            ControlResult result;
            switch (decision)
            {
                case WingsClick.TakeOff:
                    result = FlightSourceRegistry.WithPreferred(slot.Effect, () => FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null));
                    if (result.Accepted) busyUntil[unit.UniqueId] = new KeyValuePair<float, string>(Time.realtimeSinceStartup + WingsActionBar.TransitionSeconds, "taking off");
                    Report(unit, "TakeOff", FlightInput.Describe(result));
                    break;
                case WingsClick.Land:
                    result = FlightApi.ExecuteTo(unit, null, FlightApi.OwnedAltitude(unit), null, toolbarLanding: true);
                    if (result.Accepted) busyUntil[unit.UniqueId] = new KeyValuePair<float, string>(Time.realtimeSinceStartup + WingsActionBar.TransitionSeconds, "landing");
                    Report(unit, "Land", FlightInput.Describe(result));
                    break;
                case WingsClick.Native:
                    break;
                default:
                    Report(unit, decision.ToString(), "Fly: " + refusal + ".");
                    break;
            }
        }

        private static void Report(UnitEntityData unit, string decision, string text)
        {
            LastClick = unit?.CharacterName + "|" + decision + "|" + text;
            FlightInput.ShowMessage(unit?.CharacterName + ": " + text);
        }

        /// <summary>Forgets every shown command and transition (Flight disabled or unloading); the bars are redrawn without it.</summary>
        internal static void CancelAll()
        {
            busyUntil.Clear();
            commands.Clear();
            shown.Clear();
            RefreshBars();
        }
    }
}
