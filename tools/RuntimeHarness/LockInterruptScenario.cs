using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.AreaLogic.Cutscenes.Commands;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// FINAL R1-F4, `final-lock-open`: a cutscene's control lock ends Flight's height order even with nothing on the flyer's command
    /// list, while an empty AI-only interruption does not. A Wings flyer in exploration climbs from 0.5 m to 1.5 m on Flight's
    /// height command (no native command), and during the climb:
    /// <list type="bullet">
    /// <item>lock: the game's own CommandLockControls (Lock on) is run through its CommandBase.Run, as a cutscene runs it, on a lab
    /// stand-in for the cutscene's player data (only the cutscene, not a background one, is read). The game sets its cutscene lock
    /// and schedules the party's interruption (`c => !c.Cutscene`) for a later tick. Then the same command with Lock off, and the
    /// first height command after it;</item>
    /// <item>empty: the inactive brain's predicated interruption (`cmd => cmd.AiAction != null`) with no AI command, the paired control.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator LockCells(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "Flight's height command through its API; the game's own CommandLockControls run by the lab on a stand-in player; the empty interruption as the game's own call" };
            stages.Add(new JObject { ["label"] = "lock-final", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("lock cells", () =>
            {
                try { if (Game.Instance.CutsceneLock) Game.Instance.CheatResetCutsceneLock(); }
                catch (Exception e) { record["lockResetError"] = e.Message; }
                record["lockAfterCleanup"] = Game.Instance.CutsceneLock;
                LandIfHeld(a, b);
            }));
            if (!openSpot.HasValue) { Check("lock setup: an open spot", false, record); yield break; }
            yield return WorldStart(a, openSpot.Value, "final-lock");
            Unarmour(a, record);
            Select(a);
            record["pilotSwitch"] = product.SetPilot(false);
            record["counters"] = product.CountFor("InterruptsSeen", a).HasValue;
            record["lockAtStart"] = Game.Instance.CutsceneLock;
            foreach (string cell in new[] { "empty", "lock" })
            {
                var row = new JObject();
                record[cell] = row;
                yield return LockClimb(a, cell, row);
            }
            JObject R(string n) => (JObject)record[n];
            bool setup = (bool)record["counters"] && !(bool)record["lockAtStart"] && (bool?)R("empty")["climbing"] == true && (bool?)R("lock")["climbing"] == true;
            Check("lock setup: a Wings flyer in exploration climbing on Flight's height command with nothing on its command list, no cutscene lock held, the per-character counters present", setup, record);
            Check("lock empty: an empty AI-only interruption during the climb leaves the height order running to its height (the paired control)",
                setup && (bool)R("empty")["reached"] && (int)R("empty")["interruptsFresh"] == 0 && !(bool)R("empty")["freshEnd"], R("empty"));
            // The old result (20261231T031616Z, 031731Z) ended the climb by Flight's ordinary-play rule (the lock puts the game in its
            // Cutscene mode), before or without any interruption counted: the cell judges the outcome, and records the cause and the
            // interruptions seen.
            Check("lock control: the game's control lock during the climb ends it where it is, with nothing on the command list to remove",
                setup && (bool)R("lock")["lockHeld"] && (int)R("lock")["commandsAtEvent"] == 0 && !(bool)R("lock")["reached"] && (bool)R("lock")["stoppedShort"]
                    && (bool)R("lock")["freshEnd"], R("lock"));
            Check("lock release: once the game's lock is lifted, the next height command is accepted and reaches its height",
                setup && (bool?)R("lock")["released"] == true && (bool?)R("lock")["nextAccepted"] == true && (bool?)R("lock")["nextReached"] == true, R("lock"));
            evidence.WriteJson("lock-final", record);
        }

        private IEnumerator LockClimb(UnitEntityData a, string cell, JObject row)
        {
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
            row["commandsAtEvent"] = a.Commands.Raw.Count(c => c != null && !c.IsFinished) + a.Commands.Queue.Count;
            string endBefore = (string)product.Optional("LastVerticalEnd");
            int interruptsBefore = product.CountFor("InterruptsSeen", a) ?? 0;
            if (!(bool)row["climbing"]) yield break;
            if (cell == "lock")
            {
                row["lockRun"] = RunControlLock(true, row, "lockError");
                row["lockHeld"] = Game.Instance.CutsceneLock;
            }
            else a.Commands.InterruptAll(cmd => cmd.AiAction != null);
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
            row["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
            row["interruptsFresh"] = (product.CountFor("InterruptsSeen", a) ?? 0) - interruptsBefore;
            row["freshEnd"] = (string)row["verticalEnd"] != endBefore && ((string)row["verticalEnd"] ?? "").Contains(" " + a.CharacterName + " ");
            if (cell != "lock") yield break;
            // The lock lifted as a cutscene lifts it (the same command, Lock off), then the first legal action after it.
            row["unlockRun"] = RunControlLock(false, row, "unlockError");
            yield return Seconds(1f);
            row["released"] = !Game.Instance.CutsceneLock;
            float from = product.OwnedAltitude(a) ?? 0f;
            var next = Outcome(a, "ascend", row, "next");
            float target = from + 1f;
            float until = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < until && !ReachedStep(a, target)) yield return null;
            row["nextFrom"] = from;
            row["nextAccepted"] = next != null && next.Accepted;
            row["nextReached"] = ReachedStep(a, target);
            row["nextHeight"] = product.OwnedAltitude(a);
        }

        // The game's CommandLockControls run through CommandBase.Run with a stand-in player whose only field is a fresh (not background)
        // cutscene: OnRun reads nothing else.
        private static bool RunControlLock(bool on, JObject row, string errorKey)
        {
            try
            {
                var command = ScriptableObject.CreateInstance<CommandLockControls>();
                command.Lock = on;
                command.TypeOfLock = CommandLockControls.LockType.Continuous;
                var player = (CutscenePlayerData)FormatterServices.GetUninitializedObject(typeof(CutscenePlayerData));
                FieldInfo cutscene = typeof(CutscenePlayerData).GetField("m_Cutscene", BindingFlags.Instance | BindingFlags.NonPublic);
                if (cutscene == null) { row[errorKey] = "no m_Cutscene field"; return false; }
                cutscene.SetValue(player, ScriptableObject.CreateInstance<Cutscene>());
                command.Run(player);
                return true;
            }
            catch (Exception e)
            {
                row[errorKey] = e.GetType().Name + ": " + e.Message;
                return false;
            }
        }
    }
}
