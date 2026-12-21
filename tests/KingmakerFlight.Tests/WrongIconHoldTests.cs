using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Pro's finding W1 (Sprint 13 review): a companion with both Wings and the Fly spell; a press on the action of the
    /// source that does not hold the flight is refused, and must not hold the flight's height either.
    /// </summary>
    public static class WrongIconHoldTests
    {
        private static void Walk(Trajectory t, float fromZ, float toZ, int steps)
        {
            for (int i = 1; i <= steps; i++) t.Observe(1, 0f, fromZ + (toZ - fromZ) * i / steps, true);
        }

        // The press path as WingsActionBar.PressPostfix composes it: the press shows what its click would do, and the capture
        // rule decides whether the press holds the flight's height. Then the order flies on to its arrival; a held order
        // ends at the height held (FlightAim.ArriveGlide), anything else completes its climb.
        private static float Climb(WingsPress? shownAt4m)
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 0f, 4f, 40);
            bool held = false;
            if (shownAt4m.HasValue) HeldPressCapture.Capture(() => shownAt4m.Value, WingsAction.HoldsFlight, () => held = true);
            if (held) return t.Altitude;
            Walk(t, 4f, 7.98f, 40);
            return t.AltitudeAt(t.ArrivalCompletion(1, 0f, 7.98f));
        }

        private static WingsPress WingsShown(bool onSpell)
        {
            var state = new WingsClickState { FlightActive = true, PartyControllable = true, Airborne = true, SourceActive = true, ToggleOn = true, OtherSourceFlight = onSpell ? "flying on the Fly spell" : null };
            return new WingsPress { Decision = WingsAction.Decide(state, out string _), Allowed = !onSpell, From = 2.5f, Terms = "6.096|src#1|7|12" };
        }

        private static WingsPress FlyShown(bool onThisEffect)
        {
            var state = new FlyClickState { FlightActive = true, PartyControllable = true, Airborne = true, OnThisEffect = onThisEffect, EffectActive = true, SecondsLeft = 200 };
            return new WingsPress { Decision = FlyAction.Decide(state, out string _), Allowed = onThisEffect, From = 2.5f, Terms = "6.096|src#1|7|12" };
        }

        public static void AWrongIconPressHalfwayThroughAClimbLeavesTheClimbAlone()
        {
            Near(4.5f, Climb(null), "8 m from 0.5 m to 4.5 m, no press: the climb reaches 4.5 m");
            WingsPress flyDuringWings = FlyShown(onThisEffect: false);
            Assert.Equal(WingsClick.Refuse, flyDuringWings.Decision, "the Fly command during a Wings climb is refused");
            Near(4.5f, Climb(flyDuringWings), "and pressing it at 4 m leaves the climb to reach 4.5 m (not frozen at 2.5 m)");
            WingsPress wingsDuringFly = WingsShown(onSpell: true);
            Assert.Equal(WingsClick.Refuse, wingsDuringFly.Decision, "the Wings action during a Fly climb is refused");
            Near(4.5f, Climb(wingsDuringFly), "and pressing it at 4 m leaves the climb to reach 4.5 m");
        }

        public static void ARightIconLandingPressStillHoldsTheHeight()
        {
            WingsPress wingsLanding = WingsShown(onSpell: false);
            Assert.Equal(WingsClick.Land, wingsLanding.Decision, "the Wings action on a Wings flight lands it");
            Near(2.5f, Climb(wingsLanding), "its press holds the height where it is (2.5 m) until its click decides");
            WingsPress flyLanding = FlyShown(onThisEffect: true);
            Assert.Equal(WingsClick.Land, flyLanding.Decision, "the Fly command on its own flight lands it");
            Near(2.5f, Climb(flyLanding), "and its press holds the height too");
        }

        public static void OnlyALandingPressHoldsAndAFailedCaptureHoldsNothing()
        {
            var legal = new WingsPress { Decision = WingsClick.Land, From = 3f, Allowed = true };
            var refused = legal;
            refused.Allowed = false;
            Assert.True(WingsAction.HoldsFlight(legal), "an affordable landing holds");
            Assert.True(!WingsAction.HoldsFlight(refused), "a denied quote leaves the order alone");
            Assert.True(!WingsAction.PressStands(refused, legal), "a later budget increase cannot authorize a refused press");
            foreach (WingsClick other in new[] { WingsClick.Refuse, WingsClick.Busy, WingsClick.Native, WingsClick.TakeOff, WingsClick.ActivateThenTakeOff })
                Assert.True(!WingsAction.HoldsFlight(new WingsPress { Decision = other, From = 3f }), other + " holds nothing");
            int held = 0;
            bool threw = false;
            try
            {
                HeldPressCapture.Capture<WingsPress>(() => throw new System.InvalidOperationException("snapshot failed"), WingsAction.HoldsFlight, () => held++);
            }
            catch (System.InvalidOperationException)
            {
                threw = true;
            }

            Assert.True(threw, "a failed capture reaches the press handler (which discards the press)");
            Assert.Equal(0, held, "and took no hold");
        }

        public static void ARefusedPressStandsWhileTheFlightItDidNotHoldGoesOn()
        {
            // The click of a press that held nothing is bound to what it showed, but not to a height it never held: the order
            // under it climbed on meanwhile, and the click must refuse with its own reason without ending that order.
            WingsPress pressed = FlyShown(onThisEffect: false);
            WingsPress later = pressed;
            later.From = 3.7f;
            Assert.True(WingsAction.PressStands(pressed, later), "the same refusal, higher: the refused press still stands (its click shows its refusal)");
            Assert.True(!WingsAction.PressHolds(pressed, later), "whereas the height-bound check would have called it changed");
            WingsPress nowLands = later;
            nowLands.Decision = WingsClick.Land;
            Assert.True(!WingsAction.PressStands(pressed, nowLands), "a refused press never lands because the refusal cleared while held");
            WingsPress otherTurn = later;
            otherTurn.Terms = "6.096|src#1|7|13";
            Assert.True(!WingsAction.PressStands(pressed, otherTurn), "nor stands across a turn");
            WingsPress landing = WingsShown(onSpell: false);
            WingsPress lower = landing;
            lower.From = 2.4f;
            Assert.True(!WingsAction.PressStands(landing, lower), "a landing press stays bound to the height it held");
            Assert.True(WingsAction.PressStands(landing, landing), "and stands unchanged");
        }

        private static void Near(float expected, float actual, string message)
        {
            Assert.True(System.Math.Abs(expected - actual) <= 0.001f, message + ": expected " + expected + " but was " + actual);
        }
    }
}
