using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06 native scenario ("s06-takeoff", run as "s06-takeoff-open" in the qualified open area): the ordinary takeoff goes
    /// to the minimum supported airborne height, 0.5 m, by every control that gives it, and costs exactly that. A (Red
    /// Draconic Wings, granted inside the isolated copy; the developer override off) has its Wings icon on the action bar.
    /// Clicks and hovers are the UGUI events of the toolbar scenario; the key path is the controls' own command, the one
    /// PageUp, PageDown and End issue (key delivery itself is "s01b-controls").
    /// <list type="bullet">
    /// <item>(a) Out of combat, grounded, Wings on: the icon's drawn hint offers a takeoff to 0.5 m, free; the click takes
    /// A off to exactly 0.5 m (carrier, entity above its surface, owned altitude); the next hint offers the landing from
    /// 0.5 m; the click lands.</item>
    /// <item>(b) The key command: from the ground to 0.5 m, again to 1.5 m, descend to 0.5 m, a further descent refused at
    /// the minimum, land. Each step is judged by the product's structured outcome and the measured state.</item>
    /// <item>(c) Wings toggled off, grounded: the hint offers the takeoff that turns the Wings on, and one click turns them
    /// on and takes off to 0.5 m.</item>
    /// <item>(d) Native turn-based combat on A's own turn, grounded: the icon's hint shows the takeoff costing 0.5 m
    /// (1.6 ft) and the click spends exactly that; the key command lands (0.5 m) and takes off again (0.5 m), by the
    /// product's outcome and the engine's debit; the icon's hint shows the landing's 0.5 m and the click spends it.</item>
    /// <item>(e) The same turn, grounded, with less than 0.5 m of movement left (a test-only adjustment of the engine's own
    /// budget field, made and undone within one frame): the icon's hint shows the takeoff refused, and the click and the
    /// key command are each refused with nothing charged and nothing changed.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator MinimumTakeoff(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "takeoff", ["takeoff"] = record });
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            EnsureMoveOrderCounter();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landTakeoffParticipants", () => LandIfHeld(a, b)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            yield return Seconds(1f);
            var setup = new JObject
            {
                ["foreground"] = foreground,
                ["wingsActionReady"] = product.WingsActionReady,
                ["wingsActionStatus"] = product.WingsActionStatus,
                ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
                ["aIsOnAfterGrant"] = wingsA?.IsOn,
                ["aGroundedAfterGrant"] = LandedUnit(a),
            };
            record["setup"] = setup;
            Select(a);
            yield return Seconds(1f);
            setup["aSlot"] = EnsureWingsSlot(a, wingsA);
            // The bar shows a slot the harness placed only after it redraws, which a selection change makes it do (as in the
            // toolbar scenario): away to B and back.
            Select(b);
            yield return Seconds(1f);
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(1f);
            ActionBarSlot slotA = WingsSlot(a, wingsA);
            setup["aSlotAfterRedraw"] = SlotState(slotA);
            setup["aGroundedAfterRedraw"] = LandedUnit(a);
            setup["expectedGraph"] = ExpectedGraph(setup);
            bool ready = (string)setup["expectedGraph"] != null && product.WingsActionReady && !product.AllowUnsourcedFlight && wingsA != null && slotA != null
                && (bool)setup["aGroundedAfterGrant"] && (bool)setup["aGroundedAfterRedraw"];
            Check("takeoff setup: A has its Wings icon on the action bar; granting and redrawing took nobody off; the developer override is off; the stack is the one the launcher staged", ready, setup);
            if (!ready) yield break;

            // (a) Out of combat, grounded, Wings on: the icon.
            if (!wingsA.IsOn) wingsA.IsOn = true;
            yield return Seconds(1f);
            var icon = new JObject();
            record["icon"] = icon;
            bool groundedBefore = LandedUnit(a);
            icon["before"] = new JObject
            {
                ["grounded"] = groundedBefore, ["slot"] = SlotState(slotA), ["flyer"] = NativeProbe.Unit(a, product), ["source"] = product.ActiveFlightSource(a),
                ["inCombat"] = Game.Instance.Player.IsInCombat,
            };
            yield return DrawnHint(slotA, icon, "takeoffHint", "tk01-takeoff-hint");
            string takeoffHint = Drawn(icon, "takeoffHint");
            Check("takeoff: out of combat, grounded with the Wings on, the Wings icon's hint offers a takeoff to 0.5 m, free",
                groundedBefore && !Game.Instance.Player.IsInCombat && product.ActiveFlightSource(a) != null && (bool?)icon["before"]["slot"]["lit"] == false
                && takeoffHint.Contains("take off to 0.5 m") && takeoffHint.Contains("Free out of combat"), icon);

            yield return ClickSlot(a, slotA, icon, "takeoffClick");
            yield return Seconds(2.5f);
            JObject airborne = NativeProbe.Unit(a, product);
            icon["afterTakeoff"] = new JObject { ["slot"] = SlotState(slotA), ["flyer"] = airborne, ["ownedAltitude"] = product.OwnedAltitude(a), ["wingsOn"] = wingsA.IsOn };
            yield return DrawnHint(slotA, icon, "landingHint", "tk02-airborne-at-the-minimum");
            string landingHint = Drawn(icon, "landingHint");
            Check("takeoff: the click on the Wings icon took A off to exactly 0.5 m (carrier, entity above its surface, owned altitude) and lit the icon, which then offers the landing from 0.5 m, free",
                ClickOrdered(icon["takeoffClick"]) && ReachedStep(a, PlayerTakeoffAltitude, airborne) && Raised(airborne, PlayerTakeoffAltitude) && product.OwnedAltitude(a) == PlayerTakeoffAltitude
                && (bool?)icon["afterTakeoff"]["slot"]["lit"] == true && landingHint.Contains("land from 0.5 m") && landingHint.Contains("Free out of combat"), icon);

            yield return ClickSlot(a, slotA, icon, "landClick");
            yield return Seconds(3f);
            icon["afterLanding"] = new JObject { ["slot"] = SlotState(slotA), ["flyer"] = NativeProbe.Unit(a, product), ["wingsOn"] = wingsA.IsOn, ["source"] = product.ActiveFlightSource(a) };
            Check("takeoff: the next click landed A from 0.5 m, the icon unlit and the Wings still on",
                ClickOrdered(icon["landClick"]) && LandedUnit(a) && (bool?)icon["afterLanding"]["slot"]["lit"] == false && wingsA.IsOn && product.ActiveFlightSource(a) != null, icon);

            // (b) The key command path, out of combat: the takeoff, one step up, back down, the refusal at the minimum, land.
            var keys = new JObject();
            record["keyCommands"] = keys;
            const float low = PlayerTakeoffAltitude, high = PlayerTakeoffAltitude + PlayerAltitudeStep;
            yield return FreeStep(a, "ascend", null, low, keys, "takeoff");
            yield return FreeStep(a, "ascend", low, high, keys, "climb");
            yield return FreeStep(a, "descend", high, low, keys, "descend");
            CommandOutcome atMinimum = Outcome(a, "descend", keys, "descendAtMinimum");
            yield return Seconds(1f);
            JObject minimumProbe = NativeProbe.Unit(a, product);
            keys["atMinimum"] = minimumProbe;
            keys["atMinimumVerdict"] = MovementChecks.RefusedAtMinimum(atMinimum, low, F(minimumProbe["entityAboveSurface"])) && ReachedStep(a, low, minimumProbe);
            yield return FreeStep(a, "land", low, null, keys, "land");
            Check("takeoff keys: the ascend command took A from the ground to 0.5 m, free", (bool?)keys["takeoff"]?["verdict"] == true, keys["takeoff"]);
            Check("takeoff keys: a second ascend climbed one step, 0.5 m to 1.5 m", (bool?)keys["climb"]?["verdict"] == true, keys["climb"]);
            Check("takeoff keys: descend returned A to 0.5 m", (bool?)keys["descend"]?["verdict"] == true, keys["descend"]);
            Check("takeoff keys: a further descend is refused at the 0.5 m minimum (land instead), with A still airborne there", (bool?)keys["atMinimumVerdict"] == true, keys);
            Check("takeoff keys: land restored the ground from 0.5 m (carrier 0, entity on its surface, nothing owned)", (bool?)keys["land"]?["verdict"] == true, keys["land"]);

            // (c) Wings toggled off, grounded: one click turns them on and takes off.
            var fromOff = new JObject();
            record["fromWingsOff"] = fromOff;
            wingsA.IsOn = false;
            yield return Seconds(1.5f);
            fromOff["isOnBefore"] = wingsA.IsOn;
            fromOff["sourceBefore"] = product.ActiveFlightSource(a);
            fromOff["groundedBefore"] = LandedUnit(a);
            yield return DrawnHint(slotA, fromOff, "hint");
            string offHint = Drawn(fromOff, "hint");
            long eventsBefore = product.EventsRecorded;
            yield return ClickSlot(a, slotA, fromOff, "click");
            fromOff["clickOutcome"] = product.WingsLastClick;
            yield return Seconds(3f);
            JObject offProbe = NativeProbe.Unit(a, product);
            fromOff["flyer"] = offProbe;
            fromOff["isOnAfter"] = wingsA.IsOn;
            fromOff["sourcedFlight"] = product.SourcedFlightOf(a);
            fromOff["newEvents"] = new JArray(product.RecentEvents().Reverse().Take((int)Math.Min(20, product.EventsRecorded - eventsBefore)).Reverse());
            int takeoffs = ((JArray)fromOff["newEvents"]).Count(e => ((string)e).IndexOf("takeoff", StringComparison.OrdinalIgnoreCase) >= 0 || ((string)e).IndexOf("took off", StringComparison.OrdinalIgnoreCase) >= 0);
            fromOff["takeoffEvents"] = takeoffs;
            Check("takeoff: with the Wings off, the hint offers a takeoff to 0.5 m that turns the Wings on, and one click turned them on and took A off to 0.5 m",
                (bool?)fromOff["isOnBefore"] == false && (string)fromOff["sourceBefore"] == null && (bool)fromOff["groundedBefore"]
                && offHint.Contains("take off to 0.5 m (turns the Wings on)") && offHint.Contains("Free out of combat")
                && ClickOrdered(fromOff["click"]) && ((string)fromOff["click"]["outcome"] ?? "").Contains("|ActivateThenTakeOff|") && takeoffs == 1
                && ReachedStep(a, PlayerTakeoffAltitude, offProbe) && product.OwnedAltitude(a) == PlayerTakeoffAltitude && wingsA.IsOn, fromOff);
            yield return ClickSlot(a, slotA, fromOff, "land");
            yield return Seconds(3f);
            fromOff["landed"] = LandedUnit(a);

            // (d) Native turn-based combat on A's own turn, A grounded with the Wings on.
            const string combatSetup = "takeoff combat setup: native turn-based combat on A's own turn, A grounded with the Wings on";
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
                Check(combatSetup, false, combat);
                yield break;
            }

            enemy.IsBrainActive = false; // a still enemy: A's own turn is what is observed
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            combat["groundedAtTurn"] = LandedUnit(a);
            combat["wingsOnAtTurn"] = wingsA.IsOn;
            combat["sourceAtTurn"] = product.ActiveFlightSource(a);
            Check(combatSetup, TurnBasedReady() && turn?.Unit == a && (bool)combat["groundedAtTurn"] && wingsA.IsOn && product.ActiveFlightSource(a) != null, combat);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            slotA = WingsSlot(a, wingsA);
            float speed = a.CurrentSpeedMps;
            float cost = PlayerTakeoffAltitude / speed;
            string costText = FeetText(PlayerTakeoffAltitude);
            combat["speedMps"] = speed;
            combat["takeoffCostSeconds"] = cost;
            combat["takeoffCostText"] = costText;
            combat["remainingAtTurn"] = turn.GetRemainingTime();

            // The icon: the hint with the cost, then the click.
            var iconTakeoff = new JObject();
            combat["iconTakeoff"] = iconTakeoff;
            float before = turn.GetRemainingTime();
            float cooldownBefore = a.CombatState.Cooldown.MoveAction;
            yield return DrawnHint(slotA, iconTakeoff, "hint");
            string paidHint = Drawn(iconTakeoff, "hint");
            string expectedTakeoffCost = "Costs " + costText + " of movement; " + FeetText(before * speed) + " left this turn.";
            iconTakeoff["expectedCostLine"] = expectedTakeoffCost;
            yield return ClickSlot(a, slotA, iconTakeoff, "click");
            float after = turn.GetRemainingTime();
            float cooldownAfter = a.CombatState.Cooldown.MoveAction;
            yield return Seconds(2.5f);
            JObject iconProbe = NativeProbe.Unit(a, product);
            iconTakeoff["flyer"] = iconProbe;
            iconTakeoff["remaining"] = new JObject { ["before"] = before, ["after"] = after, ["afterSettling"] = turn.GetRemainingTime() };
            iconTakeoff["moveCooldown"] = new JObject { ["before"] = cooldownBefore, ["after"] = cooldownAfter };
            iconTakeoff["expectedSeconds"] = cost;
            yield return Shot("tk03-combat-takeoff");
            Check("takeoff combat: on A's own turn the Wings icon's hint shows the takeoff to 0.5 m costing 0.5 m (1.6 ft) of movement, and the click took A off to 0.5 m and spent exactly that (the turn's movement left and the engine's move cooldown agree)",
                costText == "1.6 ft" && paidHint.Contains("take off to 0.5 m") && paidHint.Contains(expectedTakeoffCost) && ClickOrdered(iconTakeoff["click"])
                && ReachedStep(a, PlayerTakeoffAltitude, iconProbe) && product.OwnedAltitude(a) == PlayerTakeoffAltitude
                && Near(before - after, cost, 0.01f) && Near(cooldownAfter - cooldownBefore, cost, 0.01f) && Near(turn.GetRemainingTime(), after, 0.001f), iconTakeoff);

            // The key command: land, then take off again, each by the product's outcome and the engine's same-frame debit.
            yield return PaidCommand(a, turn, "land", PlayerTakeoffAltitude, null, speed, combat, "keyLanding");
            Check("takeoff combat: the key command landed A from 0.5 m, charged exactly 0.5 m (the product's outcome and the engine's debit agree)", (bool?)combat["keyLanding"]?["verdict"] == true, combat["keyLanding"]);
            yield return PaidCommand(a, turn, "ascend", null, PlayerTakeoffAltitude, speed, combat, "keyTakeoff");
            Check("takeoff combat: the key command took A off to 0.5 m, charged exactly 0.5 m (the product's outcome and the engine's debit agree)", (bool?)combat["keyTakeoff"]?["verdict"] == true, combat["keyTakeoff"]);

            // The icon again: the landing's hint with its cost, then the click.
            var iconLanding = new JObject();
            combat["iconLanding"] = iconLanding;
            slotA = WingsSlot(a, wingsA) ?? slotA;
            float landBefore = turn.GetRemainingTime();
            float landCooldownBefore = a.CombatState.Cooldown.MoveAction;
            yield return DrawnHint(slotA, iconLanding, "hint");
            string landHint = Drawn(iconLanding, "hint");
            string expectedLandCost = "Costs " + costText + " of movement; " + FeetText(landBefore * speed) + " left this turn.";
            iconLanding["expectedCostLine"] = expectedLandCost;
            yield return ClickSlot(a, slotA, iconLanding, "click");
            float landAfter = turn.GetRemainingTime();
            float landCooldownAfter = a.CombatState.Cooldown.MoveAction;
            yield return Seconds(3f);
            iconLanding["flyer"] = NativeProbe.Unit(a, product);
            iconLanding["remaining"] = new JObject { ["before"] = landBefore, ["after"] = landAfter, ["afterSettling"] = turn.GetRemainingTime() };
            iconLanding["moveCooldown"] = new JObject { ["before"] = landCooldownBefore, ["after"] = landCooldownAfter };
            iconLanding["expectedSeconds"] = cost;
            iconLanding["landed"] = LandedUnit(a);
            Check("takeoff combat: the Wings icon's hint shows the landing from 0.5 m costing 0.5 m (1.6 ft) of movement, and the click landed A and spent exactly that",
                landHint.Contains("land from 0.5 m") && landHint.Contains(expectedLandCost) && ClickOrdered(iconLanding["click"]) && (bool)iconLanding["landed"]
                && Near(landBefore - landAfter, cost, 0.01f) && Near(landCooldownAfter - landCooldownBefore, cost, 0.01f) && Near(turn.GetRemainingTime(), landAfter, 0.001f), iconLanding);

            // (e) The same turn, A on the ground: half of what the takeoff costs is left (a test-only adjustment of the
            // engine's own budget field, as in "s02-movement"). The hint, the click, the key command and every reading of
            // what they changed happen in this one frame, and the withheld movement is given back before the engine's next
            // tick, so nothing but the two refused orders runs on the shortened budget.
            var refusal = new JObject();
            combat["unaffordable"] = refusal;
            slotA = WingsSlot(a, wingsA) ?? slotA;
            bool groundedBeforeRefusal = LandedUnit(a);
            int ordersBefore = MoveOrderCounter.Count;
            Vector3 position = a.Position;
            float full = turn.GetRemainingTime();
            float withheld = Math.Max(0f, full - PlayerTakeoffAltitude / 2f / speed);
            a.CombatState.Cooldown.MoveAction += withheld;
            float left = turn.GetRemainingTime();
            float cooldown = a.CombatState.Cooldown.MoveAction;
            int writesBefore = product.CarrierHookCalls;
            // Nothing may place the flyer either (review of S06-B): positions compared exactly, the writer trace's stage empty.
            Vector3 entityBefore = a.Position, viewBefore = a.View.transform.position;
            WriterTrace.Stage("refused-takeoffs");
            string refusedHint = product.WingsHint(a) ?? "";
            JObject click = ClickSlotNow(a, slotA, "refusedTakeoffClick");
            float leftAfterClick = turn.GetRemainingTime();
            float cooldownAfterClick = a.CombatState.Cooldown.MoveAction;
            int writesByClick = product.CarrierHookCalls - writesBefore;
            JObject afterClick = NativeProbe.Unit(a, product);
            int recordsAfterClick = product.OwnedCount;
            bool wingsOnAfterClick = wingsA.IsOn;
            CommandOutcome key = Outcome(a, "ascend", refusal, "keyOutcome");
            float leftAfterKey = turn.GetRemainingTime();
            float cooldownAfterKey = a.CombatState.Cooldown.MoveAction;
            int writesByKey = product.CarrierHookCalls - writesBefore - writesByClick;
            JObject afterKey = NativeProbe.Unit(a, product);
            int recordsAfterKey = product.OwnedCount;
            int placements = WriterTrace.Counts("refused-takeoffs").Values.Sum();
            WriterTrace.Stage("after-refused-takeoffs");
            bool positionsSame = a.Position.Equals(entityBefore) && a.View.transform.position.Equals(viewBefore);
            a.CombatState.Cooldown.MoveAction -= withheld;
            turn.ActionsStates.UpdateMoveDistance();
            float restored = turn.GetRemainingTime();
            yield return Seconds(1f);
            click["moveOrders"] = MoveOrderCounter.Count - ordersBefore;
            click["moved"] = new Vector2(a.Position.x - position.x, a.Position.z - position.z).magnitude;
            toolbarClicks.Add(click);
            refusal["groundedBefore"] = groundedBeforeRefusal;
            refusal["takeoffMetres"] = PlayerTakeoffAltitude;
            refusal["remainingBeforeAdjustment"] = full;
            refusal["withheldSeconds"] = withheld;
            refusal["metresLeft"] = left * speed;
            refusal["hint"] = refusedHint;
            refusal["click"] = click;
            refusal["afterClick"] = new JObject
            {
                ["remainingBefore"] = left, ["remainingAfter"] = leftAfterClick, ["moveCooldownBefore"] = cooldown, ["moveCooldownAfter"] = cooldownAfterClick,
                ["carrierSetterCalls"] = writesByClick, ["productRecords"] = recordsAfterClick, ["wingsOn"] = wingsOnAfterClick, ["flyer"] = afterClick,
            };
            refusal["afterKey"] = new JObject
            {
                ["remainingBefore"] = leftAfterClick, ["remainingAfter"] = leftAfterKey, ["moveCooldownBefore"] = cooldownAfterClick, ["moveCooldownAfter"] = cooldownAfterKey,
                ["carrierSetterCalls"] = writesByKey, ["productRecords"] = recordsAfterKey, ["flyer"] = afterKey,
            };
            refusal["remainingRestored"] = restored;
            refusal["positionWriterCalls"] = placements;
            refusal["entityAndViewPositionsExactlyAsBefore"] = positionsSame;
            refusal["aSecondLater"] = new JObject { ["grounded"] = LandedUnit(a), ["remaining"] = turn.GetRemainingTime(), ["wingsOn"] = wingsA.IsOn, ["productRecords"] = product.OwnedCount, ["flyer"] = NativeProbe.Unit(a, product) };
            string clickOutcome = (string)click["outcome"] ?? "";
            Check("takeoff combat: with less than 0.5 m of movement left the Wings icon's hint shows the takeoff refused, and the click was refused with nothing charged or changed (the turn's movement and the engine's move cooldown unchanged; carrier 0, nothing owned, no carrier write, the Wings still on)",
                groundedBeforeRefusal && refusedHint.Contains("take off to 0.5 m") && refusedHint.Contains("Refused: not enough movement left")
                && ClickOrdered(click) && clickOutcome.Contains("|TakeOff|") && clickOutcome.Contains("not enough movement left")
                && MovementChecks.UnchangedOnTheGround(PlayerTakeoffAltitude, left * speed, left, leftAfterClick, cooldown, cooldownAfterClick,
                    F(afterClick["flyHeight"]), F(afterClick["entityAboveSurface"]), F(afterClick["productOwnedAltitude"]), recordsAfterClick, writesByClick)
                && wingsOnAfterClick, refusal);
            Check("takeoff combat: with less than 0.5 m of movement left the key command's takeoff was refused atomically (the product's outcome; the turn's movement and the engine's move cooldown unchanged; carrier 0, nothing owned, no carrier write)",
                MovementChecks.RefusedWhileGrounded(key, "not enough movement", PlayerTakeoffAltitude, leftAfterClick * speed, leftAfterClick, leftAfterKey, cooldownAfterClick, cooldownAfterKey,
                    F(afterKey["flyHeight"]), F(afterKey["entityAboveSurface"]), F(afterKey["productOwnedAltitude"]), recordsAfterKey, writesByKey)
                && placements == 0 && positionsSame, refusal);
            Check("takeoff combat: after the refusals A is still on the ground with the turn's movement as it was before them, the Wings on and nothing owned",
                (bool?)refusal["aSecondLater"]["grounded"] == true && Near(restored, full, 0.001f) && Near(turn.GetRemainingTime(), full, 0.001f) && wingsA.IsOn && product.OwnedCount == 0, refusal);

            // (f) The other side of the rule (review of S06-B: a product that still asked for 3 m of movement before a 0.5 m
            // takeoff would pass a full turn and the refusals above): with 0.75 m left, the takeoff is accepted and spends
            // 0.5 m. The budget is the same test-only adjustment, given back after the order.
            var narrow = new JObject();
            combat["narrowBudget"] = narrow;
            float fullNarrow = turn.GetRemainingTime();
            float withheldNarrow = Math.Max(0f, fullNarrow - PlayerTakeoffAltitude * 1.5f / speed);
            a.CombatState.Cooldown.MoveAction += withheldNarrow;
            float leftNarrow = turn.GetRemainingTime();
            CommandOutcome narrowTakeoff = Outcome(a, "ascend", narrow, "outcome");
            float afterNarrow = turn.GetRemainingTime();
            a.CombatState.Cooldown.MoveAction -= withheldNarrow;
            turn.ActionsStates.UpdateMoveDistance();
            yield return Seconds(1f);
            narrow["metresLeft"] = leftNarrow * speed;
            narrow["spentSeconds"] = leftNarrow - afterNarrow;
            narrow["expectedSeconds"] = cost;
            narrow["measuredAtTakeoffHeight"] = ReachedStep(a, PlayerTakeoffAltitude);
            Check("takeoff combat: with 0.75 m of movement left (more than the takeoff's 0.5 m, a quarter of the old 3 m) the key command's takeoff was accepted to 0.5 m and spent 0.5 m",
                narrowTakeoff != null && narrowTakeoff.Accepted && narrowTakeoff.AltitudeAfter == PlayerTakeoffAltitude && Near(leftNarrow * speed, PlayerTakeoffAltitude * 1.5f, 0.02f)
                && Near(leftNarrow - afterNarrow, cost, 0.01f) && Near(narrowTakeoff.SpentSeconds, cost, 0.01f) && (bool)narrow["measuredAtTakeoffHeight"], narrow);
            narrow["landing"] = Outcome(a, "land", narrow, "land")?.Text;
            yield return Seconds(1f);

            record["clicks"] = new JArray(toolbarClicks);
            Check("takeoff: every click was the game's UGUI event sequence on the slot's own button, and none dispatched a move order or moved the character",
                toolbarClicks.Count >= 7 && toolbarClicks.All(c => ClickOrdered(c)), record["clicks"]);
        }

        /// <summary>A recorded slot click reached the slot's own button once, and neither ordered a move nor moved the character.</summary>
        private static bool ClickOrdered(JToken click) =>
            click != null && (bool?)click["pressHandled"] == true && (bool?)click["released"] == true && (int?)click["handled"] == 1
            && (int?)click["moveOrders"] == 0 && F(click["moved"]).HasValue && F(click["moved"]).Value < 0.05f;

        /// <summary>
        /// The hint the product drew for the hovered slot: the pointer-enter event, two frames for the hint to be drawn (and
        /// an optional still of it), then the pointer-exit event. The hover and what was drawn go to
        /// <paramref name="into"/>.
        /// </summary>
        private IEnumerator DrawnHint(ActionBarSlot slot, JObject into, string label, string shot = null)
        {
            int frame = Time.frameCount;
            JObject hover = Hover(slot);
            yield return null;
            yield return null;
            hover["drawn"] = product.WingsLastDrawnFrame > frame ? product.WingsLastDrawnHint : null;
            if (shot != null) yield return Shot(shot);
            Unhover(slot);
            into[label] = hover;
        }

        private static string Drawn(JObject into, string label) => (string)into[label]?["drawn"] ?? "";

        /// <summary>
        /// One click on the slot (press, release, click) with nothing awaited, for an order whose effect must be read in the
        /// frame it was given. The caller adds the move orders and movement measured afterwards.
        /// </summary>
        private JObject ClickSlotNow(UnitEntityData unit, ActionBarSlot slot, string label)
        {
            int handledBefore = product.WingsClicksHandled;
            PointerEventData press = SlotDown(slot);
            bool released = press != null && SlotRelease(slot, press);
            return new JObject
            {
                ["label"] = label, ["unit"] = unit.CharacterName, ["pressHandled"] = press != null, ["released"] = released,
                ["handled"] = product.WingsClicksHandled - handledBefore, ["outcome"] = product.WingsLastClick,
            };
        }

        /// <summary>
        /// One free command out of combat, judged against the expected altitudes (null: the ground): the product's
        /// structured outcome, nothing charged, and the measured state afterwards.
        /// </summary>
        private IEnumerator FreeStep(UnitEntityData unit, string command, float? before, float? after, JObject into, string label)
        {
            CommandOutcome outcome = Outcome(unit, command);
            yield return Seconds(after.HasValue ? 1.5f : 3f);
            JObject probe = NativeProbe.Unit(unit, product);
            bool state = after.HasValue
                ? ReachedStep(unit, after.Value, probe)
                : ScenarioChecks.Grounded(F(probe["flyHeight"]), F(probe["entityAboveSurface"])) && !product.OwnedAltitude(unit).HasValue && product.OwnedCount == 0;
            JObject step = OutcomeJson(outcome) ?? new JObject();
            step["inCombat"] = Game.Instance.Player.IsInCombat;
            step["flyer"] = probe;
            step["verdict"] = MovementChecks.FreeStep(outcome, before, after, F(probe["entityAboveSurface"])) && state && !Game.Instance.Player.IsInCombat;
            into[label] = step;
        }

        /// <summary>
        /// One paid command on the unit's own turn, judged against the expected altitudes (null: the ground) and charge: the
        /// product's structured outcome, the engine's debit read in the same frame two ways (the turn's movement left and
        /// the unit's move cooldown), the two agreeing with each other, and the measured state afterwards.
        /// </summary>
        private IEnumerator PaidCommand(UnitEntityData unit, TurnController turn, string command, float? before, float? after, float speed, JObject into, string label)
        {
            float remainingBefore = turn.GetRemainingTime();
            float cooldownBefore = unit.CombatState.Cooldown.MoveAction;
            CommandOutcome outcome = Outcome(unit, command);
            float debit = remainingBefore - turn.GetRemainingTime(); // same frame: the charge is synchronous
            float cooldownDebit = unit.CombatState.Cooldown.MoveAction - cooldownBefore;
            yield return Seconds(after.HasValue ? 1.5f : 3f);
            JObject probe = NativeProbe.Unit(unit, product);
            float expected = Math.Abs((after ?? 0f) - (before ?? 0f)) / speed;
            bool state = after.HasValue
                ? ReachedStep(unit, after.Value, probe)
                : ScenarioChecks.Grounded(F(probe["flyHeight"]), F(probe["entityAboveSurface"])) && !product.OwnedAltitude(unit).HasValue && product.OwnedCount == 0;
            JObject step = OutcomeJson(outcome) ?? new JObject();
            step["remainingBefore"] = remainingBefore;
            step["engineDebit"] = debit;
            step["moveCooldownDebit"] = cooldownDebit;
            step["expectedSeconds"] = expected;
            step["flyer"] = probe;
            step["verdict"] = MovementChecks.PaidStep(outcome, before, after, F(probe["entityAboveSurface"]), debit, expected) && state
                && Near(debit, expected, 0.01f) && Near(cooldownDebit, expected, 0.01f) && outcome != null && Near(outcome.SpentSeconds, debit, 0.001f);
            into[label] = step;
        }
    }
}
