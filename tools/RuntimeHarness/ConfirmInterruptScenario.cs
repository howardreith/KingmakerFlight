using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// FINAL R1-F3, `final-confirm-open`: an empty AI-only interruption between a climb's offer and its confirmation leaves the
    /// offer confirmable, and a genuine Stop does not. A Wings flyer hovering idle at 1.6 m in real-time combat (no walk, no
    /// route, no marker), the pilot on, destination controls off, Flight's die fixed to 20:
    /// <list type="bullet">
    /// <item>key: Page Up offers the DC 20 climb; the inactive brain's predicated interruption (`cmd => cmd.AiAction != null`,
    /// called as the game calls it, with no AI command on the unit: a scripted reproduction) follows; the second press rolls once
    /// and climbs;</item>
    /// <item>key control: the same offer, then the game's own Stop (`SelectionManager.Stop`); the second press only offers again;</item>
    /// <item>key lock: the same offer, then the game's control lock (CommandLockControls, on then off, as `final-lock-open` runs it);
    /// the second press only offers again;</item>
    /// <item>panel: the panel's planned climb shown, then the same empty interruption and its Confirm in one frame (a click landing in
    /// the frame of the interruption: the panel shows its risk again on every frame, so only that frame can tell): Confirm rolls once
    /// and climbs;</item>
    /// <item>panel control: the same plan, then the game's Stop and Confirm in one frame; Confirm rolls nothing and climbs nothing.</item>
    /// <item>held (FINAL R2-F3): a real mouse press on the panel's Land, or on Confirm for a planned step lower (neither has a key
    /// offer or a shown climb risk), held through the interruption and released with its click (Unity pointer events on the
    /// button itself, so the held-press comparison runs): across the empty interruption the release acts; across the game's Stop
    /// it does nothing and says the panel changed while the button was held.</item>
    /// </list>
    /// Each cell first waits out the 5 s offer window (k: the old result 20261231T031242Z showed a leftover offer confirmed by the
    /// next cell's first press).
    /// The game's own brain tick is held for the flyer during the cells (AiHold, as `s18-climb-checks-open` does), so the only
    /// interruption between the presses is the one the cell makes.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator ConfirmInterrupts(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject
            {
                ["input"] = "Flight's key and panel commands through its API as the key handler and panel issue them; each interruption as the game's own call, made by the lab",
            };
            stages.Add(new JObject { ["label"] = "confirm-final", ["record"] = record });
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("confirm cells", () =>
            {
                Game.Instance.IsPaused = false;
                product.DiagnosticPanel = false;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                turnBased.CurrentValue = turnBasedBefore;
            }));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            if (!openSpot.HasValue) { Check("confirm setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "final-confirm", grantWings: false);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Only = ForcedDice.FlightChecksOnly;
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            var armour = new JObject();
            record["unarmoured"] = armour;
            Unarmour(a, armour);
            yield return Seconds(1f);
            record["pilotSwitch"] = product.SetPilot(true);
            product.SetDestinationControls(false);
            record["flyerAiHeld"] = AiHold.Install(harmony, a, b);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("flyerAi", () => AiHold.Uninstall(harmony)));
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            Outcome(a, "ascend", record, "climb");
            yield return Seconds(1.5f);

            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 5f);
            if (enemy != null)
            {
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                StartCombat(enemy, a);
                yield return SecondsRealtime(2f);
                Game.Instance.IsPaused = false;
                yield return Seconds(3f);
            }
            int? modifier = (int?)armour["flyModifierTotal"];
            record["modifier"] = modifier;
            bool ready = enemy != null && (bool)record["diceInstalled"] && (bool)record["flyerAiHeld"] && product.OwnedAltitude(a).HasValue
                && Game.Instance.Player.IsInCombat && !TurnBasedReady() && product.PilotEnabled && !product.DestinationControls
                && modifier.HasValue && modifier.Value >= 0 && modifier.Value <= 8;
            Check("confirm setup: a Wings flyer hovering idle in real-time combat, the pilot on, destination controls off, Flight's die fixed, Fly modifier 0 to +8", ready, record);
            if (!ready) yield break;

            foreach (string cell in new[] { "keyEmpty", "keyStop", "keyLock", "panelEmpty", "panelStop" })
            {
                var row = new JObject();
                record[cell] = row;
                yield return ConfirmCell(a, cell, row);
            }
            // FINAL R2-F3: the held cells, the Stop controls first (nothing changes), then the step lower and the landing.
            foreach (string cell in new[] { "heldLowerStop", "heldLandStop", "heldLowerEmpty", "heldLandEmpty" })
            {
                var row = new JObject();
                record[cell] = row;
                yield return HeldPanelCell(a, cell, row);
            }

            JObject R(string n) => (JObject)record[n];
            bool Idle(JObject r) => (bool?)r["idleAtOffer"] == true;
            Check("confirm key empty: an empty AI-only interruption between the climb key's offer and its second press leaves the offer confirmable: the second press rolls once and climbs",
                Idle(R("keyEmpty")) && (bool)R("keyEmpty")["offered"] && (int)R("keyEmpty")["emptyIgnored"] == 1 && (int)R("keyEmpty")["rolled"] == 1
                    && (int)R("keyEmpty")["confirmations"] == 1 && (bool)R("keyEmpty")["climbed"], R("keyEmpty"));
            Check("confirm key stop: the game's Stop between the offer and the second press lapses the offer: the second press offers again, with no roll and no climb",
                Idle(R("keyStop")) && (bool)R("keyStop")["offered"] && (bool)R("keyStop")["offeredAgain"] && (int)R("keyStop")["rolled"] == 0 && !(bool)R("keyStop")["climbed"], R("keyStop"));
            // final-r1c (94dda590, R1-F3 without R1-F4: 20261231T035437Z, 035645Z) ignored the lock's two scheduled interruptions as
            // empty (emptyIgnored 2) although the offer then lapsed at the round's end; the lock's interruptions must not be ignored.
            Check("confirm key lock: the game's control lock between the offer and the second press is no empty interruption and lapses the offer: the second press offers again, with no roll and no climb",
                Idle(R("keyLock")) && (bool)R("keyLock")["offered"] && (bool?)R("keyLock")["lockRun"] == true && (bool?)R("keyLock")["lockHeld"] == true
                    && (int)R("keyLock")["emptyIgnored"] == 0
                    && (bool?)R("keyLock")["released"] == true && (bool)R("keyLock")["offeredAgain"] && (int)R("keyLock")["rolled"] == 0 && !(bool)R("keyLock")["climbed"], R("keyLock"));
            Check("confirm panel empty: an empty AI-only interruption in the frame of the panel's Confirm leaves its planned climb confirmable: Confirm rolls once and climbs",
                Idle(R("panelEmpty")) && (bool)R("panelEmpty")["planned"] && (int)R("panelEmpty")["emptyIgnored"] == 1 && (int)R("panelEmpty")["rolled"] == 1 && (bool)R("panelEmpty")["climbed"], R("panelEmpty"));
            Check("confirm panel stop: the game's Stop in the frame of the panel's Confirm lapses its planned climb: Confirm rolls nothing and climbs nothing",
                Idle(R("panelStop")) && (bool)R("panelStop")["planned"] && (int)R("panelStop")["rolled"] == 0 && !(bool)R("panelStop")["climbed"], R("panelStop"));
            bool Held(JObject r) => Idle(r) && (bool?)r["button"] == true;
            bool Kept(JObject r) => r["heightAfter"].Type != JTokenType.Null && Math.Abs((float)r["heightAfter"] - (float)r["from"]) < .05f;
            Check("confirm held land empty: a mouse press held on the panel's Land through an empty AI-only interruption lands on its release",
                Held(R("heldLandEmpty")) && (int)R("heldLandEmpty")["emptyIgnored"] == 1 && (bool)R("heldLandEmpty")["landed"] && !(bool)R("heldLandEmpty")["heldRefusal"], R("heldLandEmpty"));
            Check("confirm held land stop: a mouse press held on the panel's Land through the game's Stop does nothing on its release and says the panel changed while it was held",
                Held(R("heldLandStop")) && !(bool)R("heldLandStop")["landed"] && Kept(R("heldLandStop")) && (bool)R("heldLandStop")["heldRefusal"], R("heldLandStop"));
            Check("confirm held lower empty: a mouse press held on Confirm for a planned step lower through an empty AI-only interruption descends on its release",
                Held(R("heldLowerEmpty")) && (bool)R("heldLowerEmpty")["planned"] && (int)R("heldLowerEmpty")["emptyIgnored"] == 1 && (bool)R("heldLowerEmpty")["descended"] && !(bool)R("heldLowerEmpty")["heldRefusal"], R("heldLowerEmpty"));
            Check("confirm held lower stop: a mouse press held on Confirm for a planned step lower through the game's Stop does nothing on its release and says the panel changed while it was held",
                Held(R("heldLowerStop")) && (bool)R("heldLowerStop")["planned"] && !(bool)R("heldLowerStop")["descended"] && Kept(R("heldLowerStop")) && (bool)R("heldLowerStop")["heldRefusal"], R("heldLowerStop"));
            evidence.WriteJson("confirm-final", record);
        }

        // FINAL R2-F3: one held press on the panel's own button (pointer down, the interruption, pointer up and click in one frame).
        private IEnumerator HeldPanelCell(UnitEntityData a, string cell, JObject row)
        {
            bool stop = cell.EndsWith("Stop", StringComparison.Ordinal);
            bool land = cell.StartsWith("heldLand", StringComparison.Ordinal);
            Select(a);
            yield return SecondsRealtime(5.5f);
            yield return HoldAt(a, 1.6f, row);
            yield return Seconds(.6f);
            float h0 = product.OwnedAltitude(a) ?? -1f;
            row["from"] = h0;
            row["idleAtOffer"] = product.OwnedAltitude(a).HasValue && a.View != null && !a.View.MovementAgent.IsReallyMoving
                && product.AimLegCount == 0 && !product.AimActive && Game.Instance.Player.IsInCombat && !TurnBasedReady();
            product.DiagnosticPanel = true;
            yield return Seconds(.7f);
            if (!land)
            {
                row["planned"] = product.PanelPress("lower");
                yield return Seconds(.5f);
            }
            row["lines"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            string name = "Button." + (land ? "land" : "confirm");
            Button button = UnityEngine.Object.FindObjectsOfType<Button>().FirstOrDefault(x => x.name == name && x.gameObject.activeInHierarchy && x.interactable);
            row["button"] = button != null;
            if (button != null)
            {
                var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
                yield return Frames(5);
                int empty0 = product.EmptyInterruptsIgnored;
                if (stop)
                {
                    Select(a);
                    Game.Instance.UI.SelectionManager.Stop();
                }
                else a.Commands.InterruptAll(cmd => cmd.AiAction != null);
                yield return Frames(3);
                row["emptyIgnored"] = product.EmptyInterruptsIgnored - empty0;
                row["interactableAtRelease"] = button.interactable;
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                row["message"] = product.PlayerMessage;
                yield return Seconds(2.5f);
            }
            row["heightAfter"] = product.OwnedAltitude(a);
            row["landed"] = !product.OwnedAltitude(a).HasValue && LandedState(a);
            row["descended"] = (product.OwnedAltitude(a) ?? 99f) < h0 - .5f;
            row["heldRefusal"] = ((string)row["message"] ?? "").Contains("while the button was held");
            product.DiagnosticPanel = false;
            yield return Frames(2);
        }

        private IEnumerator ConfirmCell(UnitEntityData a, string cell, JObject row)
        {
            bool panel = cell.StartsWith("panel", StringComparison.Ordinal);
            bool stop = cell.EndsWith("Stop", StringComparison.Ordinal);
            bool lockCell = cell.EndsWith("Lock", StringComparison.Ordinal);
            Select(a);
            yield return SecondsRealtime(5.5f);
            yield return HoldAt(a, 1.6f, row);
            yield return Seconds(.6f);
            float h0 = product.OwnedAltitude(a) ?? -1f;
            row["from"] = h0;
            // Idle: hovering with no walk, no Flight order (leg or height order), no aim and no marker.
            row["idleAtOffer"] = product.OwnedAltitude(a).HasValue && a.View != null && !a.View.MovementAgent.IsReallyMoving
                && product.AimLegCount == 0 && !product.AimActive && Game.Instance.Player.IsInCombat && !TurnBasedReady();
            int[] c0 = ManeuverCounts();
            if (panel)
            {
                product.DiagnosticPanel = true;
                yield return Seconds(.7f);
                row["planned"] = product.PanelPress("higher");
                yield return Seconds(.5f);
                row["lines"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            }
            else
            {
                CommandOutcome offer = Outcome(a, "ascend", row, "offer");
                yield return Seconds(.3f);
                row["offered"] = offer != null && !offer.Accepted && (offer.Refusal ?? "").Contains("DC 20") && (offer.Refusal ?? "").Contains("Press again")
                    && ManeuverCounts()[0] == c0[0] && Math.Abs((product.OwnedAltitude(a) ?? -1f) - h0) < .005f;
            }
            int empty0 = product.EmptyInterruptsIgnored;
            int[] c1 = ManeuverCounts();
            if (lockCell)
            {
                row["lockRun"] = RunControlLock(true, row, "lockError");
                yield return Frames(5);
                row["lockHeld"] = Game.Instance.CutsceneLock;
                row["unlockRun"] = RunControlLock(false, row, "unlockError");
                yield return SecondsRealtime(1f);
                row["released"] = !Game.Instance.CutsceneLock;
                Game.Instance.IsPaused = false;
            }
            else if (stop)
            {
                Select(a);
                Game.Instance.UI.SelectionManager.Stop();
            }
            else a.Commands.InterruptAll(cmd => cmd.AiAction != null);
            // The panel's Confirm in the same frame as the interruption; the key's press after it.
            if (!panel) yield return Frames(3);
            row["emptyIgnored"] = product.EmptyInterruptsIgnored - empty0;
            ForcedDice.Queue(20);
            if (panel) row["confirm"] = product.PanelPress("confirm");
            else
            {
                CommandOutcome second = Outcome(a, "ascend", row, "second");
                row["offeredAgain"] = second != null && !second.Accepted && (second.Refusal ?? "").Contains("Press again");
            }
            yield return Seconds(2.5f);
            int[] c2 = ManeuverCounts();
            row["rolled"] = c2[0] - c1[0];
            row["confirmations"] = c2[2] - c1[2];
            row["heightAfter"] = product.OwnedAltitude(a);
            row["climbed"] = (product.OwnedAltitude(a) ?? 0f) > h0 + .9f;
            row["lastCheck"] = product.PilotLastCheck;
            row["message"] = product.PlayerMessage;
            if (panel)
            {
                product.DiagnosticPanel = false;
                yield return Frames(2);
            }
        }
    }
}
