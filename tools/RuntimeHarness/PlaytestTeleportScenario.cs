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

            // Pro review R16 · the game's own point targeting with the arrival height pinned (Ctrl+wheel, then an exact pin).
            var handler = Game.Instance.SelectedAbilityHandler;
            var input = new DestinationSample();
            StartInjector();
            AimInjector.Destination = input;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("teleport aim", () => { AimInjector.Destination = null; try { Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { } }));
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 pinPoint = GroundOf(a) + right * 5f;
            pinPoint.y = FloorAt(pinPoint, GroundOf(a).y);
            var pinned = new JObject { ["case"] = "pinned height" };
            record["pinned"] = pinned;
            yield return PlaytestAimTeleport(input, handler, fact.Data, pinPoint);
            pinned["before"] = product.TeleportAimState;
            input.Ctrl = true;
            input.Wheel = 2;
            yield return Frames(3);
            input.Wheel = 0;
            input.Ctrl = false;
            yield return Frames(2);
            pinned["afterWheel"] = product.TeleportAimState;
            product.SetTeleportAimHeight(3.5f);
            yield return Frames(3);
            pinned["pinned"] = product.TeleportAimState;
            int arrivals = (int?)product.Optional("TeleportArrivals") ?? 0;
            int casts = counter.Casts;
            pinned["clicked"] = handler.OnClick(null, pinPoint, 0, false, false);
            // The teleport's clip: the pinned cast and the arrival at its height.
            var teleportClip = new ClipRecorder(720, .8f);
            yield return teleportClip.Record(6f, 3);
            pinned["clipBytes"] = teleportClip.Save(System.IO.Path.Combine(evidence.Directory, "clips", "teleport.gif"));
            for (float w = 0f; w < 4f && counter.Casts == casts; w += .1f) yield return Seconds(.1f);
            yield return Seconds(1f);
            pinned["casts"] = counter.Casts - casts;
            pinned["arrivals"] = ((int?)product.Optional("TeleportArrivals") ?? 0) - arrivals;
            pinned["owned"] = product.OwnedAltitude(a);
            pinned["offset"] = (a.Position - pinPoint).To2D().magnitude;
            pinned["lastTeleport"] = (string)product.Optional("LastTeleport");
            float? wheelBefore = PinHeight((string)pinned["before"]), wheelAfter = PinHeight((string)pinned["afterWheel"]);
            Check("teleport pinned: point targeting takes Ctrl+wheel as the arrival height, and the cast arrives at the pinned 3.5 m",
                wheelBefore.HasValue && wheelAfter.HasValue && Math.Abs(wheelAfter.Value - wheelBefore.Value - .5f) < .01f
                && (int)pinned["casts"] == 1 && (int)pinned["arrivals"] == 1 && Math.Abs((product.OwnedAltitude(a) ?? -1f) - 3.5f) < .03f
                && (float)pinned["offset"] < 1.5f, pinned);

            // Escape ends the targeting and the pin with it: nothing is cast.
            var escape = new JObject();
            record["escape"] = escape;
            Vector3 escapePoint = GroundOf(a) - right * 4f;
            escapePoint.y = FloorAt(escapePoint, GroundOf(a).y);
            yield return PlaytestAimTeleport(input, handler, fact.Data, escapePoint);
            product.SetTeleportAimHeight(5f);
            yield return Frames(3);
            escape["during"] = product.TeleportAimState;
            casts = counter.Casts;
            handler.DropAbility(); // what the game's Escape does in point targeting
            yield return Frames(4);
            escape["after"] = product.TeleportAimState;
            yield return Seconds(1f);
            escape["casts"] = counter.Casts - casts;
            Check("teleport escape: leaving the targeting clears the pin and casts nothing", (string)escape["during"] != null
                && (string)escape["after"] == null && (int)escape["casts"] == 0, escape);

            // The pinned point stays within range in three dimensions: near the range limit, the highest pin is lowered.
            var reach = new JObject();
            record["reach"] = reach;
            float range = fact.Data.GetVisualDistance();
            Vector3 edgePoint = GroundOf(a) + forward * Math.Max(1f, range - 1.5f);
            edgePoint.y = FloorAt(edgePoint, GroundOf(a).y);
            reach["range"] = range;
            yield return PlaytestAimTeleport(input, handler, fact.Data, edgePoint);
            product.SetTeleportAimHeight(9f);
            yield return Frames(3);
            reach["state"] = product.TeleportAimState;
            handler.DropAbility();
            yield return Frames(2);
            string[] parts = ((string)reach["state"] ?? "").Split('|');
            float shown = parts.Length >= 5 && float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : 99f;
            reach["distance3d"] = shown;
            Check("teleport range: near the range limit the highest pin is lowered so the aerial point stays within range in 3D",
                PinHeight((string)reach["state"]) < 9f && shown <= range + .05f, reach);

            // Shift (the Teleportation school's blink) by its blueprint and rank variants, and Dimension Door's party form.
            var shift = new JObject();
            record["shift"] = shift;
            var shiftBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ShiftGuid);
            shift["found"] = shiftBlueprint?.name;
            shift["components"] = shiftBlueprint == null ? null : new JArray(shiftBlueprint.ComponentsArray.Select(c => c?.GetType().Name).Cast<object>().ToArray());
            shift["variants"] = new JArray(ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .Where(x => x.name.IndexOf("Shift", StringComparison.OrdinalIgnoreCase) >= 0 && x.name.IndexOf("Shifter", StringComparison.OrdinalIgnoreCase) < 0)
                .Select(x => x.name + " " + x.AssetGuid + (x.GetComponent<AbilityCustomDimensionDoor>() != null ? " (Dimension Door logic)" : "")).Cast<object>().ToArray());
            var shiftFact = shiftBlueprint == null ? null : a.Descriptor.AddFact(shiftBlueprint) as Ability;
            bool shiftVerified = shiftBlueprint?.GetComponent<AbilityCustomDimensionDoor>() != null;
            shift["verified"] = shiftVerified;
            if (shiftFact != null && shiftVerified)
            {
                Vector3 shiftPoint = GroundOf(a) + forward * 4f;
                shiftPoint.y = FloorAt(shiftPoint, GroundOf(a).y);
                float h = product.OwnedAltitude(a) ?? -1f;
                yield return PlaytestBlink(a, shiftFact.Data, shiftPoint, counter, shift);
                shift["kept"] = h;
            }
            // Verified by blueprint: absent from this library (recorded, the check says so), or the game's Dimension Door logic.
            Check("teleport shift: Shift's blueprint is looked up; where present it is the game's Dimension Door logic and a flyer's Shift keeps its height",
                shiftBlueprint == null || (shiftVerified && shiftFact != null && PlaytestArrived(shift, (float?)shift["kept"] ?? -1f)), shift);

            // The party form on the Wings variant only (the companion is granted Wings; the spell variant's source watch
            // allows no Wings grant).
            if (playtestSpell)
            {
                AimInjector.Destination = null;
                evidence.WriteJson("teleport", record);
                yield break;
            }
            var party = new JObject();
            record["party"] = party;
            var partyDoor = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .FirstOrDefault(x => x.name == "DimensionDoor" && x.GetComponent<AbilityCustomDimensionDoor>() != null);
            party["ability"] = partyDoor?.name;
            var partyFact = partyDoor == null ? null : a.Descriptor.AddFact(partyDoor) as Ability;
            var wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            b.Position = ObstacleAnalyzer.GetNearestNode(a.Position - Vector3.up * (product.OwnedAltitude(a) ?? 0f) + right * 1.5f).clampedPosition;
            yield return Seconds(.5f);
            Outcome(b, "ascend", party, "takeoffB");
            yield return Seconds(1.5f);
            party["heightB"] = product.OwnedAltitude(b);
            if (partyFact != null && product.OwnedAltitude(b).HasValue)
            {
                Vector3 partyPoint = GroundOf(a) - forward * 5f;
                partyPoint.y = FloorAt(partyPoint, GroundOf(a).y);
                Vector3 bBefore = b.Position;
                float hB = product.OwnedAltitude(b).Value;
                yield return PlaytestBlink(a, partyFact.Data, partyPoint, counter, party);
                party["movedB"] = (b.Position - bBefore).To2D().magnitude;
                party["afterB"] = product.OwnedAltitude(b);
                party["keptB"] = hB;
            }
            Check("teleport party: Dimension Door's party form carries an airborne companion, which keeps its height",
                partyFact != null && (int?)party["casts"] == 1 && ((float?)party["movedB"] ?? 0f) > 2f
                && Math.Abs(((float?)party["afterB"] ?? -1f) - ((float?)party["keptB"] ?? -2f)) < .03f, party);
            AimInjector.Destination = null;
            evidence.WriteJson("teleport", record);
        }

        // The Teleportation school's Shift (Pro review R16).
        private const string ShiftGuid = "a3c404bd6b1d42528dc2d731bb49afe6";

        // The game's point targeting for the ability, its pointer injected over the target point.
        private IEnumerator PlaytestAimTeleport(DestinationSample input, Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler handler, AbilityData ability, Vector3 point)
        {
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(point);
            input.Ui = false;
            input.Ground = point;
            input.X = screen.x;
            input.Y = screen.y;
            handler.SetAbility(ability);
            yield return Frames(4);
        }

        // The height of a pin state "caster|height|point|range|distance", or null.
        private static float? PinHeight(string state)
        {
            string[] parts = (state ?? "").Split('|');
            return parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h) ? h : (float?)null;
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
