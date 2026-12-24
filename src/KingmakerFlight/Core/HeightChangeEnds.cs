namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 17 continuation (Pro review R36, owner item 7): what ends a height change under way, and what the player is
    /// told when a takeoff ends without reaching its height.
    /// <para>
    /// In real-time combat the game's party AI gives an idle party member an attack of its own, and a flyer climbing on a
    /// Flight order looks idle to it (run 20261224T154831Z: AiBrainController ran a UnitAttack 0.3 s into a takeoff on the
    /// Fly spell; the takeoff was stopped at 0.27 m and the low launch landed, with no message). A command the AI decided
    /// is not the player's newer order, so it does not end the player's height change. The player's own commands, the
    /// game's Stop and a script's command still do.
    /// </para>
    /// <para>
    /// A takeoff that ends anyway leaves the flyer either at the minimum hover height or above, or on the ground and
    /// released (a launch below the minimum cannot be left hovering); the player is told which.
    /// </para>
    /// </summary>
    public static class HeightChangeEnds
    {
        /// <summary>Whether a command run for the character ends its height change: every command but an AI decision's.</summary>
        public static bool EndsByCommand(bool aiDecision) => !aiDecision;

        /// <summary>
        /// The player's line after a takeoff ended without arriving: <paramref name="heldHeight"/> is the height Flight still
        /// holds (null when the flyer is on the ground and released).
        /// </summary>
        public static string TakeoffEnded(string name, float? heldHeight, float minimum)
        {
            if (heldHeight.HasValue && heldHeight.Value >= minimum - 0.001f)
                return name + ": the takeoff stopped at " + heldHeight.Value.ToString("0.00") + " m; still flying.";
            return name + ": the takeoff stopped below the lowest hover (" + minimum.ToString("0.0") + " m); landed.";
        }
    }
}
