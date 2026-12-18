using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Newtonsoft.Json.Linq;
using Kingmaker.Utility;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage C, the Fly spell's end in flight, outdoors.
    /// "s13-fly-descent-open", out of combat:
    /// <list type="number">
    /// <item>Natural expiry from the highest legal height: the effect's remaining time is shortened to a second (test setup;
    /// the game's own expiry then ends it). Frame by frame: the flight keeps its owner and drifts down at 60 ft per round of
    /// game time, the player's orders are refused, it does not move sideways, and it is released on the ground; the
    /// measured game seconds are compared with height / 3.048.</item>
    /// <item>Dispel Magic (the game's rule, cast by the Wizard): a failed roll changes nothing; the successful one starts the
    /// same descent.</item>
    /// <item>A recast while airborne replaces the effect (the game's own stacking): the old effect's end is not the spell's
    /// own ending, so the flight takes the existing free release at once, and the new effect takes off again.</item>
    /// <item>With Red Wings on as well, the Fly flight's expiry still descends on the spell and is never moved onto the Wings;
    /// the Wings stay on and take off afterwards.</item>
    /// </list>
    /// "s13-fly-descent-turn-open", native turn-based combat: the effect expires while a paid aimed order flies; the order
    /// ends, its charge is settled once within its quote, nothing more moves it, it drifts down, and the turn goes on.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static Buff FlyBuffOn(UnitEntityData unit) => unit.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.AssetGuid == FlightFlyBuffGuid || b.Blueprint.AssetGuid == CotwFlyBuffGuid);

        /// <summary>Test setup: the effect's remaining time set to <paramref name="seconds"/> of game time; the game's own tick ends it.</summary>
        private static bool ShortenEffect(Buff buff, float seconds)
        {
            FieldInfo end = typeof(Buff).GetField("m_EndTime", BindingFlags.Instance | BindingFlags.NonPublic);
            if (buff == null || end == null) return false;
            TimeSpan now = CombatController.IsInTurnBasedCombat() ? Game.Instance.TurnBasedCombatController.TurnStartTime : Game.Instance.TimeController.GameTime;
            end.SetValue(buff, (TimeSpan?)(now + TimeSpan.FromSeconds(seconds)));
            return true;
        }

        /// <summary>
        /// Frame by frame until the flyer is released (or 15 s of real time): heights, game time, descent state, the order
        /// refusal while descending, horizontal drift; returns the measured record.
        /// </summary>
        private IEnumerator WatchDescent(UnitEntityData a, JObject into, bool probeOrder)
        {
            var samples = new JArray();
            into["samples"] = samples;
            Vector3 start = a.Position;
            double? lossAt = null, landedAt = null;
            float top = product.OwnedAltitude(a) ?? 0f, last = top;
            bool monotonic = true, probed = false;
            for (float w = 0f; w < 15f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                double game = Game.Instance.TimeController.GameTime.TotalSeconds;
                float? h = product.OwnedAltitude(a);
                bool descending = product.FlyDescending(a);
                if (descending && !lossAt.HasValue)
                {
                    lossAt = game;
                    into["lossHeight"] = h;
                }

                if (h.HasValue && h.Value > last + 0.001f) monotonic = false;
                if (h.HasValue) last = h.Value;
                if (samples.Count < 400) samples.Add(new JArray(Math.Round(game, 3), h.HasValue ? Math.Round(h.Value, 3) : -1, descending));
                if (descending && probeOrder && !probed && h.HasValue && h.Value < top - 1f)
                {
                    probed = true;
                    CommandOutcome refused = Outcome(a, "ascend", into, "orderDuringDescent");
                    into["commandDuringDescent"] = product.FlyCommandShown(a);
                    into["orderRefused"] = refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("drifting down");
                }

                if (lossAt.HasValue && !h.HasValue)
                {
                    landedAt = game;
                    break;
                }
            }

            yield return Frames(5);
            float from = into["lossHeight"] == null ? top : (float)into["lossHeight"];
            into["from"] = from;
            into["measuredGameSeconds"] = lossAt.HasValue && landedAt.HasValue ? landedAt.Value - lossAt.Value : -1;
            into["expectedGameSeconds"] = from / 3.048f;
            into["monotonic"] = monotonic;
            into["drift"] = (a.Position - start).To2D().magnitude;
            into["grounded"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            into["last"] = product.FlyDescentLast;
        }

        private static bool DescentHeld(JObject d, string cause, bool probed) =>
            (bool?)d["grounded"] == true && (bool?)d["monotonic"] == true && (float)d["drift"] < 0.05f
            && Math.Abs((double)d["measuredGameSeconds"] - (double)(float)d["expectedGameSeconds"]) < 0.35
            && ((string)d["last"] ?? "").Contains("|" + cause + "|") && ((string)d["last"] ?? "").Contains("|landed|") && (!probed || (bool?)d["orderRefused"] == true);

        private IEnumerator FlyDescentPlay(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-descent", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyDescent", () => LandIfHeld(a)));
            Unarmour(a, record);
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w, 4);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            string top = product.TrySetAltitude(a, 9f);
            float height = 9f;
            if (top != null) { height = 6f; record["nineRefused"] = top; product.TrySetAltitude(a, height); }
            yield return Seconds(4f);
            record["topHeight"] = product.OwnedAltitude(a);
            Check("fly descent setup: the Wizard's Fly on the main character, airborne on it at the highest legal height (9 m, else 6 m)",
                wizard != null && product.FlyingOnSpell(a) && ReachedStep(a, height), record);
            if (!product.FlyingOnSpell(a)) yield break;

            // 1. Natural expiry.
            var expiry = new JObject();
            record["expiry"] = expiry;
            int[] endsBefore = product.FlyEndsSeen;
            expiry["shortened"] = ShortenEffect(FlyBuffOn(a), 1f);
            yield return WatchDescent(a, expiry, true);
            expiry["endsSeen"] = new JArray(product.FlyEndsSeen.Zip(endsBefore, (x, y) => x - y));
            Check("fly descent expiry: when the spell expires the flyer keeps its owner and drifts down at 60 ft per round of game time (within 0.35 s of height / 3.048), straight down, refusing orders meanwhile, and is released on the ground",
                (bool)expiry["shortened"] && DescentHeld(expiry, "Expired", true) && (int)expiry["endsSeen"][0] == 1, expiry);
            yield return WalkAway(expiry);
            Check("fly descent walk: after the descent the character walks away on the ground", (bool?)expiry["walk"]?["ok"] == true, expiry["walk"]);

            // 2. Dispel: failed rolls change nothing; the successful one descends.
            var dispel = new JObject();
            record["dispel"] = dispel;
            yield return CastFlyAgain(wizard, a, dispel, "recast");
            dispel["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 6f);
            yield return Seconds(2.5f);
            var dispels = new DispelLog { HeightNow = () => a.FlyHeight };
            var attempts = new JArray();
            dispel["attempts"] = attempts;
            bool sawFailureHold = true;
            EventBus.Subscribe(dispels);
            try
            {
                for (int i = 0; i < 12 && product.FlyingOnSpell(a) && !product.FlyDescending(a); i++)
                {
                    float before = product.OwnedAltitude(a) ?? 0f;
                    JObject attempt = Cast(wizard, a, "DispelMagicTarget");
                    int rules = dispels.Entries.Count;
                    for (float w = 0f; w < 3f && dispels.Entries.Count == rules; w += 0.1f) yield return Seconds(0.1f);
                    bool success = dispels.Entries.Skip(rules).Any(e => e.Success);
                    attempt["success"] = success;
                    if (!success)
                    {
                        yield return Seconds(0.3f);
                        bool held = product.FlyingOnSpell(a) && !product.FlyDescending(a) && Math.Abs((product.OwnedAltitude(a) ?? 0f) - before) < 0.01f;
                        attempt["heldAfterFailure"] = held;
                        sawFailureHold &= held;
                    }

                    attempts.Add(attempt);
                    if (success) break;
                }
            }
            finally
            {
                EventBus.Unsubscribe(dispels);
            }

            yield return WatchDescent(a, dispel, false);
            dispel["failedRolls"] = dispels.Entries.Count(e => !e.Success);
            Check("fly descent dispel: a failed Dispel Magic leaves the flight as it was; the successful one starts the same descent to the ground",
                sawFailureHold && attempts.OfType<JObject>().Any(t => (bool)t["success"]) && DescentHeld(dispel, "Dispelled", false), dispel);

            // 3. A recast while airborne.
            var recast = new JObject();
            record["recast"] = recast;
            yield return CastFlyAgain(wizard, a, recast, "first");
            recast["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.5f);
            string tokenBefore = product.SourcedFlightOf(a);
            yield return CastFlyAgain(wizard, a, recast, "recastAirborne");
            yield return Seconds(1.5f);
            recast["last"] = product.FlyDescentLast;
            recast["groundedAfterRecast"] = product.OwnedAltitude(a) == null;
            recast["effects"] = new JArray(product.FlyEffects(a));
            recast["takeoffAgain"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            recast["tokenAgain"] = product.SourcedFlightOf(a);
            Check("fly descent recast: a recast while airborne replaces the effect; the flight on the old one takes the existing free release (no descent), and the new effect takes off again",
                (string)recast["recastAirborne"] == "Success" && ((string)recast["last"] ?? "").Contains("|Other|") && (bool)recast["groundedAfterRecast"]
                && product.FlyEffects(a).Length == 1 && ((string)recast["takeoffAgain"] ?? "").Contains("|TakeOff|") && (string)recast["tokenAgain"] != tokenBefore && product.FlyingOnSpell(a), recast);

            // 4. Wings on as well: the Fly flight's end descends on the spell and never moves onto the Wings.
            var wingsCase = new JObject();
            record["wings"] = wingsCase;
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-descent");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            product.TrySetAltitude(a, 3f);
            yield return Seconds(1.2f);
            wingsCase["tokenBefore"] = product.SourcedFlightOf(a);
            wingsCase["shortened"] = ShortenEffect(FlyBuffOn(a), 1f);
            yield return WatchDescent(a, wingsCase, false);
            wingsCase["wingsStillOn"] = wings != null && wings.IsOn;
            CommandOutcome onWings = Outcome(a, "ascend", wingsCase, "wingsTakeoff");
            yield return Seconds(1.2f);
            wingsCase["wingsSource"] = product.SourcedFlightOf(a);
            Check("fly descent wings: with Wings on as well, the Fly flight's expiry descends on the spell (never moved onto the Wings); the Wings stay on and take off afterwards",
                (bool)wingsCase["shortened"] && DescentHeld(wingsCase, "Expired", false) && (bool)wingsCase["wingsStillOn"] && onWings != null && onWings.Accepted
                && ((string)wingsCase["wingsSource"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal), wingsCase);
            Outcome(a, "land", wingsCase, "wingsLand");
            yield return Seconds(1.5f);
            if (wings != null) wings.IsOn = false;
        }

        /// <summary>The effect expires while a paid aimed order flies, in native turn-based combat on the flyer's own turn.</summary>
        private IEnumerator FlyDescentTurn(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-descent-turn", ["record"] = record });
            EnsureMoveOrderCounter();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyDescentTurn", () => LandIfHeld(a)));
            Unarmour(a, record);
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["takeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            StartInjector();
            var setup = new JObject();
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 9f);
            if (enemy == null || !ClimbedToStageAltitude(setup) || !product.FlyingOnSpell(a))
            {
                Check("fly descent turn setup: on the spell at 3.0 m in native turn-based combat on the flyer's turn", false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check("fly descent turn setup: on the spell at 3.0 m in native turn-based combat on the flyer's turn", TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            // A long aimed order (8 m out, climbing 1 m), paid; the effect expires a moment after it starts.
            var order = new JObject();
            record["order"] = order;
            SetRemainingMetres(a, turn, 30f);
            yield return Seconds(0.2f);
            Vector3 far = Node(GroundOf(a) + forward * 8f);
            yield return AimTo(a, far, 13f, order, "probe");
            float quoted = product.AimCostMetres ?? 0f;
            order["quoted"] = quoted;
            float speed = a.CurrentSpeedMps;
            float before = turn.GetRemainingTime();
            int ended = product.AimOrdersEndedByRelease;
            yield return CommitAim(a, far, 13f, order);
            for (float w = 0f; w < 3f && (a.Position - far).To2D().magnitude > 6f; w += 0.02f) yield return null;
            order["shortened"] = ShortenEffect(FlyBuffOn(a), 0.2f);
            Vector3 atLoss = a.Position;
            var descent = new JObject();
            record["descent"] = descent;
            yield return WatchDescent(a, descent, false);
            yield return Seconds(1f);
            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["orderEnded"] = product.AimOrdersEndedByRelease - ended;
            order["movedAfterLoss"] = (a.Position - atLoss).To2D().magnitude;
            order["legsAfter"] = product.AimLegCount;
            order["turnStillFlyers"] = ReferenceEquals(CurrentTurn, turn) && CurrentTurn?.Unit == a;
            Check("fly descent turn: the spell expiring mid-order ends the order at once (no further leg, no sideways move beyond its stop), its charge is settled once within its quote, and the flyer drifts down",
                (int?)order["commit"]?["committed"] == 1 && (bool)order["shortened"] && (int)order["orderEnded"] == 1 && (int)order["legsAfter"] == 0
                && (float)order["movedAfterLoss"] < 0.6f && (float)order["spentMetres"] <= quoted + 0.01f && (float)order["spentMetres"] > 0f
                && (bool?)descent["grounded"] == true && ((string)descent["last"] ?? "").Contains("|Expired|"), record);
            // The turn goes on: the flyer can still be given an ordinary order, and the turn can be ended.
            yield return EndTurn(CurrentTurn);
            yield return Seconds(1f);
            Check("fly descent turn after: the turn completes normally after the descent (no frozen turn), and the flyer stays on the ground",
                CurrentTurn == null || CurrentTurn.Unit != a || !ReferenceEquals(CurrentTurn, turn), new JObject { ["grounded"] = product.OwnedAltitude(a) == null });
        }
    }
}
