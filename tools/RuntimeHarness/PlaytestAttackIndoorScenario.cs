using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R2, owner item 4), `s16-attack-indoor` (Wings) and `s16-attack-indoor-spell` (the
    /// Fly spell): Acid Splash as the flyer's default attack in the capital tavern, in turn-based combat with the pilot and
    /// destination controls on, the enemy clicked through the game's own unit handler while out of range. Three cells, each
    /// its own fight: indoors at 0.5 m in the common room; indoors at the indoor limit; and from the common room to an enemy
    /// in the back room, through the low doorway. Each must reach legal range and cast once, or stop with one specific
    /// reason, with no movement spent beyond the move made and a descent or landing it reports.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestAttackIndoor(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's unit click handler on an enemy, auto-use Acid Splash", ["pilot"] = true, ["destinations"] = true };
            stages.Add(new JObject { ["label"] = "attack-indoor", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("attack indoor", () =>
            {
                EventBus.Unsubscribe(counter);
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                try { a.AutoUseAbility = null; } catch (Exception) { }
            }));
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("attack indoor setup: tavern loaded", false, record); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 door = Floor("TV5"), common = Floor("TV1"), back = Floor("TV2");
            yield return WorldStart(a, door, "attack-indoor", !playtestSpell);
            bool sourced = !playtestSpell;
            if (playtestSpell) yield return PlaytestSource(a, record, r => sourced = r);
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            record["autoUse"] = a.AutoUseAbility?.Blueprint?.name;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            record["pilotSwitch"] = product.SetPilot(true);
            product.SetDestinationControls(true);
            Unarmour(a, record);
            RaiseHitPoints(a);
            // The pilot's own checks (end-of-turn slow flight) succeed, so a cell is decided by its approach alone.
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            bool setup = sourced && fact != null && a.AutoUseAbility != null;
            Check("attack indoor setup: a " + PlaytestSourceName + " in the tavern with Acid Splash as its default attack, pilot and destinations on", setup, record);
            if (!setup) yield break;

            // The doorway cell starts 2.5 m into the common room, so the back-room enemy is out of range through the doorway.
            Vector3 inward = common - door;
            inward.y = 0f;
            Vector3 deeper = door + inward.normalized * 2.5f;
            if (Beneath(deeper, door.y, out RaycastHit deeperHit)) deeper = deeperHit.point;
            // The doorway first: a third fight in a row in the tavern has not reached turn-based combat (run 20261223T192938Z).
            var cells = new[]
            {
                new { Name = "doorway", From = deeper, Height = .5f, Enemy = back, Text = "through the low doorway, an out-of-range enemy click reaches legal range and casts once, or stops with one reason" },
                new { Name = "low", From = door, Height = .5f, Enemy = common, Text = "indoors at 0.5 m, an out-of-range enemy click approaches to legal range and casts once" },
                new { Name = "cap", From = door, Height = 3f, Enemy = common, Text = "indoors at the indoor limit, an out-of-range enemy click approaches to legal range and casts once" },
                // Pro review R21: from the indoor limit the approach through the doorway is held for a descent; a 10 s pause
                // inside the hold must not end it.
                new { Name = "doorway high", From = deeper, Height = 3f, Enemy = back, Text = "from the indoor limit through the low doorway, the approach held for a descent survives a 10 s pause inside the hold and casts once, or stops with one reason" },
            };
            foreach (var cell in cells.Where(c => attackIndoorCap ? c.Name == "cap" || c.Name == "doorway high" : c.Name != "cap" && c.Name != "doorway high"))
            {
                var row = new JObject { ["case"] = cell.Name };
                record[cell.Name.Replace(' ', '-')] = row;
                pauseNativeHold = cell.Name.StartsWith("doorway", StringComparison.Ordinal);
                yield return PlaytestIndoorAttackCell(a, b, cell.From, cell.Height, cell.Enemy, counter, row);
                pauseNativeHold = false;
                bool cast = (int?)row["casts"] == 1 && (float?)row["finalDistance"] <= (float?)row["approachRadius"] + .25f;
                string message = (string)row["message"] ?? "";
                // Nothing spent silently: Flight's own debits during the click (the game's move and actions are the game's)
                // are only a descent or landing it reported.
                float flightSpent = (float?)row["flightSpent"] ?? 0f;
                bool reported = flightSpent <= .01f || ((JArray)row["passageLog"])?.Count > 0;
                // Pro review R25: a stop counts only with a reason written during the cell (not a message left from before the
                // click) and a legal next action that then succeeds (the enemy brought into range and clicked: one cast).
                bool stoppedWithReason = (int?)row["casts"] == 0 && message.Length > 0 && message != (string)row["messageBefore"]
                    && !message.Contains("Check the movement cost") && (int?)row["nextCasts"] == 1;
                row["outcome"] = cast ? "cast" : stoppedWithReason ? "stopped with a reason, the next action succeeded" : "neither";
                // S2-1: the cells "at the indoor limit" are judged only from there (the climb key said so).
                bool atLimit = cell.Height <= .5f || (((JArray)row["climb"])?.Last?.ToString() ?? "").Contains("indoor limit");
                row["atLimit"] = atLimit;
                bool ok = (bool?)row["ready"] == true && atLimit && reported && (cell.Name == "doorway" ? cast || stoppedWithReason
                    : cell.Name == "doorway high" ? (cast || stoppedWithReason) && (bool?)row["pausedHold"] == true : cast);
                // Rule 5: the high doorway cell is about a held approach. One that reached its enemy with no hold (in reach from
                // the limit) is not shown; one that neither cast nor stopped with a reason fails all the same.
                // R2-F6: judged only from a player's click through the game's own pointer (a unit handler click is a control).
                bool player = (string)row["click"] == "player";
                if (cell.Name == "doorway high")
                    CheckWhen(player && ((bool?)row["pausedHold"] == true || !(cast || stoppedWithReason)),
                        "the enemy clicked through the game's own pointer, and the approach held for a descent or landing (none was needed: the enemy was in reach from the limit)",
                        "attack indoor " + cell.Name + ": " + cell.Text, () => ok, row);
                else CheckWhen(player || (bool?)row["ready"] != true, "the enemy clicked through the game's own pointer",
                    "attack indoor " + cell.Name + ": " + cell.Text, () => ok, row);
            }
            evidence.WriteJson("attack-indoor", record);
        }

        // One cell: out of combat the flyer is placed and raised, a fight starts beside it, and on the flyer's turn the enemy
        // stands at `enemyAt` (test setup) and is clicked.
        private IEnumerator PlaytestIndoorAttackCell(UnitEntityData a, UnitEntityData b, Vector3 from, float height, Vector3 enemyAt, CastCounter counter, JObject row)
        {
            LandIfHeld(a);
            a.Commands.InterruptAll();
            yield return Seconds(.5f);
            a.Position = from;
            Focus(a);
            yield return Frames(6);
            row["takeoff"] = Outcome(a, "ascend")?.Text;
            yield return Seconds(1.5f);
            if (height > .5f)
            {
                // Up to the indoor limit with the climb key, which stops there and says so.
                var climbs = new JArray();
                row["climb"] = climbs;
                for (int press = 0; press < 8; press++)
                {
                    var step = Outcome(a, "ascend");
                    climbs.Add(step?.Refusal ?? step?.Text);
                    yield return Seconds(1.2f);
                    if (step == null || !step.Accepted) break;
                }
            }
            row["heightBefore"] = product.OwnedAltitude(a);
            Vector3 toward = enemyAt - from;
            toward.y = 0f;
            toward.Normalize();
            if (Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Pause) Game.Instance.StopMode(Kingmaker.GameModes.GameModeType.Pause);
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, from + toward * 2f);
            if (enemy == null) { row["ready"] = false; yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            EnableTurnBased();
            StartCombat(enemy, a);
            var wait = new JArray();
            row["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            Select(a);
            yield return Seconds(.5f);
            enemy.Position = enemyAt;
            yield return Seconds(.5f);
            float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
            row["approachRadius"] = range;
            row["startDistance"] = a.DistanceTo(enemy);
            row["height"] = product.OwnedAltitude(a);
            bool ready = TurnBasedReady() && turn?.Unit == a && product.OwnedAltitude(a).HasValue && a.DistanceTo(enemy) > range + .5f
                && a.GetAvailableAutoUseAbility() != null;
            row["ready"] = ready;
            row["readyParts"] = new JObject { ["turnBased"] = TurnBasedReady(), ["actor"] = turn?.Unit?.CharacterName, ["airborne"] = product.OwnedAltitude(a).HasValue,
                ["autoAvailable"] = a.GetAvailableAutoUseAbility()?.Blueprint?.name };
            if (ready)
            {
                int logBefore = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Length;
                float flightBefore = (float?)product.Optional("FlightSpentSeconds") ?? 0f;
                row["messageBefore"] = product.PlayerMessage;
                yield return PlaytestEnemyClick(a, enemy, turn, counter, row, playerPointer: true);
                if ((int?)row["casts"] == 0 && ReferenceEquals(turn, CurrentTurn) && a.HasStandardAction())
                {
                    // The legal next action after a stop: the enemy within range (test setup), clicked.
                    var next = new JObject();
                    row["next"] = next;
                    Vector3 closer = enemy.Position - a.Position;
                    closer.y = 0f;
                    enemy.Position = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(a.Position + closer.normalized * Math.Max(1f, range - 1f)).clampedPosition;
                    yield return Seconds(.5f);
                    yield return PlaytestEnemyClick(a, enemy, turn, counter, next, playerPointer: true);
                    row["nextCasts"] = (int?)next["casts"];
                }
                row["flightSpent"] = ((float?)product.Optional("FlightSpentSeconds") ?? 0f) - flightBefore;
                string[] log = (string[])product.Optional("CombatLogRecent") ?? new string[0];
                row["passageLog"] = new JArray(log.Skip(Math.Min(logBefore, log.Length)).Where(l => l.Contains("low passage")).Cast<object>().ToArray());
                row["nativePassage"] = (string)product.Optional("LastNativePassage");
                row["heightAfter"] = product.OwnedAltitude(a);
            }
            // The fight ends (test damage) before the next cell.
            foreach (var foe in Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList())
                foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f) yield return SecondsRealtime(.25f);
            row["combatEnded"] = !Game.Instance.Player.IsInCombat;
            yield return Seconds(1f);
        }
    }
}
