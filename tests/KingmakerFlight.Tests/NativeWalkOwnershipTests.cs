using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Pro F1 (2026-12-28), Codex R9-F3: the tracked player walk through FlightAim's own transitions (Core.WalkOwnership and
    /// WalkIdentity, which the native adapter calls), with controlled identities for the unit, turn, command list and moves.
    /// The arch's descent is blocked natively after two attempts (s18-p1a, s18-p1b); this is its offline coverage.
    /// </summary>
    public static class NativeWalkOwnershipTests
    {
        private sealed class Walk
        {
            internal readonly object Unit = new object();
            internal readonly object Commands = new object();
            internal readonly WalkIdentity Identity;

            internal Walk(object turn, long flight, object move)
            {
                Identity = new WalkIdentity(turn, flight, Commands) { Move = move };
            }
        }

        private static WalkOwnership<Walk> Ownership() => new WalkOwnership<Walk>(w => w.Unit, w => w.Commands, w => w.Identity.Move);

        // The game's state for the walk: by default the same turn, flight, list and running move, the player's and unfinished.
        private static WalkReading Reading(Walk walk, object turn, long flight, object move = null, bool finished = false, bool present = true,
            bool forced = false, bool ai = false, bool byPlayer = true) =>
            new WalkReading(present, turn, flight, walk.Commands, move ?? walk.Identity.Move, byPlayer, finished, forced, ai);

        // The arch's sequence: the walk tracked at its click; the passage's descent retiring the course while it adapts that
        // walk, which then goes on (resumption: the same move, still current); then the Ctrl return replacing it. Under the
        // former unconditional drop the walk was gone after the descent.
        public static void TheDescentForALowPassageKeepsTheSameWalkThroughResumptionAndTheReturnThatReplacesItDropsIt()
        {
            object turn = new object(), move = new object();
            var walk = new Walk(turn, 7, move);
            var walks = Ownership();
            walks.AfterClick(walk, walk.Identity.Current(Reading(walk, turn, 7)));
            Assert.True(walks.Tracked == walk, "a click's current walk is tracked");
            walks.Retire(walk.Unit, adaptingSameWalk: true);
            walks.Refresh(w => w.Identity.Current(Reading(w, turn, 7)));
            Assert.True(walks.Tracked == walk, "the descent adapts the same walk: still tracked as it goes on, for the return to hold");
            walks.Retire(walk.Unit, adaptingSameWalk: false);
            Assert.True(walks.Tracked == null, "the return replaces the walk: no longer tracked");
        }

        public static void AnotherUnitsRetirementLeavesTheWalkAndARetirementOfItsOwnUnitThatReplacesItDropsIt()
        {
            object turn = new object(), move = new object();
            var walk = new Walk(turn, 7, move);
            var walks = Ownership();
            walks.AfterClick(walk, true);
            walks.Retire(new object(), adaptingSameWalk: false);
            Assert.True(walks.Tracked == walk, "another unit's course is not this walk's replacement");
            walks.Retire(walk.Unit, adaptingSameWalk: false);
            Assert.True(walks.Tracked == null, "a Flight or pad order for the walker replaces it");
        }

        // Invalidation: the game's Stop (the move finishes), landing (the flight ends: its serial reads -1), another turn,
        // another running move, a forced path, an AI command, the unit gone, a newer command on its list, a reset.
        public static void StopLandingAndEveryOtherInvalidationDropTheWalk()
        {
            object turn = new object(), move = new object();
            var cases = new (string name, System.Func<Walk, WalkReading> reading)[]
            {
                ("the game's Stop", w => Reading(w, turn, 7, finished: true)),
                ("landing", w => Reading(w, turn, -1)),
                ("another turn", w => Reading(w, new object(), 7)),
                ("another flight", w => Reading(w, turn, 8)),
                ("another running move", w => Reading(w, turn, 7, move: new object())),
                ("a forced path", w => Reading(w, turn, 7, forced: true)),
                ("an AI command", w => Reading(w, turn, 7, ai: true)),
                ("not the player's", w => Reading(w, turn, 7, byPlayer: false)),
                ("the unit gone", w => Reading(w, turn, 7, present: false)),
            };
            foreach (var c in cases)
            {
                var walk = new Walk(turn, 7, move);
                var walks = Ownership();
                walks.AfterClick(walk, true);
                walks.Refresh(w => w.Identity.Current(Reading(w, turn, 7)));
                Assert.True(walks.Tracked == walk, c.name + ": tracked before");
                walks.Refresh(w => w.Identity.Current(c.reading(w)));
                Assert.True(walks.Tracked == null, c.name + " drops the walk");
            }
            {
                var walk = new Walk(turn, 7, move);
                var walks = Ownership();
                walks.AfterClick(walk, true);
                walks.Command(walk.Commands, move);
                Assert.True(walks.Tracked == walk, "its own move run again is not a newer command");
                walks.Command(new object(), new object());
                Assert.True(walks.Tracked == walk, "another unit's command leaves it");
                walks.Command(walk.Commands, new object());
                Assert.True(walks.Tracked == null, "a newer command on its list drops it");
            }
            {
                var walk = new Walk(turn, 7, move);
                var walks = Ownership();
                walks.AfterClick(walk, true);
                walks.Clear(w => false);
                Assert.True(walks.Tracked == walk, "another unit's flight order ending leaves it");
                walks.Clear(w => w == walk);
                Assert.True(walks.Tracked == null, "its unit's flight order ending drops it");
                walks.AfterClick(walk, true);
                walks.Clear();
                Assert.True(walks.Tracked == null, "a reset drops it");
            }
        }

        public static void AClickWhoseWalkIsNotCurrentTracksNothing()
        {
            object turn = new object();
            var walk = new Walk(turn, 7, null);
            var walks = Ownership();
            walks.AfterClick(walk, walk.Identity.Current(Reading(walk, turn, 7)));
            Assert.True(walks.Tracked == null, "no move after the click: nothing tracked");
        }
    }
}
