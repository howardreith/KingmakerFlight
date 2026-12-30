using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 27 (I3): the shadow decisions replay s27-1's two measured situations (the Soul Eater: Medium, corpulence 0.9, two claws,
    /// a walker) and agree with what the game's own AI chose; a third, hypothetical flying pilot shows the vertical and friendly-fire rules.
    /// </summary>
    public static class AerialShadowTests
    {
        private static ShadowSituation SoulEater(float flyerHeight)
        {
            // s27-1: the creature 7.0 m from the flyer A, the ally B 1.5 m beside A; 30 ft (9.144 m) of move; 1.5 m claws.
            return new ShadowSituation
            {
                Actor = new ShadowBody { Id = "SoulEater", X = 0, Y = 0, Z = 0, Radius = .9f, Hostile = false },
                MoveMetres = 9.144f, Reach = 1.524f, CanFly = false,
                Others =
                {
                    new ShadowBody { Id = "A", X = 9.0f, Y = flyerHeight, Z = 0, Radius = .5f, Hostile = true, Airborne = flyerHeight > 0 },
                    new ShadowBody { Id = "B", X = 9.5f, Y = 0, Z = 1.5f, Radius = .5f, Hostile = true },
                },
            };
        }

        public static void OnTheGroundItApproachesAndAttacksTheNearest()
        {
            ShadowPlan chosen = AerialShadow.Choose(SoulEater(0f));
            Assert.True(chosen.Action == ShadowAction.Attack && chosen.Target == "A", "as observed: approaches and attacks A (" + chosen + ")");
            Assert.True(chosen.Moved > 5f && chosen.Moved < 7.5f, "walks about the observed 7 m into reach");
        }

        public static void WithTheFlyerAtFiveMetresItTurnsToTheGroundedAlly()
        {
            var plans = AerialShadow.Plans(SoulEater(5f));
            ShadowPlan onA = plans.Single(p => p.Target == "A");
            Assert.True(!onA.Legal && onA.Reason.Contains("cannot fly"), "A rejected: out of reach vertically, a walker (" + onA + ")");
            ShadowPlan chosen = AerialShadow.Choose(SoulEater(5f));
            Assert.True(chosen.Action == ShadowAction.Attack && chosen.Target == "B", "as observed: switches to B (" + chosen + ")");
        }

        public static void NothingLegalEndsTheTurn()
        {
            ShadowSituation s = SoulEater(5f);
            s.Others.RemoveAll(o => o.Id == "B");
            ShadowPlan chosen = AerialShadow.Choose(s);
            Assert.True(chosen.Action == ShadowAction.EndTurn, "only an unreachable flyer: the finite fallback (" + chosen + ")");
        }

        public static void AFlyingPilotClimbsWhenItsMoveCoversThePrice()
        {
            ShadowSituation s = SoulEater(5f);
            s.CanFly = true;
            s.Others.RemoveAll(o => o.Id == "B");
            s.Actor.X = 7.5f;
            ShadowPlan chosen = AerialShadow.Choose(s);
            Assert.True(chosen.Action == ShadowAction.ClimbAndAttack && chosen.Target == "A", "climbs to the flyer (" + chosen + ")");
            s.Actor.X = 0f;
            Assert.True(AerialShadow.Choose(s).Action == ShadowAction.EndTurn, "too far to walk and climb this turn: ends the turn");
        }

        public static void AnAreaAttackIsRefusedWithAnAllyInside()
        {
            ShadowSituation s = SoulEater(0f);
            s.AreaRadius = 3.048f;
            s.Others.Add(new ShadowBody { Id = "Imp", X = 9.2f, Y = 0, Z = .5f, Radius = .3f, Hostile = false });
            var area = AerialShadow.Plans(s).Where(p => p.Action == ShadowAction.AreaAttack).ToList();
            Assert.True(area.Count == 2 && area.All(p => !p.Legal && p.Reason.Contains("ally")), "both area plans rejected: an ally inside");
        }
    }
}
