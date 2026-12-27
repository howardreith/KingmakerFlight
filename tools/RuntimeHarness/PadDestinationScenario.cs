using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // UnitCommands.Run overloads can nest. Count references after Run has attached the executor.
        private static class PadMoves
        {
            private static UnitEntityData actor;
            private static readonly List<UnitCommand> observed = new List<UnitCommand>();
            public static int Count => observed.Count;
            public static int Continuous => observed.Count(m => m is UnitMoveContiniously);

            public static void Watch(UnitEntityData unit, HarmonyInstance patches)
            {
                actor = unit;
                observed.Clear();
                var observe = new HarmonyMethod(typeof(PadMoves).GetMethod(nameof(After)));
                foreach (var method in typeof(UnitCommands).GetMethods().Where(m => m.Name == "Run" && !m.IsStatic))
                    patches.Patch(method, null, observe);
            }

            public static void After(UnitCommand cmd)
            {
                if ((cmd is UnitMoveTo || cmd is UnitMoveContiniously) && ReferenceEquals(cmd.Executor, actor)
                    && !observed.Any(previous => ReferenceEquals(previous, cmd))) observed.Add(cmd);
            }
        }

        private const int PadOpen = (int)RewiredActionType.DPadRight;
        private const int PadBack = (int)RewiredActionType.Decline;
        private const int PadOk = (int)RewiredActionType.Confirm;
        private const int PadUp = (int)RewiredActionType.DPadUp;
        private const int PadDown = (int)RewiredActionType.DPadDown;

        private IEnumerator PadDestinationRun(UnitEntityData a, UnitEntityData b, bool probe, bool pilot, string scenario)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "pad-destinations", ["pad"] = record });
            PadMoves.Watch(a, harmony);
            record["buttonInjection"] = VirtualPad.Install(harmony);
            record["dice"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("padLanding", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            if (padFlySpell)
            {
                // Sprint 13 D round 3: the wingless main character on a Wizard's Fly instead of the Wings.
                yield return FlySpellSetup(a, record);
                if (flySpellBuff == null) yield break;
            }
            else
            {
                var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
                if (wings != null && !wings.IsOn) wings.IsOn = true;
            }
            yield return Seconds(1f);
            Unarmour(a, record);
            // In console exploration the current character can still be linked to the party.
            var selection = Kingmaker.UI._ConsoleUI.Models.UnitSelectionManager.Instance;
            bool linked = selection.IsLinked(a);
            record["linkedBefore"] = linked;
            if (linked) selection.UnlinkUnit(a);
            Select(a);
            Focus(a);
            yield return Seconds(0.6f);
            bool ready = Game.Instance.IsControllerGamepad && product.GamepadAvailable && product.AimReady
                && (string)record["buttonInjection"] == null && RewiredCursorController.Instance != null
                && !product.DestinationControls && !product.PilotEnabled;
            Check("pad destination setup: gamepad mode loaded, original defaults and input available", ready, record);
            if (!ready) yield break;
            if (probe)
            {
                Outcome(a, "ascend", record, "takeoff");
                yield return Seconds(1f);
                yield return PadProbePair(a, false);
            }
            else
            {
                record["pilot"] = pilot ? product.SetPilot(true) ?? "ok" : "off";
                yield return PadExploration(a);
                if (scenario == "s09-pad-edges") yield return PadEdgeExploration(a);
                if (scenario == "s09-pad-preview") yield return PreviewSweep(a, null, "pad", null);
            }
            if (scenario == "s17-pad-realtime")
            {
                // S17-4: the real-time order on the pad, in real-time combat instead of the turn-based cells below.
                Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(1f);
                yield return PadRealTime(a, b);
                if (linked) selection.LinkUnit(a);
                yield break;
            }
            Game.Instance.UI.SelectionManager.Stop();
            yield return Seconds(1f);
            Focus(a);
            if (linked) selection.LinkUnit(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - AwayFromCamera(a) * 8f);
            if (enemy == null) yield break;
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            var confirms = new JArray();
            record["gameWindowConfirms"] = confirms;
            for (int step = 0; step < 15 && !TurnBasedReady(); step++)
            {
                yield return WaitForTurnBased(3f, wait);
                if (TurnBasedReady() || !GamePad.HasInstance) break;
                InputLayer top = GamePad.Instance.CurrentInputLayer;
                if (top?.ContextName == "CombatStartScreen" && confirms.Count < 3)
                    confirms.Add(GameBinds.Invoke(top, PadOk, "ButtonJustPressed"));
            }
            TurnController turn = null;
            // Observe the current actor too. Skipping the first non-flyer without
            // ending its turn can stall the fixture when the flyer loses initiative.
            record["firstActor"] = CurrentTurn?.Unit?.CharacterName;
            record["turnBasedWait"] = wait;
            yield return FlyerTurn(a, null, t => turn = t);
            record["acting"] = CurrentTurn?.Unit?.CharacterName;
            bool active = TurnBasedReady() && turn?.Unit == a && ReferenceEquals(CurrentTurn, turn)
                && ReachedStep(a, 0.5f) && product.PilotEnabled == pilot;
            Check("pad destination turn: active flyer in native turn-based combat", active, record);
            if (!active) yield break;
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            if (probe) yield return PadProbePair(a, true);
            else if (scenario == "s09-pad-edges") yield return PadLandingCases(a, turn);
            else if (scenario == "s09-pad-preview") yield return PreviewSweep(a, turn, "pad", null);
            else if (scenario == "s09-pad-fee") yield return PadFeeCases(a, turn);
            else if (scenario == "s09-pad-supersede") yield return PadSupersession(a, turn);
            else if (scenario == "s09-pad-step") yield return PadStepCases(a, turn);
            else yield return PadCombatOrders(a, turn, pilot);
        }

        // The in-game layer consumes axis events, not GetButton reads. Supply the vector at
        // its registered handler only when that layer actually has this action bound.
        private static bool ProbeAxis(int axis, Vector2 vector)
        {
            InputLayer layer = GamePad.Instance.CurrentInputLayer;
            var binds = (JArray)Layer(layer, "observed")["binds"];
            if (!binds.Any(bind => (int)bind["action"] == axis && (bool)bind["bound"])) return false;
            MethodInfo handler = layer.GetType().GetMethod(axis == 0 ? "OnMoveUnit" : "OnMoveCamera",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
            if (handler == null) return false;
            handler.Invoke(layer, new object[] { Activator.CreateInstance(handler.GetParameters()[0].ParameterType), vector });
            return true;
        }

        private IEnumerator PadProbePair(UnitEntityData a, bool combat)
        {
            foreach (bool open in new[] { false, true })
            {
                if (open) yield return VirtualPad.Hold(PadOpen, 0.75f);
                yield return Seconds(0.5f);
                foreach (int axis in new[] { 0, 2 })
                {
                    var layer = GamePad.Instance.CurrentInputLayer;
                    int count = PadMoves.Count, continuous = PadMoves.Continuous;
                    Vector2 cursor = RewiredCursorController.CursorPos;
                    Vector3 world = Game.Instance.ClickEventsController.WorldPosition, camera = Game.GetCamera().transform.position, start = a.Position;
                    var detail = new JObject { ["combat"] = combat, ["open"] = product.GamepadModeOpen, ["layer"] = layer.ContextName,
                        ["cursorEnabled"] = GamePad.Instance.CursorEnabled, ["axis"] = axis, ["inputX"] = 0.9f,
                        ["tier"] = "bound game handler vector, no hardware", ["cursorBefore"] = cursor.ToString(), ["worldBefore"] = world.ToString() };
                    int samples = 0;
                    for (int i = 0; i < 18; i++)
                    {
                        if (ProbeAxis(axis, Vector2.right * 0.9f)) samples++;
                        yield return null;
                    }
                    ProbeAxis(axis, Vector2.zero);
                    yield return Frames(4);
                    detail["handlerSamples"] = samples;
                    detail["cursorPixels"] = Vector2.Distance(cursor, RewiredCursorController.CursorPos);
                    detail["worldMetres"] = Vector3.Distance(world, Game.Instance.ClickEventsController.WorldPosition);
                    detail["cameraMetres"] = Vector3.Distance(camera, Game.GetCamera().transform.position);
                    detail["actorMetres"] = (a.Position - start).To2D().magnitude;
                    detail["actorMoves"] = PadMoves.Count - count;
                    detail["continuous"] = PadMoves.Continuous - continuous;
                    detail["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a;
                    Check("pad axis probe: " + (combat ? "combat" : "exploration") + (open ? " open " : " closed ") + axis,
                        (bool)detail["selected"] && product.GamepadModeOpen == open && Game.Instance.Player.IsInCombat == combat
                        && ReferenceEquals(layer, GamePad.Instance.CurrentInputLayer) && (open ? samples == 0 && count == PadMoves.Count : samples == 18), detail);
                }
                if (open) yield return VirtualPad.Press(PadBack);
                yield return Seconds(0.5f);
            }
        }
    }
}
