using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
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
            record["frames"] = clip.FrameCount;
            record["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "turn.gif"));
            Check("direct turn take: two charged climbs and a paid touchdown", charges.Count == 3 && (long)record["bytes"] > 0
                && clip.Failure == null && LandedState(a), record);
            evidence.WriteJson("direct-turn", record);
        }
    }
}
