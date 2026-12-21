using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // F2. Same route, same flyer, actual UGUI pointer handlers and live movement cooldown.
        private IEnumerator FlyLanding(UnitEntityData a)
        {
            var record = new JObject { ["actor"] = a.CharacterName };
            stages.Add(new JObject { ["label"] = "fly-landing", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyLanding", () => LandIfHeld(a)));
            Unarmour(a, record);
            yield return CastFlyWithWizard(a, record, w => record["wizard"] = w.UniqueId);
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-landing");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            record["slot"] = wings == null ? null : EnsureWingsSlot(a, wings);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["spellTakeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            // Use the descent trial's established combat entry. Raise to 7.5 m on the turn,
            // before setting the test budget. At 7.5 m the first encounter never entered combat.
            record["raise"] = product.TrySetAltitude(a, 3f);
            yield return Seconds(1.5f);
            StartInjector();
            Vector3 home = GroundOf(a), forward = ClearClimbHeading(a, 3f, record);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - AwayFromCamera(a) * 9f);
            if (enemy == null || wings == null || !product.FlyingOnSpell(a))
            {
                Check("fly landing setup: both sources and an opponent", false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && TurnBasedReady() && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check("fly landing setup: spell flight on the recipient's turn", TurnBasedReady() && turn?.Unit == a && product.FlyingOnSpell(a), record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            foreach (bool spell in new[] { true, false })
            {
                if (!spell)
                {
                    yield return FlyerTurnNow(a, t => turn = t);
                    SetRemainingMetres(a, turn, 12f);
                    yield return Seconds(0.3f);
                    record["wingsTakeoff"] = UiClick(WingsSlot(a, wings));
                    yield return Seconds(1.5f);
                }

                foreach (string action in new[] { "plain", "cancel", "click", "hold" })
                {
                    yield return FlyerTurnNow(a, t => turn = t);
                    yield return CombatPosition(a, turn, home, 7.5f);
                    var c = new JObject();
                    string name = (spell ? "spell-" : "wings-") + action;
                    record[name] = c;
                    yield return LandingClimb(a, wings, turn, Node(home + forward * 3f), spell, action, c);
                    Check("fly landing climb: " + name, (int?)c["commit"]?["committed"] == 1
                        && (bool)c["pending"] && (int)c["settlements"] == 1 && (int)c["supersessions"] == 0
                        && Math.Abs(Get(c, "heightAfter") - (action == "hold" ? Get(c, "heightAtPress") : 8.5f)) < 0.08f, c);
                }

                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(0.3f);
                Outcome(a, "land", record, spell ? "spellLand" : "wingsLand");
                yield return Seconds(1.5f);
            }

            wings.IsOn = false;
            yield return Seconds(1f);
        }

        private IEnumerator LandingClimb(UnitEntityData a, ActivatableAbility wings, TurnController turn, Vector3 to,
            bool spell, string action, JObject c)
        {
            c["flightSource"] = product.SourcedFlightOf(a);
            c["startHeight"] = product.OwnedAltitude(a);
            yield return AimTo(a, to, 13f, c, "probe");
            float[] route = product.AimPreviewRoute;
            float length = RouteLength(route), quote = product.AimCostMetres ?? 0f;
            c["route"] = length;
            c["quote"] = quote;
            c["target"] = product.AimTarget;
            SetRemainingMetres(a, turn, action == "hold" ? 12f : quote + 0.25f);
            yield return Frames(6);
            float speed = a.CurrentSpeedMps, before = LiveRemainingSeconds(a, turn);
            int settled = product.Settlements, overrides = product.AimHeightSupersessions;
            TurnController atClick = null;
            AtClick(a, turn, c, t => atClick = t);
            yield return ClickAim(c, "commit");
            AimInjector.OnConfirm = null;
            yield return ReleaseAim(1);
            for (float w = 0f; w < 12f && product.AimDescentPending && AlongRoute(route, a.Position) < length / 2f; w += Time.unscaledDeltaTime) yield return null;
            c["pending"] = product.AimDescentPending;
            c["along"] = AlongRoute(route, a.Position);
            c["heightAtPress"] = product.OwnedAltitude(a);
            c["available"] = LiveRemainingSeconds(a, turn) * speed;
            int handled = spell ? product.FlyCommandClicksHandled : product.WingsClicksHandled;
            var slot = spell ? FlyUiSlot(a) : WingsSlot(a, wings);
            var press = action == "plain" ? null : SlotDown(slot);
            c["pressed"] = press != null;
            // Same frame: the quote is unchanged. A refused click must not act as an explicit height key.
            if (action == "click")
            {
                c["interactable"] = slot.Button.IsInteractable();
                c["released"] = SlotRelease(slot, press);
                // During turn movement the UI can swallow the event before the slot handles it.
                // In that case exercise the same slot's real click now, while its gesture is still
                // current. Distinguish this injection from a button dispatch in the evidence.
                bool dispatched = (spell ? product.FlyCommandClicksHandled : product.WingsClicksHandled) != handled;
                c["delivery"] = dispatched ? "button" : "mechanic slot";
                if (!dispatched && press != null && (bool)c["released"]) slot.MechanicSlot.OnClick();
                c["click"] = spell ? product.FlyCommandLastClick : product.WingsLastClick;
            }

            for (float w = 0f; w < 12f && product.AimDescentPending; w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.3f);
            c["heightAtArrival"] = product.OwnedAltitude(a);
            c["lastOrder"] = product.AimLastOrder;
            if (press != null && action != "click")
            {
                press.eligibleForClick = false;
                c["released"] = ExecuteEvents.Execute(press.pointerPress, press, ExecuteEvents.pointerUpHandler);
            }

            yield return Seconds(1f);
            Spent(c, atClick, a, turn, before, speed);
            c["settlements"] = product.Settlements - settled;
            c["settlement"] = product.LastSettlement;
            c["walked"] = product.Settlements > settled ? Field(product.LastSettlement, "walked=") : -1f;
            c["residual"] = product.Settlements > settled ? Field(product.LastSettlement, "residual=") : -1f;
            c["supersessions"] = product.AimHeightSupersessions - overrides;
            c["handled"] = (spell ? product.FlyCommandClicksHandled : product.WingsClicksHandled) - handled;
            c["heightAfter"] = product.OwnedAltitude(a);
            c["sourceAfter"] = product.SourcedFlightOf(a);
            c["distanceLeft"] = HorizontalDistance(to, a.Position);
        }
    }
}
