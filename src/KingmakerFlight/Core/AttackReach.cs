using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Vertical reach of an attack involving a flying unit (Sprint 02, charter M1). Flight keeps the engine's own
    /// mechanics distance (GeometryUtils.MechanicsDistance): horizontal distance while the height difference is at most
    /// 1.5 m, otherwise the larger of the horizontal distance and half the height difference. An attack command may
    /// start only when that distance is within its approach radius (UnitCommand.IsUnitEnoughClose). The same rule
    /// drives approach, engagement and attacks of opportunity, so Flight does not replace it. One AI scoring step,
    /// AiAction.ScorePath, uses the straight-line distance instead; the reach guard corrects that step to the mechanics
    /// distance when Flight holds a participant airborne (see ReachGuard).
    /// <para>
    /// What Flight adds is the refusal. Walking can only reduce the horizontal distance, so when the height difference
    /// alone keeps the target beyond the approach radius from every horizontal position, the attack can never start. The
    /// engine would still walk the attacker underneath: in turn-based combat the command then ends as a success without
    /// an attack, and in real time a player's command waits forever. Flight refuses such an attack before it moves.
    /// The reasoning holds on level ground, where walking cannot change the attacker's own height. On slopes or stairs
    /// it can, which is outside the qualified terrain.
    /// </para>
    /// </summary>
    public static class AttackReach
    {
        /// <summary>The engine's dead band: height differences up to this count as no vertical distance.</summary>
        public const float VerticalDeadBand = 1.5f;

        /// <summary>The smallest mechanics distance any horizontal position can give for this height difference.</summary>
        public static float ClosestMechanicsDistance(float heightDifference)
        {
            float dy = Math.Abs(heightDifference);
            return dy <= VerticalDeadBand ? 0f : dy / 2f;
        }

        /// <summary>
        /// Null when the attack may approach as the engine decides; otherwise why it is refused. A refusal happens only
        /// when Flight holds one of the two units airborne and the height difference alone puts the target beyond the
        /// approach radius. Attacks between grounded units are never refused here.
        /// </summary>
        public static string Refusal(float heightDifference, float approachRadius, bool flightInvolved)
        {
            if (!flightInvolved || float.IsNaN(heightDifference) || float.IsNaN(approachRadius) || float.IsInfinity(approachRadius)) return null;
            float closest = ClosestMechanicsDistance(heightDifference);
            if (!(closest > approachRadius)) return null;
            return "target is beyond vertical reach (height difference " + Math.Abs(heightDifference).ToString("0.##") + " m counts as "
                + closest.ToString("0.##") + " m; reach " + approachRadius.ToString("0.##") + " m)";
        }
    }
}
