using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private const float AisleHigh = 5.5f;
        private static Vector3 AisleHome => new Vector3(20.25f, 1.4084f, 10.75f);
        private static Vector3 AisleGoal => new Vector3(20.25f, 1.41059f, 17.25f);
        private static Vector3 AisleUnder => new Vector3(20.5f, 1.4084f, 13.125f);
        private static Vector3 AisleWalk => new Vector3(20.25f, 1.4084f, 8.75f);
        private enum Passage { Tower, Stone, Throne }

        // Diagnostic sweep. The next order starts from the actual stop,
        // including when a strict endpoint check fails. No height grant
        // or apparent short stop is counted as a successful crossing.
        private IEnumerator AisleSweep(UnitEntityData a, UnitEntityData b, bool carpet = false)
        {
            var site = CeilingPoints.All.Single(p => p.Id == "TR2");
            var row = new JObject();
            yield return VisitPoint(site, row);
            if (!(bool)row["loaded"]) yield break;
            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("land after aisle survey", () => LandIfHeld(a)));
            yield return WithSourceWatch(AisleLegs(a, input, carpet), a, b);
        }

        private IEnumerator AisleLegs(UnitEntityData a, DestinationSample input, bool carpet)
        {
            Vector3 origin = carpet ? new Vector3(20.25f, 1.38f, 10.75f) : new Vector3(27.625f, 1.38289f, 1.5f);
            if (!Beneath(origin, origin.y, out RaycastHit floor)) yield break;
            yield return WorldStart(a, floor.point, "aisle");
            var launch = Outcome(a, "ascend");
            yield return Frames(12);
            if (!launch.Accepted || !ReachedStep(a, 0.5f) || product.PilotEnabled || !product.DestinationControls)
                yield break;
            int leg = 0;
            foreach (Vector3 bay in carpet ? new[]
            {
                new Vector3(20.25f, 10.75f, 17.25f), new Vector3(19.75f, 10.5f, 17f),
                new Vector3(20.5f, 10f, 17.5f), new Vector3(20f, 11f, 17f)
            } : new[]
            {
                new Vector3(27.625f, 1.5f, 7.75f), new Vector3(27.625f, 2.125f, 7f),
                new Vector3(27.375f, 1.375f, 7.5f), new Vector3(27.5f, 2f, 8.125f),
                new Vector3(27.6875f, 1.125f, 7.25f), new Vector3(27.625f, 1.75f, 7.5f),
                new Vector3(27.25f, 2.125f, 7f), new Vector3(27.0625f, 1.125f, 8f)
            })
                foreach (float z in new[] { bay.z, bay.y })
                {
                    if (!Beneath(new Vector3(bay.x, 1.38f, z), 1.38f, out RaycastHit hit)) yield break;
                    var trip = new Trip();
                    if (!Beneath(a.Position, floor.point.y, out RaycastHit here)) yield break;
                    yield return FlyOpening(a, input, "probe-" + (++leg), here.point, hit.point, trip);
                    if (!ReachedStep(a, 0.5f) || a.View.MovementAgent.IsReallyMoving || (int)trip.Row["orders"] != 1
                        || (float)trip.Row["miss"] >= 0.25f) yield break;
                }
            var land = Outcome(a, "land");
            yield return Frames(10);
            Check("aisle: finished", leg == (carpet ? 8 : 16) && land.Accepted && LandedState(a), new JObject { ["legs"] = leg });
        }

        private IEnumerator Crossing(UnitEntityData a, UnitEntityData b, Passage passage)
        {
            string mark = passage == Passage.Throne ? "TR2" : passage == Passage.Tower ? "SL5" : "VT2";
            var site = CeilingPoints.All.Single(p => p.Id == mark);
            var data = new JObject();
            yield return VisitPoint(site, data);
            if (!(bool)data["loaded"]) { Check("passage: loaded", false, data); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }

            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            Check("passage: loaded", !product.PilotEnabled && product.DestinationControls && !product.OwnedAltitude(a).HasValue,
                new JObject { ["site"] = mark, ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid, ["bystanders"] = clearedBystanders.Count });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("land after crossing", () => LandIfHeld(a)));
            yield return WithSourceWatch(CrossWithKeys(a, input, passage), a, b);
        }

        private IEnumerator Adjust(UnitEntityData a, DestinationSample input, string phase, int direction, float peak = 2.5f)
        {
            int orders = product.AimOrdersCommitted;
            int rolls = product.PilotCheckCounts[0];
            Vector3 before = a.Position;
            float height = direction == 1 ? peak : 0.5f;
            input.Ui = true;
            input.Ground = null;
            yield return Frames(5);
            int edits = Mathf.RoundToInt(peak - 0.5f);
            for (int i = 0; i < edits; i++)
            {
                input.Page = direction;
                yield return Frames(6);
            }
            yield return Frames(8);
            var row = new JObject { ["before"] = NativeProbe.V(before), ["target"] = product.AimTarget,
                ["line"] = product.AimLabel, ["sequence"] = product.AimSequenceName, ["edits"] = edits, ["direction"] = direction };
            bool offered = product.DestinationExplicit && product.AimAllowed && product.AimPreviewDrawn
                && product.AimSequenceName == "VerticalOnly" && Near(product.AimTarget ?? -1f, height)
                && (a.Position - before).magnitude < 0.002f && product.AimOrdersCommitted == orders;
            if (offered)
            {
                evidence.Shot(phase + "-preview");
                yield return Frames(3);
                input.Enter = true;
            }
            yield return Seconds(peak > 2.5f ? 2f : 0.85f);
            // FINAL r2 (20261231T081708Z, 081759Z): the 5 m climb was at 3.66 m and still rising after the fixed 2 s that sufficed
            // in S12; the step is now awaited for at most 4 s more (the conditions are unchanged).
            float settleAt = Time.realtimeSinceStartup;
            if (offered) yield return Until(4f, () => ReachedStep(a, height));
            row["extraSeconds"] = Math.Round(Time.realtimeSinceStartup - settleAt, 2);
            row["offered"] = offered;
            row["after"] = NativeProbe.V(a.Position);
            row["orders"] = product.AimOrdersCommitted - orders;
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["reached"] = product.OwnedAltitude(a);
            row["view"] = NativeProbe.V(a.View.transform.position);
            row["carrier"] = a.FlyHeight;
            Check("passage: " + phase, offered && ReachedStep(a, height) && (a.Position - before).To2D().magnitude < 0.002f
                && (int)row["orders"] == 1 && (int)row["rolls"] == 0 && !input.UiAcceptedSubmit, row);
        }

        private IEnumerator CrossWithKeys(UnitEntityData a, DestinationSample input, Passage passage, bool grantWings = true)
        {
            bool fort = passage == Passage.Tower;
            bool nave = passage == Passage.Throne;
            float highFeet = nave ? AisleHigh : 2.5f;
            Vector3 home = nave ? AisleHome : fort ? new Vector3(15f, 0.07034f, 0.5f) : South;
            Vector3 goal = nave ? AisleGoal : fort ? new Vector3(16.5f, -0.05974f, -5.25f) : North;
            yield return WorldStart(a, home, "opening", grantWings);
            var originalView = a.View;
            var originalArea = Game.Instance.CurrentlyLoadedArea;
            int all = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            var launch = Outcome(a, "ascend");
            yield return Frames(12);
            bool ready = launch.Accepted && ReachedStep(a, 0.5f) && (a.Position - home).To2D().magnitude <= 0.05f;
            Check("passage: hover", ready, new JObject { ["start"] = NativeProbe.V(a.Position), ["ground"] = NativeProbe.V(home) });
            if (!ready) yield break;
            yield return Adjust(a, input, "climb", 1, highFeet);
            foreach (bool reverse in new[] { false, true })
            {
                if (!ReachedStep(a, highFeet)) yield break;
                Vector3 start = reverse ? goal : home;
                Vector3 end = reverse ? home : goal;
                string side = reverse ? "back" : "out";
                // The Wizard can leave the recipient facing across the carpet. Face
                // the selected bay before preview so the native turn arc doesn't
                // skirt the measured point. No change between high and low orders.
                if (nave && !grantWings) a.Orientation = Quaternion.LookRotation(end - start).eulerAngles.y;
                Focus(a);
                yield return Frames(6);
                float body = Mathf.Max(a.Corpulence * 2f, 1.8f * a.View.GetSizeScale());
                var from = DecisionAt(start, highFeet, a.Corpulence, body);
                var to = DecisionAt(end, highFeet, a.Corpulence, body);
                var under = DecisionAt(nave ? AisleUnder : fort ? new Vector3(15.75f, 0.064f, -2f) : new Vector3(-1.25f, -7.9f, -51f), highFeet, a.Corpulence, body);
                var before = a.Position;
                int orders = product.AimOrdersCommitted, clicks = input.ClicksSent;
                int settlements = product.Settlements;
                float charged = product.AimGlideChargedMetres, bends = product.BendChargedMetres;
                input.Ui = false;
                input.Ground = end;
                input.X += 64f;
                yield return Seconds(0.9f);
                var block = new JObject { ["from"] = from["profile"], ["to"] = to["profile"], ["middle"] = under["profile"],
                    ["fromRoom"] = from["remaining"], ["toRoom"] = to["remaining"], ["throughRoom"] = under["remaining"],
                    ["startTop"] = from["top"], ["endTop"] = to["top"], ["middleTop"] = under["top"], ["middleSupport"] = under["support"], ["middleLift"] = under["lift"],
                    ["origin"] = NativeProbe.V(before), ["target"] = NativeProbe.V(end), ["snap"] = product.AimGround == null ? null : new JArray(product.AimGround),
                    ["line"] = product.AimLabel, ["height"] = product.AimTarget, ["allowed"] = product.AimAllowed,
                    ["red"] = product.AimDrawnRefused };
                bool reason = (product.AimLabel ?? "").Contains(nave ? "chandelier" : fort ? "watchtower" : "archway");
                evidence.Shot(side + "-refusal");
                yield return Frames(4);
                bool refused = !product.AimAllowed && product.AimDrawnRefused && Near(product.AimTarget ?? -1f, highFeet);
                refused &= !Game.Instance.Player.IsInCombat && !Game.Instance.IsPaused;
                if (refused) input.Mouse = true;
                yield return Seconds(0.6f);
                block["clicks"] = input.ClicksSent - clicks;
                block["exploration"] = !Game.Instance.Player.IsInCombat;
                block["held"] = ReachedStep(a, highFeet);
                block["travel"] = (a.Position - before).magnitude;
                block["orders"] = product.AimOrdersCommitted - orders;
                block["rolls"] = product.PilotCheckCounts[0] - rolls;
                block["settled"] = product.Settlements - settlements;
                block["extra"] = product.AimGlideChargedMetres - charged;
                block["bends"] = product.BendChargedMetres - bends;
                bool stayed = (int)block["settled"] == 0 && (float)block["extra"] == 0f && (float)block["bends"] == 0f
                    && (float)block["travel"] < 0.002f && (int)block["orders"] == 0 && (int)block["rolls"] == 0
                    && !a.View.MovementAgent.IsReallyMoving;
                Check("passage: " + side + " refusal", stayed && refused && reason && (bool)block["held"] && (bool)block["exploration"] && (int)block["clicks"] == 1
                    && (string)from["limit"] == "None" && (string)to["limit"] == "None" && (string)under["limit"] == "Passage", block);
                if (!stayed || !refused) yield break;
                input.Ui = true;
                input.Ground = null;
                yield return Frames(6);
                yield return Adjust(a, input, side + " descend", -1, highFeet);
                if (!ReachedStep(a, 0.5f)) yield break;
                var trip = new Trip();
                yield return FlyOpening(a, input, side, start, end, trip, underLight: nave);
                if (!trip.Passed) yield break;
                yield return Adjust(a, input, side + " rise", 1, highFeet);
                evidence.Shot(side + "-high");
                yield return Frames(6);
            }

            bool high = ReachedStep(a, highFeet);
            var land = Outcome(a, "land");
            yield return Frames(10);
            var down = a.Position;
            bool placed = high && land.Accepted && LandedState(a) && (down - home).magnitude <= 0.05f;
            Check("passage: land", placed && product.AimOrdersCommitted == all + 7 && product.PilotCheckCounts[0] == rolls
                && !product.AimCapturing, new JObject { ["home"] = NativeProbe.V(home), ["down"] = NativeProbe.V(down),
                    ["view"] = NativeProbe.V(a.View.transform.position), ["carrier"] = a.FlyHeight, ["orders"] = product.AimOrdersCommitted - all,
                    ["rolls"] = product.PilotCheckCounts[0] - rolls, ["high"] = high, ["released"] = LandedState(a) });
            if (!placed) yield break;
            evidence.Shot("crossing-landed");
            yield return Frames(5);
            var walk = new Trip();
            var away = nave ? AisleWalk : fort ? new Vector3(15f, 0.1f, 2.5f) : new Vector3(-1.25f, -7.964f, -55.75f);
            yield return ObserveTrip(a, away, down.y, 0f, walk);
            bool continuous = ReferenceEquals(a.View, originalView) && ReferenceEquals(originalArea, Game.Instance.CurrentlyLoadedArea);
            walk.Row["sameViewAndArea"] = continuous;
            Check("passage: walk", walk.Passed && continuous && LandedState(a), walk.Row);
            evidence.Shot("crossing-walk");
            yield return Frames(5);
        }


        private IEnumerator PlayHall(UnitEntityData a, UnitEntityData b)
        {
            var point = CeilingPoints.All.Single(p => p.Id == "PA1");
            var data = new JObject();
            yield return VisitPoint(point, data);
            if (!(bool)data["loaded"]) { Check("gallery: loaded", false, data); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }

            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            Check("gallery: loaded", !product.PilotEnabled && product.DestinationControls && !product.OwnedAltitude(a).HasValue,
                new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("land after gallery", () => LandIfHeld(a)));
            yield return WithSourceWatch(GalleryInput(a, input), a, b);
        }

        private IEnumerator GalleryInput(UnitEntityData a, DestinationSample input)
        {
            yield return WorldStart(a, HallBegin, "gallery orders");
            var up = Outcome(a, "ascend");
            yield return Frames(8);
            Check("gallery: low", up.Accepted && ReachedStep(a, 0.5f), new JObject { ["point"] = NativeProbe.V(a.Position) });
            if (!up.Accepted || !ReachedStep(a, 0.5f)) yield break;
            evidence.Shot("gallery-hover");
            yield return Frames(5);
            yield return Adjust(a, input, "gallery climb", 1);
            if (!ReachedStep(a, 2.5f)) yield break;
            var flight = new Trip();
            yield return FlyOpening(a, input, "gallery", HallBegin, HallEnd, flight, 2.5f);
            var down = Outcome(a, "land");
            yield return Frames(8);
            bool landed = down.Accepted && LandedState(a) && (a.Position - HallEnd).magnitude <= 0.05f;
            Check("gallery: landing", flight.Passed && landed, new JObject { ["point"] = NativeProbe.V(a.Position),
                ["target"] = NativeProbe.V(HallEnd), ["error"] = (a.Position - HallEnd).magnitude,
                ["carrier"] = a.FlyHeight, ["view"] = NativeProbe.V(a.View.transform.position) });
            if (!landed) yield break;
            Focus(a);
            yield return Frames(7);
            evidence.Shot("gallery-down");
            var walk = new Trip();
            // Continue forward after landing, instead of reversing to the
            // earlier start. The separate baseline return remains unchanged.
            yield return ObserveTrip(a, new Vector3(-45.5f, HallEnd.y, HallEnd.z), HallEnd.y, 0f, walk);
            Check("gallery: forward walk", walk.Passed, walk.Row);
            evidence.Shot("gallery-walk");
            yield return Frames(5);
        }

        private IEnumerator FlyOpening(UnitEntityData a, DestinationSample input, string side, Vector3 start, Vector3 end, Trip trip, float height = 0.5f, bool underLight = false)
        {
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], clicks = input.ClicksSent;
            input.X += 60f;
            input.Ground = end;
            input.Ui = false;
            yield return Seconds(0.8f);
            bool shown = product.AimAllowed && product.AimPreviewDrawn && product.AimSequenceName == "MoveOnly"
                && Near(product.AimTarget ?? -1f, height);
            var row = trip.Row;
            row["green"] = shown;
            row["height"] = height;
            row["fromError"] = (a.Position - start).To2D().magnitude;
            row["line"] = product.AimLabel;
            row["snap"] = product.AimGround == null ? null : new JArray(product.AimGround);
            row["start"] = NativeProbe.V(a.Position);
            row["target"] = NativeProbe.V(end);
            evidence.Shot(side + "-low");
            yield return Frames(4);
            if (shown) input.Mouse = true;
            Vector3 last = a.Position;
            float range = (last - end).To2D().magnitude, length = 0f, peak = 0f, corrected = 0f, floor = start.y, lift = 0f;
            // A height failure stays red but must not hide the reverse
            // leg if the actor actually arrived safely. Keep the original
            // independent height check on every frame, including the sill.
            bool supported = true, exactHeight = true, photographed = false;
            var samples = new JArray();
            Vector3? pathEnd = null;
            float bodyHeight = Mathf.Max(2f * a.Corpulence, 1.8f * a.View.GetSizeScale());
            float until = Time.realtimeSinceStartup + 5.5f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                Vector3 p = a.Position;
                var route = a.View.AgentASP.Path?.vectorPath;
                if (route != null && route.Count > 0) pathEnd = route[route.Count - 1];
                length += (p - last).To2D().magnitude;
                last = p;
                if (!Beneath(p, floor, out RaycastHit contact) || !Physics.SphereCast(contact.point + Vector3.up * 0.65f,
                    0.4f, Vector3.down, out RaycastHit rim, 1f, NativeProbe.GroundMask)) supported = false;
                else
                {
                    floor = contact.point.y;
                    float extra = Mathf.Max(0f, 0.25f - rim.distance);
                    lift = Mathf.Max(lift, extra);
                    float error = p.y - floor - height;
                    samples.Add(new JObject { ["frame"] = Time.frameCount, ["entity"] = NativeProbe.V(p),
                        ["view"] = NativeProbe.V(a.View.transform.position), ["floor"] = floor, ["sphere"] = floor + extra,
                        ["carrier"] = a.FlyHeight, ["bodyTop"] = p.y + bodyHeight, ["error"] = error,
                        ["support"] = contact.collider.name, ["scene"] = contact.collider.gameObject.scene.name });
                    peak = Mathf.Max(peak, Mathf.Abs(a.View.transform.position.y - floor - height));
                    peak = Mathf.Max(peak, Mathf.Abs(error));
                    corrected = Mathf.Max(corrected, Mathf.Abs(error - extra));
                }
                exactHeight &= ReachedStep(a, height);
                supported &= Near(product.OwnedAltitude(a) ?? -1f, height) && Near(a.FlyHeight, height)
                    && (a.View.transform.position - p).magnitude < 0.005f;
                if (!photographed && length > 0.43f * range)
                {
                    evidence.Shot(side + "-under");
                    photographed = true;
                }
                if (length >= range - 0.05f && !a.View.MovementAgent.IsReallyMoving) break;
            }
            input.Ui = true;
            input.Ground = null;
            yield return Frames(12);
            float miss = (a.Position - end).To2D().magnitude;
            row["final"] = NativeProbe.V(a.Position);
            row["view"] = NativeProbe.V(a.View.transform.position);
            row["carrier"] = a.FlyHeight;
            row["range"] = range;
            row["travel"] = length;
            row["miss"] = miss;
            row["peak"] = peak;
            row["lift"] = lift;
            row["contactError"] = corrected;
            row["supported"] = supported;
            row["orders"] = product.AimOrdersCommitted - orders;
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["command"] = product.AimLastOrder;
            row["frames"] = samples.Count;
            row["samples"] = samples;
            // A waypoint on either side is insufficient. The horizontal
            // footprint must actually pass beneath a measured triangle.
            row["nearLight"] = samples.Count(v =>
            {
                float x = (float)v["entity"][0] - AisleUnder.x;
                float z = (float)v["entity"][2] - AisleUnder.z;
                return x * x + z * z <= a.Corpulence * a.Corpulence;
            });
            row["body"] = bodyHeight;
            row["radius"] = a.Corpulence;
            if (pathEnd.HasValue) row["pathEndpoint"] = NativeProbe.V(pathEnd.Value);
            trip.Passed = (!underLight || (int)row["nearLight"] > 0) && (float)row["fromError"] <= 0.05f && shown && supported && input.ClicksSent == clicks + 1 && (int)row["orders"] == 1
                && (int)row["rolls"] == 0 && length >= range - 0.05f && miss <= 0.05f && photographed
                && ReachedStep(a, height) && corrected <= 0.05f && pathEnd.HasValue && samples.Count >= 5
                && !a.Commands.Raw.Any(c => c is UnitMoveTo && !c.IsFinished)
                && !a.View.MovementAgent.IsReallyMoving && !product.AimCapturing;
            Check("passage: " + side + " arrival", trip.Passed, row);
            Check("passage: " + side + " height", trip.Passed && exactHeight && peak <= 0.05f && corrected <= 0.05f,
                new JObject { ["ray"] = peak, ["exactHeight"] = exactHeight, ["contact"] = corrected, ["lift"] = lift });
        }
    }
}
