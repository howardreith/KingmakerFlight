using UnityModManagerNet;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Unity Mod Manager stores these options beside the mod. They all default to off.
    /// </summary>
    public sealed class FlightSettings : UnityModManager.ModSettings
    {
        public bool DiagnosticPanel;

        /// <summary>
        /// The pilot adds Fly checks, maneuver costs and the combined route price.
        /// Change it only out of combat with everyone on the ground.
        /// </summary>
        public bool ManeuverabilityPilot;

        /// <summary>Optional destination previews, Page key planning and gamepad aiming.</summary>
        public bool DestinationControls;

        /// <summary>
        /// Spell flight (Sprint 14, experimental): Flight offers its own Fly on the Sorcerer/Wizard lists when no other mod
        /// supplies one, and a Fly effect (Flight's or a verified provider's) lets its recipient take off. Off by default.
        /// Flight's own Fly stays registered either way, so a save that learned it loads while Flight is installed.
        /// </summary>
        public bool SpellFlight;

        /// <summary>
        /// Falling (Sprint 23, experimental): with the maneuverability pilot on, a Wings flyer that fails the check after a hit to
        /// the wings by five or more falls to the floor beneath and takes 1d6 per complete 10 ft through the game's damage (at
        /// most 20d6). Off by default; off keeps every path as before (a 10 ft drop or a safe landing).
        /// </summary>
        public bool Falling;

        public override void Save(UnityModManager.ModEntry modEntry) => Save(this, modEntry);
    }
}
