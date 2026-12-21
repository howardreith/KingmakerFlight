using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private JObject DecisionAt(Vector3 p, float altitude, float radius, float height)
        {
            var row = new JObject { ["sample"] = NativeProbe.V(p), ["altitude"] = altitude, ["radius"] = radius, ["height"] = height };
            if (!Beneath(p, p.y, out RaycastHit low)) return row;
            var at = low.point;
            var local = LocalMapArea.GetClosest(at);
            float lift = Physics.SphereCast(at + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim, 1.2f,
                NativeProbe.GroundMask) ? Mathf.Max(0f, 0.25f - rim.distance) : 100f;
            float top = at.y + altitude + height + lift;
            object result = product.Assembly.GetType("KingmakerFlight.Native.FloorProbe", true)
                .GetMethod("InspectColumn", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { at, top, radius });
            var type = result.GetType();
            row["support"] = NativeProbe.V(at);
            row["floorScene"] = low.collider.gameObject.scene.name;
            row["floor"] = low.collider.name;
            row["part"] = local?.AreaPart?.name;
            row["map"] = local?.gameObject.scene.name;
            row["lift"] = lift;
            row["top"] = top;
            row["limit"] = type.GetField("Limit").GetValue(result).ToString();
            row["profile"] = (string)type.GetField("Region").GetValue(result);
            var margin = (float)type.GetField("Remaining").GetValue(result);
            if (!float.IsInfinity(margin)) row["remaining"] = margin;
            return row;
        }

        private IEnumerator OtherRooms(UnitEntityData a, UnitEntityData b)
        {
            foreach (string key in new[] { "TV1", "OS1", "SL1" })
            {
                var point = CeilingPoints.All.First(p => p.Id == key);
                var data = new JObject();
                yield return VisitPoint(point, data);
                if (!(bool)data["loaded"] || a.View == null || product.OwnedAltitude(a).HasValue)
                {
                    Check("room: " + key, false, data);
                    yield break;
                }
                foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
                {
                    clearedBystanders.Add(u);
                    u.IsInGame = false;
                }

                Vector3 site = key == "SL1" ? new Vector3(-100.6f, 1.989f, 36.995f) : new Vector3(point.X, point.Y, point.Z);
                yield return WithSourceWatch(OtherRoom(a, key, site), a, b);
                if (product.OwnedAltitude(a).HasValue) yield break;
            }
        }

        private IEnumerator OtherRoom(UnitEntityData a, string key, Vector3 location)
        {
            float radius = a.Corpulence;
            float height = Mathf.Max(2f * radius, 1.8f * a.View.GetSizeScale());
            if (!Beneath(location, location.y, out RaycastHit low)) { Check("room: " + key, false, new JObject()); yield break; }
            yield return WorldStart(a, low.point, key);
            var report = DecisionAt(low.point, 2.5f, radius, height);
            bool ordinary = !product.DestinationControls && !product.PilotEnabled && !Game.Instance.Player.IsInCombat;
            int rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted;
            string why = product.TryTakeOff(a, 2.5f);
            yield return Frames(8);
            bool refused = why != null && LandedState(a) && (a.Position - low.point).magnitude <= 0.05f;
            report["refused"] = why;
            report["ordinary"] = ordinary;
            if (!refused) { LandIfHeld(a); Check("room: " + key, false, report); yield break; }
            var launch = Outcome(a, "ascend");
            yield return Frames(8);
            report["low"] = product.OwnedAltitude(a);
            report["view"] = NativeProbe.V(a.View.transform.position);
            report["entity"] = NativeProbe.V(a.Position);
            report["carrier"] = a.FlyHeight;
            report["error"] = Mathf.Abs(a.Position.y - low.point.y - 0.5f);
            bool held = launch.Accepted && ReachedStep(a, 0.5f) && (float)report["error"] <= 0.05f;
            if (key == "TV1")
            {
                Focus(a);
                yield return Frames(6);
                evidence.Shot("tavern-hover");
                var upper = DecisionAt(new Vector3(53.4f, 26.74f, 7.183f), 2.5f, radius, height);
                Check("tavern: upstairs", (string)upper["limit"] == "Unverified"
                    && (string)upper["part"] != (string)report["part"] && (float)upper["top"] > 29.95f, upper);
                var foot = DecisionAt(new Vector3(-0.8f, 0.01f, 4.45f), 0.5f, radius, height);
                var step = DecisionAt(new Vector3(-0.2f, 0.909f, 2.65f), 0.5f, radius, height);
                var stair = DecisionAt(new Vector3(-0.467f, 1.773f, 1.05f), 0.5f, radius, height);
                evidence.WriteJson("stair.json", new JArray(foot, step, stair));
                step["footTop"] = foot["top"];
                step["upperTop"] = stair["top"];
                step["footLimit"] = foot["limit"];
                step["upperLimit"] = stair["limit"];
                Check("tavern: stairs", (string)foot["limit"] == "None" && (string)step["limit"] == "Passage"
                    && (string)stair["limit"] == "Passage" && (float)foot["top"] < 3f && (float)step["top"] > 3f
                    && (float)stair["top"] > (float)step["top"], step);
            }
            var land = Outcome(a, "land");
            yield return Frames(9);
            report["down"] = NativeProbe.V(a.Position);
            report["rolls"] = product.PilotCheckCounts[0] - rolls;
            report["orders"] = product.AimOrdersCommitted - orders;
            Check("room: " + key, ordinary && (string)report["limit"] == "Unverified" && held && land.Accepted && LandedState(a)
                && (a.Position - low.point).magnitude <= 0.05f && (int)report["rolls"] == 0 && (int)report["orders"] == 0, report);
        }
    }
}
