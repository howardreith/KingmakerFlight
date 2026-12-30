using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>One body in a replayed situation: its feet, its corpulence, its side, whether Flight holds it airborne.</summary>
    public struct ShadowBody
    {
        public string Id;
        public float X, Y, Z;
        public float Corpulence;
        public bool Hostile;
        public bool Airborne;
    }

    /// <summary>The acting creature's situation at its turn's start (a decision snapshot, or an explicitly hypothetical one).</summary>
    public sealed class ShadowSituation
    {
        public ShadowBody Actor;
        /// <summary>Movement for this turn, in metres (one move action at the creature's measured speed).</summary>
        public float MoveMetres;
        /// <summary>The equipped attack's range (the weapon's AttackRange, before corpulences).</summary>
        public float WeaponRange;
        /// <summary>Whether this replay lets the actor fly. Only a hypothetical profile: no observed creature is held by Flight.</summary>
        public bool HypotheticalFlyer;
        /// <summary>The flight rates a hypothetical flyer's vertical change is priced at (Flight's own pricing).</summary>
        public FlightRates Rates = FlightRates.Wings;
        /// <summary>
        /// Whether the hypothetical source's takeoff is Flight's Wings takeoff with the pilot off, whose price is the takeoff height
        /// (FlightApi.TryTakeOff charges the altitude through CombatMovement). False: the Fly spell's own takeoff price applies.
        /// </summary>
        public bool WingsTakeoff = true;
        /// <summary>Whether the maneuverability pilot judges the order (its ManeuverCost and checks): not modeled, so refused explicitly.</summary>
        public bool PilotOn;
        /// <summary>The ground under the actor (feet height of its surface). Required for a flyer: altitudes are measured from it.</summary>
        public float ActorGroundY = float.NaN;
        /// <summary>Flight's supported altitudes (FlightDefaults.Limits: the takeoff goes to the minimum, the maximum caps every order).</summary>
        public float MinimumAltitude = 0.5f, MaximumAltitude = 9f;
        /// <summary>The opponent it attacked last turn (null: none): kept on a near tie, as the s27 replays show the game's AI does.</summary>
        public string PreviousTarget;
        public List<ShadowBody> Others = new List<ShadowBody>();
    }

    public enum ShadowAction { Attack, ChangeHeightAndAttack, AreaAttack, EndTurn }

    /// <summary>A plan, legal or rejected, with its score, the travel it needs and the reasons for both.</summary>
    public sealed class ShadowPlan
    {
        public ShadowAction Action;
        public string Target;
        public bool Legal;
        public double Score;
        public float Travel;
        public float PriceMetres;
        public float ToHeight;
        /// <summary>
        /// The altitude to order (above the ground at the approach: the grounded target's own ground, otherwise the actor's). Flight holds
        /// the altitude above the ground under the flyer as it moves, so the feet height at the attack is that ground plus this altitude
        /// (s28-3: a flyer ordered by its spawn ground arrived 0.32 m too high over the party's ground and was refused).
        /// </summary>
        public float ToAltitude;
        public string Reason;

        public override string ToString() => Action + (Target == null ? "" : " " + Target) + (Legal ? " " + Score.ToString("0.00") : " rejected") + ": " + Reason;
    }

    /// <summary>
    /// Sprint 27 (I3): shadow decisions, game-free and never wired into play. For one turn it enumerates a bounded set of plans and
    /// judges them by Flight's player rules (Codex S27 R1-F9): an attack is legal when <see cref="AttackReach.Refusal"/> allows it for
    /// the engine's approach radius (the weapon's range plus both corpulences) and the horizontal walk beyond that radius fits the turn's
    /// move; a hypothetical flyer may first change height, priced by Flight's own rates (<see cref="FlightRates.Ordinary"/>). Plans are
    /// scored by the travel they need (the shorter first). Area attacks are rejected: their effect geometry is not verified (R1-F11).
    /// Ending the turn is the finite fallback. It issues no order, rolls nothing and changes nothing.
    /// </summary>
    public static class AerialShadow
    {
        /// <summary>The score kept for last turn's opponent: breaks a near tie (half a metre of travel), never a real difference.</summary>
        public const double Persistence = 0.5;

        /// <summary>
        /// How far inside Flight's vertical reach a height change aims (Sprint 28): s28-2 aimed exactly at the boundary (4.02 m of height
        /// counts 2.0096 m against a 2.0096 m approach) and the attack that followed was refused by the reach guard.
        /// </summary>
        public const float ReachMargin = 0.1f;

        private static float Horizontal(ShadowBody a, ShadowBody b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        public static List<ShadowPlan> Plans(ShadowSituation s, bool considerArea = false)
        {
            var plans = new List<ShadowPlan>();
            foreach (ShadowBody target in s.Others.Where(o => o.Hostile))
            {
                float approach = s.WeaponRange + s.Actor.Corpulence + target.Corpulence;
                float gap = Math.Abs(target.Y - s.Actor.Y);
                bool involved = target.Airborne || s.Actor.Airborne || s.HypotheticalFlyer;
                float travel = Math.Max(0f, Horizontal(s.Actor, target) - approach);
                string refusal = AttackReach.Refusal(gap, approach, involved);
                if (refusal == null)
                {
                    bool ok = travel <= s.MoveMetres;
                    double keep = target.Id == s.PreviousTarget ? Persistence : 0;
                    plans.Add(new ShadowPlan { Action = ShadowAction.Attack, Target = target.Id, Legal = ok, Travel = travel, PriceMetres = travel, Score = ok ? 100 - travel + keep : 0,
                        Reason = ok ? (travel > 0 ? "walks " + travel.ToString("0.00") + " m into reach" : "already in reach") : "out of this turn's move" });
                    continue;
                }
                if (!s.HypotheticalFlyer)
                {
                    plans.Add(new ShadowPlan { Action = ShadowAction.Attack, Target = target.Id, Legal = false, Travel = travel, Reason = "refused by Flight's reach rule: " + refusal });
                    continue;
                }
                // A hypothetical flyer changes height only until Flight's reach rule allows the attack (the height difference counts
                // half above the dead band, so twice the approach radius suffices), priced by Flight's rates. From the ground, the Wings'
                // takeoff costs its height (FlightApi.TryTakeOff charges the altitude), then the route; the Fly spell's takeoff and the
                // pilot's maneuver costs are not modeled and are refused explicitly (Codex S27 R3, R1-F9).
                if (s.PilotOn || !s.Actor.Airborne && !s.WingsTakeoff)
                {
                    plans.Add(new ShadowPlan { Action = ShadowAction.ChangeHeightAndAttack, Target = target.Id, Legal = false, Travel = travel,
                        Reason = s.PilotOn ? "the pilot's maneuver cost is not modeled" : "the Fly spell's takeoff price is not modeled" });
                    continue;
                }
                float ground = s.Actor.Airborne ? s.ActorGroundY : s.Actor.Y;
                if (float.IsNaN(ground))
                {
                    plans.Add(new ShadowPlan { Action = ShadowAction.ChangeHeightAndAttack, Target = target.Id, Legal = false, Travel = travel, Reason = "the ground under the flyer is unknown" });
                    continue;
                }
                float allowed = Math.Max(AttackReach.VerticalDeadBand, 2f * (approach - ReachMargin));
                // The altitude is held above the ground under the flyer, so it is planned over the ground at the approach: a grounded
                // target's own; the actor's when the target is airborne (its ground is not in the snapshot). Never below the minimum
                // hover (a higher height is only closer to a target above); never above the maximum.
                float approachGround = target.Airborne ? ground : target.Y;
                float to = Math.Max(target.Y > s.Actor.Y ? target.Y - allowed : target.Y + allowed, approachGround + s.MinimumAltitude);
                float toAltitude = to - approachGround;
                float fromAltitude = s.Actor.Airborne ? s.Actor.Y - ground : 0f;
                if (toAltitude > s.MaximumAltitude + 1e-4f)
                {
                    plans.Add(new ShadowPlan { Action = ShadowAction.ChangeHeightAndAttack, Target = target.Id, Legal = false, Travel = travel, Reason = "the height needed is above the maximum altitude" });
                    continue;
                }
                // Flight charges the change of altitude. From the ground: the takeoff to the minimum hover is charged its height
                // (TryTakeOff), the rest of the climb at the source's rate (TrySetAltitude), then the route. Airborne: the route and the
                // altitude change at the source's rates.
                float price = s.Actor.Airborne ? s.Rates.Ordinary(travel, fromAltitude, toAltitude)
                    : s.MinimumAltitude + s.Rates.Ordinary(travel, s.MinimumAltitude, toAltitude);
                bool fits = price <= s.MoveMetres;
                plans.Add(new ShadowPlan { Action = ShadowAction.ChangeHeightAndAttack, Target = target.Id, Legal = fits, Travel = travel, PriceMetres = price, ToHeight = to, ToAltitude = toAltitude,
                    Score = fits ? 100 - price : 0, Reason = fits ? "changes height to " + to.ToString("0.00") + " m, priced " + price.ToString("0.00") + " m" : "the priced move (" + price.ToString("0.00") + " m) exceeds this turn's" });
            }
            if (considerArea)
                foreach (ShadowBody target in s.Others.Where(o => o.Hostile))
                    plans.Add(new ShadowPlan { Action = ShadowAction.AreaAttack, Target = target.Id, Legal = false, Reason = "the effect's geometry, range and allies in its volume are not verified" });
            plans.Add(new ShadowPlan { Action = ShadowAction.EndTurn, Legal = true, Score = 0, Reason = "the finite fallback" });
            return plans;
        }

        /// <summary>The best legal plan; ties go to the earlier plan (the opponent order given), then to ending the turn.</summary>
        public static ShadowPlan Choose(ShadowSituation s, bool considerArea = false) => Plans(s, considerArea).Where(p => p.Legal).OrderByDescending(p => p.Score).First();
    }
}
