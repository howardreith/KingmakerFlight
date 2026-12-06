using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The hover attack's credit is bounded to the issued command's lifetime.</summary>
    public static class HoverChecksTests
    {
        private static AttackSample S(bool started, bool finished, int rules, bool stance = true) =>
            new AttackSample { Started = started, Finished = finished, RulesSoFar = rules, StanceHeld = stance };

        private static List<AttackSample> Swing(int frames)
        {
            var list = new List<AttackSample> { S(false, false, 0) };
            for (int i = 0; i < frames; i++) list.Add(S(true, false, 0));
            return list;
        }

        public static void AStrikeCapturedWhileTheCommandRanIsCredited()
        {
            List<AttackSample> samples = Swing(4);
            samples.Add(S(true, false, 1));
            samples.Add(S(true, true, 1));
            AttackCredit credit = HoverChecks.Attack(samples, 1, 1);
            Assert.True(credit.Credited, "credited: " + credit.Reason);
            Assert.Equal(5, credit.StrikeFrame, "the first frame after the rule");
            Assert.Equal(4, credit.SwingFrames.Count, "the sampled swing frames");
        }

        public static void ARuleSeenOnlyAfterTheCommandFinishedSuppliesNoStrike()
        {
            // The command finished without a rule; a matching rule arrives in the extra second of footage.
            List<AttackSample> samples = Swing(4);
            samples.Add(S(true, true, 0));
            samples.Add(S(true, true, 1));
            AttackCredit credit = HoverChecks.Attack(samples, 0, 1);
            Assert.True(!credit.Credited, "not credited");
            Assert.Equal(-1, credit.StrikeFrame, "no strike frame");
        }

        public static void ALaterRuleInTheWindowIsNotTheIssuedAttacks()
        {
            List<AttackSample> samples = Swing(4);
            samples.Add(S(true, false, 1));
            samples.Add(S(true, true, 2));
            Assert.True(!HoverChecks.Attack(samples, 1, 2).Credited, "a second rule in the window fails");
        }

        public static void TooFewSwingFramesOrABrokenStanceFail()
        {
            List<AttackSample> shortSwing = Swing(2);
            shortSwing.Add(S(true, false, 1));
            Assert.True(!HoverChecks.Attack(shortSwing, 1, 1).Credited, "two swing frames are too few");
            List<AttackSample> broken = Swing(4);
            broken[2].StanceHeld = false;
            broken.Add(S(true, false, 1));
            Assert.True(!HoverChecks.Attack(broken, 1, 1).Credited, "a swing frame without the stance fails");
            List<AttackSample> brokenStrike = Swing(4);
            brokenStrike.Add(S(true, false, 1, false));
            Assert.True(!HoverChecks.Attack(brokenStrike, 1, 1).Credited, "a strike frame without the stance fails");
        }
    }
}
