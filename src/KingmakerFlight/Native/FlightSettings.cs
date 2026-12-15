using UnityModManagerNet;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The mod's saved options (Unity Mod Manager keeps them beside the mod). One option so far: the diagnostic flight
    /// panel for mouse and keyboard, off by default (<see cref="KingmakerFlight.Core.PanelDisplay"/>).
    /// </summary>
    public sealed class FlightSettings : UnityModManager.ModSettings
    {
        public bool DiagnosticPanel;

        /// <summary>
        /// The maneuverability pilot (Sprint 07, experimental): Fly checks, half-speed climbs and turn costs for Wings in
        /// turn-based combat. Off by default; switched only out of combat with everyone on the ground (FlightApi.SetPilot).
        /// </summary>
        public bool ManeuverabilityPilot;

        /// <summary>Experimental destination previews for one airborne mouse/keyboard flyer.</summary>
        public bool DestinationControls;

        public override void Save(UnityModManager.ModEntry modEntry) => Save(this, modEntry);
    }
}
