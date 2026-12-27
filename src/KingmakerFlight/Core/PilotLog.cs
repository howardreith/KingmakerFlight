using System;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 (owner item 8): the line a pilot decision leaves in the game's scrollable combat log, once per roll.
    /// "Leinna · sharp turn 154° · Fly 5 + 9 = 14 vs DC 15 · failed. No movement spent. Another sharp turn is unavailable
    /// until next turn." The modifier's parts go into the entry's tooltip.
    /// </summary>
    public static class PilotLog
    {
        /// <summary>The roll as the combat log shows it: "Fly 5 + 9 = 14 vs DC 15 · failed".</summary>
        public static string Roll(FlyCheckResult roll) =>
            "Fly " + roll.Die + (roll.Modifier < 0 ? " - " : " + ") + Math.Abs(roll.Modifier) + " = " + roll.Total + " vs DC " + roll.Dc
            + " · " + (roll.Success ? "succeeded" : "failed");

        /// <summary>One decision: the actor, what was checked, the roll and what it led to.</summary>
        public static string Line(string actor, string what, FlyCheckResult roll, string consequence) =>
            actor + " · " + what + " · " + Roll(roll) + "." + (string.IsNullOrEmpty(consequence) ? "" : " " + consequence);

        /// <summary>A decision without a roll (the check could not be made, or a refusal explained once).</summary>
        public static string Note(string actor, string what, string consequence) =>
            actor + " · " + what + (string.IsNullOrEmpty(consequence) ? "." : ". " + consequence);

        /// <summary>What a failed order's maneuvers block for the rest of the turn ("sharp turn", "reversal", "steep climb").</summary>
        public static string Blocked(params string[] keys) => Blocked(CombatMode.TurnBased, keys);

        /// <summary>The same in <paramref name="mode"/>: in real time until the flyer completes a round (Sprint 18, R1-F3).</summary>
        public static string Blocked(CombatMode mode, params string[] keys)
        {
            bool turn = false, climb = false, other = false;
            foreach (string key in keys ?? new string[0])
            {
                if (key == "sharp turn" || key == "reversal") turn = true;
                else if (key == "steep climb") climb = true;
                else other = true;
            }

            string blocked = turn && climb ? "Sharp turns and steep climbs are"
                : turn ? "Another sharp turn is"
                : climb ? "Steep climbs are"
                : other ? "That maneuver is" : null;
            return "No movement spent." + (blocked == null ? "" : " " + blocked + " unavailable " + (mode == CombatMode.RealTime ? "until this flyer completes a round of combat time." : "until next turn."));
        }

        /// <summary>
        /// The tooltip: the modifier's parts ("Fly +9: Dex +3, armor check +0, size +0, good +4, Fly CL 5 (half) +2"). Built
        /// from the parts, so a part's own parentheses stay intact.
        /// </summary>
        public static string Breakdown(FlyModifier modifier) =>
            modifier == null ? null : modifier.Available
                ? "Fly " + FlyCheckText.Signed(modifier.Total) + ": " + string.Join(", ", modifier.Parts.Select(p => p.ToString()).ToArray())
                : "Fly modifier " + modifier.Describe();
    }
}
