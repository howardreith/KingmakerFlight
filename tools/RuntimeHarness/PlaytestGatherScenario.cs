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
using Kingmaker.UnitLogic.Commands.Base;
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
            // S17: a takeoff still pending here never completed in the final S16 matrix (run 20261224T062658Z), so the exit
            // cells ran grounded: waited for, asked once more, and reported as the exit cells' precondition.
            for (int attempt = 0; attempt < 2 && !(product.OwnedAltitude(a).HasValue && (!second || product.OwnedAltitude(b).HasValue)); attempt++)
            {
                for (float w = 0f; w < 4f && !(product.OwnedAltitude(a).HasValue && (!second || product.OwnedAltitude(b).HasValue)); w += .1f) yield return Seconds(.1f);
                if (!product.OwnedAltitude(a).HasValue) Outcome(a, "ascend", ordinary, "retakeA" + (attempt + 2));
                if (second && !product.OwnedAltitude(b).HasValue) Outcome(b, "ascend", ordinary, "retakeB" + (attempt + 2));
            }
            yield return Seconds(1.5f);
            product.TrySetAltitude(a, 1.1f);
            product.TrySetAltitude(b, .9f);
            yield return Seconds(2f);
            bool aloft = product.OwnedAltitude(a).HasValue && (!second || product.OwnedAltitude(b).HasValue);
            record["aloftForExit"] = aloft;
            Check("gather exit setup: every flyer airborne before the exit cells", aloft, record);
            Vector3 toward = exitPoint - a.Position;
            toward.y = 0f;

            // 2 · An exit cancelled by a new move while the party converges: nothing transitions; everyone still flies.
            var cancelled = new JObject();
            record["cancelled"] = cancelled;
            var area = Game.Instance.CurrentlyLoadedArea;
            Vector3 back = ObstacleAnalyzer.GetNearestNode(a.Position - toward.normalized * 6f).clampedPosition;
            int cancelChecks = (int?)product.Optional("ExitChecks") ?? 0;
            yield return StartExitAsPlayer(exit, exitPoint, cancelled);
            // s17-h7 (20261225T111339Z): both flyers had landed by 1 s after the exit order. The cancel is given as soon as Flight
            // has asked about the exit (at most 1 s).
            float askedAfter = 0f;
            for (; askedAfter < 1f && ((int?)product.Optional("ExitChecks") ?? 0) == cancelChecks; askedAfter += .05f) yield return Seconds(.05f);
            yield return Frames(2);
            cancelled["cancelAfter"] = askedAfter;
            cancelled["exitAsked"] = ((int?)product.Optional("ExitChecks") ?? 0) - cancelChecks;
            cancelled["during"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(back, true);
            yield return Seconds(5f);
            cancelled["after"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            cancelled["sameArea"] = ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area);
            // R37/R40 (s17-l 20261224T173858Z): both flyers had landed within 1 s of the exit order, before the cancel: that cell's
            // precondition (still converging in the air when cancelled) is named, not judged.
            JArray during = (JArray)cancelled["during"];
            bool convergingAloft = during[0].Type != JTokenType.Null && (!second || during[1].Type != JTokenType.Null);
            CheckWhen(convergingAloft && (string)cancelled["exitClick"] == "player", "the exit clicked through the game's own pointer (R2-F8) and the flyers still airborne when the cancel is given (as Flight asks about the exit, at most 1 s after the order)",
                "gather cancelled: an exit cancelled by a new move while converging transitions nothing and leaves both flyers airborne",
                () => (int)cancelled["exitAsked"] >= 1 && (bool)cancelled["sameArea"] && product.OwnedAltitude(a).HasValue && (!second || product.OwnedAltitude(b).HasValue), cancelled);
            yield return Seconds(1f);
            // s17-h7: after a landing the climb was refused ("the unit is not airborne"); a takeoff comes first.
            yield return Reclimb(a, 1.1f, record, "reclimbA");
            if (second) yield return Reclimb(b, .9f, record, "reclimbB");
            yield return Seconds(1f);

            // 3 · The exit carried out: descents start while converging, everyone low when the area changes, then movement.
            var carried = new JObject();
            record["carried"] = carried;
            checks = (int?)product.Optional("ExitChecks") ?? 0;
            descents = (int?)product.Optional("ExitDescents") ?? 0;
            int landingsBefore = (int?)product.Optional("ExitLandings") ?? 0;
            int held = (int?)product.Optional("ExitsHeld") ?? 0;
            carried["highBefore"] = ReachedStep(a, 1.1f);
            var samples = new JArray();
            carried["samples"] = samples;
            Vector3 beforeExit = a.Position;
            yield return StartExitAsPlayer(exit, exitPoint, carried);
            float lowWhileFar = -1f;
            for (float w = 0f; w < 25f && ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) && (a.Position - beforeExit).magnitude < 12f; w += .2f)
            {
                yield return Seconds(.2f);
                float far = party.Max(u => GeometryUtils.MechanicsDistance(u.Position, exit.transform.position));
                samples.Add(new JArray(Math.Round(far, 2), product.OwnedAltitude(a), product.OwnedAltitude(b)));
                // Low (or landed for a passage) before everyone is gathered (the game gathers within 6 m): the descent ran
                // while converging.
                if (far > 6.5f && (product.OwnedAltitude(a) ?? 9f) <= .51f && (!second || (product.OwnedAltitude(b) ?? 9f) <= .51f) && lowWhileFar < 0f) lowWhileFar = far;
            }
            carried["checks"] = ((int?)product.Optional("ExitChecks") ?? 0) - checks;
            carried["descents"] = ((int?)product.Optional("ExitDescents") ?? 0) - descents;
            carried["held"] = ((int?)product.Optional("ExitsHeld") ?? 0) - held;
            carried["lowWhileFar"] = lowWhileFar;
            carried["changedArea"] = !ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area);
            carried["transferred"] = (bool)carried["changedArea"] || (a.Position - beforeExit).magnitude >= 12f;
            carried["landings"] = ((int?)product.Optional("ExitLandings") ?? 0) - landingsBefore;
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
            CheckWhen((bool)carried["highBefore"] && (string)carried["exitClick"] == "player", "the exit clicked through the game's own pointer (R2-F8) and the flyers airborne before the exit order",
                "gather carried: the flyers descend while converging, the area changes once, and the party moves and takes off after it", () =>
                (bool)carried["highBefore"] && (int)carried["descents"] + (int)carried["landings"] >= 1 && lowWhileFar > 0f && (bool)carried["transferred"] && (float)carried["movedAfter"] > 1f
                && (bool?)carried["takeoffAfter"] == true, carried);
            evidence.WriteJson("gather", record);
        }

        // Pro review R27, `s16-gather-open`: the exit gather where the approach can be flown, at the outdoor area's exit to the
        // world map under open sky: two Wings flyers (1.5 m and 1.2 m) and a recruited walker on defaults, out of combat. An
        // ordinary move toward the exit (no exit command) starts no gather; an exit cancelled by a new move while converging
        // transitions nothing and keeps both flyers up; the exit carried out has the flyers descending while they converge,
        // their walk to the exit kept, and the area changes once.
        private IEnumerator PlaytestGatherOpen(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's exit group command and its per-unit transition moves; the game's ground move" };
            stages.Add(new JObject { ["label"] = "gather-open", ["record"] = record });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("gather open", () => LandIfHeld(a, b)));
            var transitions = UnityEngine.Object.FindObjectsOfType<AreaTransition>()
                .Where(t => t != null && t.gameObject.activeInHierarchy && t.AreaEnterPoint != null).ToList();
            record["exits"] = new JArray(transitions.Select(t => t.name + " -> " + t.AreaEnterPoint.Area?.name + " at " + t.transform.position.ToString("F1")).Cast<object>().ToArray());
            AreaTransition exit = transitions.Where(t => !AreaTransitionController.CanNotMove(t))
                .OrderBy(t => (t.transform.position - a.Position).sqrMagnitude).FirstOrDefault();
            record["exit"] = exit == null ? null : exit.name + " -> " + exit.AreaEnterPoint.Area?.name;
            if (exit == null) { Check("gather open setup: an exit in this area", false, record); yield break; }
            Vector3 exitPoint = ObstacleAnalyzer.GetDeepNavmeshPoint(exit.transform.position, 1.5f);
            // A start 14 m from the exit under open sky (nothing overhead within 12 m), the approach walkable.
            Vector3? start = null;
            for (int k = 0; k < 48 && !start.HasValue; k++)
            {
                Vector3 probe = exitPoint + Quaternion.Euler(0f, k * 7.5f, 0f) * Vector3.forward * (k % 2 == 0 ? 14f : 12f);
                var node = ObstacleAnalyzer.GetNearestNode(probe);
                if (node.node == null || !node.node.Walkable || (node.clampedPosition - probe).To2D().magnitude > 1f) continue;
                Vector3 p = node.clampedPosition;
                if (Physics.Raycast(p + Vector3.up * .5f, Vector3.up, 12f, NativeProbe.GroundMask)) continue;
                // Room for the three around the start (a takeoff needs clearance on every side).
                if (Physics.CheckSphere(p + Vector3.up * 1.6f, 2f, NativeProbe.GroundMask)) continue;
                bool sky = true;
                for (float f = .2f; f < 1f && sky; f += .2f)
                    sky = !Physics.Raycast(Vector3.Lerp(p, exitPoint, f) + Vector3.up * .5f, Vector3.up, 12f, NativeProbe.GroundMask);
                // S20 (s20-2: the second flyer's ordinary move landed for a pine 0.76 m along it): each member's own lane to the exit
                // (the start and 1.5 m either side) clear of obstacles from 0.9 m to 2.7 m above the ground.
                for (float side = -1.5f; side <= 1.5f && sky; side += 1.5f)
                    for (float f = 0f; f <= 1f && sky; f += .1f)
                    {
                        Vector3 lane = ObstacleAnalyzer.GetNearestNode(Vector3.Lerp(p, exitPoint, f) + Vector3.right * side).clampedPosition;
                        sky = !Physics.CheckSphere(lane + Vector3.up * 1.8f, .9f, NativeProbe.GroundMask);
                    }
                if (sky) start = p;
            }
            record["start"] = start.HasValue ? start.Value.ToString("F2") : null;
            if (!start.HasValue) { Check("gather open setup: an exit in this area approached under open sky", false, record); yield break; }
            UnitEntityData walker = null;
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Fighter", StringComparison.Ordinal) >= 0)
                ?? BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault();
            if (pregen != null) yield return RecruitBody(pregen, a, start.Value + Vector3.right * 2f, u => walker = u, record, "walker");
            var party = new[] { a, b, walker };
            void Place()
            {
                a.Position = start.Value;
                b.Position = ObstacleAnalyzer.GetNearestNode(start.Value + Vector3.right * 1.5f).clampedPosition;
                if (walker != null) walker.Position = ObstacleAnalyzer.GetNearestNode(start.Value - Vector3.right * 1.5f).clampedPosition;
            }
            LandIfHeld(a, b);
            yield return Seconds(1f);
            Place();
            var wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            var wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            product.SetPilot(false);
            product.SetDestinationControls(false);
            Select(a);
            Focus(a);
            yield return Seconds(.8f);
            var raises = new JArray();
            record["raises"] = raises;
            IEnumerator Raise()
            {
                for (int attempt = 0; attempt < 2 && !(ReachedStep(a, 1.5f) && ReachedStep(b, 1.2f)); attempt++)
                {
                    var row = new JObject();
                    raises.Add(row);
                    foreach (var pair in new[] { new { U = a, H = 1.5f, K = "a" }, new { U = b, H = 1.2f, K = "b" } })
                    {
                        row[pair.K + "Controllable"] = pair.U.IsDirectlyControllable;
                        row[pair.K + "Source"] = product.ActiveFlightSource(pair.U);
                        if (!product.OwnedAltitude(pair.U).HasValue)
                        {
                            Select(pair.U);
                            var up = Outcome(pair.U, "ascend");
                            row[pair.K + "Takeoff"] = up?.Refusal ?? up?.Text;
                        }
                    }
                    yield return Seconds(1.5f);
                    row["aSet"] = product.TrySetAltitude(a, 1.5f);
                    row["bSet"] = product.TrySetAltitude(b, 1.2f);
                    yield return Seconds(3f);
                    row["heights"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
                }
                Select(a);
            }
            yield return Raise();
            bool setup = walker != null && ReachedStep(a, 1.5f) && ReachedStep(b, 1.2f) && !product.OwnedAltitude(walker).HasValue;
            Check("gather open setup: two Wings flyers (1.5 m, 1.2 m) and a walker on defaults, 14 m from the area's exit under open sky", setup, record);
            if (!setup) yield break;
            var area = Game.Instance.CurrentlyLoadedArea;
            Vector3 toward = exitPoint - start.Value;
            toward.y = 0f;

            // 1 · An ordinary move toward the exit (no exit command): no gather.
            var ordinary = new JObject();
            record["ordinary"] = ordinary;
            int checks = (int?)product.Optional("ExitChecks") ?? 0, descents = (int?)product.Optional("ExitDescents") ?? 0;
            int passages = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0);
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(ObstacleAnalyzer.GetNearestNode(start.Value + toward.normalized * 6f).clampedPosition, true);
            yield return Seconds(5f);
            ordinary["checks"] = ((int?)product.Optional("ExitChecks") ?? 0) - checks;
            ordinary["descents"] = ((int?)product.Optional("ExitDescents") ?? 0) - descents;
            ordinary["heights"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            // S20 (s20-1 20261229T161622Z: the second flyer had come down): why, from Flight's own readings.
            ordinary["message"] = product.PlayerMessage;
            ordinary["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
            ordinary["recheckRefusal"] = (string)product.Optional("LastRecheckRefusal");
            ordinary["combatLog"] = new JArray(((product.Optional("CombatLogRecent") as string[]) ?? new string[0]).Cast<object>().ToArray());
            ordinary["carrier"] = new JArray(a.FlyHeight, b.FlyHeight);
            // s20-3/s20-4: on this site a pine (layer 14, outside the ground mask the site search uses; with it the search picks a
            // start where the second flyer cannot take off) can stand on a member's formation line, and Flight's low-passage rule
            // then lowers or lands that flyer. The ordinary move's precondition is a line clear of obstacles: a passage hold during
            // it leaves the cell not shown (recorded), the outcome unchanged.
            ordinary["passageHolds"] = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0) - passages;
            CheckWhen((int)ordinary["passageHolds"] == 0, "an ordinary move whose members' lines are clear of obstacles (no low-passage hold during it)",
                "gather ordinary: an ordinary move toward the exit starts no exit gather and leaves the flyers at their heights", () =>
                (int)ordinary["checks"] == 0 && (int)ordinary["descents"] == 0 && ReachedStep(a, 1.5f) && ReachedStep(b, 1.2f), ordinary);

            // 2 · An exit cancelled by a new move while converging: nothing transitions, both flyers stay up.
            var cancelled = new JObject();
            record["cancelled"] = cancelled;
            // S20 (s20-2 20261229T163456Z): landed before being placed again; a scripted position write on an airborne flyer left
            // Flight unable to verify its floor ("cannot verify the supporting floor here") and the climb back refused.
            LandIfHeld(a, b);
            yield return Seconds(1f);
            Place();
            yield return Seconds(1f);
            yield return Raise();
            int openChecks = (int?)product.Optional("ExitChecks") ?? 0;
            yield return StartExitAsPlayer(exit, exitPoint, cancelled);
            yield return Seconds(1.2f);
            cancelled["exitAsked"] = ((int?)product.Optional("ExitChecks") ?? 0) - openChecks;
            cancelled["during"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            cancelled["walkingDuring"] = new JArray(party.Select(u => u == null ? "none" : string.Join(",", u.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name).ToArray())).Cast<object>().ToArray());
            int cancelPassages = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0);
            Game.Instance.UI.SelectionManager.SelectAll();
            ClickGroundHandler.MoveSelectedUnitsToPoint(ObstacleAnalyzer.GetNearestNode(a.Position - toward.normalized * 4f).clampedPosition, true);
            yield return Seconds(4f);
            cancelled["passageHolds"] = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0) - cancelPassages;
            cancelled["after"] = new JArray(product.OwnedAltitude(a), product.OwnedAltitude(b));
            cancelled["sameArea"] = ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area);
            bool openStillAloft = product.OwnedAltitude(a).HasValue && product.OwnedAltitude(b).HasValue;
            // s20-6 (CotW): as for the ordinary move, a low-passage hold during the cancelling move (the pine) leaves it not shown.
            CheckWhen((string)cancelled["exitClick"] == "player" && (int)cancelled["passageHolds"] == 0,
                "the exit clicked through the game's own pointer (R2-F8; s20: on its overtip), the cancelling move clear of obstacles (no low-passage hold)",
                "gather cancelled: an exit cancelled by a new move while converging transitions nothing and leaves both flyers airborne",
                () => (int)cancelled["exitAsked"] >= 1 && (bool)cancelled["sameArea"] && openStillAloft, cancelled);

            // 3 · The exit carried out: both flyers low before everyone is gathered, their walk to the exit kept, one change.
            var carried = new JObject();
            record["carried"] = carried;
            // S20 (s20-2 20261229T163456Z): landed before being placed again; a scripted position write on an airborne flyer left
            // Flight unable to verify its floor ("cannot verify the supporting floor here") and the climb back refused.
            LandIfHeld(a, b);
            yield return Seconds(1f);
            Place();
            yield return Seconds(1f);
            yield return Raise();
            checks = (int?)product.Optional("ExitChecks") ?? 0;
            descents = (int?)product.Optional("ExitDescents") ?? 0;
            int landings = (int?)product.Optional("ExitLandings") ?? 0;
            var samples = new JArray();
            carried["samples"] = samples;
            // R47: the exit clicked as a player clicks it, through the game's own pointer, where the pointer finds it.
            yield return StartExitAsPlayer(exit, exitPoint, carried);
            float lowWhileFar = -1f;
            bool walkKept = true;
            // s20-7 (20261229T181052Z): the game ends a member's UnitAreaTransition with Success once it is within its 4 m approach
            // radius of its own slot, which can lie more than 3 m from the exit point; a walk counts as lost only when it ended
            // otherwise (each flyer's last transition command and how it ended are recorded).
            var lastWalk = new Dictionary<UnitEntityData, UnitCommand>();
            var walkEnds = new JObject();
            carried["walkEnds"] = walkEnds;
            // Codex R1-F9: every member (the walker too) followed to its own outcome; each flyer's own low reading while far.
            var members = new[] { a, b, walker }.Where(u => u != null).ToArray();
            var lastFar = new Dictionary<UnitEntityData, float>();
            // s20-9: the transition itself interrupts every member's walk, so each member's state is taken at the last sample
            // before the area changed (walking, or how its walk had ended by then).
            var lastState = new Dictionary<UnitEntityData, string>();
            var lowFar = new Dictionary<UnitEntityData, bool> { [a] = false, [b] = false };
            int exitLandings = (int?)product.Optional("ExitLandings") ?? 0;
            for (float w = 0f; w < 30f && ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) && !LoadingProcess.Instance.IsLoadingInProcess
                && Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Default; w += .2f)
            {
                // s20-10: each member's distance and walk state every frame (the game tests its 6 m gather every tick; a 0.2 s sample
                // read a member at 6.3 m just before the change); the other readings every 0.2 s.
                for (float t0 = Time.time; Time.time - t0 < .2f && ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) && !LoadingProcess.Instance.IsLoadingInProcess; )
                {
                    yield return null;
                    if (!ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) || LoadingProcess.Instance.IsLoadingInProcess) break;
                    foreach (var u in members)
                    {
                        if (u.View == null) continue;
                        var now = u.Commands.Raw.FirstOrDefault(c => c is UnitAreaTransition && !c.IsFinished);
                        if (now == null && !lastWalk.ContainsKey(u)) continue;
                        if (now != null && !lastWalk.ContainsKey(u)) lastWalk[u] = now;
                        lastFar[u] = GeometryUtils.MechanicsDistance(u.Position, exit.transform.position);
                        var known = now ?? lastWalk[u];
                        lastState[u] = now != null ? "walking" : known.IsFinished ? (known.Result == UnitCommand.ResultType.Success ? "success" : "ended " + known.Result) : "walking";
                    }
                }
                if (!ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) || LoadingProcess.Instance.IsLoadingInProcess) break;
                float far = party.Max(u => GeometryUtils.MechanicsDistance(u.Position, exit.transform.position));
                bool aWalks = a.Commands.Raw.Any(c => c is UnitAreaTransition && !c.IsFinished), bWalks = b.Commands.Raw.Any(c => c is UnitAreaTransition && !c.IsFinished);
                samples.Add(new JArray(Math.Round(far, 2), product.OwnedAltitude(a), product.OwnedAltitude(b), aWalks, bWalks));
                foreach (var u in members)
                {
                    lastFar[u] = GeometryUtils.MechanicsDistance(u.Position, exit.transform.position);
                    if (u != walker && far > 6.5f)
                    {
                        float? h = product.OwnedAltitude(u);
                        if (h.HasValue ? h.Value <= .51f : ((int?)product.Optional("ExitLandings") ?? 0) > exitLandings) lowFar[u] = true;
                    }
                    var walking = u.Commands.Raw.FirstOrDefault(c => c is UnitAreaTransition && !c.IsFinished);
                    if (walking != null && lastWalk.TryGetValue(u, out UnitCommand previous) && !ReferenceEquals(previous, walking))
                        walkEnds[u.UniqueId + " replaced"] = "a new transition command replaced the first";
                    if (walking != null) lastWalk[u] = walking;
                    else if (lastWalk.TryGetValue(u, out UnitCommand ended) && ended.IsFinished && walkEnds[u.UniqueId] == null)
                    {
                        walkEnds[u.UniqueId] = ended.Result + " at " + Math.Round(far, 2) + " m (party), " + Math.Round((u.Position - exitPoint).To2D().magnitude, 2) + " m from the exit";
                        if (ended.Result != UnitCommand.ResultType.Success) walkKept = false;
                    }
                    lastState[u] = walking != null ? "walking" : lastWalk.TryGetValue(u, out UnitCommand seen) && seen.IsFinished
                        ? (seen.Result == UnitCommand.ResultType.Success ? "success" : "ended " + seen.Result) : "unobserved";
                }
                if (far > 6.5f && (product.OwnedAltitude(a) ?? 0f) <= .51f && (product.OwnedAltitude(b) ?? 0f) <= .51f && lowWhileFar < 0f) lowWhileFar = far;
            }
            carried["checks"] = ((int?)product.Optional("ExitChecks") ?? 0) - checks;
            carried["descents"] = ((int?)product.Optional("ExitDescents") ?? 0) - descents;
            carried["landings"] = ((int?)product.Optional("ExitLandings") ?? 0) - landings;
            carried["lowWhileFar"] = lowWhileFar;
            // Each member's outcome: its walk ended in Success, or was still walking within the gather's 6 m when the area changed;
            // a member never seen walking, or replaced, is unobserved (the cell not shown).
            var outcomes = new JObject();
            carried["memberOutcomes"] = outcomes;
            bool observed = true;
            foreach (var u in members)
            {
                string outcome;
                string state = lastState.TryGetValue(u, out string st) ? st : "unobserved";
                if (state == "unobserved" || walkEnds[u.UniqueId + " replaced"] != null) { outcome = "unobserved"; observed = false; }
                else if (state != "walking") outcome = state;
                else outcome = lastFar.TryGetValue(u, out float d) && d <= 6f ? "walking within 6 m at the change" : "walking farther than 6 m at the change";
                outcomes[u.UniqueId] = outcome;
                if (outcome != "success" && outcome != "walking within 6 m at the change") walkKept = false;
            }
            carried["observed"] = observed;
            carried["lowFar"] = new JArray(lowFar[a], lowFar[b]);
            carried["walkKept"] = walkKept;
            yield return Seconds(3f);
            carried["mode"] = Game.Instance.CurrentMode.ToString();
            carried["changedArea"] = !ReferenceEquals(Game.Instance.CurrentlyLoadedArea, area) || LoadingProcess.Instance.IsLoadingInProcess
                || Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.GlobalMap;
            // R2-F8: a player-facing reading only from a pointer click; the direct start is a labelled control, recorded.
            CheckWhen((string)carried["exitClick"] == "player" && observed, "the exit clicked on its overtip and every member's transition walk observed",
                "gather carried: the flyers descend while converging on the exit, their walk to it kept, and the area changes once",
                () => (int)carried["descents"] >= 2 && lowWhileFar > 0f && lowFar[a] && lowFar[b] && walkKept && (bool)carried["changedArea"], carried);
            evidence.WriteJson("gather-open", record);
        }

        // R47: the whole party selected and the exit clicked through the game's own pointer, as a player does; where the game's
        // hit test does not find the exit under the pointer, the scripted start below, and why.
        private IEnumerator StartExitAsPlayer(AreaTransition exit, Vector3 point, JObject row)
        {
            Game.Instance.UI.SelectionManager.SelectAll();
            // R2a: the camera brought over the exit first (r2a's exit was off screen), and the exit's map object searched: an area
            // exit is a map object component, clicked through the game's map object handler, its colliders on the map object.
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(exit.transform.position);
            yield return Seconds(.5f);
            Camera camera = Game.GetCamera();
            MapObjectView view = exit.GetComponentInParent<MapObjectView>();
            // R2-F8: a screen point where the game's own hit test finds the transition: the exit's position, then its colliders'
            // centres and points across them (each try recorded). Only such a point is a player's click.
            var tries = new JArray();
            row["exitPointerTries"] = tries;
            var worlds = new List<Vector3> { exit.transform.position };
            foreach (Collider c in (view != null ? (Component)view : exit).GetComponentsInChildren<Collider>())
            {
                Bounds bounds = c.bounds;
                worlds.Add(bounds.center);
                foreach (float fx in new[] { -.6f, .6f })
                    foreach (float fz in new[] { -.6f, .6f })
                        worlds.Add(bounds.center + new Vector3(bounds.extents.x * fx, 0f, bounds.extents.z * fz));
            }
            Vector3? found = null;
            JObject sees = null;
            foreach (Vector3 world in worlds)
            {
                Vector3 screen = camera.WorldToScreenPoint(world);
                if (!(screen.z > 0f && camera.pixelRect.Contains(screen))) { tries.Add("off screen"); continue; }
                JObject seen = PointerSees(screen);
                Game.Instance.ClickEventsController.SelectClickObject(screen, out GameObject hit, out Vector3 _, out var _);
                bool thisExit = hit != null && view != null && ReferenceEquals(hit.GetComponentInParent<MapObjectView>(), view);
                tries.Add(((string)seen["handler"] ?? "nothing") + (thisExit ? " (this exit)" : ""));
                if (sees == null) sees = seen;
                if (thisExit || ((string)seen["handler"] ?? "").IndexOf("Transition", StringComparison.OrdinalIgnoreCase) >= 0) { found = screen; sees = seen; break; }
            }
            row["exitPointer"] = sees;
            // S20 (B3): an exit is clicked on its map overtip (AreaTransitionController.OnClick -> StartAreaTransition); the world
            // pointer finds only ground at the exit (s16-1..s20-1). The overtip of this exit, raycast through the game's UI event
            // system at its own screen position; when it is the topmost hit, the click event is executed on it as the input module
            // executes a click (injected UI event).
            var overtip = UnityEngine.Object.FindObjectsOfType<AreaTransitionController>().FirstOrDefault(c => c != null && view != null && c.MapObjectView == view);
            row["overtip"] = overtip != null;
            // s20-5 (both stacks): the overtip was hidden because the exit lay in the fog of war (its state: fog, not visible,
            // alpha 0). A player walks toward an exit until its icon shows: up to three 2 m group moves toward it, stopping at
            // least 8 m from it (the gather's descent is judged farther than 6.5 m), each recorded.
            var approach = new JArray();
            row["approachForIcon"] = approach;
            for (int step = 0; overtip != null && step < 3 && !OvertipShown(overtip); step++)
            {
                Vector3 centre = Game.Instance.Player.Party.Aggregate(Vector3.zero, (sum, u) => sum + u.Position) / Math.Max(1, Game.Instance.Player.Party.Count);
                Vector3 toward = point - centre;
                toward.y = 0f;
                if (toward.magnitude - 2f < 8f) break;
                Vector3 to = ObstacleAnalyzer.GetNearestNode(centre + toward.normalized * 2f).clampedPosition;
                Game.Instance.UI.SelectionManager.SelectAll();
                ClickGroundHandler.MoveSelectedUnitsToPoint(to, true);
                yield return Seconds(1.5f);
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(exit.transform.position);
                yield return Seconds(.5f);
                approach.Add(new JObject { ["step"] = step, ["distance"] = Math.Round((point - centre).To2D().magnitude, 2), ["shown"] = OvertipShown(overtip) });
            }
            if (overtip != null && UnityEngine.EventSystems.EventSystem.current != null)
            {
                // Two candidate screen points (the harness has no UI module reference for the canvas): the overtip's own position
                // as an overlay canvas places it, and the exit projected by the camera; the one the UI raycast confirms is used.
                var rect = overtip.GetComponent<RectTransform>();
                Vector3 projected = Game.GetCamera().WorldToScreenPoint(view.transform.position);
                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                Vector2 at = rect != null ? (Vector2)rect.position : (Vector2)projected;
                bool topmost = false;
                int overtipTries = 0;
                // s20-2: the second exit's overtip was not under the pointer 0.5 s after the camera moved; retried for up to 3 s.
                for (float w = 0f; w < 3f && !topmost; w += .25f, overtipTries++)
                {
                    if (w > 0f) yield return SecondsRealtime(.25f);
                    projected = Game.GetCamera().WorldToScreenPoint(view.transform.position);
                    foreach (Vector2 candidate in new[] { rect != null ? (Vector2)rect.position : (Vector2)projected, (Vector2)projected })
                    {
                        pointer.position = candidate;
                        hits.Clear();
                        UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
                        at = candidate;
                        topmost = hits.Count > 0 && hits[0].gameObject != null && hits[0].gameObject.GetComponentInParent<AreaTransitionController>() == overtip;
                        if (topmost) break;
                    }
                }
                row["overtipTries"] = overtipTries;
                // s20-3: the overtip was never under its point (s20-2 found it there): its own visibility state, read by reflection.
                row["overtipState"] = OvertipState(overtip);
                row["overtipScreen"] = new JArray(Math.Round(at.x, 1), Math.Round(at.y, 1));
                row["overtipHits"] = new JArray(hits.Take(3).Select(h => h.gameObject != null ? h.gameObject.name : "null").Cast<object>().ToArray());
                GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
                bool ours = top != null && top.GetComponentInParent<AreaTransitionController>() == overtip;
                row["overtipOnTop"] = ours;
                if (ours)
                {
                    row["exitClick"] = "player";
                    row["exitInput"] = "the exit's overtip, topmost under its screen point in the game's UI raycast, clicked through the UI event system (injected UI event)";
                    pointer.pointerPress = top;
                    pointer.pointerCurrentRaycast = hits[0];
                    UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(top, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                    yield return Seconds(.3f);
                    row["commandsAfterStart"] = ExitCommands();
                    yield break;
                }
            }
            if (found.HasValue)
            {
                row["exitClick"] = "player";
                yield return PlayerClickAt(found.Value, .3f, row);
            }
            else
            {
                // A labelled control: the exit started as the game's overtip starts it, not a player's click.
                row["exitClick"] = "direct command (control): the pointer finds no transition at " + tries.Count + " points";
                StartExit(exit, point);
            }
            yield return Seconds(.3f);
            row["commandsAfterStart"] = ExitCommands();
        }

        private static bool OvertipShown(AreaTransitionController overtip) => (bool?)OvertipState(overtip)["isVisibleNow"] == true;

        private static JObject OvertipState(AreaTransitionController overtip)
        {
            var state = new JObject { ["active"] = overtip.gameObject.activeInHierarchy };
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            try
            {
                for (var t = overtip.GetType(); t != null; t = t.BaseType)
                {
                    var field = t.GetField("m_IsVisible", any);
                    if (field != null) state["isVisibleField"] = (bool)field.GetValue(overtip);
                    var visible = t.GetProperty("IsVisible", any | System.Reflection.BindingFlags.DeclaredOnly);
                    if (visible != null && state["isVisibleNow"] == null) state["isVisibleNow"] = (bool)visible.GetValue(overtip, null);
                    var interactable = t.GetProperty("IsInteractable", any | System.Reflection.BindingFlags.DeclaredOnly);
                    if (interactable != null && state["interactable"] == null) state["interactable"] = (bool)interactable.GetValue(overtip, null);
                }
                Component group = overtip.GetComponent("CanvasGroup");
                if (group != null)
                {
                    state["alpha"] = Convert.ToDouble(group.GetType().GetProperty("alpha").GetValue(group, null));
                    state["blocksRaycasts"] = (bool)group.GetType().GetProperty("blocksRaycasts").GetValue(group, null);
                }
                var data = overtip.MapObjectView?.Data;
                if (data != null)
                {
                    state["revealed"] = (bool)data.GetType().GetProperty("IsRevealed", any).GetValue(data, null);
                    state["fog"] = (bool)data.GetType().GetProperty("IsInFogOfWar", any).GetValue(data, null);
                }
            }
            catch (Exception exception) { state["error"] = exception.GetType().Name + ": " + exception.Message; }
            return state;
        }

        // Each party member's unfinished commands (the exit's transition walks), and the flyers' heights.
        private JArray ExitCommands() => new JArray(Game.Instance.Player.Party.Where(u => u != null).Select(u => u.CharacterName + ": "
            + string.Join(",", u.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name + (c.IsStarted ? " started" : "")).ToArray())
            + " h=" + (product.OwnedAltitude(u)?.ToString("0.00") ?? "ground")).Cast<object>().ToArray());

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

        // A takeoff where the flyer has landed, then a climb to the height, each waited for (up to 4 s).
        private IEnumerator Reclimb(UnitEntityData u, float height, JObject record, string key)
        {
            if (!product.OwnedAltitude(u).HasValue)
            {
                var up = Outcome(u, "ascend");
                record[key + "Takeoff"] = up?.Refusal ?? up?.Text;
                for (float w = 0f; w < 4f && up != null && up.Accepted && !product.OwnedAltitude(u).HasValue; w += .1f) yield return Seconds(.1f);
            }
            record[key] = product.TrySetAltitude(u, height) ?? "ok";
            for (float w = 0f; w < 4f && !ReachedStep(u, height); w += .1f) yield return Seconds(.1f);
        }
    }
}
