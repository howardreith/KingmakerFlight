using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.MapObjectOvertip;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R17, owner item 3), `s16-gather`: in the capital tavern (its street door is a local
    /// exit to the city), the game's own exit command (its group command and per-unit transition moves, as the exit's
    /// overtip issues them) for a party of two Wings flyers near the indoor limit and a walker, out of combat on defaults.
    /// Cells: a move through the tavern's inner doorway (an ordinary doorway) triggers no gather; an exit cancelled by a new
    /// move while converging leaves everyone flying and nothing transitions; an exit carried out has the flyers descending
    /// while they converge (before everyone is gathered), the area changes once, and the party moves and takes off after.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestGather(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's exit group command and its per-unit transition moves; the game's ground move" };
            stages.Add(new JObject { ["label"] = "gather", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("gather", () => LandIfHeld(a, b)));
            var site = CeilingPoints.All.Single(p => p.Id == "TV6");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("gather setup: tavern loaded", false, record); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            var startPoint = new Vector3(site.X, site.Y, site.Z);
            if (Beneath(startPoint, site.Y, out RaycastHit startHit)) startPoint = startHit.point;
            yield return WorldStart(a, startPoint, "gather", false);
            var wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            // The second flyer: a recruited, directly controllable character (a companion can arrive not directly controllable
            // in the tavern); the companion walks.
            UnitEntityData walker = b;
            UnitEntityData recruit = null;
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Fighter", StringComparison.Ordinal) >= 0)
                ?? BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault();
            if (pregen != null) yield return RecruitBody(pregen, a, a.Position + a.View.transform.right * 1.5f, u => recruit = u, record, "flyer2");
            if (recruit != null) b = recruit;
            var wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            var transitions = UnityEngine.Object.FindObjectsOfType<AreaTransition>()
                .Where(t => t != null && t.gameObject.activeInHierarchy && t.AreaEnterPoint != null).ToList();
            record["exits"] = new JArray(transitions.Select(t => t.name + " -> " + t.AreaEnterPoint.Area?.name + " at " + t.transform.position.ToString("F1")).Cast<object>().ToArray());
            // A local exit (another area of the same kind, never the global map) within walking reach.
            // A local exit (never the world map): another area if there is one, else a transition within this one (the
            // tavern's stairs), which gathers the party the same way.
            AreaTransition exit = transitions
                .Where(t => t.AreaEnterPoint.Area != null && t.AreaEnterPoint.Area.name.IndexOf("GlobalMap", StringComparison.OrdinalIgnoreCase) < 0 && !AreaTransitionController.CanNotMove(t))
                .OrderBy(t => ReferenceEquals(t.AreaEnterPoint.Area, Game.Instance.CurrentlyLoadedArea) ? 1 : 0)
                .ThenBy(t => (t.transform.position - a.Position).sqrMagnitude).FirstOrDefault();
            record["exit"] = exit == null ? null : exit.name + " -> " + exit.AreaEnterPoint.Area.name;
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoffA");
            Outcome(b, "ascend", record, "takeoffB");
            yield return Seconds(1.5f);
            record["climbA"] = product.TrySetAltitude(a, 1.1f);
            record["climbB"] = product.TrySetAltitude(b, .9f);
            yield return Seconds(3f);
            // A second flyer only where the game lets the character be flown (in the capital tavern companions and recruits
            // are not directly controllable): recorded, not required.
            bool second = product.OwnedAltitude(b).HasValue;
            record["secondFlyer"] = second;
            bool setup = exit != null && walker != null && ReachedStep(a, 1.1f) && product.OwnedAltitude(walker) == null
                && !product.DestinationControls && !product.PilotEnabled;
            Check("gather setup: a Wings flyer at 1.1 m (and a second at 0.9 m where the game allows it) and a walker on defaults in the tavern, a local exit in reach", setup, record);
            if (!setup) yield break;
            Vector3 exitPoint = ObstacleAnalyzer.GetDeepNavmeshPoint(exit.transform.position, 1.5f);
            var party = new[] { a, b, walker };

            // 1 · Through the tavern's inner doorway into the common room (an ordinary doorway, no exit command): no gather.
            var ordinary = new JObject();
            record["ordinary"] = ordinary;
            int checks = (int?)product.Optional("ExitChecks") ?? 0, descents = (int?)product.Optional("ExitDescents") ?? 0;
            var room = CeilingPoints.All.Single(p => p.Id == "TV5");
            Vector3 near = new Vector3(room.X, room.Y, room.Z);
            if (Beneath(near, room.Y, out RaycastHit roomHit)) near = roomHit.point;
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(near, true);
            yield return Seconds(8f);
            ordinary["checks"] = ((int?)product.Optional("ExitChecks") ?? 0) - checks;
            ordinary["descents"] = ((int?)product.Optional("ExitDescents") ?? 0) - descents;
            ordinary["heights"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            ordinary["passage"] = (string)product.Optional("LastNativePassage");
            ordinary["through"] = (a.Position - near).To2D().magnitude;
            Check("gather ordinary: a move through an ordinary doorway starts no exit gather", (int)ordinary["checks"] == 0
                && (int)ordinary["descents"] == 0, ordinary);
            // Everyone back in the air for the exit cells, clear of the low doorway (no takeoff fits beside it).
            yield return WorldStart(a, startPoint, "gather-again", false);
            if (!product.OwnedAltitude(a).HasValue) Outcome(a, "ascend", ordinary, "retakeA");
            if (second && !product.OwnedAltitude(b).HasValue) Outcome(b, "ascend", ordinary, "retakeB");
            yield return Seconds(1.5f);
            product.TrySetAltitude(a, 1.1f);
            product.TrySetAltitude(b, .9f);
            yield return Seconds(2f);
            Vector3 toward = exitPoint - a.Position;
            toward.y = 0f;

            // 2 · An exit cancelled by a new move while the party converges: nothing transitions; everyone still flies.
            var cancelled = new JObject();
            record["cancelled"] = cancelled;
            var area = Game.Instance.CurrentlyLoadedArea;
            Vector3 back = ObstacleAnalyzer.GetNearestNode(a.Position - toward.normalized * 6f).clampedPosition;
            StartExit(exit, exitPoint);
            yield return Seconds(1f);
            cancelled["during"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(back, true);
            yield return Seconds(5f);
            cancelled["after"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            cancelled["sameArea"] = ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area);
            Check("gather cancelled: an exit cancelled by a new move while converging transitions nothing and leaves both flyers airborne",
                (bool)cancelled["sameArea"] && product.OwnedAltitude(a).HasValue && (!second || product.OwnedAltitude(b).HasValue), cancelled);
            yield return Seconds(1f);
            record["reclimbA"] = product.TrySetAltitude(a, 1.1f);
            record["reclimbB"] = product.TrySetAltitude(b, .9f);
            yield return Seconds(3f);

            // 3 · The exit carried out: descents start while converging, everyone low when the area changes, then movement.
            var carried = new JObject();
            record["carried"] = carried;
            checks = (int?)product.Optional("ExitChecks") ?? 0;
            descents = (int?)product.Optional("ExitDescents") ?? 0;
            int held = (int?)product.Optional("ExitsHeld") ?? 0;
            var samples = new JArray();
            carried["samples"] = samples;
            Vector3 beforeExit = a.Position;
            StartExit(exit, exitPoint);
            float lowWhileFar = -1f;
            for (float w = 0f; w < 25f && ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) && (a.Position - beforeExit).magnitude < 12f; w += .2f)
            {
                yield return Seconds(.2f);
                float far = party.Max(u => GeometryUtils.MechanicsDistance(u.Position, exit.transform.position));
                samples.Add(new JArray(Math.Round(far, 2), product.OwnedAltitude(a), product.OwnedAltitude(b)));
                // Low (or landed for a passage) before everyone is gathered (the game gathers within 6 m): the descent ran
                // while converging.
                if (far > 6.5f && (product.OwnedAltitude(a) ?? 0f) <= .51f && (!second || (product.OwnedAltitude(b) ?? 0f) <= .51f) && lowWhileFar < 0f) lowWhileFar = far;
            }
            carried["checks"] = ((int?)product.Optional("ExitChecks") ?? 0) - checks;
            carried["descents"] = ((int?)product.Optional("ExitDescents") ?? 0) - descents;
            carried["held"] = ((int?)product.Optional("ExitsHeld") ?? 0) - held;
            carried["lowWhileFar"] = lowWhileFar;
            carried["changedArea"] = !ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area);
            carried["transferred"] = (bool)carried["changedArea"] || (a.Position - beforeExit).magnitude >= 12f;
            yield return WaitFor("the destination area", 60, () => Game.Instance.CurrentlyLoadedArea != null && !LoadingProcess.Instance.IsLoadingInProcess
                && a.View != null && Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Default);
            yield return Seconds(2f);
            carried["area"] = Game.Instance.CurrentlyLoadedArea?.name;
            Vector3 start = a.Position;
            Select(a);
            Vector3 onward = ObstacleAnalyzer.GetNearestNode(a.Position + a.View.transform.forward * 3f).clampedPosition;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, onward, 0, false, false);
            yield return Seconds(3f);
            carried["movedAfter"] = (a.Position - start).To2D().magnitude;
            carried["takeoffAfter"] = Outcome(a, "ascend")?.Accepted;
            yield return Seconds(1.5f);
            carried["heightAfter"] = product.OwnedAltitude(a);
            Check("gather carried: the flyers descend while converging, the area changes once, and the party moves and takes off after it",
                (int)carried["descents"] + ((int?)product.Optional("ExitLandings") ?? 0) >= 1 && lowWhileFar > 0f && (bool)carried["transferred"] && (float)carried["movedAfter"] > 1f
                && (bool?)carried["takeoffAfter"] == true, carried);
            evidence.WriteJson("gather", record);
        }

        // The exit as the game's overtip starts it: a group command and a transition move for each member.
        private static void StartExit(AreaTransition exit, Vector3 point)
        {
            List<UnitEntityData> members = Game.Instance.Player.GetPartyCharactersForGroupCommand(exit.transform.position, true);
            var group = new AreaTransitionGroupCommand(members, exit);
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(point, ClickGroundHandler.GetDefaultDirection(exit.transform.position), false, true,
                BlueprintRoot.Instance.Formations.MinSpaceFactor, true,
                (unit, pos, speedLimit, orientation, delay, marker) => AreaTransitionController.RunUnitTransitionCommand(group, unit, pos, speedLimit));
        }
    }
}
