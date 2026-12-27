using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // The native samples without the pending one (s15-turn-wings-timeout-open, R8-F1).
        private bool turnWithoutPending;

        private IEnumerator DirectTurn(UnitEntityData a, UnitEntityData b, bool spell, bool pilot)
        {
            var record = new JObject { ["spell"] = spell, ["pilot"] = pilot,
                ["input"] = "injected Ctrl motion, game ground handler and Land command", ["fixedDie"] = pilot ? 20 : 0 };
            stages.Add(new JObject { ["label"] = "direct-turn", ["record"] = record });
            if (spell)
            {
                yield return FlySpellSetup(a, record);
                if (flySpellBuff == null) yield break;
            }
            yield return WithSourceWatch(DirectTurnPlay(a, b, spell, pilot, record), a, b,
                spell ? (Func<string>)(() => flySpellBuff) : null);
        }

        private IEnumerator DirectTurnPlay(UnitEntityData a, UnitEntityData b, bool spell, bool pilot, JObject record)
        {
            bool initial = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("direct-turn", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initial);
            }));
            if (!spell)
            {
                var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
                if (wings != null && !wings.IsOn) wings.IsOn = true;
                Select(a);
                yield return Frames(6);
                record["wingsSlot"] = EnsureWingsSlot(a, wings);
                Select(b);
                yield return Seconds(.5f);
                Select(a);
                Game.Instance.UI.SelectionManager.UnselectUnit(b);
                yield return Seconds(.8f);
            }
            Unarmour(a, record);
            if (pilot)
            {
                record["diceInstalled"] = ForcedDice.Install(harmony);
                ForcedDice.Always = 20;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
                record["pilotSwitch"] = product.SetPilot(true);
            }
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            if (spell) record["flyClick"] = product.ClickFlyCommand(a);
            else Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            record["setupHeight"] = product.TrySetAltitude(a, 1.25f);
            yield return Seconds(.4f);
            Vector3 home = GroundOf(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + Vector3.Cross(Vector3.up, AwayFromCamera(a)).normalized * 8f);
            if (enemy == null) { Check("direct turn setup: native opponent", false, record); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            Select(a);
            yield return Seconds(.5f);
            bool ready = !initial && TurnBasedReady() && turn?.Unit == a && ReferenceEquals(CurrentTurn, turn)
                && product.PilotEnabled == pilot && product.FlyingOnSpell(a) == spell && ReachedStep(a, 1.25f);
            Check("direct turn setup: verified source at 1.25 m on the actor's turn", ready, record);
            if (!ready) yield break;
            var input = new DestinationSample { Ground = home, Y = Screen.height * .35f };
            StartInjector();
            AimInjector.Destination = input;
            yield return Frames(5);
            var clip = new ClipRecorder(720, .95f);
            ClipRecorder.CloseHoverTooltips();
            var charges = new JArray();
            record["charges"] = charges;
            // No budget edits during this take. The native turn and speed supply every balance.
            foreach (float target in new[] { 3.50f, 4f, 0f })
            {
                var row = new JObject();
                charges.Add(row);
                var heights = new JArray();
                row["samples"] = heights;
                float from = a.FlyHeight, speed = product.FlightSpeedOf(a);
                float price = target == 0f ? from * (spell ? .5f : 1f) : (target - from) * 2f;
                int settlements = product.Settlements, rolls = product.PilotCheckCounts[0], searches = product.AimRouteRequests;
                float before = turn.GetRemainingTime();
                row["speed"] = speed;
                row["from"] = from;
                row["to"] = target;
                row["expected"] = price;
                row["before"] = before * speed;
                if (target != 0f)
                {
                    input.Ctrl = true;
                    yield return Frames(4);
                    input.Y += (5f + (target - from) * 60f) * Screen.height / 1080f;
                    yield return clip.Record(.45f);
                    row["quote"] = product.AimCostMetres;
                    row["label"] = product.AimLabel;
                    row["allowed"] = product.AimAllowed;
                    if (product.AimAllowed) Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, home, 0, false, false);
                    input.Ctrl = false;
                }
                else
                {
                    row["landing"] = Outcome(a, "land")?.Accepted == true;
                }
                float end = Time.realtimeSinceStartup + 8f;
                while (Time.realtimeSinceStartup < end && ReferenceEquals(turn, CurrentTurn))
                {
                    yield return new WaitForEndOfFrame();
                    var sample = SampleHeight(a, home);
                    sample["balance"] = turn.GetRemainingTime() * speed;
                    heights.Add(sample);
                    if (heights.Count % 3 == 0) yield return clip.Capture();
                    if (product.Settlements != settlements && product.AimLegCount == 0) break;
                }
                yield return Frames(4);
                float after = turn.GetRemainingTime();
                row["after"] = after * speed;
                row["settlements"] = product.Settlements - settlements;
                row["receipt"] = product.LastSettlement;
                row["rolled"] = product.PilotCheckCounts[0] - rolls;
                row["searches"] = product.AimRouteRequests - searches;
                row["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
                row["final"] = a.FlyHeight;
                bool ok = (bool)row["sameTurn"] && speed > 0 && (int)row["searches"] == 0
                    && (int)row["settlements"] == 1 && (int)row["rolled"] == (pilot && target != 0 ? 1 : 0)
                    && Math.Abs((before - after) * speed - price) < .005f && heights.Any(h =>
                        (float)h["height"] > Math.Min(from, target) + .01f && (float)h["height"] < Math.Max(from, target) - .01f)
                    && heights.All(h => (float)h["drift"] <= .05f && Math.Abs((float)h["view"] - (float)h["entity"]) < .01f)
                    && (target == 0f ? (bool)row["landing"] && LandedState(a)
                        : ReachedStep(a, target) && Math.Abs(((float?)row["quote"] ?? -1) - price) < .001f);
                Check("direct turn price: the acting turn spent one measured vertical price", ok, row);
                if (!ok) break;
            }
            if (charges.Count == 3 && LandedState(a))
            {
                ObserveRouteCallbacks();
                bool installed = InstallRouteAnswerDelay();
                record["delayInstalled"] = installed;
                if (installed)
                {
                    yield return EndTurn(turn);
                    TurnController reversal = null;
                    yield return FlyerTurn(a, turn, t => reversal = t);
                    if (reversal != null)
                    {
                        yield return ReverseTurn(a, reversal, input, spell, pilot, record);
                        if (!spell && !pilot && LandedState(a))
                        {
                            yield return VerticalReversals(a, reversal, input, record, clip);
                            // Codex round 8 (R8-F1): `s15-turn-wings-timeout-open` runs the native samples without the pending one,
                            // which is blocked after two attempts and is not repeated.
                            foreach (string sample in turnWithoutPending ? new[] { "inTime", "late", "untaken" } : new[] { "inTime", "late", "untaken", "pending" })
                            {
                                var prior = CurrentTurn;
                                if (prior?.Unit != a || !LandedState(a)) break;
                                yield return EndTurn(prior);
                                TurnController next = null;
                                yield return FlyerTurn(a, prior, t => next = t);
                                if (next == null) break;
                                yield return ReverseTurn(a, next, input, false, false, record, sample);
                            }
                            reversal = CurrentTurn;
                            // s17-h9 (20261225T135457Z, 135811Z): the first run to reach here; after the untaken sample the
                            // landing left her at 0.5 m (its answer is now recorded in the sample). Landed on her next turn.
                            if (reversal?.Unit == a && !LandedState(a))
                            {
                                var landing = new JObject();
                                record["landingBeforeMoving"] = landing;
                                yield return EndTurn(reversal);
                                TurnController next = null;
                                yield return FlyerTurn(a, reversal, t => next = t);
                                if (next?.Unit == a)
                                {
                                    Outcome(a, "land", landing, "landing");
                                    for (float waited = 0f; waited < 3f && !LandedState(a); waited += .2f) yield return Seconds(.2f);
                                }
                                landing["landed"] = LandedState(a);
                                reversal = CurrentTurn;
                            }
                        }
                        if (reversal?.Unit == a && LandedState(a))
                            yield return MovingTurn(a, reversal, spell, pilot, input, record, clip);
                    }
                }
            }
            record["frames"] = clip.FrameCount;
            record["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "turn.gif"));
            Check("direct turn take: two charged climbs and a paid touchdown", charges.Count == 3 && (long)record["bytes"] > 0
                && clip.Failure == null && LandedState(a), record);
            evidence.WriteJson("direct-turn", record);
        }

        // Exercise the deferred source and a moving redirect on a second, real acting turn.
        private IEnumerator MovingTurn(UnitEntityData a, TurnController previous, bool spell, bool pilot,
            DestinationSample input, JObject record, ClipRecorder clip)
        {
            var row = new JObject { ["input"] = "action slot, injected Ctrl pointer, resolved ground clicks, withheld path acceptance" };
            record["moving"] = row;
            yield return EndTurn(previous);
            TurnController turn = null;
            yield return FlyerTurn(a, previous, next => turn = next);
            if (turn == null) { Check("direct moving turn: missing actor", false, row); yield break; }
            Select(a);
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "redirect");
            if (wings == null) { Check("direct moving turn: missing Wings", false, row); yield break; }
            if (!wings.IsOn) wings.IsOn = true;
            if (!spell) row["slot"] = EnsureWingsSlot(a, wings);
            Focus(a);
            yield return Seconds(.9f);
            Vector3 home = GroundOf(a);
            var effect = FlyBuffOn(a);
            var launch = new JArray();
            row["launch"] = launch;
            row["wings"] = wings.IsOn;
            row["genericSpeed"] = product.FlightSpeedOf(a);
            int settlements = product.Settlements;
            float before = turn.GetRemainingTime();
            if (spell) row["click"] = product.ClickFlyCommand(a);
            else
            {
                var slot = WingsSlot(a, wings);
                row["released"] = SlotRelease(slot, SlotDown(slot));
                row["click"] = product.WingsLastClick;
            }
            for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end;)
            {
                yield return new WaitForEndOfFrame();
                var frame = SampleHeight(a, home);
                launch.Add(frame);
                if (a.FlyHeight > 0f && row["first"] == null)
                {
                    row["first"] = a.FlyHeight;
                    row["bound"] = product.SourcedFlightOf(a);
                    row["spell"] = product.FlyingOnSpell(a);
                    row["exact"] = spell ? effect != null && ReferenceEquals(product.BoundSourceBuff(a), effect)
                        : product.BoundSourceBuff(a) != null && !product.FlyingOnSpell(a);
                    row["speed"] = product.FlightSpeedOf(a);
                    row["spellFeet"] = product.FlySpellSpeedFeet(a);
                }
                if (launch.Count % 3 == 0) yield return clip.Capture();
                if (product.AimLegCount == 0) break;
            }
            float speed = product.FlightSpeedOf(a);
            row["takeoffTime"] = before - turn.GetRemainingTime();
            row["takeoffSettlements"] = product.Settlements - settlements;
            row["height"] = a.FlyHeight;
            bool acquired = ReferenceEquals(turn, CurrentTurn) && ReachedStep(a, .5f) && (bool?)row["exact"] == true
                && (string)row["bound"] == product.SourcedFlightOf(a) && (bool?)row["spell"] == spell
                && (int)row["takeoffSettlements"] == 1 && Mathf.Abs((float)row["takeoffTime"] * speed - .5f) < .005f;
            Check("direct moving launch: specific source and time through first deferred write", acquired, row);
            if (!acquired) yield break;

            row["delayInstalled"] = record["delayInstalled"];
            int orders = product.AimOrdersCommitted;
            settlements = product.Settlements;
            input.Ground = home;
            input.X += 80f;
            input.Y = Screen.height * .25f;
            input.Ctrl = true;
            yield return Frames(4);
            input.Y += (5f + 4f * 60f) * Screen.height / 1080f;
            yield return Seconds(.4f);
            row["target"] = product.AimTarget;
            row["climbQuote"] = product.AimCostMetres;
            JObject Reading()
            {
                var live = CurrentTurn;
                return new JObject
                {
                    ["frame"] = Time.frameCount, ["turn"] = live?.Unit == a && ReferenceEquals(live, turn)
                        ? product.TurnSerialOf(live) : -1,
                    ["flight"] = product.FlightSerialOf(a), ["source"] = product.SourcedFlightOf(a),
                    ["speed"] = product.FlightSpeedOf(a), ["balance"] = turn.GetRemainingTime(),
                    ["moved"] = turn.TimeMoved, ["bends"] = product.BendChargedMetres, ["height"] = a.FlyHeight
                };
            }
            var budget = new JObject { ["start"] = Reading(), ["external"] = 0f };
            row["budget"] = budget;
            float bendStart = product.BendChargedMetres;
            before = turn.GetRemainingTime();
            float walked = turn.TimeMoved;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            handler.OnClick(null, home, 0, false, false);
            input.Ctrl = false;
            float limit = Time.realtimeSinceStartup + 4f;
            while (a.FlyHeight < 1.15f && Time.realtimeSinceStartup < limit) yield return null;
            if (product.AimOrdersCommitted != orders + 1 || product.AimLegCount != 1)
            {
                Check("direct moving climb: order has to be advancing", false, row);
                yield break;
            }

            Vector3 point = Node(home + AwayFromCamera(a) * 3.5f);
            input.Ground = point;
            input.X += 65f;
            int rolls = product.PilotCheckCounts[0];
            int previews = product.AimPreviewRequests;
            yield return Frames(2);
            // With both experiments off the first click asks for a price. Pilot mode quotes after dwell.
            if (!pilot) handler.OnClick(null, point, 0, false, false);
            limit = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < limit && (product.AimCommitPending || !product.AimAllowed ||
                !(product.AimRouteMetres > 1f))) yield return null;
            row["previews"] = product.AimPreviewRequests - previews;
            row["quoted"] = product.AimCostMetres;
            row["shownHeight"] = a.FlyHeight;
            row["shown"] = product.AimAllowed && product.AimPreviewDrawn;
            row["preview"] = product.AimLabel;
            int withheld = RouteAnswer.Calls;
            RouteAnswer.Withheld = true;
            try
            {
                handler.OnClick(null, point, 0, false, false);
                limit = Time.realtimeSinceStartup + .4f;
                while (RouteAnswer.Calls == withheld && Time.realtimeSinceStartup < limit) yield return null;
                row["delayHeight"] = a.FlyHeight;
                yield return new WaitForEndOfFrame();
                yield return null;
                row["releasedHeight"] = a.FlyHeight;
                row["withheld"] = RouteAnswer.Calls - withheld;
            }
            finally { RouteAnswer.Withheld = false; }

            var samples = new JArray();
            row["travel"] = samples;
            limit = Time.realtimeSinceStartup + 7f;
            do
            {
                yield return new WaitForEndOfFrame();
                if (row["handoff"] == null && product.AimOrdersCommitted == orders + 2)
                {
                    row["handoff"] = a.FlyHeight;
                    budget["swap"] = Reading();
                    // The first native walking tick may already be in this frame.
                    row["verticalPaid"] = (before - turn.GetRemainingTime() - (turn.TimeMoved - walked)) * speed
                        - (product.BendChargedMetres - bendStart);
                    row["receipt"] = product.LastSettlement;
                    row["order"] = product.AimLastOrder;
                }
                var sample = Reading();
                sample["game"] = Game.Instance.TimeController.GameTime.TotalSeconds;
                sample["miss"] = (GroundOf(a) - point).To2D().magnitude;
                samples.Add(sample);
                if (spell && !pilot && budget["swap"] != null && (float)budget["external"] == 0f
                    && ReferenceEquals(turn, CurrentTurn) && product.AimLegCount == 1)
                {
                    // A known independent movement debit on this isolated fixture.
                    float prior = turn.GetRemainingTime();
                    a.CombatState.Cooldown.MoveAction += .1f / speed;
                    turn.ActionsStates.UpdateMoveDistance();
                    budget["external"] = (prior - turn.GetRemainingTime()) * speed;
                }
                if (samples.Count % 3 == 0) yield return clip.Capture();
            } while ((product.AimCommitPending || product.AimLegCount > 0) && Time.realtimeSinceStartup < limit);
            yield return Frames(8);
            budget["end"] = Reading();
            float horizontal = (turn.TimeMoved - walked) * speed;
            float bendFees = product.BendChargedMetres - bendStart;
            float charged = (before - turn.GetRemainingTime()) * speed;
            float expected = 2 * ((float?)row["handoff"] ?? 0f) - 1f + horizontal + bendFees + (float)budget["external"];
            budget["walkMetres"] = horizontal;
            budget["chargedMetres"] = charged;
            budget["expectedMetres"] = expected;
            row["settlements"] = product.Settlements - settlements;
            row["redirectRolls"] = product.PilotCheckCounts[0] - rolls;
            row["orders"] = product.AimOrdersCommitted - orders;
            row["final"] = a.FlyHeight;
            row["miss"] = (GroundOf(a) - point).To2D().magnitude;
            row["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
            row["sameSource"] = (string)row["bound"] == product.SourcedFlightOf(a);
            row["trace"] = new JArray(product.AimTrace);
            bool redirected = (bool)row["sameTurn"] && (int)row["orders"] == 2 && (int)row["settlements"] == 1
                && (float?)row["handoff"] < 4.49f && (float)row["miss"] < .5f && product.AimLegCount == 0
                && horizontal > 0 && Mathf.Abs(charged - expected) < .01f
                && Mathf.Abs(horizontal + bendFees - ((float?)row["quoted"] ?? -1)) < LevelWalkTolerance;
            Check("direct turn redirect: level handoff before climb endpoint and one interrupted charge", redirected, row);
            if (!redirected) yield break;
            if (!pilot) yield return TimedKeyReceipts(a, turn, row);
            float landingFrom = a.FlyHeight;
            float seconds = turn.GetRemainingTime();
            int paidOrders = product.Settlements;
            row["land"] = Outcome(a, "land")?.Accepted == true;
            if (spell && !pilot)
            {
                // The original turn already demonstrated a full paid landing. Interrupt this one.
                limit = Time.realtimeSinceStartup + 3f;
                while (a.FlyHeight > landingFrom * .65f && Time.realtimeSinceStartup < limit) yield return null;
                var loss = new JObject { ["from"] = landingFrom, ["at"] = a.FlyHeight, ["rule"] = "RuleDispelMagic, no check, self" };
                row["loss"] = loss;
                var pointAtLoss = GroundOf(a);
                loss["bound"] = product.SourcedFlightOf(a);
                loss["paid"] = (seconds - turn.GetRemainingTime()) * speed;
                loss["success"] = effect != null && ReferenceEquals(effect, product.BoundSourceBuff(a))
                    && Rulebook.Trigger(new RuleDispelMagic(a, a, effect, RuleDispelMagic.CheckType.None, StatType.Unknown)).Success;
                yield return Frames(2);
                loss["descending"] = product.FlyDescending(a);
                loss["slot"] = FlyUiState(FlyUiSlot(a));
                loss["shown"] = product.FlyCommandShown(a);
                loss["click"] = product.ClickFlyCommand(a);
                loss["during"] = a.FlyHeight;
                var drift = new JArray();
                loss["path"] = drift;
                limit = Time.realtimeSinceStartup + 5f;
                while (Time.realtimeSinceStartup < limit && product.FlyDescending(a))
                {
                    yield return new WaitForEndOfFrame();
                    drift.Add(SampleHeight(a, pointAtLoss));
                    if (drift.Count % 3 == 0) yield return clip.Capture();
                }
                yield return Frames(5);
                loss["finalPaid"] = (seconds - turn.GetRemainingTime()) * speed;
                loss["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
                loss["settlements"] = product.Settlements - paidOrders;
                loss["after"] = product.FlyCommandShown(a);
                loss["released"] = FlyUiSlot(a) == null && product.SourcedFlightOf(a) == null && wings.IsOn;
                Check("direct dispel: an earned landing charge followed by protected drift",
                    (bool)loss["success"] && (bool)loss["descending"] && (bool)loss["released"]
                    && ((string)loss["click"] ?? "").Contains("drifting down"), loss);
            }
            else
            {
                yield return Seconds(4f);
                if (spell && LandedState(a))
                {
                    // Remove the selected effect in the frame that accepted its takeoff, with Wings still active.
                    var loss = new JObject { ["rule"] = "RuleDispelMagic, no check, self" };
                    row["loss"] = loss;
                    seconds = turn.GetRemainingTime();
                    loss["click"] = product.ClickFlyCommand(a);
                    loss["submitted"] = product.AimLegCount;
                    loss["at"] = a.FlyHeight;
                    loss["success"] = effect != null && ReferenceEquals(effect, FlyBuffOn(a))
                        && Rulebook.Trigger(new RuleDispelMagic(a, a, effect, RuleDispelMagic.CheckType.None, StatType.Unknown)).Success;
                    float highest = 0f;
                    for (int frame = 0; frame < 20; frame++) { yield return null; highest = Mathf.Max(highest, a.FlyHeight); }
                    loss["peak"] = highest;
                    loss["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
                    loss["paid"] = (seconds - turn.GetRemainingTime()) * speed;
                    loss["released"] = product.SourcedFlightOf(a) == null && FlyBuffOn(a) == null && product.AimLegCount == 0 && wings.IsOn;
                    Check("direct dispel: no fallback to Wings before first acquisition",
                        (bool)loss["success"] && (int)loss["submitted"] == 1 && highest == 0f && (bool)loss["released"], loss);
                }
            }
            row["grounded"] = LandedState(a);
            Check("direct moving turn: voluntary landing preserves Wings", LandedState(a) && wings.IsOn, row);
            if (!spell && LandedState(a)) yield return LowLanding(a, turn, pilot, record, clip);
        }

        private IEnumerator LowLanding(UnitEntityData a, TurnController previous, bool changeSpeed, JObject record, ClipRecorder clip)
        {
            yield return EndTurn(previous);
            TurnController turn = null;
            yield return FlyerTurn(a, previous, t => turn = t);
            var row = new JObject { ["changeSpeed"] = changeSpeed };
            record["low"] = row;
            if (turn == null) { Check("low landing: no turn", false, row); yield break; }
            Select(a);
            Focus(a);
            yield return Seconds(.4f);
            Outcome(a, "ascend", row, "launch");
            yield return Seconds(1f);
            if (!ReachedStep(a, .5f))
            {
                // R2a follow-up: where the takeoff was refused and by what (the refusal names the collider the body met).
                row["at"] = new JArray(a.Position.x, a.Position.y, a.Position.z);
                row["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
                row["refusalAt"] = (string)product.Optional("RouteRefusalAt");
                Check("low landing: no hover", false, row);
                yield break;
            }
            float speed = product.FlightSpeedOf(a);
            if (!changeSpeed) SetRemainingMetres(a, turn, .5f);
            var ground = GroundOf(a);
            float before = turn.GetRemainingTime(), moved = turn.TimeMoved;
            int settlements = product.Settlements;
            row["before"] = before * speed;
            row["speed"] = speed;
            row["land"] = Outcome(a, "land")?.Accepted == true;
            float limit = Time.realtimeSinceStartup + 2f;
            do { yield return new WaitForEndOfFrame(); }
            while (Time.realtimeSinceStartup < limit && a.FlyHeight > .35f);
            row["inside"] = SampleHeight(a, ground);
            row["partial"] = (before - turn.GetRemainingTime()) * speed;
            if (a.FlyHeight <= .05f || a.FlyHeight >= .5f || !ReferenceEquals(CurrentTurn, turn))
            {
                Check("low landing: missed interruption", false, row);
                yield break;
            }
            float prior = turn.GetRemainingTime();
            ModifiableValue.Modifier modifier = null;
            try
            {
                if (changeSpeed) modifier = a.Stats.Speed.AddModifier(5, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
                else
                {
                    a.CombatState.Cooldown.MoveAction += .05f / speed;
                    turn.ActionsStates.UpdateMoveDistance();
                }
                row["external"] = (prior - turn.GetRemainingTime()) * speed;
                row["changed"] = product.FlightSpeedOf(a);
                var path = new JArray();
                row["path"] = path;
                do
                {
                    yield return new WaitForEndOfFrame();
                    path.Add(SampleHeight(a, ground));
                } while (product.AimLegCount > 0 && Time.realtimeSinceStartup < limit);
                row["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
                row["left"] = turn.GetRemainingTime() * speed;
                row["walk"] = turn.TimeMoved - moved;
                row["settlements"] = product.Settlements - settlements;
                row["receipt"] = product.LastSettlement;
                row["grounded"] = LandedState(a) && product.AimLegCount == 0;
                yield return clip.Capture();
            }
            finally { if (modifier != null) a.Stats.Speed.RemoveModifier(modifier); }
            Check("low landing: recover and charge the original balance", (bool)row["sameTurn"] && (bool)row["grounded"]
                && (int)row["settlements"] == 1 && Mathf.Abs((float)row["before"] - (float)row["left"] - .5f) < .005f, row);
        }

        private IEnumerator TimedKeyReceipts(UnitEntityData a, TurnController turn, JObject into)
        {
            var keys = new JArray();
            into["keys"] = keys;
            foreach (string test in new[] { "complete", "newer", "stop" })
            {
                string command = test == "newer" ? "descend" : "ascend";
                var key = new JObject { ["case"] = test, ["from"] = a.FlyHeight };
                keys.Add(key);
                int settlements = product.Settlements;
                float before = turn.GetRemainingTime(), speed = product.FlightSpeedOf(a);
                float separate = 0;
                key["issued"] = product.KeyCommand(command);
                key["pending"] = product.PlayerMessage;
                if (test == "newer")
                {
                    // Same destination in the same frame is refused. This message belongs to the second key.
                    product.KeyCommand(command);
                    key["later"] = product.PlayerMessage;
                }
                for (float end = Time.realtimeSinceStartup + 3f; Time.realtimeSinceStartup < end && product.AimLegCount > 0;)
                {
                    yield return null;
                    if (test == "stop" && a.FlyHeight > (float)key["from"] + .3f)
                    {
                        float prior = turn.GetRemainingTime();
                        a.CombatState.Cooldown.MoveAction += .1f / speed;
                        turn.ActionsStates.UpdateMoveDistance();
                        separate = (prior - turn.GetRemainingTime()) * speed;
                        Game.Instance.UI.SelectionManager.Stop();
                        break;
                    }
                }
                yield return Frames(4);
                key["end"] = a.FlyHeight;
                key["message"] = product.PlayerMessage;
                key["settlements"] = product.Settlements - settlements;
                key["external"] = separate;
                float paid = (before - turn.GetRemainingTime()) * speed - separate;
                float left = turn.GetRemainingTime() * speed;
                key["paid"] = paid;
                key["left"] = left;
                key["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
                string feet = (paid / .3048f).ToString("0.#") + " ft of movement spent";
                string balance = (left / .3048f).ToString("0.#") + " ft left this turn";
                string message = product.PlayerMessage ?? "";
                bool ok = (int)key["settlements"] == 1 && (bool)key["sameTurn"] && (test == "newer"
                    ? message.Contains("already on the way") && (string)key["later"] == message
                    : message.Contains(feet) && message.Contains(balance));
                Check("direct timed key: " + test + " owns its message and price", ok, key);
                if (!ok) yield break;
            }
        }

    }
}
