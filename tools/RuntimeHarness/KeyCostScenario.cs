using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-D native regression ("s06-key-cost", run as "s06-key-cost-open"; owner review of Sprint 06): what a flight key
    /// says an order cost in turn-based combat is the order's own receipt (the speed and the movement left it was decided
    /// on), never a reading of the unit after the command. On A's own turn, A alone selected, grounded with its Wings:
    /// the takeoff key (0.5 m), the height key (1 m more), then the landing key from 1.5 m into Grease spawned under A.
    /// Each message must end with exactly the cost and the movement left computed from the speed and the movement read
    /// before the key, and the turn must have been charged that.
    /// <para>The landing is the case the review named: the state it results in changes the flyer's speed. Grease's own
    /// effect (a fall on a failed save) arrives a moment after the landing, too late to reach a message written in the
    /// same call, and only when the save fails. So that the regression bites on every run, the slowing is applied by the
    /// harness in the instant the landing command returns and before the message is written (a postfix on the product's
    /// command entry halves A's base speed, recorded with the speed before and after): a message computed from the unit
    /// after the command would then report half the cost. It is test instrumentation, removed before the scenario ends.</para>
    /// <para>The keys are window messages when the game holds the foreground (the rule of the key scenarios); otherwise
    /// the keys' own handler is called without key delivery (FlightApi.KeyCommand: the same command and the same
    /// message), and the tier is recorded per key.</para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator KeyCost(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "key-cost", ["keyCost"] = record });
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landKeyCostParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);

            EnableTurnBased();
            Vector3 forward = a.View.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position + forward * 7f);
            var setup = new JObject { ["wings"] = product.ActiveFlightSource(a), ["enemy"] = enemy?.CharacterName };
            record["setup"] = setup;
            const string setupName = "key cost setup: native turn-based combat on A's own turn, A on the ground with its Wings and alone selected";
            if (enemy == null)
            {
                Check(setupName, false, setup);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 3 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Select(a);
            yield return Seconds(1f);
            var selected = Game.Instance.UI.SelectionManager.SelectedUnits.Where(u => u != null).Select(u => u.CharacterName).ToList();
            setup["selected"] = new JArray(selected);
            setup["ownedAltitude"] = product.OwnedAltitude(a);
            Check(setupName, TurnBasedReady() && turn?.Unit == a && product.ActiveFlightSource(a) != null && product.OwnedAltitude(a) == null
                && selected.Count == 1 && selected[0] == a.CharacterName, setup);
            if (turn?.Unit != a) yield break;
            SetRemainingMetres(a, turn, 9f);

            var steps = new JArray();
            record["steps"] = steps;
            JObject takeoff = new JObject { ["command"] = "ascend", ["key"] = "PageUp" };
            steps.Add(takeoff);
            yield return OneCostKey(a, turn, NativeKeyboard.PageUp, "ascend", PlayerTakeoffAltitude, takeoff, null);
            JObject climb = new JObject { ["command"] = "ascend", ["key"] = "PageUp" };
            steps.Add(climb);
            yield return OneCostKey(a, turn, NativeKeyboard.PageUp, "ascend", PlayerTakeoffAltitude + PlayerAltitudeStep, climb, null);

            // The Grease setup: the hazard under the airborne flyer (it is not in it while it flies), then the landing key.
            var hazard = new JObject();
            record["hazard"] = hazard;
            string pinned = product.GroundHazardGuids.FirstOrDefault();
            BlueprintAbilityAreaEffect blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityAreaEffect>(pinned ?? "");
            hazard["blueprint"] = blueprint?.name;
            if (blueprint != null)
            {
                Vector3 centre = a.Position;
                centre.y -= product.OwnedAltitude(a) ?? 0f;
                var context = new MechanicsContext(enemy, null, blueprint, null, new TargetWrapper(centre));
                hazardArea = AreaEffectsController.Spawn(context, blueprint, new TargetWrapper(centre), TimeSpan.FromSeconds(60));
                yield return Seconds(2f);
                hazard["radiusMeters"] = blueprint.Size.Meters;
                hazard["flyerInsideWhileAirborne"] = hazardArea != null && hazardArea.UnitsInside.Contains(a);
            }

            var change = new JObject();
            record["speedChange"] = change;
            MethodInfo execute = product.ApiType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => m.Name == "Execute" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(UnitEntityData));
            change["commandEntryFound"] = execute != null;
            int? baseSpeed = null;
            Action restoreSpeed = () =>
            {
                if (baseSpeed.HasValue && a.Stats.Speed.BaseValue != baseSpeed.Value) a.Stats.Speed.BaseValue = baseSpeed.Value;
            };
            if (execute != null)
            {
                baseSpeed = a.Stats.Speed.BaseValue;
                LandingSpeedChange.Arm(a, turn, change);
                harmony.Patch(execute, null, new HarmonyMethod(typeof(LandingSpeedChange).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeLandingSpeedChange", () =>
                {
                    LandingSpeedChange.Disarm();
                    harmony.Unpatch(execute, HarmonyPatchType.Postfix, harmony.Id);
                    restoreSpeed();
                }));
            }

            JObject landing = new JObject { ["command"] = "land", ["key"] = "End" };
            steps.Add(landing);
            yield return OneCostKey(a, turn, NativeKeyboard.End, "land", null, landing, change);
            LandingSpeedChange.Disarm();
            if (execute != null) harmony.Unpatch(execute, HarmonyPatchType.Postfix, harmony.Id);
            change["speedAfterMessage"] = a.CurrentSpeedMps;
            restoreSpeed();
            yield return Seconds(1.5f);
            hazard["flyerInsideAfterLanding"] = hazardArea != null && hazardArea.UnitsInside.Contains(a);
            hazard["flyerProneAfterLanding"] = a.Descriptor.State.Prone.Active;

            Check("key cost: the takeoff key's message reports the 0.5 m spent and the movement left from the readings the order was decided on, and the turn was charged that",
                CostReported(takeoff, 0.5f), takeoff);
            Check("key cost: the height key's message reports the 1 m spent and the movement left from the readings the order was decided on, and the turn was charged that",
                CostReported(climb, 1f), climb);
            Check("key cost: the landing key's message reports the decision-time cost of the 1.5 m landing into Grease although the flyer's speed had changed before the message was written (the slowing applied by the harness as the landing command returned)",
                CostReported(landing, 1.5f) && (bool?)change["applied"] == true && (float?)change["speedAfter"] < (float?)change["speedBefore"] * 0.8f
                && (bool?)landing["messageFromSpeedAfterWouldDiffer"] == true && blueprint != null && (bool?)hazard["flyerInsideWhileAirborne"] == false,
                new JObject { ["landing"] = landing, ["speedChange"] = change, ["hazard"] = hazard });
            Check("key cost: every command went through the flight keys' own handler, one handling each (window-message keys while the game held the foreground, otherwise the handler called without key delivery; the tier is recorded per key)",
                steps.Count == 3 && steps.All(s => (string)s["tier"] == "window-message" || (string)s["tier"] == "key handler without key delivery"),
                new JObject { ["tiers"] = new JArray(steps.Select(s => s["tier"])) });
        }

        /// <summary>The message ends with the cost and the movement left computed from the readings taken before the key.</summary>
        private static bool CostReported(JObject step, float metres) =>
            (bool?)step["reached"] == true && (string)step["message"] != null && (string)step["expectedEnding"] != null
            && ((string)step["message"]).EndsWith((string)step["expectedEnding"], StringComparison.Ordinal)
            && ((string)step["message"]).StartsWith((string)step["character"] + ": ", StringComparison.Ordinal)
            && Math.Abs((float)step["metres"] - metres) < 0.001f && Math.Abs((float)step["debitSeconds"] - metres / (float)step["speedBefore"]) <= 0.01f;

        /// <summary>One flight key in turn-based combat: the readings before it, its delivery, the message and the debit.</summary>
        private IEnumerator OneCostKey(UnitEntityData a, TurnController turn, byte key, string command, float? target, JObject step, JObject landingChange)
        {
            float speedBefore = a.CurrentSpeedMps;
            float remainingBefore = turn.GetRemainingTime();
            float? heightBefore = product.OwnedAltitude(a);
            float metres = Math.Abs((target ?? 0f) - (heightBefore ?? 0f));
            string messageBefore = product.PlayerMessage;
            step["character"] = a.CharacterName;
            step["speedBefore"] = speedBefore;
            step["remainingSecondsBefore"] = remainingBefore;
            step["heightBefore"] = heightBefore;
            step["metres"] = metres;
            // The same arithmetic as the receipt's (MovementReceipt): seconds spent at the decision's speed, then metres left.
            float spentSeconds = metres / speedBefore;
            string ending = " (" + FeetText(spentSeconds * speedBefore) + " of movement spent; " + FeetText(Math.Max(0f, remainingBefore - spentSeconds) * speedBefore) + " left this turn).";
            step["expectedEnding"] = ending;
            Func<bool> reached = () => target.HasValue ? ReachedStep(a, target.Value) : product.OwnedAltitude(a) == null;

            int handledBefore = product.HandledKeys;
            var keyStep = new KeyStepResult();
            yield return KeyStep(key, (string)step["key"], KeyWait, reached, step, keyStep);
            if (keyStep.EventsPosted > 0 && keyStep.Handled == 1)
            {
                step["tier"] = "window-message";
            }
            else if (keyStep.EventsPosted == 0 || (keyStep.Handled == 0 && !keyStep.Reached))
            {
                // No key reached the game (no foreground, or the press was not delivered): the keys' own handler, once.
                speedBefore = a.CurrentSpeedMps;
                remainingBefore = turn.GetRemainingTime();
                step["speedBefore"] = speedBefore;
                step["remainingSecondsBefore"] = remainingBefore;
                spentSeconds = metres / speedBefore;
                ending = " (" + FeetText(spentSeconds * speedBefore) + " of movement spent; " + FeetText(Math.Max(0f, remainingBefore - spentSeconds) * speedBefore) + " left this turn).";
                step["expectedEnding"] = ending;
                step["tier"] = "key handler without key delivery";
                step["handlerAccepted"] = product.KeyCommand(command);
                yield return Seconds(KeyWait);
            }
            else
            {
                step["tier"] = "undetermined (a key was handled " + keyStep.Handled + " times)";
            }

            step["reached"] = reached();
            string message = product.PlayerMessage;
            step["message"] = message;
            step["messageIsNew"] = message != messageBefore;
            // The debit: read by the postfix in the instant the landing command returned (Grease may spend movement
            // afterwards); for the other keys, after the wait (nothing else spends meanwhile).
            float remainingAfter = landingChange != null && landingChange["remainingSecondsAtReturn"] != null ? (float)landingChange["remainingSecondsAtReturn"] : turn.GetRemainingTime();
            step["debitSeconds"] = remainingBefore - remainingAfter;
            step["remainingSecondsAfterWait"] = turn.GetRemainingTime();
            if (landingChange != null && landingChange["speedAfter"] != null)
            {
                // What a message computed from the unit after the command would have said (the defect the review found).
                float speedAfter = (float)landingChange["speedAfter"];
                string wrong = " (" + FeetText(spentSeconds * speedAfter) + " of movement spent; " + FeetText(Math.Max(0f, (float)landingChange["remainingSecondsAtReturn"]) * speedAfter) + " left this turn).";
                step["endingFromSpeedAfter"] = wrong;
                step["messageFromSpeedAfterWouldDiffer"] = wrong != ending;
            }
        }

        /// <summary>
        /// Test only: in the instant the product's command entry returns for the armed unit (the landing), halves the
        /// unit's base speed, as a fall in Grease slows it a moment later, and records the speed before and after and the
        /// turn's movement left at that instant. The key's message is written after this, in the same call.
        /// </summary>
        private static class LandingSpeedChange
        {
            private static UnitEntityData target;
            private static TurnController turn;
            private static JObject record;
            private static bool armed;

            public static void Arm(UnitEntityData unit, TurnController current, JObject into)
            {
                target = unit;
                turn = current;
                record = into;
                armed = true;
            }

            public static void Disarm() => armed = false;

            private static void After(UnitEntityData unit)
            {
                if (!armed || unit == null || unit != target) return;
                armed = false;
                try
                {
                    record["speedBefore"] = unit.CurrentSpeedMps;
                    record["remainingSecondsAtReturn"] = turn.GetRemainingTime();
                    int baseValue = unit.Stats.Speed.BaseValue;
                    record["baseSpeedBefore"] = baseValue;
                    unit.Stats.Speed.BaseValue = Math.Max(5, baseValue / 2);
                    record["baseSpeedAfter"] = unit.Stats.Speed.BaseValue;
                    record["speedAfter"] = unit.CurrentSpeedMps;
                    record["applied"] = true;
                }
                catch (Exception exception)
                {
                    record["error"] = exception.GetType().Name + ": " + exception.Message;
                }
            }
        }
    }
}
