using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.View;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 (S17-3), `s17-disable-open`: step 3 of CONTROLS "When something looks stuck" in game. Disabling Flight in
    /// Unity Mod Manager (the product's own switch) lands every flyer and ends what Flight was doing; enabled again, Flight is
    /// active and a takeoff works. Under open sky with a Wings flyer and destination controls on: disabled while hovering
    /// idle, disabled during a flight order, and disabled during a real-time order while Flight paces the character's speed
    /// (the game's speed is given back), and disabled while a teleport arrival height is pinned (the pin is left behind by none).
    /// The maneuver lockout, which the same step names, has no cell here.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator QualifyDisable(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the product's enable switch; resolved game ground clicks with an injected pointer and floor point" };
            stages.Add(new JObject { ["label"] = "disable", ["record"] = record });
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("disable", () =>
            {
                AimInjector.Destination = null;
                Game.Instance.IsPaused = false;
                if (!product.Active) product.SetEnabled(true);
                LandIfHeld(a, b);
                product.SetDestinationControls(initialDestinations);
                turnBased.CurrentValue = turnBasedBefore;
            }));
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r);
            if (!sourced) { Check("disable setup: the flight source", false, record); yield break; }
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            StartDestinationInput();
            var input = new DestinationSample();
            AimInjector.Destination = input;
            Focus(a);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float Height() => a.Position.y - FloorAt(a.Position, GroundOf(a).y);

            // Disabled, then watched until the flyer stands on the floor; then enabled again.
            IEnumerator DisableAndWatch(JObject row)
            {
                Vector3 at = a.Position;
                row["heightAtDisable"] = Height();
                // The teleport aim's state at each step, read before the harness clears any input (R13-F2).
                row["teleportAtDisable"] = product.TeleportAimState;
                row["posAtDisable"] = new JArray(at.x, at.z);
                // S21 (C1): the order's own move and the speed override at the disable, by identity; every command identity seen
                // while disabled (an AI replacement marked), how that move ended, and the settlement after.
                var moveAtDisable = a.Commands.Move;
                row["moveAtDisable"] = CommandId(moveAtDisable) + (moveAtDisable?.AiAction != null ? " ai" : "") + (moveAtDisable?.CreatedByPlayer == true ? " player" : "");
                row["overrideAtDisable"] = a.View?.AgentASP?.MaxSpeedOverride ?? -1f;
                row["paceAtDisable"] = (string)product.Optional("LastPace");
                row["settlementBefore"] = (string)product.Optional("LastSettlement");
                var idsSeen = new JArray();
                row["commandIdsSeen"] = idsSeen;
                product.SetEnabled(false);
                yield return null;
                row["activeWhenDisabled"] = product.Active;
                row["teleportWhileDisabled"] = product.TeleportAimState;
                float landedAfter = -1f;
                var samples = new JArray();
                // The whole disabled interval, every 0.1 s: where the flyer is and every command it holds (R13-F2).
                var disabledPath = new JArray();
                var commandsSeen = new HashSet<string>();
                row["disabledPath"] = disabledPath;
                void Watch()
                {
                    if (disabledPath.Count < 300) disabledPath.Add(new JArray(Math.Round(a.Position.x, 3), Math.Round(a.Position.z, 3)));
                    foreach (var held in a.Commands.Raw.Where(x => x != null && !x.IsFinished))
                    {
                        commandsSeen.Add(held.GetType().Name);
                        string id = CommandId(held) + (held.AiAction != null ? " ai" : "") + (held.CreatedByPlayer ? " player" : "");
                        if (idsSeen.Count < 20 && !idsSeen.Any(x => (string)x == id)) idsSeen.Add(id);
                    }
                }
                for (float w = 0f; w < 10f; w += .1f)
                {
                    yield return Seconds(.1f);
                    Watch();
                    if (samples.Count < 100) samples.Add(Math.Round(Height(), 3));
                    if (landedAfter < 0f && Height() < .05f) landedAfter = w + .1f;
                    if (landedAfter >= 0f && w > landedAfter + 1f) break;
                }
                row["heights"] = samples;
                row["landedAfter"] = landedAfter;
                row["movedAfterDisable"] = (a.Position - at).To2D().magnitude;
                row["commandsAfter"] = new JArray(a.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name).Cast<object>().ToArray());
                row["speedOverrideAfter"] = a.View?.AgentASP?.MaxSpeedOverride ?? -1f;
                row["moveAtDisableEnded"] = moveAtDisable == null ? "none" : moveAtDisable.IsFinished ? moveAtDisable.Result.ToString() : "running";
                row["settlementAfter"] = (string)product.Optional("LastSettlement");
                Vector3 rest = a.Position;
                row["posAtRest"] = new JArray(rest.x, rest.z);
                for (int k = 0; k < 15; k++) { yield return Seconds(.1f); Watch(); }
                row["commandsSeen"] = new JArray(commandsSeen.Cast<object>().ToArray());
                row["commandTargets"] = new JArray(a.Commands.Raw.Where(c => c != null && !c.IsFinished)
                    .Select(c => c.GetType().Name + (c.TargetUnit != null ? " at " + c.TargetUnit.CharacterName : "")).Cast<object>().ToArray());
                row["movedWhileDisabled"] = (a.Position - rest).To2D().magnitude;
                row["legsWhileDisabled"] = product.AimLegCount;
                row["posEndDisabled"] = new JArray(a.Position.x, a.Position.z);
                row["teleportBeforeEnable"] = product.TeleportAimState;
                product.SetEnabled(true);
                yield return Seconds(1f);
                row["activeAfter"] = product.Active;
                row["teleportAfterEnable"] = product.TeleportAimState;
                row["heightAfterEnable"] = product.OwnedAltitude(a);
                Outcome(a, "ascend", row, "takeoffAfter");
                yield return Seconds(1.5f);
                row["takeoffAfterHeight"] = product.OwnedAltitude(a);
            }

            // 1 · Hovering idle at 1.5 m.
            var hover = new JObject();
            record["hover"] = hover;
            Outcome(a, "ascend", hover, "takeoff");
            yield return Seconds(1.5f);
            hover["climb"] = product.TrySetAltitude(a, 1.5f);
            yield return Seconds(2.5f);
            hover["ready"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < .02f;
            if ((bool)hover["ready"]) yield return DisableAndWatch(hover);
            CheckWhen((bool)hover["ready"], "a flyer hovering at 1.5 m",
                "disable hover: disabling Flight lands a hovering flyer where it is; enabled again, Flight is active and a takeoff works",
                () => !(bool)hover["activeWhenDisabled"] && (float)hover["landedAfter"] >= 0f && (float)hover["movedAfterDisable"] < .3f
                    && (float)hover["movedWhileDisabled"] < .05f && (bool)hover["activeAfter"] && hover["heightAfterEnable"].Type == JTokenType.Null
                    && ((float?)hover["takeoffAfterHeight"] ?? 0f) >= .45f, hover);

            // 2 · During a flight order (exploration): the order ends, the flyer lands where it is and nothing moves after.
            var order = new JObject();
            record["order"] = order;
            yield return Seconds(.5f);
            hover["climbAgain"] = product.TrySetAltitude(a, 1.5f);
            yield return Seconds(2.5f);
            Vector3 target = GroundOf(a) - right * 6f;
            yield return PlaytestRealTimeClick(a, target, order, input);
            Vector3 orderStart = a.Position;
            for (float w = 0f; w < 4f && (a.Position - orderStart).To2D().magnitude < 1f; w += .05f) yield return Seconds(.05f);
            order["movedBeforeDisable"] = (a.Position - orderStart).To2D().magnitude;
            order["legsBefore"] = product.AimLegCount;
            bool underway = (int)order["committed"] == 1 && (float)order["movedBeforeDisable"] >= 1f && product.AimLegCount > 0;
            order["underway"] = underway;
            if (underway) yield return DisableAndWatch(order);
            order["legsAfter"] = product.AimLegCount;
            order["toTarget"] = (a.Position - target).To2D().magnitude;
            CheckWhen(underway, "a flight order committed and under way (1 m flown)",
                "disable order: disabling Flight during a flight order ends it and lands the flyer near where it was; nothing of the order runs after",
                () => !(bool)order["activeWhenDisabled"] && (float)order["landedAfter"] >= 0f && (float)order["movedAfterDisable"] < 1f
                    && (float)order["movedWhileDisabled"] < .05f && (int)order["legsAfter"] == 0 && (float)order["toTarget"] > 1f
                    && (bool)order["activeAfter"], order);

            // 3 · Real-time combat, an order while Flight paces the character: disabling gives the game its speed back.
            var paced = new JObject();
            record["realtime"] = paced;
            if (turnBasedBefore) turnBased.CurrentValue = false;
            hover["climbRealtime"] = product.TrySetAltitude(a, 1.5f);
            yield return Seconds(2.5f);
            home = GroundOf(a);
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + forward * 8f);
            if (enemy != null)
            {
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                RaiseHitPoints(b);
                enemy.IsBrainActive = false;
                StartCombat(enemy, a);
                yield return SecondsRealtime(2f);
                Game.Instance.IsPaused = false;
                yield return Seconds(1f);
            }
            paced["inCombat"] = Game.Instance.Player.IsInCombat;
            paced["turnBased"] = TurnBasedReady();
            // Flight paces only an order that climbs on the way (s17-h11: a level order set no override): the CONTROLS example,
            // 2 m ahead and 4 m up by Ctrl and the pointer, as the pace cell gives it; Flight is disabled while it is paced.
            Vector3 p1 = GroundOf(a) - right * 2f;
            paced["orderPoint"] = new JArray(p1.x, p1.z);
            paced["enemyAt"] = enemy == null ? null : new JArray(enemy.Position.x, enemy.Position.z);
            if (Physics.Raycast(p1 + Vector3.up * 8f, Vector3.down, out RaycastHit p1Floor, 16f, NativeProbe.GroundMask)) p1 = p1Floor.point;
            float overrideSeen = -1f;
            if ((bool)paced["inCombat"] && !(bool)paced["turnBased"])
            {
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(p1);
                input.Ui = false;
                input.Ground = p1;
                input.X = screen.x;
                input.Y = screen.y;
                a.Commands.InterruptAll();
                yield return Frames(4);
                input.Ctrl = true;
                yield return Frames(3);
                float pixels = (5f + 60f * 4f) * Screen.height / 1080f;
                for (float moved = 0f; moved < pixels; moved += 8f)
                {
                    input.Y += Math.Min(8f, pixels - moved);
                    yield return null;
                }
                yield return Frames(4);
                paced["aimTarget"] = product.AimTarget;
                input.Ctrl = false;
                yield return Frames(3);
                int before = product.AimOrdersCommitted;
                Game.Instance.IsPaused = false;
                Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler>().OnClick(null, p1, 0, false, false);
                for (float w = 0f; w < 4f && overrideSeen <= 0f; w += Time.unscaledDeltaTime)
                {
                    yield return null;
                    if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                    if (product.AimOrdersCommitted > before && a.View?.AgentASP?.IsReallyMoving == true) overrideSeen = a.View.AgentASP.MaxSpeedOverride ?? -1f;
                }
                paced["committed"] = product.AimOrdersCommitted - before;
                paced["lastPace"] = (string)product.Optional("LastPace");
            }
            paced["speedOverrideBefore"] = overrideSeen;
            bool pacing = paced["committed"] != null && (int)paced["committed"] == 1 && overrideSeen > 0f && product.AimLegCount > 0;
            paced["pacing"] = pacing;
            if (pacing) yield return DisableAndWatch(paced);
            CheckWhen(pacing, "real-time combat and an order Flight paces (the game's speed overridden)",
                "disable realtime: disabling Flight during a paced real-time order gives the game its speed back and lands the flyer",
                () => Judged(paced, DisableVerdicts.PacedOrder(RecoveryOf(paced), overrideSeen, (float)paced["speedOverrideAfter"],
                    XZOf(paced["orderPoint"]), XZOf(paced["posAtDisable"]), ((JArray)paced["disabledPath"]).Select(XZOf).ToList(),
                    (int)paced["legsWhileDisabled"], ((JArray)paced["commandsSeen"]).Select(c => (string)c))), paced);
            // Codex R1-F5 (S21): the identities decide: the order's own move ended at the disable and never seen again; anything held
            // afterwards is an AI decision's; no speed override and no Flight leg left.
            CheckWhen(pacing, "real-time combat and an order Flight paces (the game's speed overridden)",
                "disable realtime identity: the paced order's own move ends at the disable and is not seen again, anything after is the AI's, and no speed override or Flight leg is left",
                () =>
                {
                    string move = ((string)paced["moveAtDisable"] ?? "").Split(' ')[0];
                    var seen = ((JArray)paced["commandIdsSeen"] ?? new JArray()).Select(x => (string)x).ToList();
                    return move.StartsWith("UnitMoveTo#", StringComparison.Ordinal) && ((string)paced["moveAtDisable"]).EndsWith(" player", StringComparison.Ordinal)
                        && (string)paced["moveAtDisableEnded"] != "running" && !seen.Any(x => x.StartsWith(move + " ", StringComparison.Ordinal) || x == move)
                        && seen.All(x => x.Contains(" ai")) && (float)paced["speedOverrideAfter"] < 0f && (int)paced["legsWhileDisabled"] == 0;
                }, paced);
            if (enemy != null) yield return EndCombatHere(enemy);
            turnBased.CurrentValue = turnBasedBefore;

            // 4 · S17-3, the teleport pin: a Dimension Door arrival height pinned while the flyer aims it. Disabling Flight lands the
            // flyer and leaves no pin; enabled again (and airborne again), an unpinned cast arrives at the flyer's height then, not
            // at the pinned one (the stale pin of 53cecb5).
            var pinned = new JObject();
            record["teleportPin"] = pinned;
            yield return Seconds(1f);
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend", pinned, "takeoff");
                yield return Seconds(1.5f);
            }
            pinned["climb"] = product.TrySetAltitude(a, 1.5f);
            yield return Seconds(2.5f);
            var door = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .Where(x => x.GetComponent<AbilityCustomDimensionDoor>() != null)
                .OrderBy(x => x.name == "DimensionDoorCasterOnly" ? 0 : x.name == "DimensionDoor" ? 1 : 2).FirstOrDefault();
            var doorFact = door == null ? null : a.Descriptor.AddFact(door) as Ability;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("teleport pin", () =>
            {
                EventBus.Unsubscribe(counter);
                product.ClearRawInput();
                try { Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { }
            }));
            // A walkable floor point 3 m from the flyer on its own floor, nothing between at chest height.
            Vector3 from = GroundOf(a);
            Vector3? pinPoint = null;
            for (int k = 0; k < 16 && !pinPoint.HasValue; k++)
            {
                Vector3 probe = from + Quaternion.Euler(0f, k * 22.5f, 0f) * Vector3.forward * 3f;
                if (!Physics.Raycast(probe + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 16f, NativeProbe.GroundMask)) continue;
                var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                if (node.node == null || !node.node.Walkable || (node.clampedPosition - hit.point).magnitude > .2f || Mathf.Abs(hit.point.y - from.y) > .3f) continue;
                if (Physics.Linecast(from + Vector3.up * 1f, hit.point + Vector3.up * 1f, NativeProbe.GroundMask)) continue;
                pinPoint = hit.point;
            }
            pinned["found"] = pinPoint.HasValue && doorFact != null && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 1.5f) < .02f;
            float pin = -1f;
            if ((bool)pinned["found"])
            {
                Focus(a);
                yield return Frames(4);
                bool injecting = AimInjector.Running;
                AimInjector.Running = false;
                yield return Frames(2);
                Game.Instance.SelectedAbilityHandler.SetAbility(doorFact.Data);
                yield return RawTeleportPin(pinPoint.Value, 240f, pinned);
                pin = PinHeight((string)pinned["pinnedState"]) ?? -1f;
                pinned["pin"] = pin;
                if (pin > 2f)
                {
                    yield return DisableAndWatch(pinned);
                    product.ClearRawInput();
                    try { Game.Instance.SelectedAbilityHandler.DropAbility(); Game.Instance.ClickEventsController.ClearPointerMode(); } catch (Exception) { }
                    yield return Frames(4);
                    pinned["stateAfterEnable"] = product.TeleportAimState;
                    pinned["heightBeforeCast"] = product.OwnedAltitude(a);
                    var cast = new JObject();
                    pinned["cast"] = cast;
                    if (product.OwnedAltitude(a).HasValue) yield return PlaytestBlink(a, doorFact.Data, pinPoint.Value, counter, cast);
                }
                AimInjector.Running = injecting;
            }
            bool pinShown = (bool)pinned["found"] && pin > 2f && DisableVerdicts.Pinned((string)pinned["pinnedState"]);
            CheckWhen(pinShown, "a Dimension Door arrival height pinned above the flyer while it aims",
                "disable teleport pin: disabling Flight while a teleport arrival height is pinned lands the flyer and leaves no pin; enabled again, an unpinned cast arrives at the flyer's height then",
                () => Judged(pinned, DisableVerdicts.TeleportPin(RecoveryOf(pinned), (string)pinned["teleportAtDisable"], pin,
                    (string)pinned["teleportWhileDisabled"], (string)pinned["teleportAfterEnable"], (float?)pinned["heightBeforeCast"],
                    pinned["cast"] is JObject cj ? new DisableVerdicts.Cast { Casts = (int?)cj["casts"] ?? 0, Result = (string)cj["result"],
                        Offset = (float?)cj["offset"] ?? float.NaN, AboveFloor = (float?)cj["aboveFloor"] ?? float.NaN, Owned = (float?)cj["owned"] } : null)), pinned);
        }

        private static float[] XZOf(JToken t) => t is JArray v && v.Count == 2 ? new[] { (float)v[0], (float)v[1] } : null;

        // DisableAndWatch's record as the rule reads it.
        private static DisableVerdicts.Recovery RecoveryOf(JObject row) => new DisableVerdicts.Recovery
        {
            ActiveWhenDisabled = (bool?)row["activeWhenDisabled"] ?? true, ActiveAfter = (bool?)row["activeAfter"] ?? false,
            LandedAfter = (float?)row["landedAfter"] ?? -1f, MovedWhileDisabled = (float?)row["movedWhileDisabled"] ?? 9f,
            TakeoffAccepted = (bool?)row["takeoffAfter"]?["accepted"] ?? false, TakeoffHeight = (float?)row["takeoffAfterHeight"],
        };

        // The rule's problems kept in the record; true when there are none.
        private static bool Judged(JObject row, List<string> problems)
        {
            row["verdictProblems"] = new JArray(problems.Cast<object>().ToArray());
            return problems.Count == 0;
        }
    }
}
