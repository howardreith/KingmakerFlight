using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>One body in a replayed situation: where it stands (its feet), its radius, its side, whether it is airborne.</summary>
    public struct ShadowBody
    {
        public string Id;
        public float X, Y, Z;
        public float Radius;
        public bool Hostile;
        public bool Airborne;
    }

    /// <summary>The acting creature's situation for one turn.</summary>
    public sealed class ShadowSituation
    {
        public ShadowBody Actor;
        /// <summary>Movement left this turn, in metres (one move action at the creature's speed).</summary>
        public float MoveMetres;
        /// <summary>Its melee reach beyond its own radius, in metres.</summary>
        public float Reach;
        /// <summary>Whether it can fly (only then may it climb or descend).</summary>
        public bool CanFly;
        /// <summary>An area attack's radius around a target (0: none), for the friendly-fire rule.</summary>
        public float AreaRadius;
        public List<ShadowBody> Others = new List<ShadowBody>();
    }

    public enum ShadowAction { Attack, ClimbAndAttack, DescendAndAttack, AreaAttack, EndTurn }

    /// <summary>A plan, legal or rejected, with its score and the reasons for both.</summary>
    public sealed class ShadowPlan
    {
        public ShadowAction Action;
        public string Target;
        public bool Legal;
        public double Score;
        public float Moved;
        public float Vertical;
        public string Reason;

        public override string ToString() => Action + (Target == null ? "" : " " + Target) + (Legal ? " " + Score.ToString("0.00") : " rejected") + ": " + Reason;
    }

    /// <summary>
    /// Sprint 27 (I3): shadow decisions, game-free and never wired into play. For one turn of a creature it enumerates a bounded set
    /// of plans (attack each opponent after the walk it needs, climb or descend first when it flies, an area attack, end the turn),
    /// rejects the illegal ones with the reason, scores the rest (closer and already in reach first; a vertical change costs twice its
    /// height up, half down, as Flight's pricing does; an area attack is refused with an ally inside), and chooses the best, ending the
    /// turn when nothing is legal (a finite fallback). It issues no order, rolls nothing and changes nothing.
    /// </summary>
    public static class AerialShadow
    {
        private static float Horizontal(ShadowBody a, ShadowBody b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        public static List<ShadowPlan> Plans(ShadowSituation s)
        {
            var plans = new List<ShadowPlan>();
            foreach (ShadowBody target in s.Others.Where(o => o.Hostile))
            {
                float across = Math.Max(0f, Horizontal(s.Actor, target) - s.Actor.Radius - target.Radius - s.Reach);
                float gap = Math.Abs(target.Y - s.Actor.Y);
                float verticalReach = s.Reach + 1f; // a body's own height lets it strike that far up or down
                float climb = Math.Max(0f, gap - verticalReach);
                if (climb <= 0f)
                {
                    bool ok = across <= s.MoveMetres;
                    plans.Add(new ShadowPlan
                    {
                        Action = ShadowAction.Attack, Target = target.Id, Legal = ok, Moved = across, Score = ok ? 10 - across : 0,
                        Reason = ok ? (across > 0 ? "walks " + across.ToString("0.0") + " m into reach" : "already in reach") : "out of this turn's move",
                    });
                }
                else if (!s.CanFly)
                {
                    plans.Add(new ShadowPlan { Action = ShadowAction.Attack, Target = target.Id, Legal = false, Vertical = climb,
                        Reason = "out of reach vertically (" + gap.ToString("0.0") + " m) and it cannot fly" });
                }
                else
                {
                    bool up = target.Y > s.Actor.Y;
                    float cost = across + (up ? 2f * climb : climb / 2f);
                    bool ok = cost <= s.MoveMetres;
                    plans.Add(new ShadowPlan
                    {
                        Action = up ? ShadowAction.ClimbAndAttack : ShadowAction.DescendAndAttack, Target = target.Id, Legal = ok, Moved = across, Vertical = climb,
                        Score = ok ? 10 - cost : 0, Reason = ok ? (up ? "climbs " : "descends ") + climb.ToString("0.0") + " m, priced " + cost.ToString("0.0") + " m" : "the vertical change costs more than this turn's move",
                    });
                }
            }
            if (s.AreaRadius > 0f)
            {
                foreach (ShadowBody target in s.Others.Where(o => o.Hostile))
                {
                    bool friendly = s.Others.Any(o => !o.Hostile && Math.Sqrt(Math.Pow(o.X - target.X, 2) + Math.Pow(o.Y - target.Y, 2) + Math.Pow(o.Z - target.Z, 2)) <= s.AreaRadius + o.Radius);
                    int caught = s.Others.Count(o => o.Hostile && Math.Sqrt(Math.Pow(o.X - target.X, 2) + Math.Pow(o.Y - target.Y, 2) + Math.Pow(o.Z - target.Z, 2)) <= s.AreaRadius + o.Radius);
                    plans.Add(new ShadowPlan { Action = ShadowAction.AreaAttack, Target = target.Id, Legal = !friendly, Score = friendly ? 0 : 8 + caught,
                        Reason = friendly ? "an ally inside the area" : caught + " opponent(s) inside the area" });
                }
            }
            plans.Add(new ShadowPlan { Action = ShadowAction.EndTurn, Legal = true, Score = 0, Reason = "the finite fallback" });
            return plans;
        }

        /// <summary>The best legal plan; ties go to the earlier plan (the opponent order given), then to ending the turn.</summary>
        public static ShadowPlan Choose(ShadowSituation s) => Plans(s).Where(p => p.Legal).OrderByDescending(p => p.Score).First();
    }
}
