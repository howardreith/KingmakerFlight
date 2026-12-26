using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One enemy click of the attack repeat cell, as the comparison reads it (no game types, so it is tested offline).</summary>
    public sealed class AttackClick
    {
        public int Direction;

        /// <summary>The click ran with its preconditions met (its turn, its standard action, the enemy out of range).</summary>
        public bool Shown;

        /// <summary>Flight was active when the click was made (the game's reference needs it disabled).</summary>
        public bool FlightActive;

        /// <summary>The game's own hit test found the intended enemy under the pointer before the press.</summary>
        public bool TargetUnderPointer;

        /// <summary>Casts the click began (any spell, any target) and how many of them were the intended spell at the intended enemy
        /// and succeeded.</summary>
        public int Attempts;
        public int IntendedCasts;
    }

    /// <summary>
    /// The second freeze's review, finding 2: the attack repeat comparison skipped absent clicks and directions where the
    /// game's walker did not cast, so one shown row out of twenty (or one of five) could pass with no positive comparison at
    /// all, and a cast of another spell or at another target counted as a cast. Now:
    /// - the reference is the walker with Flight disabled, one shown click per direction, each with the intended enemy under
    ///   the game's pointer; a reference with Flight active, a direction missing, or no cast in any direction (all negative)
    ///   is incomplete, and every comparison against it is not shown;
    /// - a compared set must have every expected click shown with the enemy under the pointer, and at least one click in a
    ///   direction where the walker cast; otherwise it is not shown, with why;
    /// - a click casts only when it cast the intended spell at the intended enemy and the cast succeeded;
    /// - a compared click falls short where the walker cast and it did not.
    /// </summary>
    public static class AttackComparison
    {
        public sealed class Reference
        {
            public bool Complete;
            public string Why;
            public bool[] Casts;
        }

        public sealed class Result
        {
            public bool Shown;
            public string Why;
            public int Positive;
            public List<int> Short = new List<int>();
            public bool Passed => Shown && Short.Count == 0;
        }

        public static bool Cast(AttackClick click) => click.IntendedCasts == 1;

        public static Reference Build(IList<AttackClick> walker, int directions)
        {
            var reference = new Reference { Casts = new bool[directions] };
            for (int d = 0; d < directions; d++)
            {
                var rows = walker.Where(r => r.Direction == d).ToList();
                if (rows.Count != 1 || !rows[0].Shown) return Incomplete(reference, "the walker's click in direction " + d + " was not shown");
                if (rows[0].FlightActive) return Incomplete(reference, "Flight was active for the walker's click in direction " + d);
                if (!rows[0].TargetUnderPointer) return Incomplete(reference, "the enemy was not under the game's pointer for the walker's click in direction " + d);
                reference.Casts[d] = Cast(rows[0]);
            }
            if (!reference.Casts.Any(c => c)) return Incomplete(reference, "the walker cast in no direction (an all-negative control compares nothing)");
            reference.Complete = true;
            return reference;
        }

        private static Reference Incomplete(Reference reference, string why)
        {
            reference.Complete = false;
            reference.Why = why;
            return reference;
        }

        public static Result Compare(Reference reference, IList<AttackClick> clicks, int expected)
        {
            var result = new Result();
            if (!reference.Complete) return NotShown(result, "the reference is incomplete: " + reference.Why);
            if (clicks.Count != expected) return NotShown(result, clicks.Count + " of " + expected + " clicks recorded");
            int missing = clicks.Count(c => !c.Shown);
            if (missing > 0) return NotShown(result, missing + " of " + expected + " clicks not shown");
            int blind = clicks.Count(c => !c.TargetUnderPointer);
            if (blind > 0) return NotShown(result, blind + " of " + expected + " clicks without the enemy under the game's pointer");
            result.Positive = clicks.Count(c => reference.Casts[c.Direction % reference.Casts.Length]);
            if (result.Positive == 0) return NotShown(result, "no click in a direction where the walker cast");
            result.Shown = true;
            for (int i = 0; i < clicks.Count; i++)
                if (reference.Casts[clicks[i].Direction % reference.Casts.Length] && !Cast(clicks[i])) result.Short.Add(i);
            return result;
        }

        private static Result NotShown(Result result, string why)
        {
            result.Shown = false;
            result.Why = why;
            return result;
        }
    }
}
