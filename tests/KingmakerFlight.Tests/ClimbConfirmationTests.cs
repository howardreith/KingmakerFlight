using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 18, A: one eligibility rule for every control, and a climb by key confirmed per flyer, only on the terms it was
    /// offered on (the selected-flyers case: one offer used to be kept, and the second flyer's overwrote the first's).
    /// </summary>
    public static class ClimbConfirmationTests
    {
        private static readonly object TurnA = new object(), TurnB = new object(), CourseA = new object(), CourseB = new object();

        private static ClimbConfirmations.Offer Offer(string unit, CombatMode mode = CombatMode.RealTime, int modifier = 4, int dc = 20, object order = null,
            object turn = null, long flight = 1, string terms = "9.144|wings|1|-", float from = 1.2f, float rise = 1f, long commands = 7, long modes = 3) =>
            new ClimbConfirmations.Offer { UnitId = unit, Mode = mode, Modifier = modifier, Dc = dc, Order = order, Turn = turn, Flight = flight, Terms = terms, From = from, Rise = rise,
                CommandEpoch = commands, ModeEpoch = modes };

        public static void DirectClimbsAndAimedOrdersShareOneEligibility()
        {
            Assert.True(ManeuverEligibility.ChecksApply(true, true, CombatMode.RealTime, false), "real time: every order is checked (a direct climb as an aimed one)");
            Assert.True(ManeuverEligibility.ChecksApply(true, true, CombatMode.TurnBased, true), "the flyer's own turn");
            Assert.True(!ManeuverEligibility.ChecksApply(true, true, CombatMode.TurnBased, false), "not the flyer's turn");
            Assert.True(!ManeuverEligibility.ChecksApply(true, true, CombatMode.OutOfCombat, true), "exploration is unchanged");
            Assert.True(!ManeuverEligibility.ChecksApply(false, true, CombatMode.RealTime, false), "pilot off is unchanged");
            Assert.True(!ManeuverEligibility.ChecksApply(true, false, CombatMode.RealTime, false), "a source without a profile");
            Assert.Equal("this turn", ManeuverEligibility.RetryAfter(CombatMode.TurnBased), "turn-based wording unchanged");
            Assert.Contains("round of combat time", ManeuverEligibility.RetryAfter(CombatMode.RealTime), "real time names the round");
        }

        public static void ARealTimeLockoutRefusalNamesTheRound()
        {
            ManeuverCost climb = ManeuverCost.Of(0f, 1f, 3f, new System.Collections.Generic.List<RouteBend>(), 1f);
            var failed = new System.Collections.Generic.List<string> { "steep climb" };
            var modifier = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"));
            string turnBased = AimPlan.PilotCheckRefusal(climb, new PilotCheckContext { Modifier = modifier, FailedThisTurn = failed, Mode = CombatMode.TurnBased });
            string realTime = AimPlan.PilotCheckRefusal(climb, new PilotCheckContext { Modifier = modifier, FailedThisTurn = failed, Mode = CombatMode.RealTime });
            Assert.Contains("a failed steep climb cannot be tried again this turn", turnBased, "turn-based refusal as before");
            Assert.Contains("a failed steep climb cannot be tried again until this flyer completes a round of combat time", realTime, "real-time refusal");
            Assert.True(!realTime.Contains("next turn"), "the real-time refusal does not promise the next turn (s18-c2 self-review)");
            Assert.Contains("open again when this flyer's round of combat time completes", realTime, "and says when it opens");
            Assert.Contains("steep climbs are open again next turn", turnBased, "turn-based wording unchanged");
            Assert.Null(AimPlan.PilotCheckRefusal(climb, new PilotCheckContext { Modifier = modifier, FailedThisTurn = new string[0], Mode = CombatMode.RealTime }), "no lock: allowed");
        }

        public static void ASecondPressConfirmsEachSelectedFlyersOwnOffer()
        {
            var offers = new ClimbConfirmations();
            Assert.Equal(ClimbConfirmations.Answer.Offered, offers.Press(Offer("leinna"), 0f, 5f, out _), "first press, first flyer: offered");
            Assert.Equal(ClimbConfirmations.Answer.Offered, offers.Press(Offer("valerie", modifier: 9), 0f, 5f, out _), "first press, second flyer: offered");
            Assert.Equal(2, offers.Count, "both offers wait");
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, offers.Press(Offer("leinna"), 1f, 5f, out _), "second press confirms the first flyer's own offer");
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, offers.Press(Offer("valerie", modifier: 9), 1f, 5f, out _), "and the second flyer's");
            Assert.Equal(ClimbConfirmations.Answer.Offered, offers.Press(Offer("leinna"), 1.5f, 5f, out _), "a confirmation is used once: a third press offers again");
        }

        public static void AnOfferWaitsOnlyWithinItsWindowAndUntilItIsUsed()
        {
            // FINAL R1-F3: the interruption rule asks whether a flyer's offer still waits; only an unexpired, unused offer does.
            var offers = new ClimbConfirmations();
            Assert.True(!offers.Waiting("leinna", 0f), "no offer: nothing waits");
            offers.Press(Offer("leinna"), 0f, 5f, out _);
            Assert.True(offers.Waiting("leinna", 4.9f), "within the window the offer waits");
            Assert.True(!offers.Waiting("valerie", 1f), "another flyer has none");
            Assert.True(!offers.Waiting(null, 1f), "no flyer");
            Assert.True(!offers.Waiting("leinna", 5.1f), "after the window it no longer waits");
            offers.Press(Offer("leinna"), 6f, 5f, out _);
            offers.Press(Offer("leinna"), 7f, 5f, out _);
            Assert.True(!offers.Waiting("leinna", 7.5f), "a confirmed offer is used up");
        }

        public static void AnOfferNeverApprovesAnotherFlyersRisk()
        {
            var offers = new ClimbConfirmations();
            offers.Press(Offer("valerie", modifier: 9), 0f, 5f, out _);
            // Leinna's first press: Valerie's easier offer is not hers.
            Assert.Equal(ClimbConfirmations.Answer.Offered, offers.Press(Offer("leinna", modifier: 1), 1f, 5f, out ClimbConfirmations.Offer earlier), "another flyer's offer confirms nothing");
            Assert.Null(earlier, "and is not taken as hers");
        }

        public static void AnOfferDoesNotSurviveAChangedSituation()
        {
            void Refused(ClimbConfirmations.Offer first, ClimbConfirmations.Offer second, float at, string why)
            {
                var offers = new ClimbConfirmations();
                offers.Press(first, 0f, 5f, out _);
                Assert.True(offers.Press(second, at, 5f, out _) != ClimbConfirmations.Answer.Confirmed, why);
            }

            Refused(Offer("l", CombatMode.TurnBased, turn: TurnA), Offer("l", CombatMode.RealTime), 1f, "a switch of combat mode");
            Refused(Offer("l", CombatMode.TurnBased, turn: TurnA), Offer("l", CombatMode.TurnBased, turn: TurnB), 1f, "another turn");
            Refused(Offer("l"), Offer("l", flight: 2), 1f, "another flight");
            Refused(Offer("l"), Offer("l", terms: "9.144|fly|1|-"), 1f, "another source");
            Refused(Offer("l"), Offer("l", from: 1.7f), 1f, "another height");
            Refused(Offer("l"), Offer("l", rise: 2f), 1f, "another rise");
            Refused(Offer("l", order: CourseA), Offer("l", order: CourseB), 1f, "a replaced order");
            Refused(Offer("l"), Offer("l", order: CourseB), 1f, "a new order given since");
            Refused(Offer("l"), Offer("l"), 5.01f, "after the window");
            // R1-F1: a native walk A replaced by walk B at the same height and speed carries no Flight order on either side; the
            // command epoch tells them apart, as it does a Stop. A real-time -> turn-based -> real-time round trip between the
            // presses matches mode and terms again; the mode epoch does not.
            Refused(Offer("l"), Offer("l", commands: 8), 1f, "a genuine new command (native walk B) or a Stop since the offer");
            Refused(Offer("l"), Offer("l", modes: 5), 1f, "a combat-mode round trip since the offer");
            Refused(Offer("l", order: CourseA), Offer("l", commands: 8), 1f, "a Flight course replaced by a native walk");

            var worse = new ClimbConfirmations();
            worse.Press(Offer("l", modifier: 4), 0f, 5f, out _);
            Assert.Equal(ClimbConfirmations.Answer.Changed, worse.Press(Offer("l", modifier: 2), 1f, 5f, out _), "a worse risk is offered again");
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, worse.Press(Offer("l", modifier: 2), 2f, 5f, out _), "and the new offer then confirms");

            var progress = new ClimbConfirmations();
            progress.Press(Offer("l", order: CourseA), 0f, 5f, out _);
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, progress.Press(Offer("l", order: CourseA), 1f, 5f, out _), "the same order progressing (no command given): confirmed");

            var ended = new ClimbConfirmations();
            ended.Press(Offer("l", order: CourseA), 0f, 5f, out _);
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, ended.Press(Offer("l"), 1f, 5f, out _), "an order that merely ended is no replacement");
            var better = new ClimbConfirmations();
            better.Press(Offer("l", modifier: 2), 0f, 5f, out _);
            Assert.Equal(ClimbConfirmations.Answer.Confirmed, better.Press(Offer("l", modifier: 4), 1f, 5f, out _), "a better risk still confirms");
        }
    }
}
