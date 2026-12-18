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

        public static void TheMinimumHeightTakeoffAndItsLandingAreJudgedAtHalfAMetre()
        {
            // s02-movement's steps under the minimum-height takeoff, at 3 m/s: 0 -> 0.5 m, 0.5 -> 1.5 m, 1.5 -> 0.5 m, landing.
            const float half = 0.5f / 3f, one = 1f / 3f;
            Assert.True(MovementChecks.PaidStep(Paid(null, 0.5f, half), null, 0.5f, 0.5f, half, half), "takeoff 0 -> 0.5 m charged 0.5 m");
            Assert.True(MovementChecks.PaidStep(Paid(0.5f, 1.5f, one), 0.5f, 1.5f, 1.5f, one, one), "climb 0.5 -> 1.5 m charged 1 m");
            Assert.True(MovementChecks.PaidStep(Paid(1.5f, 0.5f, one), 1.5f, 0.5f, 0.5f, one, one), "descend 1.5 -> 0.5 m charged 1 m");
            Assert.True(MovementChecks.PaidStep(Paid(0.5f, null, half), 0.5f, null, 0.0f, half, half), "landing 0.5 -> 0 m charged 0.5 m");
            // The old default is not the new one: a takeoff to 3 m, or one charged 3 m, is not the 0.5 m takeoff.
            Assert.True(!MovementChecks.PaidStep(Paid(null, 3f, 1f), null, 0.5f, 3.0f, 1f, half), "a takeoff that went to 3 m");
            Assert.True(!MovementChecks.PaidStep(Paid(null, 0.5f, 1f), null, 0.5f, 0.5f, 1f, half), "a 0.5 m takeoff charged 3 m by the product and the engine");
            Assert.True(!MovementChecks.PaidStep(Paid(null, 0.5f, half), null, 0.5f, 0.5f, 1f, half), "the engine debited 3 m");
            Assert.True(!MovementChecks.PaidStep(Paid(null, 0.5f, half), null, 0.5f, 3.0f, half, half), "reported at 0.5 m but measured at 3 m");
            Assert.True(!MovementChecks.PaidStep(Paid(0.5f, null, 1f), 0.5f, null, 0.0f, 1f, half), "a landing from 0.5 m charged 3 m");
        }

        private static CommandOutcome RefusedTakeoff() => new CommandOutcome
        {
            Action = "takeoff", Accepted = false, Refusal = "not enough movement left: 1.6 ft of altitude needs 1.6 ft of movement, 0.8 ft left",
            AltitudeBefore = null, AltitudeAfter = null, SpentSeconds = 0f, Mode = "TurnBased",
        };

        public static void AnUnaffordableTakeoffMustChangeNothingAtAll()
        {
            // 0.25 m left of the 0.5 m the takeoff costs; budget 0.082 s and cooldown 5.918 s, both unchanged; carrier 0, on
            // its surface, nothing owned, no carrier write.
            Assert.True(MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "refused atomically on the ground");

            CommandOutcome accepted = RefusedTakeoff();
            accepted.Accepted = true;
            accepted.Refusal = null;
            Assert.True(!MovementChecks.RefusedWhileGrounded(accepted, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "an accepted takeoff");
            CommandOutcome otherReason = RefusedTakeoff();
            otherReason.Refusal = "in turn-based combat, altitude changes only on this character's own turn";
            Assert.True(!MovementChecks.RefusedWhileGrounded(otherReason, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "refused for another reason");
            CommandOutcome outOfCombat = RefusedTakeoff();
            outOfCombat.Mode = "OutOfCombat";
            Assert.True(!MovementChecks.RefusedWhileGrounded(outOfCombat, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "not decided in turn-based combat");
            CommandOutcome airborne = RefusedTakeoff();
            airborne.AltitudeBefore = 0.5f;
            airborne.AltitudeAfter = 0.5f;
            Assert.True(!MovementChecks.RefusedWhileGrounded(airborne, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "an airborne refusal is not the grounded case");
            CommandOutcome raised = RefusedTakeoff();
            raised.AltitudeAfter = 0.5f;
            Assert.True(!MovementChecks.RefusedWhileGrounded(raised, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "reported refused but airborne afterwards");
            CommandOutcome charged = RefusedTakeoff();
            charged.SpentSeconds = 0.05f;
            Assert.True(!MovementChecks.RefusedWhileGrounded(charged, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "the product charged something");

            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.5f, 0.164f, 0.164f, 5.836f, 5.836f, 0f, 0.01f, null, 0, 0), "the movement left covered the takeoff: not the rule's refusal");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, null, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "the movement left not measured");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.05f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "the turn's movement left changed");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.95f, 0f, 0.01f, null, 0, 0), "the engine's move cooldown changed");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, null, null, 0f, 0.01f, null, 0, 0), "the cooldown not measured");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0.5f, 0.01f, null, 0, 0), "the carrier was written");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.5f, null, 0, 0), "the entity was off its surface");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, null, null, 0, 0), "the entity's height not measured");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, 0.5f, 0, 0), "the product owned an altitude");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 1, 0), "a product record was left");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, null, 0), "the product's records not read");
            Assert.True(!MovementChecks.RefusedWhileGrounded(RefusedTakeoff(), "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 2), "the carrier's setter was called (written and restored)");
            Assert.True(!MovementChecks.RefusedWhileGrounded(null, "not enough movement", 0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.01f, null, 0, 0), "no outcome");
        }

        private static CommandOutcome Free(float? before, float? after) => new CommandOutcome
        {
            Action = before.HasValue ? after.HasValue ? "altitude" : "land" : "takeoff", Accepted = true, AltitudeBefore = before, AltitudeAfter = after, SpentSeconds = 0f, Mode = "OutOfCombat",
        };

        public static void AFreeStepOutOfCombatMustMatchItsAltitudesAndChargeNothing()
        {
            // s06-takeoff's key commands out of combat: 0 -> 0.5 m, 0.5 -> 1.5 m, 1.5 -> 0.5 m, land.
            Assert.True(MovementChecks.FreeStep(Free(null, 0.5f), null, 0.5f, 0.5f), "takeoff 0 -> 0.5 m, free");
            Assert.True(MovementChecks.FreeStep(Free(0.5f, 1.5f), 0.5f, 1.5f, 1.52f), "climb 0.5 -> 1.5 m");
            Assert.True(MovementChecks.FreeStep(Free(1.5f, 0.5f), 1.5f, 0.5f, 0.5f), "descend 1.5 -> 0.5 m");
            Assert.True(MovementChecks.FreeStep(Free(0.5f, null), 0.5f, null, 0.01f), "landing from 0.5 m");
            Assert.True(!MovementChecks.FreeStep(Free(null, 3f), null, 0.5f, 3.0f), "the old default: a takeoff to 3 m is not the 0.5 m takeoff");
            Assert.True(!MovementChecks.FreeStep(Free(null, 0.5f), null, 0.5f, 3.0f), "reported at 0.5 m but measured at 3 m");
            Assert.True(!MovementChecks.FreeStep(Free(null, 0.5f), null, 0.5f, null), "height not measured");
            Assert.True(!MovementChecks.FreeStep(Free(0.5f, 1.5f), null, 1.5f, 1.5f), "it was already airborne: not a takeoff");
            Assert.True(!MovementChecks.FreeStep(Free(0.5f, 0.5f), 0.5f, null, 0.5f), "a landing that left it airborne");
            CommandOutcome charged = Free(null, 0.5f);
            charged.SpentSeconds = 0.16f;
            Assert.True(!MovementChecks.FreeStep(charged, null, 0.5f, 0.5f), "something was charged out of combat");
            CommandOutcome inCombat = Free(null, 0.5f);
            inCombat.Mode = "TurnBased";
            Assert.True(!MovementChecks.FreeStep(inCombat, null, 0.5f, 0.5f), "decided in combat: not the free case");
            CommandOutcome refused = Free(null, null);
            refused.Accepted = false;
            refused.Refusal = "no flight source: this character needs active wings or a Fly spell to fly";
            Assert.True(!MovementChecks.FreeStep(refused, null, 0.5f, 0.0f), "a refusal");
            Assert.True(!MovementChecks.FreeStep(null, null, 0.5f, 0.5f), "no outcome");
        }

        public static void ADescentAtTheMinimumMustBeRefusedThereAndStayThere()
        {
            var atMinimum = new CommandOutcome { Action = "altitude", Accepted = false, Refusal = "already at the minimum altitude; land instead", AltitudeBefore = 0.5f, AltitudeAfter = 0.5f, Mode = "OutOfCombat" };
            Assert.True(MovementChecks.RefusedAtMinimum(atMinimum, 0.5f, 0.5f), "refused at 0.5 m, still there");
            Assert.True(!MovementChecks.RefusedAtMinimum(atMinimum, 0.5f, 0.0f), "measured on the ground");
            Assert.True(!MovementChecks.RefusedAtMinimum(atMinimum, 0.5f, null), "height not measured");
            var higher = new CommandOutcome { Action = "altitude", Accepted = false, Refusal = atMinimum.Refusal, AltitudeBefore = 1.5f, AltitudeAfter = 1.5f, Mode = "OutOfCombat" };
            Assert.True(!MovementChecks.RefusedAtMinimum(higher, 0.5f, 1.5f), "refused above the minimum");
            var accepted = new CommandOutcome { Action = "altitude", Accepted = true, AltitudeBefore = 1.5f, AltitudeAfter = 0.5f, Mode = "OutOfCombat" };
            Assert.True(!MovementChecks.RefusedAtMinimum(accepted, 0.5f, 0.5f), "an accepted descent to the minimum is not the refusal");
            var otherReason = new CommandOutcome { Action = "altitude", Accepted = false, Refusal = "the unit is not flying", AltitudeBefore = 0.5f, AltitudeAfter = 0.5f, Mode = "OutOfCombat" };
            Assert.True(!MovementChecks.RefusedAtMinimum(otherReason, 0.5f, 0.5f), "another refusal");
            var landed = new CommandOutcome { Action = "altitude", Accepted = false, Refusal = atMinimum.Refusal, AltitudeBefore = 0.5f, AltitudeAfter = null, Mode = "OutOfCombat" };
            Assert.True(!MovementChecks.RefusedAtMinimum(landed, 0.5f, 0.0f), "it landed instead of staying");
        }

        public static void ARefusedClickLeavesTheSameUnchangedStateAsARefusedCommand()
        {
            // The Wings icon's refused takeoff has no structured outcome: its state half is judged alone.
            Assert.True(MovementChecks.UnchangedOnTheGround(0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.0f, null, 0, 0), "nothing changed on the ground");
            Assert.True(!MovementChecks.UnchangedOnTheGround(0.5f, 0.6f, 0.2f, 0.2f, 5.8f, 5.8f, 0f, 0.0f, null, 0, 0), "enough movement was left");
            Assert.True(!MovementChecks.UnchangedOnTheGround(0.5f, -0.1f, 0.082f, 0.082f, 5.918f, 5.918f, 0f, 0.0f, null, 0, 0), "a negative reading of the movement left");
            Assert.True(!MovementChecks.UnchangedOnTheGround(0.5f, 0.25f, 0.082f, 0f, 5.918f, 6f, 0f, 0.0f, null, 0, 0), "the click was charged");
            Assert.True(!MovementChecks.UnchangedOnTheGround(0.5f, 0.25f, 0.082f, 0.082f, 5.918f, 5.918f, 0.5f, 0.5f, 0.5f, 1, 1), "the click took off");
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
