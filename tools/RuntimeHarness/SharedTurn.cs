using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Use the first recipient's actual partial voluntary descent. The removal stimulus
        // is a targeted rule, not a spell slot spent by a third actor out of turn.
        private IEnumerator SharedTurn(UnitEntityData a, UnitEntityData b, UnitEntityData wizard, Buff[] effects, JObject record)
        {
            var turns = new JArray();
            record["turns"] = turns;
            record["stimulus"] = "product commands and injected RuleDispelMagic with no check";
            var clip = new ClipRecorder(720, .9f);
            ClipRecorder.CloseHoverTooltips();
            EnableTurnBased();
            var enemy = SpawnEnemy(MeleeEnemyName, GroundOf(a) - AwayFromCamera(a) * 9f);
            if (enemy == null) { Check("shared turn setup: opponent missing", false, record); yield break; }
            // Sprint 24 (s24-2: combat never started on either stack, no enemy ever in combat): as s02-encounter and the S19
            // reliability cells do, the spawned opponent gets a second before the fight starts and keeps its AI until turn-based
            // combat runs; then its AI is off for the recipients' turns.
            yield return Seconds(1f);
            foreach (var unit in new[] { enemy, a, b }) RaiseHitPoints(unit);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            enemy.IsBrainActive = false;
            TurnController turn = null;
            bool launched = TurnBasedReady() && !product.PilotEnabled && !product.DestinationControls
                && ReachedStep(a, 1.5f) && ReachedStep(b, 3.5f);
            Check("shared turn setup: both recipients entered combat airborne", launched, record);
            if (!launched) yield break;

            // B before and after A. No artificial replenishment or simulated turn change.
            foreach (var actor in new[] { b, a, b })
            {
                if (turn != null) yield return EndTurn(turn);
                TurnController found = null;
                for (int pass = 0; pass < 3 && found == null; pass++)
                    yield return FlyerTurn(actor, turn, t => found = t);
                turn = found;
                if (turn == null || turn.Unit != actor || !ReferenceEquals(CurrentTurn, turn))
                {
                    Check("shared turn actor: missing turn", false, record);
                    yield break;
                }
                Select(actor);
                Focus(actor);
                yield return Seconds(.3f);
                var peer = actor == a ? b : a;
                var home = GroundOf(actor);
                int index = turns.Count;
                var frames = new JArray();
                var row = new JObject
                {
                    ["id"] = actor.UniqueId, ["other"] = peer.UniqueId, ["samples"] = frames,
                    ["effect"] = InstanceOfEffect(product.BoundSourceBuff(actor) as Buff),
                    ["from"] = actor.FlyHeight, ["peerBefore"] = peer.FlyHeight,
                    ["before"] = TurnReading(actor, turn), ["speed"] = product.FlightSpeedOf(actor),
                };
                turns.Add(row);
                string action = index == 0 ? "ascend" : index == 1 ? "land" : "descend";
                row["command"] = action;
                bool accepted = Outcome(actor, action)?.Accepted == true;
                row["accepted"] = accepted;
                int count = product.Settlements;
                bool removed = false;
                float deadline = Time.realtimeSinceStartup + 8f;
                while (accepted && ReferenceEquals(CurrentTurn, turn) && Time.realtimeSinceStartup < deadline)
                {
                    yield return new WaitForEndOfFrame();
                    JObject sample = SampleHeight(actor, home);
                    sample["remaining"] = turn.GetRemainingTime();
                    sample["protected"] = product.FlyDescending(actor);
                    sample["other"] = peer.FlyHeight;
                    sample["peerEffect"] = InstanceOfEffect(product.BoundSourceBuff(peer) as Buff);
                    sample["delta"] = Game.Instance.TimeController.GameDeltaTime;
                    frames.Add(sample);
                    if (index == 1 && !removed && actor.FlyHeight < 1.16f && actor.FlyHeight > .55f)
                    {
                        removed = true;
                        row["atLoss"] = actor.FlyHeight;
                        row["lossFrame"] = Time.frameCount;
                        row["beforeLoss"] = TurnReading(actor, turn);
                        var log = new DescentDispelLog();
                        EventBus.Subscribe(log);
                        try
                        {
                            if (ReferenceEquals(product.BoundSourceBuff(actor), effects[0]))
                                Rulebook.Trigger(new RuleDispelMagic(wizard, actor, effects[0], RuleDispelMagic.CheckType.None, StatType.Unknown));
                        }
                        finally { EventBus.Unsubscribe(log); }
                        row["rules"] = new JArray(log.Rules.Select(pair => pair.Value));
                        row["sameFrame"] = actor.FlyHeight;
                        row["drifting"] = product.FlyDescending(actor);
                        row["report"] = product.FlyDescentLast;
                        row["atSettlement"] = TurnReading(actor, turn);
                        var attempt = Outcome(actor, "ascend");
                        row["orderRefused"] = attempt != null && !attempt.Accepted && (attempt.Refusal ?? "").Contains("drifting down");
                    }
                    if (frames.Count % 3 == 0) yield return clip.Capture();
                    if (product.Settlements != count && !product.FlyDescending(actor) && product.AimLegCount == 0) break;
                }
                yield return Frames(8);
                row["after"] = TurnReading(actor, turn);
                row["final"] = actor.FlyHeight;
                row["otherFinal"] = peer.FlyHeight;
                row["legs"] = product.AimLegCount;
                row["afterA"] = InstanceOfEffect(product.BoundSourceBuff(a) as Buff);
                row["afterB"] = InstanceOfEffect(product.BoundSourceBuff(b) as Buff);
                row["barA"] = product.FlyCommandShown(a);
                row["barB"] = product.FlyCommandShown(b);
                // Sprint 24 (s24-3 failed this on B's first turn with every recorded value as expected): each condition recorded.
                row["conditions"] = new JObject
                {
                    ["accepted"] = accepted, ["sameTurn"] = ReferenceEquals(CurrentTurn, turn), ["noLegs"] = product.AimLegCount == 0,
                    ["settlements"] = product.Settlements - count, ["boundB"] = ReferenceEquals(product.BoundSourceBuff(b), effects[1]),
                    ["bAt"] = ReachedStep(b, index == 2 ? 3.5f : 4.5f), ["bProbe"] = NativeProbe.Unit(b, product),
                    ["aState"] = index == 0 ? ReachedStep(a, 1.5f) : RecipientLanded(a) && FlyBuffOn(a) == null, ["aProbe"] = NativeProbe.Unit(a, product),
                };
                bool ok = accepted && ReferenceEquals(CurrentTurn, turn) && product.AimLegCount == 0 && product.Settlements == count + 1
                    && ReferenceEquals(product.BoundSourceBuff(b), effects[1]) && ReachedStep(b, index == 2 ? 3.5f : 4.5f)
                    // The dispelled A lands while B flies on (s24-4): the per-recipient landed state, not LandedState's nobody airborne.
                    && (index == 0 ? ReachedStep(a, 1.5f) : RecipientLanded(a) && FlyBuffOn(a) == null)
                    && (index != 1 || removed && (bool)row["drifting"] && (bool)row["orderRefused"]);
                Check("shared turn actor: one controlled movement on the recipient's own turn", ok, row);
                if (!ok) yield break;
            }
            record["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "shared-turn.gif"));
            Check("shared turn take: one paid landing interrupted between two sibling turns",
                clip.Failure == null && (long)record["bytes"] > 0 && FlyBuffOn(a) == null && ReachedStep(b, 3.5f), record);
            evidence.WriteJson("shared-turn", record);
        }
    }
}
