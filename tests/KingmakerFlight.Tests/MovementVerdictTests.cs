using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The s02-movement verdicts: the old false failure (text success) and false passes are rejected.</summary>
    public static class MovementVerdictTests
    {
        private static CommandOutcome Paid(float? before, float? after, float spent) => new CommandOutcome
        {
            Action = "altitude", Accepted = true, AltitudeBefore = before, AltitudeAfter = after, SpentSeconds = spent, Mode = "TurnBased",
            Text = "altitude ok at " + after + " m",
        };

        public static void AnAcceptedStepWithItsSuccessTextPassesOnTheStructuredOutcome()
        {
            // The old predicate expected a null result, but the product's success is text such as "altitude ok": a false failure.
            Assert.True(MovementChecks.PaidStep(Paid(null, 3f, 1f), null, 3f, 3.0f, 1f, 1f), "takeoff 0 -> 3 m charged 1 s");
            Assert.True(MovementChecks.PaidStep(Paid(3f, null, 1f), 3f, null, 0.0f, 1f, 1f), "landing 3 -> 0 m charged 1 s");
        }

        public static void AStepMustMatchItsAltitudesMeasurementAndBothDebits()
        {
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0.33f), 3f, 5f, 4f, 0.33f, 0.33f), "wrong altitude after");
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0.33f), 3f, 4f, null, 0.33f, 0.33f), "height not measured");
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0.33f), 3f, 4f, 3.0f, 0.33f, 0.33f), "measured at the old height");
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0f), 3f, 4f, 4f, 0.33f, 0.33f), "the product charged nothing");
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0.33f), 3f, 4f, 4f, 0f, 0.33f), "the engine's budget did not move");
            Assert.True(!MovementChecks.PaidStep(Paid(3f, 4f, 0.33f), 3f, 4f, 4f, null, 0.33f), "the engine debit not measured");
            CommandOutcome free = Paid(3f, 4f, 0f);
            free.Mode = "OutOfCombat";
            Assert.True(!MovementChecks.PaidStep(free, 3f, 4f, 4f, 0f, 0f), "a change outside turn-based combat is not a paid step");
        }

        public static void AnOutOfTurnRefusalMustHappenWhileAirborne()
        {
            var airborne = new CommandOutcome { Accepted = false, Refusal = "in turn-based combat, altitude changes only on this character's own turn", AltitudeBefore = 3f, AltitudeAfter = 3f };
            Assert.True(MovementChecks.RefusedWhileAirborne(airborne, "own turn", 1.2f, 1.2f), "refused at 3 m, unchanged");
            // The old false pass: after the flyer had landed, a refused grounded takeoff left null == null.
            var grounded = new CommandOutcome { Accepted = false, Refusal = airborne.Refusal, AltitudeBefore = null, AltitudeAfter = null };
            Assert.True(!MovementChecks.RefusedWhileAirborne(grounded, "own turn", 1.2f, 1.2f), "a grounded refusal is not the airborne case");
            Assert.True(!MovementChecks.RefusedWhileAirborne(airborne, "own turn", 1.2f, 1.5f), "the budget changed");
            Assert.True(!MovementChecks.RefusedWhileAirborne(airborne, "not enough movement", 1.2f, 1.2f), "the wrong reason");
        }

        public static void HazardMembershipNeedsThePinnedAreaAndTheSameFootprint()
        {
            Assert.True(MovementChecks.AirborneExcluded(true, true, false, true, 3, 0.65f, 0.65f, 1.52f), "ally in, airborne flyer excluded");
            Assert.True(!MovementChecks.AirborneExcluded(false, true, false, true, 3, 0.65f, 0.65f, 1.52f), "another area blueprint");
            Assert.True(!MovementChecks.AirborneExcluded(true, true, false, true, 3, 2.0f, 0.65f, 1.52f), "the flyer was outside the footprint anyway");
            Assert.True(!MovementChecks.AirborneExcluded(true, true, false, false, 3, 0.65f, 0.65f, 1.52f), "the flyer was not airborne");
            Assert.True(!MovementChecks.AirborneExcluded(true, true, false, true, 0, 0.65f, 0.65f, 1.52f), "no exclusion by the product was counted");
            Assert.True(!MovementChecks.AirborneExcluded(true, null, false, true, 3, 0.65f, 0.65f, 1.52f), "ally membership not measured");
        }

        public static void TheHazardEffectStaysUnprovenWithoutAnObservedSave()
        {
            Assert.True(MovementChecks.EffectExcluded(1, 0), "the ally saved, the flyer did not");
            Assert.True(!MovementChecks.EffectExcluded(0, 0), "no save observed: membership only, the effect is unproven");
            Assert.True(!MovementChecks.EffectExcluded(2, 1), "the airborne flyer was made to save");
        }
    }
}
