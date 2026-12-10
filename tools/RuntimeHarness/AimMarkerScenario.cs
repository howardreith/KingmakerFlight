using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-C native scenario ("s06-aim-marker", run as "s06-aim-marker-open"): how an aimed destination is presented.
    /// Input tier as in "s05-aim": injected gesture reads, no physical mouse. Out of combat the preview must show the
    /// footprint on the ground point, the vertical cue and the primary marker at the aerial endpoint, with the label
    /// beside that endpoint and on screen, and must draw no route line, while the route is still found, quoted, compared at
    /// the click and flown: around a natural gap in the navmesh the hidden route of several points is flown to within
    /// 0.5 m. A committed order keeps a confirmation marker at its aerial endpoint while it is carried out and loses it when
    /// it is over, or at once when the selection changes. An unreachable point is drawn refused, still without a route
    /// line, and a refused click confirms nothing. Releasing Shift and Escape remove everything drawn. In native turn-based
    /// combat the verified route is still drawn, point for point, with the cost in the label.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator AimMarker(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "aim-marker", ["aimMarker"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landAimMarkerParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2.5f);
            // The stages are flown from 3.0 m, as in "s05-aim": once the controls' takeoff is measured at 0.5 m, A is brought
            // there by an explicit altitude (free out of combat).
            var setup = new JObject { ["aimReady"] = product.AimReady, ["takeoff"] = record["takeoff"], ["objectsBeforeAnyAim"] = product.AimPreviewObjectsExist };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Check("aim marker setup: the mouse aim is installed, A is airborne at 3.0 m on its Wings and nothing of the preview exists before the first aim",
                product.AimReady && takeoff != null && takeoff.Accepted && ClimbedToStageAltitude(setup) && !(bool)setup["objectsBeforeAnyAim"], setup);
            if (!(bool)setup["measuredAt3"]) yield break;

            // Up the screen from A, where the qualified spot is open to the camera (run 20261210T005909Z: 4 m along A's own
            // facing put the destination under the trees, and its stills showed only the marker).
            Vector3 forward = AwayFromCamera(a);
            int injectedBefore = product.AimInjectedFrames, gameFramesBefore = product.AimGameFrames;
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreAimMarkerNavmesh", () => RestoreNavmesh(terrain)));
            yield return SurveyTerrain(a, record, terrain);

            // 1. Out of combat, a legal point 4 m ahead, two steps up.
            Vector3 p1 = Node(GroundOf(a) + forward * 3f);
            var legal = new JObject();
            record["legal"] = legal;
            yield return FrameAim(a, p1);
            yield return AimTo(a, p1, 53f, legal);
            legal["drawn"] = Drawn(5f);
            legal["routePointsFound"] = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
            float[] hiddenRoute = product.AimPreviewRoute;
            yield return ShotAim("m01-out-of-combat-preview", a, p1);
            Check("aim marker: out of combat the preview shows the footprint on the ground point, the vertical cue and the primary marker at the aerial endpoint, with the label beside the endpoint and wholly on screen, and draws no route line, while the route is found and the order quoted",
                (bool)legal["preview"]["active"] && (bool)legal["preview"]["allowed"] && ((float?)legal["preview"]["routeMetres"] ?? 0f) > 2.5f && (int)legal["routePointsFound"] >= 2
                && ((string)legal["preview"]["label"] ?? "").Contains("free out of combat") && DrawnAsDestination(legal["drawn"], false) && (int)legal["drawn"]["routeLinePoints"] == 0
                && (int)legal["drawn"]["routeLineLivePoints"] == 0, legal);

            // 2. The click: the confirmation stays at the aerial endpoint while the order is carried out.
            int markersBefore = product.AimOrderMarkersShown;
            yield return CommitAim(a, p1, 53f, legal);
            var track = new List<Vector3>();
            int samples = 0, atEndpoint = 0, previewLeft = 0;
            bool shot = false;
            Vector3 endpoint = new Vector3(p1.x, GroundOf(a).y + 5f, p1.z);
            for (float w = 0f; w < 15f && (product.AimDescentPending || a.View.MovementAgent.IsReallyMoving || w < 0.5f); w += 0.05f)
            {
                track.Add(a.Position);
                if (product.AimDescentPending)
                {
                    samples++;
                    float[] marker = product.AimOrderMarker;
                    float[] markerLive = product.AimOrderMarkerLive, previewLive = product.AimPreviewLive;
                    // Counted only when the confirmation's own lines are on screen with their ring at the endpoint.
                    if (marker != null && Math.Abs(marker[0] - endpoint.x) < 0.05f && Math.Abs(marker[2] - endpoint.z) < 0.05f && Math.Abs(marker[1] - endpoint.y) < 0.1f
                        && markerLive != null && markerLive[0] == 24f && markerLive[1] == 2f && markerLive[2] == 24f && Close(markerLive, 8, marker[0], marker[1], marker[2])) atEndpoint++;
                    if (product.AimPreviewDrawn || product.AimRouteLinePoints > 0 || product.AimRouteLineLive.Length > 0 || (previewLive != null && previewLive.Take(5).Any(n => n > 0f))) previewLeft++;
                    if (!shot && (a.Position - p1).To2D().magnitude < 2.5f)
                    {
                        shot = true;
                        yield return ShotAim("m02-out-of-combat-confirmation", a, p1);
                    }
                }

                yield return Seconds(0.05f);
            }

            yield return Seconds(1f);
            legal["markerSamples"] = samples;
            legal["markerSamplesAtEndpoint"] = atEndpoint;
            legal["previewLeftWhileFlying"] = previewLeft;
            legal["markersShown"] = product.AimOrderMarkersShown - markersBefore;
            legal["markerAfter"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            legal["markerEnd"] = product.AimLastOrderMarkerEnd;
            legal["arrived"] = Arrival(a, p1, 5f);
            legal["committedRouteMatchesHidden"] = SameRoute(hiddenRoute, product.AimLastCommittedRoute);
            legal["maxDeviationFromHiddenRoute"] = MaxDeviation(track, hiddenRoute);
            Check("aim marker: the committed order kept its confirmation marker at the aerial endpoint on every sample while it was carried out (no preview left over, no route line) and removed it when the order was over; A flew the route the preview had found to the point and height",
                (int)legal["commit"]["committed"] == 1 && samples >= 5 && atEndpoint == samples && previewLeft == 0 && (int)legal["markersShown"] == 1 && legal["markerAfter"].Type == JTokenType.Null
                && (string)legal["markerEnd"] == "the order is over" && (bool)legal["arrived"]["atPoint"] && (bool)legal["arrived"]["atHeight"]
                && (bool)legal["committedRouteMatchesHidden"] && (float)legal["maxDeviationFromHiddenRoute"] <= 0.6f, legal);
            yield return HeightOnly(a, -53f);
            yield return Seconds(1.5f);

            // 3. Around a natural gap in the navmesh, out of combat: the route has several points and is not drawn, and it is flown.
            var around = new JArray();
            record["aroundTheGap"] = around;
            JObject flown = null;
            foreach (KeyValuePair<Vector3, Vector3> pair in terrain.GapPairs.Take(4))
            {
                var attempt = new JObject();
                around.Add(attempt);
                yield return FlyTo(a, pair.Key, attempt);
                if ((float)attempt["fromPoint"] > 0.3f) continue;
                yield return FrameAim(a, pair.Value);
                yield return AimTo(a, pair.Value, 0f, attempt, "probe");
                float[] route = product.AimPreviewRoute;
                float? metres = product.AimRouteMetres;
                attempt["probePoints"] = route == null ? 0 : route.Length / 3;
                attempt["probeMetres"] = metres;
                attempt["drawn"] = Drawn(3f);
                if (route == null || route.Length / 3 < 3 || !metres.HasValue || metres.Value > 9f)
                {
                    yield return ReleaseAim();
                    continue;
                }

                yield return ShotAim("m03-out-of-combat-around-the-gap", a, pair.Value);
                yield return ReleaseAim();
                var there = new JObject();
                attempt["flight"] = there;
                yield return FlyTo(a, pair.Value, there);
                there["straightLine"] = (pair.Value - pair.Key).To2D().magnitude;
                if ((string)there["supersededBy"] != null) continue; // the area's own control lock stopped this one: not an arrival to judge
                flown = attempt;
                break;
            }

            Check("aim marker: out of combat an order around a gap in the navmesh, previewed with its aerial destination and no route line, flew its hidden route of several points (within 0.5 m of it, one segment per piece) to the point",
                flown != null && (int)flown["probePoints"] >= 3 && DrawnAsDestination(flown["drawn"], false) && (int)flown["drawn"]["routeLinePoints"] == 0
                && (int)flown["flight"]["flyCommit"]["committed"] == 1 && (float)flown["flight"]["fromPoint"] <= 0.3f && (float)flown["flight"]["maxDeviationFromPreviewRoute"] <= 0.5f
                && (int)flown["flight"]["segmentsOrdered"] >= (int)flown["flight"]["routePoints"] - 1 && (float)flown["flight"]["routeMetres"] > (float)flown["flight"]["straightLine"] + 0.2f,
                new JObject { ["attempts"] = around });

            // 4. A point the pathfinder cannot reach: refused in red, still no route line; the click confirms nothing.
            var refused = new JObject();
            record["refused"] = refused;
            Select(a);
            yield return Seconds(0.5f);
            Vector3? island = terrain.Unreachable ?? MakeIsland(a, forward, terrain, refused) ?? MakeIsland(a, -forward, terrain, refused);
            refused["islandFound"] = island.HasValue;
            if (island.HasValue)
            {
                Vector3 before = a.Position;
                int shownBefore = product.AimOrderMarkersShown;
                yield return FrameAim(a, island.Value);
                yield return AimTo(a, island.Value, 53f, refused);
                refused["drawn"] = Drawn(5f);
                yield return ShotAim("m04-out-of-combat-refused", a, island.Value);
                yield return CommitAim(a, island.Value, 53f, refused);
                yield return Seconds(1f);
                refused["moved"] = (a.Position - before).To2D().magnitude;
                refused["markersShown"] = product.AimOrderMarkersShown - shownBefore;
                refused["markerAfter"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
                refused["message"] = product.PlayerMessage;
            }

            RestoreNavmesh(terrain);
            yield return Frames(3);
            Check("aim marker: a destination without a route is drawn refused (footprint, vertical cue and aerial endpoint in the refusal colour, the label naming the reason) without restoring the route line, and the refused click confirms nothing and moves nothing",
                island.HasValue && (bool)refused["preview"]["active"] && !(bool)refused["preview"]["allowed"] && ((string)refused["preview"]["label"] ?? "").Contains("no route")
                && DrawnAsDestination(refused["drawn"], true) && (int)refused["drawn"]["routeLinePoints"] == 0 && (int)refused["drawn"]["routeLineLivePoints"] == 0 && (int)refused["commit"]["refused"] == 1 && (int)refused["commit"]["committed"] == 0
                && (int)refused["markersShown"] == 0 && refused["markerAfter"].Type == JTokenType.Null && (float)refused["moved"] < 0.05f && ((string)refused["message"] ?? "").Contains("no route"), refused);

            // 5. Cancel: releasing Shift, then Escape, remove everything drawn.
            var cancel = new JObject();
            record["cancel"] = cancel;
            Vector3 near = Node(GroundOf(a) - forward * 3f);
            yield return FrameAim(a, near);
            yield return AimTo(a, near, 53f, cancel, "releasePreview");
            cancel["drawnBeforeRelease"] = Drawn(5f);
            yield return ReleaseAim();
            cancel["drawnAfterRelease"] = Drawn(5f);
            yield return AimTo(a, near, 53f, cancel, "escapePreview");
            AimInjector.CancelOnce = true;
            yield return Frames(2);
            cancel["drawnAfterEscape"] = Drawn(5f);
            yield return ReleaseAim();
            Check("aim marker: releasing Shift and pressing Escape each removed the footprint, the vertical cue, the endpoint and the label's preview, leaving no confirmation",
                DrawnAsDestination(cancel["drawnBeforeRelease"], false) && NothingDrawn(cancel["drawnAfterRelease"]) && NothingDrawn(cancel["drawnAfterEscape"]), cancel);

            // 5b. A height change alone is confirmed for a second; the game's Stop ends that confirmation at once (review of
            // S06-C: the order was complete, so nothing else ended it).
            var stopped = new JObject();
            record["heightOnlyThenStop"] = stopped;
            yield return FrameAim(a, GroundOf(a));
            yield return AimTo(a, a.Position, 53f, stopped);
            int shownBeforeStop = product.AimOrderMarkersShown;
            AimInjector.ConfirmOnce = true;
            yield return Frames(3);
            stopped["markerAfterClick"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            stopped["markersShown"] = product.AimOrderMarkersShown - shownBeforeStop;
            a.Commands.InterruptAll();
            stopped["markerInTheSameFrameAsStop"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            stopped["markerEnd"] = product.AimLastOrderMarkerEnd;
            float[] afterStop = product.AimOrderMarkerLive;
            stopped["liveAfterStop"] = afterStop == null ? null : new JArray(afterStop);
            yield return ReleaseAim();
            yield return Seconds(1.5f);
            stopped["measuredAt5"] = ReachedStep(a, 5f);
            Check("aim marker: a height change alone was confirmed at its aerial endpoint, and the game's Stop removed that confirmation in the same call (the height stands)",
                (string)stopped["preview"]["sequence"] == "VerticalOnly" && (int)stopped["markersShown"] == 1 && stopped["markerAfterClick"].Type != JTokenType.Null
                && stopped["markerInTheSameFrameAsStop"].Type == JTokenType.Null && (string)stopped["markerEnd"] == "the character was stopped"
                && afterStop != null && afterStop.Take(5).All(n => n == 0f) && (bool)stopped["measuredAt5"], stopped);
            yield return HeightOnly(a, -53f);
            yield return Seconds(1.5f);

            // 6. A selection change while an order is carried out removes its confirmation at once (the order itself goes on).
            var selection = new JObject();
            record["selectionChange"] = selection;
            Vector3 far = Node(GroundOf(a) - forward * 5f);
            yield return FrameAim(a, far);
            yield return AimTo(a, far, 0f, selection);
            Vector3 startedFrom = a.Position;
            yield return CommitAim(a, far, 0f, selection);
            for (float w = 0f; w < 5f && (a.Position - startedFrom).To2D().magnitude < 0.5f; w += 0.05f) yield return Seconds(0.05f);
            selection["markerWhileSelected"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            selection["legPendingBefore"] = product.AimDescentPending;
            Select(b);
            yield return Frames(3);
            selection["markerAfterSelectionChange"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            selection["markerEnd"] = product.AimLastOrderMarkerEnd;
            selection["legPendingAfter"] = product.AimDescentPending;
            yield return WaitArrived(a, far, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            selection["arrived"] = Arrival(a, far, 3f);
            Select(a);
            yield return Seconds(1f);
            selection["markerAfterReselect"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            Check("aim marker: selecting another character while the order was carried out removed its confirmation marker at once and did not bring it back, and the order still arrived",
                selection["markerWhileSelected"].Type != JTokenType.Null && (bool)selection["legPendingBefore"] && selection["markerAfterSelectionChange"].Type == JTokenType.Null
                && (string)selection["markerEnd"] == "the selection changed" && (bool)selection["legPendingAfter"] && (bool)selection["arrived"]["atPoint"]
                && selection["markerAfterReselect"].Type == JTokenType.Null, selection);

            // 7. Native turn-based combat on A's turn: the verified route is still drawn, with the cost.
            var combat = new JObject();
            record["combat"] = combat;
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 4f);
            const string combatSetup = "aim marker combat setup: native turn-based combat on A's turn, at 3.0 m";
            if (enemy == null)
            {
                Check(combatSetup, false, combat);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 3 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check(combatSetup, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), combat);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            Vector3 p2 = Node(GroundOf(a) + forward * 3f);
            yield return FrameAim(a, p2);
            yield return AimTo(a, p2, 13f, combat);
            combat["drawn"] = Drawn(4f);
            combat["routePointsFound"] = product.AimPreviewRoute == null ? 0 : product.AimPreviewRoute.Length / 3;
            float quoted = (float?)combat["preview"]["costMetres"] ?? 0f;
            float before2 = turn.GetRemainingTime();
            yield return ShotAim("m05-turn-based-preview", a, p2);
            int shownBeforeCombat = product.AimOrderMarkersShown;
            yield return CommitAim(a, p2, 13f, combat);
            int combatSamples = 0, combatAtEndpoint = 0;
            Vector3 endpoint2 = new Vector3(p2.x, GroundOf(a).y + 4f, p2.z);
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.05f)
            {
                if (product.AimDescentPending)
                {
                    combatSamples++;
                    float[] marker = product.AimOrderMarker;
                    if (marker != null && Math.Abs(marker[0] - endpoint2.x) < 0.05f && Math.Abs(marker[2] - endpoint2.z) < 0.05f && Math.Abs(marker[1] - endpoint2.y) < 0.1f) combatAtEndpoint++;
                }

                yield return Seconds(0.05f);
            }

            yield return Seconds(1f);
            combat["markerSamples"] = combatSamples;
            combat["markerSamplesAtEndpoint"] = combatAtEndpoint;
            combat["markersShown"] = product.AimOrderMarkersShown - shownBeforeCombat;
            combat["markerAfter"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker);
            combat["spentMetres"] = (before2 - turn.GetRemainingTime()) * a.CurrentSpeedMps;
            combat["arrived"] = Arrival(a, p2, 4f);
            Check("aim marker turn-based: the verified route is still drawn (point for point along the route found) with the footprint, the vertical cue, the aerial endpoint and the cost in the label, and the committed order kept its marker at the aerial endpoint until it was over, spending no more than its quote",
                (bool)combat["preview"]["allowed"] && (int)combat["routePointsFound"] >= 2 && (int)combat["drawn"]["routeLinePoints"] == (int)combat["routePointsFound"]
                && (bool)combat["drawn"]["routeLineFollowsRoute"] && DrawnAsDestination(combat["drawn"], false)
                && ((string)combat["preview"]["label"] ?? "").Contains("costs") && quoted > 3f && (int)combat["commit"]["committed"] == 1 && combatSamples >= 5 && combatAtEndpoint == combatSamples
                && (int)combat["markersShown"] == 1 && combat["markerAfter"].Type == JTokenType.Null && (bool)combat["arrived"]["atPoint"] && (bool)combat["arrived"]["atHeight"]
                && (float)combat["spentMetres"] <= quoted + 0.01f && (float)combat["spentMetres"] >= quoted - 0.2f, combat);

            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            record["fallbackGameFrames"] = product.AimGameFrames - gameFramesBefore;
            Check("aim marker: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        /// <summary>Brings the camera over the middle of the flyer and the point it is about to aim at, so the stills show both.</summary>
        private IEnumerator FrameAim(UnitEntityData unit, Vector3 point)
        {
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((GroundOf(unit) + point) * 0.5f);
            yield return Seconds(0.4f);
        }

        /// <summary>
        /// A still with the camera brought over the middle of the flyer and the aimed point in the same frame (run
        /// 20261210T011835Z: a scroll made 0.4 s before the still had not held, and the stills showed the aim at the screen's
        /// edge). The checks are decided before this; the still is for the eye.
        /// </summary>
        private IEnumerator ShotAim(string name, UnitEntityData unit, Vector3 point)
        {
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((unit.Position + point) * 0.5f);
            yield return null;
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((unit.Position + point) * 0.5f);
            yield return Shot(name);
        }

        /// <summary>What the product draws for the aim now, with where the label is and where the endpoint projects on screen.</summary>
        private JObject Drawn(float expectedHeight)
        {
            float[] footprint = product.AimFootprint, endpoint = product.AimEndpoint, ground = product.AimGround;
            var json = new JObject
            {
                ["previewDrawn"] = product.AimPreviewDrawn, ["routeLinePoints"] = product.AimRouteLinePoints, ["drawnRefused"] = product.AimDrawnRefused,
                ["footprint"] = footprint == null ? null : new JArray(footprint), ["endpoint"] = endpoint == null ? null : new JArray(endpoint),
                ["pinnedGround"] = ground == null ? null : new JArray(ground), ["target"] = product.AimTarget, ["expectedHeight"] = expectedHeight,
                ["orderMarker"] = product.AimOrderMarker == null ? null : new JArray(product.AimOrderMarker), ["label"] = LabelOnScreen(),
            };
            // The same from the line renderers themselves (review of S06-C: the values above are what the marker was asked
            // to draw; a renderer switched off, or a marker left on after the aim ended, would not show in them).
            float[] live = product.AimPreviewLive, markerLive = product.AimOrderMarkerLive, routeLive = product.AimRouteLineLive;
            json["live"] = live == null ? null : new JArray(live);
            json["liveParts"] = live == null ? 0 : (int)(live[0] > 0 ? 1 : 0) + (live[1] > 0 ? 1 : 0) + (live[2] > 0 ? 1 : 0) + (live[3] > 0 ? 1 : 0) + (live[4] > 0 ? 1 : 0);
            json["confirmationLiveParts"] = markerLive == null ? 0 : (int)(markerLive[0] > 0 ? 1 : 0) + (markerLive[1] > 0 ? 1 : 0) + (markerLive[2] > 0 ? 1 : 0) + (markerLive[3] > 0 ? 1 : 0) + (markerLive[4] > 0 ? 1 : 0);
            json["routeLineLivePoints"] = routeLive == null ? 0 : routeLive.Length / 3;
            if (live != null && footprint != null && endpoint != null)
            {
                // All five lines drawn with their full shapes; the footprint ring centred on the footprint (5 cm above the
                // ground), the endpoint ring centred on the endpoint, and the vertical cue running from one to the other.
                json["liveShapes"] = live[0] == 24f && live[1] == 2f && live[2] == 24f && live[3] == 4f && live[4] == 4f
                    && Close(live, 5, footprint[0], footprint[1] + 0.05f, footprint[2]) && Close(live, 8, endpoint[0], endpoint[1], endpoint[2])
                    && Close(live, 11, footprint[0], footprint[1] + 0.05f, footprint[2]) && Close(live, 14, endpoint[0], endpoint[1], endpoint[2]);
            }

            // The route line as drawn follows the route found, point for point (5 cm above it), when it is drawn at all.
            float[] found = product.AimPreviewRoute;
            json["routeLineFollowsRoute"] = routeLive != null && found != null && routeLive.Length == found.Length && routeLive.Length >= 6
                && Enumerable.Range(0, routeLive.Length / 3).All(i => Close(routeLive, i * 3, found[i * 3], found[i * 3 + 1] + 0.05f, found[i * 3 + 2]));
            if (footprint != null && endpoint != null && ground != null)
            {
                json["footprintOnPinnedGround"] = Math.Abs(footprint[0] - ground[0]) < 0.01f && Math.Abs(footprint[1] - ground[1]) < 0.01f && Math.Abs(footprint[2] - ground[2]) < 0.01f;
                json["endpointAboveFootprint"] = Math.Abs(endpoint[0] - footprint[0]) < 0.01f && Math.Abs(endpoint[2] - footprint[2]) < 0.01f;
                json["endpointHeight"] = endpoint[1] - footprint[1];
                Camera camera = Game.Instance.UI.GetCameraRig()?.Camera;
                float[] rect = product.AimLabelRect;
                if (camera != null && rect != null && rect.Length == 4)
                {
                    // The label is drawn from the endpoint (0.4 m above it): its middle is within its own width and three of
                    // its heights of that projection whenever the endpoint is on screen.
                    Vector3 screen = camera.WorldToScreenPoint(new Vector3(endpoint[0], endpoint[1] + 0.4f, endpoint[2]));
                    float cx = rect[0] + rect[2] / 2f, cy = Screen.height - (rect[1] + rect[3] / 2f);
                    json["endpointOnScreen"] = screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height;
                    json["labelFromEndpointPixels"] = new JArray(cx - screen.x, cy - screen.y);
                    json["labelBesideEndpoint"] = Math.Abs(cx - screen.x) <= rect[2] && Math.Abs(cy - screen.y) <= rect[3] * 3f;
                }
            }

            return json;
        }

        /// <summary>The three elements of the aerial destination are drawn where they belong, in the given colour, the label beside the endpoint and on screen.</summary>
        private static bool DrawnAsDestination(JToken drawn, bool refused) =>
            drawn != null && (bool?)drawn["previewDrawn"] == true && (bool?)drawn["liveShapes"] == true && (bool?)drawn["footprintOnPinnedGround"] == true && (bool?)drawn["endpointAboveFootprint"] == true
            && drawn["endpointHeight"] != null && drawn["target"] != null && Math.Abs((float)drawn["endpointHeight"] - (float)drawn["target"]) < 0.01f
            && Math.Abs((float)drawn["target"] - (float)drawn["expectedHeight"]) < 0.01f && (bool?)drawn["drawnRefused"] == refused
            && (bool?)drawn["label"]?["whollyOnScreen"] == true && ((bool?)drawn["endpointOnScreen"] != true || (bool?)drawn["labelBesideEndpoint"] == true);

        private static bool NothingDrawn(JToken drawn) =>
            drawn != null && (bool?)drawn["previewDrawn"] == false && (int)drawn["routeLinePoints"] == 0 && drawn["footprint"].Type == JTokenType.Null
            && drawn["endpoint"].Type == JTokenType.Null && drawn["orderMarker"].Type == JTokenType.Null
            // And nothing is left on screen, whatever the aim's state says: no line of the preview, of the confirmation or of the route.
            && (int)drawn["liveParts"] == 0 && (int)drawn["confirmationLiveParts"] == 0 && (int)drawn["routeLineLivePoints"] == 0;

        private static bool Close(float[] values, int at, float x, float y, float z) =>
            values.Length >= at + 3 && Math.Abs(values[at] - x) < 0.02f && Math.Abs(values[at + 1] - y) < 0.02f && Math.Abs(values[at + 2] - z) < 0.02f;
    }
}
