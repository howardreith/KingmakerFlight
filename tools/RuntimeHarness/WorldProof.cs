using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Path = System.IO.Path;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // The same observations run on the parent product and its successor.
        // No mesh from the authoring pass is loaded here. No path is supplied.
        private sealed class Trip
        {
            public readonly JObject Row = new JObject();
            public bool Passed;
        }

        private static bool Beneath(Vector3 position, float prior, out RaycastHit low) =>
            Physics.Raycast(new Vector3(position.x, prior + 0.52f, position.z), Vector3.down, out low, 1.05f,
                NativeProbe.GroundMask) && Mathf.Abs(low.point.y - prior) <= 0.45f;

        private static class Work
        {
            public static long Contacts, Bodies, Low;
            public static void Install(HarmonyInstance harmony, Type probe)
            {
                foreach (string method in new[] { "Contact", "Obstructed", "Low" })
                {
                    const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                    harmony.Patch(probe.GetMethod(method, flags), new HarmonyMethod(typeof(Work).GetMethod("Count" + method, flags)));
                }
            }

            private static void CountContact() => Contacts++;
            private static void CountObstructed() => Bodies++;
            private static void CountLow() => Low++;
        }

        private static readonly Func<long> Allocated = Counter();

        private static Func<long> Counter()
        {
            MethodInfo method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes);
            if (method == null) return null;
            try
            {
                var read = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
                read();
                return read;
            }
            catch (Exception) { return null; }
        }

        private IEnumerator ObserveTrip(UnitEntityData a, Vector3 end, float floor, float height, Trip result,
            bool stationary = false, bool refused = false, JArray samples = null)
        {
            Vector3 start = a.Position;
            float range = (end - start).To2D().magnitude;
            Vector3 snap = Node(end);
            float initialFloor = floor;
            float peak = 0f, far = 0f, length = 0f;
            int frames = 0;
            bool supported = true;
            float[] times = new float[900];
            var unit = a.View;
            float radius = a.Corpulence;
            float body = Mathf.Max(2f * radius, 1.8f * unit.GetSizeScale());
            string previous = product.PlayerMessage;
            int rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted;
            var cmd = stationary ? null : new UnitMoveTo(snap, 0f);
            float contactPeak = 0f, highestLift = 0f;
            Vector3? nativeEnd = null;
            long lows = Work.Low, bodies = Work.Bodies, contacts = Work.Contacts;
            Vector3 last = start;
            float deadline = Time.realtimeSinceStartup + (stationary ? 1.2f : refused ? 1.7f : 3f + range / a.CurrentSpeedMps);
            long startBytes = Allocated?.Invoke() ?? 0;
            long heap = GC.GetTotalMemory(false);
            if (cmd != null) a.Commands.Run(cmd);
            while (Time.realtimeSinceStartup < deadline && frames < times.Length)
            {
                yield return null;
                times[frames++] = Time.unscaledDeltaTime * 1000f;
                Vector3 p = a.Position;
                var route = unit.AgentASP.Path?.vectorPath;
                if (route != null && route.Count > 0) nativeEnd = route[route.Count - 1];
                far = Mathf.Max(far, (p - start).To2D().magnitude);
                length += (p - last).To2D().magnitude;
                last = p;
                if (!Beneath(p, floor, out RaycastHit hit)) supported = false;
                else
                {
                    floor = hit.point.y;
                    if (Physics.SphereCast(hit.point + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim,
                        1f, NativeProbe.GroundMask))
                    {
                        float lift = Mathf.Max(0f, 0.25f - rim.distance);
                        if (samples != null)
                        {
                            var map = LocalMapArea.GetClosest(hit.point);
                            samples.Add(new JObject
                            {
                                ["frame"] = Time.frameCount, ["entity"] = NativeProbe.V(p),
                                ["view"] = NativeProbe.V(unit.transform.position), ["floor"] = floor,
                                ["sphere"] = floor + lift, ["lift"] = lift, ["top"] = p.y + body,
                                ["mechanical"] = a.FlyHeight, ["requested"] = height, ["support"] = hit.collider.name,
                                ["scene"] = hit.collider.gameObject.scene.name, ["part"] = map?.AreaPart?.AssetGuid,
                                ["rayError"] = p.y - floor - height, ["contactError"] = p.y - floor - lift - height
                            });
                        }
                        highestLift = Mathf.Max(highestLift, lift);
                        contactPeak = Mathf.Max(contactPeak, Mathf.Abs(p.y - floor - lift - height));
                    }
                    else supported = false;
                    peak = Mathf.Max(peak, Mathf.Abs(p.y - floor - height));
                    peak = Mathf.Max(peak, Mathf.Abs(unit.transform.position.y - floor - height));
                    peak = Mathf.Max(peak, Mathf.Abs(a.FlyHeight - height));
                }

                if (!refused && cmd != null && frames >= 8 && cmd.IsFinished && !unit.MovementAgent.IsReallyMoving) break;
            }
            long bytes = (Allocated?.Invoke() ?? 0) - startBytes;
            long growth = GC.GetTotalMemory(false) - heap;
            Array.Sort(times, 0, frames);
            float miss = (a.Position - end).To2D().magnitude;
            bool held = height > 0f ? Near(product.OwnedAltitude(a) ?? -1f, height) : !product.OwnedAltitude(a).HasValue;
            bool ended = !unit.MovementAgent.IsReallyMoving && (cmd == null || cmd.IsFinished);
            string message = product.PlayerMessage;
            bool reason = !string.IsNullOrEmpty(message) && message != previous;
            result.Passed = frames >= 5 && supported && held && ended && peak <= 0.05f && (snap - end).To2D().magnitude <= 0.05f
                && (stationary ? far <= 0.005f : refused ? far <= 0.002f && reason : miss <= 0.05f && length >= range - 0.05f)
                && product.PilotCheckCounts[0] == rolls && orders == product.AimOrdersCommitted;
            var r = result.Row;
            r["start"] = NativeProbe.V(start);
            r["target"] = NativeProbe.V(end);
            r["snap"] = NativeProbe.V(snap);
            r["final"] = NativeProbe.V(a.Position);
            r["view"] = NativeProbe.V(unit.transform.position);
            r["carrier"] = a.FlyHeight;
            r["owned"] = product.OwnedAltitude(a);
            r["ended"] = ended;
            r["held"] = held;
            r["support"] = supported;
            r["startY"] = initialFloor;
            r["endY"] = floor;
            r["height"] = height;
            r["body"] = body;
            r["radius"] = radius;
            r["range"] = range;
            r["travel"] = length;
            r["far"] = far;
            r["miss"] = miss;
            r["peak"] = peak;
            r["contactPeak"] = contactPeak;
            r["highestLift"] = highestLift;
            if (nativeEnd.HasValue) r["nativeEnd"] = NativeProbe.V(nativeEnd.Value);
            r["rolls"] = product.PilotCheckCounts[0] - rolls;
            r["orders"] = product.AimOrdersCommitted - orders;
            r["feedback"] = message;
            r["frames"] = frames;
            r["medianMs"] = times[frames / 2];
            r["p95Ms"] = times[frames * 95 / 100];
            r["managedBytes"] = Allocated == null ? (long?)null : bytes;
            r["heapDelta"] = growth;
            r["lowSamples"] = Work.Low - lows;
            r["bodySamples"] = Work.Bodies - bodies;
            r["placementSamples"] = Work.Contacts - contacts;
        }

        private IEnumerator WorldStart(UnitEntityData a, Vector3 p, string name, bool grantWings = true)
        {
            a.Commands.InterruptAll();
            LandIfHeld(a);
            Game.Instance.IsPaused = false;
            // An area can arrive in the game's Pause mode (seen in the tavern): resumed before the flyer is placed.
            for (float w = 0f; w < 10f && Game.Instance.CurrentMode != Kingmaker.GameModes.GameModeType.Default; w += .1f)
            {
                Game.Instance.IsPaused = false;
                // A pause still pending ignores IsPaused; the mode itself is stopped (as the game's own cheat does).
                if (Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Pause) Game.Instance.StopMode(Kingmaker.GameModes.GameModeType.Pause);
                yield return SecondsRealtime(.1f);
            }
            a.Position = p;
            Select(a);
            if (grantWings)
            {
                var wings = GrantWingsAbility(a, DiagnoseWings[0][2], name);
                if (wings != null && !wings.IsOn) wings.IsOn = true;
            }
            yield return Seconds(0.8f);
            Focus(a);
            yield return Frames(8);
        }

        private IEnumerator WorldRun(UnitEntityData a, UnitEntityData b, bool access)
        {
            var point = CeilingPoints.All.First(p => p.Id == "PA1");
            var data = new JObject();
            yield return VisitPoint(point, data);
            if (!(bool)data["loaded"]) { Check("room: palace loaded", false, data); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }

            Work.Install(harmony, product.Assembly.GetType("KingmakerFlight.Native.FloorProbe", true));
            Check("room: palace loaded", !product.DestinationControls && !product.PilotEnabled && a.View != null,
                new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid, ["bystanders"] = clearedBystanders.Count });
            yield return AuditBay("carpet", -46f, -20f, -4.25f, -1.5f, 1.44f);
            yield return AuditBay("atrium", -62.5f, -59.25f, -7.5f, -6f, 1.44f);
            yield return WithSourceWatch(Hall(a, access), a, b);
            if (!access && !product.OwnedAltitude(a).HasValue) yield return AuditDoor(a);
        }

        private IEnumerator Hall(UnitEntityData a, bool access)
        {
            Vector3 begin = HallBegin, end = HallEnd;
            yield return WorldStart(a, begin, "hall-ground");
            var ground = new Trip();
            yield return ObserveTrip(a, end, begin.y, 0f, ground);
            Check("timing: grounded", ground.Passed && (begin - a.Position).To2D().magnitude > 1f, ground.Row);

            yield return WorldStart(a, begin, "hall-low");
            var launch = Outcome(a, "ascend");
            yield return Frames(8);
            var hover = new Trip();
            yield return ObserveTrip(a, begin, begin.y, 0.5f, hover, stationary: true);
            Check("timing: hover", launch.Accepted && hover.Passed, hover.Row);
            var low = new Trip();
            yield return ObserveTrip(a, end, begin.y, 0.5f, low);
            Check("timing: moving", low.Passed && (int)low.Row["placementSamples"] > 0, low.Row);
            var down = Outcome(a, "land");
            yield return Frames(6);
            if (!down.Accepted || !LandedState(a)) { Check("access: landing", false, new JObject()); yield break; }
            yield return WorldStart(a, begin, "hall-climb");
            launch = Outcome(a, "ascend");
            yield return Frames(10);
            Vector3 origin = a.Position;
            bool takeoff = launch.Accepted && ReachedStep(a, 0.5f) && (origin - begin).To2D().magnitude <= 0.05f;
            int rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted;
            string change = product.TrySetAltitude(a, 2.5f);
            yield return Frames(10);
            var result = new JObject
            {
                ["origin"] = NativeProbe.V(origin), ["target"] = NativeProbe.V(end),
                ["start"] = NativeProbe.V(a.Position), ["takeoff"] = takeoff,
                ["height"] = product.OwnedAltitude(a), ["carrier"] = a.FlyHeight,
                ["request"] = 2.5f, ["change"] = change, ["rolls"] = product.PilotCheckCounts[0] - rolls,
                ["orders"] = product.AimOrdersCommitted - orders, ["access"] = access
            };
            if (access)
            {
                var decision = DecisionAt(begin, 2.5f, a.Corpulence, Mathf.Max(2f * a.Corpulence, 1.8f * a.View.GetSizeScale()));
                result["profile"] = decision["profile"];
                result["remaining"] = decision["remaining"];
                result["top"] = decision["top"];
                result["floorScene"] = decision["floorScene"];
                result["floor"] = decision["floor"];
                result["lift"] = decision["lift"];
            }
            bool expected = access ? (string)result["profile"] == "Palace gallery" && change == null && ReachedStep(a, 2.5f)
                : change != null && change.Contains("unverified") && ReachedStep(a, 0.5f);
            Check("access: same climb", takeoff && expected && (int)result["orders"] == 0 && (int)result["rolls"] == 0, result);
            if (!expected) { LandIfHeld(a); yield break; }
            var air = new Trip();
            yield return ObserveTrip(a, end, begin.y, access ? 2.5f : 0.5f, air);
            if (access)
            {
                Focus(a);
                yield return Frames(6);
                evidence.Shot("gallery-flight");
                yield return Frames(4);
            }
            Check("access: hall travel", air.Passed, air.Row);
            down = Outcome(a, "land");
            yield return Frames(10);
            bool placed = down.Accepted && LandedState(a) && (a.Position - end).magnitude <= 0.05f;
            var walk = new Trip();
            walk.Row["landing"] = NativeProbe.V(a.Position);
            walk.Row["landingView"] = NativeProbe.V(a.View.transform.position);
            walk.Row["landingError"] = (a.Position - end).magnitude;
            walk.Row["landingCarrier"] = a.FlyHeight;
            walk.Row["speed"] = a.CurrentSpeedMps;
            if (placed)
            {
                // Match the starting bearing as in the outdoor comparison.
                // No steering correction, teleport or supplied path during the walk.
                a.Orientation = Quaternion.LookRotation(begin - end).eulerAngles.y;
                yield return Frames(5);
                walk.Row["heading"] = a.Orientation;
                yield return ObserveTrip(a, begin, end.y, 0f, walk);
            }
            walk.Row["placed"] = placed;
            Check("access: landing", placed && walk.Passed && !product.AimCapturing, walk.Row);
        }


        private IEnumerator DoorTrial(UnitEntityData a)
        {
            var door = AtriumDoor();
            if (door == null || door.IsOpen) { Check("door: closed boundary", false, new JObject()); yield break; }
            Vector3 entry = new Vector3(-51.25f, 1.3f, -2.85f);
            yield return WorldStart(a, entry, "closed");
            Vector3 limit = ObstacleAnalyzer.TraceAlongNavmesh(entry, HallEnd);
            string launch = product.TryTakeOff(a, 0.5f);
            yield return Frames(7);
            if (launch != null) { Check("door: closed boundary", false, new JObject { ["reason"] = launch }); yield break; }
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            var walk = new UnitMoveTo(HallEnd, 0f);
            bool closed = !door.IsOpen;
            float doorX = door.transform.position.x;
            float last = Mathf.Max(a.Position.x, a.View.transform.position.x);
            a.Commands.Run(walk);
            float until = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                closed &= door != null && !door.IsOpen;
                last = Mathf.Max(last, Mathf.Max(a.Position.x, a.View.transform.position.x));
            }
            Vector3 final = a.Position;
            bool held = ReachedStep(a, 0.5f);
            bool moving = a.View.AgentASP.IsReallyMoving || a.View.MovementAgent.IsReallyMoving;
            bool queued = a.Commands.Raw.Any(c => c is UnitMoveTo && !c.IsFinished);
            bool ended = walk.IsFinished && !moving && !queued;
            bool denied = DoorObservation.Denied(closed, limit.x, last, doorX, walk.IsFinished, moving, queued);
            if (!ended) a.Commands.InterruptAll();
            var down = Outcome(a, "land");
            yield return Frames(8);
            Check("door: closed boundary", denied && held && door != null && !door.IsOpen && !a.View.AgentASP.IsReallyMoving
                && !a.Commands.Raw.Any(c => c is UnitMoveTo && !c.IsFinished)
                && (final - HallEnd).To2D().magnitude > 4f && product.AimOrdersCommitted == orders && product.PilotCheckCounts[0] == rolls
                && down.Accepted && LandedState(a), new JObject
                {
                    ["start"] = NativeProbe.V(entry), ["target"] = NativeProbe.V(HallEnd), ["trace"] = NativeProbe.V(limit),
                    ["closed"] = closed, ["furthestX"] = last, ["doorX"] = doorX,
                    ["moving"] = moving, ["queued"] = queued, ["cleanupNeeded"] = !ended, ["denied"] = denied, ["last"] = NativeProbe.V(final),
                    ["miss"] = (final - HallEnd).To2D().magnitude, ["ended"] = ended, ["down"] = NativeProbe.V(a.Position)
                });
        }

        private IEnumerator ReachBay(UnitEntityData a)
        {
            var p = new Vector3(-61.5f, 1.44f, -6.75f);
            var q = new Vector3(-60.0f, 1.44f, -6.75f);
            yield return WorldStart(a, p, "atrium carpet");
            a.Orientation = 90f;
            yield return Frames(5);
            var decision = DecisionAt(p, 2.5f, a.Corpulence, Mathf.Max(2f * a.Corpulence, 1.8f * a.View.GetSizeScale()));
            var flight = new Trip();
            var launch = Outcome(a, "ascend");
            yield return Frames(8);
            string change = product.TrySetAltitude(a, 2.5f);
            yield return Frames(6);
            var endpoint = DecisionAt(q, 2.5f, a.Corpulence, Mathf.Max(2f * a.Corpulence, 1.8f * a.View.GetSizeScale()));
            if (launch.Accepted && change == null && ReachedStep(a, 2.5f))
                yield return ObserveTrip(a, p, p.y, 2.5f, flight, stationary: true);
            var disputed = new Trip();
            if (flight.Passed) yield return ObserveTrip(a, q, p.y, 2.5f, disputed, refused: true);
            disputed.Row["limit"] = endpoint["limit"];
            bool stopped = disputed.Passed && (string)endpoint["limit"] == "Unverified"
                && ((string)disputed.Row["feedback"] ?? "").Contains("unverified") && ReachedStep(a, 2.5f)
                && !a.Commands.Raw.Any(c => c is UnitMoveTo && !c.IsFinished);
            Check("room: atrium boundary", stopped, disputed.Row);
            var down = Outcome(a, "land");
            yield return Frames(8);
            flight.Row["profile"] = decision["profile"];
            flight.Row["top"] = decision["top"];
            flight.Row["remaining"] = decision["remaining"];
            flight.Row["change"] = change;
            flight.Row["down"] = NativeProbe.V(a.Position);
            flight.Row["downView"] = NativeProbe.V(a.View.transform.position);
            flight.Row["landingError"] = (a.Position - p).magnitude;
            flight.Row["landingCarrier"] = a.FlyHeight;
            Check("room: atrium hover", (string)decision["profile"] == "Atrium carpet" && flight.Passed
                && down.Accepted && LandedState(a) && (a.Position - p).magnitude < 0.05f, flight.Row);
        }

        private IEnumerator Galleries(UnitEntityData a, UnitEntityData b)
        {
            yield return WorldRun(a, b, true);
            if (product.OwnedAltitude(a).HasValue) yield break;
            yield return WithSourceWatch(DoorTrial(a), a, b);
            if (product.OwnedAltitude(a).HasValue) yield break;
            // Separate site fixture. No claim of passage through the door.
            yield return WithSourceWatch(ReachBay(a), a, b);
        }

        private static Vector3 HallBegin => new Vector3(-36f, 1.440024f, -2.85f);
        private static Vector3 HallEnd => new Vector3(-44f, 1.440024f, -2.85f);

        // Independent, denser grid. Include the four boundaries and a set
        // of centres shifted by half a cell from the authoring samples.
        private IEnumerator AuditBay(string name, float west, float east, float south, float north, float y)
        {
            int layer = FreePhysicsLayer();
            var root = new GameObject(ProbeRoot);
            var rows = new JArray();
            int missing = 0;
            float least = float.PositiveInfinity;
            int nx = Mathf.CeilToInt((east - west) / 0.25f);
            int nz = Mathf.CeilToInt((north - south) / 0.25f);
            const string palace = "bf9dbc2998849ee40bbdba9cb40a7d4c";
            const string plan = "IrovettiPalace_Mechanics", floorScene = "IrovettiPalace_Static";
            // Independent expected extents. Changing a collection loop cannot
            // silently shrink a region while leaving its permission intact.
            var admission = name == "carpet"
                ? new RoomAdmission(palace, palace, plan, floorScene, -46f, -20f, -4.25f, -1.5f, 1.41f, 1.47f, 7.31f, 104, 11, true)
                : new RoomAdmission(palace, palace, plan, floorScene, -62.5f, -59.25f, -7.5f, -6f, 1.41f, 1.48f, 9.43f, 13, 6, true);
            try
            {
                var copies = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                    .GroupBy(d => d.Source).Select(g => g.OrderByDescending(d => d.IsCollider).First())
                    .Select(d => SurveyCopy(d, layer, root)).ToList();
                Physics.SyncTransforms();
                for (int phase = 0; phase < 2; phase++)
                for (int i = 0; i <= nx - phase; i++)
                for (int j = 0; j <= nz - phase; j++)
                {
                    var p = new Vector3(Mathf.Lerp(west, east, (i + 0.5f * phase) / nx),
                        y, Mathf.Lerp(south, north, (j + 0.5f * phase) / nz));
                    if (!Beneath(p, y, out RaycastHit low))
                    {
                        missing++;
                        continue;
                    }

                    var map = LocalMapArea.GetClosest(p);
                    float? surface = SurfaceAbove(low.point, copies);
                    if (surface.HasValue) least = Mathf.Min(least, surface.Value);
                    else missing++;
                    bool clear = Physics.Raycast(low.point + Vector3.up * 4.5f, Vector3.down, out RaycastHit test, 5f,
                        NativeProbe.GroundMask) && Mathf.Abs(test.point.y - low.point.y) <= 0.01f;
                    bool contact = Physics.SphereCast(low.point + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim,
                        1f, NativeProbe.GroundMask);
                    admission.Add(new RoomAdmission.Sample
                    {
                        Area = Game.Instance.CurrentlyLoadedArea.AssetGuid, Part = map?.AreaPart?.AssetGuid,
                        Map = map?.gameObject.scene.name, Surface = low.collider.gameObject.scene.name,
                        X = p.x, Z = p.z, Floor = low.point.y, Up = low.normal.y, Overhead = surface,
                        Snap = (Node(p) - low.point).To2D().magnitude, Placement = clear,
                        Lift = contact ? (float?)(0.25f - rim.distance) : null
                    });
                    rows.Add(new JArray(p.x, low.point.y, p.z, surface, clear, contact ? (float?)(0.25f - rim.distance) : null,
                        map?.AreaPart?.AssetGuid, map?.gameObject.scene.name, low.collider.gameObject.scene.name,
                        (Node(p) - low.point).To2D().magnitude, phase, low.normal.y));
                }
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            yield return Frames(2);
            var report = new JObject { ["name"] = name, ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid,
                ["rows"] = rows, ["missing"] = missing, ["lowest"] = least };
            evidence.WriteJson("audit-" + name + ".json", report);
            Check("grant: " + name, root == null && missing == 0 && admission.Refusal == null,
                new JObject { ["expected"] = admission.Expected, ["received"] = rows.Count, ["missing"] = missing,
                    ["rejection"] = admission.Refusal });
            Check("room: sampled " + name, root == null && rows.Count > 20 && missing == 0, new JObject
            {
                ["region"] = name, ["rows"] = rows.Count, ["missing"] = missing, ["lowest"] = least,
                ["minFloor"] = rows.Min(r => (float)r[1]), ["maxFloor"] = rows.Max(r => (float)r[1]),
                ["placementConflicts"] = rows.Count(r => !(bool)r[4]), ["largestSnap"] = rows.Max(r => (float)r[9])
            });
        }

        private static StandardDoor AtriumDoor() =>
            UnityEngine.Object.FindObjectsOfType<StandardDoor>().SingleOrDefault(d => d.name == "AtriumDoor");

        private IEnumerator UseDoor(UnitEntityData a, StandardDoor door, JObject trial)
        {
            if (door != null && !door.IsOpen && door.CanInteract() && door.SelectUnit(new List<UnitEntityData> { a }) == a)
            {
                var use = new UnitInteractWithObject(door);
                a.Commands.Run(use);
                yield return Seconds(5f);
                trial["command"] = use.Result.ToString();
                trial["finished"] = use.IsFinished;
                trial["mode"] = Game.Instance.CurrentMode.ToString();
            }
        }

        private IEnumerator AuditDoor(UnitEntityData a)
        {
            var door = AtriumDoor();
            if (door == null) { Check("room: atrium survey", false, new JObject()); yield break; }
            var report = new JObject { ["closed"] = !door.IsOpen, ["interactive"] = door.CanInteract(),
                ["door"] = NativeProbe.V(door.transform.position) };
            Vector3 entry = new Vector3(-51.25f, 1.3f, -2.85f);
            yield return WorldStart(a, entry, "atrium");
            report["types"] = new JArray(door.GetComponents<Component>().Select(c => c?.GetType().Name));
            report["before"] = NativeProbe.V(ObstacleAnalyzer.TraceAlongNavmesh(entry, HallEnd));
            yield return ScreenCamera("west-closed", new Vector3(-43f, 2.95f, -2.85f), Quaternion.Euler(-15f, 270f, 0f), false, 86f, 100f);
            yield return UseDoor(a, door, report);
            report["after"] = NativeProbe.V(ObstacleAnalyzer.TraceAlongNavmesh(entry, HallEnd));
            report["open"] = door.IsOpen;
            report["near"] = NativeProbe.V(a.Position);
            yield return ScreenCamera("west-after", new Vector3(-43f, 2.95f, -2.85f), Quaternion.Euler(-15f, 270f, 0f), false, 86f, 100f);
            yield return ScreenCamera("west-inward", new Vector3(-64f, 2.95f, -2.85f), Quaternion.Euler(-12f, 90f, 0f), false, 82f, 100f);
            var samples = new JArray();
            var lintel = new JArray();
            int layer = FreePhysicsLayer();
            var root = new GameObject(ProbeRoot);
            try
            {
                var copies = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                    .GroupBy(d => d.Source).Select(g => SurveyCopy(g.First(), layer, root)).ToList();
                var span = new Bounds(door.transform.position + Vector3.up * 3f, new Vector3(4f, 6f, 5f));
                var stone = new List<MeshCollider>();
                foreach (var m in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
                {
                    if (m.sharedMesh == null || m.GetComponentInParent<UnitEntityView>() != null) continue;
                    var renderer = m.GetComponent<MeshRenderer>();
                    if (renderer == null || !renderer.enabled || !renderer.bounds.Intersects(span)) continue;
                    stone.Add(SurveyCopy(new Dormant { Source = m.transform, Shape = m.sharedMesh }, layer, root));
                }
                Physics.SyncTransforms();
                for (int i = -280; i <= -176; i++)
                for (int j = -36; j <= 8; j++)
                {
                    var p = new Vector3(i * 0.25f, 1.35f, j * 0.25f);
                    if (!LowHit(p, out RaycastHit f)) continue;
                    var q = f.point;
                    var local = LocalMapArea.GetClosest(q);
                    samples.Add(new JArray(q.x, q.y, q.z, SurfaceAbove(q, copies), (Node(q) - q).To2D().magnitude,
                        f.normal.y, f.collider.gameObject.scene.name, local?.AreaPart?.AssetGuid, f.collider.name));
                }
                for (int i = -24; i <= 24; i++)
                for (int j = -24; j <= 24; j++)
                {
                    var p = door.transform.position + new Vector3(i * 0.075f, 0.5f, j * 0.075f);
                    float? underside = SurfaceAbove(p, stone);
                    if (underside.HasValue) lintel.Add(new JArray(p.x, underside, p.z));
                }
                report["meshes"] = stone.Count;
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            yield return Frames(3);
            if (door.IsOpen)
            {
                // Prove the game can walk from the west apron to the hall.
                var lane = new Trip();
                a.Commands.InterruptAll();
                a.Orientation = 90f;
                yield return Frames(6);
                yield return ObserveTrip(a, HallEnd, 1.3f, 0f, lane);
                report["walk"] = lane.Row;
                report["arrived"] = lane.Passed;
            }
            report["columns"] = samples;
            report["lintel"] = lintel;
            evidence.WriteJson("west.json", report);
            Check("room: atrium survey", root == null && samples.Count > 50,
                new JObject { ["open"] = door.IsOpen, ["closed"] = report["closed"], ["samples"] = samples.Count,
                    ["intersections"] = lintel.Count, ["near"] = report["near"] });
        }
    }
}
