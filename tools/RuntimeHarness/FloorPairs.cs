using System;
using System.Collections;
using System.Collections.Generic;
using Path = System.IO.Path;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FloorPairs(UnitEntityData a, UnitEntityData b, bool guarded)
        {
            PlacementProbe.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopFloorProbe", () =>
            {
                PlacementProbe.Watch = null;
                PlacementProbe.Trace = null;
                LandIfHeld(a, b);
            }));
            // Sprint 24 (Codex R1-F9): the Wings-only default path, every experimental option recorded and off (spell flight too).
            var settings = new JObject { ["destinations"] = product.DestinationControls, ["pilot"] = product.PilotEnabled, ["spellFlight"] = product.SpellFlightOption,
                ["unsourcedOverride"] = product.AllowUnsourcedFlight };
            Check("floor: ordinary settings", !product.DestinationControls && !product.PilotEnabled && !product.SpellFlightOption && !product.AllowUnsourcedFlight, settings);
            foreach (string id in new[] { "VT6", "TR2", "SL1" })
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var load = new JObject();
                yield return VisitPoint(point, load);
                var guess = new Vector3(point.X, point.Y, point.Z);
                if (!(bool)load["loaded"] || a.View == null || product.OwnedAltitude(a).HasValue
                    || !LowHit(guess, out RaycastHit floor))
                {
                    Check("floor setup: " + id, false, load);
                    yield break;
                }

                if (id == "SL1")
                    foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
                    {
                        clearedBystanders.Add(u);
                        u.IsInGame = false;
                    }

                yield return WithSourceWatch(FloorArea(a, id, floor.point, guarded), a, b);
                if (product.OwnedAltitude(a).HasValue) yield break;
            }
        }

        private static bool LowHit(Vector3 at, out RaycastHit hit) =>
            Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out hit, 5f, NativeProbe.GroundMask);

        // Seek a new control without replacing the recorded seam. The full
        // diameter plus 0.2 m either side includes both end caps and drift.
        private static bool WideStrip(Vector3 origin, out Vector3 start, out Vector3 end)
        {
            start = end = origin;
            for (int r = 2; r <= 36; r++)
            for (int i = 0; i < 32; i++)
            {
                Vector3 p = origin + Quaternion.Euler(0f, i * 11.25f, 0f) * Vector3.forward * r;
                if ((Node(p) - p).To2D().magnitude > 0.05f || !LowHit(p, out RaycastHit root)
                    || Mathf.Abs(root.point.y - origin.y) > 0.8f) continue;
                p = root.point;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 dir = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward;
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    bool clear = true;
                    for (int j = -6; j <= 26 && clear; j++)
                    for (int s = -6; s <= 6; s++)
                    {
                        Vector3 q = p + dir * (j * 0.1f) + side * (s * 0.1f);
                        if (!LowHit(q, out RaycastHit hit) || hit.collider != root.collider
                            || Mathf.Abs(hit.point.y - p.y) > 0.025f
                            || (s == 0 && (Node(q) - q).To2D().magnitude > 0.05f)
                            || Physics.Raycast(q + Vector3.up * 14f, Vector3.down, 13.8f, NativeProbe.GroundMask))
                        {
                            clear = false;
                            break;
                        }
                    }

                    if (!clear) continue;
                    start = p;
                    end = p + dir * 2f;
                    return true;
                }
            }

            return false;
        }

        private IEnumerator FloorArea(UnitEntityData a, string id, Vector3 start, bool guarded)
        {
            Vector3? target = TwoMetreTarget(start, id == "VT6");
            if (!target.HasValue)
            {
                Check("floor setup: no leg " + id, false, new JObject());
                yield break;
            }

            float high = id == "VT6" ? 5f : 9f;
            if (id == "SL1")
            {
                if (WideStrip(start, out Vector3 wide, out Vector3 end))
                {
                    yield return MatchedLegs(a, "sky", wide, end);
                    if (guarded)
                    {
                        yield return OrdinaryRoof(a, wide, end);
                        yield return ReplacementPlacement(a, wide, end, foreign: true);
                        if (product.Active && product.OwnedCount == 0)
                            yield return ReplacementPlacement(a, wide, end, foreign: false);
                    }
                }
                else Check("floor: sky strip", false, new JObject());
                // The seam strip crosses two navmesh pieces: the game's own walk there bends off the straight line by about
                // 0.2 m with nothing owned (forced paths apply in turn-based combat only), so the flyer is judged against the
                // walker's own path across it, not an absolute 5 cm (Pro review R22).
                if (!guarded) yield return MatchedLegs(a, "seam", start, target.Value, .3f);
                yield break;
            }

            if (id == "TR2")
            {
                // The earlier diagonal ended against scenery. Use a clear
                // heading into the central aisle for the independent move.
                Vector3 aisle = start + Vector3.left * 2f;
                if ((Node(aisle) - aisle).To2D().magnitude <= 0.05f) target = aisle;
            }

            if (guarded)
            {
                if (id == "TR2") yield return GroundReference(a, target.Value, Vector3.Lerp(start, target.Value, 0.5f));
                yield return RefuseHigh(a, id, start, target.Value, high);
            }
            else
            {
                // Under the floor above, 5 m and 9 m are refused since Sprint 12 (a different floor; r01-floor-guard asserts the
                // refusal): the legs fly at the highest height that fits here instead (Pro review R22).
                float fit = high;
                yield return FitHeight(a, start, high, h => fit = h);
                high = fit;
                // Each release precedes the next reset. Only the final
                // independent flight receives an induced placement.
                if (id == "TR2") yield return FloorLeg(a, id + "-idle", start, start, high);
                yield return FloorLeg(a, id + "-travel", start, target.Value, high);
                yield return FloorLeg(a, id + "-induced", start, start, high, induced: true);
            }
            // Keep the original high leg. Seek a second strip under the
            // same overhead surface, away from the takeoff ridge.
            Vector3 lowEnd = target.Value;
            if (id == "VT6")
            {
                for (int i = 0; i <= 6; i++)
                {
                    Vector3 q = Vector3.Lerp(start, target.Value, i * 0.1f);
                    if (!LowHit(q, out RaycastHit low)) continue;
                    Vector3? end = LowRoute(low.point);
                    if (!end.HasValue) continue;
                    start = low.point;
                    lowEnd = end.Value;
                    break;
                }
            }
            yield return FloorLeg(a, id + "-low", start, lowEnd, 0.5f, walkAway: true);
            if (guarded && id == "TR2" && !product.OwnedAltitude(a).HasValue)
            {
                yield return FloorLeg(a, id + "-ordinary", start, lowEnd, 0.5f, walkAway: true, nativeWalk: true);
                // Keep both original return checks. Separately test a full
                // exit along the open aisle after another landing.
                if (!product.OwnedAltitude(a).HasValue)
                    yield return FloorLeg(a, id + "-exit", start, lowEnd, 0.5f, walkAway: true, nativeWalk: true);
            }
        }

        // Identical walk before takeoff in this area. Compare the command's
        // termination with the post-landing walks without moving the target.
        private IEnumerator GroundReference(UnitEntityData a, Vector3 from, Vector3 raw)
        {
            a.Commands.InterruptAll();
            a.Position = from;
            Select(a);
            Game.Instance.IsPaused = false;
            yield return Seconds(0.6f);
            Vector3 target = Node(raw);
            a.Orientation = Quaternion.LookRotation(target - from).eulerAngles.y;
            Vector3 before = a.Position;
            var move = new UnitMoveTo(target, 0f);
            var samples = new JArray();
            bool grounded = true;
            float until = Time.realtimeSinceStartup + 2f;
            a.Commands.Run(move);
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                grounded &= !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f);
                var agent = a.View.AgentASP;
                samples.Add(new JArray(Time.frameCount, a.Position.x, a.Position.z, a.View.transform.position.x,
                    agent.IsReallyMoving, agent.NearTheEnd, move.IsFinished, Time.unscaledDeltaTime));
            }

            float miss = (a.Position - target).To2D().magnitude;
            Check("floor: TR2-ground", grounded && (before - from).To2D().magnitude < 0.05f && (target - raw).To2D().magnitude < 0.05f
                && move.IsFinished && miss <= WalkMissMetres && (a.View.transform.position - target).To2D().magnitude <= WalkMissMetres,
                new JObject { ["start"] = NativeProbe.V(before), ["target"] = NativeProbe.V(target), ["miss"] = miss,
                    ["grounded"] = grounded, ["finished"] = move.IsFinished, ["samples"] = samples, ["end"] = NativeProbe.V(a.Position) });
        }

        private IEnumerator ReplacementPlacement(UnitEntityData a, Vector3 start, Vector3 end, bool foreign)
        {
            a.Commands.InterruptAll();
            string label = foreign ? "floor: replacement takeover" : "floor: view replacement";
            string why = product.TryTakeOff(a, 0.5f);
            yield return Frames(8);
            if (why != null || !ReachedStep(a, 0.5f))
            {
                Check(label, false, new JObject { ["launch"] = why });
                yield break;
            }

            // Simulate the missing-view interval synchronously. The same
            // live entity receives a real new view via the load API. Run
            // after all other checks in the final area. No save or reload.
            var previous = a.View;
            string identity = a.UniqueId;
            var property = typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("View");
            long cursor = product.EventsRecorded;
            bool pending = false;
            try
            {
                property.SetValue(a, null, null);
                if (foreign)
                {
                    activationChange.Record(product.Active, false);
                    product.SetEnabled(false);
                    pending = !product.Active;
                }
                else
                {
                    unloadAttempted = true;
                    result["unloadAttempted"] = true;
                    unloadFirstReturned = product.InvokeRegisteredUnload();
                    if (unloadFirstReturned == true) ConfirmUnloaded();
                    pending = unloadFirstReturned == false;
                }
                pending &= product.PendingReleaseCount == 1 && product.OwnedCount == 1
                    && product.HostRunning && product.CarrierHookReady && Near(a.FlyHeight, 0f);
            }
            finally
            {
                property.SetValue(a, previous, null);
            }

            a.AttachToViewOnLoad(null);
            a.View.transform.SetParent(previous.transform.parent, false);
            a.View.transform.position = start;
            a.View.transform.rotation = previous.transform.rotation;
            a.Position = start;
            Game.Instance.UI.SelectionManager.ForceCreateMarks();
            bool changed = !ReferenceEquals(a.View, previous) && identity == a.UniqueId;
            UnityEngine.Object.Destroy(previous.gameObject);
            if (foreign)
            {
                // The test owns only its own write. Keep it in place until
                // the pending release and the replacement have been sampled.
                int oldCount = product.ForeignWritesObserved;
                bool stillPending = product.PendingReleaseCount == 1;
                harnessCarrierWrite = 1.75f;
                a.FlyHeight = 1.75f;
                bool observed = product.ForeignWritesObserved > oldCount;
                yield return Frames(3);
                int count = NewEvents(cursor).Count(e => e.Contains(" released "));
                bool yielded = product.PendingReleaseCount == 0 && product.OwnedCount == 0;
                float held = a.FlyHeight;
                var at = a.Position;
                var view = a.View.transform.position;
                yield return Frames(12);
                bool once = count == 1 && NewEvents(cursor).Count(e => e.Contains(" released ")) == 1;
                bool intact = held == 1.75f && a.FlyHeight == held;
                bool cleaned = RestoreHarnessCarrier();
                product.SetEnabled(activationChange.Before);
                if (product.Active == activationChange.Before) activationChange.Settled();
                yield return Frames(12);
                Check(label, pending && stillPending && observed && changed && yielded && once && intact
                    && cleaned && product.Active && Near(a.FlyHeight, 0f) && (a.Position - start).magnitude < 0.05f,
                    new JObject { ["pending"] = pending, ["pendingAtWrite"] = stillPending, ["observed"] = observed,
                        ["changed"] = changed, ["releases"] = count, ["once"] = once, ["yielded"] = yielded,
                        ["held"] = held, ["intact"] = intact, ["entity"] = NativeProbe.V(at),
                        ["view"] = NativeProbe.V(view), ["cleaned"] = cleaned, ["enabled"] = product.Active });
                yield break;
            }
            yield return Seconds(1f);
            bool done = product.OwnedCount == 0 && product.PendingReleaseCount == 0 && product.HostRunning
                && Near(a.FlyHeight, 0f) && (a.Position - start).magnitude <= 0.05f && (a.View.transform.position - start).magnitude <= 0.05f;
            int releases = NewEvents(cursor).Count(e => e.Contains(" released "));
            bool unloadedNow = done && product.InvokeRegisteredUnload();
            if (unloadedNow) ConfirmUnloaded();
            if (done) a.Commands.Run(new UnitMoveTo(end, 0f));
            yield return Seconds(2f);
            float miss = (a.Position - end).magnitude;
            Check("floor: view replacement", pending && changed && done && releases == 1 && unloadedNow && !product.CarrierHookReady
                && !product.HostRunning && miss <= 0.05f && (a.View.transform.position - a.Position).magnitude < 0.01f, new JObject
                {
                    ["pending"] = pending, ["changed"] = changed, ["done"] = done, ["releases"] = releases,
                    ["unloaded"] = unloadedNow, ["walkMiss"] = miss, ["from"] = NativeProbe.V(start), ["to"] = NativeProbe.V(a.Position)
                });
        }

        // Native path search in both directions. This temporary obstacle is
        // not added to the navigation graph. The guard must see an actual
        // move and the same route must work once the obstruction is removed.
        private IEnumerator OrdinaryRoof(UnitEntityData a, Vector3 start, Vector3 end)
        {
            a.Commands.InterruptAll();
            a.Position = start;
            Select(a);
            yield return Seconds(0.6f);
            string launch = product.TryTakeOff(a, 0.5f);
            yield return Seconds(0.4f);
            var roof = new GameObject("temporary low beam");
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeBeam", () =>
            {
                if (roof != null) UnityEngine.Object.Destroy(roof);
            }));
            roof.transform.position = (start + end) * 0.5f + Vector3.up * 1.95f;
            roof.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.1f, 0.6f);
            yield return Frames(5);
            Vector3 before = a.Position;
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            bool ordinary = !product.DestinationControls && !product.PilotEnabled && !Game.Instance.Player.IsInCombat;
            string previous = product.PlayerMessage;
            var move = new UnitMoveTo(end, 0f);
            a.Commands.Run(move);
            float far = 0f, until = Time.realtimeSinceStartup + 1.4f;
            string feedback = null;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                far = Mathf.Max(far, (a.Position - before).magnitude, (a.View.transform.position - before).magnitude);
                string message = product.PlayerMessage;
                if (message != null && message != previous && (message.Contains("different floor") || message.Contains("clearance")))
                    feedback = message;
            }
            bool stopped = !a.View.MovementAgent.IsReallyMoving && !move.IsRunning && move.IsFinished;
            bool kept = ReachedStep(a, 0.5f);
            roof.SetActive(false);
            yield return Frames(5);
            a.Commands.Run(new UnitMoveTo(end, 0f));
            float peak = 0f;
            until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                if (!LowHit(a.Position, out RaycastHit low)) peak = 100f;
                else peak = Mathf.Max(peak, Mathf.Abs(a.Position.y - low.point.y - 0.5f),
                    Mathf.Abs(a.View.transform.position.y - low.point.y - 0.5f));
            }
            Vector3 arrival = a.Position;
            bool landed = product.Land(a);
            yield return Frames(6);
            Vector3 down = a.Position;
            if (landed) a.Commands.Run(new UnitMoveTo(start, 0f));
            yield return Seconds(2f);
            float back = (a.Position - start).magnitude;
            var data = new JObject
            {
                ["ordinary"] = ordinary, ["feedback"] = feedback, ["blockedTravel"] = far,
                ["start"] = NativeProbe.V(before), ["target"] = NativeProbe.V(end),
                ["stopped"] = stopped, ["flightHeld"] = kept, ["arrival"] = NativeProbe.V(arrival),
                ["distance"] = (arrival - before).To2D().magnitude, ["miss"] = (arrival - end).To2D().magnitude,
                ["peak"] = peak, ["landed"] = landed, ["down"] = NativeProbe.V(down), ["walkMiss"] = back,
                ["rolls"] = product.PilotCheckCounts[0] - rolls, ["orders"] = product.AimOrdersCommitted - orders
            };
            Check("floor: native unforced move", ordinary && launch == null && kept && move.ForcedPath == null
                && feedback != null && stopped && far < 0.002f && peak <= 0.05f && (float)data["miss"] <= 0.05f
                && Near((float)data["distance"], 2f, 0.05f) && landed && (down - end).magnitude <= 0.05f
                && back <= 0.05f && !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f)
                && (int)data["rolls"] == 0 && (int)data["orders"] == 0 && !product.AimCapturing, data);
            UnityEngine.Object.Destroy(roof);
        }

        private IEnumerator RefuseHigh(UnitEntityData a, string id, Vector3 start, Vector3 end, float high)
        {
            a.Commands.InterruptAll();
            a.Position = start;
            Select(a);
            Game.Instance.IsPaused = false;
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], id + "-refusal");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(0.7f);
            Focus(a);
            var data = new JObject { ["requested"] = high, ["position"] = NativeProbe.V(a.Position) };
            bool grounded = !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f) && (a.Position - start).magnitude <= 0.05f;
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            long cursor = product.EventsRecorded;
            string why = product.TryTakeOff(a, high);
            data["reason"] = why;
            yield return Frames(8);
            bool unchanged = !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f)
                && (a.Position - start).magnitude <= 0.05f && (a.View.transform.position - start).magnitude <= 0.05f
                && product.AimOrdersCommitted == orders && product.PilotCheckCounts[0] == rolls;
            data["events"] = new JArray(NewEvents(cursor));
            Check("floor refusal: " + id, grounded && !product.PilotEnabled && !product.DestinationControls && unchanged
                && why != null && (why.Contains("floor") || why.Contains("clearance") || why.Contains("unverified"))
                && !NewEvents(cursor).Any(e => e.Contains(" takeoff ")), data);
            LandIfHeld(a);
            if (id != "VT6") yield break;

            string low = product.TryTakeOff(a, 0.5f);
            StartDestinationInput();
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(end);
            var input = new DestinationSample { Ground = end, X = screen.x, Y = screen.y };
            AimInjector.Destination = input;
            yield return Seconds(0.8f);
            var edit = new JObject { ["initial"] = product.AimLabel, ["position"] = NativeProbe.V(a.Position) };
            // With the destination controls off (the guarded run's ordinary settings) a still pointer draws no preview since
            // 0.1.5; only the Ctrl edit does (Pro review R22). The low takeoff itself must be accepted.
            bool lowShown = low == null;
            // Pro review R22: the height drawn up by Ctrl and the pointer (0.1.5 gave the wheel back to the camera), 5 m worth of
            // the gesture under the floor above: Sprint 16 stops the drag at the highest height that fits here, labelled
            // quietly (the indoor limit, or ground only where no hover fits), instead of drawing a refused 5.5 m. Escape then
            // leaves without an order.
            input.Ctrl = true;
            yield return Frames(3);
            float pixels = (5f + 60f * 5f) * Screen.height / 1080f;
            for (float moved = 0f; moved < pixels; moved += 8f)
            {
                input.Y += Math.Min(8f, pixels - moved);
                yield return null;
            }
            yield return Frames(6);
            input.Ctrl = false;
            yield return Seconds(0.6f);
            edit["high"] = product.AimLabel;
            edit["target"] = product.AimTarget;
            string label = product.AimLabel ?? "";
            bool refused = product.AimTarget < 5f && !product.AimDrawnRefused
                && (label.Contains("indoor limit") || label.Contains("overhead") || label.Contains("ground only"));
            input.Escape = true;
            yield return Frames(5);
            input.Ui = true;
            yield return Frames(5);
            edit["orders"] = product.AimOrdersCommitted - orders;
            edit["rolls"] = product.PilotCheckCounts[0] - rolls;
            edit["clicks"] = input.ClicksSent;
            edit["after"] = NativeProbe.V(a.Position);
            edit["released"] = !product.AimCapturing && !product.AimCommitPending && !product.AimDescentPending;
            Check("floor aimed: VT6", lowShown && refused && input.ClicksSent == 0 && (bool)edit["released"]
                && (int)edit["orders"] == 0 && (int)edit["rolls"] == 0 && ReachedStep(a, 0.5f)
                && (a.Position - start).To2D().magnitude < 0.01f && !a.View.MovementAgent.IsReallyMoving, edit);
            AimInjector.Destination = null;
            product.SetDestinationControls(false);
            Vector3 p = a.Position - Vector3.up * 0.5f;
            float r = a.Corpulence;
            bool hit = Physics.SphereCast(p + Vector3.up * (r + 0.3f), r, Vector3.down, out RaycastHit rim, r + 0.5f,
                NativeProbe.GroundMask, QueryTriggerInteraction.Ignore);
            string landing = product.Command(a, "land");
            // Landing is a timed order (since Sprint 12): waited for, up to 4 s.
            for (float w = 0f; w < 4f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
            yield return Frames(6);
            Check("floor: ridge landing", hit && !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f)
                && (a.Position - start).magnitude <= 0.05f && (a.View.transform.position - start).magnitude <= 0.05f,
                new JObject { ["landing"] = landing, ["radius"] = r, ["lift"] = 0.3f - rim.distance,
                    ["up"] = rim.normal.y, ["floor"] = NativeProbe.V(start), ["position"] = NativeProbe.V(a.Position) });
        }

        // Pro review R22: where the game's own walk on the ground ends (no flight involved, approach radius 0.3 m): 0.031-0.085 m
        // from its target in Sprints 12 to 16. The 0.05 m once used passed only by chance.
        private const float WalkMissMetres = 0.12f;

        private static Vector3? LowRoute(Vector3 start)
        {
            for (int i = 0; i < 32; i++)
            {
                Vector3 dir = Quaternion.Euler(0, i * 11.25f, 0) * Vector3.forward;
                bool clear = true;
                for (int j = 0; j <= 80; ++j)
                {
                    Vector3 p = start + dir * (j * 0.025f);
                    if ((Node(p) - p).To2D().magnitude > 0.05f || !LowHit(p, out RaycastHit hit)
                        || Mathf.Abs(hit.point.y - start.y) > 0.4f
                        || !Physics.Raycast(p + Vector3.up * 7f, Vector3.down, 2f, NativeProbe.GroundMask)
                        || !Physics.SphereCast(hit.point + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim, 1f, NativeProbe.GroundMask)
                        || rim.distance < 0.21f)
                    {
                        clear = false;
                        break;
                    }
                }

                if (clear) return start + dir * 2f;
            }

            return null;
        }

        private IEnumerator MatchedLegs(UnitEntityData a, string name, Vector3 start, Vector3 end, float walkMiss = 0.05f)
        {
            var ground = new JObject();
            var air = new JObject();
            yield return FloorLeg(a, name + "-ground", start, end, 0f, report: ground, missTolerance: walkMiss);
            yield return FloorLeg(a, name + "-air", start, end, 9f, report: air, missTolerance: walkMiss);
            // The flyer's path is the walker's: the same start, heading and speed, and (where the walk itself bends) the same
            // miss and drift within 0.1 m; elsewhere both within 0.2 m of the straight line.
            bool sameWalk = walkMiss > 0.05f
                ? Mathf.Abs((float)ground["miss"] - (float)air["miss"]) < 0.1f && Mathf.Abs((float)ground["drift"] - (float)air["drift"]) < 0.1f
                : (float)ground["drift"] < 0.2f && (float)air["drift"] < 0.2f;
            Check("floor pair: " + name, (bool?)ground["completed"] == true && (bool?)air["completed"] == true
                && Near((float)ground["heading"], (float)air["heading"], 0.001f)
                && Near((float)ground["speed"], (float)air["speed"], 0.001f)
                && Mathf.Abs((float)ground["x0"] - (float)air["x0"]) < 0.002f
                && Mathf.Abs((float)ground["z0"] - (float)air["z0"]) < 0.002f
                && sameWalk,
                new JObject { ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(end) });
        }

        // The highest height (in 0.5 m steps from `high`) a takeoff here is accepted at, the flyer landed again after.
        private IEnumerator FitHeight(UnitEntityData a, Vector3 start, float high, Action<float> found)
        {
            a.Commands.InterruptAll();
            LandIfHeld(a);
            a.Position = start;
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fit");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Game.Instance.IsPaused = false;
            yield return Seconds(0.6f);
            float h = high;
            for (; h > 0.5f; h -= 0.5f)
            {
                if (product.TryTakeOff(a, h) == null) break;
                yield return Frames(2);
            }
            h = Math.Max(0.5f, h);
            for (float w = 0f; w < 6f && !ReachedStep(a, h); w += .1f) yield return Seconds(.1f);
            LandIfHeld(a);
            for (float w = 0f; w < 4f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
            yield return Seconds(0.5f);
            found(h);
        }

        private IEnumerator FloorLeg(UnitEntityData a, string name, Vector3 start, Vector3 target, float height,
            bool induced = false, bool walkAway = false, JObject report = null, bool nativeWalk = false, float missTolerance = 0.05f)
        {
            bool walk = (target - start).To2D().magnitude > 1.9f;
            var data = report ?? new JObject();
            var trace = new JArray();
            var rows = new JArray();
            data["target"] = NativeProbe.V(target);
            data["start"] = NativeProbe.V(start);
            data["height"] = height;
            data["samples"] = rows;
            data["casts"] = trace;
            a.Commands.InterruptAll();
            LandIfHeld(a);
            a.Position = start;
            Select(a);
            WriterTrace.Trace(a.View);
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], name);
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Game.Instance.IsPaused = false;
            yield return Seconds(0.6f);
            Focus(a);
            yield return Frames(5);
            Vector3 before = a.Position;
            data["before"] = NativeProbe.V(before);
            data["x0"] = before.x;
            data["z0"] = before.z;
            data["speed"] = a.CurrentSpeedMps;
            if (Game.Instance.Player.IsInCombat || Game.Instance.IsPaused || product.OwnedAltitude(a).HasValue
                || (before - start).magnitude > 0.05f || (a.View.transform.position - start).magnitude > 0.05f)
            {
                Check("floor: " + name, false, data);
                yield break;
            }

            var dir = (target - start).To2D().normalized;
            var film = name == "VT6-travel" || name == "VT6-low" ? new ClipRecorder(640, 0.95f) : null;
            float filmEnd = Time.realtimeSinceStartup + 3.5f;
            if (film != null) a.View.StartCoroutine(film.Record(3.2f));
            PlacementProbe.Watch = a.View;
            PlacementProbe.Trace = trace;
            float peak = 0f, drift = 0f, idle = 0f, footprint = 0f;
            bool valid = true, seen = true;
            int movingFrames = 0;
            void Sample(string phase, float requested)
            {
                Vector3 p = a.Position;
                Vector3 at = new Vector3(p.x, start.y, p.z);
                bool hit = LowHit(at, out RaycastHit bottom);
                float error = hit ? p.y - bottom.point.y - requested : 100f;
                float body = a.View.transform.position.y;
                float? owned = product.OwnedAltitude(a);
                float width = 0f;
                // Sample across the actual sphere footprint including start and
                // end caps. The native full sphere contact is logged separately.
                if (phase == "travel")
                {
                    movingFrames++;
                    Vector2 xz = (at - start).To2D();
                    drift = MaxAbs(drift, xz.x * dir.y - xz.y * dir.x);
                    for (int i = -4; i <= 4; ++i)
                    for (int j = -4; j <= 4; ++j)
                    {
                        if (i * i + j * j > 16) continue;
                        if (!LowHit(at + new Vector3(i, 0, j) * 0.1f, out RaycastHit rim)) width = 100f;
                        else width = MaxAbs(width, rim.point.y - bottom.point.y);
                    }
                    footprint = Mathf.Max(footprint, width);
                }

                seen &= hit && !Game.Instance.IsPaused && !Game.Instance.Player.IsInCombat && Near(a.FlyHeight, requested)
                    && (requested == 0f ? !owned.HasValue : owned.HasValue && Near(owned.Value, requested));
                valid &= seen && Near(p.y, body, 0.002f);
                if (phase == "hold") idle = MaxAbs(idle, error);
                peak = MaxAbs(peak, error);
                rows.Add(new JObject
                {
                    ["phase"] = phase, ["frame"] = Time.frameCount, ["x"] = p.x, ["z"] = p.z,
                    ["low"] = hit ? (float?)bottom.point.y : null, ["y"] = p.y, ["view"] = body,
                    ["owned"] = owned, ["carrier"] = a.FlyHeight, ["error"] = error,
                    ["relief"] = width, ["casts"] = trace.Count
                });
            }

            PlacementProbe.Phase = "takeoff";
            if (height > 0f) data["command"] = product.TryTakeOff(a, height);
            Sample("takeoff", height);
            PlacementProbe.Phase = "hold";
            for (int i = 0; i < 24; i++) { yield return null; Sample("hold", height); }
            data["hold"] = idle;
            valid &= (a.Position - start).To2D().magnitude < 0.05f;

            if (walk && seen)
            {
                PlacementProbe.Phase = "travel";
                // Native steering inherits facing from the last trial unless
                // we put both runs on the same incoming bearing.
                a.Orientation = Quaternion.LookRotation(target - start).eulerAngles.y;
                data["heading"] = a.Orientation;
                data["speed"] = a.CurrentSpeedMps;
                var move = new UnitMoveTo(target, 0f) { ForcedPath = new ForcedPath(new List<Vector3> { start, target }) };
                a.Commands.Run(move);
                float deadline = Time.realtimeSinceStartup + 4f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    Sample("travel", height);
                    if ((target - a.Position).To2D().magnitude <= 0.05f) break;
                }
                PlacementProbe.Phase = "arrival";
                for (int i = 0; i < 12; i++) { yield return null; Sample("arrival", height); }
            }

            float miss = (a.Position - target).To2D().magnitude;
            float travel = (a.Position - before).To2D().magnitude;
            bool Saw(string writer, string kind) => trace.Any(t => (string)t["writer"] == writer && (string)t["cast"] == kind
                && (bool)t["hit"] && (int)t["mask"] == NativeProbe.GroundMask);
            bool completed = seen && miss <= missTolerance && (height == 0f || Saw("place", "ray"))
                && (!walk || (movingFrames >= 2 && Near(travel, 2f, Math.Max(0.05f, missTolerance)) && Saw("move", "ray") && Saw("move", "sphere")));
            data["completed"] = completed;
            data["miss"] = miss;
            data["distance"] = travel;
            data["drift"] = drift;
            data["footprint"] = footprint;
            data["natural"] = peak;
            a.Commands.InterruptAll();
            if (induced)
            {
                PlacementProbe.Phase = "induced";
                a.View.ForcePlaceAboveGround();
                Sample("induced", height);
                data["induced"] = (float)rows.Last["error"];
            }

            PlacementProbe.Phase = "landing";
            if (height > 0f) data["land"] = product.Land(a);
            Sample("landing", 0f);
            for (int i = 0; i < 8; i++) { yield return null; Sample("released", 0f); }
            data["released"] = !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f);
            data["release"] = NativeProbe.V(a.Position);
            data["releaseError"] = (float)rows.Last["error"];
            if (walkAway && completed && (bool)data["released"])
            {
                PlacementProbe.Phase = "walkAway";
                // Use the same walkable snap a ground click receives. Keep
                // the reference and actual endpoint, including misses.
                Vector3 raw = name == "TR2-exit" ? target + Vector3.left * 1.5f : Vector3.Lerp(start, target, 0.5f);
                start = Node(raw);
                data["rawWalkTarget"] = NativeProbe.V(raw);
                data["walkSnap"] = (raw - start).To2D().magnitude;
                valid &= (float)data["walkSnap"] < 0.05f && (a.Position - start).To2D().magnitude > 0.85f;
                data["walkBackTarget"] = NativeProbe.V(start);
                a.Orientation = Quaternion.LookRotation(start - target).eulerAngles.y;
                var walkCommand = new UnitMoveTo(start, 0f);
                if (!nativeWalk) walkCommand.ForcedPath = new ForcedPath(new List<Vector3> { a.Position, start });
                data["gamePath"] = nativeWalk;
                data["groundedBeforeWalk"] = !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f);
                Vector3? lastPathPoint = null;
                data["walkFrom"] = NativeProbe.V(a.Position);
                data["walkHeading"] = a.Orientation;
                data["walkSpeed"] = a.CurrentSpeedMps;
                a.Commands.Run(walkCommand);
                var terminal = new JArray();
                float finish = Time.realtimeSinceStartup + 2f;
                float lastX = a.Position.x;
                while (Time.realtimeSinceStartup < finish)
                {
                    yield return null;
                    var route = a.View.AgentASP.Path?.vectorPath;
                    if (route != null && route.Count > 0) lastPathPoint = route[route.Count - 1];
                    Vector3 v = a.View.transform.position;
                    if (lastX == a.Position.x && a.Position.x == v.x) continue;
                    lastX = a.Position.x;
                    terminal.Add(new JArray(Time.frameCount, a.Position.x, v.x, a.Position.z, v.z, a.FlyHeight,
                        a.View.MovementAgent.IsReallyMoving, walkCommand.IsFinished, Time.unscaledDeltaTime));
                }

                data["walkStop"] = NativeProbe.V(a.Position);
                data["walkIdle"] = !a.View.MovementAgent.IsReallyMoving;
                if (name.StartsWith("TR2-")) valid &= lastPathPoint.HasValue && (bool)data["walkIdle"];
                data["walkView"] = NativeProbe.V(a.View.transform.position);
                if (lastPathPoint.HasValue) data["walkPathEnd"] = NativeProbe.V(lastPathPoint.Value);
                data["walkSamples"] = terminal;
                data["finished"] = walkCommand.IsFinished;
                data["viewMiss"] = (a.View.transform.position - start).To2D().magnitude;
                Sample("walkAway", 0f);
                valid &= (bool)data["groundedBeforeWalk"] && (bool)data["finished"] && (float)data["viewMiss"] <= WalkMissMetres;
                data["walkBackMiss"] = (a.Position - start).To2D().magnitude;
                // As near as the game's own walk gets (TR2-ground: 0.03-0.09 m with nothing owned; its approach radius is 0.3 m).
                valid &= (float)data["walkBackMiss"] <= WalkMissMetres;
            }
            else valid &= !walkAway;
            if (film != null)
            {
                while (Time.realtimeSinceStartup < filmEnd) yield return null;
                data["bytes"] = film.Save(Path.Combine(evidence.Directory, "clips", name + ".gif"));
            }

            PlacementProbe.Trace = null;
            PlacementProbe.Watch = null;
            data["peak"] = peak;
            data["valid"] = valid;
            evidence.WriteJson("floor-" + name + ".json", data);
            // The height held within 5 cm, or within the floor's own relief under the footprint where that is more (a hover
            // over uneven floor keeps its height over the support, not over every bump).
            Check("floor: " + name, valid && completed && peak <= Math.Max(Math.Max(0.05f, missTolerance), footprint) && (bool)data["released"]
                && (height == 0f || (bool?)data["land"] == true)
                && (!name.StartsWith("sky-", StringComparison.Ordinal) || footprint <= 0.05f), data);
        }
    }
}
