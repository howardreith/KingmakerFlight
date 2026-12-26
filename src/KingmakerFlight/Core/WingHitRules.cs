using System;

namespace KingmakerFlight.Core
{
    /// <summary>What a hit to a winged flyer leads to.</summary>
    public enum WingHitOutcome
    {
        /// <summary>No check: the pilot is off, the flyer is not on physical wings, or nothing was dealt.</summary>
        None,

        /// <summary>The check succeeded: the flyer stays aloft.</summary>
        StaysAloft,

        /// <summary>The check failed: the flyer drops 10 ft and stays airborne.</summary>
        Drops,

        /// <summary>The check failed and 10 ft lower is below the minimum hover: a safe touchdown, no damage.</summary>
        TouchesDown,

        /// <summary>The check could not be made (a reading is missing): a safe landing.</summary>
        CannotCheck,
    }

    /// <summary>
    /// Sprint 16 (owner item 8, PF1 Fly skill "attacked while flying"), Pro review R18: with the maneuverability pilot on, a
    /// flyer held up by physical wings that is dealt damage makes one DC 10 Fly check per resolved damaging event, in or out
    /// of its own turn, in turn-based or real-time combat. A failure drops it 10 ft with no movement spent and no attack of
    /// opportunity; a drop below the minimum hover is a safe touchdown (this sprint's adaptation: falling damage and failing
    /// by five stay with the separate falling project). Travel under way ends, settled for what it earned, a paid ascent
    /// included. A flyer whose bound source is the Fly spell is exempt, whatever Wings it also has.
    /// </summary>
    public static class WingHitRules
    {
        public const int Dc = 10;

        /// <summary>How far a failed check drops the flyer (10 ft).</summary>
        public const float DropMetres = 3.048f;

        /// <summary>
        /// Whether a queued check is still rolled when it resolves: not for a flyer the hit left dead or unconscious (the
        /// lifecycle matrix's gap 3, `40b31b8`; what happens to an unconscious flyer is not this check's to decide).
        /// </summary>
        public static bool RollsAtResolve(bool dead, bool conscious) => !dead && conscious;

        /// <summary>Whether a resolved damaging event calls for the check.</summary>
        public static bool Applies(bool pilotOn, bool airborne, bool boundToSpell, bool pilotCovers, int damage) =>
            pilotOn && airborne && !boundToSpell && pilotCovers && damage > 0;

        /// <summary>The outcome of the check, and the height the flyer drops to when it stays airborne.</summary>
        public static WingHitOutcome Outcome(bool modifierAvailable, bool success, float height, float minimum, out float dropTo)
        {
            dropTo = height;
            if (!modifierAvailable) return WingHitOutcome.CannotCheck;
            if (success) return WingHitOutcome.StaysAloft;
            dropTo = height - DropMetres;
            return dropTo < minimum ? WingHitOutcome.TouchesDown : WingHitOutcome.Drops;
        }

        /// <summary>What the combat log says happened after the roll.</summary>
        public static string Consequence(WingHitOutcome outcome, float dropTo) =>
            outcome == WingHitOutcome.StaysAloft ? "Stays aloft."
            : outcome == WingHitOutcome.Drops ? "Drops 10 ft to " + dropTo.ToString("0.00") + " m; no movement spent."
            : outcome == WingHitOutcome.TouchesDown ? "Drops 10 ft and touches down safely; no damage."
            : outcome == WingHitOutcome.CannotCheck ? "The Fly check cannot be made; lands safely." : null;
    }
}
