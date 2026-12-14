using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// The height of a combined order along its route (Sprint 08): one continuous flight that gains or loses height as it
    /// goes, instead of a climb first and the move after it, or the move first and the change on arrival.
    /// <para>
    /// For a route of horizontal length <c>H</c> over its reference surface, <c>p = clamp(s / H, 0, 1)</c> and the mechanical
    /// altitude is <c>start + p × (target − start)</c>, where <c>s</c> is the confirmed progress along the route's original
    /// horizontal pieces, progress on the active piece included. The same route definition (the approved route, piece for
    /// piece) is flown and priced. Progress comes only from the flyer's own movement: each observation may add at most
    /// the distance the flyer actually moved since the last one, only along the active piece and never beyond its end, and
    /// it never goes back (a knockback, a pause, a queued or blocked command, a restart of a leg or a long frame adds
    /// nothing it did not fly). The altitude is the mechanical one the flight controller owns: it is measured above the
    /// flyer's reference surface, not as a world elevation, and no floor is inferred from a navigation lookup.
    /// </para>
    /// </summary>
    public sealed class Trajectory
    {
        private readonly float[] cumulative;
        private readonly RoutePoint[] points;
        private float lastX, lastZ;
        private bool observed;

        // Where the flyer was at the last observation, whatever was credited (the anchor above may be held behind it).
        private float seenX, seenZ;

        // The altitude climbs (or descends) linearly from (baseProgress, baseAltitude) towards the target, at baseSlope metres
        // of height per metre of route: (0, start) at the route's own slope unless a held Wings press re-based it (Rebase).
        private float baseProgress, baseAltitude, baseSlope;

        /// <param name="route">The approved route (world points, its first the flyer's own ground point); Y is ignored.</param>
        public Trajectory(IList<RoutePoint> route, float startAltitude, float targetAltitude)
        {
            points = route == null ? new RoutePoint[0] : new List<RoutePoint>(route).ToArray();
            cumulative = new float[Math.Max(1, points.Length)];
            for (int i = 1; i < points.Length; i++) cumulative[i] = cumulative[i - 1] + Horizontal(points[i - 1], points[i]);
            HorizontalMetres = points.Length < 2 ? 0f : cumulative[points.Length - 1];
            StartAltitude = startAltitude;
            TargetAltitude = targetAltitude;
            baseAltitude = startAltitude;
            baseSlope = HorizontalMetres > 0f ? Math.Abs(targetAltitude - startAltitude) / HorizontalMetres : 0f;
        }

        /// <summary>
        /// The steepest climb or descent a released press may resume at (metres of height per metre of route), unless the
        /// order's own slope is steeper: as steep as the steep combined orders the planner approves (2 m forward, 4 m up).
        /// </summary>
        public const float MaxReleaseSlope = 2f;

        /// <summary>The route's horizontal length H (metres).</summary>
        public float HorizontalMetres { get; }

        public float StartAltitude { get; }

        public float TargetAltitude { get; }

        /// <summary>The confirmed progress s along the route (metres, 0 to H).</summary>
        public float ProgressMetres { get; private set; }

        /// <summary>The fraction p of the route flown (0 to 1; 1 for a route with no horizontal length).</summary>
        public float Fraction => HorizontalMetres > 0f ? Clamp01(ProgressMetres / HorizontalMetres) : 1f;

        /// <summary>
        /// The fraction of the order's height change made so far: (altitude − start) / (target − start), or p when the order
        /// changes no height. It equals p unless a held Wings press re-based the trajectory; after that it follows the height
        /// actually being made, so the extra charged by it is never ahead of the height (integration of S08 B and C).
        /// </summary>
        public float ChangeFraction => Math.Abs(TargetAltitude - StartAltitude) < 1e-5f ? Fraction : Clamp01((Altitude - StartAltitude) / (TargetAltitude - StartAltitude));

        /// <summary>The altitude the trajectory has reached: start + p × (target − start), or from the re-based point after a held press.</summary>
        public float Altitude => AltitudeAt(ProgressMetres);

        /// <summary>The route's points (as approved).</summary>
        public int PointCount => points.Length;

        /// <summary>The distance along the route at which point <paramref name="index"/> lies (metres).</summary>
        public float AlongAt(int index) => points.Length == 0 ? 0f : cumulative[Math.Max(0, Math.Min(points.Length - 1, index))];

        /// <summary>
        /// The altitude at a given progress along the route: start + p × (target − start); after a held press was released
        /// (<see cref="Rebase"/>), the height held at that point, then linearly to the target at the route's end.
        /// </summary>
        public float AltitudeAt(float progressMetres)
        {
            // A route with no horizontal length (never re-based) is at its target.
            if (HorizontalMetres <= 1e-5f) return TargetAltitude;
            float flown = Math.Max(0f, Math.Min(progressMetres, HorizontalMetres) - baseProgress);
            float change = Math.Min(Math.Abs(TargetAltitude - baseAltitude), baseSlope * flown);
            return baseAltitude + Math.Sign(TargetAltitude - baseAltitude) * change;
        }

        /// <summary>
        /// A press on the Wings action held the height while the flyer flew on: from where it is now (the progress
        /// confirmed), the trajectory continues from <paramref name="heldAltitude"/>, the altitude actually held, and makes the
        /// rest of the change over the rest of the route, so the release never jumps to the height the distance flown would
        /// have earned (independent review of S08-B on DESKTOP). The resumed slope is at most <see cref="MaxReleaseSlope"/>
        /// (or the order's own slope, if steeper): a release too late to make the rest at that slope ends short of the
        /// target, and a release at the route's end keeps the height held, the arrival correction aside.
        /// </summary>
        public void Rebase(float heldAltitude)
        {
            baseProgress = Math.Min(ProgressMetres, HorizontalMetres);
            baseAltitude = heldAltitude;
            float rest = HorizontalMetres - baseProgress;
            float own = HorizontalMetres > 0f ? Math.Abs(TargetAltitude - StartAltitude) / HorizontalMetres : 0f;
            float needed = rest > 1e-5f ? Math.Abs(TargetAltitude - heldAltitude) / rest : float.PositiveInfinity;
            baseSlope = Math.Min(needed, Math.Max(own, MaxReleaseSlope));
        }

        /// <summary>
        /// Whether the flyer's position is one plausible step of its own movement from where it was at the last observation
        /// (not from a held anchor): no more than <paramref name="maxMetres"/> away; always true before the first observation.
        /// A larger jump is a displacement (a teleport, a shove while it stood still), never its own movement, whatever the
        /// engine reports for its move (independent review of S08-B on DESKTOP: a blocked flyer moved into the end of its
        /// route once earned the rest of the climb); record it with <see cref="Displaced"/>.
        /// </summary>
        public bool PlausibleStep(float x, float z, float maxMetres)
        {
            if (!observed) return true;
            float dx = x - seenX, dz = z - seenZ;
            return dx * dx + dz * dz <= maxMetres * maxMetres;
        }

        /// <summary>
        /// The flyer was displaced to (<paramref name="x"/>, <paramref name="z"/>) while flying the piece that ends at
        /// <paramref name="pieceEnd"/>: nothing is credited, the next movement counts from there (a held anchor is dropped, so
        /// the jump is never counted as the move's last step), and the distance the displacement carried it forward along
        /// the piece is remembered as excluded (<see cref="ExcludedMetres"/>), so the arrival never completes it either
        /// (independent review of S08-B on DESKTOP: a 12 cm shift excluded during a block came back at the arrival).
        /// </summary>
        public void Displaced(int pieceEnd, float x, float z)
        {
            if (observed && points.Length >= 2 && pieceEnd >= 1 && pieceEnd < points.Length)
                ExcludedMetres += Math.Max(0f, AlongPiece(pieceEnd, x, z) - AlongPiece(pieceEnd, seenX, seenZ));
            lastX = seenX = x;
            lastZ = seenZ = z;
            observed = true;
        }

        /// <summary>The distance along the route that displacements carried the flyer forward (metres): never credited.</summary>
        public float ExcludedMetres { get; private set; }

        /// <summary>Where the route's credited distance ends: its length less what displacements carried the flyer (metres).</summary>
        public float CreditableMetres => Math.Max(0f, HorizontalMetres - ExcludedMetres);

        /// <summary>
        /// The height the order completes at: its target, or, after a displacement was excluded, the height the creditable
        /// distance earns (the target less the excluded distance's share).
        /// </summary>
        public float CompletionTarget => ExcludedMetres > 1e-5f ? AltitudeAt(CreditableMetres) : TargetAltitude;

        /// <summary>
        /// The arrival completes the route's credited distance when what is left of it is within <paramref name="radiusMetres"/>:
        /// the physical shortfall and any genuine unwritten step, never the excluded distance. Returns the progress added.
        /// </summary>
        public float CompleteRoute(float radiusMetres)
        {
            float end = CreditableMetres;
            float added = Math.Max(0f, Math.Min(end - ProgressMetres, radiusMetres));
            ProgressMetres = Math.Min(end, ProgressMetres + added);
            return added;
        }

        // The distance along the route of a point's projection on the piece ending at pieceEnd (clamped to the piece).
        private float AlongPiece(int pieceEnd, float x, float z)
        {
            RoutePoint a = points[pieceEnd - 1], b = points[pieceEnd];
            float length = Horizontal(a, b);
            if (length <= 1e-5f) return cumulative[pieceEnd - 1];
            float t = ((x - a.X) * (b.X - a.X) + (z - a.Z) * (b.Z - a.Z)) / (length * length);
            return cumulative[pieceEnd - 1] + Clamp01(t) * length;
        }

        /// <summary>
        /// The height change the arrival actually makes, from the altitude the flyer holds
        /// (<paramref name="heldAltitude"/>) to the <see cref="CompletionTarget"/>, or null: made only when it is at most the largest correction
        /// (25 cm) and no more than the trajectory's own slope (the order's, or a released press's resumed slope) over
        /// <paramref name="allowanceMetres"/> of its route (the arrival radius, any corner shortfall, and one step whose height
        /// is earned but not yet written). A bigger shortfall (a write that did not happen, a press held to the end) is never
        /// made up at once on arrival (independent review of S08-B on DESKTOP: the trajectory and the flyer were bounded apart,
        /// and a 40 cm write passed; a reachable resumed climb was measured at the order's shallower slope and refused).
        /// </summary>
        public float? ArrivalCorrection(float heldAltitude, float allowanceMetres)
        {
            float change = CompletionTarget - heldAltitude;
            if (Math.Abs(change) > MaxFinalCorrectionMetres + 0.001f) return null;
            float distance = baseSlope < 1e-5f ? 0f : Math.Abs(change) / baseSlope;
            return distance <= Math.Max(0f, allowanceMetres) + 0.001f ? change : (float?)null;
        }

        /// <summary>
        /// One observation of the flyer's horizontal position while it flies the piece that ends at route point
        /// <paramref name="pieceEnd"/> (1 for the first piece). The progress grows to the flyer's projection on that piece,
        /// clamped to the piece, by no more than the horizontal distance the flyer moved since the previous observation
        /// (the first observation moves nothing), and never decreases. <paramref name="ownMovement"/> false (the flyer's own
        /// move is not what moved it: not started, queued, paused, displaced) records the position and adds nothing.
        /// <paramref name="holdAnchor"/> (with <paramref name="ownMovement"/> false): the flyer's own move is running but its
        /// movement is not confirmed yet in this frame (the engine's movement time has not grown yet); nothing is added and
        /// the last position is kept, so the distance is counted once it is confirmed. Returns the progress added (metres).
        /// </summary>
        public float Observe(int pieceEnd, float x, float z, bool ownMovement, bool holdAnchor = false)
        {
            seenX = x;
            seenZ = z;
            if (!ownMovement && holdAnchor && observed) return 0f;
            float dx = observed ? x - lastX : 0f, dz = observed ? z - lastZ : 0f;
            lastX = x;
            lastZ = z;
            observed = true;
            if (!ownMovement || points.Length < 2 || pieceEnd < 1 || pieceEnd >= points.Length) return 0f;
            RoutePoint a = points[pieceEnd - 1], b = points[pieceEnd];
            float length = Horizontal(a, b);
            // Only the movement along the active piece counts (independent review: sideways or backward motion after an
            // excluded displacement earns nothing).
            float moved = length > 1e-5f ? Math.Max(0f, (dx * (b.X - a.X) + dz * (b.Z - a.Z)) / length) : 0f;
            float along = cumulative[pieceEnd - 1];
            if (length > 1e-5f)
            {
                float t = ((x - a.X) * (b.X - a.X) + (z - a.Z) * (b.Z - a.Z)) / (length * length);
                along += Clamp01(t) * length;
            }

            // On this piece only: progress already past it (a later piece) is kept, and none is taken from a later one. A
            // corner reached a little short (within the arrival radius) is credited back as the flyer moves on, at most as
            // much again as it moves (review round 2: shortfalls at several corners added up and denied the final height;
            // crediting them at the corner moved the height while the flyer stood still).
            float target = Math.Min(along, cumulative[pieceEnd]);
            float catchUp = Math.Min(cornerCredit, moved);
            float added = Math.Max(0f, Math.Min(target - ProgressMetres, moved + catchUp));
            cornerCredit = Math.Max(0f, cornerCredit - Math.Max(0f, added - moved));
            ProgressMetres = Math.Min(HorizontalMetres, ProgressMetres + added);
            return added;
        }

        /// <summary>
        /// The piece ending at <paramref name="pieceEnd"/> was reached by the flyer's own move within the arrival radius, and
        /// the flight goes on to the next piece: what it fell short of the corner (at most the radius) is credited back
        /// gradually as it moves on, never at once.
        /// </summary>
        /// <remarks>
        /// The credit is the flyer's real distance from the corner (<paramref name="x"/>, <paramref name="z"/>), never more
        /// than the radius or the progress missing (review round 3: progress withheld for a displacement is not a corner
        /// shortfall and is not given back).
        /// </remarks>
        public void CornerReached(int pieceEnd, float radiusMetres, float x, float z)
        {
            if (points.Length < 2 || pieceEnd < 1 || pieceEnd >= points.Length) return;
            RoutePoint corner = points[pieceEnd];
            float distance = (float)Math.Sqrt((x - corner.X) * (x - corner.X) + (z - corner.Z) * (z - corner.Z));
            cornerCredit += Math.Max(0f, Math.Min(Math.Min(cumulative[pieceEnd] - ProgressMetres, radiusMetres), distance));
        }

        private float cornerCredit;

        /// <summary>Corner shortfalls not yet credited back (metres).</summary>
        public float CornerCredit => cornerCredit;

        /// <summary>
        /// The piece ending at <paramref name="pieceEnd"/> was completed by the flyer's own move (it arrived at that route
        /// point within the arrival radius): the progress is brought to that point, by no more than
        /// <paramref name="radiusMetres"/> beyond what was observed. Returns the progress added (metres).
        /// </summary>
        public float CompletePiece(int pieceEnd, float radiusMetres)
        {
            if (points.Length < 2 || pieceEnd < 1 || pieceEnd >= points.Length) return 0f;
            float end = cumulative[pieceEnd];
            float added = Math.Max(0f, Math.Min(end - ProgressMetres, radiusMetres));
            ProgressMetres = Math.Min(HorizontalMetres, ProgressMetres + added);
            return added;
        }

        /// <summary>
        /// The height change still to make when the move has ended at its destination: the target less the altitude
        /// reached. It is made only when it is no more than the progress bound allows (<paramref name="boundMetres"/>, the
        /// vertical share of the horizontal distance not yet confirmed, plus a millimetre); otherwise null (the order ends
        /// at the height reached).
        /// </summary>
        public float? FinalCorrection(float boundMetres)
        {
            float remaining = TargetAltitude - Altitude;
            return Math.Abs(remaining) <= boundMetres + 0.001f ? remaining : (float?)null;
        }

        /// <summary>
        /// The bound on the final correction: the vertical share of <paramref name="unconfirmedHorizontalMetres"/> (the
        /// distance between the confirmed progress and the destination, at most the arrival radius), never more than
        /// <see cref="MaxFinalCorrectionMetres"/>.
        /// </summary>
        public float CorrectionBound(float unconfirmedHorizontalMetres)
        {
            if (HorizontalMetres <= 0f) return 0f;
            float share = Math.Abs(TargetAltitude - baseAltitude) * Math.Max(0f, unconfirmedHorizontalMetres) / Math.Max(1e-5f, HorizontalMetres - baseProgress);
            return Math.Min(share, MaxFinalCorrectionMetres);
        }

        /// <summary>The largest height correction made on arrival, however short and steep the route (metres).</summary>
        public const float MaxFinalCorrectionMetres = 0.25f;

        /// <summary>The arrival radius: a move that ended within this of its point arrived (as Sprint 06).</summary>
        public const float ArrivalRadiusMetres = 0.15f;

        /// <summary>Height writes smaller than this are not made (one millimetre: placement resolution).</summary>
        public const float WriteStepMetres = 0.001f;

        private static float Horizontal(RoutePoint a, RoutePoint b) => (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
