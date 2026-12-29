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
            var record = new JObject { ["input"] = "the height key (Flight's order), then each event as the game issues it or the lab reproduces it" };
            stages.Add(new JObject { ["label"] = "interrupt21", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("interrupt cells", () =>
            {
                a.IsBrainActive = true;
                LandIfHeld(a, b);
            }));
            if (!openSpot.HasValue) { Check("interrupt setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "s21-interrupt");
            Unarmour(a, record);
            Select(a);
            record["pilotSwitch"] = product.SetPilot(false);
            var events = new[] { "emptyPredicate", "inactiveBrain", "stop", "replacement", "scripted", "plain" };
            foreach (string name in events)
            {
                var row = new JObject();
                record[name] = row;
                yield return InterruptClimb(a, name, row);
            }
            Check("interrupt setup: a Wings flyer in exploration climbing on the height key in each cell",
                events.All(n => (bool?)record[n]["climbing"] == true), record);
            CheckWhen((bool?)record["emptyPredicate"]["climbing"] == true && (int?)record["emptyPredicate"]["aiCommands"] == 0,
                "the climb under way and no AI command on the unit",
                "interrupt empty predicate: the inactive brain's interrupt matching no command leaves the height order running to its height",
                () => (bool)record["emptyPredicate"]["reached"], record["emptyPredicate"]);
            CheckWhen((bool?)record["inactiveBrain"]["climbing"] == true, "the climb under way when the flyer's brain is switched off",
                "interrupt inactive brain: with the flyer's brain off the game's own empty interrupts leave the height order running to its height",
                () => (bool)record["inactiveBrain"]["reached"], record["inactiveBrain"]);
            CheckWhen((bool?)record["stop"]["climbing"] == true, "the climb under way",
                "interrupt stop: the game's Stop during the climb ends it where it is",
                () => !(bool)record["stop"]["reached"] && (bool)record["stop"]["stoppedShort"], record["stop"]);
            CheckWhen((bool?)record["replacement"]["climbing"] == true, "the climb under way",
                "interrupt replacement: a new ground order during the climb ends it where it is and the move is made",
                () => !(bool)record["replacement"]["reached"] && (bool)record["replacement"]["stoppedShort"] && (float)record["replacement"]["moved"] > .5f, record["replacement"]);
            CheckWhen((bool?)record["plain"]["climbing"] == true, "the climb under way",
                "interrupt plain: the game's plain interrupt of all commands ends the climb where it is",
                () => !(bool)record["plain"]["reached"] && (bool)record["plain"]["stoppedShort"], record["plain"]);
            // The scripted move is recorded only (the rule ends a height change on any command but an AI decision's).
            evidence.WriteJson("interrupt21", record);
        }

        // One cell: back to 0.5 m at rest, the height key (a climb to 1.5 m at the flight's speed), the event once the climb is under
        // way, then the outcome.
        private IEnumerator InterruptClimb(UnitEntityData a, string name, JObject row)
        {
            a.IsBrainActive = true;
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
            int emptyBefore = (int?)product.Optional("EmptyInterruptsIgnored") ?? 0;
            int interruptsBefore = (int?)product.Optional("CommandInterrupts") ?? 0;
            var climb = Outcome(a, "ascend", row, "climb");
            float limit = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < limit && (product.OwnedAltitude(a) ?? 0f) < .6f) yield return null;
            float start = product.OwnedAltitude(a) ?? 0f;
            row["climbing"] = climb != null && climb.Accepted && start >= .6f && start < 1.4f;
            row["heightAtEvent"] = start;
            row["aiCommands"] = a.Commands.Raw.Count(c => c != null && !c.IsFinished && c.AiAction != null);
            row["commandsAtEvent"] = Commands(a);
            if (!(bool)row["climbing"]) yield break;
            Vector3 from = GroundOf(a);
            switch (name)
            {
                case "emptyPredicate":
                    // As AiBrainController calls it for a unit whose brain is inactive (a scripted reproduction).
                    a.Commands.InterruptAll(cmd => cmd.AiAction != null);
                    break;
                case "inactiveBrain":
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
            row["emptyInterrupts"] = ((int?)product.Optional("EmptyInterruptsIgnored") ?? 0) - emptyBefore;
            row["interrupts"] = ((int?)product.Optional("CommandInterrupts") ?? 0) - interruptsBefore;
            row["commandsAfter"] = Commands(a);
            a.IsBrainActive = true;
        }

        private static JArray Commands(UnitEntityData u) => new JArray(u.Commands.Raw.Where(c => c != null && !c.IsFinished)
            .Select(c => c.GetType().Name + (c.AiAction != null ? " ai" : "") + (c.CreatedByPlayer ? " player" : "")).Cast<object>().ToArray());
    }
}
