using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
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
    /// S05-3 native scenario ("s05-aim", run as "s05-aim-open" in the qualified open area): choosing a destination and a
    /// height with the mouse gesture. Input tier: injected gesture reads (the product's own per-frame read of Ctrl, the
    /// pointer, the left button and Escape, replaced by the harness for each frame, with the world point under the pointer
    /// given as the game's pointer would give it); no physical mouse. A (Red Draconic Wings) takes off through the controls
    /// (to the minimum airborne height, 0.5 m) and is brought to 3.0 m by an explicit altitude, where every stage starts.
    /// Out of combat: a climb with a move (preview: the native route, the target height, free), committed by one click,
    /// arrives at the previewed point and height; a move with a descent; a vertical-only change above A's own ground point;
    /// releasing Ctrl and pressing Escape discard the preview with nothing changed; a move interrupted after it starts skips
    /// its descent. Every commit issues exactly one native move order (Flight's own) and the game's pointer is held while
    /// aiming. In native turn-based combat on A's turn: a climb with a move the movement left does not cover is shown and
    /// refused before either leg; lowering it to an affordable plan and clicking spends the quoted movement once.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float AimPointerX = 640f;
        private const float AimPointerY = 300f;

        private IEnumerator Aim(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "aim", ["aim"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landAimParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2.5f);
            // Every stage of this scenario was built from 3.0 m: once the controls' takeoff is measured at 0.5 m, A is
            // brought there by an explicit altitude (free out of combat).
            var setup = new JObject { ["aimReady"] = product.AimReady, ["aimStatus"] = product.AimStatus, ["takeoff"] = record["takeoff"] };
            yield return ClimbToStageAltitude(a, setup);
            setup["expectedGraph"] = ExpectedGraph(setup);
            record["setup"] = setup;
            Check("aim setup: the mouse aim is installed and A is airborne at 3.0 m on its Wings, on the stack the launcher staged",
                product.AimReady && takeoff != null && takeoff.Accepted && ClimbedToStageAltitude(setup) && (string)setup["expectedGraph"] != null, setup);
            if (!(bool)setup["measuredAt3"]) yield break;

            Vector3 forward = a.View.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            int injectedBefore = product.AimInjectedFrames;
            int gameFramesBefore = product.AimGameFrames;
            var terrain = new AimTerrain();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreAimNavmesh", () => RestoreNavmesh(terrain)));
            yield return SurveyTerrain(a, record, terrain);

            // 1. Climb with a move: aim 4 m ahead, raise the target to 5 m, click.
            Vector3 p1 = ObstacleAnalyzer.GetNearestNode(a.Position + forward * 4f).clampedPosition;
            var climb = new JObject();
            record["climbMove"] = climb;
            yield return AimTo(a, p1, 53f, climb);
            yield return Shot("a01-preview-climb-move");
            Check("aim: Ctrl on a point 4 m ahead and the mouse raised 2 steps show the native route, a 5.0 m target and a free order",
                (bool)climb["preview"]["active"] && (float?)climb["preview"]["target"] == 5f && ((float?)climb["preview"]["routeMetres"] ?? 0f) > 2.5f
                && (string)climb["preview"]["sequence"] == "Diagonal" && (bool)climb["preview"]["allowed"] && ((string)climb["preview"]["label"] ?? "").Contains("free out of combat"), climb);
            float[] previewRoute = product.AimPreviewRoute;
            int ticksHeldBefore = product.AimPointerTicksHeld;
            yield return CommitAim(a, p1, 53f, climb);
            climb["pointerTicksHeldDuringClick"] = product.AimPointerTicksHeld - ticksHeldBefore;
            var track = new List<Vector3>();
            // Sprint 08: one continuous flight, so the height rises while A travels (not first, not on arrival).
            int risingSamples = 0;
            for (float w = 0f; w < 15f && !((a.Position - p1).To2D().magnitude <= 0.6f && !a.View.MovementAgent.IsReallyMoving); w += 0.1f)
            {
                track.Add(a.Position);
                float h = product.OwnedAltitude(a) ?? 0f;
                if ((a.Position - p1).To2D().magnitude > 0.6f && h > 3.2f && h < 4.8f) risingSamples++;
                yield return Seconds(0.1f);
            }

            climb["samplesBetweenHeightsWhileTravelling"] = risingSamples;

            yield return Seconds(1f);
            climb["moveOrders"] = MoveOrderCounter.Count - (int)climb["commit"]["ordersBefore"];
            climb["arrived"] = Arrival(a, p1, 5f);
            climb["committedRouteMatchesPreview"] = SameRoute(previewRoute, product.AimLastCommittedRoute);
            climb["maxDeviationFromPreviewRoute"] = MaxDeviation(track, previewRoute);
            Check("aim: one click climbed A to 5.0 m and moved it along the previewed route to the previewed point, with one native move order and the game's pointer held, the height rising along the way",
                (bool)climb["arrived"]["atPoint"] && (bool)climb["arrived"]["atHeight"] && (int)climb["moveOrders"] == 1 && (bool)climb["capturedAtClick"] && risingSamples >= 2
                && (int)climb["pointerTicksHeldDuringClick"] > 0 && (bool)climb["committedRouteMatchesPreview"] && (float)climb["maxDeviationFromPreviewRoute"] <= 0.6f, climb);

            // 2. Move with a descent: aim back at the start, lower the target to 3 m.
            Vector3 p0 = ObstacleAnalyzer.GetNearestNode(p1 - forward * 4f).clampedPosition;
            var descend = new JObject();
            record["moveDescend"] = descend;
            yield return AimTo(a, p0, -53f, descend);
            int supersededBeforeDescend = product.AimOrdersSuperseded;
            yield return CommitAim(a, p0, -53f, descend);
            // Sprint 08 (revised expectation): the descent is flown along the way, so while A travels (more than 0.6 m from
            // the point) it passes heights between 5 m and 3 m; before Sprint 08 it stayed at 5 m until the move arrived.
            int descendingSamples = 0;
            for (float w = 0f; w < 15f && !((a.Position - p0).To2D().magnitude <= 0.6f && !a.View.MovementAgent.IsReallyMoving); w += 0.05f)
            {
                float h = product.OwnedAltitude(a) ?? 0f;
                if ((a.Position - p0).To2D().magnitude > 0.6f && h > 3.2f && h < 4.8f) descendingSamples++;
                yield return Seconds(0.05f);
            }

            descend["samplesBetweenHeightsWhileTravelling"] = descendingSamples;
            for (float w = 0f; w < 3f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
            descend["legState"] = product.AimLegState;
            descend["lastOrder"] = product.AimLastOrder;
            // The ordinary arrival: the game's own result for the move (it reports Interrupt for an arrived airborne move),
            // with nothing else asked of A meanwhile.
            descend["moveState"] = product.AimLastMoveState;
            descend["superseded"] = product.AimOrdersSuperseded - supersededBeforeDescend;
            descend["arrived"] = Arrival(a, p0, 3f);
            Check("aim: a move with a descent flew down along the way and arrived at the previewed point at 3.0 m",
                (string)descend["preview"]["sequence"] == "Diagonal" && (float?)descend["preview"]["target"] == 3f && (bool)descend["arrived"]["atPoint"] && (bool)descend["arrived"]["atHeight"]
                && descendingSamples >= 2 && (int)descend["superseded"] == 0, descend);

            // 3. Vertical only: aim at A's own ground point and raise 3 steps.
            var vertical = new JObject();
            record["vertical"] = vertical;
            Vector3 here = a.Position;
            yield return AimTo(a, here, 93f, vertical);
            yield return CommitAim(a, here, 93f, vertical);
            yield return Seconds(2f);
            vertical["arrived"] = Arrival(a, here, 6f);
            Check("aim: Ctrl on A's own ground point and the mouse raised 3 steps changed only the height, to 6.0 m",
                (string)vertical["preview"]["sequence"] == "VerticalOnly" && (bool)vertical["arrived"]["atPoint"] && (bool)vertical["arrived"]["atHeight"] && (int)vertical["moveOrders"] == 0, vertical);
            yield return AimTo(a, a.Position, -93f, vertical, "backPreview");
            yield return CommitAim(a, a.Position, -93f, vertical, "back");
            yield return Seconds(2f);

            // 4. Cancel: releasing Ctrl, then Escape, discard the preview; nothing changes.
            var cancel = new JObject();
            record["cancel"] = cancel;
            long events = product.EventsRecorded;
            int orders = MoveOrderCounter.Count;
            Vector3 before = a.Position;
            yield return AimTo(a, p1, 53f, cancel, "releasePreview");
            yield return ReleaseAim();
            cancel["afterRelease"] = product.AimActive;
            yield return AimTo(a, p1, 53f, cancel, "escapePreview");
            AimInjector.CancelOnce = true;
            yield return Frames(2);
            cancel["afterEscape"] = product.AimActive;
            yield return ReleaseAim();
            yield return Seconds(0.5f);
            cancel["eventsDuring"] = product.EventsRecorded - events;
            cancel["ordersDuring"] = MoveOrderCounter.Count - orders;
            cancel["moved"] = (a.Position - before).To2D().magnitude;
            cancel["measuredAt3"] = ReachedStep(a, 3f);
            Check("aim: releasing Ctrl and pressing Escape each discarded the preview; nothing moved, nothing was ordered, the height stayed 3.0 m",
                (bool)cancel["releasePreview"]["active"] && (bool)cancel["escapePreview"]["active"]
                && !(bool)cancel["afterRelease"] && !(bool)cancel["afterEscape"] && (long)cancel["eventsDuring"] == 0 && (int)cancel["ordersDuring"] == 0
                && (float)cancel["moved"] < 0.05f && (bool)cancel["measuredAt3"], cancel);

            // 5. Interrupted: a move with a descent stopped after it starts keeps the height it reached (Sprint 08: the descent
            // is flown along the way, so some of it is made; nothing more after the interruption).
            var interrupted = new JObject();
            record["interrupted"] = interrupted;
            Vector3 far = ObstacleAnalyzer.GetNearestNode(a.Position + forward * 6f).clampedPosition;
            yield return AimTo(a, a.Position, 53f, interrupted, "raisePreview");
            yield return CommitAim(a, a.Position, 53f, interrupted, "raise");
            yield return Seconds(2f);
            yield return AimTo(a, far, -53f, interrupted);
            Vector3 interruptStart = a.Position;
            yield return CommitAim(a, far, -53f, interrupted);
            for (float w = 0f; w < 5f && (a.Position - interruptStart).To2D().magnitude < 0.5f; w += 0.05f) yield return Seconds(0.05f);
            interrupted["movedBeforeInterrupt"] = (a.Position - interruptStart).To2D().magnitude;
            a.Commands.InterruptAll();
            yield return Frames(2);
            float heightAtInterrupt = product.OwnedAltitude(a) ?? 0f;
            interrupted["heightAtInterrupt"] = heightAtInterrupt;
            yield return Seconds(2f);
            interrupted["heightAfter"] = product.OwnedAltitude(a);
            interrupted["descentPending"] = product.AimDescentPending;
            interrupted["lastOrder"] = product.AimLastOrder;
            interrupted["measuredAt5"] = ReachedStep(a, 5f);
            interrupted["fromTarget"] = (a.Position - far).To2D().magnitude;
            Check("aim: a move with a descent interrupted after it started kept the height reached (part of the descent made on the way, nothing after the interruption, away from the destination)",
                (string)interrupted["preview"]["sequence"] == "Diagonal" && (float)interrupted["movedBeforeInterrupt"] >= 0.5f && !(bool)interrupted["descentPending"]
                && ((string)interrupted["lastOrder"] ?? "").Contains("stopped") && ((string)interrupted["lastOrder"] ?? "").Contains("height reached stands")
                && heightAtInterrupt < 4.99f && heightAtInterrupt > 3.01f && Math.Abs(((float?)interrupted["heightAfter"] ?? 0f) - heightAtInterrupt) < 0.01f
                && (float)interrupted["fromTarget"] > 0.6f, interrupted);
            // Back to 3.0 m for the next cases (test positioning: an explicit altitude, free out of combat).
            interrupted["lower"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(2f);

            // Owner review: whose order it is, the gameplay-mode guard, the screen's edges, an unreachable point.
            yield return AimOwnership(a, forward, record);
            yield return AimModes(a, forward, record);
            yield return AimEdges(a, forward, record);
            yield return AimUnreachable(a, -forward, record, terrain);
            // The fight is set 4 m back from a natural gap in the navmesh, if the area has one that serves: the owner's
            // example then flies A to the point before the gap, and the enemy stands to the side.
            yield return GoToObstacle(a, record, terrain);
            if (terrain.PairChosen)
            {
                forward = terrain.Start - GroundOf(a);
                forward.y = 0f;
                forward.Normalize();
            }

            // 6. Turn-based combat on A's turn, at 3 m.
            var combat = new JObject();
            record["combat"] = combat;
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, terrain.PairChosen ? a.Position + new Vector3(-forward.z, 0f, forward.x) * 4f : a.Position - forward * 4f);
            if (enemy == null)
            {
                Check("aim combat setup: native turn-based combat on A's turn, at 3.0 m", false, combat);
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

            Check("aim combat setup: native turn-based combat on A's turn, at 3.0 m", TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f), combat);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            float speed = a.CurrentSpeedMps;
            // The owner's example: a 4 m route and a climb from 3 m to 5 m quote 6 m. With 5 m of movement left (the turn's
            // movement set through the engine's own movement cooldown, test setup) it is shown refused and refused before either
            // leg; with 6 m left it is carried out and spends the 6 m once.
            Vector3 p2 = ObstacleAnalyzer.GetNearestNode(a.Position + forward * 4f).clampedPosition;
            yield return AimTo(a, p2, 0f, combat, "routeOnly");
            yield return ReleaseAim();
            float route = (float?)combat["routeOnly"]["routeMetres"] ?? 4f;
            float quote = route + 2f;
            combat["routeMetres"] = route;
            combat["quoteMetres"] = quote;
            SetRemainingMetres(a, turn, quote - 1f);
            combat["remainingForRefusal"] = turn.GetRemainingTime() * speed;
            yield return AimTo(a, p2, 53f, combat, "refusedPreview");
            yield return Shot("a02-preview-refused");
            float beforeRefused = turn.GetRemainingTime();
            yield return CommitAim(a, p2, 53f, combat, "refused");
            yield return Seconds(1f);
            combat["afterRefused"] = new JObject
            {
                ["measuredAt3"] = ReachedStep(a, 3f), ["remaining"] = turn.GetRemainingTime(), ["lastOrder"] = product.AimLastOrder,
            };
            Check("aim combat: the owner's example (route plus climb from 3 m to 5 m) with a metre too little movement left was shown refused and refused before either leg",
                (float?)combat["refusedPreview"]["target"] == 5f && !(bool)combat["refusedPreview"]["allowed"] && Math.Abs(((float?)combat["refusedPreview"]["costMetres"] ?? 0f) - quote) < 0.05f
                && ((string)combat["refusedPreview"]["label"] ?? "").Contains("not enough movement left") && ((string)combat["afterRefused"]["lastOrder"] ?? "").Contains("not enough movement left")
                && (bool)combat["afterRefused"]["measuredAt3"] && turn.GetRemainingTime() == beforeRefused && (int)combat["refused"]["moveOrders"] == 0, combat);

            // The same order with exactly the quote left (a millimetre over, for float rounding).
            SetRemainingMetres(a, turn, quote + 0.001f);
            float beforeAccepted = turn.GetRemainingTime();
            Vector3 startAccepted = a.Position;
            yield return AimTo(a, p2, 53f, combat, "acceptedPreview");
            combat["acceptedSequence"] = product.AimSequenceName;
            combat["remainingMetresAtConfirm"] = turn.GetRemainingTime() * speed;
            yield return CommitAim(a, p2, 53f, combat, "accepted");
            combat["moveStateAfterClick"] = product.AimLastMoveState;
            yield return Seconds(1f);
            combat["moveStateAfter1s"] = product.AimLastMoveState;
            yield return WaitArrived(a, p2, 15f);
            for (float w = 0f; w < 4f && product.AimDescentPending; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
            combat["moveStateAtEnd"] = product.AimLastMoveState;
            combat["legState"] = product.AimLegState;
            combat["submittedPath"] = product.AimLastSubmittedPath == null ? null : new JArray(product.AimLastSubmittedPath);
            float spentMetres = (beforeAccepted - turn.GetRemainingTime()) * speed;
            combat["afterAccepted"] = new JObject
            {
                ["arrival"] = Arrival(a, p2, 5f), ["spentMetres"] = spentMetres, ["remainingMetres"] = turn.GetRemainingTime() * speed,
                ["walkedStraight"] = (a.Position - startAccepted).To2D().magnitude, ["lastOrder"] = product.AimLastOrder,
            };
            // The quote is the most the order spends: the climb is charged in full, and the walk is charged as walked (the
            // game stops the move a little short of its point), so the spend is at or just under the quote, never over it.
            Check("aim combat: the same order with the quote left arrived at the point at 5.0 m and spent no more than the quote, once (within 0.2 m under it)",
                (bool)combat["acceptedPreview"]["allowed"] && (bool)combat["afterAccepted"]["arrival"]["atPoint"] && (bool)combat["afterAccepted"]["arrival"]["atHeight"]
                && Math.Abs(((float?)combat["remainingMetresAtConfirm"] ?? 0f) - (quote + 0.001f)) <= 0.01f && spentMetres <= quote + 0.01f && spentMetres >= quote - 0.2f, combat);

            // A budget changed after the preview, height untouched: on A's next turn a 1 m climb above its own point is allowed
            // in the preview; the turn's movement is then debited through the engine's own movement cooldown (test setup) to
            // 0.5 m, and the click comes on the very next frame: it must refuse with the live budget, nothing changed.
            var changed = new JObject();
            combat["budgetChanged"] = changed;
            yield return EndTurn(turn);
            TurnController next = null;
            for (int round = 0; round < 3 && next?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, next ?? turn, t => seen = t);
                if (seen != null) next = seen;
            }

            changed["aTurn"] = next?.Unit == a;
            if (next?.Unit == a)
            {
                Select(a);
                yield return Seconds(1f);
                yield return AimWindowWhileConfirming(a, next, terrain.PairChosen ? -forward : forward, combat);
                float? heightBefore = product.OwnedAltitude(a);
                yield return AimTo(a, a.Position, 13f, changed, "allowedPreview");
                float debit = Math.Max(0f, next.GetRemainingTime() - 0.5f / Math.Max(0.01f, a.CurrentSpeedMps));
                a.CombatState.Cooldown.MoveAction += debit;
                next.ActionsStates.UpdateMoveDistance();
                float remainingAfterDebit = next.GetRemainingTime();
                changed["debitSeconds"] = debit;
                changed["remainingMetresAfterDebit"] = remainingAfterDebit * a.CurrentSpeedMps;
                yield return CommitAim(a, a.Position, 13f, changed, "commit");
                yield return Seconds(1f);
                changed["heightAfter"] = product.OwnedAltitude(a);
                changed["remainingAfterClick"] = next.GetRemainingTime();
                Check("aim combat: a plan allowed in its preview and refused at the click after the movement left changed (the click reads the live budget; height and movement unchanged)",
                    (bool)changed["allowedPreview"]["allowed"] && (int)changed["commit"]["refused"] == 1 && ((string)changed["commit"]["lastOrder"] ?? "").Contains("not enough movement left")
                    && product.OwnedAltitude(a) == heightBefore && next.GetRemainingTime() == remainingAfterDebit, changed);
                yield return AimAroundObstacle(a, next, -forward, terrain, combat);
            }
            else
            {
                Check("aim combat: a plan allowed in its preview and refused at the click after the movement left changed", false, changed);
            }

            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            record["gameFrames"] = product.AimGameFrames;
            record["fallbackGameFrames"] = product.AimGameFrames - gameFramesBefore;
            Check("aim: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        /// <summary>
        /// Supplies the gesture's input to the product every frame while the scenario runs (so no frame falls back to the
        /// game's own input): the modifier, the pointer height and the world point under it, with one-shot click and Escape.
        /// </summary>
        private sealed class AimInjector : MonoBehaviour
        {
            public static ProductAccess Product;
            public static DestinationSample Destination;
            public static bool Modifier;
            public static float PointerY = AimPointerY;
            public static Vector3 Ground;
            public static bool ConfirmOnce;
            public static int ConfirmFrame = -1;

            /// <summary>Run on the frame of the click, just before it is delivered (the state the click commits on).</summary>
            public static Action OnConfirm;
            public static bool CancelOnce;
            public static bool OverUi;
            public static bool Running;

            private void Update()
            {
                if (!Running || Product == null) return;
                if (Destination != null) { Destination.Send(Product); return; }
                bool confirm = ConfirmOnce, cancel = CancelOnce;
                if (confirm)
                {
                    ConfirmFrame = Time.frameCount;
                    Action atClick = OnConfirm;
                    OnConfirm = null;
                    atClick?.Invoke();
                }

                ConfirmOnce = false;
                CancelOnce = false;
                Product.AimInject(Modifier, AimPointerX, PointerY, confirm, confirm, cancel, OverUi, new[] { Ground.x, Ground.y, Ground.z });
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private void StartInjector()
        {
            if (aimInjector != null) return;
            AimInjector.Product = product;
            AimInjector.Running = true;
            aimInjector = new GameObject("FlightHarnessAimInjector");
            aimInjector.AddComponent<AimInjector>();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopAimInjector", () =>
            {
                AimInjector.Running = false;
                if (aimInjector != null) UnityEngine.Object.Destroy(aimInjector);
                aimInjector = null;
            }));
        }

        private GameObject aimInjector;

        /// <summary>Ctrl down on the ground point, then the pointer moved by <paramref name="pixels"/>; the preview is recorded once the route is known.</summary>
        private IEnumerator AimTo(UnitEntityData unit, Vector3 ground, float pixels, JObject into, string label = "preview", float startY = AimPointerY, bool pointAsGiven = false)
        {
            StartInjector();
            AimInjector.Modifier = false;
            AimInjector.PointerY = startY;
            // The world point as the game's pointer gives it: on the floor, not at the flyer's height (unless a case gives
            // a point at a height of its own on purpose).
            if (!pointAsGiven) ground.y = unit.Position.y - (product.OwnedAltitude(unit) ?? 0f);
            AimInjector.Ground = ground;
            yield return Frames(3);
            AimInjector.Modifier = true;
            yield return Frames(2);
            for (int i = 0; i < 120 && product.AimActive && product.AimRouteMetres == null && (product.AimLabel ?? "").Contains("finding"); i++) yield return null;
            AimInjector.PointerY = startY + pixels;
            yield return Frames(10);
            into[label] = new JObject
            {
                ["active"] = product.AimActive, ["target"] = product.AimTarget, ["routeMetres"] = product.AimRouteMetres, ["sequence"] = product.AimSequenceName,
                ["costMetres"] = product.AimCostMetres, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel, ["capturing"] = product.AimCapturing,
                ["ground"] = product.AimGround == null ? null : new JArray(product.AimGround),
                ["routeState"] = product.AimRouteState,
            };
        }

        // Pro review R22: the aim as Flight reads input since 0.1.5 (ab15b7a removed the older Ctrl-aim path the helpers above
        // drive): the destination input focused, Ctrl held over the floor point, the pointer raised `rise` metres' worth of the
        // gesture; the preview recorded once its route is known.
        private DestinationSample destinationAim;

        private IEnumerator DestinationAim(UnitEntityData unit, Vector3 ground, float rise, JObject into, string label = "probe")
        {
            StartInjector();
            ground.y = unit.Position.y - (product.OwnedAltitude(unit) ?? 0f);
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(ground);
            destinationAim = new DestinationSample { Ground = ground, X = screen.x, Y = screen.y, Focused = true };
            AimInjector.Destination = destinationAim;
            yield return Frames(3);
            destinationAim.Ctrl = true;
            yield return Frames(3);
            float pixels = (5f + 60f * rise) * Screen.height / 1080f;
            for (float moved = 0f; moved < pixels; moved += 6f)
            {
                destinationAim.Y += Math.Min(6f, pixels - moved);
                yield return null;
            }
            for (int i = 0; i < 120 && product.AimActive && product.AimRouteMetres == null; i++) yield return null;
            yield return Frames(6);
            into[label] = new JObject
            {
                ["active"] = product.AimActive, ["target"] = product.AimTarget, ["routeMetres"] = product.AimRouteMetres, ["sequence"] = product.AimSequenceName,
                ["costMetres"] = product.AimCostMetres, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel,
                ["ground"] = product.AimGround == null ? null : new JArray(product.AimGround), ["routeState"] = product.AimRouteState,
            };
        }

        // The click on the aimed point through the game's ground click handler, Ctrl released after it, a second click when the
        // destination controls ask for the price to be confirmed; records the commit and the game's move orders.
        private IEnumerator DestinationCommit(Vector3 ground, JObject into, string label = "commit")
        {
            int orders = MoveOrderCounter.Count;
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, destinationAim?.Ground ?? ground, 0, false, false);
            yield return Frames(3);
            if (destinationAim != null) destinationAim.Ctrl = false;
            yield return Frames(3);
            bool again = false;
            if (product.AimOrdersCommitted == committed && (product.PlayerMessage ?? "").Contains("click again"))
            {
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, destinationAim?.Ground ?? ground, 0, false, false);
                again = true;
                yield return Frames(3);
            }
            into[label] = new JObject
            {
                ["committed"] = product.AimOrdersCommitted - committed, ["refused"] = product.AimOrdersRefused - refused, ["lastOrder"] = product.AimLastOrder,
                ["confirmedAgain"] = again, ["ordersBefore"] = orders, ["message"] = product.PlayerMessage,
            };
            yield return Seconds(0.3f);
            ((JObject)into[label])["moveOrders"] = MoveOrderCounter.Count - orders;
            into["moveOrders"] = MoveOrderCounter.Count - orders;
            AimInjector.Destination = null;
        }

        /// <summary>Releases Ctrl (the injector keeps supplying "no Ctrl").</summary>
        private IEnumerator ReleaseAim(int frames = 3)
        {
            AimInjector.Modifier = false;
            yield return Frames(frames);
        }

        /// <summary>The click while Ctrl is held, then Ctrl released; records move orders and whether the pointer was held.</summary>
        private IEnumerator CommitAim(UnitEntityData unit, Vector3 ground, float pixels, JObject into, string label = "commit")
        {
            int orders = MoveOrderCounter.Count;
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused;
            bool captured = product.AimCapturing;
            AimInjector.ConfirmOnce = true;
            yield return Frames(2);
            bool capturedAfter = product.AimCapturing;
            yield return Frames(2);
            yield return ReleaseAim();
            int frame = AimInjector.ConfirmFrame;
            bool heldOnClickFrames = frame > 0 && product.AimPointerHeldOnFrame(frame) && product.AimPointerHeldOnFrame(frame + 1);
            into["capturedAtClick"] = captured && capturedAfter && heldOnClickFrames;
            into[label] = new JObject
            {
                ["committed"] = product.AimOrdersCommitted - committed, ["refused"] = product.AimOrdersRefused - refused, ["lastOrder"] = product.AimLastOrder,
                ["capturedAtClick"] = captured && capturedAfter, ["confirmFrame"] = frame, ["pointerHeldOnClickFrames"] = heldOnClickFrames, ["ordersBefore"] = orders,
            };
            yield return Seconds(0.3f);
            ((JObject)into[label])["moveOrders"] = MoveOrderCounter.Count - orders;
            into["moveOrders"] = MoveOrderCounter.Count - orders;
        }

        // The committed route is the click's fresh search of the shown one: the same end (0.3 m) and every point within 0.5 m
        // of the preview's course, and the preview's within 0.5 m of it.
        private static bool SameRoute(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length < 6 || b.Length < 6) return false;
            var endA = new Vector2(a[a.Length - 3], a[a.Length - 1]);
            var endB = new Vector2(b[b.Length - 3], b[b.Length - 1]);
            if ((endA - endB).magnitude > 0.3f) return false;
            var pa = new List<Vector3>();
            for (int i = 0; i + 2 < a.Length; i += 3) pa.Add(new Vector3(a[i], a[i + 1], a[i + 2]));
            var pb = new List<Vector3>();
            for (int i = 0; i + 2 < b.Length; i += 3) pb.Add(new Vector3(b[i], b[i + 1], b[i + 2]));
            return MaxDeviation(pa, b) <= 0.5f && MaxDeviation(pb, a) <= 0.5f;
        }

        /// <summary>The largest horizontal distance of a sampled track from the route polyline (x,y,z triples).</summary>
        private static float MaxDeviation(List<Vector3> track, float[] route)
        {
            if (route == null || route.Length < 6 || track.Count == 0) return float.MaxValue;
            float worst = 0f;
            foreach (Vector3 p in track)
            {
                float best = float.MaxValue;
                for (int i = 0; i + 5 < route.Length; i += 3)
                {
                    var a = new Vector2(route[i], route[i + 2]);
                    var b = new Vector2(route[i + 3], route[i + 5]);
                    var q = new Vector2(p.x, p.z);
                    Vector2 ab = b - a;
                    float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                    best = Math.Min(best, (a + ab * t - q).magnitude);
                }

                worst = Math.Max(worst, best);
            }

            return worst;
        }

        /// <summary>Test setup: sets the turn's movement left (in metres) through the engine's own movement cooldown.</summary>
        private static void SetRemainingMetres(UnitEntityData unit, TurnController turn, float metres)
        {
            // Through the unit's live turn when that is a turn of this unit: a turn object kept by a scenario can be one
            // the game has already replaced, and a delta measured on it set the wrong budget (run 20261211T171410Z:
            // "20 ft left" where 9 m had been asked for). A replacement is counted (TurnReplacements).
            TurnController live = CurrentTurn;
            if (live != null && live.Unit == unit && !ReferenceEquals(live, turn))
            {
                TurnReplacements++;
                turn = live;
            }

            // The unit's turn is over (Sprint 08: an order that spends the movement to zero can end it): nothing to set.
            if (turn == null || live == null || live.Unit != unit || !ReferenceEquals(live, turn))
            {
                RemainingSetOnEndedTurn++;
                return;
            }

            float speed = Math.Max(0.01f, unit.CurrentSpeedMps);
            float delta = turn.GetRemainingTime() - metres / speed;
            unit.CombatState.Cooldown.MoveAction += delta;
            turn.ActionsStates.UpdateMoveDistance();
        }

        /// <summary>How often a scenario's kept turn object had been replaced by the game when the budget was set.</summary>
        private static int TurnReplacements;

        /// <summary>How often the budget was to be set on a turn of the unit that had already ended (nothing was set).</summary>
        private static int RemainingSetOnEndedTurn;

        private static IEnumerator WaitArrived(UnitEntityData unit, Vector3 point, float timeout)
        {
            for (float w = 0f; w < timeout; w += 0.1f)
            {
                if ((unit.Position - point).To2D().magnitude <= 0.6f && !unit.View.MovementAgent.IsReallyMoving) yield break;
                yield return Seconds(0.1f);
            }
        }

        private JObject Arrival(UnitEntityData unit, Vector3 point, float height) => new JObject
        {
            ["horizontalFromPoint"] = (unit.Position - point).To2D().magnitude,
            ["atPoint"] = (unit.Position - point).To2D().magnitude <= 0.6f,
            ["atHeight"] = ReachedStep(unit, height),
            ["probe"] = NativeProbe.Unit(unit, product),
        };
    }
}
