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

            // Pro review R23 · the arrival height chosen as a player does: the game's own point targeting, a raw Ctrl press over
            // the floor point, vertical mouse motion, and the game's click where the pointer ended. No injected floor point,
            // wheel or height setter: Flight's own input path (raw keys and pointer, the frame's input, the destination input
            // gated off in ability targeting, the teleport gesture) reads it.
            var handler = Game.Instance.SelectedAbilityHandler;
            AimInjector.Destination = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("teleport aim", () => { product.ClearRawInput(); PointerWitness.End(); try { Game.Instance.SelectedAbilityHandler.DropAbility(); } catch (Exception) { } }));
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 pinPoint = GroundOf(a) + right * 5f;
            pinPoint.y = FloorAt(pinPoint, GroundOf(a).y);
            var pinned = new JObject { ["case"] = "pinned height by Ctrl and the mouse" };
            record["pinned"] = pinned;
            int injectedBefore = product.AimInjectedFrames;
            int rawBefore = (int?)product.Optional("RawInputFrames") ?? 0;
            float startHeight = product.OwnedAltitude(a) ?? -1f;
            // The pin point mid-screen, so the pointer has room to rise (at the screen's edge the gesture keeps rising).
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(pinPoint);
            yield return Frames(4);
            handler.SetAbility(fact.Data);
            yield return RawTeleportPin(pinPoint, 90f, pinned);
            float chosen = PinHeight((string)pinned["pinnedState"]) ?? -1f;
            int arrivals = (int?)product.Optional("TeleportArrivals") ?? 0;
            int clicksPinned = (int?)product.Optional("TeleportClicksPinned") ?? 0;
            int casts = counter.Casts;
            string lastTeleport = (string)product.Optional("LastTeleport");
            pinned["clicked"] = RawTeleportClick(handler, pinned);
            yield return Frames(2);
            product.ClearRawInput();
            // Pro review R21: a 10 s pause from the moment the delivery starts (its units marked): the mark runs on game time,
            // so the arrival after the pause still gets the pinned height.
            for (float w = 0f; w < 6f && (string)product.Optional("LastTeleport") == lastTeleport; w += Time.unscaledDeltaTime) yield return null;
            pinned["deliveryStarted"] = (string)product.Optional("LastTeleport") != lastTeleport;
            Game.Instance.IsPaused = true;
            yield return SecondsRealtime(10f);
            pinned["pausedDuringDelivery"] = Game.Instance.IsPaused;
            Game.Instance.IsPaused = false;
            // The teleport's clip: the pinned cast and the arrival at its height.
            var teleportClip = new ClipRecorder(720, .8f);
            yield return teleportClip.Record(6f, 3);
            pinned["clipBytes"] = teleportClip.Save(System.IO.Path.Combine(evidence.Directory, "clips", "teleport.gif"));
            for (float w = 0f; w < 4f && counter.Casts == casts; w += .1f) yield return Seconds(.1f);
            yield return Seconds(1f);
            pinned["start"] = startHeight;
            pinned["chosen"] = chosen;
            pinned["casts"] = counter.Casts - casts;
            pinned["arrivals"] = ((int?)product.Optional("TeleportArrivals") ?? 0) - arrivals;
            pinned["clicksPinned"] = ((int?)product.Optional("TeleportClicksPinned") ?? 0) - clicksPinned;
            pinned["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            pinned["rawFrames"] = ((int?)product.Optional("RawInputFrames") ?? 0) - rawBefore;
            pinned["owned"] = product.OwnedAltitude(a);
            pinned["offset"] = (a.Position - pinPoint).To2D().magnitude;
            pinned["lastTeleport"] = (string)product.Optional("LastTeleport");
            Check("teleport pinned: a raw Ctrl press over a floor point and upward mouse motion raise the arrival height; the game's click where the pointer ended casts at the pinned point and arrives at the chosen height, after a 10 s pause from the delivery's start",
                ((string)pinned["pinnedState"] ?? "").EndsWith("|pinned") && chosen > startHeight + 1f && (bool)pinned["deliveryStarted"] && (bool)pinned["pausedDuringDelivery"]
                && (float?)pinned["pointerFloorOff"] > 1.5f && (int)pinned["clicksPinned"] == 1 && (int)pinned["casts"] == 1 && (int)pinned["arrivals"] == 1
                && Math.Abs((product.OwnedAltitude(a) ?? -1f) - chosen) < .03f && (float)pinned["offset"] < 1.5f
                && (int)pinned["injectedFrames"] == 0 && (int)pinned["rawFrames"] > 0, pinned);
            // Back to 2.5 m for the cells after (the range cell's limit binds near the caster's height; the party form
            // carries companions near the caster).
            Focus(a);
            pinned["lowered"] = product.TrySetAltitude(a, 2.5f);
            for (float w = 0f; w < 8f && !ReachedStep(a, 2.5f); w += .1f) yield return Seconds(.1f);

            // Escape ends the targeting and the pin with it: nothing is cast.
            var escape = new JObject();
            record["escape"] = escape;
            Vector3 escapePoint = GroundOf(a) - right * 4f;
            escapePoint.y = FloorAt(escapePoint, GroundOf(a).y);
            handler.SetAbility(fact.Data);
            yield return RawTeleportPin(escapePoint, 60f, escape);
            escape["during"] = product.TeleportAimState;
            casts = counter.Casts;
            handler.DropAbility(); // what the game's Escape does in point targeting
            yield return Frames(4);
            product.ClearRawInput();
            escape["after"] = product.TeleportAimState;
            yield return Seconds(1f);
            escape["casts"] = counter.Casts - casts;
            // S2-1: nothing is clicked here, so the cast count is recorded, not judged; the pin's end is the test.
            Check("teleport escape: leaving the targeting clears the pin", ((string)escape["during"] ?? "").EndsWith("|pinned")
                && (string)escape["after"] == null, escape);

            // The pinned point stays within range in three dimensions: just inside the range on the floor, where a pin pushed
            // to the top must be lowered to the height that keeps the aerial point within range.
            var reach = new JObject();
            record["reach"] = reach;
            float range = fact.Data.GetVisualDistance();
            // Continuation 2 (R47): Call of the Wild's range (31.5 m) put the point straight ahead where the game's own hit test
            // finds nothing (every pass). The first of eight headings whose point has a floor the game's pointer finds is used.
            var headings = new JArray();
            reach["headings"] = headings;
            Vector3 edgePoint = GroundOf(a);
            for (int h = 0; h < 8; h++)
            {
                float turnBy = 45f * ((h + 1) / 2) * (h % 2 == 0 ? 1f : -1f);
                Vector3 candidate = GroundOf(a) + Quaternion.Euler(0f, turnBy, 0f) * forward * Math.Max(1f, range - .15f);
                bool floor = Physics.Raycast(candidate + Vector3.up * 6f, Vector3.down, out RaycastHit below, 12f, NativeProbe.GroundMask);
                candidate.y = floor ? below.point.y : FloorAt(candidate, GroundOf(a).y);
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(candidate);
                yield return Frames(4);
                Vector3 onScreen = Game.GetCamera().WorldToScreenPoint(candidate);
                JObject sees = onScreen.z > 0f && Game.GetCamera().pixelRect.Contains(onScreen) ? PointerSees(onScreen) : null;
                bool found = floor && sees?["object"]?.Type == JTokenType.String
                    && Vector3.Distance(new Vector3((float)sees["hit"][0], (float)sees["hit"][1], (float)sees["hit"][2]), candidate) < .3f;
                headings.Add(new JObject { ["turn"] = turnBy, ["floor"] = floor, ["sees"] = sees, ["found"] = found });
                edgePoint = candidate;
                if (found) break;
            }
            float flatToEdge = (edgePoint - a.Position).To2D().magnitude;
            float expected = flatToEdge < range ? a.Position.y + Mathf.Sqrt(range * range - flatToEdge * flatToEdge) - edgePoint.y : float.PositiveInfinity;
            reach["range"] = range;
            reach["flat"] = flatToEdge;
            reach["expected"] = expected;
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(edgePoint);
            yield return Frames(4);
            handler.SetAbility(fact.Data);
            yield return RawTeleportPin(edgePoint, 600f, reach, holdAtEdge: true);
            reach["state"] = product.TeleportAimState;
            handler.DropAbility();
            yield return Frames(2);
            product.ClearRawInput();
            Focus(a);
            string[] parts = ((string)reach["state"] ?? "").Split('|');
            float shown = parts.Length >= 5 && float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : 99f;
            float lowered = PinHeight((string)reach["state"]) ?? 99f;
            reach["distance3d"] = shown;
            reach["height"] = lowered;
            Check("teleport range: just inside the range, a pin pushed to the top is lowered to the height that keeps the aerial point within range in 3D",
                expected < 8.5f && Math.Abs(lowered - expected) < .05f && shown <= range + .05f, reach);

            // Shift (Pro review R23): its blueprint, its resource granted, cast through the game's point targeting at a point
            // within its range (a higher floor where one is in reach): one swift action, one charge, the height kept.
            var shift = new JObject();
            record["shift"] = shift;
            var shiftBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ShiftGuid);
            shift["found"] = shiftBlueprint?.name;
            shift["applicable"] = shiftBlueprint != null;
            bool shiftVerified = shiftBlueprint?.GetComponent<AbilityCustomDimensionDoor>() != null;
            shift["verified"] = shiftVerified;
            var shiftFact = shiftBlueprint == null ? null : a.Descriptor.AddFact(shiftBlueprint) as Ability;
            if (shiftFact != null && shiftVerified)
            {
                var resource = shiftBlueprint.GetComponent<AbilityResourceLogic>()?.RequiredResource;
                shift["resource"] = resource?.name;
                if (resource != null)
                {
                    a.Descriptor.Resources.Add(resource, true);
                    shift["resourceBefore"] = a.Descriptor.Resources.GetResourceAmount(resource);
                }
                shift["actionType"] = shiftBlueprint.ActionType.ToString();
                float shiftRange = shiftFact.Data.GetVisualDistance();
                shift["range"] = shiftRange;
                Vector3 floorHere = GroundOf(a);
                Vector3? higher = null;
                for (float ring = 1f; ring <= shiftRange - .3f && !higher.HasValue; ring += .5f)
                    for (int k = 0; k < 24 && !higher.HasValue; k++)
                    {
                        Vector3 probe = floorHere + Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward * ring;
                        if (!Physics.Raycast(probe + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 20f, NativeProbe.GroundMask)) continue;
                        var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                        if (hit.point.y - floorHere.y >= .3f && node.node != null && node.node.Walkable && (node.clampedPosition - hit.point).magnitude < .2f) higher = hit.point;
                    }
                Vector3 shiftPoint = higher ?? floorHere + forward * Math.Max(1f, Math.Min(4f, shiftRange - .5f));
                if (!higher.HasValue) shiftPoint.y = FloorAt(shiftPoint, floorHere.y);
                // R35 (s17-l 20261224T174031Z): the chosen point's screen position lay on the hovering flyer itself, so the pin and
                // the click were the flyer's own spot and Shift arrived 1.6 m aside, 4.77 m from the intended point. The point
                // must be the floor the game's own click sees at its screen position: otherwise others around are tried.
                var seenAt = new JArray();
                shift["visibilityTried"] = seenAt;
                bool Visible(Vector3 point)
                {
                    Vector3 sp = Game.GetCamera().WorldToScreenPoint(point);
                    if (sp.z <= 0f) return false;
                    Game.Instance.ClickEventsController.SelectClickObject(new Vector2(sp.x, sp.y), out GameObject seen, out Vector3 hitAt, out var seenHandler);
                    // s17-m: no point passed; what the hit-test saw is recorded for the first few tried.
                    if (seenAt.Count < 6) seenAt.Add((seenHandler?.GetType().Name ?? "none") + " " + (seen != null ? seen.name : "-") + " " + Math.Round((hitAt - point).To2D().magnitude, 2));
                    return seenHandler != null && !(seen != null && seen.GetComponentInParent<Kingmaker.View.UnitEntityView>() != null) && (hitAt - point).To2D().magnitude < .3f;
                }
                // S22 (D1): s22-base found no click handler at all under the probes (14.9 m off): the camera over the flyer first.
                Focus(a);
                yield return Frames(10);
                shift["pointVisible"] = Visible(shiftPoint);
                if (!(bool)shift["pointVisible"])
                {
                    for (float ring = Math.Min(3.5f, shiftRange - .5f); ring >= 1.5f && !Visible(shiftPoint); ring -= .5f)
                        for (int k = 0; k < 16; k++)
                        {
                            Vector3 probe = floorHere + Quaternion.Euler(0f, k * 22.5f, 0f) * forward * ring;
                            probe.y = FloorAt(probe, floorHere.y);
                            if (Visible(probe)) { shiftPoint = probe; break; }
                        }
                    shift["pointVisibleAfterSearch"] = Visible(shiftPoint);
                }
                shift["higherFloor"] = higher.HasValue;
                shift["floorDelta"] = shiftPoint.y - floorHere.y;
                float kept = product.OwnedAltitude(a) ?? -1f;
                shift["kept"] = kept;
                int shiftCasts = counter.Casts;
                handler.SetAbility(shiftFact.Data);
                yield return RawTeleportPin(shiftPoint, 0f, shift);
                Vector3 shiftStart = a.Position;
                shift["clicked"] = RawTeleportClick(handler, shift);
                yield return Frames(2);
                // R35: the start, the pin and the point the game's command actually carried (the arrival was 4.78 m from the
                // pin on both frozen Call of the Wild runs), and the ability's own range readings.
                var shiftCommand = a.Commands.Standard as Kingmaker.UnitLogic.Commands.UnitUseAbility;
                shift["start"] = shiftStart.ToString("F2");
                shift["pin"] = shiftPoint.ToString("F2");
                shift["pinDistance"] = (shiftPoint - shiftStart).To2D().magnitude;
                shift["commandTarget"] = shiftCommand?.Target == null ? null : (JToken)shiftCommand.Target.Point.ToString("F2");
                shift["commandTargetFromPin"] = shiftCommand?.Target == null ? null : (JToken)(shiftCommand.Target.Point - shiftPoint).To2D().magnitude;
                shift["rangeType"] = shiftBlueprint.Range.ToString();
                try { shift["rangeMetres"] = shiftFact.Data.GetApproachDistance(null); } catch (Exception e) { shift["rangeMetres"] = e.GetType().Name; }
                product.ClearRawInput();
                for (float w = 0f; w < 6f && counter.Casts == shiftCasts; w += .1f) yield return Seconds(.1f);
                yield return Seconds(2f);
                Vector3 at = a.Position;
                float floorThere = Physics.Raycast(at + Vector3.up * .3f, Vector3.down, out RaycastHit below, 30f, NativeProbe.GroundMask) ? below.point.y : float.NaN;
                shift["casts"] = counter.Casts - shiftCasts;
                shift["offset"] = (at - shiftPoint).To2D().magnitude;
                shift["arrival"] = at.ToString("F2");
                shift["travelled"] = (at - shiftStart).To2D().magnitude;
                shift["owned"] = product.OwnedAltitude(a);
                shift["aboveFloor"] = at.y - floorThere;
                if (resource != null) shift["resourceAfter"] = a.Descriptor.Resources.GetResourceAmount(resource);
                shift["message"] = product.PlayerMessage;
            }
            // S2-1: where the blueprint is absent the check says so in its name (not applicable); it never passes as Shift working.
            if (shiftBlueprint == null)
                Check("teleport shift: not applicable, Shift's blueprint (" + ShiftGuid + ") is absent from this library", true, shift);
            else Check("teleport shift: Shift with its resource, cast through the game's point targeting, takes one swift action and one charge and keeps the flyer's height at the destination",
                (shiftVerified && shiftFact != null && (string)shift["actionType"] == "Swift" && (int?)shift["casts"] == 1
                    && ((int?)shift["resourceBefore"] ?? 0) - ((int?)shift["resourceAfter"] ?? 0) == 1 && ((float?)shift["offset"] ?? 9f) < 1.5f
                    && Math.Abs(((float?)shift["owned"] ?? -1f) - (float)shift["kept"]) < .03f && Math.Abs(((float?)shift["aboveFloor"] ?? -1f) - (float)shift["kept"]) < .1f), shift);

            // A scripted placement is the game's own (Pro review R15/R23): the flyer put 3 m away on its floor by script, with no
            // teleport, is not followed as one (no relocation, no headroom settlement, no pinned arrival).
            var scripted = new JObject();
            record["scripted"] = scripted;
            yield return Seconds(6.5f); // past the Shift's own teleport window (six game seconds)
            int relocations0 = (int?)product.Optional("Relocations") ?? 0, arrivals0 = (int?)product.Optional("TeleportArrivals") ?? 0;
            float scriptedHeight = product.OwnedAltitude(a) ?? -1f;
            Vector3 placedFrom = a.Position;
            a.Position = a.Position + right * 3f;
            yield return Seconds(1.5f);
            scripted["moved"] = (a.Position - placedFrom).To2D().magnitude;
            scripted["relocations"] = ((int?)product.Optional("Relocations") ?? 0) - relocations0;
            scripted["arrivals"] = ((int?)product.Optional("TeleportArrivals") ?? 0) - arrivals0;
            scripted["before"] = scriptedHeight;
            scripted["owned"] = product.OwnedAltitude(a);
            Check("teleport control: a scripted placement of the flyer (no teleport) is not followed as a teleport",
                (float)scripted["moved"] > 2f && (int)scripted["relocations"] == 0 && (int)scripted["arrivals"] == 0, scripted);
            a.Position = placedFrom;
            yield return Seconds(1f);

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

        // A raw Ctrl press over the floor point and `risePixels` of upward mouse motion with Ctrl held (10 px a frame; at the
        // screen's top edge, where the gesture keeps rising with time, held until the height stops changing). Ctrl stays
        // held. No rise: the pointer only rests over the point.
        private IEnumerator RawTeleportPin(Vector3 floor, float risePixels, JObject row, bool holdAtEdge = false)
        {
            Vector3 s = Game.GetCamera().WorldToScreenPoint(floor);
            row["screen"] = new JArray(s.x, s.y, s.z);
            row["screenHeight"] = Screen.height;
            int ctrl = (int)KeyCode.LeftControl;
            product.SetRawInput(s.x, s.y, new int[0], new int[0], false, false, true);
            GamePointerAt(s.x, s.y);
            yield return Frames(3);
            row["underPointer"] = product.TeleportAimState;
            row["floorReading"] = (string)product.Optional("TeleportFloorReading");
            // R47: what the game's own pointer sees there (it follows the cell's pointer).
            row["gamePointer"] = PointerSees(new Vector2(s.x, s.y));
            // Sprint 17 diagnostics for the frozen passes: indoors the aim read the world origin under the pointer (12 of 12
            // runs); under open sky it was sometimes absent. The game's own hit test at the pointer, its distance from the
            // camera ray, and what the aim needs (an ability selected, its caster held airborne).
            Game.Instance.ClickEventsController.SelectClickObject(new Vector2(s.x, s.y), out GameObject hitObject, out Vector3 hitAt, out var hitHandler);
            Ray ray = Game.GetCamera().ScreenPointToRay(new Vector3(s.x, s.y, 0f));
            row["pointerHit"] = new JObject
            {
                ["object"] = hitObject != null ? hitObject.name : null,
                ["at"] = new JArray(hitAt.x, hitAt.y, hitAt.z),
                ["handler"] = hitHandler?.GetType().Name,
                ["offRay"] = Vector3.Cross(ray.direction, hitAt - ray.origin).magnitude,
                ["ability"] = Game.Instance.SelectedAbilityHandler?.Ability?.Blueprint?.name,
                ["casterHeld"] = Game.Instance.SelectedAbilityHandler?.Ability?.Caster?.Unit is UnitEntityData caster && product.OwnedAltitude(caster).HasValue,
            };
            float y = s.y;
            if (risePixels > 0f)
            {
                product.SetRawInput(s.x, s.y, new[] { ctrl }, new[] { ctrl }, false, false, true);
                GamePointerAt(s.x, s.y);
                yield return Frames(2);
                float top = Screen.height - 1f;
                for (float moved = 0f; moved < risePixels && y < top; moved += 10f)
                {
                    y = Math.Min(top, y + 10f);
                    product.SetRawInput(s.x, y, new[] { ctrl }, new int[0], false, false, true);
                    GamePointerAt(s.x, y);
                    yield return null;
                }
                if (y >= top && holdAtEdge)
                {
                    float? last = null;
                    for (float w = 0f; w < 8f; w += .25f)
                    {
                        yield return SecondsRealtime(.25f);
                        float? h = PinHeight(product.TeleportAimState);
                        if (h == last) break;
                        last = h;
                    }
                }
                yield return Frames(3);
            }
            row["pinnedState"] = product.TeleportAimState;
            row["endPointer"] = new JArray(s.x, y);
        }

        // The game's click for the pointer where it ended: its own hit test there, then its ability handler with that object
        // and point (what the game's pointer controller does with a click).
        private bool RawTeleportClick(Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler handler, JObject row)
        {
            var end = (JArray)row["endPointer"];
            var pointer = new Vector2((float)end[0], (float)end[1]);
            Game.Instance.ClickEventsController.SelectClickObject(pointer, out GameObject obj, out Vector3 at, out var hitHandler);
            row["pointerFloor"] = new JArray(at.x, at.y, at.z);
            row["pointerHandler"] = hitHandler?.GetType().Name;
            Vector3? pin = PinPoint((string)row["pinnedState"]);
            row["pointerFloorOff"] = pin.HasValue ? (at - pin.Value).To2D().magnitude : -1f;
            return handler.OnClick(obj, at, 0, false, false);
        }

        // The floor point of a pin state "caster|height|(x, y, z)|range|distance|mode", or null.
        private static Vector3? PinPoint(string state)
        {
            string[] parts = (state ?? "").Split('|');
            if (parts.Length < 3) return null;
            string[] xyz = parts[2].Trim('(', ')', ' ').Split(',');
            var c = System.Globalization.CultureInfo.InvariantCulture;
            return xyz.Length == 3 && float.TryParse(xyz[0], System.Globalization.NumberStyles.Float, c, out float x)
                && float.TryParse(xyz[1], System.Globalization.NumberStyles.Float, c, out float y)
                && float.TryParse(xyz[2], System.Globalization.NumberStyles.Float, c, out float z) ? new Vector3(x, y, z) : (Vector3?)null;
        }

        // The height of a pin state "caster|height|point|range|distance|mode", or null.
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
