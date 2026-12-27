using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 (S17-4), `s17-pad-realtime-open`: the Sprint 16 real-time order ("realtime order" of `s16-realtime-open`) given
    /// with the controller. After the pad's exploration cells (entry, cursor, cancellation, forced close), turn-based mode is
    /// switched off and a fight starts against a passive opponent; with the flyer airborne in real-time combat, flight mode is
    /// opened with the held button, the left stick aims a floor point at least 3 m away, D-pad up adds 1 m and A confirms the
    /// displayed order. It is one order that flies to its point at its height, and the fight stays in real time.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PadRealTime(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "pad-realtime", ["record"] = record });
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("padRealtime", () =>
            {
                Game.Instance.IsPaused = false;
                turnBased.CurrentValue = turnBasedBefore;
            }));
            turnBased.CurrentValue = false;
            Focus(a);
            if (!product.OwnedAltitude(a).HasValue)
            {
                Outcome(a, "ascend", record, "takeoff");
                yield return Seconds(1.5f);
            }
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - AwayFromCamera(a) * 10f);
            if (enemy != null)
            {
                enemy.IsBrainActive = false;
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                RaiseHitPoints(b);
                StartCombat(enemy, a);
                yield return SecondsRealtime(2f);
                Game.Instance.IsPaused = false;
                yield return Seconds(1f);
            }
            record["inCombat"] = Game.Instance.Player.IsInCombat;
            record["turnBased"] = TurnBasedReady();
            float? h0 = product.OwnedAltitude(a);
            record["heightBefore"] = h0;
            bool ready = enemy != null && Game.Instance.Player.IsInCombat && !TurnBasedReady() && h0.HasValue;
            var order = new JObject();
            record["order"] = order;
            bool shown = false;
            if (ready)
            {
                // The pad aims for exactly one selected flyer (s17-s4d: no aim started in real-time combat): the flyer alone.
                Select(a);
                foreach (UnitEntityData other in Game.Instance.Player.Party)
                    if (other != a && other.View != null) Game.Instance.UI.SelectionManager.UnselectUnit(other);
                Focus(a);
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return Seconds(0.5f);
                order["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => (object)u.CharacterName).ToArray());
                order["pausedBefore"] = Game.Instance.IsPaused;
                order["inCombatBefore"] = Game.Instance.Player.IsInCombat;
                yield return VirtualPad.Hold(PadOpen, 0.75f);
                order["modeOpen"] = product.GamepadModeOpen;
                order["aimReady"] = product.AimReady;
                order["readout"] = new JArray(product.ReadoutLines());
                Vector3 start = a.Position;
                int orders = product.AimOrdersCommitted, moves = PadMoves.Count;
                yield return AimWithStick(a, 3f);
                yield return VirtualPad.Press(PadUp);
                yield return Frames(6);
                float[] goal = product.AimGround;
                float distance = PadDistance(a, goal), target = h0.Value + 1f;
                shown = product.GamepadModeOpen && product.AimAllowed && product.AimPreviewDrawn && product.AimSequenceName == "Diagonal"
                    && Math.Abs((product.AimTarget ?? -1f) - target) < 0.001f && distance > 2.5f;
                order["shown"] = shown;
                order["label"] = product.AimLabel;
                order["sequence"] = product.AimSequenceName;
                order["target"] = target;
                order["distance"] = distance;
                order["routePoints"] = product.AimRouteLinePoints;
                order["aimActive"] = product.AimActive;
                order["paused"] = Game.Instance.IsPaused;
                order["hint"] = PadLines();
                order["hit"] = goal == null ? null : new JArray(goal);
                yield return Seconds(0.4f);
                yield return VirtualPad.Press(PadOk);
                for (int i = 0; i < 60 && product.AimOrdersCommitted == orders; i++) yield return null;
                order["committed"] = product.AimOrdersCommitted - orders;
                for (int i = 0; i < 120 && (product.AimOrderMarker != null || product.AimLegCount > 0 || a.View.MovementAgent.IsReallyMoving); i++)
                {
                    yield return Seconds(0.1f);
                    if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                }
                yield return HeightSettled(a, 4f);
                order["complete"] = product.AimOrderMarker == null && product.AimLegCount == 0 && !a.View.MovementAgent.IsReallyMoving;
                order["travel"] = (a.Position - start).To2D().magnitude;
                order["error"] = goal == null ? -1f : PadDistance(a, goal);
                order["end"] = product.OwnedAltitude(a);
                order["reached"] = ReachedStep(a, target);
                order["commands"] = PadMoves.Count - moves;
                order["message"] = product.PlayerMessage;
                order["inCombat"] = Game.Instance.Player.IsInCombat;
                order["turnBased"] = TurnBasedReady();
                if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                yield return Frames(5);
                if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
            }
            CheckWhen(ready, "real-time combat with the flyer airborne",
                "pad realtime: in real-time combat a controller order (the stick's floor point 3 m or more away, 1 m up, confirmed with A on its displayed price) is one order that flies to its point at its height, and the fight stays in real time",
                () => shown && (int)order["committed"] == 1 && (bool)order["complete"] && (float)order["error"] >= 0f && (float)order["error"] < 0.3f
                    && (bool)order["reached"] && (int)order["commands"] > 0 && (bool)order["inCombat"] && !(bool)order["turnBased"], record);
            if (enemy != null) yield return EndCombatHere(enemy);
            turnBased.CurrentValue = turnBasedBefore;
        }
    }
}
