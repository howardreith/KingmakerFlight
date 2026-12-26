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
