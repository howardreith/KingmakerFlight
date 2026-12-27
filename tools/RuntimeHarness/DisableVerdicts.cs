using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The verdicts of `s17-disable-open`'s paced real-time order and teleport pin (Codex round 14, R13-F2): a pin that really
    /// existed (the aim in its pinned mode, above the flyer) and was gone while Flight was disabled and after it was enabled
    /// again, both read before the harness clears any input; the paced order's override present before and removed after, the
    /// flyer landed and nothing of the order running after (no movement while disabled, no flight leg, no move command left);
    /// enabled again, a takeoff accepted that reaches the takeoff height; and for the pin, an unpinned cast that succeeds and
    /// arrives at its intended point at the flyer's height then, not the pinned one. Each returns its problems (none: pass).
    /// </summary>
    internal static class DisableVerdicts
    {
        /// <summary>The product's teleport aim state ("name|height|point|range|floor|mode") is in its pinned mode.</summary>
        public static bool Pinned(string state) => (state ?? "").EndsWith("|pinned", StringComparison.Ordinal);

        public sealed class Recovery
        {
            public bool ActiveWhenDisabled, ActiveAfter, TakeoffAccepted;
            public float LandedAfter = -1f, MovedWhileDisabled;
            public float? TakeoffHeight;
        }

        private static void Recovered(Recovery r, List<string> problems)
        {
            if (r.ActiveWhenDisabled) problems.Add("Flight still active when disabled");
            if (r.LandedAfter < 0f) problems.Add("not landed after disabling");
            if (r.MovedWhileDisabled >= .05f) problems.Add("moved while disabled " + r.MovedWhileDisabled);
            if (!r.ActiveAfter) problems.Add("not active after enabling");
            if (!r.TakeoffAccepted || !(r.TakeoffHeight >= .45f)) problems.Add("no working takeoff after enabling");
        }

        private static float Distance(float[] a, float[] b) =>
            a == null || b == null ? float.NaN : (float)Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]));

        /// <summary>How much nearer the order's own point (x, z) the flyer came between two positions (negative: farther).</summary>
        public static float Progress(float[] orderPoint, float[] from, float[] to) => Distance(from, orderPoint) - Distance(to, orderPoint);

        /// <param name="atDisable">Where the flyer was when Flight was disabled; <paramref name="atRest"/> once it had landed;
        /// <paramref name="endDisabled"/> before Flight was enabled again (x, z). The interrupted order is judged by progress toward
        /// its own point, so a game command of its own (the party AI's attack on the opponent, s17-r14a) is not taken for it.</param>
        public static List<string> PacedOrder(Recovery r, float overrideBefore, float overrideAfter, float[] orderPoint, float[] atDisable,
            float[] atRest, float[] endDisabled, int legsAfter, IEnumerable<string> commandsAfter)
        {
            var problems = new List<string>();
            r.MovedWhileDisabled = Math.Max(0f, Progress(orderPoint, atRest, endDisabled));
            Recovered(r, problems);
            if (!(overrideBefore > 0f)) problems.Add("no paced speed override before disabling");
            if (overrideAfter >= 0f) problems.Add("speed override left " + overrideAfter);
            float onward = Progress(orderPoint, atDisable, endDisabled);
            if (!(onward < .3f)) problems.Add("the order ran on after disabling: " + onward + " m nearer its point");
            if (legsAfter != 0) problems.Add("flight legs left " + legsAfter);
            List<string> moves = (commandsAfter ?? Enumerable.Empty<string>()).Where(c => c == "UnitMoveTo" || c == "UnitMoveToProper").ToList();
            if (moves.Count > 0) problems.Add("move commands left: " + string.Join(",", moves));
            return problems;
        }

        public sealed class Cast
        {
            public int Casts;
            public string Result;
            public float Offset = float.NaN, AboveFloor = float.NaN;
            public float? Owned;
        }

        public static List<string> TeleportPin(Recovery r, string atDisable, float pin, string whileDisabled, string afterEnable, float? heightBeforeCast, Cast cast)
        {
            var problems = new List<string>();
            Recovered(r, problems);
            if (!Pinned(atDisable) || !(pin > 2f)) problems.Add("no pin above the flyer when disabled: " + atDisable);
            if (Pinned(whileDisabled)) problems.Add("the pin survived the disable");
            if (Pinned(afterEnable)) problems.Add("a pin after enabling");
            if (!heightBeforeCast.HasValue) problems.Add("not airborne before the cast");
            if (cast == null || cast.Casts != 1 || cast.Result != "Success") problems.Add("the cast did not succeed once");
            else
            {
                float h = heightBeforeCast ?? float.NaN;
                if (!(cast.Offset < .3f)) problems.Add("arrived " + cast.Offset + " m from its point");
                if (!(Math.Abs((cast.Owned ?? float.NaN) - h) < .05f) || !(Math.Abs(cast.AboveFloor - h) < .05f)) problems.Add("not at the flyer's height then");
                if (!(Math.Abs((cast.Owned ?? float.NaN) - pin) > .3f)) problems.Add("arrived at the pinned height");
            }
            return problems;
        }
    }
}
