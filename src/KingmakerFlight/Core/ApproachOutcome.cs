namespace KingmakerFlight.Core
{
    /// <summary>
    /// What Flight tells a flyer's player when an attack or ability it approached for ended without being used (FlightAim's
    /// watch; the engine says nothing). Sprint 19 (Codex R1-F8): the reason comes from the approach's actual end, not one
    /// sentence for every case. The engine aims a unit approach where the target stood at the click (s19-combat-open, the walker
    /// with Flight disabled too), so a target out of range at the end has moved; a target in range but out of sight was
    /// blocked; one in range and sight with no action left was out of actions. The invitation to click again is given only
    /// when the character still has the standard action and movement for it.
    /// </summary>
    public static class ApproachOutcome
    {
        public static string Message(string who, string what, bool inRange, bool inSight, bool standardHeld, bool movementLeft)
        {
            string reason = !inRange ? "the target was out of range when the approach ended (the game aims where it stood at the click)"
                : !inSight ? "the target was out of sight when the approach ended"
                : !standardHeld ? "no action was left when the approach ended"
                : "the approach ended before it could act";
            bool again = standardHeld && (inRange && inSight || movementLeft);
            return who + ": " + what + " was not used: " + reason + "." + (again ? " Click the target again to act from here." : "");
        }
    }
}
