using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R1), `s16-configs-open`: the mission's repeats beyond the owner's configuration, in
    /// turn-based combat on the flyer's own turn, each an ordinary level click carried out by that one click:
    /// <list type="bullet">
    /// <item>a Fly-spell flyer with the pilot off (destination controls and spell flight on);</item>
    /// <item>a Fly-spell flyer on the original controls (destination controls off, the pilot on);</item>
    /// <item>the same flyer with Wings granted too: the source its flight is bound to decides, so a hit rolls nothing while
    /// it flies on the spell;</item>
    /// <item>a Wings flyer on defaults (all three options off).</item>
    /// </list>
    /// Clicks are the game's resolved ground handler with an injected pointer and floor point (no physical mouse).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestConfigs(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected pointer and floor point, resolved game ground click" };
            stages.Add(new JObject { ["label"] = "configs", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("configs", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
            }));
            playtestSpell = true;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r);
            if (!sourced) { Check("configs setup: the flight source", false, record); yield break; }
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            // Pro review R28: the pilot changes only out of combat with everyone landed (PilotSwitchRefusal), so the cells run in
            // two fights: the pilot on (the original controls, both sources), then, landed and out of combat, the pilot off (the
            // pilot-off click, a Wings flyer on defaults).
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            record["pilotOn"] = product.SetPilot(true) ?? "on";
            record["pilotOnState"] = product.PilotEnabled;
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            var input = new DestinationSample();
            StartDestinationInput();
            product.SetDestinationControls(false);
            AimInjector.Destination = input;

            TurnController turn = null;
            UnitEntityData enemy = null;
            yield return ConfigsFight(a, home + right * 8f, record, "combat", e => enemy = e, t => turn = t);
            bool ready = enemy != null && TurnBasedReady() && turn?.Unit == a && product.OwnedAltitude(a).HasValue && product.FlyingOnSpell(a) && product.PilotEnabled;
            Check("configs setup: a Fly-spell flyer on its own turn in turn-based combat, the pilot on", ready, record);
            if (!ready) yield break;

            // 1 · The original controls (destination controls off), the pilot on.
            product.SetDestinationControls(false);
            var original = new JObject();
            record["original"] = original;
            original["pilot"] = product.PilotEnabled;
            original["destinations"] = product.DestinationControls;
            yield return PlaytestConfigClick(a, input, GroundOf(a) + forward * 2.5f, original);
            Check("configs original: on the spell with the original controls and the pilot on, a level click moves on that one click", PlaytestConfigFlew(original), original);

            // 2 · Wings granted too, while the flight stays bound to the spell: a hit rolls nothing.
            var both = new JObject();
            record["both"] = both;
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Frames(6);
            both["onSpell"] = product.FlyingOnSpell(a);
            both["bound"] = product.BoundSourceBuff(a)?.ToString();
            int[] before = (int[])product.Optional("WingHitCounts") ?? new int[4];
            Rulebook.Trigger(new RuleDealDamage(enemy, a, new DamageBundle(new PhysicalDamage(new DiceFormula(1, DiceType.D4), PhysicalDamageForm.Bludgeoning))));
            yield return Seconds(1.5f);
            int[] after = (int[])product.Optional("WingHitCounts") ?? new int[4];
            both["checks"] = after[0] - before[0];
            Check("configs both: with Wings and the Fly spell both present, the bound source decides: a hit on the spell-bound flyer rolls nothing",
                (bool)both["onSpell"] && !((string)both["bound"] ?? "").Contains("Wings") && (int)both["checks"] == 0 && product.OwnedAltitude(a).HasValue, both);

            // The first fight ends; everyone lands; the pilot is switched off out of combat.
            foreach (var foe in Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList())
                foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f) yield return SecondsRealtime(.25f);
            LandIfHeld(a, b);
            for (float w = 0f; w < 6f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
            yield return Seconds(1f);
            record["pilotOff"] = product.SetPilot(false) ?? "off";
            record["pilotOffState"] = product.PilotEnabled;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            // The Wings granted for cell 2 are put away first: the retake must bind to the spell (final5 run 20261224T062906Z
            // took off on the Wings, so its pilot-off cell never ran on the spell).
            if (wings != null && wings.IsOn) wings.IsOn = false;
            yield return Frames(6);
            Outcome(a, "ascend", record, "retake");
            yield return Seconds(1.5f);
            yield return ConfigsFight(a, GroundOf(a) + right * 8f, record, "combat2", e => enemy = e, t => turn = t);

            // 3 · The pilot off, destination controls on.
            product.SetDestinationControls(true);
            var pilotOff = new JObject();
            record["pilotOffCell"] = pilotOff;
            pilotOff["pilot"] = product.PilotEnabled;
            pilotOff["onSpell"] = product.FlyingOnSpell(a);
            if (turn?.Unit == a && product.OwnedAltitude(a).HasValue) yield return PlaytestConfigClick(a, input, GroundOf(a) + forward * 2.5f, pilotOff);
            Check("configs pilot off: on the spell with the pilot off, a level click flies on that one click",
                turn?.Unit == a && !product.PilotEnabled && (bool)pilotOff["onSpell"] && PlaytestConfigFlew(pilotOff), pilotOff);

            // 4 · A Wings flyer on defaults (the ally, granted Wings; every option off). Recorded, not counted (below).
            product.SetDestinationControls(false);
            var defaults = new JObject();
            record["defaults"] = defaults;
            yield return EndTurn(turn);
            var wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            TurnController next = null;
            for (int round = 0; round < 6 && next?.Unit != b; round++)
                yield return FlyerTurn(b, next, found => next = found);
            Select(b);
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            yield return Seconds(.5f);
            defaults["turn"] = next?.Unit == b;
            defaults["takeoff"] = Outcome(b, "ascend")?.Text;
            yield return Seconds(1.5f);
            defaults["optionsOff"] = !product.PilotEnabled && !product.DestinationControls;
            if (next?.Unit == b && product.OwnedAltitude(b).HasValue)
                yield return PlaytestConfigClick(b, input, GroundOf(b) + forward * 2.5f, defaults);
            // Pro review R28: recorded, not counted. On defaults a turn-based click is the game's own move, which follows its path
            // display for the real mouse (ClickGroundHandler takes the displayed path's end); the harness drives Flight's pointer
            // only. The owner checks it by hand.
            defaults["counted"] = false;
            defaults["flewToThePoint"] = (bool)defaults["turn"] && (bool)defaults["optionsOff"] && PlaytestConfigFlew(defaults);

            // 5 · Pro review R24: the real-time pace with the pilot off (it changes only out of combat), in a real-time fight of
            // its own (after a switch from turn-based in the same fight, a Ctrl edit drew nothing: recorded as a finding).
            foreach (var foe in Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList())
                foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f) yield return SecondsRealtime(.25f);
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            product.SetDestinationControls(true);
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend"); yield return Seconds(1.5f); }
            UnitEntityData third = SpawnEnemy(MeleeEnemyName, GroundOf(a) + right * 8f);
            var paceRecord = new JObject();
            record["realTime"] = paceRecord;
            if (third != null)
            {
                third.IsBrainActive = false;
                RaiseHitPoints(third);
                StartCombat(third, a);
                yield return SecondsRealtime(2f);
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(1f);
            }
            paceRecord["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            if (third != null && (bool)paceRecord["realTime"] && product.OwnedAltitude(a).HasValue) yield return PlaytestRealTimePace(a, third, input, right, paceRecord, "configs pace");
            else Check("configs pace: the CONTROLS example in real time with the pilot off", false, paceRecord);
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
            AimInjector.Destination = null;
            evidence.WriteJson("configs", record);
        }

        // A fight beside the flyer (an enemy `at`, its brain off), waited to the flyer's own turn.
        private IEnumerator ConfigsFight(UnitEntityData a, Vector3 at, JObject record, string key, Action<UnitEntityData> spawned, Action<TurnController> found)
        {
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, at);
            spawned(enemy);
            if (enemy == null) yield break;
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            EnableTurnBased();
            StartCombat(enemy, a);
            var wait = new JArray();
            record[key] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, t => turn = t);
            Select(a);
            yield return Seconds(.5f);
            found(turn);
        }

        private IEnumerator PlaytestConfigClick(UnitEntityData a, DestinationSample input, Vector3 point, JObject row)
        {
            point.y = FloorAt(point, GroundOf(a).y);
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(point);
            input.Ui = false;
            input.Ground = point;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Seconds(.8f);
            float h = product.OwnedAltitude(a) ?? -1f;
            Vector3 start = a.Position;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, point, 0, false, false);
            int committed = product.AimOrdersCommitted;
            yield return Frames(2);
            row["messageAfterClick"] = product.PlayerMessage;
            row["groundClick"] = (string)product.Optional("LastGroundClick");
            var seen = new JArray();
            row["messages"] = seen;
            yield return PlaytestSettle(a, 8f, seen);
            // Pro review R28: what Flight made of the click (the original controls with the pilot on were 4.6 m off).
            row["committed"] = product.AimOrdersCommitted - committed;
            row["lastOrder"] = product.AimLastOrder;
            float[] route = (float[])product.Optional("AimLastCommittedRoute");
            row["routeEnd"] = route != null && route.Length >= 3 ? new JArray(route[route.Length - 3], route[route.Length - 2], route[route.Length - 1]) : null;
            row["trace"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(16).Reverse().Cast<object>().ToArray());
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["rest"] = (a.Position - point).To2D().magnitude;
            row["heightBefore"] = h;
            row["height"] = product.OwnedAltitude(a);
            row["message"] = product.PlayerMessage;
            input.Ui = true;
        }

        private static bool PlaytestConfigFlew(JObject row) =>
            (float?)row["moved"] > 1.5f && (float?)row["rest"] < .6f && row["height"]?.Type == JTokenType.Float
            && Math.Abs((float)row["height"] - (float)row["heightBefore"]) < .02f
            && !(((JArray)row["messages"]) ?? new JArray()).Any(m => ((string)m).Contains("click again")) && !((string)row["messageAfterClick"] ?? "").Contains("click again");
    }
}
