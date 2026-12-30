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
        // Measured by the harness. Elevation is the entity above the engine's placement raycast surface (NativeProbe.GroundBelow);
        // the carrier is the unit's native FlyHeight; the owned height is the product's (which the elevation must agree with).
        public float HeightBefore = float.NaN;
        public float OwnedBefore = float.NaN;
        public float CarrierBefore = float.NaN;
        public float HeightAfter = float.NaN;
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

        // Codex R4 (R2-F3): the Fly check as the harness observed it: the flyer's d20 rules seen by its own listener and the
        // margin from the resolved die and the Fly modifier the harness read before the hit (DC 10 less die and modifier).
        public int D20Rolls = -1;
        public int Margin = int.MinValue;

        // Reported by the product.
        public int Checks = -1;
        public int Failures = -1;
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

        /// <summary>The measured elevation, the carrier and the product's owned height agree before the hit (within 2 cm).</summary>
        public static bool HeightsAgree(FallFacts f) =>
            !float.IsNaN(f.HeightBefore) && Math.Abs(f.HeightBefore - f.OwnedBefore) <= 0.02 && Math.Abs(f.HeightBefore - f.CarrierBefore) <= 0.02;

        // One hit rule, no other, one failed check (one d20 observed, missed by at least one), heights agreeing.
        private static bool OneHitOnly(FallFacts f) =>
            f.IncomingRules == 1 && f.OtherRules == 0 && f.Checks == 1 && f.Failures == 1 && f.D20Rolls == 1 && f.Margin >= 1 && HeightsAgree(f);

        /// <summary>The observed check missed by one to four (the 10 ft drop's margin with the switch on).</summary>
        public static bool MissedByOneToFour(FallFacts f) => f.Margin >= 1 && f.Margin <= 4;

        /// <summary>No fall: the 10 ft drop, the hit's own injury only, no impact rule, no fall row.</summary>
        public static bool NoFall(FallFacts f) =>
            OneHitOnly(f) && f.Drops == 1 && f.Begun == 0 && f.Applied == 0 && f.ImpactRules == 0 && f.FallRows == 0 && f.HpLost == f.IncomingDamage
            && !f.Grounded && !float.IsNaN(f.HeightAfter) && Math.Abs(f.HeightAfter - (f.HeightBefore - TenFeetMetres)) <= 0.02;

        /// <summary>
        /// One fall: grounded (measured), exactly the impact rules its measured height calls for (one rule of that many d6, at or
        /// after the first grounded frame, its damage within the dice's range), the hit points lost equal to the hit's and the
        /// impact's own damage, and one product row agreeing with both.
        /// </summary>
        public static bool OneFall(FallFacts f)
        {
            int dice = ExpectedDice(f.HeightBefore);
            if (!OneHitOnly(f) || f.Margin < 5 || f.Drops != 0 || f.Begun != 1 || f.Applied != 1 || !f.Grounded || f.GroundedFrame < 0) return false;
            bool impact = dice == 0
                ? f.ImpactRules == 0 && f.ImpactDamage == 0
                : f.ImpactRules == 1 && f.ImpactDice == dice && f.ImpactFrame >= f.GroundedFrame && f.ImpactDamage >= dice && f.ImpactDamage <= 6 * dice;
            return impact && f.HpLost == f.IncomingDamage + f.ImpactDamage && f.FallRows == 1 && f.RowDice == dice && f.RowHpLost == f.ImpactDamage;
        }

        /// <summary>A recovery: the fall began and ended with no injury beyond the hit's own, no impact rule, no fall row.</summary>
        public static bool NoInjuryRecovery(FallFacts f) =>
            OneHitOnly(f) && f.Margin >= 5 && f.Begun == 1 && f.Applied == 0 && f.ImpactRules == 0 && f.FallRows == 0 && f.HpLost == f.IncomingDamage
            && f.Grounded && f.GroundedFrame >= 0;

        /// <summary>The disable recovery: the fall pending at the disable, the disable and the re-enable each measured in effect.</summary>
        public static bool DisabledRecovery(bool pendingAtDisable, bool disabledTookEffect, bool reenabled, FallFacts f) =>
            pendingAtDisable && disabledTookEffect && reenabled && NoInjuryRecovery(f);

        /// <summary>
        /// The pause cell: the pause measured in effect throughout, the fall pending during it, no impact rule and no hit points
        /// lost while paused, and then one complete fall.
        /// </summary>
        public static bool HeldWhilePaused(bool pausedThroughout, bool pendingDuringPause, int impactsDuringPause, int hpChangeDuringPause, bool resumed, FallFacts f) =>
            pausedThroughout && pendingDuringPause && impactsDuringPause == 0 && hpChangeDuringPause == 0 && resumed && OneFall(f);

        /// <summary>
        /// The observer's hit cells: the product's row for this unit with the expected category; the current hit present in its
        /// damage list (the most recent entry, within the window, of exactly the rule's damage from the ally), the harness's
        /// listener seeing exactly that one rule; the hit points lost equal to it; one check; and the movement measured: a 10 ft
        /// drop to exactly the height before less 3.048 m, or a touchdown measured on the floor and no longer held.
        /// </summary>
        /// <param name="rowAfter">The observation row's own height after the event (its <c>after=</c> field; NaN when absent).</param>
        /// <param name="heightAfter">The measured elevation after the event (the entity above the placement raycast surface).</param>
        /// <param name="ownedAfter">The product's owned height after the event (NaN when not held).</param>
        /// <param name="rowBefore">The observation row's own height before the event (its <c>before=</c> field).</param>
        /// <param name="elevationBefore">The measured elevation before the hit.</param>
        /// <param name="carrierAfter">The native carrier after the event.</param>
        public static bool ObservedHit(bool rowMatches, double currentAgo, int currentDamage, bool currentFromAlly, int incomingRules, int rulesToFlyer, int ruleDamage,
            int hpLost, int checks, int failures, int drops, int touchdowns, bool expectDrop, float heightBefore, float rowAfter, float heightAfter, float ownedAfter, bool grounded,
            float rowBefore, float elevationBefore, float carrierAfter)
        {
            // Codex R4 (R1-F5): the starting height from three sources (owned, measured, the row's own) and the carrier after.
            if (float.IsNaN(rowBefore) || Math.Abs(rowBefore - heightBefore) > 0.01 || Math.Abs(elevationBefore - heightBefore) > 0.02) return false;
            float expectedCarrier = expectDrop ? heightBefore - (float)TenFeetMetres : 0f;
            if (float.IsNaN(carrierAfter) || Math.Abs(carrierAfter - expectedCarrier) > 0.01) return false;
            bool current = !double.IsNaN(currentAgo) && currentAgo >= 0.0 && currentAgo <= 3.0 && currentDamage == ruleDamage && currentFromAlly
                && incomingRules == 1 && rulesToFlyer == 1;
            if (!rowMatches || !current || hpLost != ruleDamage || checks != 1 || failures != 1 || float.IsNaN(rowAfter)) return false;
            float dropped = heightBefore - (float)TenFeetMetres;
            return expectDrop
                ? drops == 1 && touchdowns == 0 && !grounded && Math.Abs(rowAfter - dropped) <= 0.01 && Math.Abs(heightAfter - dropped) <= 0.02
                    && Math.Abs(ownedAfter - dropped) <= 0.01
                : touchdowns == 1 && drops == 0 && grounded && float.IsNaN(ownedAfter) && Math.Abs(rowAfter) <= 0.001 && Math.Abs(heightAfter) <= 0.05;
        }
    }
}
