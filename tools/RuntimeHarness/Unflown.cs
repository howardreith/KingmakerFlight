using System.Collections;
using System.Collections.Generic;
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
        // Separate fresh profile. No Wings grants or height commands in
        // this scenario. Starts come from measured released positions.
        private IEnumerator Unflown(UnitEntityData a)
        {
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            bool modded = request.WithMods.Contains("CallOfTheWild");
            foreach (bool palace in new[] { false, true })
            {
                var report = new JObject();
                yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == (palace ? "PA1" : "TR2")), report);
                if (!(bool)report["loaded"] || a.View == null || product.OwnedCount != 0) yield break;
                if (palace)
                    foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
                    {
                        clearedBystanders.Add(u);
                        u.IsInGame = false;
                    }
                if (palace)
                {
                    yield return GroundOnly(a, "atrium", new Vector3(-61.5f, 1.44f, -6.75f), new Vector3(-60f, 1.44f, -6.75f), false);
                    yield return GroundOnly(a, "old gallery", new Vector3(modded ? -44.0344f : -44.017f, 1.44f, -2.85f), HallBegin, false);
                    yield return GroundOnly(a, "wide gallery", new Vector3(modded ? -44.016f : -43.9848f, 1.44f, -2.85f), HallBegin, false);
                    yield return GroundOnly(a, "baseline gallery", new Vector3(-43.994f, 1.44f, -2.85f), HallBegin, false);
                    yield return GroundOnly(a, "previous gallery", modded ? new Vector3(-44.021f, 1.44f, -2.85f) : new Vector3(-44.0009f, 1.44f, -2.85f), HallBegin, false);
                    yield return GroundOnly(a, "current gallery", modded ? new Vector3(-43.9939f, 1.44f, -2.85f) : new Vector3(-44.0142f, 1.44f, -2.85f), HallBegin, false);
                }
                else
                {
                    var middle = new Vector3(26.5f, 1.3827f, 4.5f);
                    yield return GroundOnly(a, "old supplied", new Vector3(modded ? 25.534f : 25.5213f, 1.3822f, 4.4999f), middle, true);
                    yield return GroundOnly(a, "old native", new Vector3(modded ? 25.5126f : 25.5155f, 1.3822f, modded ? 4.5f : 4.4999f), middle, false);
                    yield return GroundOnly(a, "wide supplied", new Vector3(modded ? 25.5033f : 25.526f, 1.3822f, 4.4999f), middle, true);
                    yield return GroundOnly(a, "wide native", new Vector3(modded ? 25.5086f : 25.5077f, 1.3822f, 4.5f), middle, false);
                    // Floor development starts on each stack and the first
                    // modded run of the final product (solo has no retry).
                    yield return GroundOnly(a, "first supplied", new Vector3(modded ? 25.5477f : 25.5381f, 1.3822f, modded ? 4.4998f : 4.4999f), middle, true);
                    yield return GroundOnly(a, "first native", new Vector3(modded ? 25.5078f : 25.5013f, 1.3822f, 4.5f), middle, false);
                    yield return GroundOnly(a, "release supplied", new Vector3(modded ? 25.5141f : 25.5027f, 1.3822f, modded ? 4.4999f : 4.5f), middle, true);
                    yield return GroundOnly(a, "release native", new Vector3(modded ? 25.548f : 25.5429f, 1.3822f, 4.4998f), middle, false);
                    yield return GroundOnly(a, "previous supplied", modded ? new Vector3(25.5097f, 1.3822f, 4.5f) : new Vector3(25.5094f, 1.3822f, 4.5f), middle, true);
                    yield return GroundOnly(a, "current supplied", modded ? new Vector3(25.5326f, 1.3822f, 4.4999f) : new Vector3(25.5072f, 1.3822f, 4.5f), middle, true);
                    yield return GroundOnly(a, "previous native", modded ? new Vector3(25.5063f, 1.3822f, 4.5f) : new Vector3(25.5118f, 1.3822f, 4.5f), middle, false);
                    yield return GroundOnly(a, "current native", modded ? new Vector3(25.5107f, 1.3822f, 4.5f) : new Vector3(25.5049f, 1.3822f, 4.5f), middle, false);
                    yield return GroundOnly(a, "previous exit", modded ? new Vector3(25.5264f, 1.3822f, 4.4999f) : new Vector3(25.5254f, 1.3822f, 4.4999f), new Vector3(24.0f, 1.3827f, 4.5f), false);
                    yield return GroundOnly(a, "current exit", modded ? new Vector3(25.5206f, 1.3822f, 4.4999f) : new Vector3(25.5042f, 1.3822f, 4.5f), new Vector3(24.0f, 1.3827f, 4.5f), false);
                }
            }
            Check("control: never flown", product.OwnedCount == 0 && !product.PilotEnabled && !product.DestinationControls
                && product.AimOrdersCommitted == orders && product.PilotCheckCounts[0] == rolls && LandedState(a), new JObject());
        }

        private IEnumerator GroundOnly(UnitEntityData a, string leg, Vector3 start, Vector3 point, bool supplied)
        {
            a.Commands.InterruptAll();
            a.Position = start;
            Select(a);
            Game.Instance.IsPaused = false;
            yield return Seconds(0.65f);
            a.Orientation = Quaternion.LookRotation(point - start).eulerAngles.y;
            yield return Frames(5);
            var from = a.Position;
            Vector3 target = Node(point);
            var walk = new UnitMoveTo(target, 0f);
            if (supplied) walk.ForcedPath = new ForcedPath(new List<Vector3> { from, target });
            Vector3? native = null;
            bool clear = LandedState(a);
            float length = 0, peak = 0, until = Time.realtimeSinceStartup + 3f + (point - start).magnitude / a.CurrentSpeedMps;
            Vector3 previous = from;
            int frames = 0;
            float speed = a.CurrentSpeedMps;
            a.Commands.Run(walk);
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                frames++;
                var path = a.View.AgentASP.Path?.vectorPath;
                if (path != null && path.Count != 0) native = path[path.Count - 1];
                var p = a.Position;
                length += (p - previous).To2D().magnitude;
                clear &= product.OwnedCount == 0 && a.FlyHeight == 0f && !Game.Instance.Player.IsInCombat && !Game.Instance.IsPaused;
                if (Beneath(p, previous.y, out RaycastHit low)) peak = Mathf.Max(peak, Mathf.Abs(p.y - low.point.y));
                else clear = false;
                previous = p;
                if (frames > 8 && walk.IsFinished && !a.View.MovementAgent.IsReallyMoving) break;
            }
            yield return Frames(5);
            bool ended = walk.IsFinished && !a.View.MovementAgent.IsReallyMoving;
            float miss = (a.Position - point).To2D().magnitude;
            var data = new JObject { ["source"] = NativeProbe.V(start), ["start"] = NativeProbe.V(from), ["speed"] = speed,
                ["target"] = NativeProbe.V(point), ["snap"] = NativeProbe.V(target), ["supplied"] = supplied,
                ["final"] = NativeProbe.V(a.Position), ["view"] = NativeProbe.V(a.View.transform.position),
                ["travel"] = length, ["miss"] = miss, ["peak"] = peak, ["ended"] = ended, ["clear"] = clear };
            if (native.HasValue) data["nativeEnd"] = NativeProbe.V(native.Value);
            bool observed = (from - start).magnitude <= 0.001f && (point - target).To2D().magnitude <= 0.05f
                && native.HasValue && ended && clear && LandedState(a) && length > 0.8f && frames > 8;
            Check("control: " + leg, observed, data);
            Check("pair: " + leg, observed && miss <= 0.05f && (a.View.transform.position - point).To2D().magnitude <= 0.05f
                && peak <= 0.05f, data);
        }
    }
}
