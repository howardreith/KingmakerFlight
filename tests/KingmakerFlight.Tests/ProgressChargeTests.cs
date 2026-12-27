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
                // The last tick at the end of the course is the order's end: the kept-back extra is due then.
                bool end = i == ticks && Math.Abs(toFraction - 1f) < 1e-6f;
                charge.Charged(charge.DueAt(fromFraction + step * i, fromFraction + step * i, end));
            }
        }

        public static void LosingFlyBeforeTheNextPollSettlesOnlyTheReplacedClimb()
        {
            foreach (string when in new[] { "before", "retire", "interrupt", "own", "player" })
            {
                var leg = new object();
                var replacement = new object();
                object running = when == "before" ? replacement : leg;
                var route = new Trajectory(new[] { new RoutePoint(0, 0, 0), new RoutePoint(8, 0, 0) }, .5f, 4.5f);
                route.Observe(1, 0, 0, true);
                route.Observe(1, 4, 0, true);
                route.RecordWrittenAltitude(2.5f);
                var cost = new ProgressCharge(16, 8, Speed);
                cost.ObserveWalk(4 / Speed, Speed);
                int retirements = 0, interrupts = 0, stops = 0;
                bool stopped = MagicalDescent.EndOrderAtRemoval(running, running == leg && when != "player", when == "player",
                    () =>
                    {
                        retirements++;
                        route.EndHeightControl();
                        float due = cost.DueOnInterruption(route, out float extra);
                        cost.Charged(extra);
                        cost.ChargedArrivalWalk(due - extra);
                        if (when == "retire") running = replacement;
                    }, () => running, cmd =>
                    {
                        Assert.True(cmd == leg && running == leg, "only the original move can be interrupted");
                        interrupts++;
                        running = when == "interrupt" ? replacement : null;
                    }, () => stops++);
                Assert.True(retirements == 1 && interrupts == (when == "before" || when == "retire" ? 0 : 1), when);
                Assert.True(stopped == (when == "own" || when == "player") && stops == (stopped ? 1 : 0), when);
                Near(8f, cost.WalkedMetres + cost.ChargedMetres + cost.ArrivalWalkMetres, .001f, "earned half");
                Near(0, cost.DueOnInterruption(route, out _), .001f, "no extra debit");
                route.Observe(1, 8, 0, true);
                Near(.5f, route.WrittenChangeFraction, .001f, "replacement earns no height");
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
            Near(0f, charge.DueAt(1f, 1f), 0.0001f, "nothing more at the end");
            Near(0f, charge.ResidualAt(1f, 1f), 0.0001f, "no residual");
        }

        public static void AWalkThatRunsOverIsAbsorbedByTheExtra()
        {
            var charge = new ProgressCharge(4f, 3f, Speed); // 3 m walk with a 1 m climb
            Fly(charge, 0f, 1f, 1f + 0.05f / 3f);
            Near(4f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "5 cm of overrun taken off the extra");
            Near(0f, charge.ResidualAt(1f, 1f), 0.0001f, "within the extra: no residual");
        }

        public static void ASmallClimbCannotAbsorbALargerStoppingOverrun()
        {
            // Codex round 4, R4-F1: a 0.02 m climb on a 3 m walk, pilot off (base H + 2V = 3.04 m, extra 0.04 m), with a walking
            // overrun of 0.08 m. The extra absorbs what it can; the 0.04 m it cannot is the order's residual, recorded. So the
            // player documents cannot promise that every climbing order pays exactly its quote.
            var charge = new ProgressCharge(3.04f, 3f, Speed);
            Fly(charge, 0f, 1f, 1f + 0.08f / 3f);
            Near(0f, charge.ChargedMetres, 0.0001f, "the whole 0.04 m extra absorbed by the overrun: nothing charged on top");
            Near(0.04f, charge.ResidualAt(1f, 1f), 0.001f, "0.08 m over, 0.04 m absorbed: 0.04 m residual");
            Near(3.08f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "paid 3.08 m on a 3.04 m quote");
            // With a 1 m climb (2 m extra) the same overrun is absorbed: paid exactly the quote.
            var tall = new ProgressCharge(5f, 3f, Speed);
            Fly(tall, 0f, 1f, 1f + 0.08f / 3f);
            Near(0f, tall.ResidualAt(1f, 1f), 0.0001f, "a 2 m extra absorbs 0.08 m");
            Near(5f, tall.WalkedMetres + tall.ChargedMetres, 0.001f, "paid the quote");
        }

        public static void AStoppingOverrunAtTheSpellsSpeedIsAbsorbedByTheExtraKeptBack()
        {
            // Sprint 13 stage D (native 20261218T225618Z, the gamepad's combined order on the Fly spell): 4.7726 m ahead and
            // 1 m up at 60 ft (6.096 m/s), quoted 6.7726 m, spent 6.8609 m. The game's walk stops a frame late after the
            // progress reached the end; at the spell's speed that frame is about 19 cm, more than a fixed 10 cm kept back,
            // so 8.8 cm were never absorbed. The extra kept back covers the stopping frame at the order's own speed.
            const float route = 4.7726f, spell = 6.096f;
            foreach (float speed in new[] { spell, spell * 2f / 3f })
            {
                var charge = new ProgressCharge(route + 2f, route, speed);
                for (int i = 1; i <= 50; i++)
                {
                    charge.ObserveWalk(route / 50f / speed, speed);
                    charge.Charged(charge.DueAt(i / 50f, i / 50f));
                }

                charge.ObserveWalk(0.188f / speed, speed);
                charge.Charged(charge.DueAt(1f, 1f, true));
                Near(route + 2f, charge.WalkedMetres + charge.ChargedMetres, 0.0001f, "the displayed total at " + speed + " m/s");
                Near(0f, charge.ResidualAt(1f, 1f), 0.0001f, "no residual at " + speed + " m/s");
            }
        }

        public static void ALateWalkTickOnAMultiPieceClimbUsesTheRemainingHoldback()
        {
            // The 40 ft spare case in 20261214T233727Z spent 9.6027 m on a 9.5927 m quote.
            // A walk surplus already visible near the end and another at the last tick share the 1 m climb extra.
            const float route = 7.0687f, bend = 1.524f, speed = 4.064f;
            var charge = new ProgressCharge(route + 1f, route, speed);
            float firstWalk = route * 0.975f + 0.04f;
            charge.ObserveWalk(firstWalk / speed, speed);
            charge.Charged(charge.DueAt(0.975f, 0.975f));
            // At 4.064 m/s the extra kept back is 0.05 s of travel, 20.32 cm (at least 10 cm), from the 96 cm still available.
            Near(0.96f - 4.064f * ProgressCharge.HoldbackSeconds, charge.ChargedMetres, 0.0001f, "retain the stopping frame from the 96 cm still available");
            charge.ObserveWalk((7.1786f - firstWalk) / speed, speed);
            charge.Charged(charge.DueAt(1f, 1f, true));
            Near(route + 1f + bend, charge.WalkedMetres + charge.ChargedMetres + bend, 0.0001f, "spare movement stays with the actor");
            Near(0f, charge.ResidualAt(1f, 1f), 0.0001f, "both observed walk debits absorbed once");
        }

        public static void CompletingTheExactCoursePaysForConfirmedTravelMissingFromTheWalkDebit()
        {
            var charge = new ProgressCharge(12f, 8f, Speed);
            charge.ObserveWalk(7.9875f / Speed, Speed);
            float extra = charge.DueAt(1f, 1f, true);
            Near(0f, charge.WalkDueOnArrival(7.9875f, 1f, extra), 0.0001f, "no debit for distance still to the point");
            float walk = charge.WalkDueOnArrival(8f, 1f, extra);
            charge.Charged(extra);
            charge.ChargedArrivalWalk(walk);
            Near(12f, charge.WalkedMetres + charge.ChargedMetres + charge.ArrivalWalkMetres, 0.0001f, "the full climb once");
            Near(0f, charge.WalkDueOnArrival(8f, 1f, 0f), 0.0001f, "no second debit");

            var descent = new ProgressCharge(4f, 4f, Speed);
            descent.ObserveWalk(3.97f / Speed, Speed);
            Near(0.03f, descent.WalkDueOnArrival(4f, 1f, 0f), 0.0001f, "a shallow descent still owes its completed walk");
            descent.NoteSpeed(Speed * 2f);
            Near(0f, descent.WalkDueOnArrival(4f, 1f, 0f), 0.0001f, "no reconciliation across speeds");
        }

        public static void AShallowPilotDescentHasNoExtraToAbsorbAnOverrun()
        {
            var charge = new ProgressCharge(4f, 4f, Speed); // 4 m forward, 2 m down, pilot on: max(4, 2) = 4
            Near(0f, charge.ExtraMetres, 0.0001f, "no extra beyond the walk");
            Fly(charge, 0f, 1f, 1f + 0.05f / 4f);
            Near(0f, charge.ChargedMetres, 0.0001f, "Flight charges nothing");
            Near(0.05f, charge.ResidualAt(1f, 1f), 0.001f, "the 5 cm overrun stays as the order's residual");
        }

        public static void NeverMoreThanTheExtraNorAheadOfTheProgress()
        {
            var charge = new ProgressCharge(6f, 4f, Speed);
            Near(0f, charge.DueAt(0f, 0f), 0.0001f, "nothing before any progress");
            charge.ObserveWalk(1f / Speed, Speed);
            Near(0.5f, charge.DueAt(0.25f, 0.25f), 0.0001f, "a quarter: 1.5 m earned, 1 m walked");
            charge.Charged(charge.DueAt(0.25f, 0.25f));
            Near(0f, charge.DueAt(0.25f, 0.25f), 0.0001f, "nothing twice");
            Near(1.4f, charge.DueAt(5f, 5f), 0.0001f, "clamped progress, 10 cm of the extra kept back until the end");
            Near(1.5f, charge.DueAt(5f, 5f, true), 0.0001f, "at the end, never past the extra: 2 m in all");
        }

        public static void TheResidualCountsOnlyWhatTheTurnWasCharged()
        {
            // At an exact budget the engine stops the turn's movement at zero while its movement time counts 2.4 cm more.
            var charge = new ProgressCharge(4f, 3f, Speed);
            charge.ObserveWalk(3.0435f / Speed, Speed);
            charge.Charged(0.9804f);
            Near(0.0239f, charge.ResidualAt(1f, 1f), 0.0005f, "by movement time alone");
            Near(0f, charge.ResidualAt(1f, 1f, 3.0196f), 0.0005f, "by what the turn was charged: none");
            // Stopped a frame after its last charge: the walk's share of the route counts as progress.
            var stopped = new ProgressCharge(8f, 4f, Speed);
            stopped.ObserveWalk(2.0528f / Speed, Speed);
            stopped.Charged(1.9538f);
            Near(0f, stopped.ResidualAt(0.4884f, 0.4884f, 2.0528f), 0.0005f, "no residual for the last frame's walk");
        }

        public static void ASpeedChangeChargesTheExtraInProportionOnly()
        {
            var charge = new ProgressCharge(6f, 4f, Speed);
            charge.ObserveWalk(1f / (Speed * 2f), Speed * 2f); // hasted: the walk no longer reconciles
            Assert.True(charge.SpeedChanged, "the speed changed");
            Near(1f, charge.DueAt(0.5f, 0.5f), 0.0001f, "half the 2 m extra at halfway, whatever was walked");
        }

        // Owner amendment of 2026-12-14, F1: an 8 m course from 0.5 to 4.5 m, quoted 12 m with the pilot off (base H + V).
        private static readonly RoutePoint[] EightMetres = { new RoutePoint(0f, 0f, 0f), new RoutePoint(8f, 0f, 0f) };

        // Flies the trajectory in 10 cm ticks at 1 m/s (as in the owner's reproduction), from tick fromTick to toTick: the walk
        // observed, and the extra charged for the route flown and the height made unless the height is held.
        private static void FlyTicks(Trajectory t, ProgressCharge charge, int fromTick, int toTick, bool held)
        {
            for (int n = fromTick; n <= toTick; n++)
            {
                t.Observe(1, n * 0.1f, 0f, true);
                charge.ObserveWalk(0.1f, 1f);
                if (!held) charge.Charged(charge.DueAt(t.Fraction, t.ChangeFraction));
            }
        }

        public static void OrdinaryStopBetweenPollsCountsVerifiedTravelWithoutWritingMoreHeight()
        {
            // 031806Z. Same distances along a straightened section of the
            // corner. The last native walk advanced before Stop, with no
            // matching altitude write. Its turn debit included 4.6 mm of
            // extra walk. Preserve the older height and reconcile once.
            var route = new Trajectory(new[] { new RoutePoint(0, 0, 0), new RoutePoint(5.0044f, 0, 0) }, 0.5f, 2.5f);
            var charge = new ProgressCharge(7.0044f, 5.0044f, 1f);
            route.Observe(1, 0, 0, true);
            route.Observe(1, 2.49348f, 0, true);
            route.RecordWrittenAltitude(1.49651f);
            charge.Charged(0.9535f);
            charge.ObserveWalk(2.6584f, 1f);
            Near(0f, charge.DueAtEnd(route), 0.0001f, "the stale sample hides part of the earned cost");
            Assert.True(route.ObserveInterruptedStep(1, 2.49348f, 0f, 2.6538f, 0f, false, 0.17f, 0.31f), "the engine step started at the movement anchor");
            Near(0.99651f, route.WrittenChangeFraction * 2f, 0.0001f, "no climb after Stop");
            charge.Charged(charge.DueAtEnd(route));
            Near(3.65031f, charge.WalkedMetres + charge.ChargedMetres, 0.0001f, "walk plus delivered ascent");
            Near(0f, charge.DueAtEnd(route), 0.0001f, "one charge");
        }

        private static void InterruptedPrice(float length, float from, float target, float prior, float corner,
            float written, float walk, float previous, float expected, bool pilot)
        {
            var path = new[] { new RoutePoint(0, 0, 0), new RoutePoint(corner, 0, 0), new RoutePoint(corner, 0, length - corner) };
            float price = pilot ? ManeuverCost.Of(length, from, target, Array.Empty<RouteBend>()).TotalMetres
                : length + Math.Abs(target - from);
            // In each case the interrupted tick moved horizontally but never
            // wrote another height. Supersession also relinquishes the writer.
            foreach (bool superseded in new[] { false, true })
            {
                var route = new Trajectory(path, from, target);
                route.Observe(1, 0, 0, true);
                route.Observe(1, prior, 0, true);
                route.RecordWrittenAltitude(written);
                if (superseded) route.EndHeightControl();
                var charge = new ProgressCharge(price, length, Speed);
                charge.ObserveWalk(walk / Speed, Speed);
                charge.Charged(previous);
                Assert.True(!route.ObserveInterruptedStep(1, prior, 0, corner, 0, false, 0.1319f, 0.25f), "no moving shortcut");
                Assert.True(route.ObserveInterruptedStep(1, prior, 0, corner, 0, true, 0.1319f, 0.25f), "verified waypoint");
                Near(corner, route.ConfirmedMetres, 0.00001f, "verified step");
                Near(written, from + (target - from) * route.WrittenChangeFraction, 0.00001f, "no height credit");
                // Wings ownership is deliberately absent from this decision.
                float due = charge.DueOnInterruption(route, out float extra);
                charge.Charged(extra);
                charge.ChargedArrivalWalk(due - extra);
                Near(expected, charge.WalkedMetres + charge.ChargedMetres + charge.ArrivalWalkMetres, 0.00001f, "earned base only");
                Near(0, charge.DueOnInterruption(route, out _), 0.00001f, "no second debit");
            }
        }

        public static void InterruptedShallowPilotDescentPaysItsVerifiedWalk() =>
            InterruptedPrice(5.0044f, 2.5f, 0.5f, 2.4900f, 2.6538f, 1.5049f, 2.5693f, 0, 2.6538f, true);

        public static void InterruptedLateClimbPaysTheUncoveredStepAfterTheLastExtra() =>
            InterruptedPrice(10, 0.5f, 1.5f, 9.5362f, 9.7f, 1.45362f, 9.6155f, 0.9f, 10.65362f, false);

        public static void InterruptedWalkAlreadyCoveredOrAtAnotherSpeedIsNeverCollectedAgain()
        {
            var route = new Trajectory(EightMetres, 2.5f, 0.5f);
            route.Observe(1, 0, 0, true);
            route.Observe(1, 2, 0, true);
            var cost = new ProgressCharge(8, 8, Speed);
            cost.ObserveWalk(2.05f / Speed, Speed);
            Near(0, cost.DueOnInterruption(route, out _), 0.00001f, "overrun");
            var changed = new ProgressCharge(8, 8, Speed);
            changed.NoteSpeed(Speed * 2);
            Near(0, changed.DueOnInterruption(route, out _), 0.00001f, "different speed");
        }

        public static void StopExactlyAtAnInteriorWaypointUsesTheCompletedLegGuard()
        {
            // 041625Z, shortened to one approach and one departing leg.
            var path = new[] { new RoutePoint(0, 0, 0), new RoutePoint(2.6537962f, 0, 0), new RoutePoint(2.6537962f, 0, 2.350618f) };
            var t = new Trajectory(path, 0.5f, 2.5f);
            t.Observe(1, 0f, 0f, true);
            t.Observe(1, 2.5220516f, 0f, true);
            t.RecordWrittenAltitude(1.507931f);
            var cost = new ProgressCharge(7.004414f, 5.004414f, 1f);
            cost.ObserveWalk(2.6489f, 1f);
            cost.Charged(0.9935f);
            bool Step(float from, float to, bool stopped, float lastBound = 0.24f) =>
                t.ObserveInterruptedStep(1, from, 0f, to, 0f, stopped, 0.122386f, lastBound);
            Assert.True(!Step(2.5220516f, 2.6537962f, false), "still moving uses one tick");
            Assert.True(!Step(2.5220516f, 2.651f, true), "merely near the corner is insufficient");
            Assert.True(!Step(2.51f, 2.6537962f, true), "a displaced anchor is refused");
            Assert.True(!Step(2.5220516f, 2.6537962f, true, 0.13f), "a step beyond the leg-end bound is refused");
            Assert.True(Step(2.5220516f, 2.6537962f, true), "an actual last step to the exact waypoint");
            Assert.True(!Step(2.5220516f, 2.6537962f, true), "never twice");
            cost.Charged(cost.DueAtEnd(t));
            Near(3.661727f, cost.WalkedMetres + cost.ChargedMetres, 0.0001f, "verified travel and only the written ascent");
        }

        // Exercise the same two stored observations and final debit used by the native order.
        private static void TerminateAt(int endTick, int lastWrite, float rise, float expected)
        {
            var route = new Trajectory(EightMetres, 0.5f, 0.5f + rise);
            var charge = new ProgressCharge(8f + rise, 8f, 1f);
            route.Observe(1, 0f, 0f, true);
            for (int tick = 1; tick <= endTick; tick++)
            {
                route.Observe(1, tick * 0.1f, 0f, true);
                charge.ObserveWalk(0.1f, 1f);
                if (tick <= lastWrite)
                {
                    charge.Charged(charge.DueAt(route.Fraction, route.ChangeFraction));
                    route.RecordWrittenAltitude(route.Altitude);
                }
            }

            Near(endTick * 0.1f, route.ConfirmedMetres, 0.0001f, "all verified travel through termination");
            Near(lastWrite / 80f, route.WrittenChangeFraction, 0.0001f, "height fraction stays at the last write");
            charge.Charged(charge.DueAtEnd(route));
            Near(expected, charge.WalkedMetres + charge.ChargedMetres, 0.0001f, "settled cost");
            Near(0f, charge.DueAtEnd(route), 0.0001f, "nothing owed twice");
        }

        public static void StopWithWingsStillHeldChargesVerifiedTravelAndTheLastHeightWrite() =>
            TerminateAt(78, 76, 1f, 8.75f);

        public static void ArrivalWithWingsStillHeldChargesVerifiedTravelAndTheLastHeightWrite() =>
            TerminateAt(80, 79, 4f, 11.95f);

        public static void UninterruptedClimbSettlesTheFullTwelveMetres() =>
            TerminateAt(80, 80, 4f, 12f);

        private static void HeightHandoff(int keyTick, float budget, bool accepted, float expected, float balance)
        {
            var route = new Trajectory(EightMetres, 0.5f, 1.5f);
            var charge = new ProgressCharge(9f, 8f, 1f);
            route.Observe(1, 0f, 0f, false);
            float keyCost = 0f;
            for (int tick = 1; tick <= 80; tick++)
            {
                route.Observe(1, tick / 10f, 0f, true);
                charge.ObserveWalk(0.1f, 1f);
                if (route.ControlsHeight)
                {
                    charge.Charged(charge.DueAt(route.Fraction, route.ChangeFraction));
                    route.RecordWrittenAltitude(route.Altitude);
                }
                if (tick == keyTick)
                {
                    Assert.True((budget - charge.WalkedMetres - charge.ChargedMetres >= 1f) == accepted, "key budget");
                    if (keyTick == 78) Near(0.9f, charge.ChargedMetres, 0.0001f, "outstanding ascent at the key");
                    keyCost = accepted ? 1f : 0f;
                    route.EndHeightControl();
                }
            }

            Near(8f, route.ConfirmedMetres, 0.0001f, "original move completed level");
            Near(keyTick / 80f, route.WrittenChangeFraction, 0.0001f, "new instruction ended the original height");
            float due = charge.DueAtEnd(route);
            charge.Charged(due);
            float spent = charge.WalkedMetres + charge.ChargedMetres + keyCost;
            Near(expected, spent, 0.0001f, "native walk plus delivered ascent plus separate key cost");
            Near(balance, budget - spent, 0.0001f, "same-turn balance");
            Near(0f, charge.DueAtEnd(route), 0.0001f, "fully settled");
        }

        public static void LateRefusedHeightInstructionStillPaysTheEarnedAscent() => HeightHandoff(78, 9.05f, false, 8.975f, 0.075f);
        public static void LateAcceptedHeightInstructionHasItsOwnDebit() => HeightHandoff(78, 11f, true, 9.975f, 1.025f);
        public static void EarlyHeightInstructionContinuesLevel() => HeightHandoff(40, 11f, true, 9.5f, 1.5f);
        public static void WingsHeldAtTheLateHeightInstructionPoint() => TerminateAt(80, 78, 1f, 8.975f);

        public static void SettlementExcludesDisplacementAndHeightOnlyCompletion()
        {
            var route = new Trajectory(EightMetres, 0.5f, 1.5f);
            var charge = new ProgressCharge(9f, 8f, 1f);
            route.Observe(1, 0f, 0f, true);
            route.Observe(1, 6f, 0f, true);
            route.RecordWrittenAltitude(route.Altitude);
            charge.ObserveWalk(6f, 1f);
            route.Displaced(7.9f, 0f);
            route.CompleteRoute(route.ArrivalCompletion(1, 7.9f, 0f));
            Near(6.1f, route.ProgressMetres, 0.0001f, "bounded arrival completion for altitude");
            Near(6f, route.ConfirmedMetres, 0.0001f, "neither the displacement nor the unflown shortfall is travel");
            Near(0.75f, charge.DueAtEnd(route), 0.0001f, "only the last written height earns the extra");
        }

        public static void AReleasedHoldThenStopPaysForTheHeightActuallyGained()
        {
            // The owner's reproduction: 2 m to 1.5 m, held at 1.5 m to 6.5 m, released (pilot off: the rest at up to 2 m a
            // metre), stopped at 7 m and 2.5 m. 7 m of travel and 2 m of ascent: 9 m (it charged about 8 m before).
            var trajectory = new Trajectory(EightMetres, 0.5f, 4.5f);
            var charge = new ProgressCharge(12f, 8f, 1f);
            trajectory.Observe(1, 0f, 0f, true);
            FlyTicks(trajectory, charge, 1, 20, false);
            float heldAltitude = trajectory.Altitude;
            FlyTicks(trajectory, charge, 21, 65, true);
            trajectory.Rebase(heldAltitude);
            FlyTicks(trajectory, charge, 66, 70, false);
            charge.Charged(charge.DueAt(trajectory.Fraction, trajectory.ChangeFraction, true));
            Assert.Near(7f, trajectory.ProgressMetres, "horizontal travel");
            Assert.Near(2.5f, trajectory.Altitude, "height reached");
            Assert.Near(9f, charge.WalkedMetres + charge.ChargedMetres, "pilot off must charge 7 m of travel and 2 m of ascent");
            Near(0f, charge.ResidualAt(trajectory.Fraction, trajectory.ChangeFraction), 0.0001f, "no residual");
        }

        public static void TheSameCourseFlownWithoutAPressCostsItsQuote()
        {
            var trajectory = new Trajectory(EightMetres, 0.5f, 4.5f);
            var charge = new ProgressCharge(12f, 8f, 1f);
            trajectory.Observe(1, 0f, 0f, true);
            FlyTicks(trajectory, charge, 1, 80, false);
            charge.Charged(charge.DueAt(trajectory.Fraction, trajectory.ChangeFraction, true));
            Near(12f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "8 m and 4 m: the quoted 12 m");
            // Stopped at 7 m instead: 7 m and 3.5 m.
            var stopped = new ProgressCharge(12f, 8f, 1f);
            var t2 = new Trajectory(EightMetres, 0.5f, 4.5f);
            t2.Observe(1, 0f, 0f, true);
            FlyTicks(t2, stopped, 1, 70, false);
            stopped.Charged(stopped.DueAt(t2.Fraction, t2.ChangeFraction, true));
            Near(10.5f, stopped.WalkedMetres + stopped.ChargedMetres, 0.001f, "a stop at 7 m: 7 m and 3.5 m");
        }

        public static void APressHeldThroughTheArrivalPaysForTheHeightHeld()
        {
            // Held at 1.5 m from 2 m to the end: 8 m of travel and 1 m of ascent.
            var trajectory = new Trajectory(EightMetres, 0.5f, 4.5f);
            var charge = new ProgressCharge(12f, 8f, 1f);
            trajectory.Observe(1, 0f, 0f, true);
            FlyTicks(trajectory, charge, 1, 20, false);
            float heldAltitude = trajectory.Altitude;
            FlyTicks(trajectory, charge, 21, 80, true);
            charge.Charged(charge.DueAt(trajectory.Fraction, (heldAltitude - 0.5f) / 4f, true));
            Near(9f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "8 m and 1 m");
        }

        public static void AReleasedDescentPaysForTheDescentMade()
        {
            // 8 m from 4.5 down to 0.5, pilot off (12 m): held at 3.5 m from 2 m to 6.5 m, released, stopped at 7 m at 2.5 m:
            // 7 m of travel and 2 m of descent.
            var trajectory = new Trajectory(EightMetres, 4.5f, 0.5f);
            var charge = new ProgressCharge(12f, 8f, 1f);
            trajectory.Observe(1, 0f, 0f, true);
            FlyTicks(trajectory, charge, 1, 20, false);
            float heldAltitude = trajectory.Altitude;
            FlyTicks(trajectory, charge, 21, 65, true);
            trajectory.Rebase(heldAltitude);
            FlyTicks(trajectory, charge, 66, 70, false);
            charge.Charged(charge.DueAt(trajectory.Fraction, trajectory.ChangeFraction, true));
            Near(2.5f, trajectory.Altitude, 0.001f, "height reached");
            Near(9f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "7 m and 2 m");
        }

        public static void UnderThePilotTheChargeFollowsTheCourseFlown()
        {
            // Pilot on, the shallow climb (base max(8, 4) + 4 = 12): released under the approved 45 degrees (F2), it reaches
            // 2.0 m at 7 m: 7 m of travel and 1.5 m of ascent.
            var trajectory = new Trajectory(EightMetres, 0.5f, 4.5f);
            var charge = new ProgressCharge(12f, 8f, 1f);
            trajectory.Observe(1, 0f, 0f, true);
            FlyTicks(trajectory, charge, 1, 20, false);
            float heldAltitude = trajectory.Altitude;
            FlyTicks(trajectory, charge, 21, 65, true);
            trajectory.Rebase(heldAltitude, PilotRules.ResumedClimbLimit(true, ClimbKind.Ascent, true));
            FlyTicks(trajectory, charge, 66, 70, false);
            charge.Charged(charge.DueAt(trajectory.Fraction, trajectory.ChangeFraction, true));
            Near(2f, trajectory.Altitude, 0.001f, "45 degrees from 1.5 m over the last 0.5 m");
            Near(8.5f, charge.WalkedMetres + charge.ChargedMetres, 0.001f, "7 m and 1.5 m");
            // Pilot on, a descent of 4 m over 8 m costs max(8, 4) = 8: no extra; the same held and released descent costs the walk.
            var down = new Trajectory(EightMetres, 4.5f, 0.5f);
            var free = new ProgressCharge(8f, 8f, 1f);
            down.Observe(1, 0f, 0f, true);
            FlyTicks(down, free, 1, 20, false);
            float downHeld = down.Altitude;
            FlyTicks(down, free, 21, 65, true);
            down.Rebase(downHeld, PilotRules.ResumedClimbLimit(true, ClimbKind.Descent, false));
            FlyTicks(down, free, 66, 70, false);
            free.Charged(free.DueAt(down.Fraction, down.ChangeFraction, true));
            Near(7f, free.WalkedMetres + free.ChargedMetres, 0.001f, "pilot-on descent: the 7 m walked, no extra");
            // Pilot on, a steep climb of 2 m forward and 4 m up (base max(2, 4) + 4 = 8), stopped halfway on its course: 4 m.
            var steep = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(2f, 0f, 0f) }, 0.5f, 4.5f);
            var steepCharge = new ProgressCharge(8f, 2f, 1f);
            steep.Observe(1, 0f, 0f, true);
            FlyTicks(steep, steepCharge, 1, 10, false);
            steepCharge.Charged(steepCharge.DueAt(steep.Fraction, steep.ChangeFraction, true));
            Near(4f, steepCharge.WalkedMetres + steepCharge.ChargedMetres, 0.001f, "half the steep climb: half its 8 m");
        }

        public static void AnOverrunDuringAHoldIsStillAbsorbedAndAResidualKept()
        {
            // 3 m forward with a 1 m climb (base 4): held at the start, 5 cm of walk overrun, released at the end: the extra
            // for the height made absorbs it, and whatever it cannot absorb stays the order's residual.
            var charge = new ProgressCharge(4f, 3f, 1f);
            charge.ObserveWalk(3.05f, 1f);
            Near(0.95f, charge.DueAt(1f, 1f, true), 0.0001f, "the climb made: its 1 m extra less the 5 cm overrun");
            Near(0f, charge.DueAt(1f, 0f, true), 0.0001f, "no height made: nothing due");
            Near(0.05f, charge.ResidualAt(1f, 0f), 0.0001f, "and the overrun is the residual");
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
