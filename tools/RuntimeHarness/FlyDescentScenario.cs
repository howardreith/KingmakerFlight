using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.Controllers.Rest;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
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

        /// <summary>
        /// Turn-based combat: watches a descent as turns pass (ending each of the flyer's own turns that comes), sampling its
        /// height against the game's time, until it lands or 90 s pass.
        /// </summary>
        private IEnumerator DescentAcrossTurns(UnitEntityData a, JObject into, float from)
        {
            var samples = new JArray();
            into["samples"] = samples;
            Vector3 start = a.Position;
            double? lossAt = null, landedAt = null;
            float last = from;
            bool monotonic = true;
            int ended = 0;
            for (float w = 0f; w < 90f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                double game = Game.Instance.TimeController.GameTime.TotalSeconds;
                float? h = product.OwnedAltitude(a);
                bool descending = product.FlyDescending(a);
                if (descending && !lossAt.HasValue) lossAt = game;
                if (h.HasValue && h.Value > last + 0.001f) monotonic = false;
                if (h.HasValue) last = h.Value;
                if (samples.Count < 400 && (samples.Count == 0 || descending)) samples.Add(new JArray(Math.Round(game, 3), h.HasValue ? Math.Round(h.Value, 3) : -1, descending));
                if (lossAt.HasValue && !h.HasValue)
                {
                    landedAt = game;
                    break;
                }

                // The turns go on: the turn-based tick runs only unpaused, and every turn but the flyer's own while it
                // drifts down is ended (the inactive enemy's, the Wizard's, and the flyer's while its effect waits to run out).
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                TurnController live = CurrentTurn;
                if (live != null && TurnBasedReady() && (live.Status == TurnController.TurnStatus.Preparing || live.Status == TurnController.TurnStatus.Acting)
                    && !(live.Unit == a && descending))
                {
                    ended++;
                    yield return EndTurn(live);
                }
            }

            into["turnsEnded"] = ended;

            yield return Frames(5);
            into["from"] = from;
            into["clockSeconds"] = lossAt.HasValue && landedAt.HasValue ? landedAt.Value - lossAt.Value : -1;
            // The game time the descent applied, from the product's own record ("game seconds N"): the frames' delta time.
            string report = product.FlyDescentLast ?? "";
            int at = report.IndexOf("|game seconds ", StringComparison.Ordinal);
            into["measuredGameSeconds"] = at < 0 ? -1 : double.Parse(report.Substring(at + 14).Split('|')[0], System.Globalization.CultureInfo.InvariantCulture);
            into["expectedGameSeconds"] = from / 3.048f;
            into["monotonic"] = monotonic;
            into["drift"] = (a.Position - start).To2D().magnitude;
            into["grounded"] = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            into["last"] = product.FlyDescentLast;
        }

        private static JObject CombatState(UnitEntityData a, UnitEntityData wizard) => new JObject
        {
            ["turnBased"] = TurnBasedReady(), ["inCombat"] = Game.Instance.Player.IsInCombat, ["turn"] = CurrentTurn?.Unit?.CharacterName,
            ["flyerInCombat"] = a.CombatState.IsInCombat, ["wizardInCombat"] = wizard?.CombatState.IsInCombat, ["clock"] = Game.Instance.TimeController.GameTime.TotalSeconds,
        };

        /// <summary>The Wizard's prepared Fly cast on the target through the game's cast rule (no command); the rule's result.</summary>
        private string RecastByRule(UnitEntityData wizard, UnitEntityData target, JObject into)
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

        private static bool TurnDescentHeld(JObject d, string cause) =>
            (bool?)d["grounded"] == true && (bool?)d["monotonic"] == true && (float)d["drift"] < 0.05f
            && Math.Abs((double)d["measuredGameSeconds"] - (double)(float)d["expectedGameSeconds"]) < 0.35
            && ((string)d["last"] ?? "").Contains("|" + cause + "|") && ((string)d["last"] ?? "").Contains("|landed|");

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

            // In native turn-based combat the game's clock stands still during a turn (CombatController.TickTime), while each
            // frame still passes game delta time, as a move does; an effect's time therefore runs out only between turns. The
            // descent is driven by that delta time: 60 ft per 6 s of it, during the turn as a move would be.
            //
            // 1. A Dispel Magic mid-order on the flyer's own turn: a long aimed order (8 m out, climbing 1 m), paid; once it has
            // moved 2 m the game's dispel rule removes the effect (its check skipped: test setup, the open scenario rolls real
            // ones). The order ends at once and its charge is settled within its quote, the flyer's orders are refused, and it
            // drifts straight down at the descent's rate on that turn.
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
            Vector3 from = GroundOf(a);
            yield return CommitAim(a, far, 13f, order);
            for (float w = 0f; w < 3f && (GroundOf(a) - from).To2D().magnitude < 2f; w += 0.02f) yield return null;
            Buff effect = FlyBuffOn(a);
            order["dispelled"] = effect != null;
            double frozenAt = Game.Instance.TimeController.GameTime.TotalSeconds;
            if (effect != null) Rulebook.Trigger(new RuleDispelMagic(wizard ?? a, a, effect, RuleDispelMagic.CheckType.None, StatType.Unknown));
            Vector3 atLoss = a.Position;
            float? lossHeight = product.OwnedAltitude(a);
            yield return Frames(3);
            order["descending"] = product.FlyDescending(a);
            CommandOutcome refused = Outcome(a, "ascend", order, "orderDuringDescent");
            order["orderRefused"] = refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("drifting down");
            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["orderEnded"] = product.AimOrdersEndedByRelease - ended;
            order["movedAfterLoss"] = (a.Position - atLoss).To2D().magnitude;
            var dispelDescent = new JObject();
            record["dispelDescent"] = dispelDescent;
            yield return DescentAcrossTurns(a, dispelDescent, lossHeight ?? 0f);
            order["legsAfter"] = product.AimLegCount;
            order["movedAfterLoss"] = (a.Position - atLoss).To2D().magnitude;
            order["clockStill"] = Math.Abs(Game.Instance.TimeController.GameTime.TotalSeconds - frozenAt) < 0.001;
            order["turnStillFlyers"] = CurrentTurn?.Unit == a;
            Check("fly descent turn dispel: a dispel mid-order on the flyer's turn ends the order at once (no further leg, no sideways move), settles its charge once within its quote, and refuses the flyer's orders while it drifts down",
                (int?)order["commit"]?["committed"] == 1 && (bool)order["dispelled"] && (int)order["orderEnded"] == 1 && (int)order["legsAfter"] == 0
                && (float)order["movedAfterLoss"] < 0.6f && (float)order["spentMetres"] <= quoted + 0.01f && (float)order["spentMetres"] > 0f
                && (bool)order["descending"] && (bool)order["orderRefused"], record);
            Check("fly descent turn dispel descent: on the flyer's own turn (the game's clock still) it drifts straight down at 60 ft per 6 s of the turn's game time to the ground",
                TurnDescentHeld(dispelDescent, "Dispelled") && (bool)order["clockStill"] && (bool)order["turnStillFlyers"], dispelDescent);

            // 2. The spell's own expiry between turns. Still on the flyer's turn, on the ground: the Wizard's prepared Fly
            // (prepared again and rested if spent: test setup) is cast on it through the game's cast rule (RuleCastSpell,
            // injected: it is not the Wizard's turn). The flyer takes off by its command and climbs to 3 m; its time is
            // shortened to end half a second of game time later (test setup) and the turn is ended: the effect runs out when
            // the game's clock moves between turns, and the flyer drifts down.
            var expiry = new JObject();
            record["expiry"] = expiry;
            expiry["before"] = CombatState(a, wizard);
            expiry["recast"] = RecastByRule(wizard, a, expiry);
            for (float w = 0f; w < 5f && product.FlyEffects(a).Length == 0; w += 0.1f) yield return Seconds(0.1f);
            TurnController again = CurrentTurn;
            expiry["flyerTurn"] = again?.Unit == a;
            expiry["effects"] = new JArray(product.FlyEffects(a));
            if (again?.Unit == a && product.FlyEffects(a).Length == 1)
            {
                Select(a);
                SetRemainingMetres(a, again, 30f);
                yield return Seconds(0.3f);
                expiry["takeoff"] = product.ClickFlyCommand(a);
                yield return Seconds(1.2f);
                expiry["climb"] = product.TrySetAltitude(a, 3f);
                yield return Seconds(1.5f);
                expiry["height"] = product.OwnedAltitude(a);
                expiry["shortened"] = ShortenEffect(FlyBuffOn(a), 0.5f);
                expiry["clockAtEnd"] = Game.Instance.TimeController.GameTime.TotalSeconds;
                yield return EndTurn(again);
            }

            expiry["afterEnd"] = CombatState(a, wizard);
            float expiryFrom = (float?)expiry["height"] ?? 0f;
            yield return DescentAcrossTurns(a, expiry, expiryFrom);
            Check("fly descent turn expiry: the spell running out between turns drifts the flyer down at 60 ft per round of game time, straight down, to the ground",
                (bool?)expiry["shortened"] == true && expiryFrom > 2.5f && TurnDescentHeld(expiry, "Expired"), expiry);

            // The turns go on: the flyer's turn (already current, or the next to come) acts on the ground and ends normally;
            // every other turn is ended as it comes (the turn-based tick runs only unpaused). Up to 60 s.
            var after = new JObject { ["before"] = CombatState(a, wizard) };
            var turnsSeen = new JArray();
            after["turnsSeen"] = turnsSeen;
            TurnController flyerTurn = null, previousSeen = null;
            for (float w = 0f; w < 60f && flyerTurn == null; w += Time.unscaledDeltaTime)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                TurnController live = CurrentTurn;
                if (live != null && TurnBasedReady() && (live.Status == TurnController.TurnStatus.Preparing || live.Status == TurnController.TurnStatus.Acting))
                {
                    if (!ReferenceEquals(live, previousSeen) && turnsSeen.Count < 20) turnsSeen.Add(live.Unit?.CharacterName);
                    previousSeen = live;
                    if (live.Unit == a) { flyerTurn = live; break; }
                    yield return EndTurn(live);
                    continue;
                }

                yield return null;
            }

            bool grounded = product.OwnedAltitude(a) == null && a.FlyHeight == 0f;
            after["grounded"] = grounded;
            after["flyerTurn"] = flyerTurn != null;
            if (flyerTurn != null)
            {
                Select(a);
                yield return Seconds(0.5f);
                // On the ground, with the spell gone, the command is gone and a takeoff is refused.
                after["command"] = product.FlyCommandShown(a);
                after["takeoffRefused"] = product.TryTakeOff(a, .5f) != null;
                yield return EndTurn(flyerTurn);
                yield return Seconds(1f);
                after["ended"] = !ReferenceEquals(CurrentTurn, flyerTurn) || flyerTurn.Status == TurnController.TurnStatus.Ended;
            }

            after["end"] = CombatState(a, wizard);
            Check("fly descent turn after: the flyer's next turn comes and completes normally after the descents (no frozen turn), on the ground with no Fly command",
                flyerTurn != null && grounded && (bool?)after["ended"] == true && after["command"]?.Type == JTokenType.Null && (bool?)after["takeoffRefused"] == true, after);
        }
    }
}
