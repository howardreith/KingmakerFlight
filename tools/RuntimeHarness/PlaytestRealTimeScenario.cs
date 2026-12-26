using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Blueprints;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 E1 (owner item 7), `s16-realtime-open`: real-time combat with pause, a Wings flyer, the pilot on (the die fixed
    /// at 20) and destination controls on, against an enemy whose AI acts. The flyer is airborne when combat starts and stays
    /// so; an order in real time flies at its height on game time; during pause an order is replaced and only the final one
    /// runs after resume, nothing moving meanwhile; each completed creature round of 6 s game time is judged once; a landing
    /// and a takeoff in combat; turn-based and back keep the flight; combat ending keeps it too.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private sealed class AttackCounter : IGlobalRulebookHandler<RuleAttackRoll>
        {
            public UnitEntityData Attacker;
            public int Attacks;

            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }

            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (evt.Initiator == Attacker) Attacks++;
            }
        }

        private IEnumerator PlaytestRealTime(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "resolved game ground clicks, API keys, the game's turn-based setting" };
            stages.Add(new JObject { ["label"] = "realtime", ["record"] = record });
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            bool initialDestinations = product.DestinationControls;
            var attacks = new AttackCounter();
            EventBus.Subscribe(attacks);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("realtime", () =>
            {
                EventBus.Unsubscribe(attacks);
                Game.Instance.IsPaused = false;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                turnBased.CurrentValue = turnBasedBefore;
            }));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("realtime entry setup: the flight source", false, record); yield break; }
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(.5f);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            record["pilotSwitch"] = product.SetPilot(true);
            product.SetDestinationControls(true);
            Focus(a);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            record["climb"] = product.TrySetAltitude(a, 1.5f);
            yield return Seconds(2.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            // 1 · Real-time combat starts with the flyer airborne; the enemy's AI acts.
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 5f);
            if (enemy == null) { Check("realtime entry: native opponent", false, record); yield break; }
            attacks.Attacker = enemy;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            RaiseHitPoints(b);
            StartCombat(enemy, a);
            yield return SecondsRealtime(2f);
            // The game pauses itself when real-time combat starts (its auto-pause); the player resumes it.
            record["autoPaused"] = Game.Instance.IsPaused;
            Game.Instance.IsPaused = false;
            yield return Seconds(1f);
            var entry = new JObject { ["inCombat"] = Game.Instance.Player.IsInCombat, ["turnBased"] = TurnBasedReady(), ["height"] = product.OwnedAltitude(a),
                ["brain"] = enemy.IsBrainActive };
            record["entry"] = entry;
            Check("realtime entry: a flyer airborne when real-time combat starts stays airborne at its height", Game.Instance.Player.IsInCombat && !TurnBasedReady()
                && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < .02f, entry);

            // 2 · An order in real time: flown at its height on game time (clicks with an injected pointer and floor point).
            Game.Instance.IsPaused = false;
            var input = new DestinationSample();
            // As the destination cells set input up (Flight's key polling read from the sample too): the pace cell's Ctrl edit
            // needs it.
            StartDestinationInput();
            AimInjector.Destination = input;
            var order = new JObject();
            record["order"] = order;
            // Away from the enemy, which walks in to attack and can stand in the way (the game then ends the move, as it should).
            Vector3 p1 = home - right * 4f;
            var realtimeClip = new ClipRecorder(720, .8f);
            ClipRecorder.CloseHoverTooltips();
            yield return PlaytestRealTimeClick(a, p1, order, input);
            // Pro review R10: where the flyer is when its order ends (the party AI may then take the idle flyer for an attack
            // of its own, as it takes an idle walker), and the closest it came.
            float closest = float.MaxValue, atEnd = -1f;
            int endFrame = -1;
            // Up to 25 real seconds (the clip's capture slows each frame); the loop ends when the order does.
            for (float w = 0f; w < 25f; w += Time.unscaledDeltaTime)
            {
                if (Time.frameCount % 3 == 0) yield return realtimeClip.Capture();
                else yield return null;
                float off = (GroundOf(a) - p1).To2D().magnitude;
                closest = Math.Min(closest, off);
                if (product.AimLegCount == 0 && atEnd < 0f)
                {
                    atEnd = off;
                    endFrame = Time.frameCount;
                    break;
                }
            }
            order["closest"] = closest;
            order["atOrderEnd"] = atEnd;
            order["endFrame"] = endFrame;
            order["lastOrderAtEnd"] = product.AimLastOrder;
            order["heightAtEnd"] = product.OwnedAltitude(a);
            order["eventsAtEnd"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            // The real-time sequence's clip: the order's end and what the fight does with the flyer next.
            yield return realtimeClip.Record(4f, 3);
            order["clipBytes"] = realtimeClip.Save(System.IO.Path.Combine(evidence.Directory, "clips", "realtime.gif"));
            yield return PlaytestSettle(a, 8f);
            order["rest"] = (GroundOf(a) - p1).To2D().magnitude;
            order["height"] = product.OwnedAltitude(a);
            order["message"] = product.PlayerMessage;
            // Pro review R10: what replaced the order, and who asked for it (the product's record of the newer command).
            order["superseded"] = product.AimLastSuperseded;
            order["replacing"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(done)" : "")
                + (c is UnitMoveTo m ? " to " + m.Target.ToString("F2") + (m.CreatedByPlayer ? " player" : " game") : "")
                + (c.AiAction != null ? " ai" : "")).Cast<object>().ToArray());
            // Judged where the order ends: afterwards the party AI may take the idle flyer for an attack of its own, as it may
            // take an idle walker (R10).
            Check("realtime order: a real-time order flies to its point at its height", (int)order["committed"] == 1
                && (float)order["atOrderEnd"] >= 0f && (float)order["atOrderEnd"] < .6f && ((string)order["lastOrderAtEnd"] ?? "").Contains("arrived")
                && Math.Abs(((float?)order["heightAtEnd"] ?? -1f) - 1.5f) < .02f, order);

            // Pro review R10, a control (recorded, not a check): the grounded companion given the same kind of order (4 m,
            // away from the enemy) in the same fight. If it also stops short, the game ends such moves; if not, Flight does.
            var walker = new JObject();
            record["walkerControl"] = walker;
            Select(b);
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            yield return Frames(3);
            Vector3 q1 = b.Position - right * 4f;
            if (Physics.Raycast(q1 + Vector3.up * 3f, Vector3.down, out RaycastHit walkFloor, 6f, NativeProbe.GroundMask)) q1 = walkFloor.point;
            Game.Instance.IsPaused = false;
            Vector3 walkStart = b.Position;
            // The move a player's click gives a walker (Flight's destination controls would read a click as the flyer's).
            b.Commands.Run(new UnitMoveTo(ObstacleAnalyzer.GetNearestNode(q1).clampedPosition, 0.3f) { CreatedByPlayer = true });
            var walkSamples = new JArray();
            for (float w = 0f; w < 6f; w += .25f)
            {
                yield return SecondsRealtime(.25f);
                walkSamples.Add(new JArray(Math.Round((b.Position - q1).To2D().magnitude, 3), b.Commands.HasAiCommand(), b.Commands.Move?.GetType().Name ?? "none",
                    b.Commands.Move?.CreatedByPlayer ?? false));
            }
            walker["samples"] = walkSamples;
            walker["moved"] = (b.Position - walkStart).To2D().magnitude;
            walker["rest"] = (b.Position - q1).To2D().magnitude;
            walker["aiCommand"] = b.Commands.HasAiCommand();
            walker["commands"] = new JArray(b.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(done)" : "")).Cast<object>().ToArray());
            walker["canMove"] = b.Descriptor.State.CanMove;
            walker["hitPoints"] = b.HPLeft;
            walker["paused"] = Game.Instance.IsPaused;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Frames(3);

            // 3 · Pause: one order replaced by another, nothing moves while paused, only the final order runs after resume.
            var pause = new JObject();
            record["pause"] = pause;
            Vector3 here = GroundOf(a);
            Game.Instance.IsPaused = true;
            yield return Frames(4);
            Vector3 pausedAt = a.Position;
            var first = new JObject();
            yield return PlaytestRealTimeClick(a, here + right * 3f, first, input);
            var second = new JObject();
            Vector3 p2 = here - right * 3f;
            yield return PlaytestRealTimeClick(a, p2, second, input);
            yield return SecondsRealtime(1f);
            pause["first"] = first;
            pause["second"] = second;
            pause["movedWhilePaused"] = (a.Position - pausedAt).magnitude;
            Game.Instance.IsPaused = false;
            // Pro review R24: a click during pause is held and committed after resume. Judged on that order: the cell waits for
            // its commit, then for its leg to end, and checks that the first order never ran (the flyer never went toward its
            // point). The game's auto-pause on combat events is resumed, as a player resumes it.
            int committedAtResume = product.AimOrdersCommitted;
            Vector3 resumedAt = GroundOf(a);
            float towardFirst = 0f, pauseEnd = -1f;
            int commitFrame = -1, legFrames = 0;
            for (float w = 0f; w < 25f && pauseEnd < 0f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                towardFirst = Math.Max(towardFirst, Vector3.Dot(GroundOf(a) - resumedAt, right));
                if (commitFrame < 0 && product.AimOrdersCommitted > committedAtResume) commitFrame = Time.frameCount;
                if (commitFrame >= 0 && product.AimLegCount > 0) legFrames++;
                if (commitFrame >= 0 && legFrames > 0 && product.AimLegCount == 0) pauseEnd = (GroundOf(a) - p2).To2D().magnitude;
            }
            pause["committedAfterResume"] = product.AimOrdersCommitted - committedAtResume;
            pause["legFrames"] = legFrames;
            pause["towardFirst"] = towardFirst;
            pause["rest"] = pauseEnd;
            pause["lastOrderAtEnd"] = product.AimLastOrder;
            pause["height"] = product.OwnedAltitude(a);
            Check("realtime pause: a paused order is replaced, nothing moves while paused, and only the final order runs after resume",
                (float)pause["movedWhilePaused"] < .01f && (int)first["committed"] == 0 && (int)second["committed"] == 0
                && (int)pause["committedAfterResume"] == 1 && legFrames > 0 && pauseEnd >= 0f && pauseEnd < .6f && towardFirst < .3f
                && ((string)pause["lastOrderAtEnd"] ?? "").Contains("arrived") && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < .02f, pause);

            // 4 · Two creature rounds: each completed round judged once; the enemy acted.
            Game.Instance.IsPaused = false;
            var rounds = new JObject();
            record["rounds"] = rounds;
            int judged = (int?)product.Optional("PilotRealTimeRounds") ?? 0, sustain = product.PilotCheckCounts[3];
            int roundLines = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Count(l => l.Contains("at round end"));
            int attacksBefore = attacks.Attacks;
            // Two rounds of game time: the game's auto-pause can stop the clock on combat events, so it is resumed throughout.
            for (float w = 0f; w < 45f && ((int?)product.Optional("PilotRealTimeRounds") ?? 0) - judged < 2; w += .1f)
            {
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.1f);
            }
            rounds["judged"] = ((int?)product.Optional("PilotRealTimeRounds") ?? 0) - judged;
            rounds["checks"] = product.PilotCheckCounts[3] - sustain;
            rounds["logged"] = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Count(l => l.Contains("at round end")) - roundLines;
            rounds["enemyAttacks"] = attacks.Attacks - attacksBefore;
            rounds["height"] = product.OwnedAltitude(a);
            rounds["combatLog"] = new JArray(((string[])product.Optional("CombatLogRecent") ?? new string[0]).Cast<object>().ToArray());
            // A round with more than half a move of flight is routine (no roll); every roll leaves one log line.
            Check("realtime rounds: each completed 6 s round is judged once, every roll logged once, the flyer stays aloft and the enemy acts",
                (int)rounds["judged"] >= 2 && (int)rounds["checks"] >= 1 && (int)rounds["checks"] <= (int)rounds["judged"]
                && (int)rounds["logged"] == (int)rounds["checks"] && attacks.Attacks - attacksBefore >= 1 && product.OwnedAltitude(a).HasValue, rounds);

            // 5 · Landing and a takeoff in real-time combat.
            var landing = new JObject();
            record["landing"] = landing;
            var land = Outcome(a, "land");
            yield return Seconds(3f);
            landing["land"] = land?.Accepted;
            landing["grounded"] = LandedState(a);
            var launch = Outcome(a, "ascend");
            // S17: what ended a launch that never reached its height (final6 run 20261224T115320Z: the climb was stopped at
            // 0.483 m and the low launch landed). The party AI's first command and the moment the flyer was last held are
            // recorded with the command log.
            float takeoffAiAt = -1f, takeoffLostAt = -1f, takeoffTop = 0f, takeoffShift = 0f;
            Vector3 launchedAt = a.Position;
            bool couldMove = true;
            for (float w = 0f; w < 2f; w += Time.unscaledDeltaTime)
            {
                // Until the hold ends: how far the flyer moved sideways (a launch moved more than 5 cm is stopped) and whether
                // it could move.
                if (takeoffLostAt < 0f)
                {
                    takeoffShift = Math.Max(takeoffShift, (a.Position - launchedAt).To2D().magnitude);
                    couldMove &= a.Descriptor.State.CanMove;
                }
                if (takeoffAiAt < 0f && (a.Commands.Standard?.AiAction != null || a.Commands.Move?.AiAction != null)) takeoffAiAt = w;
                float? held = product.OwnedAltitude(a);
                if (held.HasValue) takeoffTop = Math.Max(takeoffTop, held.Value);
                else if (takeoffLostAt < 0f && w > .05f) takeoffLostAt = w;
                yield return null;
            }
            landing["aiTookAt"] = takeoffAiAt;
            landing["lostAt"] = takeoffLostAt;
            landing["top"] = takeoffTop;
            landing["shift"] = takeoffShift;
            landing["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
            landing["message"] = product.PlayerMessage;
            landing["couldMove"] = couldMove;
            landing["standard"] = a.Commands.Standard == null ? null : a.Commands.Standard.GetType().Name + (a.Commands.Standard.AiAction != null ? " ai" : "");
            landing["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(8).Reverse().Cast<object>().ToArray());
            landing["takeoff"] = launch?.Accepted;
            landing["takeoffText"] = launch?.Text ?? launch?.Refusal;
            landing["height"] = product.OwnedAltitude(a);
            Check("realtime takeoff: a landing and a takeoff in real-time combat", land != null && land.Accepted && (bool)landing["grounded"]
                && launch != null && launch.Accepted && ReachedStep(a, .5f), landing);

            // Pro review R24 · the pace measured in game time (before the turn-based round trip).
            yield return PlaytestRealTimePace(a, enemy, input, right, record);

            // 6 · Turn-based and back: the flight stays.
            var modes = new JObject();
            record["modes"] = modes;
            turnBased.CurrentValue = true;
            var wait = new JArray();
            modes["toTurnBased"] = wait;
            yield return WaitForTurnBased(30f, wait);
            modes["turnBased"] = TurnBasedReady();
            modes["heightInTurnBased"] = product.OwnedAltitude(a);
            turnBased.CurrentValue = false;
            yield return Seconds(3f);
            modes["realTimeAgain"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            modes["heightBack"] = product.OwnedAltitude(a);
            Check("realtime modes: real time to turn-based and back keeps the flyer airborne at its height", (bool)modes["turnBased"]
                && modes["heightInTurnBased"]?.Type == Newtonsoft.Json.Linq.JTokenType.Float && (bool)modes["realTimeAgain"] && ReachedStep(a, .5f), modes);

            // Pro review R13 · the flyer's own attack and spellcast, a Stop, and (by source) a wing hit or the spell ending.
            yield return PlaytestRealTimeMore(a, enemy, input, right, record);

            // 7 · Combat ends: still flying.
            Game.Instance.IsPaused = false;
            var exit = new JObject();
            record["exit"] = exit;
            // Every enemy in the fight is defeated (test damage), as a won fight ends.
            var foes = Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList();
            exit["foes"] = foes.Count;
            float? exitBefore = product.OwnedAltitude(a);
            exit["heightBefore"] = exitBefore;
            foreach (var foe in foes) foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f)
            {
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.25f);
            }
            exit["inCombat"] = Game.Instance.Player.IsInCombat;
            exit["height"] = product.OwnedAltitude(a);
            // S2-2: on 0.1.5 this passed for a flyer re-raised after it had been dropped; now airborne before the end too, at the same height.
            float? exitAfter = product.OwnedAltitude(a);
            Check("realtime exit: combat ending keeps the flyer airborne at the height it fought at", !Game.Instance.Player.IsInCombat
                && exitBefore.HasValue && exitAfter.HasValue && Math.Abs(exitAfter.Value - exitBefore.Value) < .05f && ReachedStep(a, exitBefore.Value), exit);
            evidence.WriteJson("realtime", record);
        }

        // Pro review R24: the CONTROLS example (2 m ahead and 4 m up, one aimed order) against a level order of the price the
        // product paced it at, in game seconds from the leg's start to its end, and the movement agent's speed override as read
        // while the paced move runs; with the pilot as it is (it changes only out of combat: on here, off in s16-configs-open).
        private IEnumerator PlaytestRealTimePace(UnitEntityData a, UnitEntityData enemy, DestinationSample input, Vector3 right, JObject record, string check = "realtime pace")
        {
            var row = new JObject();
            record["pace"] = row;
            ForcedDice.Always = 20;
            // The measurement without the fight's interference (test setup): the enemy held 8 m away with its brain off (farther,
            // the fight ends and the orders are no longer real-time ones), so it does not take the flyer; restored after.
            float heightBefore = product.OwnedAltitude(a) ?? 1.5f;
            Vector3 enemyAt = enemy.Position;
            bool brain = enemy.IsBrainActive;
            enemy.IsBrainActive = false;
            enemy.Position = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + right * 8f).clampedPosition;
            row["pilot"] = product.PilotEnabled;
            row["inCombatBefore"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            yield return RealTimeHeight(a, 1.5f);
            Vector3 start = GroundOf(a);
            var combined = new JObject();
            row["combined"] = combined;
            yield return RealTimeTimedOrder(a, start - right * 2f, 4f, input, combined);
            row["inCombatDuring"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            string lastPace = (string)product.Optional("LastPace") ?? "";
            row["lastPace"] = lastPace;
            float priced = PacePriced(lastPace), fraction = PaceFraction(lastPace);
            row["priced"] = priced;
            row["speed"] = a.CurrentSpeedMps;
            row["expectedOverride"] = a.CurrentSpeedMps * fraction;
            var level = new JObject();
            row["level"] = level;
            Vector3 from = GroundOf(a);
            // The level order away from the enemy.
            if (priced > .5f) yield return RealTimeTimedOrder(a, from - right * priced, 0f, input, level);
            float sc = (float?)combined["seconds"] ?? -1f, sl = (float?)level["seconds"] ?? -1f;
            row["ratio"] = sl > 0f ? sc / sl : -1f;
            row["inCombatAfter"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            row["paced"] = (int?)product.Optional("RealTimePaced");
            // The paced speed is the lower of the pace and an override the agent already carried (named in the product's pace).
            float expected = a.CurrentSpeedMps * fraction;
            int prior = lastPace.IndexOf("an override of ", StringComparison.Ordinal);
            if (prior >= 0 && float.TryParse(lastPace.Substring(prior + 15).Split(' ')[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float before))
                expected = Math.Min(expected, before);
            row["expectedOverride"] = expected;
            bool held = Math.Abs(((float?)combined["overrideWhileMoving"] ?? -1f) - expected) < .05f;
            row["overrideHeld"] = held;
            bool measured = priced > 2.5f && sc > 0f && sl > 0f && Math.Abs(sc / sl - 1f) < .2f && held && (int?)combined["committed"] == 1;
            yield return RealTimeHeight(a, heightBefore);
            enemy.Position = enemyAt;
            enemy.IsBrainActive = brain;
            Check(check + ": the CONTROLS example (2 m ahead, 4 m up) takes as long in game time as a level order of its price, its paced speed held while it moves, the pilot "
                + (product.PilotEnabled ? "on" : "off"), measured, row);
        }

        // "2.00 m priced 8.00 m: 0.250 of the speed" (the product's LastPace).
        private static float PacePriced(string pace)
        {
            int i = pace.IndexOf("priced ", StringComparison.Ordinal);
            if (i < 0) return -1f;
            string rest = pace.Substring(i + 7);
            int j = rest.IndexOf(' ');
            return j > 0 && float.TryParse(rest.Substring(0, j), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : -1f;
        }

        private static float PaceFraction(string pace)
        {
            int i = pace.IndexOf(": ", StringComparison.Ordinal), j = pace.IndexOf(" of the speed", StringComparison.Ordinal);
            return i >= 0 && j > i && float.TryParse(pace.Substring(i + 2, j - i - 2), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : -1f;
        }

        // A height order in real time, waited for (the game's auto-pause resumed).
        private IEnumerator RealTimeHeight(UnitEntityData a, float height)
        {
            if (Math.Abs((product.OwnedAltitude(a) ?? -1f) - height) < .03f) yield break;
            product.TrySetAltitude(a, height);
            for (float w = 0f; w < 15f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - height) > .02f; w += .1f)
            {
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.1f);
            }
            yield return SecondsRealtime(.5f);
        }

        // One order in real time by the destination controls (raised `rise` metres by Ctrl and the pointer when above zero),
        // timed in game seconds from the leg's first frame to its end; the agent's speed override read while it moves.
        private IEnumerator RealTimeTimedOrder(UnitEntityData a, Vector3 point, float rise, DestinationSample input, JObject row)
        {
            Vector3 floor = point;
            if (Physics.Raycast(point + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 16f, NativeProbe.GroundMask)) floor = hit.point;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(floor);
            input.Ui = false;
            input.Ground = floor;
            input.X = screen.x;
            input.Y = screen.y;
            a.Commands.InterruptAll();
            yield return Frames(4);
            if (rise > 0f)
            {
                // R48: the mouse gates as Ctrl goes down and three frames later (the frozen passes' failures had no aim under Ctrl).
                row["gatesBeforeCtrl"] = (string)product.Optional("MouseGates");
                input.Ctrl = true;
                yield return Frames(3);
                row["gatesUnderCtrl"] = (string)product.Optional("MouseGates");
                row["lastRecoveryUnderCtrl"] = (string)product.Optional("LastRecovery");
                row["aiCommandsKeptPreview"] = (int?)product.Optional("AiCommandsKeptPreview");
                float pixels = (5f + 60f * rise) * Screen.height / 1080f;
                // s17-h7: in 4 of 7 runs the Ctrl pin was gone by the release (no target change) and the click started a new aim
                // 7 m away. The aim each frame under Ctrl and just after: its target, plan, point and the flyer's distance to it.
                var underCtrl = new JArray();
                row["underCtrl"] = underCtrl;
                string lastAim = null;
                void TraceAim()
                {
                    object state = product.Assembly.GetType("KingmakerFlight.Native.FlightAim")
                        .GetField("aim", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
                    object Read(string name) => state?.GetType().GetField(name)?.GetValue(state);
                    object plan = Read("Destination");
                    object Flag(string name) => plan?.GetType().GetProperty(name)?.GetValue(plan, null);
                    Vector3? aimPoint = state == null ? (Vector3?)null : (Vector3)Read("DestinationPoint");
                    string now = state == null ? "no aim" : "target " + product.AimTarget?.ToString("0.00") + " pinned " + Flag("Pinned") + " explicit " + Flag("Explicit")
                        + " point " + (aimPoint.HasValue ? Math.Round((aimPoint.Value - a.Position).To2D().magnitude, 2).ToString() : "-") + " m | " + (string)product.Optional("MouseGates");
                    if (now == lastAim || underCtrl.Count >= 30) return;
                    lastAim = now;
                    underCtrl.Add(new JObject { ["frame"] = Time.frameCount, ["ctrl"] = input.Ctrl, ["y"] = Math.Round(input.Y, 1), ["aim"] = now });
                }
                for (float moved = 0f; moved < pixels; moved += 8f)
                {
                    input.Y += Math.Min(8f, pixels - moved);
                    yield return null;
                    TraceAim();
                }
                for (int f = 0; f < 4; f++) { yield return null; TraceAim(); }
                row["aimTarget"] = product.AimTarget;
                input.Ctrl = false;
                for (int f = 0; f < 3; f++) { yield return null; TraceAim(); }
            }
            int committed = product.AimOrdersCommitted;
            Game.Instance.IsPaused = false;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, floor, 0, false, false);
            double started = -1, ended = -1;
            float? overrideSeen = null;
            for (float w = 0f; w < 30f && ended < 0; w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                double now = Game.Instance.TimeController.GameTime.TotalSeconds;
                if (started < 0 && product.AimOrdersCommitted > committed && product.AimLegCount > 0) started = now;
                if (started >= 0 && !overrideSeen.HasValue && a.View?.AgentASP?.IsReallyMoving == true && now - started > .3)
                    overrideSeen = a.View.AgentASP.MaxSpeedOverride ?? -1f;
                if (started >= 0 && product.AimLegCount == 0) ended = now;
            }
            row["committed"] = product.AimOrdersCommitted - committed;
            row["seconds"] = started >= 0 && ended >= 0 ? (float)(ended - started) : -1f;
            row["overrideWhileMoving"] = overrideSeen;
            row["rest"] = (GroundOf(a) - floor).To2D().magnitude;
            row["height"] = product.OwnedAltitude(a);
            row["lastOrder"] = product.AimLastOrder;
            row["message"] = product.PlayerMessage;
            row["trace"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray());
        }

        private IEnumerator PlaytestRealTimeClick(UnitEntityData a, Vector3 point, JObject row, DestinationSample input)
        {
            Vector3 floor = point;
            if (Physics.Raycast(point + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 6f, NativeProbe.GroundMask)) floor = hit.point;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(floor);
            input.X = screen.x;
            input.Y = screen.y;
            input.Ground = floor;
            yield return Frames(3);
            int committed = product.AimOrdersCommitted;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, floor, 0, false, false);
            float end = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < end && product.AimOrdersCommitted == committed && !Game.Instance.IsPaused) yield return null;
            if (Game.Instance.IsPaused) yield return SecondsRealtime(.5f);
            row["committed"] = product.AimOrdersCommitted - committed;
            row["message"] = product.PlayerMessage;
            row["lastOrder"] = product.AimLastOrder;
            row["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            row["pointerMode"] = Game.Instance.ClickEventsController?.Mode.ToString();
            row["gameMode"] = Game.Instance.CurrentMode.ToString();
            row["aiCommand"] = a.Commands.HasAiCommand();
            row["commands"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(done)" : "")).Cast<object>().ToArray());
            row["trace"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(12).Reverse().Cast<object>().ToArray());
            row["moveCommand"] = a.Commands.Move?.GetType().Name;
        }

        private IEnumerator PlaytestRealTimeMore(UnitEntityData a, UnitEntityData enemy, DestinationSample input, Vector3 right, JObject record)
        {
            Game.Instance.IsPaused = false;
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend"); yield return Seconds(1.5f); }
            // The flyer's own melee attack (the game's unit click) and its own spell (a cast command), airborne throughout.
            var own = new JObject();
            record["own"] = own;
            var swings = new AttackCounter { Attacker = a };
            EventBus.Subscribe(swings);
            var casts = new CastCounter { Caster = a };
            EventBus.Subscribe(casts);
            Select(a);
            own["clicked"] = Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            for (float w = 0f; w < 10f && swings.Attacks == 0; w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
            own["attacks"] = swings.Attacks;
            own["heightAfterAttack"] = product.OwnedAltitude(a);
            var acid = ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null)
            {
                a.Commands.InterruptAll();
                a.Commands.Run(Kingmaker.UnitLogic.Commands.UnitUseAbility.CreateCastCommand(fact.Data, new Kingmaker.Utility.TargetWrapper(enemy)));
                for (float w = 0f; w < 10f && casts.Casts == 0; w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
            }
            own["casts"] = casts.Casts;
            own["height"] = product.OwnedAltitude(a);
            EventBus.Unsubscribe(swings);
            EventBus.Unsubscribe(casts);
            Check("realtime own: the flyer's own attack and its own spell in real-time combat, airborne throughout", (bool)own["clicked"] && swings.Attacks >= 1
                && casts.Casts >= 1 && product.OwnedAltitude(a).HasValue && ((float?)own["heightAfterAttack"]).HasValue, own);

            // A Stop during a real-time order: the order ends there and nothing more of it runs.
            var stop = new JObject();
            record["stop"] = stop;
            a.Commands.InterruptAll();
            yield return Seconds(.5f);
            Vector3 far = GroundOf(a) - right * 6f;
            yield return PlaytestRealTimeClick(a, far, stop, input);
            yield return Seconds(.4f);
            Game.Instance.UI.SelectionManager.Stop();
            yield return Seconds(.3f);
            Vector3 stoppedAt = a.Position;
            // S17: the party AI may take the idle flyer for an attack right after the Stop, as it may a walker (run
            // 20261224T091536Z: AiBrainController ran UnitAttack the frame after the Stop and its approach moved 0.61 m). The
            // order's own end is judged until the AI's first command; the AI's movement is recorded apart.
            Vector3 untilAi = a.Position;
            float aiAt = -1f;
            for (float w = 0f; w < 2f; w += Time.deltaTime)
            {
                if (aiAt < 0f && (a.Commands.Standard?.AiAction != null || a.Commands.Move?.AiAction != null)) aiAt = w;
                if (aiAt < 0f) untilAi = a.Position;
                yield return null;
            }
            stop["afterAll"] = (a.Position - stoppedAt).To2D().magnitude;
            stop["aiTookAt"] = aiAt;
            stop["after"] = (untilAi - stoppedAt).To2D().magnitude;
            // S17: who ran the move seen after the Stop (final S16 matrix: a UnitMoveTo, not an AI command, 0.6-1.3 m).
            var moveNow = a.Commands.Move;
            stop["moveAfter"] = moveNow == null ? null : moveNow.GetType().Name + (moveNow.CreatedByPlayer ? " player" : "") + (moveNow.AiAction != null ? " ai" : "");
            stop["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(8).Reverse().Cast<object>().ToArray());
            stop["legs"] = product.AimLegCount;
            stop["lastOrder"] = product.AimLastOrder;
            stop["height"] = product.OwnedAltitude(a);
            // The order's own end (the party AI may then take the idle flyer for an attack, as it may take a walker).
            Check("realtime stop: Stop during a real-time order ends it where it is and nothing more of it runs", (int)stop["committed"] == 1
                && product.AimLegCount == 0 && ((string)stop["lastOrder"] ?? "").Contains("stopped") && (float)stop["after"] < .1f && product.OwnedAltitude(a).HasValue, stop);

            if (!playtestSpell)
            {
                // A hit to the wings in real time: one DC 10 check, logged once (the die fixed at 20: it stays aloft).
                var hit = new JObject();
                record["winghit"] = hit;
                int[] before = (int[])product.Optional("WingHitCounts") ?? new int[4];
                int logged = (int?)product.Optional("CombatLogWritten") ?? 0;
                Rulebook.Trigger(new RuleDealDamage(enemy, a, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning))));
                yield return Seconds(1.5f);
                int[] after = (int[])product.Optional("WingHitCounts") ?? new int[4];
                hit["checks"] = after[0] - before[0];
                hit["logged"] = ((int?)product.Optional("CombatLogWritten") ?? 0) - logged;
                hit["hitLines"] = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Count(l => l.Contains("hit while flying"));
                hit["height"] = product.OwnedAltitude(a);
                Check("realtime winghit: a hit to the wings in real-time combat makes one DC 10 check, logged, and the flyer stays aloft on a success",
                    (int)hit["checks"] == 1 && (int)hit["logged"] >= 1 && (int)hit["hitLines"] >= 1 && product.OwnedAltitude(a).HasValue, hit);
                yield break;
            }

            // The spell running out in real time: the magical descent lands the flyer safely; then a dispel does the same.
            foreach (string how in new[] { "expiry", "dispel" })
            {
                var row = new JObject();
                record[how] = row;
                var buff = a.Buffs.Enumerable.FirstOrDefault(x => x.Blueprint != null && (x.Blueprint.name == flySpellBuff || x.Blueprint.AssetGuid == flySpellBuff));
                row["buff"] = buff?.Blueprint?.name;
                row["aloftBefore"] = product.OwnedAltitude(a).HasValue;
                int hp = a.HPLeft;
                if (buff != null)
                {
                    if (how == "expiry") buff.EndTime = Game.Instance.TimeController.GameTime + TimeSpan.FromSeconds(1);
                    else buff.Remove();
                }
                for (float w = 0f; w < 20f && !LandedState(a); w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
                row["landed"] = LandedState(a);
                row["damage"] = hp - a.HPLeft;
                row["message"] = product.PlayerMessage;
                Check("realtime " + how + ": the Fly spell " + (how == "expiry" ? "running out" : "dispelled") + " in real-time combat lands the flyer safely",
                    buff != null && (bool)row["aloftBefore"] && LandedState(a) && hp - a.HPLeft <= 0, row);
                if (playtestWizard != null)
                {
                    yield return CastFlyAgain(playtestWizard, a, row, "recast");
                    Outcome(a, "ascend");
                    yield return Seconds(2f);
                    row["airborneAgain"] = product.OwnedAltitude(a).HasValue;
                }
            }
        }

        private static IEnumerator SecondsRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
