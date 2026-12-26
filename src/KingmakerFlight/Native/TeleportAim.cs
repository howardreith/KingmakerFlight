using System;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.View;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R16, R23, owner item 5): the height of a point teleport's target. While the game's
    /// own point targeting is aiming a verified teleport (an ability using the game's Dimension Door logic: Dimension Door,
    /// its party form, a school blink that uses it) for an airborne caster, the arrival height starts at the caster's
    /// current height and is chosen as a destination order's is (TeleportGesture): a new Ctrl press pins the floor point
    /// under the pointer, and vertical mouse motion with Ctrl held sets the height, shown with the same height guide and
    /// the game's indicator at that height over the pinned floor. The click casts at the pinned floor point, not where the
    /// pointer ended. The pinned point stays within the ability's range in three dimensions (the game measures it on the
    /// floor alone); no walking path is asked for. The wheel stays the camera's. Escape ends the targeting, and the pin with
    /// it; the arrival is still kept within the destination's headroom (FlightApi.SettleRelocations).
    /// </summary>
    internal static partial class FlightAim
    {
        private static UnitEntityData teleportCaster;
        private static float? teleportHeight;
        private static readonly TeleportGesture teleportGesture = new TeleportGesture();
        private static Vector3? teleportFloor;
        private static bool teleportFloorApplies;
        private static OrderClover teleportClover;
        private static DestinationMarker teleportGuide;

        /// <summary>The pin as drawn now, "caster|height|point|range|3D distance|pinned", or null (the lab).</summary>
        public static string TeleportAimState { get; private set; }

        /// <summary>Teleport clicks the game delivered with the pinned floor point in place of the pointer's (the lab).</summary>
        public static int TeleportClicksPinned { get; private set; }

        internal static bool VerifiedTeleport(BlueprintAbility blueprint) =>
            blueprint != null && blueprint.GetComponent<AbilityCustomDimensionDoor>() != null;

        private static void TickTeleportAim()
        {
            AbilityData ability = Game.Instance?.SelectedAbilityHandler?.Ability;
            UnitEntityData caster = ability?.Caster?.Unit;
            if (ability == null || caster == null || !FlightApi.IsHeldAirborne(caster) || !VerifiedTeleport(ability.Blueprint) || !FlightInput.InOrdinaryPlay())
            {
                EndTeleportAim();
                return;
            }
            AimInput input = Peek();
            float? current = FlightApi.OwnedAltitude(caster);
            if (!ReferenceEquals(caster, teleportCaster))
            {
                teleportCaster = caster;
                teleportFloor = null;
                teleportGesture.Begin(current ?? Main.TakeoffAltitude, input.ModifierHeld);
            }
            // The floor point under the pointer, as the game's own ability targeting reads it (Flight's destination input is
            // off in ability targeting; a native test's injected floor point is used where one is given).
            Vector3? under = input.OverUi ? null : input.Ground ?? TeleportFloorAt(input.Pointer);
            if (teleportGesture.Tick(input.ModifierHeld, under.HasValue, input.Pointer.x, input.Pointer.y, Screen.height, Time.unscaledDeltaTime, Main.Limits))
                teleportFloor = under;
            teleportFloorApplies = teleportFloor.HasValue && teleportGesture.KeepsFloor(input.Pointer.x, input.Pointer.y);
            Vector3? floor = teleportFloorApplies ? teleportFloor : under;
            if (!floor.HasValue)
            {
                teleportHeight = teleportGesture.Height;
                teleportClover?.Hide();
                teleportGuide?.Hide();
                return;
            }
            Vector3 point = floor.Value;
            // Within the ability's range in three dimensions: the pinned point no farther from the caster than the range.
            float range = ability.GetVisualDistance();
            float flat = new Vector2(point.x - caster.Position.x, point.z - caster.Position.z).magnitude;
            teleportGesture.Limit(PointTeleportReach.HighestArrival(range, flat, caster.Position.y, point.y), Main.Limits.Minimum);
            float height = teleportGesture.Height;
            teleportHeight = height;
            Vector3 aerial = point + Vector3.up * height;
            float distance = (aerial - caster.Position).magnitude;
            TeleportAimState = caster.CharacterName + "|" + height.ToString("0.00") + "|" + point.ToString("F2") + "|" + range.ToString("0.00") + "|" + distance.ToString("0.00")
                + "|" + (teleportGesture.Pinned ? "pinned" : teleportFloorApplies ? "kept" : "pointer");
            EnsurePreview();
            teleportClover = teleportClover ?? OrderClover.Build(previewRoot.transform);
            teleportClover?.Show(aerial);
            teleportClover?.Tick(true);
            teleportGuide = teleportGuide ?? new DestinationMarker("TeleportGuide");
            teleportGuide.Show(point, height, Legal);
        }

        // The last floor reading's parts, kept as they are so an aiming frame builds no text; the lab formats them on reading.
        private static bool floorRead;
        private static Vector2 floorPointer;
        private static GameObject floorHit;
        private static Vector3 floorAt;
        private static System.Type floorHandler;
        private static int floorFrame;

        /// <summary>Continuation 2 (the lab): what the last floor reading under the pointer saw (indoors the aim named the world
        /// origin in every pass).</summary>
        internal static string TeleportFloorReading => !floorRead ? null
            : "pointer " + floorPointer.ToString("F0") + " hit " + (floorHit != null ? floorHit.name : "none") + " at " + floorAt.ToString("F2")
                + " handler " + (floorHandler?.Name ?? "none") + " frame " + floorFrame;

        // The game's own reading of the point under the pointer in ability targeting (a character there: its position).
        private static Vector3? TeleportFloorAt(Vector2 pointer)
        {
            if (Game.Instance?.ClickEventsController == null || Game.GetCamera() == null) return null;
            Game.Instance.ClickEventsController.SelectClickObject(pointer, out GameObject hit, out Vector3 at, out var handler);
            floorRead = true;
            floorPointer = pointer;
            floorHit = hit;
            floorAt = at;
            floorHandler = handler?.GetType();
            floorFrame = Time.frameCount;
            if (!(handler is ClickWithSelectedAbilityHandler)) return null;
            UnitEntityView unit = hit != null ? hit.GetComponent<UnitEntityView>() : null;
            if (unit != null && unit.EntityData != null && unit.EntityData.IsInGame && !unit.EntityData.Destroyed) return unit.EntityData.Position;
            // A character out of the game (its view left behind) is no point; nothing hit, or a hit with no walkable floor within
            // a metre (indoors the pointer can meet a roof the camera sees through), is none.
            if (hit == null || unit != null) return null;
            var node = ObstacleAnalyzer.GetNearestNode(at);
            return node.node != null && node.node.Walkable && (node.clampedPosition - at).magnitude <= 1f ? at : (Vector3?)null;
        }

        private static void EndTeleportAim()
        {
            teleportCaster = null;
            teleportHeight = null;
            teleportFloor = null;
            teleportFloorApplies = false;
            TeleportAimState = null;
            teleportClover?.Hide();
            teleportGuide?.Hide();
        }

        // The click on a pinned teleport goes to the pinned floor point (Pro review R23): the pointer has moved up or down to
        // set the height, and the floor under it is not the point the player pinned.
        private static void TeleportClickPrefix(ClickWithSelectedAbilityHandler __instance, ref GameObject gameObject, ref Vector3 worldPosition, int button, bool simulate)
        {
            try
            {
                if (simulate || button != 0 || teleportCaster == null || !teleportFloorApplies || !teleportFloor.HasValue) return;
                AbilityData ability = __instance?.Ability;
                if (ability == null || !ReferenceEquals(ability.Caster?.Unit, teleportCaster) || !VerifiedTeleport(ability.Blueprint)) return;
                gameObject = null;
                worldPosition = teleportFloor.Value;
                TeleportClicksPinned++;
            }
            catch (Exception exception) { Main.Log("Flight aim: a teleport click kept the pointer's point: " + exception.Message); }
        }

        // The game drops its point targeting as the click issues the cast, before the teleport is delivered: the pin is taken
        // with the cast command itself.
        private static void NoteTeleportCast(Kingmaker.UnitLogic.Commands.UnitCommands commands, Kingmaker.UnitLogic.Commands.Base.UnitCommand command)
        {
            if (!(command is Kingmaker.UnitLogic.Commands.UnitUseAbility use) || !VerifiedTeleport(use.Spell?.Blueprint)) return;
            if (teleportCaster != null && teleportHeight.HasValue && ReferenceEquals(teleportCaster.Commands, commands))
            {
                PointTeleports.Pin(teleportCaster, teleportHeight.Value);
                return;
            }
            // A cast without this targeting's pin (S17-1): an earlier pin whose cast never arrived (interrupted) is dropped,
            // so it cannot stand for this teleport.
            UnitEntityData caster = use.Spell?.Caster?.Unit;
            if (caster != null) PointTeleports.Unpin(caster);
        }

        /// <summary>The height the caster pinned for the teleport now being delivered, or null.</summary>
        internal static float? TeleportPinFor(UnitEntityData caster) =>
            caster != null && ReferenceEquals(caster, teleportCaster) ? teleportHeight : null;
    }
}
