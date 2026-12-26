using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The second freeze's review, finding 2: the attack repeat comparison passed with zero meaningful comparisons (the
    /// review's case: the walker casts in directions 0-3 and misses 4; 19 flyer clicks unshown, the one shown click in
    /// direction 4 casting nothing). These drive the comparison with missing records, an all-negative control, a wrong enemy,
    /// a wrong spell and an active reference.
    /// </summary>
    public static class AttackComparisonTests
    {
        private static AttackClick Click(int direction, bool cast, bool shown = true, bool flight = false, bool pointer = true, int attempts = -1) =>
            new AttackClick { Direction = direction, Shown = shown, FlightActive = flight, TargetUnderPointer = pointer,
                IntendedCasts = cast ? 1 : 0, Attempts = attempts >= 0 ? attempts : cast ? 1 : 0 };

        // The walker casting in directions 0-3 and not in 4.
        private static List<AttackClick> Walker() => Enumerable.Range(0, 5).Select(d => Click(d, d < 4)).ToList();

        private static List<AttackClick> Open(System.Func<int, AttackClick> at) => Enumerable.Range(0, 20).Select(at).ToList();

        public static void TheReviewsCaseIsNotShownInsteadOfPassing()
        {
            var reference = AttackComparison.Build(Walker(), 5);
            Assert.True(reference.Complete, "the walker is complete");
            var clicks = Open(i => i == 4 ? Click(4, false) : Click(i % 5, false, shown: false));
            var result = AttackComparison.Compare(reference, clicks, 20);
            Assert.True(!result.Shown && !result.Passed, "19 of 20 clicks unshown: not shown, not a pass (" + result.Why + ")");
            // The same clicks all shown, the one in direction 4 casting nothing and the others casting: a pass with 16 positive
            // comparisons.
            var full = Open(i => Click(i % 5, i % 5 < 4));
            var passed = AttackComparison.Compare(reference, full, 20);
            Assert.True(passed.Passed && passed.Positive == 16, "every click shown, casting wherever the walker casts");
            full[0] = Click(0, false);
            Assert.True(!AttackComparison.Compare(reference, full, 20).Passed, "one failed comparison in direction 0 fails it");
        }

        public static void AWalkerDirectionWithoutTheIntendedCommandIsNotAGenuineMiss()
        {
            // Codex round 3, R2-F4: four valid walker casts and a fifth click with no command, another target or another spell.
            // Before, that fifth row was a valid negative and excused every flyer failure in its direction.
            foreach (System.Action<AttackClick> wrong in new System.Action<AttackClick>[] { c => c.CommandMatches = false, c => c.Clicked = false, c => c.RangeValid = false })
            {
                var walker = Walker();
                wrong(walker[4]);
                var reference = AttackComparison.Build(walker, 5);
                Assert.True(!reference.Complete, "a walker direction without a matching command, witnessed click or valid range: incomplete (" + reference.Why + ")");
                Assert.True(!AttackComparison.Compare(reference, Open(i => Click(i % 5, i % 5 < 4)), 20).Shown, "nothing is compared against it");
            }
            // A genuine unused command: the intended command, clicked out of reach, that cast nothing. It is a valid negative.
            var genuine = Walker();
            Assert.True(genuine[4].CommandMatches && !AttackComparison.Cast(genuine[4]) && AttackComparison.Build(genuine, 5).Complete, "the walker's matching unused command in direction 4 is a reference");
            // A duplicate walker direction is not a reference either.
            var duplicate = Walker();
            duplicate.Add(Click(2, true));
            Assert.True(!AttackComparison.Build(duplicate, 5).Complete, "two walker clicks in one direction");
        }

        public static void ACompletedClickIsJudgedOnItsOwnCommandApproachAndFlightState()
        {
            // Codex round 4, R2-F4: the outcomes the comparison ignored.
            var reference = AttackComparison.Build(Walker(), 5);
            System.Func<List<AttackClick>> all = () => Open(i => Click(i % 5, i % 5 < 4, flight: true));
            Assert.True(AttackComparison.Compare(reference, all(), 20, true).Passed, "every flyer click as the walker's, Flight active");
            // A missing or other flyer command in the walker's negative direction (4), the cast count unchanged.
            var noCommand = all();
            noCommand[4].CommandMatches = false;
            var r1 = AttackComparison.Compare(reference, noCommand, 20, true);
            Assert.True(r1.Shown && !r1.Passed && r1.Short.Contains(4), "no matching command where the walker's was unused: a fault, not a genuine miss");
            // A cast event of the intended spell with a mismatched command (the command was another; a cast still counted).
            var mismatched = all();
            mismatched[1].CommandMatches = false;
            Assert.True(mismatched[1].IntendedCasts == 1 && !AttackComparison.Compare(reference, mismatched, 20, true).Passed, "an intended cast event on another command is not this click's cast");
            // An unlawful final approach (walked away, or ended out of reach) with the cast count unchanged.
            var away = all();
            away[2].ApproachValid = false;
            Assert.True(!AttackComparison.Compare(reference, away, 20, true).Passed, "the approach ended out of reach or walked away");
            // The wrong Flight state for the set: not shown (an input fault), not compared.
            var off = all();
            off[3].FlightActive = false;
            var r2 = AttackComparison.Compare(reference, off, 20, true);
            Assert.True(!r2.Shown, "a flyer click with Flight inactive is not this set's input (" + r2.Why + ")");
            // An unrelated attempt (another spell cast) changes nothing when the click's own intended command and cast stand.
            var unrelated = all();
            unrelated[6].Attempts = 2;
            Assert.True(AttackComparison.Compare(reference, unrelated, 20, true).Passed, "an extra unrelated attempt does not count as or against the cast");
            // The genuine unused walker command stays a valid negative reference (built above, Complete).
            Assert.True(reference.Complete && !reference.Casts[4], "the walker's matching unused command in direction 4");
        }

        public static void AnUnusedClickMustStillApproachLikeTheWalkers()
        {
            // Codex round 5, R2-F4: the distance-to-verdict calculation itself. The published unused direction (0): the walker
            // approaches from 16.00 m to 10.14 m and casts nothing (radius 10.144).
            Assert.True(AttackComparison.ApproachValid(16f, 10.14f, 16f, 10.144f), "the walker's genuine unused approach");
            Assert.True(!AttackComparison.ApproachValid(16f, 16f, 16f, 10.144f), "a flyer that stays at 16 m has not approached");
            Assert.True(!AttackComparison.ApproachValid(16f, 12.3f, 16f, 10.144f), "a flyer stopping 2 m short has not approached");
            Assert.True(!AttackComparison.ApproachValid(16f, 10.1f, 17.5f, 10.144f), "one that walked away first");
            // In the comparison: four positive directions as the walker's, and a stationary unused click in direction 0 fails.
            var reference = AttackComparison.Build(Walker(), 5);
            var clicks = Open(i => Click(i % 5, i % 5 < 4, flight: true));
            for (int i = 0; i < clicks.Count; i++)
                if (clicks[i].Direction == 0) clicks[i].ApproachValid = AttackComparison.ApproachValid(16f, 16f, 16f, 10.144f);
            var stationary = AttackComparison.Compare(reference, clicks, 20, true);
            Assert.True(stationary.Shown && !stationary.Passed && stationary.Short.Count == 4, "the four stationary direction-0 clicks fall short");
            // A walker that approached but did not cast is a valid reference; one that did not approach is not.
            var walker = Walker();
            walker[0].ApproachValid = AttackComparison.ApproachValid(16f, 10.14f, 16f, 10.144f);
            Assert.True(AttackComparison.Build(walker, 5).Complete, "the walker's unused approach is a reference");
            walker[0].ApproachValid = AttackComparison.ApproachValid(16f, 16f, 16f, 10.144f);
            Assert.True(!AttackComparison.Build(walker, 5).Complete, "a walker that never approached is not");
        }

        public static void ComparedClicksNeedTheirInputAndRangeAndEveryDirectionOnce()
        {
            var reference = AttackComparison.Build(Walker(), 5);
            var inReach = Open(i => Click(i % 5, i % 5 < 4));
            inReach[3].RangeValid = false;
            Assert.True(!AttackComparison.Compare(reference, inReach, 20).Shown, "a flyer click with the enemy within reach is not compared");
            var unwitnessed = Open(i => Click(i % 5, i % 5 < 4));
            unwitnessed[7].Clicked = false;
            Assert.True(!AttackComparison.Compare(reference, unwitnessed, 20).Shown, "a flyer click without its press and release is not compared");
            var repeated = Open(i => Click(i % 5 == 4 ? 3 : i % 5, i % 5 < 4));
            Assert.True(!AttackComparison.Compare(reference, repeated, 20).Shown, "direction 4 missing, direction 3 twice as often");
            // The flyer's own command is an outcome: another command where the walker cast falls short.
            var wrongSpell = Open(i => Click(i % 5, i % 5 < 4));
            wrongSpell[1] = Click(1, false);
            wrongSpell[1].CommandMatches = false;
            var result = AttackComparison.Compare(reference, wrongSpell, 20);
            Assert.True(result.Shown && !result.Passed && result.Short.Contains(1), "a flyer click with another command where the walker cast fails");
        }

        public static void MissingRecordsAreNotShown()
        {
            var reference = AttackComparison.Build(Walker(), 5);
            var fewer = Open(i => Click(i % 5, i % 5 < 4)).Take(19).ToList();
            Assert.True(!AttackComparison.Compare(reference, fewer, 20).Shown, "19 records for 20 expected");
            var walker = Walker();
            walker.RemoveAt(2);
            Assert.True(!AttackComparison.Build(walker, 5).Complete, "a walker direction missing: the reference is incomplete");
            walker = Walker();
            walker[1] = Click(1, true, shown: false);
            var unshown = AttackComparison.Build(walker, 5);
            Assert.True(!unshown.Complete && !AttackComparison.Compare(unshown, Open(i => Click(i % 5, true)), 20).Shown,
                "an unshown walker click: every comparison against it is not shown");
        }

        public static void AnAllNegativeControlComparesNothing()
        {
            var walker = Enumerable.Range(0, 5).Select(d => Click(d, false)).ToList();
            var reference = AttackComparison.Build(walker, 5);
            Assert.True(!reference.Complete, "the walker cast nowhere: incomplete, not a reference every click trivially meets");
            Assert.True(!AttackComparison.Compare(reference, Open(i => Click(i % 5, false)), 20).Shown, "so the flyer's comparison is not shown");
            // A complete reference, but every compared click in its one negative direction: no positive comparison.
            var complete = AttackComparison.Build(Walker(), 5);
            var onlyFour = Enumerable.Range(0, 5).Select(i => Click(4, false)).ToList();
            Assert.True(!AttackComparison.Compare(complete, onlyFour, 5).Shown, "no click where the walker cast");
        }

        public static void AWrongEnemyOrAWrongSpellIsNotACast()
        {
            var reference = AttackComparison.Build(Walker(), 5);
            // A cast began (attempts 1) but was another spell or at another target, or failed: no intended cast.
            var wrong = Open(i => i == 0 ? Click(0, false, attempts: 1) : Click(i % 5, i % 5 < 4));
            var result = AttackComparison.Compare(reference, wrong, 20);
            Assert.True(result.Shown && !result.Passed && result.Short.SequenceEqual(new[] { 0 }), "click 0 cast something other than Acid Splash at the enemy: short");
            // The enemy not under the game's pointer at the press: the click did not target it, so the set is not shown.
            var blind = Open(i => Click(i % 5, i % 5 < 4, pointer: i != 3));
            Assert.True(!AttackComparison.Compare(reference, blind, 20).Shown, "a click without the enemy under the pointer");
        }

        public static void AnActiveReferenceIsNotTheGamesBehaviour()
        {
            var walker = Walker();
            walker[3] = Click(3, true, flight: true);
            var reference = AttackComparison.Build(walker, 5);
            Assert.True(!reference.Complete && reference.Why.Contains("Flight was active"), "Flight active for a walker click: not the game's behaviour");
        }
    }
}
