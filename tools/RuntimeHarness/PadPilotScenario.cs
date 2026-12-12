using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07 owner review ("s07-pad", run as "s07-pad-open"): the maneuverability pilot in the game's gamepad mode, with the
    /// controller's buttons injected through the game's own input (VirtualPad), in native turn-based combat on A's turn.
    /// <list type="bullet">
    /// <item>With flight mode closed, the rendered readout names A's end-of-turn risk.</item>
    /// <item>Flight mode open: the panel's pilot row shows the turn's need; a planned climb shows its check; Confirm rolls it
    /// (a 20, fixed by the harness) and climbs 1 m for 2 m, the roll shown.</item>
    /// <item>The game's own move order for A is refused before it starts, with the controller's message (height and
    /// landing on a controller; horizontal flight with the mouse).</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PadPilot(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "pad", ["pad"] = record });
            EnsureMoveOrderCounter();
            padInjectionError = VirtualPad.Install(harmony);
            record["injection"] = new JObject { ["tier"] = VirtualPad.Tier, ["error"] = padInjectionError };
            record["diceInstalled"] = ForcedDice.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilotOff", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            yield return Seconds(2f);
            Unarmour(a, record);
            record["pilotOn"] = product.SetPilot(true) ?? "ok";
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1f);
            record["climbTo3"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1f);
            Vector3 forward = AwayFromCamera(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 8f);
            const string setupName = "pad setup: the game in gamepad mode with its input layers, the pilot on, A at 3.0 m on its Red Wings, native turn-based combat on A's turn";
            bool layers = GamePad.HasInstance && GamePad.Instance.BaseLayer != null;
            record["gamepadMode"] = Game.Instance.IsControllerGamepad;
            record["layersLoaded"] = layers;
            if (enemy == null || takeoff == null || !takeoff.Accepted || (string)record["pilotOn"] != "ok" || !Game.Instance.IsControllerGamepad || !layers)
            {
                Check(setupName, false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            ForcedDice.Always = 20;
            StartCombat(enemy, a);
            var wait = new JArray();
            record["turnBasedWait"] = wait;
            // The console UI's "Get Ready for Battle" window holds the wait until it is confirmed: its own Confirm binding
            // is invoked (GameBinds, as the gamepad scenario does), at most three windows.
            var confirms = new JArray();
            record["gameWindowConfirms"] = confirms;
            for (int step = 0; step < 15 && !TurnBasedReady(); step++)
            {
                yield return WaitForTurnBased(3f, wait);
                if (TurnBasedReady() || !GamePad.HasInstance) break;
                InputLayer top = GamePad.Instance.CurrentInputLayer;
                if (top == null || top.ContextName != "CombatStartScreen" || confirms.Count >= 3) continue;
                confirms.Add(GameBinds.Invoke(top, (int)RewiredActionType.Confirm, "ButtonJustPressed"));
            }

            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            ForcedDice.Always = null;
            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            float speed = a.CurrentSpeedMps;

            var closed = new JObject { ["readout"] = new JArray(product.ReadoutLines().Cast<object>().ToArray()), ["modeOpen"] = product.GamepadModeOpen, ["panelVisible"] = product.PanelVisible };
            record["closed"] = closed;
            Check("pad readout: in gamepad mode with flight mode closed, the rendered readout names A's end-of-turn risk (Hover · DC 15 · … to stay up · failure lands here)",
                !(bool)closed["modeOpen"] && !(bool)closed["panelVisible"] && ((JArray)closed["readout"]).Any(l => ((string)l).Contains("Hover · DC 15") && ((string)l).Contains("failure lands here")), closed);

            var open = new JObject();
            record["open"] = open;
            yield return PadPress(a, "Open", open, "open");
            yield return Seconds(0.5f);
            open["panelLines"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            open["readout"] = new JArray(product.ReadoutLines().Cast<object>().ToArray());
            SetRemainingMetres(a, turn, 12f);
            yield return PadPress(a, "DPadUp", open, "climbPlan");
            yield return Seconds(0.5f);
            open["planLines"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            int[] c0 = product.PilotCheckCounts;
            float h0 = product.OwnedAltitude(a) ?? 0f, r0 = turn.GetRemainingTime() * speed;
            ForcedDice.Queue(20);
            yield return PadPress(a, "Confirm", open, "climbConfirm");
            yield return Seconds(0.8f);
            open["rolled"] = product.PilotCheckCounts[0] - c0[0];
            open["rise"] = (product.OwnedAltitude(a) ?? 0f) - h0;
            open["spentMetres"] = r0 - turn.GetRemainingTime() * speed;
            open["message"] = product.PlayerMessage;
            open["dropped"] = ForcedDice.DropQueued();
            Check("pad panel: with flight mode open the panel's pilot row shows the turn's need and, for a planned climb, its Fly check; the controller's Confirm rolls it (a 20), climbs 1 m for 2 m and shows the roll",
                product.GamepadModeOpen && ((JArray)open["panelLines"]).Any(l => ((string)l).Contains("Pilot: flown")) && ((JArray)open["planLines"]).Any(l => ((string)l).Contains("Climb: Fly DC 20"))
                    && (int)open["rolled"] == 1 && (float)open["rise"] > 0.9f && Math.Abs((float)open["spentMetres"] - 2f * (float)open["rise"]) < 0.02f
                    && ((string)open["message"] ?? "").Contains("d20 20 "), open);

            // Up and A in one poll: the edit is only shown; a fresh A after it is on screen rolls once (candidate 2 review).
            var poll = new JObject();
            record["samePoll"] = poll;
            int up = (int)PadActions["DPadUp"], confirmButton = (int)PadActions["Confirm"];
            for (int round = 0; round < 2; round++)
            {
                var r = new JObject { ["case"] = round == 0 ? "blank plan raised and confirmed in one poll" : "a shown 1 m plan raised to 2 m and confirmed in one poll" };
                poll[round == 0 ? "blank" : "raised"] = r;
                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(0.3f);
                if (round == 1)
                {
                    yield return PadPress(a, "DPadUp", r, "firstPlan");
                    yield return Seconds(0.5f);
                }

                int[] q0 = product.PilotCheckCounts;
                float qh0 = product.OwnedAltitude(a) ?? 0f;
                ForcedDice.Queue(20);
                yield return VirtualPad.PressTogether(up, confirmButton);
                yield return Seconds(0.5f);
                r["rolledInPoll"] = product.PilotCheckCounts[0] - q0[0];
                r["heightAfterPoll"] = product.OwnedAltitude(a);
                r["plannedAfterPoll"] = product.PanelPlannedAltitude;
                r["messageAfterPoll"] = product.PlayerMessage;
                yield return PadPress(a, "Confirm", r, "freshConfirm");
                yield return Seconds(0.8f);
                r["rolledAfterFresh"] = product.PilotCheckCounts[0] - q0[0];
                r["rise"] = (product.OwnedAltitude(a) ?? 0f) - qh0;
                r["dropped"] = ForcedDice.DropQueued();
            }

            // A plan shown refused that becomes affordable on the confirming frame: only shown, not rolled.
            var turnedAffordable = new JObject();
            poll["refusedThenAffordable"] = turnedAffordable;
            yield return PadPress(a, "DPadUp", turnedAffordable, "plan");
            SetRemainingMetres(a, turn, 0.5f);
            yield return Seconds(0.5f);
            turnedAffordable["linesRefused"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            int[] ra0 = product.PilotCheckCounts;
            float rah0 = product.OwnedAltitude(a) ?? 0f;
            SetRemainingMetres(a, turn, 12f);
            yield return PadPress(a, "Confirm", turnedAffordable, "confirmOnTheTurningFrame");
            yield return Seconds(0.5f);
            turnedAffordable["rolled"] = product.PilotCheckCounts[0] - ra0[0];
            turnedAffordable["rise"] = (product.OwnedAltitude(a) ?? 0f) - rah0;
            yield return PadPress(a, "Decline", turnedAffordable, "cancelPlan");
            Check("pad same poll: Up and A in one poll (on a blank plan, and on a shown 1 m plan raised to 2 m) only show the new climb, with no roll; a fresh A once it is on screen rolls once and climbs; a plan shown refused that becomes affordable on the confirming frame is not rolled",
                (int)poll["blank"]["rolledInPoll"] == 0 && (int)poll["blank"]["rolledAfterFresh"] == 1 && (float)poll["blank"]["rise"] > 0.9f
                    && (int)poll["raised"]["rolledInPoll"] == 0 && (int)poll["raised"]["rolledAfterFresh"] == 1 && (float)poll["raised"]["rise"] > 1.9f
                    && (int)turnedAffordable["rolled"] == 0 && Math.Abs((float)turnedAffordable["rise"]) < 0.001f, poll);

            var native = new JObject();
            record["native"] = native;
            int[] g0 = product.PilotGuardCounts;
            Vector3 from = a.Position;
            float rem = turn.GetRemainingTime() * speed;
            a.Commands.Run(new UnitMoveTo(Node(GroundOf(a) + forward * 3f), 0.3f));
            yield return Seconds(0.6f);
            native["refused"] = product.PilotGuardCounts[0] - g0[0];
            native["movedMetres"] = (a.Position - from).To2D().magnitude;
            native["spentMetres"] = rem - turn.GetRemainingTime() * speed;
            native["message"] = product.PlayerMessage;
            Check("pad native: the game's own move order for A in gamepad mode is refused before it starts (no movement, no charge), and the message says a controller changes height and lands while horizontal flight is ordered with the mouse",
                (int)native["refused"] == 1 && (float)native["movedMetres"] < 0.01f && Math.Abs((float)native["spentMetres"]) < 0.001f
                    && ((string)native["message"] ?? "").Contains("a controller can change height and land"), native);
        }
    }
}
