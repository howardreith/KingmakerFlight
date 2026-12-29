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
        /// <param name="reachByMetres">
        /// Sprint 16 (owner item 9): the height change is completed this far along the route and held from there, so a flyer
        /// is already low before a low passage; the whole route by default. The change stays monotonic, so what it earns and
        /// what is charged for it are unchanged.
        /// </param>
        public Trajectory(IList<RoutePoint> route, float startAltitude, float targetAltitude, float reachByMetres = float.PositiveInfinity)
        {
            points = route == null ? new RoutePoint[0] : new List<RoutePoint>(route).ToArray();
            cumulative = new float[Math.Max(1, points.Length)];
            for (int i = 1; i < points.Length; i++) cumulative[i] = cumulative[i - 1] + Horizontal(points[i - 1], points[i]);
            HorizontalMetres = points.Length < 2 ? 0f : cumulative[points.Length - 1];
            StartAltitude = startAltitude;
            TargetAltitude = targetAltitude;
            baseAltitude = startAltitude;
            ReachByMetres = Math.Min(HorizontalMetres, Math.Max(0.01f, float.IsNaN(reachByMetres) ? HorizontalMetres : reachByMetres));
            baseSlope = HorizontalMetres > 0f ? Math.Abs(targetAltitude - startAltitude) / ReachByMetres : 0f;
        }

        /// <summary>How far along the route the height change is complete (the route's length unless planned earlier).</summary>
        public float ReachByMetres { get; }

        /// <summary>
        /// The steepest climb or descent a released press may resume at (metres of height per metre of route), unless the
        /// order's own slope is steeper: as steep as the steep combined orders the planner approves (2 m forward, 4 m up).
        /// </summary>
        public const float MaxReleaseSlope = 2f;

        /// <summary>The route's horizontal length H (metres).</summary>
        public float HorizontalMetres { get; }

        public float StartAltitude { get; }

        public float TargetAltitude { get; }

        /// <summary>Travel credited by Observe, excluding endpoint completion used only for altitude.</summary>
        public float ConfirmedMetres { get; private set; }
        public float ConfirmedFraction => HorizontalMetres > 0f ? Clamp01(ConfirmedMetres / HorizontalMetres) : 0f;

        /// <summary>The fraction of the approved height change actually written during the order.</summary>
        public float WrittenChangeFraction { get; private set; }

        // A newer height instruction ends this order's vertical work. Its native walk still owns
        // the remaining horizontal travel and continues through the same movement guards.
        public bool ControlsHeight { get; private set; } = true;

        public void EndHeightControl() => ControlsHeight = false;

        public void RecordWrittenAltitude(float altitude)
        {
            if (ControlsHeight) WrittenChangeFraction = ChangeFractionAt(altitude);
        }

        /// <summary>Progress used for altitude, including any bounded completion at arrival.</summary>
        public float ProgressMetres { get; private set; }

        /// <summary>The fraction p of the route flown (0 to 1; 1 for a route with no horizontal length).</summary>
        public float Fraction => HorizontalMetres > 0f ? Clamp01(ProgressMetres / HorizontalMetres) : 1f;

        /// <summary>
        /// The fraction of the order's height change made so far: (altitude − start) / (target − start), or p when the order
        /// changes no height. It equals p unless a held Wings press re-based the trajectory; after that it follows the height
        /// actually being made, so the extra charged by it is never ahead of the height (integration of S08 B and C).
        /// </summary>
        public float ChangeFraction => ChangeFractionAt(Altitude);

        /// <summary>
        /// The fraction of the order's height change that <paramref name="altitude"/> represents: (altitude − start) /
        /// (target − start), clamped to 0 to 1, or p when the order changes no height (the extra charged for the height
        /// actually written; owner amendment of 2026-12-14, F1).
        /// </summary>
        public float ChangeFractionAt(float altitude) => Math.Abs(TargetAltitude - StartAltitude) < 1e-5f ? Fraction : Clamp01((altitude - StartAltitude) / (TargetAltitude - StartAltitude));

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
        public void Rebase(float heldAltitude, float? approvedSlopeLimit = null)
        {
            baseProgress = Math.Min(ProgressMetres, HorizontalMetres);
            baseAltitude = heldAltitude;
            float rest = HorizontalMetres - baseProgress;
            float own = HorizontalMetres > 0f ? Math.Abs(TargetAltitude - StartAltitude) / ReachByMetres : 0f;
            float needed = rest > 1e-5f ? Math.Abs(TargetAltitude - heldAltitude) / rest : float.PositiveInfinity;
            float limit = Math.Max(own, MaxReleaseSlope);
            // Under the maneuverability pilot the resumed climb stays within the maneuver the order was approved as (owner
            // amendment of 2026-12-14, F2): a release never turns an approved climb into a steeper one needing another check.
            if (approvedSlopeLimit.HasValue) limit = Math.Min(limit, Math.Max(own, approvedSlopeLimit.Value));
            baseSlope = Math.Min(needed, limit);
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

        /// <summary>On this approved slope the height over the normal arrival radius exceeds the final correction limit.</summary>
        public bool NeedsMovementTick => ReachByMetres >= HorizontalMetres - ArrivalRadiusMetres
            && Math.Abs(TargetAltitude - StartAltitude) * ArrivalRadiusMetres > MaxFinalCorrectionMetres * HorizontalMetres;

        /// <summary>
        /// Stop between movement and the next poll. A completed interior leg can include the game's
        /// waypoint correction. Only at that exact approved point, with the agent stopped, apply the
        /// same last-step bound as a normally completed leg. The engine step must still start at our
        /// anchor. Never complete the piece, move the anchor across a gap or write altitude here.
        /// </summary>
        public bool ObserveInterruptedStep(int piece, float fromX, float fromZ, float toX, float toZ,
            bool stopped, float stepAllowance, float lastStepAllowance)
        {
            if (piece <= 0 || piece >= points.Length) return false;
            float dx = points[piece].X - toX, dz = points[piece].Z - toZ;
            bool atCorner = stopped && piece < points.Length - 1 && dx * dx + dz * dz <= 0.000001f;
            return ObserveNativeStep(piece, fromX, fromZ, toX, toZ, atCorner ? lastStepAllowance : stepAllowance);
        }

        /// <summary>Credit one native movement tick only when the engine started at the current progress anchor.</summary>
        public bool ObserveNativeStep(int piece, float fromX, float fromZ, float toX, float toZ, float allowance)
        {
            float dx = lastX - fromX, dz = lastZ - fromZ;
            if (!observed || dx * dx + dz * dz > 0.000001f || !PlausibleStep(toX, toZ, allowance)) return false;
            return Observe(piece, toX, toZ, true) > 0f;
        }

        /// <summary>
        /// The flyer was displaced to (<paramref name="x"/>, <paramref name="z"/>): nothing is credited, and the next movement
        /// counts from there (a held anchor is dropped, so the jump is never counted as the move's last step).
        /// </summary>
        public void Displaced(float x, float z)
        {
            lastX = seenX = x;
            lastZ = seenZ = z;
            observed = true;
        }

        /// <summary>
        /// How far the flyer at (<paramref name="x"/>, <paramref name="z"/>) physically is from the route's end, measured along
        /// its last piece (<paramref name="pieceEnd"/>), in metres; 0 at or past the end.
        /// </summary>
        public float PhysicalShortfall(int pieceEnd, float x, float z) =>
            points.Length < 2 || pieceEnd < 1 || pieceEnd >= points.Length ? 0f : Math.Max(0f, HorizontalMetres - AlongPiece(pieceEnd, x, z));

        /// <summary>
        /// The progress the arrival completes to for a flyer at (<paramref name="x"/>, <paramref name="z"/>) on the last piece:
        /// the confirmed progress plus the physical shortfall to the route's end and any corner shortfall still owed, never
        /// beyond the route. Confirmed progress never exceeds the flyer's own position, so whatever a displacement carried it
        /// is the gap between the two and is never completed, while progress earned before a displacement is never taken
        /// back (independent review of S08-B on DESKTOP: an accumulated exclusion took back earned progress after opposing
        /// shifts, and missed a shift while the agent was idle).
        /// </summary>
        public float ArrivalCompletion(int pieceEnd, float x, float z) =>
            Math.Min(HorizontalMetres, Math.Max(ProgressMetres, ProgressMetres + PhysicalShortfall(pieceEnd, x, z) + cornerCredit));

        /// <summary>Completes the route at <paramref name="completedMetres"/> (from <see cref="ArrivalCompletion"/>); the corner credit is spent.</summary>
        public void CompleteRoute(float completedMetres)
        {
            ProgressMetres = Math.Max(ProgressMetres, Math.Min(HorizontalMetres, completedMetres));
            cornerCredit = 0f;
        }

        // Read-only counterpart of Observe for a point on the native path
        // of ONE leg. Native steering can shorten or offset that leg. Neither
        // that path length nor a stop point is the whole climb distance.
        public float Forecast(int pieceEnd, float x, float z, float written, bool held)
        {
            if (held || !ControlsHeight || !observed || pieceEnd < 1 || pieceEnd >= points.Length) return written;
            return AltitudeAt(ProgressMetres + Addition(pieceEnd, x, z, x - lastX, z - lastZ, out _));
        }

        private float Addition(int pieceEnd, float x, float z, float dx, float dz, out float moved)
        {
            RoutePoint a = points[pieceEnd - 1], b = points[pieceEnd];
            float length = Horizontal(a, b);
            moved = length > 1e-5f ? Math.Max(0f, (dx * (b.X - a.X) + dz * (b.Z - a.Z)) / length) : 0f;
            float target = Math.Min(AlongPiece(pieceEnd, x, z), cumulative[pieceEnd]);
            return Math.Max(0f, Math.Min(target - ProgressMetres, moved + Math.Min(cornerCredit, moved)));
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
        /// (<paramref name="heldAltitude"/>) to <paramref name="completionAltitude"/> (the height the completed progress earns), or
        /// null: made only when it is at most the largest correction
        /// (25 cm) and no more than the trajectory's own slope (the order's, or a released press's resumed slope) over
        /// <paramref name="allowanceMetres"/> of its route (the arrival radius, any corner shortfall, and one step whose height
        /// is earned but not yet written). A bigger shortfall (a write that did not happen, a press held to the end) is never
        /// made up at once on arrival (independent review of S08-B on DESKTOP: the trajectory and the flyer were bounded apart,
        /// and a 40 cm write passed; a reachable resumed climb was measured at the order's shallower slope and refused).
        /// </summary>
        public float? ArrivalCorrection(float heldAltitude, float allowanceMetres, float completionAltitude)
        {
            float change = completionAltitude - heldAltitude;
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
            // Only forward travel along this piece counts. Recover a short
            // corner gradually, at most as much again as this step travelled.
            float added = Addition(pieceEnd, x, z, dx, dz, out float moved);
            cornerCredit = Math.Max(0f, cornerCredit - Math.Max(0f, added - moved));
            ProgressMetres = Math.Min(HorizontalMetres, ProgressMetres + added);
            ConfirmedMetres = Math.Min(HorizontalMetres, ConfirmedMetres + added);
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

        /// <summary>
        /// Sprint 22 (Codex R1-F6): the approach radius Flight issues its native moves with, and how far from its point a move the
        /// game ended on its own (nothing else run for the unit) still arrived. The game ends such a move anywhere within it: on
        /// crowded formation slots at 0.15-0.26 m (s22-3, 20261229T224915Z and 225313Z), where the 0.15 m rule above abandoned the
        /// rest of a route or of a diagonal climb. The final height correction stays bounded by <see cref="MaxFinalCorrectionMetres"/>.
        /// </summary>
        public const float NativeArrivalMetres = 0.3f;

        /// <summary>Height writes smaller than this are not made (one millimetre: placement resolution).</summary>
        public const float WriteStepMetres = 0.001f;

        private static float Horizontal(RoutePoint a, RoutePoint b) => (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
