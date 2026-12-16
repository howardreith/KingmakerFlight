using KingmakerFlight.Core;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The s08-aim-steady scenario's own judgements (<see cref="AimSteadyRules"/>): a frame without a drawn marker is never
    /// counted as green, the vertical aim's neutral frames must be the current-height cue at the flyer's measured height,
    /// the recovery is measured in its own sweep to the ring the harness saw, the competing search must go through Flight's
    /// retry limit, a filmed sweep without its clip is not filmed, a mostly undrawn vertical sweep fails, the recovery ends
    /// on the ring's own painted colour, and the posted mouse moves are credited only when the pointer was at the posted
    /// points on both axes.
    /// </summary>
    public static class AimSteadyRulesTests
    {
        public static void EachCaptionPhaseRequiresAUsableFreshRepaint()
        {
            var coverage = new CaptionCoverage();
            float[] valid = { 10, 10, 100, 20 };
            Assert.True(!coverage.Passed, "missing phase");
            coverage.Observe(30, 20, valid, 800, 400, true);
            Assert.True(!coverage.Passed, "a previous gesture is not evidence");
            coverage.Observe(31, 30, valid, 800, 400, false);
            Assert.True(coverage.Passed && coverage.Fresh == 1, "newly painted");
            coverage.Observe(33, 30, valid, 800, 400, false);
            Assert.True(!coverage.Passed, "stale during a visible phase");
        }

        public static void AValidCaptionCannotHideAnInvalidOne()
        {
            foreach (float[] bad in new[] { null, new float[0], new float[4],
                new float[] { 10, 390, 100, 20 }, new float[] { 710, 10, 100, 20 }, new float[] { 1, -1, 1, 1 } })
            {
                var coverage = new CaptionCoverage();
                coverage.Observe(10, 10, new float[] { 10, 10, 100, 20 }, 800, 400, true);
                coverage.Observe(11, 11, bad, 800, 400, false);
                Assert.True(!coverage.Passed && coverage.Invalid == 1, "missing, empty or outside the safe area");
            }
        }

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

        public static void ANeutralFrameIsTheCurrentHeightCueOnlyAtTheFlyersOwnAltitudeAndHeight()
        {
            string cue = "3.0 m · " + AimPlan.CurrentHeightHint;
            Assert.Contains(AimSteadyRules.CurrentHeightWords, AimPlan.CurrentHeightHint, "the rule reads the product's own wording");
            Assert.Contains(AimSteadyRules.AgentBusyWords, AimRoute.AgentBusy, "and the busy cue's");
            // A flyer at 3 m whose entity stands at 4.85 (its surface at 1.85).
            Assert.Equal("current-height", AimSteadyRules.NeutralKind(cue, 3f, 3f, 4.85f, 4.86f), "aimed at the flyer's altitude, the ring at its height");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, 2f, 3f, 4.85f, 4.85f), "a stale cue: the aim is 2 m, the label and ring still at the flyer");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, 4f, 3f, 4.85f, 4.85f), "a stale cue on the way up");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, 3f, 3f, 5.85f, 4.85f), "the ring a metre above the flyer");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, 3f, 3f, null, 4.85f), "no ring drawn to measure");
            Assert.Equal("current-height-away", AimSteadyRules.NeutralKind(cue, null, 3f, 4.85f, 4.85f), "no aimed height sampled");
            Assert.Equal("other", AimSteadyRules.NeutralKind("4.0 m · " + AimRoute.Pending, 4f, 3f, 5.85f, 4.85f), "another reason");
            Assert.Equal("other", AimSteadyRules.NeutralKind(null, 3f, 3f, 4.85f, 4.85f), "no label is not the current-height cue");
            Assert.Equal("busy", AimSteadyRules.NeutralKind("3.0 m · " + AimRoute.AgentBusy, 3f, 3f, 9f, 4.85f), "the agent's busy cue");
        }

        public static void AnAllowedFrameShowsItsSideOnlyWhenTheAimAndTheRingAreBothThere()
        {
            Assert.Equal("above", AimSteadyRules.AllowedSide(4f, 3f, 5.85f, 4.85f), "aimed a metre up, the ring a metre up");
            Assert.Equal("below", AimSteadyRules.AllowedSide(2f, 3f, 3.85f, 4.85f), "aimed a metre down, the ring a metre down");
            Assert.Equal("misplaced", AimSteadyRules.AllowedSide(2f, 3f, 5.85f, 4.85f), "aimed down, the ring up");
            Assert.Equal("misplaced", AimSteadyRules.AllowedSide(2f, 3f, 4.85f, 4.85f), "aimed down, the ring at the flyer");
            Assert.Equal("misplaced", AimSteadyRules.AllowedSide(3f, 3f, 4.85f, 4.85f), "allowed at the flyer's own altitude");
            Assert.Equal("misplaced", AimSteadyRules.AllowedSide(4f, 3f, null, 4.85f), "no ring drawn");
        }

        public static void TheVerticalAimNeedsAllowedFramesOnBothSidesAndNoStaleCue()
        {
            Assert.True(AimSteadyRules.VerticalHolds(0, 134, 76, 0, 29, 29, 1), "the observed run: 134 above, 76 below, 29 neutral, one undrawn frame");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 210, 0, 0, 29, 29, 1), "allowed frames only above the flyer (the descent never shown)");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 0, 210, 0, 29, 29, 1), "only below");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 105, 104, 1, 29, 29, 1), "one allowed frame with the ring on the wrong side");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 105, 105, 0, 29, 28, 1), "one stale or misplaced current-height cue");
            Assert.True(!AimSteadyRules.VerticalHolds(1, 105, 104, 0, 29, 29, 1), "one refused frame");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 120, 119, 0, 0, 0, 1), "the flyer's own height was never crossed");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 9, 200, 0, 29, 29, 1), "fewer than ten allowed frames above");
        }

        public static void AMostlyUndrawnVerticalSweepFails()
        {
            // The marker shown briefly on each side and at the crossings, then gone for most of the 240-frame sweep.
            Assert.True(!AimSteadyRules.VerticalHolds(0, 10, 10, 0, 29, 29, 191), "191 undrawn frames");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 15, 15, 0, 29, 29, 0), "too few allowed frames in all (the earlier more-than-30 bound)");
            Assert.True(!AimSteadyRules.VerticalHolds(0, 134, 76, 0, 29, 29, 3), "three undrawn frames");
            Assert.True(AimSteadyRules.VerticalHolds(0, 134, 76, 0, 29, 29, 2), "the press's first frames may be undrawn");
        }

        public static void TheRingsOwnRendererColourIsReadAsTheProductsColours()
        {
            // The product's colours (FlightAim: Legal 0.25/1/0.35, Neutral 0.86/0.9/0.92, Refused 1/0.3/0.25; opacity apart).
            Assert.Equal("allowed", AimSteadyRules.RingState(true, true, 24, 0.25f, 1f, 0.35f), "green");
            Assert.Equal("neutral", AimSteadyRules.RingState(true, true, 24, 0.86f, 0.9f, 0.92f), "the pale cue");
            Assert.Equal("refused", AimSteadyRules.RingState(true, true, 24, 1f, 0.3f, 0.25f), "red");
            Assert.Equal("unknown", AimSteadyRules.RingState(true, true, 24, 0.5f, 0.5f, 0.5f), "another colour");
            Assert.Equal("none", AimSteadyRules.RingState(true, false, 24, 0.25f, 1f, 0.35f), "a switched-off ring");
            Assert.Equal("none", AimSteadyRules.RingState(true, true, 0, 0.25f, 1f, 0.35f), "a ring without points");
            Assert.Equal("none", AimSteadyRules.RingState(false, true, 24, 0.25f, 1f, 0.35f), "no ring");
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
                "f4241 Flight Tester target=3.0 route#1 drawn allowed",
            };
            int[] own = AimSteadyRules.Recovery(trace, 4238, new[] { 4241, 4242, 4243 });
            Assert.True(own != null && own[0] == 4240 && own[1] == 4241, "the recovery sweep's own answer and the first ring seen allowed after it");
            int[] earlier = AimSteadyRules.Recovery(trace, 0, new[] { 2567, 4241 });
            Assert.True(earlier != null && earlier[0] == 2566 && earlier[1] == 2567, "the whole trace would have found the earlier sweep's quick answer");
            Assert.Equal(4241, AimSteadyRules.ProductDrawnAllowed(trace, 4238), "the product's own line, kept as a diagnostic");
        }

        public static void ARingStillPaintedNeutralIsNotARecoveryWhateverTheProductAskedFor()
        {
            // The product asks for green one frame after the answer; the ring has live points but its renderer stays the pale
            // cue until eleven frames after the answer. Only the frames the renderer read "allowed" end the recovery.
            string[] trace =
            {
                "f4239 Flight Tester target=3.0 route#1 route asked",
                "f4240 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f4241 Flight Tester target=3.0 route#1 drawn allowed",
            };
            var ringAllowed = new System.Collections.Generic.List<int>();
            for (int frame = 4241; frame <= 4260; frame++)
            {
                float[] painted = frame < 4251 ? new[] { 0.86f, 0.9f, 0.92f } : new[] { 0.25f, 1f, 0.35f };
                if (AimSteadyRules.RingState(true, true, 24, painted[0], painted[1], painted[2]) == "allowed") ringAllowed.Add(frame);
            }

            int[] recovery = AimSteadyRules.Recovery(trace, 4238, ringAllowed);
            Assert.True(recovery != null && recovery[1] - recovery[0] == 11, "eleven frames from the answer to the ring painted green");
            Assert.True(recovery[1] - recovery[0] > 2, "and the two-frame recovery fails");
        }

        public static void ARingSeenLateIsALateRecoveryWhateverTheProductLogged()
        {
            // The product logs "drawn allowed" one frame after the answer, but the live ring is first seen ten frames later.
            string[] trace =
            {
                "f4239 Flight Tester target=3.0 route#1 route asked",
                "f4240 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f4241 Flight Tester target=3.0 route#1 drawn allowed",
            };
            int[] late = AimSteadyRules.Recovery(trace, 4238, new[] { 4251, 4252 });
            Assert.True(late != null && late[1] - late[0] == 11, "the delay is measured to the ring the harness saw: eleven frames");
            Assert.True(late[1] - late[0] > 2, "and fails the two-frame recovery");
            Assert.Null(AimSteadyRules.Recovery(trace, 4238, new int[0]), "a ring never seen allowed is no recovery");
            Assert.Null(AimSteadyRules.Recovery(trace, 4238, new[] { 4239 }), "a ring seen only before the answer is not this recovery");
        }

        public static void ARecoveryWithoutItsOwnAnswerIsNotMeasured()
        {
            string[] neverAnswered =
            {
                "f2566 Flight Tester target=3.0 route#1 route answered #1: 8.00 m, 2 points",
                "f4239 Flight Tester target=3.0 route#1 route asked",
                "f4241 Flight Tester target=3.0 route#1 drawn allowed",
            };
            Assert.Null(AimSteadyRules.Recovery(neverAnswered, 4238, new[] { 4241 }), "seen allowed without an answer of its own");
            string[] onlyNoRoute = { "f4240 Flight Tester target=3.0 route#1 route answered #1: no route (region differs)", "f4241 Flight Tester target=3.0 route#1 drawn allowed" };
            Assert.Null(AimSteadyRules.Recovery(onlyNoRoute, 4238, new[] { 4241 }), "a 'no route' answer is not the recovery's");
            Assert.Null(AimSteadyRules.Recovery(null, 0, new[] { 10 }), "no trace (the 0.1.3 comparison)");
            Assert.Equal(-1, AimSteadyRules.ProductDrawnAllowed(null, 0), "no trace, no product line");
            Assert.Equal(-1, AimSteadyRules.FrameOf("not a trace line"), "a line without a frame");
            Assert.Equal(4240, AimSteadyRules.FrameOf("f4240 Flight Tester target=3.0"), "a line's frame");
        }

        public static void ThePostedMovesCountAsTheGamesOwnPointerOnlyWhenItTravelledAlongThePostedPath()
        {
            string outcome;
            Assert.True(!AimSteadyRules.PointerExercised(300, 0f, 0f, 0, 300, out outcome), "0 px");
            Assert.Contains("did not move (0 px on either axis)", outcome, "zero travel is named as such");
            Assert.True(!AimSteadyRules.PointerExercised(300, 0f, 60f, 120, 300, out outcome), "60 px");
            Assert.Contains("travelled 0 px horizontally and 60 px vertically", outcome, "a small travel is named, not called zero");
            Assert.Contains("below the 100 px of vertical travel", outcome, "and below the threshold");
            Assert.True(!outcome.Contains("did not move"), "and is not called 'did not move'");
            Assert.True(!AimSteadyRules.PointerExercised(300, 0f, 400f, 12, 300, out outcome), "a large movement off the posted points");
            Assert.Contains("at the posted point on 12 of 300 frames", outcome, "the unrelated movement is reported");
            Assert.Contains("not the posted sweep's", outcome, "and not credited to the sweep");
            Assert.True(AimSteadyRules.PointerExercised(300, 2f, 460f, 296, 300, out outcome), "the pointer followed the posted sweep");
            Assert.Contains("exercised: 300 mouse moves", outcome, "credited");
            Assert.True(!AimSteadyRules.PointerExercised(0, 2f, 460f, 296, 300, out outcome), "nothing posted");
        }

        public static void HorizontalTravelOrTheRightHeightsInAnotherColumnAreNotThePostedSweep()
        {
            // The posted sweep: x = 640, y = 300 + a triangle of 3 px a step (Unity's coordinates, as NativeMouse.Move takes them).
            System.Func<int, float> postedY = i => 300f + 3f * (i % 100);
            int horizontal = 0, offset = 0, onPath = 0;
            float hxMin = float.MaxValue, hxMax = float.MinValue, hyMin = float.MaxValue, hyMax = float.MinValue;
            for (int i = 0; i < 300; i++)
            {
                // Horizontal only: the pointer slides across at a constant height.
                float hx = 100f + i, hy = 500f;
                hxMin = System.Math.Min(hxMin, hx); hxMax = System.Math.Max(hxMax, hx); hyMin = System.Math.Min(hyMin, hy); hyMax = System.Math.Max(hyMax, hy);
                if (AimSteadyRules.AtPostedPoint(hx, hy, 640f, postedY(i), 640f, i > 0 ? postedY(i - 1) : 0f, i > 0)) horizontal++;
                // The right heights, 200 px to the left of the posted column.
                if (AimSteadyRules.AtPostedPoint(440f, postedY(i), 640f, postedY(i), 640f, i > 0 ? postedY(i - 1) : 0f, i > 0)) offset++;
                // The posted points, landing a frame late.
                if (AimSteadyRules.AtPostedPoint(640f, i > 0 ? postedY(i - 1) : postedY(0), 640f, postedY(i), 640f, i > 0 ? postedY(i - 1) : 0f, i > 0)) onPath++;
            }

            string outcome;
            Assert.True(!AimSteadyRules.PointerExercised(300, hxMax - hxMin, hyMax - hyMin, horizontal, 300, out outcome), "horizontal travel only");
            Assert.Contains("travelled 299 px horizontally and 0 px vertically", outcome, "both axes are reported");
            Assert.True(!outcome.Contains("did not move"), "horizontal travel is not called 'did not move'");
            Assert.Equal(0, offset, "the right heights in another column are never at the posted point");
            Assert.True(!AimSteadyRules.PointerExercised(300, 0f, 297f, offset, 300, out outcome), "the right heights in another column");
            Assert.Contains("at the posted point on 0 of 300 frames", outcome, "reported as not at the posted point");
            Assert.Equal(300, onPath, "the posted points a frame late are at the posted point");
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
