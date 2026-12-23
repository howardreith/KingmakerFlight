using System;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R16, owner item 5): the height of a point teleport's target. While the game's own
    /// point targeting is aiming a verified teleport (an ability using the game's Dimension Door logic: Dimension Door, its
    /// party form, a school blink that uses it) for an airborne caster, Ctrl+wheel pins the altitude the caster arrives at
    /// above the target floor, shown with the game's indicator at that height over the pointed floor. The pinned point stays
    /// within the ability's range in three dimensions (the game measures it on the floor alone); no walking path is asked
    /// for (a teleport needs none). Escape ends the targeting, and the pin with it; the arrival is still kept within the
    /// destination's headroom (FlightApi.SettleRelocations).
    /// </summary>
    internal static partial class FlightAim
    {
        /// <summary>One Ctrl+wheel detent of the teleport height (metres).</summary>
        internal const float TeleportStepMetres = 0.25f;

        private static UnitEntityData teleportCaster;
        private static float? teleportHeight;
        private static OrderClover teleportClover;

        /// <summary>The pin as drawn now, "caster|height|point|range|3D distance", or null (the lab).</summary>
        public static string TeleportAimState { get; private set; }

        /// <summary>A height the lab sets for the pin, as a wheel would (consumed on the next frame).</summary>
        internal static float? TeleportHeightRequest;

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
            float? current = FlightApi.OwnedAltitude(caster);
            if (!ReferenceEquals(caster, teleportCaster))
            {
                teleportCaster = caster;
                teleportHeight = current;
            }
            AimInput input = Peek();
            float height = teleportHeight ?? current ?? Main.TakeoffAltitude;
            if (input.ModifierHeld && input.WheelSteps != 0) height += input.WheelSteps * TeleportStepMetres;
            if (TeleportHeightRequest.HasValue)
            {
                height = TeleportHeightRequest.Value;
                TeleportHeightRequest = null;
            }
            height = Mathf.Clamp(height, Main.Limits.Minimum, Main.Limits.Maximum);
            if (input.OverUi || !input.Ground.HasValue)
            {
                teleportHeight = height;
                teleportClover?.Hide();
                return;
            }
            Vector3 point = input.Ground.Value;
            // Within the ability's range in three dimensions: the pinned point no farther from the caster than the range.
            float range = ability.GetVisualDistance();
            float flat = new Vector2(point.x - caster.Position.x, point.z - caster.Position.z).magnitude;
            height = Mathf.Max(Main.Limits.Minimum, Mathf.Min(height, PointTeleportReach.HighestArrival(range, flat, caster.Position.y, point.y)));
            teleportHeight = height;
            Vector3 aerial = point + Vector3.up * height;
            float distance = (aerial - caster.Position).magnitude;
            TeleportAimState = caster.CharacterName + "|" + height.ToString("0.00") + "|" + point.ToString("F2") + "|" + range.ToString("0.00") + "|" + distance.ToString("0.00");
            EnsurePreview();
            teleportClover = teleportClover ?? OrderClover.Build(previewRoot.transform);
            teleportClover?.Show(aerial);
            teleportClover?.Tick(true);
        }

        private static void EndTeleportAim()
        {
            teleportCaster = null;
            teleportHeight = null;
            TeleportHeightRequest = null;
            TeleportAimState = null;
            teleportClover?.Hide();
        }

        // The game drops its point targeting as the click issues the cast, before the teleport is delivered: the pin is taken
        // with the cast command itself.
        private static void NoteTeleportCast(Kingmaker.UnitLogic.Commands.UnitCommands commands, Kingmaker.UnitLogic.Commands.Base.UnitCommand command)
        {
            if (teleportCaster == null || !teleportHeight.HasValue || !ReferenceEquals(teleportCaster.Commands, commands)) return;
            if (!(command is Kingmaker.UnitLogic.Commands.UnitUseAbility use) || !VerifiedTeleport(use.Spell?.Blueprint)) return;
            PointTeleports.Pin(teleportCaster, teleportHeight.Value);
        }

        /// <summary>The height the caster pinned for the teleport now being delivered, or null.</summary>
        internal static float? TeleportPinFor(UnitEntityData caster) =>
            caster != null && ReferenceEquals(caster, teleportCaster) ? teleportHeight : null;
    }
}
