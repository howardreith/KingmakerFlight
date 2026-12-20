using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage B, round 2 (Codex R1-F4, F5, F10): the recipient's Fly command and the Wings toolbar observed through
    /// the game's own UI: the bar slot the game draws for the recipient, its icon, light and hover text, and the UGUI press,
    /// release and click events of <c>s05-toolbar</c> (no physical input). Holds are bound to their order, selection and
    /// effect; the command cannot be dragged; unrelated shortcuts survive; a full bar keeps the command reachable.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        /// <summary>The game's UI slot showing the unit's Fly command now, or null.</summary>
        private static ActionBarSlot FlyUiSlot(UnitEntityData unit) =>
            UnityEngine.Object.FindObjectsOfType<ActionBarSlot>().FirstOrDefault(s => s.MechanicSlot != null && s.MechanicSlot.GetType().Name == "FlyCommandSlot"
                && ReferenceEquals(s.MechanicSlot.Unit, unit) && s.gameObject.activeInHierarchy);

        private JObject FlyUiState(ActionBarSlot slot)
        {
            JObject state = SlotState(slot);
            if (slot != null)
            {
                state["type"] = slot.MechanicSlot?.GetType().Name;
                state["iconSprite"] = slot.Icon?.sprite?.name;
                // The drawn sprite is the stack's Fly spell's own icon (Call of the Wild builds its icons at run time,
                // unnamed): compared by reference with the ability's Icon.
                string flyGuid = product?.FlySpellAbilityGuid;
                var spell = flyGuid == null ? null : Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint(flyGuid) as Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility;
                state["iconIsSpells"] = slot.Icon?.sprite != null && spell?.Icon != null && ReferenceEquals(slot.Icon.sprite, spell.Icon);
                state["title"] = slot.MechanicSlot?.GetTitle();
            }

            return state;
        }

        /// <summary>Every stored, non-empty shortcut of the unit's bar as "index|type|identity" (unrelated bindings).</summary>
        private static string[] StoredShortcuts(UnitEntityData unit)
        {
            MechanicActionBarSlot[] slots = unit.UISettings.Slots ?? new MechanicActionBarSlot[0];
            var list = new List<string>();
            for (int i = 0; i < slots.Length; i++)
            {
                MechanicActionBarSlot s = slots[i];
                if (s == null || s is MechanicActionBarSlotEmpty) continue;
                string id = (s as MechanicActionBarSlotAbility)?.Ability?.Blueprint?.AssetGuid ?? (s as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint?.AssetGuid
                    ?? (s as MechanicActionBarSlotItem)?.Item?.Blueprint?.AssetGuid ?? "-";
                list.Add(i + "|" + s.GetType().Name + "|" + id + "|" + (s.IsBad() ? "bad" : "ok"));
            }

            return list.ToArray();
        }

        /// <summary>The Wizard's prepared Fly cast on the target through the game's cast rule (re-prepared and rested if spent: test setup).</summary>
        private string RecastFly(UnitEntityData wizard, UnitEntityData target, JObject into)
        {
            string flyGuid = product.FlySpellAbilityGuid;
            Spellbook book = wizard?.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass?.name == "WizardClass");
            SpellSlot slot = book?.GetMemorizedSpells(3).FirstOrDefault(x => x.Spell?.Blueprint?.AssetGuid == flyGuid && x.Available);
            if (slot == null && book != null)
            {
                AbilityData known = book.GetKnownSpells(3).FirstOrDefault(k => k.Blueprint?.AssetGuid == flyGuid);
                if (known != null) { book.Memorize(known); RestController.ApplyRest(wizard.Descriptor); into["rested"] = "test setup: prepared again and rested"; }
                slot = book.GetMemorizedSpells(3).FirstOrDefault(x => x.Spell?.Blueprint?.AssetGuid == flyGuid && x.Available);
            }

            if (slot == null) return "no prepared Fly";
            var rule = Rulebook.Trigger(new RuleCastSpell(slot.Spell, new TargetWrapper(target)));
            slot.Spell.Spend();
            return rule.Success ? "cast by rule" : "the rule failed";
        }

        /// <summary>One UGUI click (press, release, click) on a slot, with the Fly command's last click.</summary>
        private JObject UiClick(ActionBarSlot slot)
        {
            PointerEventData press = SlotDown(slot);
            bool released = press != null && SlotRelease(slot, press);
            return new JObject { ["pressHandled"] = press != null, ["released"] = released, ["flyClick"] = product.FlyCommandLastClick, ["wingsClick"] = product.WingsLastClick };
        }

        private IEnumerator FlyCommandUi(UnitEntityData a, UnitEntityData wizard, UnitEntityData other, JObject record)
        {
            var ui = new JObject();
            record["ui"] = ui;
            ui["actor"] = a.CharacterName;
            Select(a);
            yield return Seconds(0.8f);
            string[] shortcutsBefore = StoredShortcuts(a);
            ui["shortcutsBefore"] = new JArray(shortcutsBefore);

            // The slot the game draws for the recipient: the spell's icon, the title, unlit on the ground, and its hover text.
            ActionBarSlot slot = FlyUiSlot(a);
            ui["slot"] = FlyUiState(slot);
            JObject hover = Hover(slot);
            yield return Frames(3);
            hover["drawn"] = product.WingsLastDrawnHint;
            Unhover(slot);
            ui["hover"] = hover;
            Check("fly ui: the game's bar draws the recipient's Fly command with the spell's icon, unlit on the ground, and its hover text names the next order and the time left",
                slot != null && (string)ui["slot"]["type"] == "FlyCommandSlot" && (bool?)ui["slot"]["iconIsSpells"] == true && (string)ui["slot"]["title"] == "Fly"
                && (bool?)ui["slot"]["lit"] == false && ((string)hover["hint"] ?? "").Contains("Click to take off to 0.5 m on the Fly spell") && ((string)hover["hint"] ?? "").Contains(" left."), ui);
            if (slot == null) yield break;

            // An injected press and release: the takeoff, the light, then the landing.
            JObject up = UiClick(slot);
            yield return Seconds(1.2f);
            ActionBarSlot airborneSlot = FlyUiSlot(a);
            up["after"] = FlyUiState(airborneSlot);
            up["onSpell"] = product.FlyingOnSpell(a);
            JObject down = UiClick(airborneSlot);
            yield return Seconds(1.5f);
            down["after"] = FlyUiState(FlyUiSlot(a));
            down["grounded"] = product.OwnedAltitude(a) == null;
            ui["takeoff"] = up;
            ui["landing"] = down;
            Check("fly ui: an injected press and release takes off on the spell and lights the command; another lands it",
                (bool)up["pressHandled"] && (bool)up["released"] && ((string)up["flyClick"] ?? "").Contains("|TakeOff|") && (bool)up["onSpell"] && (bool?)up["after"]["lit"] == true
                && ((string)down["flyClick"] ?? "").Contains("|Land|") && (bool)down["grounded"] && (bool?)down["after"]["lit"] == false, ui);

            // Holds: the order shown changes while held (a key takes off), the selection changes, the effect is replaced.
            var holds = new JObject();
            ui["holds"] = holds;
            int heldBefore = product.WingsHeldChangeRefusals, selectionBefore = product.WingsHeldSelectionRefusals;
            slot = FlyUiSlot(a);
            PointerEventData held = SlotDown(slot);
            CommandOutcome key = Outcome(a, "ascend", holds, "keyDuringHold");
            yield return Seconds(1.2f);
            float? heightBeforeRelease = product.OwnedAltitude(a);
            bool releasedOrder = held != null && SlotRelease(slot, held);
            yield return Seconds(0.5f);
            holds["orderChange"] = new JObject { ["released"] = releasedOrder, ["click"] = product.FlyCommandLastClick, ["heightBefore"] = heightBeforeRelease, ["heightAfter"] = product.OwnedAltitude(a),
                ["refusals"] = product.WingsHeldChangeRefusals - heldBefore };
            Outcome(a, "land", holds, "landAfterOrderChange");
            yield return Seconds(1.5f);
            slot = FlyUiSlot(a);
            held = SlotDown(slot);
            Select(other);
            yield return Frames(3);
            Select(a);
            yield return Frames(3);
            bool releasedSelection = held != null && SlotRelease(slot, held);
            yield return Seconds(0.5f);
            holds["selectionChange"] = new JObject { ["released"] = releasedSelection, ["click"] = product.FlyCommandLastClick, ["grounded"] = product.OwnedAltitude(a) == null,
                ["refusals"] = product.WingsHeldSelectionRefusals - selectionBefore + (product.WingsHeldChangeRefusals - heldBefore - 1) };
            slot = FlyUiSlot(a);
            string[] effectBefore = product.FlyEffects(a);
            held = SlotDown(slot);
            holds["recast"] = RecastFly(wizard, a, holds);
            yield return Seconds(1f);
            bool releasedEffect = held != null && SlotRelease(slot, held);
            yield return Seconds(0.5f);
            string[] effectAfter = product.FlyEffects(a);
            holds["effectChange"] = new JObject { ["released"] = releasedEffect, ["click"] = product.FlyCommandLastClick, ["grounded"] = product.OwnedAltitude(a) == null,
                ["replaced"] = effectBefore.Length == 1 && effectAfter.Length == 1 && effectBefore[0].Split('|')[9] != effectAfter[0].Split('|')[9] };
            Check("fly ui: a hold whose order, selection or effect changes before its release does nothing (no takeoff, no landing, no change of height)",
                key != null && key.Accepted && ((string)holds["orderChange"]["click"] ?? "").Contains("changed while it was held")
                && Math.Abs(((float?)holds["orderChange"]["heightAfter"] ?? -1f) - (heightBeforeRelease ?? -2f)) < 0.001f
                && (bool)holds["selectionChange"]["grounded"] && (bool)holds["effectChange"]["grounded"] && (bool)holds["effectChange"]["replaced"]
                && ((string)holds["effectChange"]["click"] ?? "").IndexOf("TakeOff|flying", StringComparison.Ordinal) < 0, holds);

            // The flight panel's Confirm on a grounded takeoff plan, held across a same-price replacement of the effect (a
            // recast) and the panel's redraw: released, it does nothing; a fresh press takes off on the new effect (Codex
            // R1-F3). Test setup: the diagnostic panel shown (off by default, restored by the cleanup).
            var panelHold = new JObject();
            holds["panel"] = panelHold;
            bool panelDefault = product.DiagnosticPanel;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDiagnosticPanelOption", () => product.DiagnosticPanel = panelDefault));
            product.DiagnosticPanel = true;
            Select(a);
            yield return Seconds(0.5f);
            panelHold["visible"] = product.PanelVisible && product.PanelUnitId == a.UniqueId;
            panelHold["plan"] = product.PanelPress("higher");
            yield return Frames(3);
            panelHold["planned"] = product.PanelPlannedAltitude;
            string[] panelEffectBefore = product.FlyEffects(a);
            PointerEventData confirmHeld = UguiDown("confirm");
            panelHold["pressed"] = confirmHeld != null;
            panelHold["recast"] = RecastFly(wizard, a, panelHold);
            yield return Seconds(1f);
            panelHold["redrawnPlan"] = product.PanelPlannedAltitude;
            int actionsBefore = product.PanelActions.Length;
            panelHold["released"] = confirmHeld != null && UguiRelease("confirm", confirmHeld);
            yield return Seconds(0.5f);
            panelHold["staleAction"] = product.PanelActions.Length > actionsBefore ? product.PanelActions.Last() : null;
            panelHold["staleGrounded"] = product.OwnedAltitude(a) == null;
            string[] panelEffectAfter = product.FlyEffects(a);
            panelHold["replaced"] = panelEffectBefore.Length == 1 && panelEffectAfter.Length == 1 && panelEffectBefore[0].Split('|')[9] != panelEffectAfter[0].Split('|')[9];
            if (product.PanelPlannedAltitude == null) product.PanelPress("higher");
            yield return Frames(3);
            PointerEventData freshPress = UguiDown("confirm");
            panelHold["freshReleased"] = freshPress != null && UguiRelease("confirm", freshPress);
            yield return Seconds(1.2f);
            panelHold["freshAction"] = product.PanelActions.LastOrDefault();
            panelHold["freshOnSpell"] = product.FlyingOnSpell(a);
            panelHold["freshSource"] = product.ActiveFlightSource(a);
            panelHold["landing"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            product.DiagnosticPanel = panelDefault;
            yield return Frames(3);
            Check("fly ui panel: a Confirm press held on a grounded takeoff plan across a same-price recast of the effect and the panel's redraw does nothing when released; a fresh press takes off on the new effect",
                (bool)panelHold["visible"] && (bool)panelHold["pressed"] && (bool)panelHold["replaced"] && (bool)panelHold["released"]
                && ((string)panelHold["staleAction"] ?? "").Contains("speed, source or turn changed while the button was held") && (bool)panelHold["staleGrounded"]
                && (bool)panelHold["freshReleased"] && (bool)panelHold["freshOnSpell"] && ((string)panelHold["landing"] ?? "").Contains("|Land|"), panelHold);

            // The command cannot be dragged, and every unrelated shortcut is still stored, the same, and usable.
            var drag = new JObject();
            ui["drag"] = drag;
            slot = FlyUiSlot(a);
            var manager = UnityEngine.Object.FindObjectOfType<Kingmaker.UI.DragNDrop.DragNDropManager>();
            drag["manager"] = manager != null;
            drag["dragStarted"] = manager != null && slot != null && slot.SetDragSlot(manager);
            string[] shortcutsAfter = StoredShortcuts(a);
            drag["shortcutsAfter"] = new JArray(shortcutsAfter);
            Check("fly ui: the command cannot be dragged, and the recipient's unrelated shortcuts are all still stored, the same and usable",
                manager != null && !(bool)drag["dragStarted"] && shortcutsBefore.SequenceEqual(shortcutsAfter) && shortcutsAfter.All(x => x.EndsWith("|ok")), ui);

            // A bar with one free slot, then a full one: the command stays reachable; nothing stored is changed.
            yield return FullBar(a, ui);
        }

        private IEnumerator FullBar(UnitEntityData a, JObject ui)
        {
            var full = new JObject();
            ui["fullBar"] = full;
            MechanicActionBarSlot[] slots = a.UISettings.Slots;
            MechanicActionBarSlot filler = slots.FirstOrDefault(s => s is MechanicActionBarSlotAbility);
            var filled = new List<int>();
            if (filler == null) { full["filler"] = "none"; yield break; }
            string ability = ((MechanicActionBarSlotAbility)filler).Ability.Blueprint.AssetGuid;
            try
            {
                // One free slot left (test setup: the rest filled with copies of one of the character's own abilities).
                int free = -1;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!(slots[i] == null || slots[i] is MechanicActionBarSlotEmpty)) continue;
                    if (free < 0) { free = i; continue; }
                    a.UISettings.SetSlot(new MechanicActionBarSlotAbility { Ability = ((MechanicActionBarSlotAbility)filler).Ability, Unit = a }, i);
                    filled.Add(i);
                }

                full["free"] = free;
                full["oneFree"] = product.FlyCommandPlace(a, out bool overlayOne);
                full["oneFreeOverlay"] = overlayOne;
                string lastStored = StoredShortcuts(a).LastOrDefault();
                // A shortcut put where the command shows: the bar is full; the command moves over the last slot.
                a.UISettings.SetSlot(new MechanicActionBarSlotAbility { Ability = ((MechanicActionBarSlotAbility)filler).Ability, Unit = a }, free);
                filled.Add(free);
                full["full"] = product.FlyCommandPlace(a, out bool overlayFull);
                full["fullOverlay"] = overlayFull;
                full["shown"] = product.FlyCommandShown(a);
                string[] storedFull = StoredShortcuts(a);
                full["click"] = product.ClickFlyCommand(a);
                yield return Seconds(1.2f);
                full["onSpell"] = product.FlyingOnSpell(a);
                full["land"] = product.ClickFlyCommand(a);
                yield return Seconds(1.5f);
                full["lastStoredBefore"] = lastStored;
                var snapshot = SavedFlightState.Unrelated(product.FlySpellAbilityGuid, Tuple.Create("recipient", a));
                string final = (slots.Length - 1) + "|";
                full["storedUnderOverlay"] = snapshot["toolbar"]["recipient"].Values<string>().SingleOrDefault(v => v.StartsWith(final, StringComparison.Ordinal));
                full["renderedOverlay"] = snapshot["flightActions"]["recipient"]["actions"].Values<string>().SingleOrDefault(v => v.StartsWith(final + "Fly command|", StringComparison.Ordinal));
                full["storedUnchanged"] = storedFull.SequenceEqual(StoredShortcuts(a));
                full["lastSlotStillStored"] = storedFull.Last().StartsWith((slots.Length - 1) + "|", StringComparison.Ordinal);
                Check("fly ui: with one free slot the command shows there; once a shortcut fills it the command is drawn over the full bar's last slot, still takes off and lands, and every stored shortcut is unchanged",
                    (int)full["oneFree"] == free && !overlayOne && (int)full["full"] == slots.Length - 1 && overlayFull && ((string)full["click"] ?? "").Contains("|TakeOff|")
                    && (bool)full["onSpell"] && ((string)full["land"] ?? "").Contains("|Land|") && (bool)full["storedUnchanged"] && (bool)full["lastSlotStillStored"]
                    && (string)full["storedUnderOverlay"] == storedFull.Last() && (string)full["renderedOverlay"] != null, full);
            }
            finally
            {
                foreach (int i in filled) a.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = a }, i);
                full["restored"] = StoredShortcuts(a).Length;
                full["ability"] = ability;
            }
        }

        /// <summary>The Wings toolbar beside an active Fly (Codex R1-F4): a Wings action stays a Wings action, its icon lit only on the Wings.</summary>
        private IEnumerator WingsToolbarBesideFly(UnitEntityData a, ActivatableAbility wings, JObject record)
        {
            var w = new JObject();
            record["wingsToolbar"] = w;
            if (wings == null) { w["wings"] = "none"; yield break; }
            if (wings.IsOn) wings.IsOn = false;
            yield return Seconds(1f);
            w["placed"] = EnsureWingsSlot(a, wings);
            Select(a);
            yield return Seconds(0.8f);
            ActionBarSlot wingsSlot = WingsSlot(a, wings);
            JObject hover = Hover(wingsSlot);
            Unhover(wingsSlot);
            w["hoverOffWithFly"] = hover;
            // Wings off, Fly active, on the ground: the Wings action turns the Wings on and takes off on them, not on the spell.
            w["click"] = UiClick(wingsSlot);
            yield return Seconds(0.2f);
            w["pending"] = product.WingsLastClick;
            yield return Seconds(2.5f);
            w["source"] = product.SourcedFlightOf(a);
            w["onSpell"] = product.FlyingOnSpell(a);
            w["wingsState"] = FlyUiState(WingsSlot(a, wings));
            w["flyState"] = FlyUiState(FlyUiSlot(a));
            w["wingsLit"] = w["wingsState"]["lit"];
            w["flyLit"] = w["flyState"]["lit"];
            Check("fly ui: with the Wings off and Fly on, the Wings action turns the Wings on and takes off on the Wings (never the spell); the Wings icon is lit and the Fly command is not",
                ((string)hover["hint"] ?? "").Length > 0 && ((string)w["source"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal) && !(bool)w["onSpell"]
                && (bool?)w["wingsLit"] == true && (bool?)w["flyLit"] == false, w);
            w["landWings"] = UiClick(WingsSlot(a, wings));
            yield return Seconds(1.5f);
            // Both on; the flight on the spell: the Wings action refuses it and its icon is not lit.
            w["flyTakeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            JObject hoverOnSpell = Hover(WingsSlot(a, wings));
            Unhover(WingsSlot(a, wings));
            w["hoverOnSpell"] = hoverOnSpell;
            w["refusedClick"] = UiClick(WingsSlot(a, wings));
            yield return Seconds(0.5f);
            w["stillOnSpell"] = product.FlyingOnSpell(a);
            w["wingsStateOnSpell"] = FlyUiState(WingsSlot(a, wings));
            w["flyStateOnSpell"] = FlyUiState(FlyUiSlot(a));
            w["wingsLitOnSpell"] = w["wingsStateOnSpell"]["lit"];
            w["flyLitOnSpell"] = w["flyStateOnSpell"]["lit"];
            Check("fly ui: on the spell with the Wings also on, the Wings action refuses that flight (no landing), its icon is not lit, and the Fly command is",
                ((string)w["flyTakeoff"] ?? "").Contains("|TakeOff|") && ((string)hoverOnSpell["hint"] ?? "").Contains("Fly spell")
                && ((string)w["refusedClick"]["wingsClick"] ?? "").Contains("Fly spell") && (bool)w["stillOnSpell"] && (bool?)w["wingsLitOnSpell"] == false && (bool?)w["flyLitOnSpell"] == true, w);
            product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            wings.IsOn = false;
            yield return Seconds(1f);
        }
    }
}
