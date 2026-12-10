using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-2 native scenario ("s05-toolbar", run as "s05-toolbar-open" in the qualified open area): the action bar's Wings
    /// icon takes off and lands. A (Red Draconic Wings) and B (Demon Wings) are granted their Wings inside the isolated copy;
    /// the icon is the game's own action bar slot for that ability (placed by the game, or by the harness as the player's
    /// drag would). Every click is the UGUI event sequence a left mouse press sends to the slot's button (pointer down, up,
    /// click) through the game's event system; hovering is the pointer-enter event. Out of combat: granting and redrawing
    /// never take off; the grounded icon is unlit and offers the takeoff; a click takes off to 0.5 m (the minimum airborne
    /// height) and lights it; the next lands, unlit, with the Wings still on; with the Wings toggled off one click turns
    /// them on and takes off, and a second click meanwhile orders nothing; B takes off and lands on its own; a press held
    /// while the selection changes orders nobody. In native turn-based combat on A's turn: the takeoff spends exactly its
    /// quoted movement (0.5 m); A is then brought to 3.0 m by an explicit, charged altitude so the landing stages keep
    /// their height; a landing with too little movement is refused with its reason (height, light and movement
    /// unchanged), and on a fresh turn the landing spends exactly its quote.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private readonly List<JObject> toolbarClicks = new List<JObject>();

        private IEnumerator Toolbar(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "toolbar", ["toolbar"] = record });
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            EnsureMoveOrderCounter();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landToolbarParticipants", () => LandIfHeld(a, b)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            ActivatableAbility wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            yield return Seconds(1f);
            var setup = new JObject
            {
                ["foreground"] = foreground,
                ["wingsActionReady"] = product.WingsActionReady,
                ["wingsActionStatus"] = product.WingsActionStatus,
                ["aIsOnAfterGrant"] = wingsA?.IsOn,
                ["bIsOnAfterGrant"] = wingsB?.IsOn,
                ["aGroundedAfterGrant"] = LandedUnit(a),
                ["bGroundedAfterGrant"] = LandedUnit(b),
            };
            record["setup"] = setup;
            Select(a);
            yield return Seconds(1f);
            setup["aSlot"] = EnsureWingsSlot(a, wingsA);
            Select(b);
            yield return Seconds(1f);
            setup["bSlot"] = EnsureWingsSlot(b, wingsB);
            // Test setup: B's Wings on the same bar position as A's, as a player could arrange them, so a press held on A's icon
            // while the selection changes to B ends on B's Wings icon (the guard's case).
            int indexA = WingsIndex(a, wingsA);
            setup["aIndex"] = indexA;
            if (indexA >= 0 && WingsIndex(b, wingsB) != indexA)
            {
                b.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility { ActivatableAbility = wingsB, Unit = b }, indexA);
                setup["bMovedToIndex"] = indexA;
            }

            setup["bIndex"] = WingsIndex(b, wingsB);
            // A redraw (selection back and forth) must not take off either.
            Select(a);
            yield return Seconds(1f);
            ActionBarSlot slotA = WingsSlot(a, wingsA);
            setup["aSlotAfterRedraw"] = SlotState(slotA);
            setup["aGroundedAfterRedraw"] = LandedUnit(a);
            setup["bGroundedAfterRedraw"] = LandedUnit(b);
            setup["expectedGraph"] = ExpectedGraph(setup);
            bool ready = (string)setup["expectedGraph"] != null && product.WingsActionReady && wingsA != null && wingsB != null && slotA != null && (bool)setup["aGroundedAfterGrant"] && (bool)setup["bGroundedAfterGrant"]
                && (bool)setup["aGroundedAfterRedraw"] && (bool)setup["bGroundedAfterRedraw"];
            Check("toolbar setup: A and B have their Wings icon on the action bar; granting and redrawing took nobody off; the stack is the one the launcher staged", ready, setup);
            if (!ready) yield break;

            // 1. Grounded with Wings: unlit, and the hover offers the takeoff.
            if (!wingsA.IsOn) wingsA.IsOn = true;
            yield return Seconds(1f);
            JObject groundedState = SlotState(slotA);
            int hoverTakeoffFrame = Time.frameCount;
            JObject hoverTakeoff = Hover(slotA);
            yield return null;
            yield return null;
            hoverTakeoff["drawn"] = product.WingsLastDrawnFrame > hoverTakeoffFrame ? product.WingsLastDrawnHint : null;
            yield return Shot("t01-hover-takeoff");
            Unhover(slotA);
            record["groundedHover"] = new JObject { ["slot"] = groundedState, ["hover"] = hoverTakeoff };
            Check("toolbar: grounded with Wings on, A's icon is unlit and hovering it offers Take off to 0.5 m, free out of combat",
                (bool?)groundedState["lit"] == false && (bool?)groundedState["activeMarkShown"] == false && ((string)hoverTakeoff["drawn"] ?? "").Contains("take off to 0.5 m") && ((string)hoverTakeoff["drawn"] ?? "").Contains("Free out of combat"),
                record["groundedHover"]);

            // 2. A click takes off and lights the icon; the next lands, unlit, with the Wings still on.
            yield return ClickSlot(a, slotA, record, "takeoffClick");
            yield return Seconds(2.5f);
            JObject afterTakeoff = SlotState(slotA);
            afterTakeoff["altitude"] = product.OwnedAltitude(a);
            afterTakeoff["wingsOn"] = wingsA.IsOn;
            int afterTakeoffFrame = Time.frameCount;
            afterTakeoff["hover"] = Hover(slotA);
            yield return null;
            yield return null;
            afterTakeoff["hover"]["drawn"] = product.WingsLastDrawnFrame > afterTakeoffFrame ? product.WingsLastDrawnHint : null;
            yield return Shot("t02-airborne-lit");
            Unhover(slotA);
            record["afterTakeoff"] = afterTakeoff;
            Check("toolbar: a click on A's Wings icon took A off to 0.5 m and lit the icon, which now offers Land",
                LastToolbarClickReached() && ReachedStep(a, PlayerTakeoffAltitude) && (bool?)afterTakeoff["lit"] == true && (bool?)afterTakeoff["activeMarkShown"] == true && ((string)afterTakeoff["hover"]["drawn"] ?? "").Contains("land from 0.5 m"), afterTakeoff);

            yield return ClickSlot(a, slotA, record, "landClick");
            yield return Seconds(3f);
            JObject afterLanding = SlotState(slotA);
            afterLanding["landed"] = LandedUnit(a);
            afterLanding["wingsOn"] = wingsA.IsOn;
            afterLanding["source"] = product.ActiveFlightSource(a);
            record["afterLanding"] = afterLanding;
            Check("toolbar: the next click landed A, the icon is unlit, and the Wings are still on",
                LastToolbarClickReached() && (bool)afterLanding["landed"] && (bool?)afterLanding["lit"] == false && (bool?)afterLanding["activeMarkShown"] == false && wingsA.IsOn && (string)afterLanding["source"] != null, afterLanding);

            // 3. Wings toggled off: one click turns them on and takes off; a second click meanwhile orders nothing.
            wingsA.IsOn = false;
            yield return Seconds(1.5f);
            var fromOff = new JObject { ["isOnBefore"] = wingsA.IsOn, ["sourceBefore"] = product.ActiveFlightSource(a) };
            record["fromOff"] = fromOff;
            long eventsBefore = product.EventsRecorded;
            yield return ClickSlot(a, slotA, fromOff, "first", wait: false);
            fromOff["pendingAfterFirst"] = product.WingsTakeoffPending(a);
            fromOff["firstOutcome"] = product.WingsLastClick;
            yield return ClickSlot(a, slotA, fromOff, "second", wait: false);
            fromOff["secondOutcome"] = product.WingsLastClick;
            yield return Seconds(3f);
            fromOff["altitude"] = product.OwnedAltitude(a);
            fromOff["isOnAfter"] = wingsA.IsOn;
            fromOff["newEvents"] = new JArray(product.RecentEvents().Reverse().Take((int)Math.Min(20, product.EventsRecorded - eventsBefore)).Reverse());
            int takeoffs = ((JArray)fromOff["newEvents"]).Count(e => ((string)e).IndexOf("takeoff", StringComparison.OrdinalIgnoreCase) >= 0 || ((string)e).IndexOf("took off", StringComparison.OrdinalIgnoreCase) >= 0);
            fromOff["takeoffEvents"] = takeoffs;
            // The game applies the buff as the toggle turns on, so the takeoff may complete within the click (run
            // 20261208T232853Z); either way the second click, during the transition, orders nothing.
            Check("toolbar: with the Wings off, one click turned them on and took A off to 0.5 m; a second click meanwhile ordered nothing",
                (bool?)fromOff["isOnBefore"] == false && (string)fromOff["sourceBefore"] == null && ((string)fromOff["firstOutcome"] ?? "").Contains("|ActivateThenTakeOff|")
                && ((string)fromOff["secondOutcome"] ?? "").Contains("|Busy|") && takeoffs == 1 && ReachedStep(a, PlayerTakeoffAltitude) && wingsA.IsOn, fromOff);
            yield return ClickSlot(a, slotA, fromOff, "land");
            yield return Seconds(3f);

            // 4. B on its own.
            var other = new JObject();
            record["b"] = other;
            if (!wingsB.IsOn) wingsB.IsOn = true;
            Select(b);
            yield return Seconds(1f);
            ActionBarSlot slotB = WingsSlot(b, wingsB);
            yield return ClickSlot(b, slotB, other, "takeoff");
            yield return Seconds(2.5f);
            other["bAltitude"] = product.OwnedAltitude(b);
            other["aGrounded"] = LandedUnit(a);
            other["slot"] = SlotState(slotB);
            yield return ClickSlot(b, slotB, other, "land");
            yield return Seconds(3f);
            other["bLanded"] = LandedUnit(b);
            Check("toolbar: B's own Wings icon took B off and landed it while A stayed grounded",
                slotB != null && Near((float?)other["bAltitude"], PlayerTakeoffAltitude) && (bool)other["aGrounded"] && (bool?)other["slot"]["lit"] == true && (bool?)other["slot"]["activeMarkShown"] == true && (bool)other["bLanded"], other);

            // 5. A press on A's icon held while the selection changes to B: the click that ends it orders nobody.
            var held = new JObject();
            record["heldSelection"] = held;
            Select(a);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);
            int refusalsBefore = product.WingsHeldSelectionRefusals;
            int heldOrders = MoveOrderCounter.Count;
            Vector3 heldStartA = a.Position, heldStartB = b.Position;
            PointerEventData press = SlotDown(slotA);
            held["pressHandled"] = press != null;
            held["pressedSlotShows"] = SlotState(slotA);
            Select(b);
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            yield return Seconds(1f);
            held["slotShowsAtRelease"] = SlotState(slotA);
            bool released = SlotRelease(slotA, press);
            yield return Seconds(2f);
            held["released"] = released;
            held["aGrounded"] = LandedUnit(a);
            held["bGrounded"] = LandedUnit(b);
            held["refusals"] = product.WingsHeldSelectionRefusals - refusalsBefore;
            held["moveOrders"] = MoveOrderCounter.Count - heldOrders;
            held["moved"] = Math.Max((a.Position - heldStartA).To2D().magnitude, (b.Position - heldStartB).To2D().magnitude);
            held["lastClick"] = product.WingsLastClick;
            Check("toolbar: a press on A's Wings icon held while the selection changed to B ordered nobody",
                press != null && released && (string)held["pressedSlotShows"]["unit"] == a.CharacterName && (string)held["slotShowsAtRelease"]["unit"] == b.CharacterName
                && (string)held["slotShowsAtRelease"]["ability"] == wingsB.Blueprint.name && (int)held["refusals"] == 1 && (int)held["moveOrders"] == 0 && (float)held["moved"] < 0.05f && (bool)held["aGrounded"] && (bool)held["bGrounded"], held);

            // 5b. A press on one of A's other abilities, held while the selection changes to B whose Wings sit in that bar
            // position (test setup): the release orders nobody and changes no toggle.
            var otherHeld = new JObject();
            record["heldOtherToWings"] = otherHeld;
            Select(a);
            yield return Seconds(1f);
            int otherIndex = -1;
            for (int index = 0; index < 12 && otherIndex < 0; index++)
            {
                MechanicActionBarSlot m = a.UISettings.GetSlot(index, a);
                if (!(m is MechanicActionBarSlotEmpty) && !(m is MechanicActionBarSlotActivableAbility w && ReferenceEquals(w.ActivatableAbility, wingsA))) otherIndex = index;
            }

            otherHeld["aOtherIndex"] = otherIndex;
            if (otherIndex >= 0)
            {
                b.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility { ActivatableAbility = wingsB, Unit = b }, otherIndex);
                yield return Seconds(0.5f);
                ActionBarSlot otherSlot = UnityEngine.Object.FindObjectsOfType<ActionBarSlot>().FirstOrDefault(sl => sl.MechanicSlot != null && ReferenceEquals(sl.MechanicSlot.Unit, a)
                    && ReferenceEquals(sl.MechanicSlot, a.UISettings.GetSlot(otherIndex, a)));
                otherHeld["slotFound"] = otherSlot != null;
                otherHeld["pressedShows"] = otherSlot == null ? null : new JObject { ["unit"] = otherSlot.MechanicSlot?.Unit?.CharacterName, ["type"] = otherSlot.MechanicSlot?.GetType().Name };
                var aToggles = a.Descriptor.ActivatableAbilities.Enumerable.ToDictionary(x => x, x => x.IsOn);
                bool bOnBefore = wingsB.IsOn;
                int refusalsBeforeOther = product.WingsHeldSelectionRefusals;
                int ordersBeforeOther = MoveOrderCounter.Count;
                PointerEventData otherPress = SlotDown(otherSlot);
                Select(b);
                Game.Instance.UI.SelectionManager.UnselectUnit(a);
                yield return Seconds(1f);
                otherHeld["releaseShows"] = otherSlot == null ? null : SlotState(otherSlot);
                bool otherReleased = SlotRelease(otherSlot, otherPress);
                yield return Seconds(2f);
                otherHeld["released"] = otherReleased;
                otherHeld["refusals"] = product.WingsHeldSelectionRefusals - refusalsBeforeOther;
                otherHeld["moveOrders"] = MoveOrderCounter.Count - ordersBeforeOther;
                otherHeld["aGrounded"] = LandedUnit(a);
                otherHeld["bGrounded"] = LandedUnit(b);
                otherHeld["bToggleUnchanged"] = wingsB.IsOn == bOnBefore;
                otherHeld["aTogglesUnchanged"] = aToggles.All(kv => kv.Key.IsOn == kv.Value);
                Check("toolbar: a press on another of A's abilities held while the selection changed to B's Wings in that position ordered nobody and changed no toggle",
                    otherPress != null && otherReleased && (string)otherHeld["releaseShows"]?["ability"] == wingsB.Blueprint.name && (int)otherHeld["refusals"] == 1
                    && (int)otherHeld["moveOrders"] == 0 && (bool)otherHeld["aGrounded"] && (bool)otherHeld["bGrounded"] && (bool)otherHeld["bToggleUnchanged"] && (bool)otherHeld["aTogglesUnchanged"], otherHeld);
            }
            else
            {
                Check("toolbar: a press on another of A's abilities held while the selection changed to B's Wings in that position ordered nobody and changed no toggle", false, otherHeld);
            }

            // 5c. A press bound to what it showed (owner review, finding 1): the same character's order or height changing
            // between pointer-down and pointer-up (a key command, as Page Up gives) makes the release order nothing.
            var bound = new JObject();
            record["heldBound"] = bound;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);
            int changeBefore = product.WingsHeldChangeRefusals;
            int boundOrders = MoveOrderCounter.Count;
            Vector3 boundStart = a.Position;
            // (i) Pressed while grounded (a takeoff); the key takes A off; the release must not land.
            bound["groundedBefore"] = LandedUnit(a);
            PointerEventData takeoffPress = SlotDown(slotA);
            bound["keyTakeoff"] = product.Command(a, "ascend");
            yield return Seconds(1.5f);
            bound["heightAfterKey"] = product.OwnedAltitude(a);
            bool takeoffReleased = SlotRelease(slotA, takeoffPress);
            bound["takeoffPressOutcome"] = product.WingsLastClick;
            yield return Seconds(2f);
            bound["heightAfterTakeoffRelease"] = product.OwnedAltitude(a);
            bound["refusalsAfterFirst"] = product.WingsHeldChangeRefusals - changeBefore;
            // (ii) Pressed while flying at 0.5 m (a landing from 0.5 m); the key climbs to 1.5 m; the release must not land.
            PointerEventData landPress = SlotDown(slotA);
            bound["keyClimb"] = product.Command(a, "ascend");
            yield return Seconds(1.5f);
            bound["heightAfterClimb"] = product.OwnedAltitude(a);
            bool landReleased = SlotRelease(slotA, landPress);
            bound["landPressOutcome"] = product.WingsLastClick;
            yield return Seconds(2f);
            bound["heightAfterLandRelease"] = product.OwnedAltitude(a);
            bound["refusals"] = product.WingsHeldChangeRefusals - changeBefore;
            bound["moveOrders"] = MoveOrderCounter.Count - boundOrders;
            bound["moved"] = (a.Position - boundStart).To2D().magnitude;
            // (iii) A fresh, unchanged press still lands.
            yield return ClickSlot(a, slotA, bound, "freshLand");
            yield return Seconds(3f);
            bound["groundedAfterFresh"] = LandedUnit(a);
            bound["wingsStillOn"] = wingsA.IsOn;
            Check("toolbar: a held press is bound to what it showed: a takeoff press released after a key took A off did not land; a landing press released after a key climb did not land; a fresh press landed",
                (bool)bound["groundedBefore"] && takeoffPress != null && takeoffReleased && Near((float?)bound["heightAfterKey"], 0.5f) && Near((float?)bound["heightAfterTakeoffRelease"], 0.5f)
                && (int)bound["refusalsAfterFirst"] == 1 && ((string)bound["takeoffPressOutcome"] ?? "").Contains("HeldActionChanged")
                && landPress != null && landReleased && Near((float?)bound["heightAfterClimb"], 1.5f) && Near((float?)bound["heightAfterLandRelease"], 1.5f)
                && (int)bound["refusals"] == 2 && ((string)bound["landPressOutcome"] ?? "").Contains("HeldActionChanged")
                && (int)bound["moveOrders"] == 0 && (float)bound["moved"] < 0.05f && (int)bound["freshLand"]["handled"] == 1 && (bool)bound["groundedAfterFresh"] && (bool)bound["wingsStillOn"], bound);

            // 5d. A press on A's Wings icon whose bar position is given another of A's abilities while the button is held
            // (same selection): the release triggers nothing, neither the Wings nor the ability now shown.
            var reboundCase = new JObject();
            record["heldRebound"] = reboundCase;
            Select(a);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);
            int wingsAt = WingsIndex(a, wingsA);
            MechanicActionBarSlot replacement = null;
            for (int index = 0; index < 12 && replacement == null; index++)
            {
                MechanicActionBarSlot m = a.UISettings.GetSlot(index, a);
                if (index != wingsAt && !(m is MechanicActionBarSlotEmpty) && !(m is MechanicActionBarSlotActivableAbility w && ReferenceEquals(w.ActivatableAbility, wingsA))) replacement = m;
            }

            reboundCase["wingsIndex"] = wingsAt;
            reboundCase["replacementType"] = replacement?.GetType().Name;
            if (slotA != null && wingsAt >= 0 && replacement != null)
            {
                var togglesBefore = a.Descriptor.ActivatableAbilities.Enumerable.ToDictionary(x => x, x => x.IsOn);
                int refusalsBeforeRebound = product.WingsHeldSelectionRefusals, handledBefore = product.WingsClicksHandled, ordersBeforeRebound = MoveOrderCounter.Count;
                int commandsBefore = a.Commands.Raw.Count(c => c != null);
                PointerEventData reboundPress = SlotDown(slotA);
                // The bar position and the physical button are both given the other ability (the bar does not redraw from
                // its settings without a selection change: run 20261209T153026Z).
                ActionBarSlot heldButton = slotA;
                MechanicActionBarSlot wingsBinding = heldButton.MechanicSlot;
                a.UISettings.SetSlot(replacement, wingsAt);
                heldButton.MechanicSlot = replacement;
                yield return Seconds(1f);
                reboundCase["buttonShowsAtRelease"] = SlotState(slotA);
                bool reboundReleased = SlotRelease(slotA, reboundPress);
                yield return Seconds(1.5f);
                reboundCase["released"] = reboundReleased;
                reboundCase["refusals"] = product.WingsHeldSelectionRefusals - refusalsBeforeRebound;
                reboundCase["wingsClicksHandled"] = product.WingsClicksHandled - handledBefore;
                reboundCase["lastClick"] = product.WingsLastClick;
                reboundCase["moveOrders"] = MoveOrderCounter.Count - ordersBeforeRebound;
                reboundCase["commandsStarted"] = a.Commands.Raw.Count(c => c != null) - commandsBefore;
                reboundCase["togglesUnchanged"] = togglesBefore.All(kv => kv.Key.IsOn == kv.Value);
                reboundCase["aGrounded"] = LandedUnit(a);
                a.UISettings.SetSlot(wingsBinding, wingsAt);
                heldButton.MechanicSlot = wingsBinding;
                yield return Seconds(1f);
                slotA = WingsSlot(a, wingsA);
                reboundCase["wingsSlotRestored"] = slotA != null;
                Check("toolbar: a press on A's Wings icon whose button was given another of A's abilities while held triggered nothing",
                    reboundPress != null && reboundReleased && (string)reboundCase["buttonShowsAtRelease"]?["ability"] != wingsA.Blueprint.name
                    && (int)reboundCase["refusals"] == 1 && (int)reboundCase["wingsClicksHandled"] == 0 && ((string)reboundCase["lastClick"] ?? "").Contains("HeldSlotChanged")
                    && (int)reboundCase["moveOrders"] == 0 && (int)reboundCase["commandsStarted"] <= 0 && (bool)reboundCase["togglesUnchanged"] && (bool)reboundCase["aGrounded"]
                    && (bool)reboundCase["wingsSlotRestored"], reboundCase);
            }
            else
            {
                Check("toolbar: a press on A's Wings icon whose button was given another of A's abilities while held triggered nothing", false, reboundCase);
            }

            // 6. Native turn-based combat on A's turn, A grounded.
            var combat = new JObject();
            record["combat"] = combat;
            Select(a);
            yield return Seconds(0.5f);
            EnableTurnBased();
            Vector3 away = a.View.transform.forward;
            away.y = 0f;
            away.Normalize();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - away * 4f);
            if (enemy == null)
            {
                Check("toolbar combat setup: native turn-based combat on A's turn, A grounded", false, combat);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            Check("toolbar combat setup: native turn-based combat on A's turn, A grounded", TurnBasedReady() && turn?.Unit == a && LandedUnit(a), combat);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);

            float speed = a.CurrentSpeedMps;
            float before = turn.GetRemainingTime();
            int hoverPaidFrame = Time.frameCount;
            JObject hoverPaid = Hover(slotA);
            yield return null;
            yield return null;
            hoverPaid["drawn"] = product.WingsLastDrawnFrame > hoverPaidFrame ? product.WingsLastDrawnHint : null;
            Unhover(slotA);
            string expectedTakeoffCost = "Costs " + FeetText(PlayerTakeoffAltitude) + " of movement; " + FeetText(before * speed) + " left this turn.";
            hoverPaid["expected"] = expectedTakeoffCost;
            combat["takeoffHover"] = hoverPaid;
            yield return ClickSlot(a, slotA, combat, "takeoff");
            yield return Seconds(2.5f);
            float after = turn.GetRemainingTime();
            combat["takeoffSpentSeconds"] = before - after;
            combat["takeoffExpectedSeconds"] = PlayerTakeoffAltitude / speed;
            combat["altitude"] = product.OwnedAltitude(a);
            Check("toolbar combat: the Wings icon showed the takeoff's cost, took A off to 0.5 m and spent exactly the quoted movement",
                ((string)hoverPaid["drawn"] ?? "").Contains("take off to 0.5 m") && ((string)hoverPaid["drawn"] ?? "").Contains(expectedTakeoffCost) && Near(product.OwnedAltitude(a), PlayerTakeoffAltitude)
                && Near(before - after, PlayerTakeoffAltitude / speed, 0.01f), combat);

            // The landing stages below keep their height: a landing from 3.0 m that less than 3 m of movement cannot pay,
            // and its exact cost on a fresh turn. A is brought there by an explicit altitude, charged its 2.5 m like any
            // climb on A's own turn (the turn's movement left is read before and after it).
            var climbTo3 = new JObject();
            combat["climbTo3"] = climbTo3;
            float climbBefore = turn.GetRemainingTime();
            yield return ClimbToStageAltitude(a, climbTo3);
            climbTo3["spentSeconds"] = climbBefore - turn.GetRemainingTime();
            climbTo3["expectedSeconds"] = (StageAltitude - PlayerTakeoffAltitude) / speed;
            Check("toolbar combat: from the 0.5 m takeoff an explicit altitude brought A to 3.0 m for the landing stages, charged its 2.5 m",
                ClimbedToStageAltitude(climbTo3) && Near(climbBefore - turn.GetRemainingTime(), (StageAltitude - PlayerTakeoffAltitude) / speed, 0.01f), climbTo3);

            // Walk until less than 3 m of movement is left, then try to land.
            var walks = new JArray();
            combat["walks"] = walks;
            for (int leg = 0; leg < 5 && turn.GetRemainingTime() * a.CurrentSpeedMps >= 3f; leg++)
            {
                Vector3 from = a.Position;
                float metres = Math.Min(4f, turn.GetRemainingTime() * a.CurrentSpeedMps - 1.5f);
                Vector3 destination = ObstacleAnalyzer.GetNearestNode(from + away * Math.Max(0.5f, metres)).clampedPosition;
                var walk = new UnitMoveTo(destination, 0.3f) { ForcedPath = new ForcedPath(new List<Vector3> { from, destination }) };
                a.Commands.Run(walk);
                for (float w = 0f; w < 10f && !walk.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                yield return Seconds(0.5f);
                walks.Add(new JObject { ["ordered"] = metres, ["remainingAfter"] = turn.GetRemainingTime() });
            }

            float short_ = turn.GetRemainingTime();
            int hoverRefusedFrame = Time.frameCount;
            JObject hoverRefused = Hover(slotA);
            yield return null;
            yield return null;
            hoverRefused["drawn"] = product.WingsLastDrawnFrame > hoverRefusedFrame ? product.WingsLastDrawnHint : null;
            Unhover(slotA);
            combat["refusedHover"] = hoverRefused;
            yield return ClickSlot(a, slotA, combat, "refusedLanding");
            yield return Seconds(1f);
            combat["afterRefused"] = SlotState(slotA);
            combat["altitudeAfterRefused"] = product.OwnedAltitude(a);
            combat["remainingBeforeRefused"] = short_;
            combat["remainingAfterRefused"] = turn.GetRemainingTime();
            combat["refusedMessage"] = product.WingsLastClick;
            Check("toolbar combat: with too little movement the Wings icon refused the landing with its reason; height, light and movement unchanged",
                short_ * speed < 3f && ((string)hoverRefused["drawn"] ?? "").Contains("land from 3.0 m") && ((string)hoverRefused["drawn"] ?? "").Contains("Refused: not enough movement left") && ((string)combat["refusedMessage"] ?? "").Contains("not enough movement left")
                && Near(product.OwnedAltitude(a), 3f) && (bool?)combat["afterRefused"]["lit"] == true && (bool?)combat["afterRefused"]["activeMarkShown"] == true && turn.GetRemainingTime() == short_, combat);

            // A press that showed a refusal (owner review): the landing is refused for too little movement when the button
            // goes down; while it is held, the turn's movement is raised through the engine's own movement cooldown (test
            // setup), so the same landing, from the same height at the same cost, is now allowed. The release must not land.
            var cleared = new JObject();
            combat["refusalClearedWhileHeld"] = cleared;
            int changeRefusalsBefore = product.WingsHeldChangeRefusals;
            cleared["hintAtPress"] = product.WingsHint(a);
            PointerEventData refusedPress = SlotDown(slotA);
            float raise = Math.Max(0f, 6f / Math.Max(0.01f, speed) - turn.GetRemainingTime());
            a.CombatState.Cooldown.MoveAction -= raise;
            turn.ActionsStates.UpdateMoveDistance();
            yield return Seconds(0.5f);
            float raised = turn.GetRemainingTime();
            cleared["remainingMetresAtPress"] = short_ * speed;
            cleared["remainingMetresAtRelease"] = raised * speed;
            cleared["hintAtRelease"] = product.WingsHint(a);
            bool refusedReleased = SlotRelease(slotA, refusedPress);
            cleared["outcome"] = product.WingsLastClick;
            yield return Seconds(2f);
            cleared["released"] = refusedReleased;
            cleared["refusals"] = product.WingsHeldChangeRefusals - changeRefusalsBefore;
            cleared["altitudeAfter"] = product.OwnedAltitude(a);
            cleared["movementUnchangedByRelease"] = turn.GetRemainingTime() == raised;
            cleared["slotAfter"] = SlotState(slotA);
            Check("toolbar combat: a press that showed a refused landing did not land when the refusal cleared while the button was held",
                refusedPress != null && refusedReleased && ((string)cleared["hintAtPress"] ?? "").Contains("Refused") && !((string)cleared["hintAtRelease"] ?? "").Contains("Refused")
                && ((string)cleared["hintAtRelease"] ?? "").Contains("land from 3.0 m") && (int)cleared["refusals"] == 1 && ((string)cleared["outcome"] ?? "").Contains("HeldActionChanged")
                && Near(product.OwnedAltitude(a), 3f) && (bool)cleared["movementUnchangedByRelease"] && (bool?)cleared["slotAfter"]["lit"] == true, cleared);

            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            if (next?.Unit != a)
            {
                Check("toolbar combat: on a fresh turn the Wings icon landed A and spent exactly the quoted movement", false, combat);
                yield break;
            }

            Select(a);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);
            float landBefore = next.GetRemainingTime();
            float landSpeed = a.CurrentSpeedMps;
            int hoverLandFrame = Time.frameCount;
            JObject hoverLand = Hover(slotA);
            yield return null;
            yield return null;
            hoverLand["drawn"] = product.WingsLastDrawnFrame > hoverLandFrame ? product.WingsLastDrawnHint : null;
            Unhover(slotA);
            string expectedLandCost = "Costs " + FeetText(3f) + " of movement; " + FeetText(landBefore * landSpeed) + " left this turn.";
            hoverLand["expected"] = expectedLandCost;
            combat["landHover"] = hoverLand;
            yield return ClickSlot(a, slotA, combat, "landing");
            yield return Seconds(3f);
            combat["landSpentSeconds"] = landBefore - next.GetRemainingTime();
            combat["landExpectedSeconds"] = 3f / landSpeed;
            combat["landed"] = LandedUnit(a);
            combat["afterLanding"] = SlotState(slotA);
            yield return Shot("t03-landed-in-combat");
            Check("toolbar combat: on a fresh turn the Wings icon landed A and spent exactly the quoted movement",
                ((string)hoverLand["drawn"] ?? "").Contains("land from 3.0 m") && ((string)hoverLand["drawn"] ?? "").Contains(expectedLandCost) && (bool)combat["landed"] && (bool?)combat["afterLanding"]["lit"] == false && (bool?)combat["afterLanding"]["activeMarkShown"] == false
                && Near(landBefore - next.GetRemainingTime(), 3f / landSpeed, 0.01f), combat);

            record["clicks"] = new JArray(toolbarClicks);
            Check("toolbar: every click was the game's UGUI event sequence on the slot's own button, and none dispatched a move order or moved the character",
                toolbarClicks.Count >= 10 && toolbarClicks.All(c => (bool)c["pressHandled"] && (bool)c["released"] && (int)c["handled"] == 1 && (int)c["moveOrders"] == 0 && (float)c["moved"] < 0.05f), record["clicks"]);
        }

        /// <summary>The game's UI action bar slot showing the unit's Wings ability now, or null.</summary>
        private static ActionBarSlot WingsSlot(UnitEntityData unit, ActivatableAbility ability) =>
            UnityEngine.Object.FindObjectsOfType<ActionBarSlot>().FirstOrDefault(s => s.MechanicSlot is MechanicActionBarSlotActivableAbility m
                && ReferenceEquals(m.ActivatableAbility, ability) && ReferenceEquals(m.Unit, unit) && s.gameObject.activeInHierarchy);

        /// <summary>Finds the Wings icon the game placed, or places it in the first empty slot as a player's drag would.</summary>
        private JObject EnsureWingsSlot(UnitEntityData unit, ActivatableAbility ability)
        {
            var json = new JObject();
            if (ability == null) return json;
            ActionBarSlot existing = WingsSlot(unit, ability);
            json["placedByGame"] = existing != null;
            if (existing == null)
            {
                for (int index = 0; index < 12; index++)
                {
                    if (!(unit.UISettings.GetSlot(index, unit) is MechanicActionBarSlotEmpty)) continue;
                    unit.UISettings.SetSlot(new MechanicActionBarSlotActivableAbility { ActivatableAbility = ability, Unit = unit }, index);
                    json["placedByHarnessAt"] = index;
                    break;
                }
            }

            return json;
        }

        private static JObject SlotState(ActionBarSlot slot)
        {
            if (slot == null) return new JObject { ["found"] = false };
            return new JObject
            {
                ["found"] = true,
                ["unit"] = slot.MechanicSlot?.Unit?.CharacterName,
                ["ability"] = (slot.MechanicSlot as MechanicActionBarSlotActivableAbility)?.ActivatableAbility?.Blueprint.name,
                ["lit"] = slot.MechanicSlot?.IsActive(),
                // What the slot renders (the game's own Update reads IsActive): recorded to see which element shows the light.
                ["activeMarkShown"] = slot.ActiveMark != null && slot.ActiveMark.gameObject.activeInHierarchy && slot.ActiveMark.enabled,
                ["activeMarkColor"] = slot.ActiveMark == null ? null : slot.ActiveMark.color.ToString(),
                ["activeMarkSprite"] = slot.ActiveMark?.sprite?.name,
                ["iconColor"] = slot.Icon == null ? null : slot.Icon.color.ToString(),
                ["backgroundShown"] = slot.BackgroundLayer != null && slot.BackgroundLayer.gameObject.activeInHierarchy,
                ["decorationColor"] = slot.DecorationBorder == null ? null : slot.DecorationBorder.color.ToString(),
            };
        }

        /// <summary>The bar position of the unit's Wings ability, or -1.</summary>
        private static int WingsIndex(UnitEntityData unit, ActivatableAbility ability)
        {
            for (int index = 0; index < 60; index++)
            {
                if (unit.UISettings.GetSlot(index, unit) is MechanicActionBarSlotActivableAbility m && ReferenceEquals(m.ActivatableAbility, ability)) return index;
            }

            return -1;
        }

        private JObject Hover(ActionBarSlot slot)
        {
            var json = new JObject();
            GameObject target = slot?.Button?.gameObject;
            if (target == null || EventSystem.current == null) return json;
            var data = new PointerEventData(EventSystem.current);
            json["handled"] = ExecuteEvents.Execute(target, data, ExecuteEvents.pointerEnterHandler);
            json["hint"] = product.WingsHoverHint;
            return json;
        }

        private static void Unhover(ActionBarSlot slot)
        {
            GameObject target = slot?.Button?.gameObject;
            if (target == null || EventSystem.current == null) return;
            ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
        }

        private static PointerEventData SlotDown(ActionBarSlot slot)
        {
            GameObject target = slot?.Button?.gameObject;
            if (target == null || !target.activeInHierarchy || EventSystem.current == null) return null;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, eligibleForClick = true };
            data.pointerPressRaycast = new RaycastResult { gameObject = target };
            data.pointerPress = target;
            if (!ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler)) return null;
            return data;
        }

        private static bool SlotRelease(ActionBarSlot slot, PointerEventData press)
        {
            GameObject target = slot?.Button?.gameObject;
            if (target == null || press == null) return false;
            ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
            return target.activeInHierarchy && ExecuteEvents.Execute(target, press, ExecuteEvents.pointerClickHandler);
        }

        /// <summary>One click on the slot (press, release, click), recorded with the handled count, move orders and movement.</summary>
        private IEnumerator ClickSlot(UnitEntityData unit, ActionBarSlot slot, JObject into, string label, bool wait = true)
        {
            int handledBefore = product.WingsClicksHandled;
            Vector3 start = unit.Position;
            int movesBefore = MoveOrderCounter.Count;
            PointerEventData press = SlotDown(slot);
            bool released = press != null && SlotRelease(slot, press);
            var click = new JObject
            {
                ["label"] = label, ["unit"] = unit.CharacterName, ["pressHandled"] = press != null, ["released"] = released,
                ["handled"] = product.WingsClicksHandled - handledBefore, ["outcome"] = product.WingsLastClick,
            };
            if (wait) yield return Seconds(0.5f);
            else yield return null;
            click["moveOrders"] = MoveOrderCounter.Count - movesBefore;
            click["moved"] = new Vector2(unit.Position.x - start.x, unit.Position.z - start.z).magnitude;
            toolbarClicks.Add(click);
            into[label] = click;
        }

        private bool LastToolbarClickReached() => toolbarClicks.Count > 0 && (int)toolbarClicks.Last()["handled"] == 1;
    }
}
