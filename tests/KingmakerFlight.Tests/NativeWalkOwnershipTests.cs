using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Pro F1 (2026-12-28): the tracked player walk over a course's retirement (FlightAim.RetireCourse's rule).</summary>
    public static class NativeWalkOwnershipTests
    {
        // The arch's sequence, as RetireCourse applies the rule: the walk tracked at its click, the passage's descent retiring
        // the course while adapting that walk, then the Ctrl return replacing it.
        public static void TheDescentForALowPassageKeepsTheWalkAndTheReturnThatReplacesItDropsIt()
        {
            string tracked = "UnitMoveTo#11";
            tracked = NativeWalkOwnership.KeepsOnRetire(adaptingSameWalk: true) ? tracked : null;
            Assert.True(tracked == "UnitMoveTo#11", "the descent adapts the same walk: still the player's for the return to hold");
            tracked = NativeWalkOwnership.KeepsOnRetire(adaptingSameWalk: false) ? tracked : null;
            Assert.True(tracked == null, "the return replaces the walk: no longer tracked");
        }

        public static void AnyCourseThatReplacesTheWalkDropsIt()
        {
            Assert.True(!NativeWalkOwnership.KeepsOnRetire(adaptingSameWalk: false), "a Flight order, a pad order or a Stop's replacement drops it");
            Assert.True(NativeWalkOwnership.KeepsOnRetire(adaptingSameWalk: true), "the passage hold and the walk to an exit keep it");
        }
    }
}
