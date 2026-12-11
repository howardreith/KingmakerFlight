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

        public override void Save(UnityModManager.ModEntry modEntry) => Save(this, modEntry);
    }
}
