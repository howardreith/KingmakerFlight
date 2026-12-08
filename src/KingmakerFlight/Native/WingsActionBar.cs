using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.ActivatableAbilities;
using KingmakerFlight.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The action bar's Wings icon takes off and lands (Sprint 05). The game's activatable slot
    /// (MechanicActionBarSlotActivableAbility) is patched for the recognized Wings toggles of the player's own characters only
    /// (FlightSources' abilities): its click goes to Flight's decision (<see cref="WingsAction"/>) and the same command path
    /// as the keys, panel and controller (FlightApi.ExecuteTo), its lit state is Flight's airborne state, and hovering it
    /// shows the next click's order and cost beside the game's own tooltip. Any other slot, a character the player does not
    /// control, or Flight disabled keep the game's behaviour. Turning the Wings on for a takeoff is the game's own toggle
    /// (IsOn, which keeps the ability's restrictions); a takeoff that then fails turns them back off unless the character is
    /// flying on them by then, and nothing else is changed. A landing never removes the Wings buff. After each order the
    /// character's icon is busy for a moment, so a double click never takes off and lands at once. A left press on a slot is
    /// bound to its gesture: if the selection changes before it is released, the click that ends it orders nobody.
    /// Granting the feature, loading a character or redrawing the bar never reaches this path: only a click does.
    /// </summary>
    internal static class WingsActionBar
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo clickPrefix = typeof(WingsActionBar).GetMethod(nameof(ClickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo activePostfix = typeof(WingsActionBar).GetMethod(nameof(ActivePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo hoverPostfix = typeof(WingsActionBar).GetMethod(nameof(HoverPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo pressPostfix = typeof(WingsActionBar).GetMethod(nameof(PressPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo releasePostfix = typeof(WingsActionBar).GetMethod(nameof(ReleasePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo slotUpdatePostfix = typeof(WingsActionBar).GetMethod(nameof(SlotUpdatePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo onClick;
        private static MethodInfo isActive;
        private static MethodInfo onHover;
        private static MethodInfo onPointerDown;
        private static MethodInfo onPointerUp;
        private static MethodInfo slotUpdate;

        /// <summary>How long after an order the character's Wings icon stays busy (seconds of real time).</summary>
        internal const float TransitionSeconds = 0.6f;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Wings clicks Flight handled since load (diagnostics and native tests).</summary>
        public static int ClicksHandled { get; private set; }

        /// <summary>The last handled click: "unit|decision|outcome".</summary>
        public static string LastClick { get; private set; }

        private static IEnumerable<KeyValuePair<MethodInfo, HarmonyPatchType>> Targets() => new[]
        {
            new KeyValuePair<MethodInfo, HarmonyPatchType>(onClick, HarmonyPatchType.Prefix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(isActive, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(onHover, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(onPointerDown, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(onPointerUp, HarmonyPatchType.Postfix),
            new KeyValuePair<MethodInfo, HarmonyPatchType>(slotUpdate, HarmonyPatchType.Postfix),
        };

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            Type slot = typeof(MechanicActionBarSlotActivableAbility);
            onClick = slot.GetMethod("OnClick", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            isActive = slot.GetMethod("IsActive", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            onHover = slot.GetMethod("OnHover", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(bool) }, null);
            onPointerDown = typeof(Selectable).GetMethod("OnPointerDown", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            onPointerUp = typeof(Selectable).GetMethod("OnPointerUp", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            slotUpdate = typeof(ActionBarSlot).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (onClick == null || isActive == null || isActive.ReturnType != typeof(bool) || onHover == null || onPointerDown == null || onPointerUp == null || slotUpdate == null)
            {
                lifecycle.Unavailable("not installed: the activatable action bar slot's OnClick, IsActive or OnHover, the UI press or release, or the bar slot's Update was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(onClick, new HarmonyMethod(clickPrefix), null, null);
                harmony.Patch(isActive, null, new HarmonyMethod(activePostfix), null);
                harmony.Patch(onHover, null, new HarmonyMethod(hoverPostfix), null);
                harmony.Patch(onPointerDown, null, new HarmonyMethod(pressPostfix), null);
                harmony.Patch(onPointerUp, null, new HarmonyMethod(releasePostfix), null);
                harmony.Patch(slotUpdate, null, new HarmonyMethod(slotUpdatePostfix), null);
                bool listed = Targets().All(t => Owned(t.Key, t.Value));
                lifecycle.Installed(listed, "click prefix, lit-state, hover, UI press/release and bar-slot mark postfixes installed" + (listed ? "" : " (not all listed)"));
            }
            catch (Exception exception)
            {
                // A failure part-way leaves no patch of Flight's behind (the click would otherwise be Flight's while the
                // action reports itself unavailable).
                UnpatchEach();
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        // Each removal is attempted on its own; removal is confirmed only when none of Flight's patches remains.
        internal static bool Remove() => lifecycle.TryRemove(UnpatchEach, () => Targets().Any(t => Owned(t.Key, t.Value)));

        private static void UnpatchEach()
        {
            if (harmony == null) return;
            foreach (KeyValuePair<MethodInfo, HarmonyPatchType> target in Targets())
            {
                try { if (target.Key != null) harmony.Unpatch(target.Key, target.Value, harmony.Id); }
                catch (Exception exception) { Main.Log("Wings action: a patch could not be removed: " + exception.Message); }
            }
        }

        private static bool Owned(MethodInfo method, HarmonyPatchType type)
        {
            if (harmony == null || method == null) return false;
            Patches info = harmony.GetPatchInfo(method);
            if (info == null) return false;
            return (type == HarmonyPatchType.Prefix ? info.Prefixes : info.Postfixes).Any(p => p.owner == harmony.Id);
        }

        /// <summary>The recognized source a Wings toggle belongs to, or null for any other activatable ability.</summary>
        internal static FlightSource SourceOf(ActivatableAbility ability)
        {
            string guid = ability?.Blueprint?.AssetGuid;
            return guid == null ? null : FlightSources.Supported.FirstOrDefault(s => s.AbilityGuid != null && string.Equals(s.AbilityGuid, guid, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Whether Flight handles this slot: a recognized Wings toggle of a character the player controls, Flight enabled.</summary>
        private static bool Handles(MechanicActionBarSlotActivableAbility slot) =>
            slot != null && FlightApi.Active && SourceOf(slot.ActivatableAbility) != null && FlightInput.PartyControllable(slot.Unit);

        // --- the press gesture ------------------------------------------------------------------------------------------

        // The left press on an action bar slot: the slot, the character it showed, the selection then, whether the selection
        // changed while it was held, and the frame it was released on (-1 while held). Used only by the click that ends it.
        private sealed class Press
        {
            public ActionBarSlot Slot;
            public UnitEntityData Unit;
            public string Selection;
            public bool SelectionChanged;
            public int ReleasedFrame = -1;
        }

        private static Press press;

        /// <summary>Wings clicks refused because the selection changed while the press was held.</summary>
        public static int HeldSelectionRefusals { get; private set; }

        private static string SelectionKey() =>
            string.Join(",", (Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null).Select(u => u.UniqueId) ?? Enumerable.Empty<string>()).ToArray());

        private static void PressPostfix(Selectable __instance, PointerEventData eventData)
        {
            try
            {
                if (eventData == null || eventData.button != PointerEventData.InputButton.Left || __instance == null) return;
                ActionBarSlot slot = __instance.GetComponentInParent<ActionBarSlot>();
                press = slot == null ? null : new Press { Slot = slot, Unit = slot.MechanicSlot?.Unit, Selection = SelectionKey() };
            }
            catch (Exception)
            {
                press = null;
            }
        }

        private static void ReleasePostfix(Selectable __instance, PointerEventData eventData)
        {
            try
            {
                if (press == null || eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
                press.ReleasedFrame = Time.frameCount;
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Per frame: a held press notes any selection change; a press released on an earlier frame is forgotten.</summary>
        private static void TrackPress()
        {
            Press current = press;
            if (current == null) return;
            if (current.ReleasedFrame >= 0 && current.ReleasedFrame < Time.frameCount)
            {
                press = null;
                return;
            }

            if (current.ReleasedFrame < 0 && SelectionKey() != current.Selection) current.SelectionChanged = true;
        }

        /// <summary>
        /// Why the click that ends a press on this slot must order nobody (the selection changed while it was held), or null
        /// (no press on this slot released this frame: a hotkey, or an unchanged press). The press is consumed either way.
        /// </summary>
        private static string HeldPressRefusal(MechanicActionBarSlotActivableAbility slot)
        {
            Press current = press;
            if (current == null || current.ReleasedFrame != Time.frameCount || current.Slot == null || !ReferenceEquals(current.Slot.MechanicSlot, slot)) return null;
            press = null;
            bool changed = current.SelectionChanged || SelectionKey() != current.Selection || !ReferenceEquals(current.Unit, slot.Unit);
            return changed ? "the selection changed while the Wings button was held; nothing was done. Click it again" : null;
        }

        // --- the click ----------------------------------------------------------------------------------------------------

        // The game's click: false skips the game's toggle (Flight handled it). A click Flight has claimed is consumed even if
        // carrying it out throws; anything else falls back to the game's toggle.
        private static bool ClickPrefix(MechanicActionBarSlotActivableAbility __instance)
        {
            bool claimed = false;
            try
            {
                if (!Handles(__instance)) return true;
                claimed = true;
                string held = HeldPressRefusal(__instance);
                if (held != null)
                {
                    HeldSelectionRefusals++;
                    string text = __instance.Unit?.CharacterName + ": " + held + ".";
                    FlightInput.ShowMessage(text);
                    LastClick = __instance.Unit?.CharacterName + "|HeldSelectionChanged|" + text;
                    return false;
                }

                return !Click(__instance.Unit, __instance.ActivatableAbility);
            }
            catch (Exception exception)
            {
                Main.Log("Wings action failed: " + exception.Message);
                return !claimed;
            }
        }

        private static void ActivePostfix(MechanicActionBarSlotActivableAbility __instance, ref bool __result)
        {
            try
            {
                if (!Handles(__instance)) return;
                __result = WingsAction.Lit(true, FlightApi.IsHeldAirborne(__instance.Unit));
            }
            catch (Exception)
            {
            }
        }

        // The bar slot draws its animated "on" mark from the toggle itself, not from IsActive (run 20261208T233751Z: the mark
        // showed grounded and airborne alike). After the game's own update, a handled Wings slot shows it exactly while
        // Flight holds the character airborne.
        private static void SlotUpdatePostfix(ActionBarSlot __instance)
        {
            try
            {
                var slot = __instance?.MechanicSlot as MechanicActionBarSlotActivableAbility;
                if (!Handles(slot) || __instance.ActiveMark == null) return;
                bool lit = WingsAction.Lit(true, FlightApi.IsHeldAirborne(slot.Unit));
                GameObject mark = __instance.ActiveMark.gameObject;
                if (mark.activeSelf != lit) mark.SetActive(lit);
            }
            catch (Exception)
            {
            }
        }

        // The game names OnHover's parameter "state" (run 20261208T231632Z: Harmony matches it by name).
        private static void HoverPostfix(MechanicActionBarSlotActivableAbility __instance, bool state)
        {
            try
            {
                if (state && Handles(__instance)) hovered = __instance;
                else if (ReferenceEquals(hovered, __instance)) hovered = null;
            }
            catch (Exception)
            {
            }
        }

        // The hovered slot object itself (its binding is read when the hint is drawn, so a rebind cannot quote another unit).
        private static MechanicActionBarSlotActivableAbility hovered;

        private sealed class PendingTakeoff
        {
            public UnitEntityData Unit;
            public ActivatableAbility Ability;
            public float Until;
        }

        private static readonly Dictionary<string, PendingTakeoff> pending = new Dictionary<string, PendingTakeoff>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> busyUntil = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>Whether a takeoff for the unit waits for Wings the action turned on.</summary>
        internal static bool TakeoffPending(UnitEntityData unit) => unit != null && pending.ContainsKey(unit.UniqueId);

        private static bool InTransition(UnitEntityData unit) =>
            unit != null && busyUntil.TryGetValue(unit.UniqueId, out float until) && Time.realtimeSinceStartup < until;

        private static void MarkTransition(UnitEntityData unit)
        {
            if (unit != null) busyUntil[unit.UniqueId] = Time.realtimeSinceStartup + TransitionSeconds;
        }

        /// <summary>The facts the click and the hint are decided on.</summary>
        internal static WingsClickState State(UnitEntityData unit, ActivatableAbility ability, bool diagnose = true)
        {
            bool landing = FlightApi.LandingPending(unit);
            bool waiting = TakeoffPending(unit);
            bool transition = InTransition(unit);
            var state = new WingsClickState
            {
                FlightActive = FlightApi.Active && FlightApi.Controls != null,
                PartyControllable = FlightInput.PartyControllable(unit),
                Airborne = FlightApi.IsHeldAirborne(unit),
                TransitionPending = waiting || landing || transition,
                PendingWhat = waiting ? "taking off" : landing ? "landing" : transition ? (FlightApi.IsHeldAirborne(unit) ? "taking off" : "landing") : null,
                SourceActive = FlightSourceRegistry.ActiveSource(unit) != null,
                ToggleOn = ability != null && ability.IsOn,
            };
            if (ability != null && !ability.IsOn && !ability.IsAvailable)
                state.ToggleUnavailable = !ability.IsAvailableByResources ? "it has no uses left" : "its requirements are not met";
            if (diagnose && state.ToggleOn && !state.SourceActive) state.SourceProblem = FlightSourceRegistry.Diagnose(unit);
            return state;
        }

        /// <summary>
        /// A click on the unit's Wings action: true when Flight handled it (the game's toggle must not run), false for the
        /// game's own behaviour. Every order goes through FlightApi.ExecuteTo, the panel's and controller's command path.
        /// </summary>
        internal static bool Click(UnitEntityData unit, ActivatableAbility ability)
        {
            if (unit == null || SourceOf(ability) == null) return false;
            WingsClickState state = State(unit, ability);
            WingsClick decision = WingsAction.Decide(state, out string refusal);
            string outcome;
            switch (decision)
            {
                case WingsClick.Native:
                    return false;
                case WingsClick.Busy:
                case WingsClick.Refuse:
                    outcome = unit.CharacterName + ": cannot " + (state.Airborne ? "land" : "takeoff") + ": " + refusal + ".";
                    FlightInput.ShowMessage(outcome);
                    break;
                case WingsClick.Land:
                    outcome = unit.CharacterName + ": " + FlightInput.Describe(FlightApi.ExecuteTo(unit, null, FlightApi.OwnedAltitude(unit)));
                    MarkTransition(unit);
                    FlightInput.ShowMessage(outcome);
                    break;
                case WingsClick.TakeOff:
                    outcome = unit.CharacterName + ": " + FlightInput.Describe(FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null));
                    MarkTransition(unit);
                    FlightInput.ShowMessage(outcome);
                    break;
                default:
                {
                    // Preflight with a prospective source: a takeoff the movement, turn or place refuses anyway never turns the
                    // Wings on.
                    FlightQuote preflight = FlightApi.QuoteAssumingSource(unit, Main.TakeoffAltitude);
                    if (!preflight.Allowed)
                    {
                        outcome = unit.CharacterName + ": cannot takeoff: " + preflight.Refusal + ".";
                        FlightInput.ShowMessage(outcome);
                        break;
                    }

                    // The rollback is registered before the toggle changes, so an exception from here on still turns it back.
                    pending[unit.UniqueId] = new PendingTakeoff { Unit = unit, Ability = ability, Until = Time.realtimeSinceStartup + WingsAction.ActivationWaitSeconds };
                    MarkTransition(unit);
                    ability.IsOn = true;
                    outcome = unit.CharacterName + ": turning the Wings on to take off...";
                    FlightInput.ShowMessage(outcome);
                    Tick();
                    break;
                }
            }

            ClicksHandled++;
            LastClick = unit.CharacterName + "|" + decision + "|" + outcome;
            return true;
        }

        /// <summary>Per frame: the press gesture, and a takeoff waiting for its Wings (proceeds once they count, else refused).</summary>
        internal static void Tick()
        {
            TrackPress();
            if (hovered != null && !Handles(hovered)) hovered = null;
            if (pending.Count == 0) return;
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                UnitEntityData unit = entry.Unit;
                string refusal = null;
                try
                {
                    if (!FlightApi.Active) refusal = "flight was disabled";
                    else if (unit == null || unit.Destroyed || !FlightInput.PartyControllable(unit)) refusal = "the character can no longer be controlled";
                    else if (FlightApi.IsHeldAirborne(unit))
                    {
                        // Another command took off on these Wings meanwhile: the Wings now power that flight and stay on.
                        pending.Remove(unit.UniqueId);
                        LastClick = unit.CharacterName + "|ActivateThenTakeOff|already airborne";
                        continue;
                    }
                    else if (!entry.Ability.IsOn) refusal = "the Wings were turned off";
                    else if (FlightSourceRegistry.ActiveSource(unit) != null)
                    {
                        ControlResult result = FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null);
                        pending.Remove(unit.UniqueId);
                        MarkTransition(unit);
                        if (!result.Accepted && !FlightApi.IsHeldAirborne(unit)) TurnOff(entry); // roll back only what this action changed
                        FlightInput.ShowMessage(unit.CharacterName + ": " + FlightInput.Describe(result));
                        LastClick = unit.CharacterName + "|ActivateThenTakeOff|" + FlightInput.Describe(result);
                        continue;
                    }
                    else if (Time.realtimeSinceStartup >= entry.Until) refusal = "the Wings did not become an active flight source (" + FlightSourceRegistry.Diagnose(unit) + ")";
                    else continue;
                }
                catch (Exception exception)
                {
                    refusal = "the takeoff failed: " + exception.Message;
                }

                pending.Remove(entry.Unit?.UniqueId ?? "");
                if (unit == null || !FlightApi.IsHeldAirborne(unit)) TurnOff(entry);
                string text = (unit?.CharacterName ?? "Wings") + ": cannot takeoff: " + refusal + ".";
                FlightInput.ShowMessage(text);
                LastClick = (unit?.CharacterName ?? "") + "|ActivateThenTakeOff|" + text;
            }
        }

        private static void TurnOff(PendingTakeoff entry)
        {
            try { if (entry.Ability != null && entry.Ability.IsOn) entry.Ability.IsOn = false; }
            catch (Exception exception) { Main.Log("The Wings toggle could not be turned back off: " + exception.Message); }
        }

        /// <summary>Drops every waiting takeoff (Flight disabled or unloading), turning back off the Wings it turned on.</summary>
        internal static void CancelAll()
        {
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                if (entry.Unit == null || !FlightApi.IsHeldAirborne(entry.Unit)) TurnOff(entry);
            }

            pending.Clear();
            busyUntil.Clear();
            hovered = null;
            press = null;
        }

        private static int hintFrame = -1;
        private static string hintText;

        /// <summary>The hint the hovered Wings icon shows now (computed once per frame), or null when none is hovered.</summary>
        internal static string HoverHint
        {
            get
            {
                if (hovered == null) return null;
                if (hintFrame != Time.frameCount)
                {
                    hintFrame = Time.frameCount;
                    hintText = Handles(hovered) ? Hint(hovered.Unit, hovered.ActivatableAbility) : null;
                }

                return hintText;
            }
        }

        /// <summary>The next click's order and cost (or refusal) for a unit's Wings action.</summary>
        internal static string Hint(UnitEntityData unit, ActivatableAbility ability)
        {
            if (unit == null || ability == null) return null;
            WingsClickState state = State(unit, ability);
            float? target = state.Airborne ? (float?)null : Main.TakeoffAltitude;
            // A takeoff that would first turn the Wings on is quoted with a prospective source, through every other check.
            FlightQuote quote = !state.Airborne && !state.SourceActive && !state.ToggleOn ? FlightApi.QuoteAssumingSource(unit, target) : FlightApi.Quote(unit, target);
            return WingsAction.Hint(state, quote);
        }

        private static GUIStyle style;

        /// <summary>Draws the hovered Wings icon's hint above the pointer (IMGUI, beside the game's own tooltip).</summary>
        internal static void Draw()
        {
            string hint = HoverHint;
            if (hint == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft, fontSize = 14 };
                style.normal.textColor = Color.white;
            }

            var content = new GUIContent("Flight: " + hint);
            float width = 340f;
            float height = style.CalcHeight(content, width) + 6f;
            Vector3 mouse = Input.mousePosition;
            float x = Mathf.Clamp(mouse.x - width / 2f, 4f, Screen.width - width - 4f);
            float y = Mathf.Clamp(Screen.height - mouse.y - height - 40f, 4f, Screen.height - height - 4f);
            GUI.Box(new Rect(x, y, width, height), content, style);
        }
    }
}
