using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-3 native scenario ("s05-transition", run as "s05-transition-open"): a flight order ends inside the transition
    /// that releases its flyer, not on a later frame (owner review 3). Input tier as in "s05-aim": injected gesture reads.
    /// <para>
    /// The area unload: A flies a move with a descent along a route of several points around a natural gap in the navmesh;
    /// while its first segment runs, a preview is shown for another point; then the game loads another area (Game.LoadArea,
    /// no autosave). Flight's own state is read inside the unload callback by the product (no aim, no leg, no unfinished
    /// move of Flight's, the pointer free), and in the destination area nothing moves, no height changes and nothing more
    /// is ordered.
    /// </para>
    /// <para>
    /// The forced landing: in the destination area, with turn-based mode off, A flies a move with a descent and real-time
    /// combat starts on the way. The order ends with the landing, in the same call: its move is finished and no later
    /// segment or descent of the order follows.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Transition(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "transition", ["transition"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landTransitionParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2.5f);
            // Both transitions were built from 3.0 m: once the controls' takeoff is measured at 0.5 m, A is brought there by
            // an explicit altitude (free out of combat).
            var setup = new JObject { ["aimReady"] = product.AimReady, ["takeoff"] = record["takeoff"] };
            yield return ClimbToStageAltitude(a, setup);
            setup["expectedGraph"] = ExpectedGraph(setup);
            record["setup"] = setup;
            Check("transition setup: the mouse aim is installed and A is airborne at 3.0 m on its Wings, on the stack the launcher staged",
                product.AimReady && takeoff != null && takeoff.Accepted && ClimbedToStageAltitude(setup) && (string)setup["expectedGraph"] != null, setup);
            if (!(bool)setup["measuredAt3"]) yield break;

            // A stands before a natural gap whose route to the far side has several points.
            var terrain = new AimTerrain();
            yield return SurveyTerrain(a, record, terrain);
            var approach = new JArray();
            record["approach"] = approach;
            Vector3? home = null, far = null;
            foreach (KeyValuePair<Vector3, Vector3> pair in terrain.GapPairs.Take(4))
            {
                var attempt = new JObject();
                approach.Add(attempt);
                yield return FlyTo(a, pair.Key, attempt);
                if ((float)attempt["fromPoint"] > 0.3f) continue;
                yield return AimTo(a, pair.Value, 0f, attempt, "probe");
                int points = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
                yield return ReleaseAim();
                attempt["probePoints"] = points;
                if (points < 3) continue;
                home = pair.Key;
                far = pair.Value;
                break;
            }

            Check("transition setup: A stands before a gap in the navmesh with a route of several points around it", home.HasValue, record);
            if (!home.HasValue) yield break;

            // The order: a move with a descent from 5 m along that route; then a preview for another point while it runs.
            var unload = new JObject();
            record["areaUnload"] = unload;
            yield return HeightOnly(a, 53f);
            Vector3 start = a.Position;
            yield return AimTo(a, far.Value, -53f, unload);
            unload["routePoints"] = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
            yield return ClickAim(unload, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && (a.Position - start).To2D().magnitude < 1f; w += 0.02f) yield return Seconds(0.02f);
            unload["movedBeforeUnload"] = (a.Position - start).To2D().magnitude;
            // A preview for another point while the order runs (Ctrl pressed again; no waiting for its route, so the first
            // segment is still being flown when the area is left).
            AimInjector.Ground = GroundOf(a) + (home.Value - GroundOf(a)).normalized * 3f;
            AimInjector.Modifier = true;
            yield return Frames(4);
            unload["before"] = new JObject
            {
                ["aimActive"] = product.AimActive, ["previewDrawn"] = product.AimPreviewDrawn, ["capturing"] = product.AimCapturing, ["legPending"] = product.AimDescentPending,
                ["moveState"] = product.AimLastMoveState, ["ownedHeight"] = product.OwnedAltitude(a), ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                // Sprint 06: what is drawn before the unload (the order's confirmation marker and the new preview).
                ["orderMarkerShown"] = product.AimOrderMarker != null, ["previewObjectsExist"] = product.AimPreviewObjectsExist,
            };
            int segments = product.AimSegmentsIssued, unloads = product.AreaUnloadsHandled, flightMoves = MoveOrderCounter.Count;
            long eventsBefore = product.EventsRecorded;
            BlueprintAreaEnterPoint other = null;
            // The tutorial encounter arrives paused and in a fight, so it is tried last.
            foreach (string[] candidate in OpenAreaCandidates.OrderBy(c => c[0].Contains("Tutorial") ? 1 : 0))
            {
                BlueprintAreaEnterPoint enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(candidate[1]);
                if (enter == null || enter.Area == null || ReferenceEquals(enter.Area, Game.Instance.CurrentlyLoadedArea)) continue;
                other = enter;
                unload["destinationEnterPoint"] = candidate[0];
                break;
            }

            if (other == null)
            {
                Check("transition: the area unloading ended the flight order inside the unload itself", false, unload);
                yield break;
            }

            evidence.Event("transition-area-load", new JObject { ["area"] = other.Area.name });
            Game.Instance.LoadArea(other, AutoSaveMode.None);
            int framesToUnload = 0;
            for (; framesToUnload < 1200 && product.AreaUnloadsHandled == unloads; framesToUnload++) yield return null;
            unload["framesUntilTheUnload"] = framesToUnload;
            unload["unloadsHandled"] = product.AreaUnloadsHandled - unloads;
            // Flight's own state as it left the unload callback, read there by the product itself.
            string inside = product.LastAreaUnload ?? "";
            unload["insideTheUnload"] = inside;
            System.Text.RegularExpressions.Match counted = System.Text.RegularExpressions.Regex.Match(inside, @"segments=(\d+)");
            int segmentsAtUnload = counted.Success ? int.Parse(counted.Groups[1].Value) : segments;
            unload["segmentsOrderedBetweenTheLoadCallAndTheUnload"] = segmentsAtUnload - segments;
            unload["onTheHarnesssNextLook"] = new JObject
            {
                ["aimActive"] = product.AimActive, ["previewDrawn"] = product.AimPreviewDrawn, ["capturing"] = product.AimCapturing, ["legPending"] = product.AimDescentPending,
                ["moveState"] = product.AimLastMoveState, ["segmentsSince"] = product.AimSegmentsIssued - segmentsAtUnload,
                ["orderMarkerShown"] = product.AimOrderMarker != null, ["previewObjectsExist"] = product.AimPreviewObjectsExist,
                // Looked up in the scene itself, not through the product (review of S06-C: a hierarchy hidden and forgotten
                // but not destroyed would outlive the area unseen by the product's own flag).
                ["previewObjectInScene"] = GameObject.Find("KingmakerFlight.AimPreview") != null,
            };
            bool loaded = false;
            var states = new JArray();
            unload["states"] = states;
            yield return WaitForArea(other.Area, 90f, states, ok => loaded = ok);
            unload["loaded"] = loaded;
            unload["loadedArea"] = Game.Instance.CurrentlyLoadedArea?.name;
            yield return Seconds(1f);
            Vector3 arrived = a.Position;
            float? heightOnArrival = product.OwnedAltitude(a);
            int ordersOnArrival = MoveOrderCounter.Count;
            yield return Seconds(3f);
            unload["inTheDestinationArea"] = new JObject
            {
                ["moved"] = (a.Position - arrived).To2D().magnitude, ["moving"] = a.View != null && a.View.MovementAgent != null && a.View.MovementAgent.IsReallyMoving,
                ["ownedHeightOnArrival"] = heightOnArrival, ["ownedHeight"] = product.OwnedAltitude(a), ["aimActive"] = product.AimActive, ["capturing"] = product.AimCapturing,
                ["legPending"] = product.AimDescentPending, ["segmentsSinceTheUnload"] = product.AimSegmentsIssued - segmentsAtUnload,
                ["moveOrdersSinceArrival"] = MoveOrderCounter.Count - ordersOnArrival, ["lastOrder"] = product.AimLastOrder, ["probe"] = NativeProbe.Unit(a, product),
            };
            JObject before = (JObject)unload["before"], after = (JObject)unload["inTheDestinationArea"], next = (JObject)unload["onTheHarnesssNextLook"];
            Check("transition: the area unloading ended the flight order inside the unload itself: Flight's move finished, no aim, leg or hold on the pointer left, and nothing moved, changed height or was ordered in the destination area",
                (string)unload["preview"]["sequence"] == "Diagonal" && (int)unload["routePoints"] >= 3 && (int)unload["click"]["committed"] == 1 && (float)unload["movedBeforeUnload"] >= 1f
                && (bool)before["aimActive"] && (bool)before["previewDrawn"] && (bool)before["capturing"] && (bool)before["legPending"] && ((string)before["moveState"] ?? "").StartsWith("finished=False")
                && (int)unload["unloadsHandled"] >= 1 && inside.Contains("aimBefore=True") && inside.Contains("legsBefore=1") && !inside.Contains("unfinishedMovesBefore=0 ")
                && inside.Contains(" aim=False") && inside.Contains(" legs=0") && inside.Contains(" unfinishedMoves=0") && inside.Contains("capturing=False")
                && !(bool)next["aimActive"] && !(bool)next["previewDrawn"] && !(bool)next["legPending"] && (int)next["segmentsSince"] == 0
                && loaded && (float)after["moved"] < 0.1f && !(bool)after["moving"] && (float?)after["ownedHeight"] == null && (float?)after["ownedHeightOnArrival"] == null
                && !(bool)after["aimActive"] && !(bool)after["capturing"] && !(bool)after["legPending"] && (int)after["segmentsSinceTheUnload"] == 0 && (int)after["moveOrdersSinceArrival"] == 0, unload);
            // Sprint 06: the preview's and the confirmation marker's objects outlive a scene (they are Flight's own, not the
            // area's), so the unload itself must destroy them, not a later frame.
            Check("transition: the area unloading removed the order's confirmation marker and destroyed every preview object (shown before the unload; gone inside the unload by the product's own reading there, and no such object in the scene on the harness's next look)",
                (bool)before["orderMarkerShown"] && (bool)before["previewObjectsExist"] && inside.Contains(" previewObjects=False") && inside.Contains(" orderMarker=False")
                && !(bool)next["orderMarkerShown"] && !(bool)next["previewObjectsExist"] && !(bool)next["previewObjectInScene"], unload);
            if (!loaded) yield break;

            // The forced landing: real-time combat starting on the way.
            const string combatName = "transition: real-time combat starting during an aimed order ended the order with the forced landing, in the same call: its move finished, no later segment or descent of the order followed";
            var combat = new JObject();
            record["realTimeCombat"] = combat;
            yield return ReleaseAim();
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            combat["turnBasedSettingBefore"] = turnBasedBefore;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreTurnBasedSetting", () => turnBased.CurrentValue = turnBasedBefore));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome again = Outcome(a, "ascend", combat, "takeoff");
            yield return Seconds(2.5f);
            // As at the start: the takeoff measured at 0.5 m, then the explicit altitude to 3.0 m this stage was built from.
            yield return ClimbToStageAltitude(a, combat);
            if (again == null || !again.Accepted || !ClimbedToStageAltitude(combat))
            {
                Check(combatName, false, combat);
                yield break;
            }

            yield return HeightOnly(a, 53f);
            Vector3 ground = GroundOf(a);
            Vector3? target = null;
            Vector3 heading = Vector3.forward;
            for (int step = 0; step < 8 && !target.HasValue; step++)
            {
                float angle = step * Mathf.PI / 4f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 candidate = Node(ground + direction * 6f);
                if ((candidate - (ground + direction * 6f)).To2D().magnitude > 0.4f) continue;
                var probe = new JObject();
                yield return AimTo(a, candidate, -53f, probe, "p");
                // Sprint 08: out of combat a move with a descent is one continuous flight ("Diagonal"; before, "MoveThenDescend").
                if (product.AimAllowed && product.AimSequenceName == "Diagonal" && (product.AimRouteMetres ?? 0f) >= 5f)
                {
                    target = candidate;
                    heading = direction;
                    combat["preview"] = probe["p"];
                }
                else
                {
                    yield return ReleaseAim();
                }
            }

            if (!target.HasValue)
            {
                combat["error"] = "no open 6 m route from the arrival point";
                Check(combatName, false, combat);
                yield break;
            }

            start = a.Position;
            segments = product.AimSegmentsIssued;
            int ended = product.AimOrdersEndedByRelease;
            yield return ClickAim(combat, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && (a.Position - start).To2D().magnitude < 1f; w += 0.02f) yield return Seconds(0.02f);
            combat["movedBeforeCombat"] = (a.Position - start).To2D().magnitude;
            combat["legPendingBefore"] = product.AimDescentPending;
            combat["segmentsBefore"] = product.AimSegmentsIssued - segments;
            Vector3 atCombat = a.Position;
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, ground - heading * 4f);
            if (enemy == null)
            {
                combat["error"] = "no enemy could be spawned";
                Check(combatName, false, combat);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            int framesToEnd = 0;
            for (; framesToEnd < 300 && product.AimOrdersEndedByRelease == ended; framesToEnd++) yield return null;
            combat["framesUntilTheOrderEnded"] = framesToEnd;
            combat["atTheEnd"] = new JObject
            {
                ["legPending"] = product.AimDescentPending, ["moveState"] = product.AimLastMoveState, ["lastOrder"] = product.AimLastOrder,
                ["inCombat"] = Game.Instance.Player.IsInCombat, ["turnBasedCombat"] = TurnBasedReady(), ["segmentsSince"] = product.AimSegmentsIssued - segments - (int)combat["segmentsBefore"],
            };
            yield return Seconds(4f);
            combat["after"] = new JObject
            {
                ["ordersEndedByRelease"] = product.AimOrdersEndedByRelease - ended, ["movedSinceCombat"] = (a.Position - atCombat).To2D().magnitude,
                ["fromItsPoint"] = (a.Position - target.Value).To2D().magnitude, ["ownedHeight"] = product.OwnedAltitude(a), ["legPending"] = product.AimDescentPending,
                ["segmentsSinceCombat"] = product.AimSegmentsIssued - segments - (int)combat["segmentsBefore"], ["moving"] = a.View.MovementAgent.IsReallyMoving,
                ["lastOrder"] = product.AimLastOrder, ["probe"] = NativeProbe.Unit(a, product),
            };
            JObject end = (JObject)combat["atTheEnd"], later = (JObject)combat["after"];
            Check(combatName,
                (int)combat["click"]["committed"] == 1 && (float)combat["movedBeforeCombat"] >= 1f && (bool)combat["legPendingBefore"] && (int)later["ordersEndedByRelease"] == 1
                && !(bool)end["legPending"] && ((string)end["moveState"] ?? "").StartsWith("finished=True") && ((string)end["lastOrder"] ?? "").Contains("the flight ended")
                && ((string)end["lastOrder"] ?? "").Contains("height reached stands") && (bool)end["inCombat"] && !(bool)end["turnBasedCombat"] && (int)end["segmentsSince"] == 0
                && (float?)later["ownedHeight"] == null && !(bool)later["legPending"] && (int)later["segmentsSinceCombat"] == 0 && (float)later["fromItsPoint"] > 1f && !(bool)later["moving"], combat);
        }
    }
}
