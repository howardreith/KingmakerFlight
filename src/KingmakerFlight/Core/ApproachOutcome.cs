namespace KingmakerFlight.Core
{
    /// <summary>
    /// What Flight tells a flyer's player when an attack or ability it approached for ended without being used (FlightAim's
    /// watch; the engine says nothing). Sprint 19 (Codex R1-F8): the reason comes from the approach's actual end, not one
    /// sentence for every case: out of range at the end (in turn-based combat the engine aims where the target stood at the
    /// click, s19-combat-open, the walker with Flight disabled too; Codex R2 (R1-F8): the cause is not claimed in the message),
    /// in range but out of sight, or in range and sight with no action left. The invitation to click again is given only when
    /// the character still has the standard action and, out of range, the movement left covers the travel the order needs
    /// (Codex R3, R1-F8: not merely some movement).
    /// </summary>
    public static class ApproachOutcome
    {
        public static string Message(string who, string what, bool inRange, bool inSight, bool standardHeld, bool travelAffordable)
        {
            string reason = !inRange ? "the target was out of range when the approach ended"
                : !inSight ? "the target was out of sight when the approach ended"
                : !standardHeld ? "no action was left when the approach ended"
                : "the approach ended before it could act";
            bool again = standardHeld && (inRange && inSight || !inRange && travelAffordable);
            return who + ": " + what + " was not used: " + reason + "." + (again ? " Click the target again to act from here." : "");
        }
    }
}
