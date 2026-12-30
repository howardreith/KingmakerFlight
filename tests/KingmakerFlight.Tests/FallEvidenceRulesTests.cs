using System;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 23 (Codex R1-F5, R2-F3): the fall and observer verdicts accept the measured positive cases and reject each
    /// counterexample: an extra injury, an omitted or duplicated rule, a wrong recipient, a fabricated or duplicated product
    /// row, a wrong final height, an ungrounded release, an impact before contact, and an ineffective pause.
    /// </summary>
    public static class FallEvidenceRulesTests
    {
        // The 5 m fall as measured: one hit of 2, one impact rule of 1d6 for 3, grounded before the impact, one row.
        private static FallFacts Fall() => new FallFacts
        {
            HeightBefore = 5f, OwnedBefore = 5f, CarrierBefore = 5f, HeightAfter = 0f, IncomingRules = 1, IncomingDamage = 2, ImpactRules = 1, ImpactDice = 1,
            ImpactDamage = 3, OtherRules = 0, HpLost = 5, Grounded = true, GroundedFrame = 100, ImpactFrame = 101,
            Checks = 1, Failures = 1, Drops = 0, Begun = 1, Applied = 1, FallRows = 1, RowDice = 1, RowHpLost = 3, D20Rolls = 1, Margin = 7,
        };

        private static FallFacts Drop() => new FallFacts
        {
            HeightBefore = 5f, OwnedBefore = 5f, CarrierBefore = 5f, HeightAfter = 1.952f, IncomingRules = 1, IncomingDamage = 2, HpLost = 2,
            Checks = 1, Failures = 1, Drops = 1, Begun = 0, Applied = 0, FallRows = 0, D20Rolls = 1, Margin = 7,
        };

        private static FallFacts With(Func<FallFacts> make, Action<FallFacts> change)
        {
            FallFacts f = make();
            change(f);
            return f;
        }

        public static void TheHarnessExpectsDiceFromItsOwnHeight()
        {
            Assert.True(FallEvidenceRules.ExpectedDice(5f) == 1 && FallEvidenceRules.ExpectedDice(2.5f) == 0 && FallEvidenceRules.ExpectedDice(9.144f) == 3, "1, 0, 3");
            Assert.True(FallEvidenceRules.ExpectedDice(float.NaN) == 0 && FallEvidenceRules.ExpectedDice(100f) == 20, "none unmeasured; capped");
        }

        public static void AMeasuredFallPassesAndEachContradictionFails()
        {
            Assert.True(FallEvidenceRules.OneFall(Fall()), "the measured fall");
            Assert.True(FallEvidenceRules.OneFall(With(Fall, f => { f.HeightBefore = 2.5f; f.OwnedBefore = 2.5f; f.CarrierBefore = 2.5f; f.ImpactRules = 0; f.ImpactDice = -1; f.ImpactDamage = 0; f.HpLost = 2; f.RowDice = 0; f.RowHpLost = 0; f.ImpactFrame = -1; })), "below 10 ft: no impact");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.HpLost = 6)), "an extra injury");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.ImpactRules = 0)), "no impact rule");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.ImpactRules = 2)), "a duplicated impact rule");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.IncomingRules = 2)), "a duplicated hit");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.OtherRules = 1)), "damage from another source (a wrong recipient or rule)");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.FallRows = 2)), "a duplicated product row");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.FallRows = 0)), "no product row");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.RowHpLost = 4)), "a product row disagreeing with the impact");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.RowDice = 2)), "a product row with the wrong dice");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.ImpactDice = 2)), "an impact of the wrong dice");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => { f.ImpactDamage = 7; f.HpLost = 9; f.RowHpLost = 7; })), "an impact beyond its dice");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.Grounded = false)), "an ungrounded release");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.ImpactFrame = 99)), "the impact before the measured contact");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.Applied = 2)), "applied twice");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.HeightBefore = 0f)), "a zero measured elevation (the navigation anchor's reading)");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.CarrierBefore = 0f)), "the carrier disagreeing with the elevation");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.Failures = 0)), "no failed check");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.Margin = 4)), "a check missed by four is not a fall");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.Margin = int.MinValue)), "an unobserved margin");
            Assert.True(!FallEvidenceRules.OneFall(With(Fall, f => f.D20Rolls = 2)), "two d20 rolls for one hit");
            Assert.True(FallEvidenceRules.MissedByOneToFour(With(Drop, f => f.Margin = 2)) && !FallEvidenceRules.MissedByOneToFour(Drop()), "the miss by two");
        }

        public static void TheDropAndTheRecoveryRejectAnyFallInjury()
        {
            Assert.True(FallEvidenceRules.NoFall(Drop()), "the measured drop");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => f.Begun = 1)), "a fall begun");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => { f.ImpactRules = 1; f.HpLost = 5; })), "an impact");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => f.HpLost = 3)), "an extra injury");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => f.HeightAfter = 5f)), "an unchanged height after the drop");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => f.Grounded = true)), "grounded instead of dropped");
            Assert.True(!FallEvidenceRules.NoFall(With(Drop, f => f.Failures = 0)), "no failed check");
            Func<FallFacts> recovery = () => With(Drop, f => { f.Drops = 0; f.Begun = 1; f.HeightAfter = 0f; f.Grounded = true; f.GroundedFrame = 100; });
            Assert.True(FallEvidenceRules.NoInjuryRecovery(recovery()), "the measured recovery");
            Assert.True(!FallEvidenceRules.NoInjuryRecovery(With(recovery, f => { f.ImpactRules = 1; f.HpLost = 5; })), "a recovery that injured");
            Assert.True(!FallEvidenceRules.NoInjuryRecovery(With(recovery, f => f.Applied = 1)), "a recovery the product applied");
            Assert.True(!FallEvidenceRules.NoInjuryRecovery(With(recovery, f => f.FallRows = 1)), "a recovery with a fall row");
            Assert.True(FallEvidenceRules.DisabledRecovery(true, true, true, recovery()), "the measured disable");
            Assert.True(!FallEvidenceRules.DisabledRecovery(true, false, true, recovery()), "a disable that did not take effect");
            Assert.True(!FallEvidenceRules.DisabledRecovery(true, true, false, recovery()), "no re-enable");
            Assert.True(!FallEvidenceRules.DisabledRecovery(false, true, true, recovery()), "no fall pending at the disable");
            Assert.True(!FallEvidenceRules.DisabledRecovery(true, true, true, With(recovery, f => { f.Grounded = false; f.GroundedFrame = -1; })), "an ungrounded recovery");
            Assert.True(!FallEvidenceRules.DisabledRecovery(true, true, true, With(recovery, f => f.Margin = 3)), "a recovery from a miss by three");
        }

        public static void ThePauseMustBeMeasuredAndHoldTheImpact()
        {
            Assert.True(FallEvidenceRules.HeldWhilePaused(true, true, 0, 0, true, Fall()), "the measured pause");
            Assert.True(!FallEvidenceRules.HeldWhilePaused(false, true, 0, 0, true, Fall()), "an ineffective pause");
            Assert.True(!FallEvidenceRules.HeldWhilePaused(true, false, 0, 0, true, Fall()), "no fall pending during the pause");
            Assert.True(!FallEvidenceRules.HeldWhilePaused(true, true, 1, -3, true, Fall()), "an impact while paused");
            Assert.True(!FallEvidenceRules.HeldWhilePaused(true, true, 0, 0, false, Fall()), "no resume");
            Assert.True(!FallEvidenceRules.HeldWhilePaused(true, true, 0, 0, true, With(Fall, f => f.Applied = 0)), "nothing after the resume");
        }

        public static void TheObserverNeedsTheCurrentHitAndTheMeasuredMovement()
        {
            // The measured cells: a drop from 5 m to 1.952 m, and a touchdown from 0.5 m, each hit of 2 from the ally.
            // Arguments: row, ago, damage, fromAlly, incoming, rulesToFlyer, ruleDamage, hpLost, checks, failures, drops, touchdowns,
            // expectDrop, before, rowAfter, heightAfter, ownedAfter, grounded.
            Func<double, int, bool, int, int, int, int, int, int, int, float, float, float, bool, bool> drop = (ago, dmg, ally, inc, rules, hp, chk, fail, drp, td, rowAfter, after, owned, gnd) =>
                FallEvidenceRules.ObservedHit(true, ago, dmg, ally, inc, rules, 2, hp, chk, fail, drp, td, true, 5f, rowAfter, after, owned, gnd, 5f, 5f, owned);
            Func<double, int, bool, int, int, int, int, int, int, int, float, float, float, bool, bool> touch = (ago, dmg, ally, inc, rules, hp, chk, fail, drp, td, rowAfter, after, owned, gnd) =>
                FallEvidenceRules.ObservedHit(true, ago, dmg, ally, inc, rules, 2, hp, chk, fail, drp, td, false, .5f, rowAfter, after, owned, gnd, .5f, .5f, 0f);
            Assert.True(drop(2.1, 2, true, 1, 1, 2, 1, 1, 1, 0, 1.952f, 1.952f, 1.952f, false), "the drop");
            Assert.True(touch(2.1, 2, true, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "the touchdown");
            Assert.True(!drop(2.1, 2, true, 1, 1, 3, 1, 1, 1, 0, 1.952f, 1.952f, 1.952f, false), "an extra injury");
            Assert.True(!touch(double.NaN, 0, false, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "the current hit omitted");
            Assert.True(!touch(6.5, 2, true, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "only a previous hit listed");
            Assert.True(!touch(-0.5, 2, true, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "a negative age");
            Assert.True(!touch(2.1, 2, false, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "the hit from someone else");
            Assert.True(!touch(2.1, 2, true, 2, 2, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "a duplicated rule");
            Assert.True(!touch(2.1, 2, true, 1, 2, 2, 1, 1, 0, 1, 0f, 0f, float.NaN, true), "another rule to the flyer");
            Assert.True(!touch(2.1, 2, true, 1, 1, 2, 1, 0, 0, 1, 0f, 0f, float.NaN, true), "no failed check");
            Assert.True(!drop(2.1, 2, true, 1, 1, 2, 1, 1, 1, 0, 2.452f, 1.952f, 1.952f, false), "the row's own wrong height");
            Assert.True(!drop(2.1, 2, true, 1, 1, 2, 1, 1, 1, 0, 1.952f, 5f, 1.952f, false), "the measured height unchanged");
            Assert.True(!touch(2.1, 2, true, 1, 1, 2, 1, 1, 0, 1, .5f, 0f, float.NaN, true), "a touchdown row's own height 0.5 m");
            Assert.True(!touch(2.1, 2, true, 1, 1, 2, 1, 1, 0, 1, 0f, 0f, .5f, true), "a touchdown still held");
            Assert.True(!touch(2.1, 2, true, 1, 1, 2, 1, 1, 0, 1, 0f, .5f, float.NaN, false), "a touchdown above the surface");
            Assert.True(!FallEvidenceRules.ObservedHit(false, 2.1, 2, true, 1, 1, 2, 2, 1, 1, 1, 0, true, 5f, 1.952f, 1.952f, 1.952f, false, 5f, 5f, 1.952f), "no matching row");
            Assert.True(!FallEvidenceRules.ObservedHit(true, 2.1, 2, true, 1, 1, 2, 2, 1, 1, 1, 0, true, 5f, 1.952f, 1.952f, 1.952f, false, 4f, 5f, 1.952f), "the row's own starting height");
            Assert.True(!FallEvidenceRules.ObservedHit(true, 2.1, 2, true, 1, 1, 2, 2, 1, 1, 1, 0, true, 5f, 1.952f, 1.952f, 1.952f, false, 5f, 0f, 1.952f), "a measured start disagreeing");
            Assert.True(!FallEvidenceRules.ObservedHit(true, 2.1, 2, true, 1, 1, 2, 2, 1, 1, 1, 0, true, 5f, 1.952f, 1.952f, 1.952f, false, 5f, 5f, 5f), "the carrier not dropped");
        }
    }
}
