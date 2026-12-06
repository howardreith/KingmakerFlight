using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One captured frame of the hover attack clip, as the scenario tagged it.</summary>
    public sealed class AttackSample
    {
        /// <summary>The issued attack command had started when the frame was captured.</summary>
        public bool Started;

        /// <summary>The issued attack command had finished when the frame was captured.</summary>
        public bool Finished;

        /// <summary>The flyer's attack rules against the target recorded since the command was issued.</summary>
        public int RulesSoFar;

        /// <summary>The frame shows the stance (valid sample, 0.5 m, bent knees, trailing feet, feet clear).</summary>
        public bool StanceHeld;
    }

    /// <summary>Which attack frames are credited to the issued command, and whether the attack passes.</summary>
    public sealed class AttackCredit
    {
        public readonly List<int> SwingFrames = new List<int>();
        public int StrikeFrame = -1;
        public bool Credited;
        public string Reason;
    }

    /// <summary>The hover scenario's attack credit, as a pure rule (offline tests cover it).</summary>
    public static class HoverChecks
    {
        /// <summary>
        /// Credit is bounded to the issued command's lifetime (Pro rereview of ba35ea8). The sampled swing frames are those
        /// captured after the command started and before its rule fired, while it was still running; the strike frame is
        /// the first frame captured after the rule fired, still before the command finished. A rule seen only after the
        /// command finished (in the extra second of footage) supplies no strike. The attack passes when exactly one attack
        /// rule was recorded by the time the command finished and in the whole window, at least three swing frames were
        /// sampled, and every credited frame shows the stance.
        /// </summary>
        public static AttackCredit Attack(IList<AttackSample> samples, int rulesWhenFinished, int rulesInWindow, int minimumSwingFrames = 3)
        {
            var credit = new AttackCredit();
            for (int i = 0; i < samples.Count; i++)
            {
                AttackSample s = samples[i];
                if (!s.Started || s.Finished) continue;
                if (s.RulesSoFar == 0) credit.SwingFrames.Add(i);
                else if (credit.StrikeFrame < 0) credit.StrikeFrame = i;
            }

            if (rulesWhenFinished != 1) credit.Reason = "rules recorded by the command's end: " + rulesWhenFinished;
            else if (rulesInWindow != 1) credit.Reason = "attack rules in the whole window: " + rulesInWindow;
            else if (credit.SwingFrames.Count < minimumSwingFrames) credit.Reason = "sampled swing frames: " + credit.SwingFrames.Count;
            else if (credit.StrikeFrame < 0) credit.Reason = "no frame captured after the rule while the command ran";
            else
            {
                foreach (int i in credit.SwingFrames)
                    if (!samples[i].StanceHeld) { credit.Reason = "the stance broke on swing frame " + i; return credit; }
                if (!samples[credit.StrikeFrame].StanceHeld) { credit.Reason = "the stance broke on the strike frame"; return credit; }
                credit.Credited = true;
            }

            return credit;
        }
    }
}
