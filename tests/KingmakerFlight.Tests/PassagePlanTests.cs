using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 owner item 9: a flyer between two tall rooms descends before the low passage, passes low and is never above a
    /// cap along the way; a passage where even the minimum hover does not fit asks for a landing before it; the descent stays
    /// one monotonic height change, priced as any descent of the same size.
    /// </summary>
    public static class PassagePlanTests
    {
        // A 10 m route sampled every 0.2 m: a tall room, a 1 m wide doorway at 6 m with the given cap, a tall room again.
        private static List<HeadroomSample> Doorway(float cap, float doorAt = 6f, float tall = 5f)
        {
            var samples = new List<HeadroomSample>();
            for (int i = 1; i <= 50; i++)
            {
                float along = i * 0.2f;
                samples.Add(new HeadroomSample(along, along >= doorAt - 0.5f && along <= doorAt + 0.5f ? cap : tall));
            }
            return samples;
        }

        private static List<RoutePoint> Straight(float metres) => new List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(metres, 0f, 0f) };

        public static void ALevelFlightAtThreeMetresDescendsBeforeAOneMetreDoorway()
        {
            PassagePlan plan = PassagePlanner.Plan(3f, 3f, 0.5f, Doorway(1f), 10f);
            Assert.True(plan.Lowered && !plan.NeedsLanding && plan.Refusal == null, "lowered, not landed");
            Assert.Near(1f, plan.Target, "flies at the doorway's height");
            Assert.True(plan.ReachBy <= 5.6f - PassagePlanner.DefaultLead + 0.001f, "low before the first sample of the doorway: " + plan.ReachBy);
            var travel = new Trajectory(Straight(10f), 3f, plan.Target, plan.ReachBy);
            foreach (HeadroomSample s in Doorway(1f))
                Assert.True(travel.AltitudeAt(s.Along) <= s.Cap + 1e-4f, "under every cap at " + s.Along + ": " + travel.AltitudeAt(s.Along));
            Assert.Near(3f, travel.AltitudeAt(0f), "starts at its height");
            Assert.True(travel.AltitudeAt(1f) < 3f && travel.AltitudeAt(1f) > 1f, "a smooth descent, not a drop");
        }

        public static void AFasterFlyerDescendsEarlierByTheTravelItsHeightTrails()
        {
            Assert.Near(PassagePlanner.DefaultLead, PassagePlanner.LeadFor(0f), "no speed: the sample lead alone");
            Assert.Near(PassagePlanner.DefaultLead + 6.096f * PassagePlanner.LagSeconds, PassagePlanner.LeadFor(6.096f), "the Fly spell at 60 ft");
            PassagePlan wings = PassagePlanner.Plan(2.5f, 2.5f, 0.5f, Doorway(1.18f), 10f, PassagePlanner.LeadFor(3.048f));
            PassagePlan spell = PassagePlanner.Plan(2.5f, 2.5f, 0.5f, Doorway(1.18f), 10f, PassagePlanner.LeadFor(6.096f));
            Assert.True(wings.Lowered && spell.Lowered, "both lowered");
            Assert.True(spell.ReachBy < wings.ReachBy, "the faster flyer is low sooner: " + spell.ReachBy + " < " + wings.ReachBy);
            // r2b, the spell: its height 0.2 m of travel behind the plan, at a band edge up to a sample step (0.2 m) before
            // the sample that found it, still under the cap there (with the sample lead alone it is not).
            var late = new Trajectory(Straight(10f), 2.5f, spell.Target, spell.ReachBy);
            foreach (HeadroomSample s in Doorway(1.18f))
                Assert.True(late.AltitudeAt(Math.Max(0f, s.Along - 0.4f)) <= s.Cap + 1e-4f, "under every cap 0.4 m late at " + s.Along);
            PassagePlan plain = PassagePlanner.Plan(2.5f, 2.5f, 0.5f, Doorway(1.18f), 10f);
            var plainLate = new Trajectory(Straight(10f), 2.5f, plain.Target, plain.ReachBy);
            Assert.True(plainLate.AltitudeAt(5.6f - 0.4f) > 1.18f + 1e-4f, "the sample lead alone leaves that trail above the cap");
        }

        public static void TheClearanceSpeedIsTheFlightsOutsideAnActingTurn()
        {
            // Codex round 6, R6-F1: the turn reads no speed outside an acting turn; the flight's own speed stands in.
            Assert.Near(3.048f, PassagePlanner.ClearanceSpeed(3.048f, 6.096f), "in an acting turn: the turn's speed");
            Assert.Near(6.096f, PassagePlanner.ClearanceSpeed(0f, 6.096f), "in exploration or real time: the flight speed");
            Assert.True(PassagePlanner.LeadFor(PassagePlanner.ClearanceSpeed(0f, 6.096f)) > PassagePlanner.DefaultLead, "the lead still covers the trail out of a turn");
            Assert.True(HeadroomSampling.QuoteTrail(PassagePlanner.ClearanceSpeed(0f, 3.048f)) > 0f, "the quote's trail is not lost out of a turn");
        }

        public static void ARouteThatFitsIsLeftAlone()
        {
            PassagePlan plan = PassagePlanner.Plan(1f, 1f, 0.5f, Doorway(1.18f), 10f);
            Assert.True(plan.Unchanged && !plan.Lowered, "a level 1 m flight under a 1.18 m doorway needs nothing");
            Assert.True(PassagePlanner.Plan(3f, 0.8f, 0.5f, new List<HeadroomSample> { new HeadroomSample(9.9f, 0.9f) }, 10f).Unchanged,
                "a descent already low enough at the doorway near its end is unchanged");
        }

        public static void ADoorwayTooLowToHoverAsksForALandingBeforeIt()
        {
            PassagePlan plan = PassagePlanner.Plan(0.5f, 0.5f, 0.5f, Doorway(0.3f), 10f);
            Assert.True(plan.NeedsLanding && plan.Refusal == null, "land, then walk");
            Assert.Near(5.6f - PassagePlanner.DefaultLead, plan.LandBy, "landed ahead of the doorway, never under it");
            Assert.True(PassagePlanner.Plan(0.5f, 0.5f, 0.5f, Doorway(0.3f, 0.6f), 10f).Refusal != null, "no room to land before a doorway at the flyer");
        }

        public static void AClimbUnderAPassageEndsAtThePassageHeightWithoutADip()
        {
            PassagePlan plan = PassagePlanner.Plan(0.5f, 3f, 0.5f, Doorway(1.1f), 10f);
            Assert.True(plan.Lowered, "lowered");
            Assert.Near(1.1f, plan.Target, "the requested 3 m is not reached through the passage");
            Assert.Near(10f, plan.ReachBy, "a climb spreads over the route");
            var travel = new Trajectory(Straight(10f), 0.5f, plan.Target, plan.ReachBy);
            foreach (HeadroomSample s in Doorway(1.1f)) Assert.True(travel.AltitudeAt(s.Along) <= s.Cap + 1e-4f, "never above the passage");
        }

        public static void AFlyerAlreadyTooHighAtTheStartIsRefusedNotWarped()
        {
            var samples = new List<HeadroomSample> { new HeadroomSample(0.2f, 1f), new HeadroomSample(5f, 1f) };
            PassagePlan plan = PassagePlanner.Plan(3f, 3f, 0.5f, samples, 5f);
            Assert.True(plan.Refusal != null && !plan.Lowered, "no instant drop at the start");
        }

        public static void APassageTooCloseForASmoothDescentIsRefusedNotDroppedInto()
        {
            // 3 m to 1 m with the doorway's first sample 0.6 m ahead: 2 m of height over 0.35 m is steeper than 4:1.
            var samples = new List<HeadroomSample> { new HeadroomSample(0.2f, 5f), new HeadroomSample(0.6f, 1f), new HeadroomSample(4f, 1f) };
            PassagePlan plan = PassagePlanner.Plan(3f, 3f, 0.5f, samples, 5f);
            Assert.True(!plan.Lowered && plan.Refusal != null && plan.Refusal.Contains("descend first"), "refused: " + plan.Refusal);
            var gentle = new List<HeadroomSample> { new HeadroomSample(0.2f, 5f), new HeadroomSample(1.0f, 2.5f), new HeadroomSample(4f, 2.5f) };
            PassagePlan ok = PassagePlanner.Plan(3f, 3f, 0.5f, gentle, 5f);
            Assert.True(ok.Lowered && (3f - ok.Target) / ok.ReachBy <= PassagePlanner.MaxDescentSlope + 1e-4f, "a 0.5 m descent over 0.75 m is planned");
        }

        public static void ARebasedEarlyDescentKeepsItsOwnSlope()
        {
            var early = new Trajectory(Straight(10f), 3f, 1f, 4f);
            early.Rebase(2.5f);
            Assert.True(early.AltitudeAt(1f) <= 2.5f + 1e-4f, "a release resumes from the held height");
            Assert.Near(1f, early.AltitudeAt(10f), "and still reaches the target");
        }

        public static void AnEarlyDescentEarnsAndPricesLikeTheSameDescentSpreadOut()
        {
            var early = new Trajectory(Straight(10f), 3f, 1f, 4f);
            var spread = new Trajectory(Straight(10f), 3f, 1f);
            Assert.Near(1f, early.AltitudeAt(4f), "complete by 4 m");
            Assert.Near(1f, early.AltitudeAt(9f), "held low after it");
            Assert.Near(2f, spread.AltitudeAt(5f), "the default spreads it over the route");
            Assert.Near(4f, early.ReachByMetres, "reach recorded");
            Assert.Near(10f, spread.ReachByMetres, "default reach is the route");
            Assert.Near(1f, early.ChangeFractionAt(1f), "the change made is measured by height, as charged");
            Assert.Near(0.5f, early.ChangeFractionAt(2f), "half the height, half the extra");
            Assert.True(!early.NeedsMovementTick, "a descent finished early needs no final correction");
        }

        public static void TheNoticeNamesTheAdjustmentOnce()
        {
            PassagePlan lowered = PassagePlanner.Plan(3f, 3f, 0.5f, Doorway(1f), 10f);
            Assert.Equal("Leinna flies at 1.00 m to pass the doorway.", PassagePlanner.Notice("Leinna", lowered, "doorway"), "lowered");
            PassagePlan landing = PassagePlanner.Plan(0.5f, 0.5f, 0.5f, Doorway(0.3f), 10f);
            Assert.Equal("Leinna lands to pass through the doorway.", PassagePlanner.Notice("Leinna", landing, "doorway"), "landing");
        }
    }
}
