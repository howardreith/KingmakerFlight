using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The flight panel: gamepad flight mode's overlay, shown only while that mode is open, and a diagnostic option (off
    /// by default) whatever the input (<see cref="PanelDisplay"/>). Ordinary mouse-and-keyboard play has no panel, and
    /// neither has controller play with flight mode closed: the panel is not built until an open flight mode or the
    /// diagnostic option first asks for it, and once hidden it is inactive (its objects stay in the scene, deactivated,
    /// until Flight unloads). Where it is shown, it is for the selected party character that has active Wings or is
    /// flying, says so, and offers the whole flight order:
    /// <list type="bullet">
    /// <item>Higher and Lower choose a height (from the ground, Higher plans the takeoff);</item>
    /// <item>the panel shows what confirming would do and what it costs (free out of combat; movement on the character's
    /// own turn in turn-based combat), or why it would be refused, from the same decision the order itself uses
    /// (<see cref="FlightApi.Quote"/>);</item>
    /// <item>Confirm carries the order out; Cancel discards it and changes nothing;</item>
    /// <item>Land, with its own cost shown, lands the character.</item>
    /// </list>
    /// The panel is a UGUI canvas: the game's event system treats a click on it as a click on its interface, not on the
    /// world. The keys (PageUp, PageDown, End) keep working as before; the panel and the keys reach the same controls.
    /// </summary>
    internal static class FlightPanel
    {
        private const float Width = 360f;
        private const float RowHeight = 24f;
        private const float TallRowHeight = 42f;

        /// <summary>The maneuverability pilot's row: four lines (the turn's need and a planned climb's check).</summary>
        private const float PilotRowHeight = 76f;

        private static Text pilot;

        // The acting turn the pending plan was made in.
        private static object planTurn;

        /// <summary>Plans dropped because the acting turn changed (not the selection), and whose (diagnostics for tests).</summary>
        internal static int PlansDroppedAtTurn { get; private set; }

        internal static string LastPlanDroppedFor { get; private set; }

        // Where the pilot row starts, and the panel's height with it shown.
        private static float pilotTop, fullHeight;

        private static string climbNote;

        // The plan the panel drew as an allowed order (its unit, the height it starts from, its target) and the frame it was
        // first drawn so: under the pilot, Confirm carries out only a plan on screen as allowed on an earlier frame (a
        // direction and Confirm in one controller poll, or a refusal that became affordable on the confirming frame, only
        // show it: owner review of candidate 3).
        private static string shownPlanUnit;
        private static float? shownPlanFrom;
        private static float? shownPlanTarget;
        private static string shownPlanTerms;
        private static int shownPlanAllowedSince = int.MaxValue;

        /// <summary>Confirmations under the pilot of a plan not yet on screen as allowed: only shown, nothing carried out.</summary>
        internal static int UnseenConfirmations;

        /// <summary>Confirmations refused because the plan's terms changed since it was shown (Codex R1-F3).</summary>
        internal static int StaleTermConfirmations;

        private static bool SameHeight(float? a, float? b) => a.HasValue == b.HasValue && (!a.HasValue || Math.Abs(a.Value - b.Value) < 0.001f);

        private static void NoteShownPlan(float? from, float? target, bool allowed)
        {
            string terms = FlightApi.OrderTerms(unit);
            bool same = shownPlanUnit == unit.UniqueId && SameHeight(shownPlanFrom, from) && SameHeight(shownPlanTarget, target) && string.Equals(shownPlanTerms, terms, StringComparison.Ordinal);
            if (!same)
            {
                shownPlanUnit = unit.UniqueId;
                shownPlanFrom = from;
                shownPlanTarget = target;
                shownPlanTerms = terms;
                shownPlanAllowedSince = int.MaxValue;
            }

            if (!allowed) shownPlanAllowedSince = int.MaxValue;
            else if (shownPlanAllowedSince == int.MaxValue) shownPlanAllowedSince = Time.frameCount;
        }

        private static void ForgetShownPlan()
        {
            shownPlanUnit = null;
            shownPlanAllowedSince = int.MaxValue;
        }
        private const float Margin = 10f;
        private static readonly Color Background = new Color(0.08f, 0.07f, 0.06f, 0.88f);
        private static readonly Color ButtonColour = new Color(0.30f, 0.25f, 0.18f, 1f);
        private static readonly Color TextColour = new Color(0.93f, 0.89f, 0.80f, 1f);
        private static readonly Color RefusalColour = new Color(1f, 0.55f, 0.45f, 1f);

        private static GameObject root;
        private static RectTransform background;

        /// <summary>
        /// The panel's top left (reference pixels at 1920x1080): beside the mouse UI's portraits, and right of the console
        /// UI's portrait column in the game's gamepad mode (run 20261208T045609Z: at the mouse position it covered them).
        /// </summary>
        private static readonly Vector2 MousePosition = new Vector2(12f, -290f), GamepadPosition = new Vector2(200f, -290f);
        private static Text title, state, order, cost, landCost, pad;
        private static Button raise, lower, confirm, cancel, land;
        private static Text raiseLabel;
        private static FlightPlan plan;
        private static UnitEntityData unit;
        private static bool failed;

        /// <summary>Whether the plan was last followed in the game's gamepad mode (a change of mode discards it).</summary>
        private static bool plannedInGamepadMode;

        /// <summary>The owned altitude the panel last showed (null: on the ground); a click acts only on that.</summary>
        private static float? shownAltitude;
        private static readonly Dictionary<string, Button> Buttons = new Dictionary<string, Button>();

        /// <summary>A mouse press on a button: what the panel showed for it, and the frame the press ended (-1 while held).</summary>
        private sealed class HeldPress
        {
            public PanelView View;
            public int ReleasedFrame = -1;
        }

        private static readonly Dictionary<string, HeldPress> Presses = new Dictionary<string, HeldPress>();

        /// <summary>
        /// True while a button's own click listener runs for an event the event system sent (a click or a submit), not for a
        /// direct invocation (<see cref="Press"/>) or a gamepad action: only that click may consume a held press.
        /// </summary>
        private static bool viaButtonEvent;

        private static bool directInvocation;

        /// <summary>The character the panel shows (null when hidden).</summary>
        internal static UnitEntityData Unit => Visible ? unit : null;

        /// <summary>
        /// The character a flight panel would be for now, shown or not: the selected party character that is flying or has
        /// active Wings, in ordinary play (null otherwise, and once the panel has failed). Gamepad flight mode opens for
        /// this character without the panel being visible first (owner review of Sprint 06).
        /// </summary>
        internal static UnitEntityData Candidate =>
            !failed && FlightApi.Controls != null && Game.Instance?.Player != null && FlightInput.InOrdinaryPlay() ? Choose() : null;

        /// <summary>The full panel is asked for: gamepad flight mode is open, or the diagnostic option is on.</summary>
        private static bool Offered => PanelDisplay.Shown(GamepadFlightInput.Mode.IsOpen, Main.Settings.DiagnosticPanel);

        /// <summary>Gamepad flight mode opened: the panel is shown in this same call, not at the next frame's refresh.</summary>
        internal static void ShowNow()
        {
            try { Refresh(); }
            catch (Exception exception) { Fail(exception); }
        }

        /// <summary>
        /// Gamepad flight mode closed (by the player or forced): in this same call the panel is hidden and its plan
        /// dropped. With the diagnostic option on the panel stays, but the plan made in flight mode goes all the same (and
        /// a held press is disowned): no close leaves a plan that a later open could act on.
        /// </summary>
        internal static void ModeClosed()
        {
            if (!Main.Settings.DiagnosticPanel)
            {
                Hide();
                return;
            }

            plan?.Cancel();
            foreach (HeldPress press in Presses.Values) press.View = null;
        }

        /// <summary>The planned altitude, or null when nothing is planned.</summary>
        internal static float? PlannedAltitude => plan?.Target;
        internal static string PadStatus => state?.text;
        internal static string PadLanding => landCost?.text;
        private static FlightQuote renderedLanding;
        private static FlightQuote? padLandingShown;
        private static UnitEntityData padLandingUnit;

        // Capture the view after movement, including a late exploration write.
        // The next Update refreshes the panel before polling input. That refresh
        // alone is not evidence that the player saw a different price.
        internal static void SyncPadLanding()
        {
            padLandingShown = null;
            padLandingUnit = null;
            if (!GamepadFlightInput.DestinationLayer || !Visible || unit == null) return;
            float? owned = FlightApi.OwnedAltitude(unit);
            if (!owned.HasValue) return;
            if (shownAltitude != owned)
            {
                plan.Follow(unit.UniqueId, owned);
                Render(owned);
            }
            padLandingShown = renderedLanding;
            padLandingUnit = unit;
        }

        internal static bool PadLandingMatches(UnitEntityData flyer, FlightQuote live) =>
            ReferenceEquals(flyer, padLandingUnit) && padLandingShown.HasValue
                && PadDestinationInput.SameLanding(padLandingShown.Value, live);

        internal static bool Visible => root != null && root.activeSelf;

        /// <summary>Whether the panel's objects exist at all (never in a session that only played with mouse and keyboard).</summary>
        internal static bool Built => root != null;

        /// <summary>The panel last showed its character flying.</summary>
        internal static bool ShownAirborne => Visible && shownAltitude.HasValue;

        /// <summary>The text lines the panel shows now, top to bottom (diagnostics for native tests).</summary>
        internal static string[] Lines =>
            !Visible ? new string[0]
            : new[] { title, state, order, cost, landCost, pilot, pad }.Where(t => t != null && t.gameObject.activeSelf && !string.IsNullOrEmpty(t.text)).Select(t => t.text)
                .Concat(Buttons.Where(b => b.Value.gameObject.activeSelf).Select(b => "[" + b.Key + (b.Value.interactable ? "" : ", disabled") + "] " + b.Value.GetComponentInChildren<Text>().text)).ToArray();

        /// <summary>Panel actions taken (diagnostics): button, outcome.</summary>
        internal static readonly List<string> Actions = new List<string>();

        /// <summary>
        /// A button's rectangle in screen pixels (origin at the bottom left), or null when it is not shown. The names are
        /// higher, lower, confirm, cancel and land.
        /// </summary>
        internal static Rect? ScreenRect(string name)
        {
            if (!Visible || !Buttons.TryGetValue(name, out Button button) || !button.gameObject.activeInHierarchy) return null;
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        internal static void Refresh()
        {
            if (failed) return;
            FlightControls controls = FlightApi.Controls;
            // Only while gamepad flight mode is open, or with the diagnostic option (PanelDisplay): otherwise hidden, it
            // keeps no plan and no held press, and its buttons take no pointer.
            UnitEntityData shown = controls != null && Game.Instance?.Player != null && FlightInput.InOrdinaryPlay() && Offered ? Choose() : null;
            if (shown == null)
            {
                Hide();
                unit = null;
                return;
            }

            if (plan == null || !plan.Limits.Equals(controls.Controller.Limits) || plan.TakeoffAltitude != controls.TakeoffAltitude || plan.Step != controls.Step)
                plan = new FlightPlan(controls.Controller.Limits, controls.TakeoffAltitude, controls.Step);
            unit = shown;
            float? owned = FlightApi.OwnedAltitude(shown);
            // A plan belongs to the input it was made with: a height planned on the controller is not left for a mouse
            // click on the diagnostic panel (or the reverse) when the game changes between its gamepad and mouse modes.
            bool gamepad = GamepadFlightInput.Available;
            if (gamepad != plannedInGamepadMode)
            {
                plannedInGamepadMode = gamepad;
                plan.Cancel();
                foreach (HeldPress press in Presses.Values) press.View = null;
            }

            if (GamepadFlightInput.DestinationLayer) plan.Cancel();
            plan.Follow(shown.UniqueId, owned);
            // A plan belongs to the acting turn it was made in: at another turn (also with the same character selected
            // through an enemy's turn) it is dropped (correction-round review).
            // Only under the pilot (with it off, plans behave as in 0.1.2).
            object actingTurn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (FlightApi.PilotEnabled && plan.Pending && !ReferenceEquals(planTurn, actingTurn))
            {
                plan.Cancel();
                FlightPilot.ForgetPanelShown();
                PlansDroppedAtTurn++;
                LastPlanDroppedFor = shown.UniqueId;
            }

            if (!plan.Pending) planTurn = actingTurn;
            Build();
            Vector2 position = GamepadFlightInput.Available ? GamepadPosition : MousePosition;
            if (background != null && background.anchoredPosition != position) background.anchoredPosition = position;
            if (!root.activeSelf) root.SetActive(true);
            // Keep the original landing price and validation live. The large height
            // panel must not obscure ground targets in destination mode.
            background.gameObject.SetActive(!GamepadFlightInput.DestinationLayer);
            Render(owned);
        }

        /// <summary>The first selected party character that is flying, else the first that has active Wings.</summary>
        private static UnitEntityData Choose()
        {
            List<UnitEntityData> selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null && FlightInput.PartyControllable(u)).ToList();
            if (selected == null || selected.Count == 0) return null;
            return selected.FirstOrDefault(u => FlightApi.OwnedAltitude(u).HasValue)
                ?? selected.FirstOrDefault(u => FlightSourceRegistry.ActiveSource(u) != null);
        }

        private static void Render(float? owned)
        {
            shownAltitude = owned;
            string name = unit.CharacterName;
            title.text = "Flight: " + name;
            string movement = "";
            var budget = new TurnBudget();
            if (FlightInput.CurrentCombatMode() == CombatMode.TurnBased && budget.IsActing(unit.UniqueId))
                movement = "  Movement left: " + FlightPanelText.Feet(Math.Max(0f, budget.RemainingSeconds(unit.UniqueId)) * budget.SpeedMetresPerSecond(unit.UniqueId)) + ".";
            state.text = owned.HasValue
                ? "Flying at " + FlightPanelText.Height(owned) + " (" + FlightPanelText.Feet(owned.Value) + ")" + (FlightApi.BoundSourceLabel(unit) is string on ? " on " + on : "") + "." + movement
                : SourceName() + ": can fly." + movement;
            climbNote = null;

            // On the ground the button is the takeoff and stays so with the takeoff planned: a takeoff is never planned
            // above the takeoff height (FlightPlan.Raise), so there is nothing "higher" to offer until the character flies.
            raiseLabel.text = owned.HasValue ? "Higher +" + plan.Step.ToString("0.#") + " m" : "Take off";
            lower.interactable = owned.HasValue || plan.Pending;
            if (plan.Pending)
            {
                FlightQuote quote = FlightApi.Quote(unit, plan.Target);
                order.text = FlightPanelText.Order(quote) + "?";
                cost.text = FlightPanelText.Cost(quote);
                // Under the pilot, the check a climb from the air needs, before the confirmation that rolls it (its own row).
                climbNote = quote.Allowed && plan.Target.HasValue ? FlightPilot.ClimbNote(unit, owned, plan.Target.Value) : null;
                // Every frame a climb from the air is on show, allowed or refused, under the pilot. Allowed means the quote and
                // the climb's check both allow it (R1-F2): a locked-out climb shown on earlier frames never counts as seen allowed.
                bool offerAllowed = quote.Allowed && (!owned.HasValue || !plan.Target.HasValue || FlightPilot.ClimbOfferAllowed(unit, owned.Value, plan.Target.Value));
                if (owned.HasValue && plan.Target.HasValue && plan.Target.Value > owned.Value && FlightApi.ManeuverChecksApply(unit, FlightInput.CurrentCombatMode()))
                    FlightPilot.NotePanelShown(unit, owned.Value, plan.Target.Value, offerAllowed);
                NoteShownPlan(owned, plan.Target, offerAllowed);
                cost.color = quote.Allowed ? TextColour : RefusalColour;
            }
            else
            {
                ForgetShownPlan();
                order.text = owned.HasValue ? "Choose a new height with Higher or Lower." : "Take off plans a takeoff to " + FlightPanelText.Height(plan.TakeoffAltitude) + ".";
                cost.text = "";
            }

            // Under the pilot: what this turn's flight needs at its end, and the check a planned climb needs (own row).
            string turnNote = owned.HasValue ? FlightPilot.TurnNote(unit) : null;
            pilot.text = turnNote == null && climbNote == null ? "" : (turnNote ?? "") + (turnNote != null && climbNote != null ? "\n" : "") + (climbNote ?? "");
            // With nothing to show, the pilot row takes no room: the rows below move up and the background (which blocks
            // the pointer) shrinks by the row (owner review of S07).
            bool pilotShown = pilot.text.Length > 0;
            pilot.gameObject.SetActive(pilotShown);
            var padRect = (RectTransform)pad.transform;
            padRect.anchoredPosition = new Vector2(padRect.anchoredPosition.x, pilotTop - (pilotShown ? PilotRowHeight : 0f));
            background.sizeDelta = new Vector2(background.sizeDelta.x, fullHeight - (pilotShown ? 0f : PilotRowHeight));
            confirm.gameObject.SetActive(plan.Pending);
            cancel.gameObject.SetActive(plan.Pending);
            land.gameObject.SetActive(owned.HasValue);
            landCost.gameObject.SetActive(owned.HasValue);
            // In the game's gamepad mode: what the controller's buttons do now (Sprint 04, PR 2).
            string hint = GamepadFlightInput.Hint(plan.Pending, owned.HasValue);
            pad.text = hint ?? "";
            pad.gameObject.SetActive(hint != null);
            if (owned.HasValue)
            {
                FlightQuote landing = FlightApi.Quote(unit, null);
                renderedLanding = landing;
                landCost.text = "Landing: " + FlightPanelText.Cost(landing).Replace("Refused: ", "refused: ");
                landCost.color = landing.Allowed ? TextColour : RefusalColour;
            }
        }

        /// <summary>
        /// The name the player knows the source by: the toggle that applies it (the Wings buffs themselves have no display
        /// name), else the buff's own name, else its blueprint name made readable.
        /// </summary>
        private static string SourceName()
        {
            Kingmaker.UnitLogic.Buffs.Buff buff = FlightSourceRegistry.ActiveSource(unit);
            if (buff == null) return "Wings";
            try
            {
                string toggle = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.Buff == buff.Blueprint)?.Blueprint.Name;
                if (!string.IsNullOrEmpty(toggle)) return toggle;
                string own = buff.Blueprint.Name;
                if (!string.IsNullOrEmpty(own)) return own;
            }
            catch (Exception)
            {
                // The localized names are decoration; the blueprint name below is enough.
            }

            return FlightPanelText.Readable(buff.Blueprint.name);
        }

        /// <summary>Plans one step higher (from the ground, the takeoff).</summary>
        internal static void Raise() => Act("higher", () => { plan.Raise(); PlanChanged(); return null; });

        // A plan is made or changed now: it belongs to the acting turn of this moment, and the risk it shows is new.
        private static void PlanChanged()
        {
            planTurn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            FlightPilot.ForgetPanelShown();
        }

        /// <summary>Plans one step lower.</summary>
        internal static void Lower() => Act("lower", () => { plan.Lower(); PlanChanged(); return null; });

        /// <summary>Discards the plan; nothing in the game changes.</summary>
        internal static void Cancel() => Act("cancel", () => plan.Cancel() ? unit.CharacterName + ": order cancelled; nothing changed." : null);

        /// <summary>
        /// Carries the planned order out, from the altitude it was planned at; a refusal keeps the plan, so the player can
        /// change or cancel it.
        /// </summary>
        internal static void Confirm() => Act("confirm", () =>
        {
            if (!plan.Pending) return null;
            // Under the pilot only the plan on screen as allowed on an earlier frame is carried out: climbs, descents and
            // takeoffs alike, with or without a Fly check (owner review of candidate 3). Nothing changes; the plan stays shown.
            if (FlightApi.ManeuverChecksApply(unit, FlightInput.CurrentCombatMode())
                && !(shownPlanUnit == unit.UniqueId && SameHeight(shownPlanFrom, FlightApi.OwnedAltitude(unit)) && SameHeight(shownPlanTarget, plan.Target)
                    && shownPlanAllowedSince < Time.frameCount))
            {
                UnseenConfirmations++;
                return unit.CharacterName + ": this order was not on screen yet; check it and confirm again.";
            }

            // The plan's terms (speed, source, flight, turn) as shown are part of the confirmation (Codex R1-F3): a plan shown
            // on other terms, such as a grounded plan whose Fly effect was replaced, is not carried out.
            if (shownPlanUnit == unit.UniqueId && shownPlanTerms != null && !string.Equals(shownPlanTerms, FlightApi.OrderTerms(unit), StringComparison.Ordinal))
            {
                StaleTermConfirmations++;
                return unit.CharacterName + ": " + AimApproval.TermsChanged + ".";
            }

            // The panel's (and the controller's) confirmation: under the pilot it is for the risk the panel showed.
            ControlResult result;
            FlightPilot.PanelDepth++;
            try { result = FlightApi.ExecuteTo(unit, plan.Target, plan.Basis); }
            finally { FlightPilot.PanelDepth--; }
            if (result.Accepted) plan.Cancel();
            return unit.CharacterName + ": " + FlightPilot.WithCheck(unit, FlightInput.Describe(result));
        });

        /// <summary>Lands the character (its cost shown beside the button), from the altitude the panel showed.</summary>
        internal static void Land() => Act("land", () =>
        {
            ControlResult result = FlightApi.ExecuteTo(unit, null, plan.Basis);
            if (result.Accepted) plan.Cancel();
            return unit.CharacterName + ": " + FlightInput.Describe(result);
        });

        /// <summary>
        /// Why a click cannot act on what the panel showed (the game left ordinary play, the selection changed, or the
        /// character's altitude changed since the last refresh); null when it can. A changed altitude discards the plan.
        /// </summary>
        private static string Stale()
        {
            if (FlightApi.Controls == null || plan == null || !FlightInput.InOrdinaryPlay()) return "flight orders are not available now";
            // A click that reaches a button after the panel stopped being offered (the option switched off, or gamepad
            // flight mode closed, before the next refresh hid it) acts on nothing.
            if (!Offered) return "the flight panel is not shown now";
            if (!ReferenceEquals(Choose(), unit)) return "the selection changed; check the panel again";
            // Against what the panel showed, not only against the plan: with nothing planned, Land must not act from an
            // altitude the player has not seen (Codex round 2).
            float? owned = FlightApi.OwnedAltitude(unit);
            bool changed = owned.HasValue != shownAltitude.HasValue || (owned.HasValue && owned.Value != shownAltitude.Value);
            if (plan.Follow(unit.UniqueId, owned) || changed) return "the character's height changed; check the panel again";
            return null;
        }

        /// <summary>
        /// What the panel shows now for <paramref name="button"/>: Land acts on the landing's cost line, Confirm on the
        /// order and its cost; the others on the character, its height and the plan.
        /// </summary>
        private static PanelView View(string button) =>
            new PanelView(unit?.UniqueId, shownAltitude, plan?.Target,
                button == "land" ? landCost?.text : button == "confirm" ? order?.text + " | " + cost?.text + " | " + (climbNote ?? "") : null,
                button == "land" || button == "confirm" ? FlightApi.OrderTerms(unit) : null,
                button == "land" || button == "confirm" ? FlightPilot.SituationOf(unit) : null);

        /// <summary>A mouse press began on <paramref name="button"/>: records what the panel showed for it.</summary>
        internal static void PointerDown(string button)
        {
            if (!Visible || unit == null) return;
            Presses[button] = new HeldPress { View = View(button) };
        }

        /// <summary>
        /// FINAL R2-F3: a mouse press held on Land or Confirm compares the order terms (the command epoch) at its release, so an
        /// empty AI-only interruption of the shown character's list must leave them unchanged: while the press is held (or ends
        /// this frame) it is Flight work on that list. A Stop, a replacing command or a control lock still changes them.
        /// </summary>
        internal static bool HoldsOrderPress(Func<UnitEntityData, bool> on)
        {
            UnitEntityData shown = unit;
            if (shown == null) return false;
            foreach (string key in new[] { "land", "confirm" })
                if (Presses.TryGetValue(key, out HeldPress press) && press.View?.UnitId == shown.UniqueId
                    && (press.ReleasedFrame < 0 || press.ReleasedFrame == Time.frameCount))
                    return on(shown);
            return false;
        }

        /// <summary>The mouse press on <paramref name="button"/> ended (its click, if any, follows in this frame).</summary>
        internal static void PointerUp(string button)
        {
            if (Presses.TryGetValue(button, out HeldPress press)) press.ReleasedFrame = Time.frameCount;
        }

        /// <summary>
        /// For a click that ends a mouse press on <paramref name="button"/> (released this frame): why it must not act,
        /// because the panel no longer shows what the press began on; null when it may, or when the click did not come from
        /// a mouse press (a keyboard submit or a direct invocation acts on what the panel shows, as before).
        /// </summary>
        private static string ChangedSincePress(string button)
        {
            if (!Presses.TryGetValue(button, out HeldPress press)) return null;
            // Only the click that ends the press consumes it: a submit, a gamepad action or a direct invocation of the same
            // button while the mouse is still down leaves it in place (Codex review of the rereview corrections).
            if (press.ReleasedFrame != Time.frameCount) return null;
            Presses.Remove(button);
            string changed = PanelView.Changed(press.View, View(button));
            return changed == null ? null : changed + " while the button was held; nothing was done. Press it again";
        }

        private static void Act(string button, Func<string> action)
        {
            if (!Visible || unit == null) return;
            string message;
            // Only the button's own event consults (and consumes) a held press (Codex round 2 of the rereview corrections: a
            // direct invocation between the pointer-up and the click of one frame consumed it, and the click then acted).
            string stale = (viaButtonEvent && !directInvocation ? ChangedSincePress(button) : null) ?? Stale();
            if (stale != null)
            {
                message = "Flight: " + stale + ".";
            }
            else
            {
                try { message = action(); }
                catch (Exception exception)
                {
                    message = "Flight panel action failed: " + exception.Message;
                    Main.Log("Flight panel " + button + " failed: " + exception);
                }
            }

            Actions.Add(button + (message == null ? "" : ": " + message));
            if (Actions.Count > 64) Actions.RemoveAt(0);
            if (message != null) FlightInput.ShowMessage(message);
            try { Render(FlightApi.OwnedAltitude(unit)); }
            catch (Exception exception) { Fail(exception); }
        }

        /// <summary>Hides the panel; a hidden panel keeps no plan (shown again, it starts from what the character holds).</summary>
        internal static void Hide()
        {
            plan?.Cancel();
            // A press held while the panel hides cannot act when it is shown again: its view is gone.
            foreach (HeldPress press in Presses.Values) press.View = null;
            if (root != null && root.activeSelf) root.SetActive(false);
        }

        /// <summary>Invokes a shown, interactable button's own click handler (see <see cref="FlightApi.PanelPress"/>).</summary>
        internal static bool Press(string name)
        {
            if (!Visible || !Buttons.TryGetValue(name, out Button button) || !button.gameObject.activeInHierarchy || !button.interactable) return false;
            directInvocation = true;
            try { button.onClick.Invoke(); }
            finally { directInvocation = false; }
            return true;
        }

        /// <summary>A failure while drawing: logged once, and the panel stays hidden (the keys still work).</summary>
        internal static void Fail(Exception exception)
        {
            if (failed) return;
            failed = true;
            Main.Log("Flight panel failed and is hidden; the flight keys still work: " + exception);
            // An open flight mode has nothing to show any more: it closes with the panel, not at the next poll.
            try { GamepadFlightInput.Close("the panel failed", finishRelease: true); }
            catch (Exception closing) { Main.Log("Gamepad flight mode could not close: " + closing.Message); }
            Hide();
        }

        internal static void Destroy()
        {
            GamepadFlightInput.Close("the panel was destroyed");
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
            background = null;
            Buttons.Clear();
            Presses.Clear();
            unit = null;
            plan = null;
        }

        private static void Build()
        {
            if (root != null) return;
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            root = new GameObject("KingmakerFlight.Panel");
            UnityEngine.Object.DontDestroyOnLoad(root);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();

            float height = Margin * 2f + 6f * RowHeight + 4f * TallRowHeight + PilotRowHeight + 22f;
            fullHeight = height;
            GameObject panel = Child(root, "Background", MousePosition, new Vector2(Width, height));
            background = panel.GetComponent<RectTransform>();
            var image = panel.AddComponent<Image>();
            image.color = Background;
            image.raycastTarget = true; // the whole panel is interface: a click on it never reaches the world

            float y = -Margin;
            // Every line wraps inside the panel and is cut at its row, so no text ever extends past the raycast background
            // (Codex round 1: overflowing text was not interface, and a click on it reached the world).
            Text Line(string key, FontStyle style = FontStyle.Normal, float rowHeight = RowHeight)
            {
                Text text = Label(panel, key, font, new Vector2(Margin, y), new Vector2(Width - 2f * Margin, rowHeight), style);
                y -= rowHeight;
                return text;
            }

            title = Line("Title", FontStyle.Bold);
            state = Line("State", FontStyle.Normal, TallRowHeight);
            float buttonY = y - 2f;
            float half = (Width - 3f * Margin) / 2f;
            raise = MakeButton(panel, "higher", font, new Vector2(Margin, buttonY), new Vector2(half, RowHeight), "Take off", Raise);
            raiseLabel = raise.GetComponentInChildren<Text>();
            lower = MakeButton(panel, "lower", font, new Vector2(2f * Margin + half, buttonY), new Vector2(half, RowHeight), "Lower -1 m", Lower);
            y = buttonY - RowHeight - 6f;
            order = Line("Order");
            cost = Line("Cost", FontStyle.Normal, TallRowHeight);
            float confirmY = y - 2f;
            confirm = MakeButton(panel, "confirm", font, new Vector2(Margin, confirmY), new Vector2(half, RowHeight), "Confirm", Confirm);
            cancel = MakeButton(panel, "cancel", font, new Vector2(2f * Margin + half, confirmY), new Vector2(half, RowHeight), "Cancel", Cancel);
            y = confirmY - RowHeight - 6f;
            land = MakeButton(panel, "land", font, new Vector2(Margin, y), new Vector2(half, RowHeight), "Land", Land);
            y -= RowHeight + 2f;
            landCost = Line("LandCost", FontStyle.Normal, TallRowHeight);
            pilotTop = y;
            pilot = Line("Pilot", FontStyle.Normal, PilotRowHeight);
            pad = Line("Gamepad", FontStyle.Bold, TallRowHeight);
            root.SetActive(false);
        }

        private static GameObject Child(GameObject parent, string name, Vector2 topLeft, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            var rect = (RectTransform)child.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
            return child;
        }

        private static Text Label(GameObject parent, string name, Font font, Vector2 topLeft, Vector2 size, FontStyle style)
        {
            var text = Child(parent, name, topLeft, size).AddComponent<Text>();
            text.font = font;
            text.fontSize = 15;
            text.fontStyle = style;
            text.color = TextColour;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(GameObject parent, string key, Font font, Vector2 topLeft, Vector2 size, string caption, Action onClick)
        {
            GameObject body = Child(parent, "Button." + key, topLeft, size);
            var image = body.AddComponent<Image>();
            image.color = ButtonColour;
            var button = body.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                bool outer = viaButtonEvent;
                viaButtonEvent = true;
                try { onClick(); }
                finally { viaButtonEvent = outer; }
            });
            body.AddComponent<PressRecorder>().Key = key;
            Text text = Label(body, "Caption", font, new Vector2(8f, 0f), new Vector2(size.x - 16f, size.y), FontStyle.Bold);
            text.alignment = TextAnchor.MiddleCenter;
            text.text = caption;
            Buttons[key] = button;
            return button;
        }
    }

    /// <summary>Tells the panel when a mouse press on its button begins and ends (see <see cref="FlightPanel.PointerDown"/>).</summary>
    internal sealed class PressRecorder : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public string Key;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) FlightPanel.PointerDown(Key);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) FlightPanel.PointerUp(Key);
        }
    }
}
