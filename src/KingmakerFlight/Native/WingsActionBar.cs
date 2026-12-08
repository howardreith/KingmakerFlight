using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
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
    /// (MechanicActionBarSlotActivableAbility) is patched for the recognized Wings toggles only (FlightSources' abilities):
    /// its click goes to Flight's decision (<see cref="WingsAction"/>) and the same command path as the keys, panel and
    /// controller (FlightApi.ExecuteTo), its lit state is Flight's airborne state, and hovering it shows the next click's
    /// order and cost beside the game's own tooltip. A slot of any other ability, a unit the player does not control, or
    /// Flight disabled keep the game's behaviour. Turning the Wings on for a takeoff is the game's own toggle (IsOn, which
    /// keeps the ability's restrictions); a takeoff that then fails turns them back off, and nothing else is changed. A
    /// landing never removes the Wings buff. Granting the feature, loading a character or redrawing the bar never reaches
    /// this path: only a click does.
    /// </summary>
    internal static class WingsActionBar
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo clickPrefix = typeof(WingsActionBar).GetMethod(nameof(ClickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo activePostfix = typeof(WingsActionBar).GetMethod(nameof(ActivePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo hoverPostfix = typeof(WingsActionBar).GetMethod(nameof(HoverPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo pressPostfix = typeof(WingsActionBar).GetMethod(nameof(PressPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo onClick;
        private static MethodInfo isActive;
        private static MethodInfo onHover;
        private static MethodInfo onPointerDown;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>Wings clicks Flight handled since load (diagnostics and native tests).</summary>
        public static int ClicksHandled { get; private set; }

        /// <summary>The last handled click: "unit|decision|outcome".</summary>
        public static string LastClick { get; private set; }

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            Type slot = typeof(MechanicActionBarSlotActivableAbility);
            onClick = slot.GetMethod("OnClick", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            isActive = slot.GetMethod("IsActive", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            onHover = slot.GetMethod("OnHover", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(bool) }, null);
            onPointerDown = typeof(Selectable).GetMethod("OnPointerDown", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            if (onClick == null || isActive == null || isActive.ReturnType != typeof(bool) || onHover == null || onPointerDown == null)
            {
                lifecycle.Unavailable("not installed: the activatable action bar slot's OnClick, IsActive or OnHover, or the UI press, was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(onClick, new HarmonyMethod(clickPrefix), null, null);
                harmony.Patch(isActive, null, new HarmonyMethod(activePostfix), null);
                harmony.Patch(onHover, null, new HarmonyMethod(hoverPostfix), null);
                harmony.Patch(onPointerDown, null, new HarmonyMethod(pressPostfix), null);
                bool listed = OwnPatchesPresent();
                lifecycle.Installed(listed, "click prefix, lit-state and hover postfixes installed on the activatable action bar slot" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                // A failure part-way leaves no patch of Flight's behind (the click would otherwise be Flight's while the
                // action reports itself unavailable).
                foreach (MethodInfo method in new[] { onClick, isActive, onHover, onPointerDown })
                {
                    try { if (method != null) harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id); }
                    catch (Exception) { }
                }

                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() =>
            lifecycle.TryRemove(() =>
            {
                harmony.Unpatch(onClick, HarmonyPatchType.Prefix, harmony.Id);
                harmony.Unpatch(isActive, HarmonyPatchType.Postfix, harmony.Id);
                harmony.Unpatch(onHover, HarmonyPatchType.Postfix, harmony.Id);
                harmony.Unpatch(onPointerDown, HarmonyPatchType.Postfix, harmony.Id);
            }, OwnPatchesPresent);

        private static bool OwnPatchesPresent()
        {
            if (harmony == null || onClick == null) return false;
            Patches click = harmony.GetPatchInfo(onClick), active = harmony.GetPatchInfo(isActive), hover = harmony.GetPatchInfo(onHover), press = harmony.GetPatchInfo(onPointerDown);
            return click != null && click.Prefixes.Any(p => p.owner == harmony.Id) && active != null && active.Postfixes.Any(p => p.owner == harmony.Id)
                && hover != null && hover.Postfixes.Any(p => p.owner == harmony.Id) && press != null && press.Postfixes.Any(p => p.owner == harmony.Id);
        }

        /// <summary>The recognized source a Wings toggle belongs to, or null for any other activatable ability.</summary>
        internal static FlightSource SourceOf(ActivatableAbility ability)
        {
            string guid = ability?.Blueprint?.AssetGuid;
            return guid == null ? null : FlightSources.Supported.FirstOrDefault(s => s.AbilityGuid != null && string.Equals(s.AbilityGuid, guid, StringComparison.OrdinalIgnoreCase));
        }

        // The action bar slot a left mouse press went down on, and the character it showed then. The bar redraws for a new
        // selection under a held press, so the click that ends it can land on another character's slot.
        private static ActionBarSlot pressedSlot;
        private static UnitEntityData pressedUnit;

        /// <summary>Wings clicks refused because the selection changed while the press was held.</summary>
        public static int HeldSelectionRefusals { get; private set; }

        // Any UI press: recorded only when it goes down on an action bar slot (left button). Never throws.
        private static void PressPostfix(Selectable __instance, PointerEventData eventData)
        {
            try
            {
                if (eventData == null || eventData.button != PointerEventData.InputButton.Left || __instance == null) return;
                ActionBarSlot slot = __instance.GetComponentInParent<ActionBarSlot>();
                if (slot == null) return;
                pressedSlot = slot;
                pressedUnit = slot.MechanicSlot?.Unit;
            }
            catch (Exception)
            {
            }
        }

        // The game's click: false skips the game's toggle (Flight handled it). Never throws; on error the game's toggle runs.
        private static bool ClickPrefix(MechanicActionBarSlotActivableAbility __instance)
        {
            try
            {
                // A press that went down on this slot while it showed another character: the selection changed under the
                // held button, so the click acts on nobody (Wings slots only; any other slot keeps the game's behaviour).
                if (pressedSlot != null && ReferenceEquals(pressedSlot.MechanicSlot, __instance))
                {
                    UnitEntityData pressed = pressedUnit;
                    pressedSlot = null;
                    pressedUnit = null;
                    if (pressed != null && !ReferenceEquals(pressed, __instance.Unit) && SourceOf(__instance.ActivatableAbility) != null && FlightApi.Active)
                    {
                        HeldSelectionRefusals++;
                        string text = __instance.Unit?.CharacterName + ": the selection changed while the Wings button was held; nothing was done. Click it again.";
                        FlightInput.ShowMessage(text);
                        LastClick = __instance.Unit?.CharacterName + "|HeldSelectionChanged|" + text;
                        return false;
                    }
                }

                return !Click(__instance?.Unit, __instance?.ActivatableAbility);
            }
            catch (Exception exception)
            {
                Main.Log("Wings action failed: " + exception.Message);
                return true;
            }
        }

        private static void ActivePostfix(MechanicActionBarSlotActivableAbility __instance, ref bool __result)
        {
            try
            {
                if (SourceOf(__instance?.ActivatableAbility) == null || !FlightApi.Active) return;
                __result = WingsAction.Lit(true, FlightApi.IsHeldAirborne(__instance.Unit));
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
                if (SourceOf(__instance?.ActivatableAbility) == null) return;
                if (state)
                {
                    hoveredUnit = __instance.Unit;
                    hoveredAbility = __instance.ActivatableAbility;
                }
                else if (ReferenceEquals(hoveredAbility, __instance.ActivatableAbility))
                {
                    hoveredUnit = null;
                    hoveredAbility = null;
                }
            }
            catch (Exception)
            {
            }
        }

        private static UnitEntityData hoveredUnit;
        private static ActivatableAbility hoveredAbility;

        private sealed class PendingTakeoff
        {
            public UnitEntityData Unit;
            public ActivatableAbility Ability;
            public float Until;
        }

        private static readonly Dictionary<string, PendingTakeoff> pending = new Dictionary<string, PendingTakeoff>(StringComparer.Ordinal);

        /// <summary>Whether a takeoff for the unit waits for Wings the action turned on.</summary>
        internal static bool TakeoffPending(UnitEntityData unit) => unit != null && pending.ContainsKey(unit.UniqueId);

        /// <summary>The facts the click and the hint are decided on.</summary>
        internal static WingsClickState State(UnitEntityData unit, ActivatableAbility ability)
        {
            bool landing = FlightApi.LandingPending(unit);
            bool active = FlightApi.Active && FlightApi.Controls != null;
            var state = new WingsClickState
            {
                FlightActive = active,
                PartyControllable = FlightInput.PartyControllable(unit),
                Airborne = FlightApi.IsHeldAirborne(unit),
                TransitionPending = TakeoffPending(unit) || landing,
                PendingWhat = TakeoffPending(unit) ? "taking off" : landing ? "landing" : null,
                SourceActive = FlightSourceRegistry.ActiveSource(unit) != null,
                ToggleOn = ability != null && ability.IsOn,
            };
            if (ability != null && !ability.IsOn && !ability.IsAvailable)
                state.ToggleUnavailable = !ability.IsAvailableByResources ? "it has no uses left" : "its requirements are not met";
            if (state.ToggleOn && !state.SourceActive) state.SourceProblem = FlightApi.SourceDiagnosis(unit);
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
                    FlightInput.ShowMessage(outcome);
                    break;
                case WingsClick.TakeOff:
                    outcome = unit.CharacterName + ": " + FlightInput.Describe(FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null));
                    FlightInput.ShowMessage(outcome);
                    break;
                default:
                    // The game's own toggle turns the Wings on (its restrictions were checked above); the takeoff follows once
                    // Flight recognizes them, or is refused (and the toggle turned back off) after the wait.
                    ability.IsOn = true;
                    pending[unit.UniqueId] = new PendingTakeoff { Unit = unit, Ability = ability, Until = Time.realtimeSinceStartup + WingsAction.ActivationWaitSeconds };
                    outcome = unit.CharacterName + ": turning the Wings on to take off...";
                    FlightInput.ShowMessage(outcome);
                    Tick();
                    break;
            }

            ClicksHandled++;
            LastClick = unit.CharacterName + "|" + decision + "|" + outcome;
            return true;
        }

        /// <summary>Per frame: a takeoff waiting for its Wings proceeds once they count, or is refused after the wait.</summary>
        internal static void Tick()
        {
            if (pending.Count == 0) return;
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                UnitEntityData unit = entry.Unit;
                string refusal = null;
                if (!FlightApi.Active) refusal = "flight was disabled";
                else if (unit == null || unit.Destroyed || !FlightInput.PartyControllable(unit)) refusal = "the character can no longer be controlled";
                else if (!entry.Ability.IsOn) refusal = "the Wings were turned off";
                else if (FlightSourceRegistry.ActiveSource(unit) != null)
                {
                    pending.Remove(unit.UniqueId);
                    ControlResult result = FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null);
                    if (!result.Accepted) entry.Ability.IsOn = false; // roll back only what this action changed
                    FlightInput.ShowMessage(unit.CharacterName + ": " + FlightInput.Describe(result));
                    LastClick = unit.CharacterName + "|ActivateThenTakeOff|" + FlightInput.Describe(result);
                    continue;
                }
                else if (Time.realtimeSinceStartup >= entry.Until) refusal = "the Wings did not become an active flight source (" + FlightApi.SourceDiagnosis(unit) + ")";
                else continue;

                pending.Remove(entry.Unit?.UniqueId ?? "");
                try { if (entry.Ability.IsOn) entry.Ability.IsOn = false; }
                catch (Exception exception) { Main.Log("The Wings toggle could not be turned back off: " + exception.Message); }
                string text = (unit?.CharacterName ?? "Wings") + ": cannot takeoff: " + refusal + ".";
                FlightInput.ShowMessage(text);
                LastClick = (unit?.CharacterName ?? "") + "|ActivateThenTakeOff|" + text;
            }
        }

        /// <summary>Drops every waiting takeoff (Flight disabled or unloading), turning back off the Wings it turned on.</summary>
        internal static void CancelAll()
        {
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                try { if (entry.Ability != null && entry.Ability.IsOn) entry.Ability.IsOn = false; }
                catch (Exception exception) { Main.Log("The Wings toggle could not be turned back off: " + exception.Message); }
            }

            pending.Clear();
            hoveredUnit = null;
            hoveredAbility = null;
            pressedSlot = null;
            pressedUnit = null;
        }

        /// <summary>The hint the hovered Wings icon shows now, or null when none is hovered.</summary>
        internal static string HoverHint => hoveredAbility == null ? null : Hint(hoveredUnit, hoveredAbility);

        /// <summary>The next click's order and cost (or refusal) for a unit's Wings action.</summary>
        internal static string Hint(UnitEntityData unit, ActivatableAbility ability)
        {
            if (unit == null || ability == null) return null;
            WingsClickState state = State(unit, ability);
            FlightQuote quote = FlightApi.Quote(unit, state.Airborne ? (float?)null : Main.TakeoffAltitude);
            // A takeoff that would first turn the Wings on cannot be quoted for a source that is not there yet: its cost is
            // the ordinary takeoff's (the source refusal is the reason it would wait for).
            if (!state.Airborne && !state.SourceActive && quote.Refusal == FlightControls.NoSource) quote.Refusal = null;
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
