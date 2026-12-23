using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 D1 (owner item 5), `s16-teleport-open`: a Wings flyer at 2 m casts the game's own Dimension Door (the
    /// ability's own command, range and delivery) to a point on its floor and to the nearest point on a floor at least 0.6 m
    /// higher or lower. Each arrival is at the target, at the flyer's height above the destination floor, from one cast, with
    /// no old order resuming, and a legal order flies from there.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestTeleport(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's Dimension Door command on a point" };
            stages.Add(new JObject { ["label"] = "teleport", ["record"] = record });
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("teleport", () =>
            {
                EventBus.Unsubscribe(counter);
                LandIfHeld(a, b);
            }));
            var door = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .Where(x => x.GetComponent<AbilityCustomDimensionDoor>() != null)
                .OrderBy(x => x.name == "DimensionDoorCasterOnly" ? 0 : x.name == "DimensionDoor" ? 1 : 2).FirstOrDefault();
            record["ability"] = door?.name;
            record["abilityGuid"] = door?.AssetGuid;
            var fact = door == null ? null : a.Descriptor.AddFact(door) as Ability;
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("teleport setup: the flight source", false, record); yield break; }
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            record["climb"] = product.TrySetAltitude(a, 2f);
            yield return Seconds(3f);
            bool ready = fact != null && ReachedStep(a, 2f);
            Check("teleport setup: a " + PlaytestSourceName + " at 2 m with the game's Dimension Door", ready, record);
            if (!ready) yield break;

            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            var level = new JObject { ["case"] = "same floor" };
            record["level"] = level;
            Vector3 ahead = home + forward * 6f;
            ahead.y = FloorAt(ahead, home.y);
            yield return PlaytestBlink(a, fact.Data, ahead, counter, level);
            Check("teleport level: Dimension Door to a point on the same floor arrives there at 2 m from one cast", PlaytestArrived(level, 2f), level);

            // The nearest reachable point on a floor at least 0.6 m above or below, within 16 m.
            Vector3 here = GroundOf(a);
            Vector3? other = null;
            float best = 0f;
            for (int ring = 3; ring <= 16 && !other.HasValue; ring++)
            {
                for (int k = 0; k < 24; k++)
                {
                    Vector3 probe = here + Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward * ring;
                    if (!Physics.Raycast(probe + Vector3.up * 12f, Vector3.down, out RaycastHit hit, 30f, NativeProbe.GroundMask)) continue;
                    float dy = Mathf.Abs(hit.point.y - here.y);
                    var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                    if (dy < .6f || dy > 6f || node.node == null || !node.node.Walkable || (node.clampedPosition - hit.point).magnitude > .2f) continue;
                    if (dy > best) { best = dy; other = hit.point; }
                }
            }
            var stacked = new JObject { ["case"] = "other floor", ["found"] = other.HasValue, ["floorDelta"] = best };
            record["stacked"] = stacked;
            if (other.HasValue)
            {
                int relocations = (int?)product.Optional("Relocations") ?? 0;
                yield return PlaytestBlink(a, fact.Data, other.Value, counter, stacked);
                stacked["relocations"] = ((int?)product.Optional("Relocations") ?? 0) - relocations;
            }
            Check("teleport floor: Dimension Door to a floor at least 0.6 m higher or lower arrives at 2 m above that floor from one cast",
                other.HasValue && PlaytestArrived(stacked, 2f), stacked);

            // A legal order flies from the arrival point.
            var after = new JObject();
            record["after"] = after;
            Vector3 start = a.Position;
            after["order"] = product.TrySetAltitude(a, 2.5f);
            yield return Seconds(2f);
            after["height"] = product.OwnedAltitude(a);
            after["moved"] = (a.Position - start).To2D().magnitude;
            Check("teleport next: a legal height order works after the relocation", string.IsNullOrEmpty((string)after["order"]) && ReachedStep(a, 2.5f), after);
            evidence.WriteJson("teleport", record);
        }

        private IEnumerator PlaytestBlink(UnitEntityData a, AbilityData ability, Vector3 target, CastCounter counter, JObject row)
        {
            int casts = counter.Casts;
            Vector3 before = a.Position;
            row["target"] = new JArray(target.x, target.y, target.z);
            row["canTarget"] = ability.CanTarget(new TargetWrapper(target));
            var cast = UnitUseAbility.CreateCastCommand(ability, new TargetWrapper(target));
            a.Commands.Run(cast);
            for (float w = 0f; w < 10f && !cast.IsFinished; w += .1f) yield return Seconds(.1f);
            yield return Seconds(2f);
            Vector3 at = a.Position;
            float floor = Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out RaycastHit hit, 30f, NativeProbe.GroundMask) ? hit.point.y : float.NaN;
            row["result"] = cast.Result.ToString();
            row["casts"] = counter.Casts - casts;
            row["from"] = new JArray(before.x, before.y, before.z);
            row["arrived"] = new JArray(at.x, at.y, at.z);
            row["offset"] = (at - target).To2D().magnitude;
            row["aboveFloor"] = at.y - floor;
            row["owned"] = product.OwnedAltitude(a);
            row["carrier"] = a.FlyHeight;
            row["viewDelta"] = (a.View.transform.position - at).magnitude;
            row["moving"] = a.View?.AgentASP?.IsReallyMoving == true;
            row["message"] = product.PlayerMessage;
        }

        private static bool PlaytestArrived(JObject row, float height) =>
            (int?)row["casts"] == 1 && ((float?)row["offset"] ?? 9f) < 1.5f && Math.Abs(((float?)row["owned"] ?? -1f) - height) < .02f
            && Math.Abs(((float?)row["aboveFloor"] ?? -1f) - height) < .1f && ((float?)row["viewDelta"] ?? 1f) < .01f && (bool?)row["moving"] == false;
    }
}
