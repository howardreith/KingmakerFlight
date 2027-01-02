using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 27 (I3, Codex R1-F8): the shadow decisions replay the decision snapshots of s27-2 (FA run 20261230T142756Z; the CotW
    /// run's start positions differ by up to about 23 mm) directly: each enemy turn's start, the creature (corpulence 0.9, ClawLarge1d6 of 0.6096 m range,
    /// 3.048 m/s, so 9.144 m for one move), the flyer A and the ally B (corpulence 0.5). They compare the chosen target and the predicted
    /// travel with what the game's own AI did. A separate, explicitly hypothetical flyer shows the priced height change.
    /// </summary>
    public static class AerialShadowTests
    {
        private static ShadowSituation Snapshot(float[] e, float[] a, bool aAirborne, float[] b, string previous)
        {
            var s = new ShadowSituation
            {
                Actor = new ShadowBody { Id = "SoulEater", X = e[0], Y = e[1], Z = e[2], Corpulence = .9f },
                MoveMetres = 3.048f * 3f, WeaponRange = .6096f, PreviousTarget = previous,
            };
            s.Others.Add(new ShadowBody { Id = "A", X = a[0], Y = a[1], Z = a[2], Corpulence = .5f, Hostile = true, Airborne = aAirborne });
            s.Others.Add(new ShadowBody { Id = "B", X = b[0], Y = b[1], Z = b[2], Corpulence = .5f, Hostile = true });
            return s;
        }

        private static readonly float[] B = { -12.176f, .834f, 1.614f };

        public static void TheGroundTurnApproachesAndAttacksAAsObserved()
        {
            // s27-2 ground: E (-10.676, 0.525, 10.614), A (-10.676, 0.853, 1.614) on the ground. Native: attacked A after moving 7.058 m.
            ShadowPlan chosen = AerialShadow.Choose(Snapshot(new[] { -10.676f, .525f, 10.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null));
            Assert.True(chosen.Action == ShadowAction.Attack && chosen.Target == "A", "attacks A (" + chosen + ")");
            Assert.True(Math.Abs(chosen.Travel - 7.058f) < .15f, "predicted travel " + chosen.Travel.ToString("0.000") + " m against the observed 7.058 m");
        }

        public static void TheHighTurnRefusesAByReachAndTakesBAsObserved()
        {
            // s27-2 high: E (-10.747, 0.844, 3.556), A at 5.000 m (feet 5.853), B on the ground. Native: switched to B, moved 0.485 m.
            ShadowSituation s = Snapshot(new[] { -10.747f, .844f, 3.556f }, new[] { -10.676f, 5.853f, 1.614f }, true, B, "A");
            ShadowPlan onA = AerialShadow.Plans(s).Single(p => p.Target == "A");
            Assert.True(!onA.Legal && onA.Reason.Contains("reach rule"), "A refused by Flight's reach rule: 5 m counts as 2.5 m against a 2.01 m approach (" + onA + ")");
            ShadowPlan chosen = AerialShadow.Choose(s);
            Assert.True(chosen.Action == ShadowAction.Attack && chosen.Target == "B", "takes B (" + chosen + ")");
            Assert.True(Math.Abs(chosen.Travel - .485f) < .15f, "predicted travel " + chosen.Travel.ToString("0.000") + " m against the observed 0.485 m");
        }

        public static void TheDisabledTurnKeepsBByPersistenceAsObserved()
        {
            // s27-2 absent (Flight disabled, A landed): E (-11.161, 0.838, 3.304); both A and B already in reach. Native: kept on B, 0 m.
            ShadowSituation s = Snapshot(new[] { -11.161f, .838f, 3.304f }, new[] { -10.676f, .853f, 1.614f }, false, B, "B");
            ShadowPlan chosen = AerialShadow.Choose(s);
            Assert.True(chosen.Target == "B" && chosen.Travel == 0f, "both in reach: keeps last turn's B (" + chosen + ")");
            s.PreviousTarget = null;
            Assert.True(AerialShadow.Choose(s).Target == "A", "without persistence the tie would go to A: the factor is what reproduces the game here");
        }

        public static void AnUnreachableFlyerAloneEndsTheTurn()
        {
            ShadowSituation s = Snapshot(new[] { -10.747f, .844f, 3.556f }, new[] { -10.676f, 5.853f, 1.614f }, true, B, "A");
            s.Others.RemoveAll(o => o.Id == "B");
            Assert.True(AerialShadow.Choose(s).Action == ShadowAction.EndTurn, "only the flyer at 5 m: the finite fallback");
        }

        public static void AHypotheticalFlyerPaysFlightsPriceForTheHeight()
        {
            // Hypothetical (no observed creature is held by Flight): the high snapshot with a flying actor already airborne at 0.5 m,
            // at the Wings' rates: it climbs only until the reach rule allows the attack (2 x the 2.01 m approach below A's feet).
            ShadowSituation s = Snapshot(new[] { -10.747f, 1.344f, 3.556f }, new[] { -10.676f, 5.853f, 1.614f }, true, B, "A");
            s.HypotheticalFlyer = true;
            s.Actor.Airborne = true;
            s.ActorGroundY = .844f;
            s.Others.RemoveAll(o => o.Id == "B");
            ShadowPlan chosen = AerialShadow.Choose(s);
            float approach = .6096f + .9f + .5f;
            float expected = FlightRates.Wings.Ordinary(chosen.Travel, 1.344f, 5.853f - 2f * (approach - AerialShadow.ReachMargin));
            Assert.True(chosen.Action == ShadowAction.ChangeHeightAndAttack && Math.Abs(chosen.ToHeight - (5.853f - 2f * (approach - AerialShadow.ReachMargin))) < 1e-4
                && Math.Abs(chosen.PriceMetres - expected) < 1e-4, "climbs only what the reach rule needs, priced by Flight's rates (" + chosen + ")");
            // The same actor on its ground (0.844): the takeoff to the minimum hover charged its height (TryTakeOff), the rest of the
            // climb at the Wings' rate, then the route.
            s.Actor.Airborne = false;
            s.Actor.Y = .844f;
            ShadowPlan grounded = AerialShadow.Choose(s);
            float takeoff = .5f + FlightRates.Wings.Ordinary(grounded.Travel, .844f + .5f, 5.853f - 2f * (approach - AerialShadow.ReachMargin));
            Assert.True(grounded.Action == ShadowAction.ChangeHeightAndAttack && Math.Abs(grounded.PriceMetres - takeoff) < 1e-4, "takes off and attacks at the Wings' takeoff price (" + grounded + ")");
            // A target barely above: the height is raised to the minimum hover, never a sub-minimum takeoff.
            ShadowSituation low = Snapshot(new[] { -10.747f, .844f, 3.556f }, new[] { -10.676f, 3.0f, 1.614f }, true, B, "A");
            low.HypotheticalFlyer = true;
            low.Others.RemoveAll(o => o.Id == "B");
            low.Others[0] = new ShadowBody { Id = "A", X = -10.676f, Y = 3.9f, Z = 1.614f, Corpulence = .5f, Hostile = true, Airborne = true };
            low.WeaponRange = .1f;
            ShadowPlan raised = AerialShadow.Plans(low).Single(p => p.Target == "A");
            Assert.True(raised.ToHeight >= .844f + .5f - 1e-4f, "never below the minimum hover (" + raised + ", to " + raised.ToHeight + ")");
            // A target beyond the maximum altitude: refused.
            low.Others[0] = new ShadowBody { Id = "A", X = -10.676f, Y = 30f, Z = 1.614f, Corpulence = .5f, Hostile = true, Airborne = true };
            Assert.True(AerialShadow.Plans(low).Single(p => p.Target == "A").Reason.Contains("maximum altitude"), "above the maximum altitude: refused");
            // The shadow's altitude bounds are Flight's own.
            var defaults = new ShadowSituation();
            Assert.True(defaults.MinimumAltitude == FlightDefaults.Limits.Minimum && defaults.MaximumAltitude == FlightDefaults.Limits.Maximum, "the bounds are FlightDefaults.Limits");
            s.WingsTakeoff = false;
            Assert.True(AerialShadow.Plans(s).Single(p => p.Target == "A").Reason.Contains("Fly spell's takeoff"), "the Fly spell's takeoff price is not modeled: refused explicitly");
            s.WingsTakeoff = true;
            s.PilotOn = true;
            s.Actor.Airborne = true;
            Assert.True(AerialShadow.Plans(s).Single(p => p.Target == "A").Reason.Contains("pilot"), "the pilot's maneuver cost is not modeled: refused explicitly");
        }

        public static void TheAltitudeIsPlannedOverTheTargetsGround()
        {
            // s28-3 (20261230T170340Z): the lab flyer at 6 m over its spawn ground (0.525), the flyer A on the party's ground (0.853).
            // The altitude to order is over A's ground, so the feet at the attack sit 2 x (2.0096 - 0.1) above A's feet. From s28-3's
            // 9 m the walk (6.99 m) and the descent (2.18 m) exceed one move (9.144 m): the turn ends. From 6 m (s28-4's spawn) it fits.
            ShadowSituation far = Snapshot(new[] { -10.676f, 6.525f, 10.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            far.HypotheticalFlyer = true;
            far.Actor.Airborne = true;
            far.ActorGroundY = .525f;
            far.Others.RemoveAll(o => o.Id == "B");
            ShadowPlan tooFar = AerialShadow.Plans(far).Single(p => p.Target == "A");
            Assert.True(!tooFar.Legal && tooFar.Reason.Contains("exceeds") && AerialShadow.Choose(far).Action == ShadowAction.EndTurn, "from 9 m: unaffordable, the turn ends (" + tooFar + ")");
            ShadowSituation s = Snapshot(new[] { -10.676f, 6.525f, 7.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            s.HypotheticalFlyer = true;
            s.Actor.Airborne = true;
            s.ActorGroundY = .525f;
            s.Others.RemoveAll(o => o.Id == "B");
            ShadowPlan plan = AerialShadow.Choose(s);
            float allowed = 2f * (.6096f + .9f + .5f - AerialShadow.ReachMargin);
            Assert.True(plan.Action == ShadowAction.ChangeHeightAndAttack && Math.Abs(plan.ToAltitude - allowed) < 1e-4 && Math.Abs(plan.ToHeight - (.853f + allowed)) < 1e-4,
                "the altitude over A's ground (" + plan + ", altitude " + plan.ToAltitude + ")");
            Assert.True(Math.Abs(plan.PriceMetres - FlightRates.Wings.Ordinary(plan.Travel, 6f, allowed)) < 1e-4, "priced by the change of altitude Flight charges");
            Assert.True(AttackReach.Refusal(plan.ToHeight - .853f, .6096f + .9f + .5f, true) == null, "inside Flight's reach at the attack");
        }

        public static void TheUnchangedHeightAttackKeepsReachAtTheTarget()
        {
            // s28-3 (Codex S28 R2, R1-F4): 4.146645 m over the 0.525197 m spawn floor, A on its 0.853 m floor. The departure gap (3.819 m)
            // counts 1.91 m, inside 2.0096 m; over A's floor the same altitude counts 2.07 m: an unchanged-height attack is not offered.
            float approach = .6096f + .9f + .5f;
            ShadowSituation s = Snapshot(new[] { -10.676f, .525197f + 4.146645f, 7.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            s.HypotheticalFlyer = true;
            s.Actor.Airborne = true;
            s.ActorGroundY = .525197f;
            s.Others.RemoveAll(o => o.Id == "B");
            Assert.True(AttackReach.Refusal(s.Actor.Y - .853f, approach, true) == null && AttackReach.Refusal(4.146645f, approach, true) != null, "the measured relief (departure inside, target outside)");
            ShadowPlan plan = AerialShadow.Choose(s);
            Assert.True(plan.Action == ShadowAction.ChangeHeightAndAttack && AttackReach.Refusal(.525197f + plan.ToAltitude - .853f, approach, true) == null
                && AttackReach.Refusal(plan.ToAltitude, approach, true) == null, "a height change inside the reach at both positions (" + plan + ")");
            Assert.True(!AerialShadow.Plans(s).Any(p => p.Action == ShadowAction.Attack && p.Legal), "no unchanged-height attack is offered");
            // The correction unaffordable: the turn ends, never the unchanged-height attack.
            s.MoveMetres = 4f;
            Assert.True(AerialShadow.Choose(s).Action == ShadowAction.EndTurn, "an unaffordable correction ends the turn (" + AerialShadow.Choose(s) + ")");
            // A reachable neighbour: 3 m over the spawn floor stays inside at both positions and attacks at its height.
            ShadowSituation near = Snapshot(new[] { -10.676f, .525197f + 3f, 7.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            near.HypotheticalFlyer = true;
            near.Actor.Airborne = true;
            near.ActorGroundY = .525197f;
            near.Others.RemoveAll(o => o.Id == "B");
            Assert.True(AerialShadow.Choose(near).Action == ShadowAction.Attack, "inside at both positions: the attack at its height (" + AerialShadow.Choose(near) + ")");
        }

        public static void TheAltitudeKeepsReachOverBothFloorsAndTakesWholeSteps()
        {
            // s28 round 2: the order is given over the actor's floor (0.525) and the attack lands over A's (0.853); a lower floor under the
            // actor would let it start out of reach if the altitude were planned over A's floor alone (Codex S28 R1-F4).
            ShadowSituation s = Snapshot(new[] { -10.676f, 6.525f, 7.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            s.HypotheticalFlyer = true;
            s.Actor.Airborne = true;
            s.ActorGroundY = .525f;
            s.Others.RemoveAll(o => o.Id == "B");
            float approach = .6096f + .9f + .5f;
            ShadowPlan plan = AerialShadow.Choose(s);
            Assert.True(plan.Action == ShadowAction.ChangeHeightAndAttack && AttackReach.Refusal(.525f + plan.ToAltitude - .853f, approach, true) == null
                && AttackReach.Refusal(.853f + plan.ToAltitude - .853f, approach, true) == null, "inside the reach over both floors (" + plan + ")");
            // A target on a floor 1 m below the actor's: the altitude is the lower of the two (the order's floor is the binding one).
            ShadowSituation raised = Snapshot(new[] { -10.676f, 7.525f, 7.614f }, new[] { -10.676f, .525f, 1.614f }, false, B, null);
            raised.HypotheticalFlyer = true;
            raised.Actor.Airborne = true;
            raised.ActorGroundY = 1.525f;
            raised.Others.RemoveAll(o => o.Id == "B");
            ShadowPlan lower = AerialShadow.Choose(raised);
            Assert.True(lower.Action == ShadowAction.ChangeHeightAndAttack && AttackReach.Refusal(1.525f + lower.ToAltitude - .525f, approach, true) == null, "inside the reach where the order is given (" + lower + ")");
            // Whole steps of 1 m from 6 m: 6 -> 3 m (three steps), inside the reach on both floors, priced as the 3 m descent.
            s.StepMetres = 1f;
            ShadowPlan stepped = AerialShadow.Choose(s);
            Assert.True(stepped.Action == ShadowAction.ChangeHeightAndAttack && Math.Abs(stepped.ToAltitude - 3f) < 1e-4
                && Math.Abs(stepped.PriceMetres - FlightRates.Wings.Ordinary(stepped.Travel, 6f, 3f)) < 1e-4, "whole steps (" + stepped + ", altitude " + stepped.ToAltitude + ")");
            // No standard action left: the turn ends.
            s.StandardAction = false;
            Assert.True(AerialShadow.Choose(s).Action == ShadowAction.EndTurn && AerialShadow.Plans(s).Count == 1, "no standard action: the turn ends");
        }

        public static void AreaAttacksAreRejectedUnverified()
        {
            ShadowSituation s = Snapshot(new[] { -10.676f, .525f, 10.614f }, new[] { -10.676f, .853f, 1.614f }, false, B, null);
            var area = AerialShadow.Plans(s, considerArea: true).Where(p => p.Action == ShadowAction.AreaAttack).ToList();
            Assert.True(area.Count == 2 && area.All(p => !p.Legal && p.Reason.Contains("not verified")), "every area plan rejected: geometry unverified");
        }
    }
}
