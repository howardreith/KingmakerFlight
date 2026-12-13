using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>A continuous order's extra charged as it is earned (Sprint 08, <see cref="ProgressCharge"/>).</summary>
    public static class ProgressChargeTests
    {
        private const float Speed = 9.144f / 6f; // 30 ft a round

        private static void Near(float expected, float actual, float tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance) throw new Exception(message + ": expected " + expected + " but was " + actual);
        }

        // Walks the route in ticks (the game's charge) and charges the extra due after each, as the order would.
        private static void Fly(ProgressCharge charge, float fromFraction, float toFraction, float overrunFactor = 1f, int ticks = 50)
        {
            for (int i = 1; i <= ticks; i++)
            {
                float step = (toFraction - fromFraction) / ticks;
                charge.ObserveWalk(step * charge.RouteMetres * overrunFactor / Speed, Speed);
                charge.Charged(charge.DueAt(fromFraction + step * i));
            }
        }

        public static void AStopHalfwayOnFourUpFourForwardCostsAboutFourMetres()
        {
            // Pilot on, 4 m forward and 4 m up: base 8 m, walk 4 m, extra 4 m. Halfway: 2 m walked, 2 m charged.
            var charge = new ProgressCharge(8f, 4f, Speed);
            Fly(charge, 0f, 0.5f);
            Near(4f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "about 4 m in all at halfway");
            Near(2f, charge.ChargedMetres, 0.001f, "no prepayment for the unused half");
        }

        public static void TheWholeOrderCostsItsBase()
        {
            var charge = new ProgressCharge(8f, 2f, Speed); // 2 m forward, 4 m up, pilot on
            Fly(charge, 0f, 1f);
            Near(8f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "the base, once");
            Near(0f, charge.DueAt(1f), 0.0001f, "nothing more at the end");
            Near(0f, charge.ResidualAt(1f), 0.0001f, "no residual");
        }

        public static void AWalkThatRunsOverIsAbsorbedByTheExtra()
        {
            var charge = new ProgressCharge(4f, 3f, Speed); // 3 m walk with a 1 m climb
            Fly(charge, 0f, 1f, 1f + 0.05f / 3f);
            Near(4f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "5 cm of overrun taken off the extra");
            Near(0f, charge.ResidualAt(1f), 0.0001f, "within the extra: no residual");
        }

        public static void AShallowPilotDescentHasNoExtraToAbsorbAnOverrun()
        {
            var charge = new ProgressCharge(4f, 4f, Speed); // 4 m forward, 2 m down, pilot on: max(4, 2) = 4
            Near(0f, charge.ExtraMetres, 0.0001f, "no extra beyond the walk");
            Fly(charge, 0f, 1f, 1f + 0.05f / 4f);
            Near(0f, charge.ChargedMetres, 0.0001f, "Flight charges nothing");
            Near(0.05f, charge.ResidualAt(1f), 0.001f, "the 5 cm overrun stays as the order's residual");
        }

        public static void NeverMoreThanTheExtraNorAheadOfTheProgress()
        {
            var charge = new ProgressCharge(6f, 4f, Speed);
            Near(0f, charge.DueAt(0f), 0.0001f, "nothing before any progress");
            charge.ObserveWalk(1f / Speed, Speed);
            Near(0.5f, charge.DueAt(0.25f), 0.0001f, "a quarter: 1.5 m earned, 1 m walked");
            charge.Charged(charge.DueAt(0.25f));
            Near(0f, charge.DueAt(0.25f), 0.0001f, "nothing twice");
            Near(1.5f, charge.DueAt(5f), 0.0001f, "clamped progress, and never past the extra: 2 m in all");
        }

        public static void ASpeedChangeChargesTheExtraInProportionOnly()
        {
            var charge = new ProgressCharge(6f, 4f, Speed);
            charge.ObserveWalk(1f / (Speed * 2f), Speed * 2f); // hasted: the walk no longer reconciles
            Assert.True(charge.SpeedChanged, "the speed changed");
            Near(1f, charge.DueAt(0.5f), 0.0001f, "half the 2 m extra at halfway, whatever was walked");
        }

        public static void MovementSpentOnAnythingElseIsNotWalked()
        {
            // Only the walk's own ticks are observed: an unrelated debit never shows here, so it is never absorbed.
            var charge = new ProgressCharge(4f, 3f, Speed);
            Fly(charge, 0f, 1f);
            Near(1f, charge.ChargedMetres, 0.001f, "the full metre of extra is charged; the unrelated debit stays the game's");
        }
    }
}
