using KingmakerFlight.Core;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The s08-aim-steady scenario's own judgements (<see cref="AimSteadyRules"/>): a frame without a drawn marker is never
    /// counted as green, the vertical aim's neutral frames must be the current-height cue at the flyer's measured height,
    /// the recovery is measured in its own sweep, the competing search must go through Flight's retry limit, and a filmed
    /// sweep without its clip is not filmed.
    /// </summary>
    public static class AimSteadyRulesTests
    {
        public static void AProductThatReportsNoDrawnStateHasDrawnNothing()
        {
            // The preview holder is active, but the endpoint ring has no live points: the product reports no state.
            Assert.Equal("none", AimSteadyRules.DrawnState(true, true, null, false), "an undrawn ring is not a green frame");
            Assert.Equal("none", AimSteadyRules.DrawnState(true, true, null, true), "nor a red one");
            Assert.Equal("neutral", AimSteadyRules.DrawnState(true, true, "neutral", true), "a reported state is taken as reported");
            Assert.Equal("allowed", AimSteadyRules.DrawnState(true, true, "allowed", false), "allowed as reported");
            Assert.Equal("none", AimSteadyRules.DrawnState(false, true, "allowed", false), "no preview, nothing drawn");
        }

        public static void TheComparisonProductWithoutThatReportIsJudgedByItsRefusalColour()
        {
            Assert.Equal("allowed", AimSteadyRules.DrawnState(true, false, null, false), "0.1.3: not the refusal colour");
            Assert.Equal("refused", AimSteadyRules.DrawnState(true, false, null, true), "0.1.3: the refusal colour");
            Assert.Equal("none", AimSteadyRules.DrawnState(false, false, null, true), "0.1.3: no preview");
        }

        public static void ANeutralFrameIsTheCurrentHeightCueOnlyAtTheFlyersMeasuredHeight()
        {
            string cue = "3.0 m · " + AimPlan.CurrentHeightHint;
            Assert.Contains(AimSteadyRules.CurrentHeightWords, AimPlan.CurrentHeightHint, "the rule reads the product's own wording");
            Assert.Contains(AimSteadyRules.AgentBusyWords, AimRoute.AgentBusy, "and the busy cue's");
            Assert.Equal("current-height", AimSteadyRules.NeutralKind(cue, 4.85f, 4.86f), "the marker at the flyer's height");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, 5.85f, 4.85f), "the cue a metre above the flyer");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, null, 4.85f), "the cue with no marker drawn to measure");
            Assert.Equal("other", AimSteadyRules.NeutralKind("4.0 m · " + AimRoute.Pending, 5.85f, 4.85f), "another reason, off the flyer's height");
            Assert.Equal("other", AimSteadyRules.NeutralKind(null, 4.85f, 4.85f), "no label is not the current-height cue");
            Assert.Equal("busy", AimSteadyRules.NeutralKind("3.0 m · " + AimRoute.AgentBusy, 9f, 4.85f), "the agent's busy cue");
        }

        public static void TheVerticalAimFailsOnANeutralFrameThatIsNotTheCueAtTheFlyersHeight()
        {
            Assert.True(AimSteadyRules.VerticalHolds(0, 210, 29, 29), "every neutral frame the cue at the flyer's height");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 210, 29, 28), "one neutral frame off the height, or with another label");
            Assert.True(!AimSteadyRules.VerticalHolds(1, 210, 29, 29), "one refused frame");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 239, 0, 0), "the height was never crossed");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 20, 29, 29), "hardly ever allowed");
        }

        public static void TheRecoveryIsMeasuredInItsOwnSweepNotAnEarlierOne()
        {
            string[] trace =
            {
                "f2566 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f2567 Flight Tester target=3.0 route#1 drawn allowed",
                "f4060 Flight Tester target=3.0 route#1 route answered #1: no route (region differs)",
                "f4061 Flight Tester target=3.0 route#1 drawn refused: no route to that point",
                "f4239 Flight Tester target=3.0 route#0 aim started at 8.00 m from 3.0 m",
                "f4239 Flight Tester target=3.0 route#1 route asked",
                "f4239 Flight Tester target=3.0 route#1 drawn neutral: finding the route...",
                "f4240 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f4252 Flight Tester target=3.0 route#1 drawn allowed",
            };
            int[] own = AimSteadyRules.Recovery(trace, 4238);
            Assert.True(own != null && own[0] == 4240 && own[1] == 4252, "the recovery sweep's own answer and its first allowed frame: twelve frames, not the earlier sweep's one");
            int[] earlier = AimSteadyRules.Recovery(trace, 0);
            Assert.True(earlier != null && earlier[0] == 2566 && earlier[1] == 2567, "the whole trace would have found the earlier sweep's quick answer");
        }

        public static void ARecoveryWithoutItsOwnAnswerOrItsOwnAllowedFrameIsNotMeasured()
        {
            string[] neverAllowed =
            {
                "f2566 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f2567 Flight Tester target=3.0 route#1 drawn allowed",
                "f4240 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
            };
            Assert.Null(AimSteadyRules.Recovery(neverAllowed, 4238), "answered, never drawn allowed afterwards");
            string[] neverAnswered =
            {
                "f2566 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f2567 Flight Tester target=3.0 route#1 drawn allowed",
                "f4239 Flight Tester target=3.0 route#1 route asked",
                "f4241 Flight Tester target=3.0 route#1 drawn allowed",
            };
            Assert.Null(AimSteadyRules.Recovery(neverAnswered, 4238), "drawn allowed without an answer of its own");
            string[] onlyNoRoute = { "f4240 Flight Tester target=3.0 route#1 route answered #1: no route (region differs)", "f4241 Flight Tester target=3.0 route#1 drawn allowed" };
            Assert.Null(AimSteadyRules.Recovery(onlyNoRoute, 4238), "a 'no route' answer is not the recovery's");
            Assert.Null(AimSteadyRules.Recovery(null, 0), "no trace (the 0.1.3 comparison)");
            Assert.Equal(-1, AimSteadyRules.FrameOf("not a trace line"), "a line without a frame");
            Assert.Equal(4240, AimSteadyRules.FrameOf("f4240 Flight Tester target=3.0"), "a line's frame");
        }

        public static void TheCompetingSearchMustGoThroughTheRetryLimitAndComeBack()
        {
            int limit = AimRoute.MaxAskAgain;
            Assert.True(AimSteadyRules.CompetingExercised(limit + 1, limit, limit + 2, 10, 0, "allowed"), "the first search and every repeat displaced, the busy cue, asked again, green");
            Assert.True(!AimSteadyRules.CompetingExercised(limit, limit, limit + 1, 0, 0, "allowed"), "stopping one short of the limit never reaches the busy cue");
            Assert.True(!AimSteadyRules.CompetingExercised(limit + 1, limit, limit + 1, 10, 0, "neutral"), "Flight never asked again by itself");
            Assert.True(!AimSteadyRules.CompetingExercised(limit + 1, limit, limit + 2, 0, 0, "allowed"), "no busy cue was drawn");
            Assert.True(!AimSteadyRules.CompetingExercised(limit + 1, limit, limit + 2, 10, 234, "refused"), "the 0.1.3 fault: a red 'no route' after the retries");
            Assert.True(!AimSteadyRules.CompetingExercised(limit + 1, limit, limit + 2, 10, 0, "neutral"), "it did not come back to green");
        }

        public static void AFilmedSweepWithoutItsClipIsNotFilmed()
        {
            Assert.True(AimSteadyRules.Filmed(80, 240, 3, 1892018, null), "one frame for every third of 240 steps, a written clip");
            Assert.True(!AimSteadyRules.Filmed(0, 240, 3, 0, null), "nothing captured, nothing written");
            Assert.True(!AimSteadyRules.Filmed(80, 240, 3, 0, null), "frames captured but no file");
            Assert.True(!AimSteadyRules.Filmed(79, 240, 3, 1892018, null), "a frame missing");
            Assert.True(!AimSteadyRules.Filmed(80, 240, 3, 1892018, "InvalidOperationException: capture failed"), "a capture failure");
            Assert.True(AimSteadyRules.Filmed(81, 241, 3, 1, null), "a last partial group is still one frame");
        }
    }
}
