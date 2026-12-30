using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 23 (Codex R1-F5, R2-F3): the fall and observer cells' verdicts, without game types, so each counterexample can be
    /// driven offline. Each verdict reconciles facts the harness measures itself (the engine's damage rules to the flyer, seen by
    /// the harness's own rulebook listener; the hit points sampled before and after; the height and the navigation floor under
    /// the unit) with the product's own report, and rejects a missing, duplicated or contradictory fact.
    /// </summary>
    public sealed class FallFacts
    {
        // Measured by the harness.
        public float HeightBefore = float.NaN;
        public int IncomingRules;
        public int IncomingDamage;
        public int ImpactRules;
        public int ImpactDice = -1;
        public int ImpactDamage;
        public int OtherRules;
        public int HpLost = -1;
        public bool Grounded;
        public int GroundedFrame = -1;
        public int ImpactFrame = -1;

        // Reported by the product.
        public int Checks = -1;
        public int Drops = -1;
        public int Begun = -1;
        public int Applied = -1;
        public int FallRows = -1;
        public int RowDice = -1;
        public int RowHpLost = -1;
    }

    public static class FallEvidenceRules
    {
        public const double TenFeetMetres = 3.048;

        /// <summary>The harness's own expectation of a fall's dice from the height it measured (independent of the product).</summary>
        public static int ExpectedDice(float metres) =>
            float.IsNaN(metres) || metres <= 0f ? 0 : Math.Min(20, (int)Math.Floor(metres / TenFeetMetres + 1e-6));

        private static bool OneHitOnly(FallFacts f) => f.IncomingRules == 1 && f.OtherRules == 0 && f.Checks == 1;

        /// <summary>No fall: the 10 ft drop, the hit's own injury only, no impact rule, no fall row.</summary>
        public static bool NoFall(FallFacts f) =>
            OneHitOnly(f) && f.Drops == 1 && f.Begun == 0 && f.Applied == 0 && f.ImpactRules == 0 && f.FallRows == 0 && f.HpLost == f.IncomingDamage;

        /// <summary>
        /// One fall: grounded (measured), exactly the impact rules its measured height calls for (one rule of that many d6, at or
        /// after the first grounded frame, its damage within the dice's range), the hit points lost equal to the hit's and the
        /// impact's own damage, and one product row agreeing with both.
        /// </summary>
        public static bool OneFall(FallFacts f)
        {
            int dice = ExpectedDice(f.HeightBefore);
            if (!OneHitOnly(f) || f.Drops != 0 || f.Begun != 1 || f.Applied != 1 || !f.Grounded || f.GroundedFrame < 0) return false;
            bool impact = dice == 0
                ? f.ImpactRules == 0 && f.ImpactDamage == 0
                : f.ImpactRules == 1 && f.ImpactDice == dice && f.ImpactFrame >= f.GroundedFrame && f.ImpactDamage >= dice && f.ImpactDamage <= 6 * dice;
            return impact && f.HpLost == f.IncomingDamage + f.ImpactDamage && f.FallRows == 1 && f.RowDice == dice && f.RowHpLost == f.ImpactDamage;
        }

        /// <summary>A recovery: the fall began and ended with no injury beyond the hit's own, no impact rule, no fall row.</summary>
        public static bool NoInjuryRecovery(FallFacts f) =>
            OneHitOnly(f) && f.Begun == 1 && f.Applied == 0 && f.ImpactRules == 0 && f.FallRows == 0 && f.HpLost == f.IncomingDamage;

        /// <summary>
        /// The pause cell: the pause measured in effect throughout, the fall pending during it, no impact rule and no hit points
        /// lost while paused, and then one complete fall.
        /// </summary>
        public static bool HeldWhilePaused(bool pausedThroughout, bool pendingDuringPause, int impactsDuringPause, int hpChangeDuringPause, FallFacts f) =>
            pausedThroughout && pendingDuringPause && impactsDuringPause == 0 && hpChangeDuringPause == 0 && OneFall(f);

        /// <summary>
        /// The observer's hit cells: the product's row for this unit with the expected category; the current hit present in its
        /// damage list (the most recent entry, within the window, of exactly the rule's damage from the ally), the harness's
        /// listener seeing exactly that one rule; the hit points lost equal to it; one check; and the movement measured: a 10 ft
        /// drop to exactly the height before less 3.048 m, or a touchdown measured on the floor and no longer held.
        /// </summary>
        public static bool ObservedHit(bool rowMatches, double currentAgo, int currentDamage, bool currentFromAlly, int incomingRules, int ruleDamage,
            int hpLost, int checks, int drops, int touchdowns, bool expectDrop, float heightBefore, float heightAfter, bool grounded)
        {
            bool current = !double.IsNaN(currentAgo) && currentAgo <= 3.0 && currentDamage == ruleDamage && currentFromAlly && incomingRules == 1;
            if (!rowMatches || !current || hpLost != ruleDamage || checks != 1) return false;
            return expectDrop
                ? drops == 1 && touchdowns == 0 && !grounded && !float.IsNaN(heightAfter) && Math.Abs(heightAfter - (heightBefore - TenFeetMetres)) <= 0.01
                : touchdowns == 1 && drops == 0 && grounded && float.IsNaN(heightAfter);
        }
    }
}
