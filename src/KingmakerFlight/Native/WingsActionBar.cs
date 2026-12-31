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
    /// bound to its gesture and to what it showed: if the selection changes before it is released, or the order, the
    /// character's height or the cost the press showed no longer holds (a key took the character off or changed its height
    /// meanwhile), the click that ends it orders nothing.
    /// Granting the feature, loading a character or redrawing the bar never reaches this path: only a click does.
    /// </summary>
    internal static class WingsActionBar
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo clickPrefix = typeof(WingsActionBar).GetMethod(nameof(ClickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo activePostfix = typeof(WingsActionBar).GetMethod(nameof(ActivePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo hoverPostfix = typeof(WingsActionBar).GetMethod(nameof(HoverPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo pointerClickPrefix = typeof(WingsActionBar).GetMethod(nameof(PointerClickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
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
        private static MethodInfo buttonClick;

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
            new KeyValuePair<MethodInfo, HarmonyPatchType>(buttonClick, HarmonyPatchType.Prefix),
        };

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            Type slot = typeof(MechanicActionBarSlotActivableAbility);
            onClick = slot.GetMethod("OnClick", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            isActive = slot.GetMethod("IsActive", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
            // The physical slot's hover (its current binding is read when the hint is drawn), not the bound mechanic slot's.
            onHover = typeof(ActionBarSlot).GetMethod("Hover", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);
            buttonClick = typeof(Kingmaker.UI.Constructor.ButtonPF).GetMethod("OnPointerClick", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            onPointerDown = typeof(Selectable).GetMethod("OnPointerDown", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            onPointerUp = typeof(Selectable).GetMethod("OnPointerUp", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(PointerEventData) }, null);
            slotUpdate = typeof(ActionBarSlot).GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (onClick == null || isActive == null || isActive.ReturnType != typeof(bool) || onHover == null || onPointerDown == null || onPointerUp == null || slotUpdate == null || buttonClick == null)
            {
                lifecycle.Unavailable("not installed: the activatable action bar slot's OnClick, IsActive or OnHover, the UI press or release, the bar slot's Update or Hover, or the button's pointer click was not found (nothing patched)");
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
                harmony.Patch(buttonClick, new HarmonyMethod(pointerClickPrefix), null, null);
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

        // A left press that went down on an action bar slot's button: the button, the pointer, the slot, the character it showed,
        // the selection then, whether the selection changed while it was held, and the frame it was released on (-1 while
        // held). Only that gesture's own pointer click on that button consults it; hotkeys never do.
        private sealed class Press
        {
            public GameObject Button;
            public int PointerId;
            public ActionBarSlot Slot;
            public UnitEntityData Unit;
            public string Selection;
            public bool SelectionChanged;
            public bool PressedOnWings;
            public int ReleasedFrame = -1;

            /// <summary>For a press on a Wings action: the toggle and what the press showed (order, height, cost).</summary>
            public ActivatableAbility Ability;
            public WingsPress Shown;

            /// <summary>For a press on a recipient's Fly command (Sprint 13): that command, bound to its exact effect.</summary>
            public FlyCommandSlot Fly;

            /// <summary>The press touched a flight command of either kind.</summary>
            public bool PressedOnFlight => PressedOnWings || Fly != null;

            /// <summary>
            /// The combined order whose height this press holds, or null: only a press whose click would land that flight from
            /// its own source holds it (Pro's W1 of Sprint 13), and only this press's own end releases that order's hold.
            /// </summary>
            public object Held;

            public bool HeldFlight => Held != null;
        }

        private static Press press;

        // The press whose own pointer click is being dispatched this frame (set by the button's click, read by the slot's).
        private static Press dispatching;
        private static int dispatchingFrame = -1;

        /// <summary>Clicks refused because the order, height or cost changed while a Wings press was held.</summary>
        public static int HeldChangeRefusals { get; private set; }

        /// <summary>What a click on the unit's Wings action would do now: the order, the height it starts from and its cost.</summary>
        private static WingsPress Snapshot(UnitEntityData unit, ActivatableAbility ability) => FlightSourceRegistry.WithWingsOnly(() => SnapshotOnWings(unit, ability));

        private static WingsPress SnapshotOnWings(UnitEntityData unit, ActivatableAbility ability)
        {
            WingsClickState state = State(unit, ability, diagnose: false);
            var shown = new WingsPress { Decision = WingsAction.Decide(state, out string _), From = FlightApi.OwnedAltitude(unit), Terms = FlightApi.OrderTerms(unit),
                Descent = state.Descent };
            if (shown.Decision != WingsClick.TakeOff && shown.Decision != WingsClick.ActivateThenTakeOff && shown.Decision != WingsClick.Land) return shown;
            float? target = state.Airborne ? (float?)null : Main.TakeoffAltitude;
            FlightQuote quote = shown.Decision == WingsClick.ActivateThenTakeOff ? FlightApi.QuoteAssumingSource(unit, target) : FlightApi.Quote(unit, target);
            shown.Allowed = quote.Allowed;
            shown.Charged = quote.Charged;
            shown.CostMetres = quote.CostMetres;
            return shown;
        }

        /// <summary>Clicks refused because the selection changed while a Wings press was held.</summary>
        public static int HeldSelectionRefusals { get; private set; }

        private static string SelectionKey() =>
            string.Join(",", (Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null).Select(u => u.UniqueId) ?? Enumerable.Empty<string>()).ToArray());

        private static void PressPostfix(Selectable __instance, PointerEventData eventData)
        {
            try
            {
                if (eventData == null || eventData.button != PointerEventData.InputButton.Left || __instance == null) return;
                // A new press replaces any earlier one still recorded: that one's hold on a flight's height ends with it.
                Press earlier = press;
                if (earlier != null && earlier.HeldFlight) FlightAim.ReleaseGlide(earlier.Unit, earlier.Held);
                ActionBarSlot slot = __instance.GetComponentInParent<ActionBarSlot>();
                // Every action bar press is recorded (Codex S05-2 round 3: a press on another ability can end on a Wings slot).
                var wings = slot?.MechanicSlot as MechanicActionBarSlotActivableAbility;
                press = slot == null ? null
                    : new Press { Button = __instance.gameObject, PointerId = eventData.pointerId, Slot = slot, Unit = slot.MechanicSlot?.Unit, Selection = SelectionKey(),
                        PressedOnWings = Handles(wings) };
                if (press != null && press.PressedOnWings)
                {
                    press.Ability = wings.ActivatableAbility;
                    // A combined order's height would go on changing while the button is held, and the release would never
                    // match the press (Sprint 08): a press whose click would land the flight holds its height where it is
                    // while the press lasts. Only an accepted landing supersedes the order.
                    // A press abandoned without a click lets the flight go on (review round 3: ending it at the
                    // press changed the order without a click). A press the click would refuse (the Wings on a flight held by
                    // the Fly spell) holds nothing: the order under it goes on (Pro's W1 of Sprint 13).
                    UnitEntityData pressed = wings.Unit;
                    ActivatableAbility ability = wings.ActivatableAbility;
                    Press current = press;
                    current.Shown = HeldPressCapture.Capture(() => Snapshot(pressed, ability), WingsAction.HoldsFlight, () => current.Held = FlightAim.HoldGlide(pressed, "the Wings action"));
                }

                // A press on a recipient's Fly command is bound the same way to the order it showed, and to its exact effect.
                var fly = slot?.MechanicSlot as FlyCommandSlot;
                if (press != null && FlyActionBar.Handles(fly))
                {
                    press.Fly = fly;
                    UnitEntityData pressed = fly.Unit;
                    Press current = press;
                    current.Shown = HeldPressCapture.Capture(() => FlyActionBar.Snapshot(fly), WingsAction.HoldsFlight, () => current.Held = FlightAim.HoldGlide(pressed, "the Fly command"));
                }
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
                if (press == null || eventData == null || eventData.button != PointerEventData.InputButton.Left || eventData.pointerId != press.PointerId) return;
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
                // Released without a click on the button: the flight's height goes on.
                if (current.HeldFlight) FlightAim.ReleaseGlide(current.Unit, current.Held);
                return;
            }

            if (current.ReleasedFrame < 0 && SelectionKey() != current.Selection) current.SelectionChanged = true;
        }

        // The physical button's click, before it dispatches whatever slot it shows now: the click that ends a Wings press
        // made while the selection changed orders nothing at all, whatever the reused button now holds (another character's
        // Wings or any other ability). Never throws; any other click is the game's.
        private static bool PointerClickPrefix(Kingmaker.UI.Constructor.ButtonPF __instance, PointerEventData eventData)
        {
            try
            {
                Press current = press;
                if (current == null || __instance == null || eventData == null || !ReferenceEquals(__instance.gameObject, current.Button) || eventData.pointerId != current.PointerId) return true;
                press = null;
                // The press is over: its hold on the pressed character's flight height ends here, whatever this click then does
                // (a refused or rebound click, another ability's dispatch, or the Wings click that decides; review of S08-B on
                // DESKTOP: a refused changed-selection click once left the hold set after the release).
                if (current.HeldFlight) FlightAim.ReleaseGlide(current.Unit, current.Held);
                UnitEntityData shown = current.Slot?.MechanicSlot?.Unit;
                // A press on a Wings action whose button now holds anything else (another ability of the same character
                // included) is not that press's click either.
                bool rebound = current.PressedOnWings
                    && !ReferenceEquals((current.Slot?.MechanicSlot as MechanicActionBarSlotActivableAbility)?.ActivatableAbility, current.Ability)
                    || current.Fly != null && !ReferenceEquals(current.Slot?.MechanicSlot, current.Fly);
                bool changed = current.SelectionChanged || SelectionKey() != current.Selection || !ReferenceEquals(current.Unit, shown) || rebound;
                // Flight's guard covers a gesture that touched a Wings action at either end; any other changed-selection
                // click is the game's own behaviour.
                bool wings = current.PressedOnFlight || Handles(current.Slot?.MechanicSlot as MechanicActionBarSlotActivableAbility)
                    || FlyActionBar.Handles(current.Slot?.MechanicSlot as FlyCommandSlot);
                if (!changed)
                {
                    // The slot's own click (dispatched by this button now) checks the press against what it showed.
                    if (wings)
                    {
                        dispatching = current;
                        dispatchingFrame = Time.frameCount;
                    }

                    return true;
                }

                if (!wings) return true;
                HeldSelectionRefusals++;
                bool selection = current.SelectionChanged || SelectionKey() != current.Selection || !ReferenceEquals(current.Unit, shown);
                string text = (shown ?? current.Unit)?.CharacterName + ": the " + (selection ? "selection" : "button") + " changed while the " + (current.Fly != null ? "Fly" : "Wings") + " button was held; nothing was done. Click it again.";
                FlightInput.ShowMessage(text);
                LastClick = (shown ?? current.Unit)?.CharacterName + "|" + (selection ? "HeldSelectionChanged" : "HeldSlotChanged") + "|" + text;
                return false;
            }
            catch (Exception)
            {
                return true;
            }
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
                __result = WingsAction.Lit(true, FlightApi.IsHeldAirborne(__instance.Unit) && !FlightApi.FlyingOnSpell(__instance.Unit));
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
                bool lit = WingsAction.Lit(true, FlightApi.IsHeldAirborne(slot.Unit) && !FlightApi.FlyingOnSpell(slot.Unit));
                GameObject mark = __instance.ActiveMark.gameObject;
                if (mark.activeSelf != lit) mark.SetActive(lit);
            }
            catch (Exception)
            {
            }
        }

        // The physical slot's hover (the game names the parameter "state"; run 20261208T231632Z: Harmony matches by name).
        private static void HoverPostfix(ActionBarSlot __instance, bool state)
        {
            try
            {
                if (state) hovered = __instance;
                else if (ReferenceEquals(hovered, __instance)) hovered = null;
            }
            catch (Exception)
            {
            }
        }

        // The hovered physical slot: its current binding is read each frame, so a rebind cannot quote another character.
        private static ActionBarSlot hovered;

        private sealed class PendingTakeoff
        {
            public UnitEntityData Unit;
            public ActivatableAbility Ability;
            public WingsLaunch Launch;
            public float Until;
            public bool RollbackOnly;

            /// <summary>The token of the exact Wings buff this activation applied, once seen (FlightSourceRegistry.TokenFor).</summary>
            public string SourceToken;
            public VerticalMotion Submitted;
        }

        // The exact buff instance the toggle applied (the unit's buff of this source's blueprint), as a source token.
        private static string AppliedToken(PendingTakeoff entry)
        {
            try
            {
                FlightSource source = SourceOf(entry.Ability);
                Kingmaker.UnitLogic.Buffs.Buff buff = entry.Unit?.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b?.Blueprint != null && source != null
                    && string.Equals(b.Blueprint.AssetGuid, source.BuffGuid, StringComparison.OrdinalIgnoreCase));
                return buff == null ? null : FlightSourceRegistry.TokenFor(buff);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Whether the unit is flying on the very buff this activation applied (then the toggle stays on: it powers the flight).
        private static bool FlyingOnOwnActivation(PendingTakeoff entry)
        {
            if (entry.Submitted != null && WingsAction.AfterSubmission(entry.Submitted, entry.SourceToken, true) == WingsActivation.Keep)
                return true;
            if (entry.Unit == null || !FlightApi.IsHeldAirborne(entry.Unit)) return false;
            string token = entry.SourceToken ?? AppliedToken(entry);
            return token != null && string.Equals(FlightApi.SourcedFlightOf(entry.Unit), token, StringComparison.Ordinal);
        }

        private static readonly Dictionary<string, PendingTakeoff> pending = new Dictionary<string, PendingTakeoff>(StringComparer.Ordinal);
        private static readonly Dictionary<string, KeyValuePair<float, string>> busyUntil = new Dictionary<string, KeyValuePair<float, string>>(StringComparer.Ordinal);

        /// <summary>Whether a takeoff not yet submitted is pending on this command list (read only).</summary>
        internal static bool PendingOn(Kingmaker.UnitLogic.Commands.UnitCommands commands) =>
            pending.Values.Any(entry => !entry.RollbackOnly && entry.Submitted == null && entry.Launch.Concerns(commands));

        internal static void Supersede(Kingmaker.UnitLogic.Commands.UnitCommands commands)
        {
            // Mark now, roll back outside the command prefix. Turning a toggle
            // off can itself invoke game code on this same command list.
            foreach (var entry in pending.Values)
                if (!entry.RollbackOnly && entry.Submitted == null && entry.Launch.Claim(commands))
                    entry.RollbackOnly = true;
        }

        /// <summary>Whether a takeoff for the unit waits for Wings the action turned on.</summary>
        internal static bool TakeoffPending(UnitEntityData unit) => unit != null && pending.ContainsKey(unit.UniqueId);

        /// <summary>Whether any Wings-icon takeoff is waiting for its buff.</summary>
        internal static bool AnyTakeoffPending => pending.Count > 0;

        // The transition an accepted order started, with its verb ("taking off" or "landing"), while it lasts; else null.
        private static string Transition(UnitEntityData unit) =>
            unit != null && busyUntil.TryGetValue(unit.UniqueId, out KeyValuePair<float, string> entry) && Time.realtimeSinceStartup < entry.Key ? entry.Value : null;

        private static void MarkTransition(UnitEntityData unit, ControlResult result, string verb)
        {
            if (unit != null && result.Accepted) busyUntil[unit.UniqueId] = new KeyValuePair<float, string>(Time.realtimeSinceStartup + TransitionSeconds, verb);
        }

        /// <summary>The facts the click and the hint are decided on.</summary>
        internal static WingsClickState State(UnitEntityData unit, ActivatableAbility ability, bool diagnose = true) =>
            FlightSourceRegistry.WithWingsOnly(() => StateOnWings(unit, ability, diagnose));

        /// <summary>The refusal of the Wings action on a flight held by the Fly spell (Codex R1-F4).</summary>
        internal const string OnFlySpell = "flying on the Fly spell; land with its own Fly command first";

        private static WingsClickState StateOnWings(UnitEntityData unit, ActivatableAbility ability, bool diagnose)
        {
            bool landing = FlightApi.LandingPending(unit);
            bool waiting = TakeoffPending(unit);
            string transition = Transition(unit);
            var state = new WingsClickState
            {
                FlightActive = FlightApi.Active && FlightApi.Controls != null,
                PartyControllable = FlightInput.PartyControllable(unit),
                Airborne = FlightApi.IsHeldAirborne(unit),
                TransitionPending = waiting || landing || transition != null,
                PendingWhat = waiting ? "taking off" : landing ? "landing" : transition,
                SourceActive = FlightSourceRegistry.ActiveSource(unit) != null,
                ToggleOn = ability != null && ability.IsOn,
                OtherSourceFlight = FlightApi.FlyingOnSpell(unit) ? OnFlySpell : null,
                Descent = FlyDescent.Descending(unit) ? MagicalDescent.Refusal : null,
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
        internal static bool Click(UnitEntityData unit, ActivatableAbility ability) => FlightSourceRegistry.WithWingsOnly(() => ClickOnWings(unit, ability));

        private static bool ClickOnWings(UnitEntityData unit, ActivatableAbility ability)
        {
            if (unit == null || SourceOf(ability) == null) return false;
            // A pointer click is bound to its press: the order, the height and the cost the press showed must still hold
            // (a key can take the character off, or change its height, while the button is held). Hotkeys have no press.
            Press gesture = dispatchingFrame == Time.frameCount ? dispatching : null;
            dispatching = null;
            if (gesture != null && FlightApi.Active && FlightInput.PartyControllable(unit)
                && (!gesture.PressedOnWings || !ReferenceEquals(gesture.Unit, unit) || !ReferenceEquals(gesture.Ability, ability) || !WingsAction.PressStands(gesture.Shown, Snapshot(unit, ability))))
            {
                HeldChangeRefusals++;
                ClicksHandled++;
                // PointerClickPrefix already released this gesture's hold. An
                // outdated click gives no new height instruction.
                string changed = unit.CharacterName + ": " + WingsAction.HeldChanged + ".";
                FlightInput.ShowMessage(changed);
                LastClick = unit.CharacterName + "|HeldActionChanged|" + changed;
                return true;
            }

            // The press matched: the height it held, if any, is released (a landing ends the flight; anything else lets it go
            // on). Only the press that holds an order releases it; a hotkey releases nothing (Pro's W1 of Sprint 13).
            if (gesture != null && gesture.HeldFlight) FlightAim.ReleaseGlide(unit, gesture.Held);
            WingsClickState state = State(unit, ability);
            WingsClick decision = WingsAction.Decide(state, out string refusal);
            string outcome;
            switch (decision)
            {
                case WingsClick.Native:
                    return false;
                case WingsClick.Busy:
                    outcome = unit.CharacterName + ": " + refusal + ".";
                    FlightInput.ShowMessage(outcome);
                    break;
                case WingsClick.Refuse:
                    outcome = unit.CharacterName + ": cannot " + (state.Airborne ? "land" : "takeoff") + ": " + refusal + ".";
                    FlightInput.ShowMessage(outcome);
                    break;
                case WingsClick.Land:
                {
                    // From the height the press showed (a pointer click), so the order's own stale-plan check applies too.
                    ControlResult landed = FlightApi.ExecuteTo(unit, null, gesture != null ? gesture.Shown.From : FlightApi.OwnedAltitude(unit), null, toolbarLanding: true);
                    MarkTransition(unit, landed, "landing");
                    outcome = unit.CharacterName + ": " + FlightInput.Describe(landed);
                    FlightInput.ShowMessage(outcome);
                    break;
                }

                case WingsClick.TakeOff:
                {
                    ControlResult took = FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null);
                    MarkTransition(unit, took, "taking off");
                    outcome = unit.CharacterName + ": " + FlightInput.Describe(took);
                    FlightInput.ShowMessage(outcome);
                    break;
                }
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
                    var entry = new PendingTakeoff { Unit = unit, Ability = ability,
                        Launch = new WingsLaunch(unit.Commands), Until = Time.realtimeSinceStartup + WingsAction.ActivationWaitSeconds };
                    pending[unit.UniqueId] = entry;
                    try
                    {
                        ability.IsOn = true;
                    }
                    catch (Exception exception)
                    {
                        // The toggle failed part-way (it may have applied the buff): never a takeoff on it; roll back now.
                        Rollback(entry);
                        outcome = unit.CharacterName + ": cannot takeoff: the Wings could not be turned on (" + exception.Message + ").";
                        FlightInput.ShowMessage(outcome);
                        break;
                    }

                    entry.SourceToken = AppliedToken(entry);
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
        internal static void Tick() => FlightSourceRegistry.WithWingsOnly(TickOnWings);

        private static void TickOnWings()
        {
            TrackPress();
            if (hovered != null && hovered.gameObject == null) hovered = null;
            if (pending.Count == 0) return;
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                UnitEntityData unit = entry.Unit;
                string key = unit?.UniqueId ?? "";
                if (entry.RollbackOnly)
                {
                    // A rollback that failed earlier is retried until it succeeds or the Wings power a flight.
                    if (unit == null || FlyingOnOwnActivation(entry) || TurnOff(entry)) pending.Remove(key);
                    continue;
                }
                if (entry.Submitted != null)
                {
                    // A paused, accepted order can spend many frames here. Never submit it twice.
                    var action = WingsAction.AfterSubmission(entry.Submitted, entry.SourceToken);
                    if (action == WingsActivation.Keep) pending.Remove(key);
                    else if (action == WingsActivation.RollBack) Rollback(entry);
                    continue;
                }

                string refusal = null;
                try
                {
                    if (!FlightApi.Active) refusal = "flight was disabled";
                    else if (unit == null || unit.Destroyed || !FlightInput.PartyControllable(unit)) refusal = "the character can no longer be controlled";
                    else if (FlightApi.IsHeldAirborne(unit))
                    {
                        // Another command took off meanwhile: on the very buff this activation applied, the Wings power that
                        // flight and stay on; on another source, this activation's unused toggle is turned back off.
                        if (FlyingOnOwnActivation(entry)) pending.Remove(key);
                        else Rollback(entry);
                        LastClick = unit.CharacterName + "|ActivateThenTakeOff|already airborne";
                        continue;
                    }
                    else if (!entry.Ability.IsOn) refusal = "the Wings were turned off";
                    else if (Time.realtimeSinceStartup >= entry.Until) refusal = "the Wings did not become an active flight source in time (" + FlightSourceRegistry.Diagnose(unit) + ")";
                    else if (FlightSourceRegistry.ActiveSource(unit) != null)
                    {
                        if (entry.SourceToken == null) entry.SourceToken = AppliedToken(entry);
                        if (!FlightSourceRegistry.IsActive(unit, entry.SourceToken)) continue;
                        var buff = FlightSourceRegistry.BuffFor(entry.SourceToken);
                        if (buff == null || entry.RollbackOnly || !entry.Launch.Claim(unit.Commands)) continue;
                        ControlResult result = FlightSourceRegistry.WithPreferred(buff, () => FlightApi.ExecuteTo(unit, Main.TakeoffAltitude, null));
                        MarkTransition(unit, result, "taking off");
                        if (result.Accepted && result.Pending) entry.Submitted = FlightAim.VerticalFor(unit);
                        if (FlyingOnOwnActivation(entry)) pending.Remove(key);
                        else if (WingsAction.AfterSubmission(entry.Submitted, entry.SourceToken) == WingsActivation.RollBack) Rollback(entry);
                        FlightInput.ShowMessage(unit.CharacterName + ": " + FlightInput.Describe(result));
                        LastClick = unit.CharacterName + "|ActivateThenTakeOff|" + FlightInput.Describe(result);
                        continue;
                    }
                    else continue;
                }
                catch (Exception exception)
                {
                    refusal = "the takeoff failed: " + exception.Message;
                }

                if (FlyingOnOwnActivation(entry)) pending.Remove(key);
                else Rollback(entry);
                string text = (unit?.CharacterName ?? "Wings") + ": cannot takeoff: " + refusal + ".";
                FlightInput.ShowMessage(text);
                LastClick = (unit?.CharacterName ?? "") + "|ActivateThenTakeOff|" + text;
            }
        }

        // Turns the Wings back off; if that fails the entry is kept as a rollback to retry.
        private static void Rollback(PendingTakeoff entry)
        {
            string key = entry.Unit?.UniqueId ?? "";
            if (TurnOff(entry)) pending.Remove(key);
            else entry.RollbackOnly = true;
        }

        private static bool TurnOff(PendingTakeoff entry)
        {
            try
            {
                string current = AppliedToken(entry);
                if (entry.SourceToken != null && current != null && current != entry.SourceToken) return true;
                if (entry.Ability != null && entry.Ability.IsOn) entry.Ability.IsOn = false;
                return true;
            }
            catch (Exception exception)
            {
                Main.Log("The Wings toggle could not be turned back off: " + exception.Message);
                return false;
            }
        }

        /// <summary>Drops every waiting takeoff (Flight disabled or unloading), turning back off the Wings it turned on.</summary>
        internal static void CancelAll()
        {
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                string key = entry.Unit?.UniqueId ?? "";
                if (FlyingOnOwnActivation(entry)) pending.Remove(key);
                else if (TurnOff(entry)) pending.Remove(key);
                else entry.RollbackOnly = true; // kept, and retried every frame (RetryRollbacks) until it succeeds
            }

            busyUntil.Clear();
            hovered = null;
            press = null;
            dispatching = null;
        }

        /// <summary>Whether a rollback of a toggle this action turned on is still to be made (an unload waits for it).</summary>
        internal static bool RollbackPending => pending.Values.Any(e => e.RollbackOnly);

        /// <summary>While Flight is disabled: retries the rollbacks that failed (no new order is made).</summary>
        internal static void RetryRollbacks()
        {
            foreach (PendingTakeoff entry in pending.Values.ToList())
            {
                string key = entry.Unit?.UniqueId ?? "";
                if (!entry.RollbackOnly) { pending.Remove(key); continue; }
                if (entry.Unit == null || FlyingOnOwnActivation(entry) || TurnOff(entry)) pending.Remove(key);
            }
        }

        private static int hintFrame = -1;
        private static string hintText;

        /// <summary>The hint for the hovered physical slot's current binding (computed once per frame), or null.</summary>
        internal static string HoverHint
        {
            get
            {
                if (hovered == null) return null;
                if (hintFrame != Time.frameCount)
                {
                    hintFrame = Time.frameCount;
                    var bound = hovered.MechanicSlot as MechanicActionBarSlotActivableAbility;
                    var fly = hovered.MechanicSlot as FlyCommandSlot;
                    hintText = Handles(bound) ? Hint(bound.Unit, bound.ActivatableAbility) : FlyActionBar.Handles(fly) ? FlyActionBar.Hint(fly) : null;
                }

                return hintText;
            }
        }

        /// <summary>
        /// For a click on a recipient's Fly command (Sprint 13): whether the pointer gesture that dispatched it (if any) still
        /// stands: pressed on that same command (its exact effect), and showing the same order, height and cost now. A
        /// hotkey or a test has no gesture and stands. <paramref name="held"/> is the refusal when it does not.
        /// </summary>
        internal static bool GestureHolds(FlyCommandSlot slot, Func<WingsPress> now, out string held)
        {
            held = null;
            Press gesture = dispatchingFrame == Time.frameCount ? dispatching : null;
            dispatching = null;
            if (gesture == null) return true;
            if (ReferenceEquals(gesture.Fly, slot) && WingsAction.PressStands(gesture.Shown, now())) return true;
            HeldChangeRefusals++;
            held = "what the Fly button would do changed while it was held; nothing was done. Click it again.";
            return false;
        }

        /// <summary>The hint the last IMGUI pass drew (native tests read it to see what the player saw).</summary>
        public static string LastDrawnHint { get; private set; }

        public static int LastDrawnFrame { get; private set; } = -1;

        /// <summary>The next click's order and cost (or refusal) for a unit's Wings action; the order is quoted only when actionable.</summary>
        internal static string Hint(UnitEntityData unit, ActivatableAbility ability) => FlightSourceRegistry.WithWingsOnly(() => HintOnWings(unit, ability));

        private static string HintOnWings(UnitEntityData unit, ActivatableAbility ability)
        {
            if (unit == null || ability == null) return null;
            WingsClickState state = State(unit, ability);
            WingsClick decision = WingsAction.Decide(state, out string _);
            if (decision != WingsClick.TakeOff && decision != WingsClick.ActivateThenTakeOff && decision != WingsClick.Land) return WingsAction.Hint(state, default(FlightQuote));
            float? target = state.Airborne ? (float?)null : Main.TakeoffAltitude;
            // A takeoff that would first turn the Wings on is quoted with a prospective source, through every other check.
            FlightQuote quote = decision == WingsClick.ActivateThenTakeOff ? FlightApi.QuoteAssumingSource(unit, target) : FlightApi.Quote(unit, target);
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
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                LastDrawnHint = hint;
                LastDrawnFrame = Time.frameCount;
            }
        }
    }
}
