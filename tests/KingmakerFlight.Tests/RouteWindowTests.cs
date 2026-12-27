using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class RouteWindowTests
    {
        public static void VerificationDeadlineCoversBothAnAnsweredClickAndAnAgentRetry()
        {
            var window = new RouteWindow(0);
            var owner = new object();
            window.Offer(owner, 0f);
            int request = window.Begin();
            Assert.True(window.Accepts(request, true, true), "callback matches the click");
            Assert.True(RouteWindow.Expired(1.52f, 1.5f, 1.51f), "late callback cleared waiting");
            Assert.True(RouteWindow.Expired(1.49f, 1.5f, 1.51f), "answer timestamp is independently checked");
            Assert.True(RouteWindow.Expired(1.52f, 1.5f, 1.49f), "late poll cannot act on an expired click");
            Assert.True(AimRoute.RepeatNotTaken(0) && RouteWindow.Expired(1.5f, 1.5f, 0f), "no retry at deadline");
            window.StartMoved(1.52f);
            Assert.True(!window.Reviewing(owner, 1.52f), "review released");
            window.Begin();
            Assert.True(!window.Accepts(request, true, true), "late callback cannot answer a new click");
            Assert.True(!RouteWindow.Expired(1.6f, 3.02f, 1.59f), "fresh click and in-time answer");
        }

        public static void ExplorationDwellUsesMeasuredStepsAndRejectsMovementOutsideTheWalk()
        {
            var trace = new WalkTrace(20, -12);
            var window = new RouteWindow(0);
            float x = 20;
            int requests = 0;
            for (int i = 1; i <= 15; i++)
            {
                trace.Begin(x, -12, true);
                x += .05f;
                trace.End(x, -12, .1f);
                float now = i / 60f;
                if (i % 3 == 0 && requests == 0) window.StartMoved(now, trace.At(x, -12));
                Assert.True(!window.PreviewDue(now, true, false), "mouse stays click-only");
                if (window.PreviewDue(now, true, true)) { requests++; window.Begin(); }
            }
            Assert.Equal(1, requests, "stick settled for 250 ms");
            Assert.Near(.75f, trace.Metres, "native movement only");
            Assert.True(!trace.At(x + .15f, -12), "foreign displacement before click");
            trace.Begin(x + .15f, -12, true);
            trace.End(x + .2f, -12, .1f);
            Assert.True(!trace.At(x + .2f, -12), "next tick cannot mask a teleport");
            trace = new WalkTrace(0, 0);
            trace.Begin(0, 0, false);
            trace.End(.05f, 0, .1f);
            Assert.True(!trace.At(.05f, 0), "another command");
            trace = new WalkTrace(0, 0);
            trace.Begin(0, 0, true);
            trace.End(1, 0, .1f);
            Assert.True(!trace.At(1, 0), "impossible step");
        }

        public static void AWalkNudgedAMillimetreBetweenTicksIsStillTheFlyersWalk()
        {
            // s17-h7 (20261225T102810Z): the pad's walk broke on 1 mm between ticks and the running order had no owner.
            var trace = new WalkTrace(8, 1);
            trace.Begin(8, 1, true);
            trace.End(8.05f, 1, .1f);
            trace.Begin(8.0512f, 1, true);
            Assert.True(trace.At(8.0512f, 1), "a nudge of 1.2 mm is followed");
            trace.End(8.1012f, 1, .1f);
            Assert.True(trace.At(8.1012f, 1), "the next step is measured from the nudge");
            Assert.Near(.1012f, trace.Metres, "the nudge is counted as walked");
            Assert.Near(.0012f, trace.Nudged, "and recorded");
            trace.Begin(8.1012f + WalkTrace.Nudge * 1.5f, 1, true);
            Assert.True(!trace.At(8.1012f + WalkTrace.Nudge * 1.5f, 1), "a displacement over the nudge still breaks the walk");
            trace = new WalkTrace(0, 0);
            trace.Begin(.005f, 0, false);
            trace.End(.009f, 0, .1f);
            Assert.True(!trace.At(.02f, 0), "nudges in ticks it does not own are not followed");
        }

        public static void AStepBetweenTicksOfItsOwnWalkIsWalkedAndATeleportIsNot()
        {
            // s17-h8 (20261225T120053Z): the pad's walk broke on 53 mm between ticks, one step at its speed.
            var trace = new WalkTrace(3, 2);
            trace.Begin(3, 2, true, .06f);
            trace.End(3.05f, 2, .1f);
            trace.Begin(3.103f, 2, true, .06f);
            Assert.True(trace.At(3.103f, 2), "a step of 53 mm between ticks within the game's step is followed");
            Assert.Near(.103f, trace.Metres, "and counted as walked");
            trace.End(3.15f, 2, .1f);
            Assert.True(trace.At(3.15f, 2), "the walk goes on from it");
            trace.Begin(3.15f + .08f, 2, true, .06f);
            Assert.True(!trace.At(3.23f, 2), "a displacement over the step breaks the walk");
            Assert.True(trace.Why(3.23f, 2).Contains("over 0.060 m"), "and says by how much it was allowed");
            trace = new WalkTrace(0, 0);
            trace.Begin(.03f, 0, false, .06f);
            Assert.True(!trace.At(.03f, 0), "a move between ticks it does not own is never a step");
            trace = new WalkTrace(0, 0);
            trace.Begin(.005f, 0, true, .003f);
            Assert.True(trace.At(.005f, 0), "the allowance is never under the nudge");
        }

        public static void RecedingRouteCanBeConfirmedOnSecondClickWithoutRaisingTheCeiling()
        {
            var walk = new object();
            var window = new RouteWindow(0);
            AimQuote Price(float metres) => AimPlan.Quote(1, 1, metres, null, CombatMode.TurnBased, true, 18);
            Assert.True(!window.Reviewing(walk, .2f), "passive quote");
            var first = AimApproval.Of(Price(4));
            var answer = Price(4.05f);
            Assert.True(first.RedirectRefusal(answer, 1, false, true, true) != null, "one delayed tick increased cost");
            window.Offer(walk, .22f);
            Assert.True(!window.Reviewing(new object(), .25f), "different walk");
            window.Recheck(walk, 1.7f);
            float price = window.Reviewing(walk, 1.74f) ? 4.05f : 4.1f;
            var second = AimApproval.Of(answer);
            Assert.Null(second.RedirectRefusal(Price(price), 1, false, true, true), "current price accepted");
            Assert.True(second.RedirectRefusal(Price(4.1f), 1, false, true, true) != null, "ceiling preserved");
            window.EndReview();
            Assert.True(!window.Reviewing(walk, 1.75f), "validation failed or cancelled");
            window.Offer(walk, 2);
            window.Recheck(walk, 3.6f);
            Assert.True(!window.Reviewing(walk, 3.7f), "expired quote cannot renew a hold");
            window.Offer(walk, 4);
            window.Motion(4.1f);
            Assert.True(!window.Reviewing(walk, 4.11f), "fresh aim");
        }

        public static void CursorDwellSurvivesAnAdvancingOrder()
        {
            var route = new RouteWindow(0f);
            // A 3 m/s flyer advances 15 cm between samples. The pointer does not move.
            for (int i = 1; i <= 4; i++) route.StartMoved(i * .05f, true);
            Assert.True(route.PreviewDue(.2f, true, true), "stationary mouse or stick must receive a price");
            route.Motion(.21f);
            Assert.True(!route.PreviewDue(.3f, true, true), "real pointer motion resets dwell");
        }

        public static void AnAdvancingClimbCanHandOffAtTheActualLevel()
        {
            var shown = AimPlan.Quote(1.37f, 1.37f, 4f, null, CombatMode.TurnBased, true, 14f);
            var now = AimPlan.Quote(1.42f, 1.42f, 4f, null, CombatMode.TurnBased, true, 13.9f);
            Assert.Null(AimApproval.Of(shown).RedirectRefusal(now, 1.42f, false, true, true), "same climb after one frame");
        }

        public static void AStraightRedirectCanBecomeCheaperDuringValidation()
        {
            var shown = AimPlan.Quote(1.37f, 1.37f, 4f, null, CombatMode.TurnBased, true, 14f);
            var now = AimPlan.Quote(1.37f, 1.37f, 3.85f, null, CombatMode.TurnBased, true, 13.85f);
            Assert.Null(AimApproval.Of(shown).RedirectRefusal(now, 1.37f, false, true, true), "same flight made progress");
        }

        public static void ARedirectApprovalIsAMaximumForTheSameIntentOnly()
        {
            AimQuote Quote(float start, float end, float length) =>
                AimPlan.Quote(start, end, length, null, CombatMode.TurnBased, true, 18f);
            var shown = Quote(1.37f, 3.5f, 4f);
            shown.Terms = "Wings#1|turn";
            var approval = AimApproval.Of(shown);
            var now = Quote(1.42f, 3.5f, 3.9f);
            now.Terms = shown.Terms;
            string Changed() => approval.RedirectRefusal(now, now.FromHeight, false, true, false);
            Assert.Null(Changed(), "diagonal progress");
            Assert.True(approval.RedirectRefusal(now, now.FromHeight, false, false, false) != null, "foreign displacement");
            Assert.True(approval.RedirectRefusal(now, now.FromHeight, true, true, false) != null, "new instruction");
            now.Terms = "Wings#2|turn";
            Assert.True(Changed() != null, "source or turn");
            now.Terms = shown.Terms;
            now.ToHeight -= .5f;
            Assert.True(Changed() != null, "edited height");
            now.ToHeight = shown.ToHeight;
            now.CostMetres = shown.CostMetres + .05f;
            Assert.True(Changed() != null, "higher price");
            now.CostMetres = shown.CostMetres;
            now.Pilot = ManeuverCost.Of(0f, 1.42f, 3.5f, (BendPlan)null);
            Assert.True(Changed() != null, "new steep climb check");
        }

        public static void OneStationaryPreviewSurvivesHeightOnlyEdits()
        {
            var route = new RouteWindow(0f);
            for (int i = 1; i <= 120; i++)
            {
                float now = i / 60f;
                route.Motion(now);
                Assert.True(!route.PreviewDue(now, true, true), "moving cursor");
            }
            Assert.True(!route.PreviewDue(2.149f, true, true), "before stillness");
            Assert.True(!route.PreviewDue(2.2f, true, false), "exploration");
            Assert.True(!route.PreviewDue(2.2f, false, true), "straight up");
            Assert.True(route.PreviewDue(2.2f, true, true), "show combat price");
            int preview = route.Begin();
            route.Motion(3.2f);
            Assert.True(route.Accepts(preview, true, true), "pure height edit retains path");
            Assert.True(!route.PreviewDue(11f, true, true), "no repeat even on busy agent");
            route.StartMoved(11f);
            Assert.True(!route.Accepts(preview, true, true), "stale origin");
            for (int i = 12; i < 20; i++) route.StartMoved(i);
            Assert.True(!route.PreviewDue(19.1f, true, true), "still moving");
            Assert.True(route.PreviewDue(19.16f, true, true), "fresh stable start");
        }

        public static void OnlyLatestClickCanAnswerOnceEvenInReverseOrder()
        {
            var route = new RouteWindow(1f);
            int a = route.Begin(), b = route.Begin(), c = route.Begin();
            Assert.True(route.Accepts(c, true, true), "quick click bypasses dwell");
            Assert.True(!route.Accepts(b, true, true) && !route.Accepts(a, true, true), "late B then A");
            Assert.True(!route.Accepts(c, true, false), "already delivered or timed out");
            Assert.True(!route.Accepts(c, false, true), "Stop, selection, turn or slot changed");
            var next = new RouteWindow(2f);
            int replacement = next.Begin();
            Assert.True(a == replacement && !route.Accepts(a, false, true), "generation numbers are local");
            Assert.True(next.Accepts(replacement, true, true), "fresh command");
        }
    }
}
