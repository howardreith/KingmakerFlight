using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 21 (C3), `s21-interrupt-open`: an interrupt against an empty predicate is not a Stop. A Wings flyer in exploration
    /// climbs from 0.5 m to 1.5 m on the height key (Flight's own height order, no native walk), and during each climb one event:
    /// <list type="bullet">
    /// <item>the inactive brain's predicated interrupt (`cmd => cmd.AiAction != null`), called as the game calls it, with no AI
    /// command on the unit (scripted reproduction), and the same arising naturally with the flyer's brain switched off;</item>
    /// <item>the game's own Stop (`SelectionManager.Stop`, itself a predicated interrupt of unstarted commands);</item>
    /// <item>a replacing ground order through the game's ground handler; a scripted (not the player's) move; the plain interrupt.</item>
    /// </list>
    /// Each records the height before and after, Flight's last vertical end and the flyer's commands.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator InterruptCells(UnitEntityData a, UnitEntityData b)
        {
            // Codex R1-F3: the climb is Flight's height command through its API, as the key handler issues it (CommandOutcome),
            // not a key press; the events are the game's own calls made by the lab, except the brain switched off.
            var record = new JObject { ["input"] = "Flight's height command through its API as the key handler issues it; each event as the game's own call, made by the lab" };
            stages.Add(new JObject { ["label"] = "interrupt21", ["record"] = record });
            // Codex R1-F4: the flyer's brain restored to the value it had before the scenario, and only if the scenario changed it.
            priorBrain = a.IsBrainActive;
            record["priorBrain"] = priorBrain;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("interrupt cells", () =>
            {
                if (a.IsBrainActive != priorBrain) a.IsBrainActive = priorBrain;
                record["brainRestored"] = a.IsBrainActive == priorBrain;
                LandIfHeld(a, b);
            }));
            if (!openSpot.HasValue) { Check("interrupt setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "s21-interrupt");
            Unarmour(a, record);
            Select(a);
            record["pilotSwitch"] = product.SetPilot(false);
            var events = new[] { "emptyPredicate", "inactiveBrain", "stop", "replacement", "scripted", "plain", "realtimeBrain" };
            record["perCharacterCounters"] = product.CountFor("InterruptsSeen", a).HasValue;
            foreach (string name in events)
            {
                var row = new JObject();
                record[name] = row;
                yield return InterruptClimb(a, name, row);
            }
            Check("interrupt setup: a Wings flyer in exploration climbing on Flight's height command in each cell",
                events.Where(n => n != "realtimeBrain").All(n => (bool?)record[n]["climbing"] == true), record);
            // Codex R1-F3: each positive verdict needs fresh evidence of its own event for this flyer (the per-character counters, a
            // vertical end newer than the one before the event); a counter this build lacks is an unshown cell.
            bool counted = (bool)record["perCharacterCounters"];
            JObject E(string n) => (JObject)record[n];
            CheckWhen((bool?)E("emptyPredicate")["climbing"] == true && (int?)E("emptyPredicate")["aiCommands"] == 0 && counted,
                "the climb under way, no AI command on the unit, the per-character counters present",
                "interrupt empty predicate: the inactive brain's interrupt matching no command leaves the height order running to its height",
                () => (bool)E("emptyPredicate")["reached"] && (int)E("emptyPredicate")["emptyFresh"] == 1 && (int)E("emptyPredicate")["interruptsFresh"] == 0
                    && !(bool)E("emptyPredicate")["freshEnd"], E("emptyPredicate"));
            // The exploration row is a control: the game issued no empty interrupt there (s21-base, s21-1, s21-2), so it is shown
            // only where one is observed.
            CheckWhen((bool?)E("inactiveBrain")["climbing"] == true && counted && (int?)E("inactiveBrain")["emptyFresh"] > 0,
                "the game's own empty interrupt observed during the climb with the flyer's brain off",
                "interrupt inactive brain: with the flyer's brain off the game's own empty interrupts leave the height order running to its height",
                () => (bool)E("inactiveBrain")["reached"], E("inactiveBrain"));
            // Codex R2 (R1-F3): the discriminating setup for the game's own tick, real-time combat (S18 recorded the trigger there).
            CheckWhen((bool?)E("realtimeBrain")["climbing"] == true && counted && (int?)E("realtimeBrain")["emptyFresh"] > 0 && (bool?)E("realtimeBrain")["inCombat"] == true,
                "real-time combat, the climb under way, the game's own empty interrupt observed with the flyer's brain off",
                "interrupt realtime brain: in real-time combat the game's own empty interrupts of a brain-off flyer leave the height order running to its height",
                () => (bool)E("realtimeBrain")["reached"] && (int)E("realtimeBrain")["interruptsFresh"] == 0 && !(bool)E("realtimeBrain")["freshEnd"], E("realtimeBrain"));
            CheckWhen((bool?)E("stop")["climbing"] == true && counted, "the climb under way",
                "interrupt stop: the game's Stop during the climb ends it where it is",
                () => !(bool)E("stop")["reached"] && (bool)E("stop")["stoppedShort"] && (int)E("stop")["interruptsFresh"] >= 1 && (bool)E("stop")["freshEnd"], E("stop"));
            CheckWhen((bool?)E("replacement")["climbing"] == true, "the climb under way",
                "interrupt replacement: a new ground order during the climb ends it where it is and the move is made",
                () => !(bool)E("replacement")["reached"] && (bool)E("replacement")["stoppedShort"] && (float)E("replacement")["moved"] > .5f && (bool)E("replacement")["freshEnd"], E("replacement"));
            CheckWhen((bool?)E("plain")["climbing"] == true && counted, "the climb under way",
                "interrupt plain: the game's plain interrupt of all commands ends the climb where it is",
                () => !(bool)E("plain")["reached"] && (bool)E("plain")["stoppedShort"] && (int)E("plain")["interruptsFresh"] >= 1 && (bool)E("plain")["freshEnd"], E("plain"));
            CheckWhen((bool?)E("scripted")["climbing"] == true, "the climb under way",
                "interrupt scripted: a scripted move (not the player's) during the climb ends it where it is (the 0.1.6 rule: any command but an AI decision's)",
                () => !(bool)E("scripted")["reached"] && (bool)E("scripted")["stoppedShort"] && (bool)E("scripted")["freshEnd"], E("scripted"));
            evidence.WriteJson("interrupt21", record);
        }

        // One cell: back to 0.5 m at rest, the height key (a climb to 1.5 m at the flight's speed), the event once the climb is under
        // way, then the outcome.
        private bool priorBrain = true;

        private IEnumerator InterruptClimb(UnitEntityData a, string name, JObject row)
        {
            if (a.IsBrainActive != priorBrain) a.IsBrainActive = priorBrain;
            UnitEntityData foe = null;
            if (name == "realtimeBrain")
            {
                var turnBased = Kingmaker.UI.SettingsUI.SettingsRoot.Instance?.EnableTurnBasedMode;
                bool before = turnBased?.CurrentValue ?? false;
                if (turnBased != null) turnBased.CurrentValue = false;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("realtime brain cell", () => { if (turnBased != null) turnBased.CurrentValue = before; }));
                foe = SpawnEnemy(MeleeEnemyName, GroundOf(a) + AwayFromCamera(a) * 9f);
                if (foe != null)
                {
                    RaiseHitPoints(foe);
                    RaiseHitPoints(a);
                    yield return Seconds(1f);
                    StartCombat(foe, a);
                    yield return SecondsRealtime(2f);
                    Game.Instance.IsPaused = false;
                    foe.IsBrainActive = false;
                    yield return Seconds(1f);
                }
                row["inCombat"] = Game.Instance.Player.IsInCombat;
                row["turnBased"] = TurnBasedReady();
            }
            a.Commands.InterruptAll();
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend", row, "takeoff");
                yield return WaitFor("takeoff", 8, () => ReachedStep(a, .5f) && !a.View.MovementAgent.IsReallyMoving);
            }
            if (!ReachedStep(a, .5f))
            {
                row["reset"] = product.TrySetAltitude(a, .5f);
                yield return WaitFor("back at 0.5 m", 8, () => ReachedStep(a, .5f));
            }
            yield return Frames(10);
            var climb = Outcome(a, "ascend", row, "climb");
            float limit = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < limit && (product.OwnedAltitude(a) ?? 0f) < .6f) yield return null;
            float start = product.OwnedAltitude(a) ?? 0f;
            row["climbing"] = climb != null && climb.Accepted && start >= .6f && start < 1.4f;
            row["heightAtEvent"] = start;
            row["aiCommands"] = a.Commands.Raw.Count(c => c != null && !c.IsFinished && c.AiAction != null);
            row["commandsAtEvent"] = Commands(a);
            row["queuedAtEvent"] = a.Commands.Queue.Count;
            string endBefore = (string)product.Optional("LastVerticalEnd");
            // Codex R2 (R1-F3): the event interval begins here, once the climb is under way, for this flyer only.
            int emptyBefore = product.CountFor("EmptyInterruptsFor", a) ?? 0;
            int interruptsBefore = product.CountFor("InterruptsSeen", a) ?? 0;
            if (!(bool)row["climbing"])
            {
                if (foe != null) yield return EndCombatHere(foe);
                yield break;
            }
            Vector3 from = GroundOf(a);
            switch (name)
            {
                case "emptyPredicate":
                    // As AiBrainController calls it for a unit whose brain is inactive (a scripted reproduction).
                    a.Commands.InterruptAll(cmd => cmd.AiAction != null);
                    break;
                case "inactiveBrain":
                case "realtimeBrain":
                    a.IsBrainActive = false;
                    break;
                case "stop":
                    Select(a);
                    Game.Instance.UI.SelectionManager.Stop();
                    break;
                case "replacement":
                    Vector3 to = Node(from + AwayFromCamera(a) * 3f);
                    row["target"] = NativeProbe.V(to);
                    Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, to, 0, false, false);
                    break;
                case "scripted":
                    a.Commands.Run(new UnitMoveTo(Node(from + AwayFromCamera(a) * 2f), .3f));
                    break;
                case "plain":
                    a.Commands.InterruptAll();
                    break;
            }
            row["verticalEndAtEvent"] = (string)product.Optional("LastVerticalEnd");
            limit = Time.realtimeSinceStartup + 4f;
            float last = -1f;
            int still = 0;
            while (Time.realtimeSinceStartup < limit && !ReachedStep(a, 1.5f) && still < 30)
            {
                yield return null;
                float h = product.OwnedAltitude(a) ?? 0f;
                still = Math.Abs(h - last) < .0005f ? still + 1 : 0;
                last = h;
            }
            yield return Seconds(.5f);
            float end = product.OwnedAltitude(a) ?? 0f;
            row["heightAfter"] = end;
            row["reached"] = ReachedStep(a, 1.5f);
            row["stoppedShort"] = end < 1.45f && end >= start - .05f;
            row["moved"] = (GroundOf(a) - from).To2D().magnitude;
            row["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
            row["emptyFresh"] = (product.CountFor("EmptyInterruptsFor", a) ?? 0) - emptyBefore;
            row["interruptsFresh"] = (product.CountFor("InterruptsSeen", a) ?? 0) - interruptsBefore;
            // A vertical end newer than the one before the event, and this flyer's.
            row["freshEnd"] = (string)row["verticalEnd"] != endBefore && ((string)row["verticalEnd"] ?? "").Contains(" " + a.CharacterName + " ");
            row["commandsAfter"] = Commands(a);
            row["queuedAfter"] = a.Commands.Queue.Count;
            if (a.IsBrainActive != priorBrain) a.IsBrainActive = priorBrain;
            if (foe != null) yield return EndCombatHere(foe);
        }

        private static JArray Commands(UnitEntityData u) => new JArray(u.Commands.Raw.Where(c => c != null && !c.IsFinished)
            .Select(c => c.GetType().Name + (c.AiAction != null ? " ai" : "") + (c.CreatedByPlayer ? " player" : "")).Cast<object>().ToArray());
    }
}
