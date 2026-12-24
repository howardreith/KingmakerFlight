using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>How a measured bend on an accepted route is charged in the pilot (docs/MANEUVERABILITY.md).</summary>
    public enum BendKind
    {
        /// <summary>A meaningful bend up to 45 degrees: 5 ft, no check.</summary>
        Bend,

        /// <summary>More than 45 degrees and less than a reversal: 5 ft and DC 15.</summary>
        Sharp,

        /// <summary>A reversal (180 degrees, within the measurement tolerance): 10 ft and DC 20, replacing the ordinary charge.</summary>
        Reversal,
    }

    /// <summary>One measured bend of an accepted route: where it is, its angle, and what it costs.</summary>
    public struct RouteBend
    {
        public RouteBend(int vertex, float alongMetres, float degrees, BendKind kind, bool atStart)
            : this(vertex, alongMetres, degrees, kind, atStart, PilotRules.FullFeeMetres(kind), PilotRules.FullDc(kind), false)
        {
        }

        /// <summary>
        /// A charging point with its own charge: <paramref name="feeMetres"/> and <paramref name="dc"/> are what this
        /// order pays and needs for it (a bend that continues one charged by an earlier order this turn pays only the
        /// difference, and needs a check only when it becomes harder than the one already required).
        /// </summary>
        public RouteBend(int vertex, float alongMetres, float degrees, BendKind kind, bool atStart, float feeMetres, int? dc, bool continuesEarlier)
        {
            Vertex = vertex;
            AlongMetres = alongMetres;
            Degrees = degrees;
            Kind = kind;
            AtStart = atStart;
            fee = feeMetres;
            check = dc;
            ContinuesEarlier = continuesEarlier;
        }

        private readonly float fee;
        private readonly int? check;

        /// <summary>The bend continues one an earlier order this turn ended in (within 5 ft of it): its angle includes that one's.</summary>
        public bool ContinuesEarlier { get; }

        /// <summary>
        /// The route point at which the bend is charged: where its turning first reaches its class (for several close
        /// turns counted as one, the turn that makes it a bend, a sharp turn or a reversal), never before the flyer has
        /// reached it. 0: the start, against the incoming heading of an earlier order this turn.
        /// </summary>
        public int Vertex { get; }

        /// <summary>The horizontal distance along the route at which the bend is reached.</summary>
        public float AlongMetres { get; }

        /// <summary>The change of horizontal heading, 0 to 180 degrees.</summary>
        public float Degrees { get; }

        public BendKind Kind { get; }

        /// <summary>The bend is between the incoming heading (an earlier order this turn) and the route's first piece.</summary>
        public bool AtStart { get; }

        /// <summary>What this order pays for the bend (5 ft, 10 ft for a reversal, less what an earlier order paid for it).</summary>
        public float FeeMetres => fee;

        /// <summary>The check this order needs for the bend, or null.</summary>
        public int? Dc => check;

        public override string ToString() => ((int)Math.Round(Degrees)) + "° " + (Kind == BendKind.Sharp ? "sharp" : Kind.ToString().ToLowerInvariant()) + (ContinuesEarlier ? " (continued)" : "");
    }

    /// <summary>
    /// The bend (or the start of one) an order ended in, carried to the next order of the same turn (Codex review of
    /// S07-B): turns within 5 ft of each other are one bend whether they are made in one order or in two, so splitting a
    /// route can neither avoid a check nor be charged twice for one bend.
    /// </summary>
    public sealed class PriorBend
    {
        public PriorBend(float signedDegrees, float feePaidMetres, int? dcCovered, float? lastTurnDegrees = null, float? maxDegrees = null,
            float? leftmostDegrees = null, float? rightmostDegrees = null)
        {
            SignedDegrees = signedDegrees;
            FeePaidMetres = feePaidMetres;
            DcCovered = dcCovered;
            LastTurnDegrees = lastTurnDegrees ?? signedDegrees;
            LeftmostDegrees = Math.Max(Math.Max(0f, signedDegrees), leftmostDegrees ?? 0f);
            RightmostDegrees = Math.Min(Math.Min(0f, signedDegrees), rightmostDegrees ?? 0f);
            MaxDegrees = Math.Max(Math.Max(Math.Abs(signedDegrees), maxDegrees ?? 0f), LeftmostDegrees - RightmostDegrees);
        }

        /// <summary>
        /// The largest heading change the bend made between any two of its headings (its course's start included): an
        /// individual corner and the turning from the start both count, so a later return never erases a sharp turn or a
        /// reversal already made (owner review of candidate 2), and a corner back across the course is measured whole
        /// (+25 then -50 degrees is a 50-degree turn: owner review of candidate 3).
        /// </summary>
        public float MaxDegrees { get; }

        /// <summary>The farthest left the bend's heading went, from its start (0 or more).</summary>
        public float LeftmostDegrees { get; }

        /// <summary>The farthest right the bend's heading went, from its start (0 or less).</summary>
        public float RightmostDegrees { get; }

        /// <summary>
        /// The bend's last single turn (not the sum): whether the next turn is an opposite genuine corner is judged against
        /// it, the same way within one order and across two.
        /// </summary>
        public float LastTurnDegrees { get; }

        /// <summary>The bend's signed turning so far (positive: to the left).</summary>
        public float SignedDegrees { get; }

        /// <summary>What the turn has been charged for it so far.</summary>
        public float FeePaidMetres { get; }

        /// <summary>The highest check already required for it (by the order that made it), or null.</summary>
        public int? DcCovered { get; }
    }

    /// <summary>The bend history once the flyer has reached one turn of a route (owner review of S07: history follows reached turns).</summary>
    public struct ReachedTurn
    {
        public ReachedTurn(int vertex, PriorBend state, float outX = 0f, float outZ = 0f, bool keepsDistance = false)
        {
            Vertex = vertex;
            State = state;
            OutX = outX;
            OutZ = outZ;
            KeepsDistance = keepsDistance;
        }

        /// <summary>The route point of the turn (0: the start, against the incoming heading).</summary>
        public int Vertex { get; }

        /// <summary>The bend as it stands once this turn is made: the next order continues it within 5 ft of here.</summary>
        public PriorBend State { get; }

        /// <summary>
        /// The heading after this turn (the next piece of the course): once a turn is made it is the incoming heading, so a
        /// retry of the same course right after a stop is not measured against the old heading again (zero: none).
        /// </summary>
        public float OutX { get; }

        public float OutZ { get; }

        /// <summary>
        /// This entry settles an earlier bend without a new turn: the distance since that bend's last turn goes on growing
        /// (it is not reset to zero).
        /// </summary>
        public bool KeepsDistance { get; }
    }

    /// <summary>The bends of one route and the bend it ends in (for the next order this turn).</summary>
    public sealed class BendPlan
    {
        public BendPlan(IList<RouteBend> bends, PriorBend tail, float tailMetresToEnd, IList<ReachedTurn> reached = null)
        {
            Bends = new ReadOnlyCollection<RouteBend>(bends ?? new List<RouteBend>());
            Tail = tail;
            TailMetresToEnd = tailMetresToEnd;
            Reached = new ReadOnlyCollection<ReachedTurn>(reached ?? new List<ReachedTurn>());
        }

        /// <summary>
        /// Each meaningful turn of the route with the bend history once it is reached, in route order. The native side
        /// records these as the flyer reaches each turn; an order stopped before a turn leaves the history as it was.
        /// </summary>
        public ReadOnlyCollection<ReachedTurn> Reached { get; }

        public ReadOnlyCollection<RouteBend> Bends { get; }

        /// <summary>The turning the route ends in, if its last turn is within 5 ft of the route's end; otherwise null.</summary>
        public PriorBend Tail { get; }

        /// <summary>
        /// The distance from the bend's last turn to the route's end (where the next order would start from it, if this one
        /// arrives). For a route with no meaningful turn of its own, the earlier distance plus this route's length.
        /// </summary>
        public float TailMetresToEnd { get; }
    }

    /// <summary>How an order's height change is classified (rise against the accepted horizontal route).</summary>
    public enum ClimbKind
    {
        Level,
        Descent,

        /// <summary>A rise up to 45 degrees: half-speed ascent, no check.</summary>
        Ascent,

        /// <summary>A rise over 45 degrees, or a climb with no horizontal route: half-speed ascent and DC 20.</summary>
        SteepAscent,
    }

    /// <summary>One reason an order needs a Fly check, with its DC.</summary>
    public struct ManeuverReason
    {
        public ManeuverReason(string what, int dc, string key = null)
        {
            What = what;
            Dc = dc;
            Key = key ?? what;
        }

        public string What { get; }

        /// <summary>
        /// The maneuver this is, for the rule that a failed maneuver cannot be tried again in the same turn: "sharp turn",
        /// "reversal" or "steep climb" (a vertical climb is a steep climb), whatever its angle or place.
        /// </summary>
        public string Key { get; }

        public int Dc { get; }

        public override string ToString() => What + " DC " + Dc;
    }

    /// <summary>
    /// The pilot's geometry and cost rules (Sprint 07; docs/MANEUVERABILITY.md). Pure functions: no game types.
    /// <list type="bullet">
    /// <item>Bends are measured on the accepted route's horizontal course. Zero-length pieces and points within
    /// <see cref="NoiseToleranceMetres"/> of a straight line through their neighbours are not corners (collinear
    /// subdivisions and the navigation's smoothing). Turns reached within <see cref="MergeDistanceMetres"/> of the one before
    /// are one bend with their signed angles added (a corner rounded by several close points, or a continuous arc). A bend under
    /// <see cref="MinimumBendDegrees"/> is straight travel.</item>
    /// <item>The initial heading is free. A later voluntary order in the same turn starts with the incoming heading of the
    /// one before, so its first piece can be a bend.</item>
    /// <item>The climb angle is the requested rise against the accepted horizontal route length, whatever order the
    /// engine executes the legs in.</item>
    /// <item>The pilot's cost is additive (an explicit game adaptation): the horizontal route once, twice the positive
    /// height change, the descent once, plus the turn charges. No diagonal distance is added.</item>
    /// </list>
    /// </summary>
    public static class PilotRules
    {
        /// <summary>The turn's five-foot step has been taken (any of it): no other movement this turn, up or down included.</summary>
        public const string AfterFiveFootStep = "after a five-foot step this turn the character cannot move further, also up or down (landing is still possible)";

        /// <summary>The game's five-foot step mode is on and no step has been taken yet: a flight order would be walked against the step's allowance.</summary>
        public const string FiveFootStepModeOn = "the five-foot step mode is on: release it to give a flight order (an order would be walked against the step's allowance)";

        /// <summary>
        /// Why no movement is possible under the pilot around the turn's five-foot step, or null. A step already taken comes
        /// first: once any of it is used the game keeps the turn in its step mode by itself, for what is left of the step's
        /// allowance (native run 20261213T171935Z), and "release it" would be advice the player cannot follow. The mode's own
        /// reason is for a step not yet taken.
        /// </summary>
        public static string StepRefusal(bool stepTakenThisTurn, bool stepModeOn) =>
            stepTakenThisTurn ? AfterFiveFootStep : stepModeOn ? FiveFootStepModeOn : null;

        // Native steps own horizontal travel. Keep legacy controls and the
        // pilot's stricter vertical rule independent of the destination adapter.
        public static bool CheckStep(bool pilot, bool destination, bool verticalOnly) =>
            pilot || (destination && !verticalOnly);

        /// <summary>5 ft in metres: an ordinary or sharp bend's charge.</summary>
        public const float BendFeeMetres = 5f * FlightPanelText.MetresPerFoot;

        /// <summary>10 ft in metres: a reversal's charge.</summary>
        public const float ReversalFeeMetres = 10f * FlightPanelText.MetresPerFoot;

        /// <summary>A route point this close to the straight line through its neighbours is not a corner (navigation noise).</summary>
        public const float NoiseToleranceMetres = 0.15f;

        /// <summary>Bends reached within 5 ft of each other are one bend (their signed angles added).</summary>
        public const float MergeDistanceMetres = 5f * FlightPanelText.MetresPerFoot;

        /// <summary>A change of heading under this is straight travel (pilot choice; recorded in docs/MANEUVERABILITY.md).</summary>
        public const float MinimumBendDegrees = 20f;

        /// <summary>Over this a bend is sharp (DC 15).</summary>
        public const float SharpOverDegrees = 45f;

        /// <summary>From this a bend is a reversal (180 degrees within the measurement tolerance; DC 20).</summary>
        public const float ReversalFromDegrees = 170f;

        /// <summary>
        /// A change of heading under this is no turn at all (owner review of S07): it neither joins nor restarts a bend, so a
        /// straight continuation carries the distance since the last real turn on. Headings come from the simplified course
        /// on both sides (<see cref="FinalHeading"/>), so smoothing never reappears as a turn.
        /// </summary>
        public const float NegligibleDegrees = 2f;

        /// <summary>
        /// A turn at least this sharp is a genuine corner: an opposite turn within 5 ft does not cancel it (**pilot**: two
        /// such corners are two bends, each charged and checked).
        /// </summary>
        public const float OppositeCornerDegrees = 60f;

        /// <summary>A shallow jog (a bend at most) is exempt only when it returns to within this of its course.</summary>
        public const float JogReturnDegrees = 5f;

        /// <summary>
        /// Measuring error allowed at every angle threshold (owner review of candidate 4): a heading worked out from rotated
        /// or translated coordinates can miss an exact angle by a few millionths of a degree, so an inclusive minimum (20,
        /// 60, 170 degrees, the 2-degree turn floor) is met from this far under it, the 5-degree jog return is allowed this
        /// far over it, and 45 degrees becomes sharp only beyond this. Real differences of a hundredth of a degree still count.
        /// </summary>
        public const float AngleToleranceDegrees = 0.0005f;

        /// <summary>Pieces shorter than this are ignored when measuring headings (zero-length or duplicate points).</summary>
        public const float ZeroLengthMetres = 0.01f;

        /// <summary>The full charge of a bend of this class: 5 ft, or 10 ft for a reversal.</summary>
        public static float FullFeeMetres(BendKind kind) => kind == BendKind.Reversal ? ReversalFeeMetres : BendFeeMetres;

        /// <summary>The check a bend of this class needs: none, DC 15 (sharp) or DC 20 (reversal).</summary>
        public static int? FullDc(BendKind kind) => kind == BendKind.Reversal ? FlyRules.ReversalDc : kind == BendKind.Sharp ? FlyRules.SharpTurnDc : (int?)null;

        /// <summary>The class of a turning of this many degrees, or null under <see cref="MinimumBendDegrees"/> (straight travel).</summary>
        public static BendKind? Classify(float degrees)
        {
            degrees = Math.Min(180f, Math.Abs(degrees));
            if (degrees < MinimumBendDegrees - AngleToleranceDegrees) return null;
            // Exactly 45 degrees is a bend; measuring error does not make it sharp, nor take 20 or 170 degrees below its class.
            return degrees >= ReversalFromDegrees - AngleToleranceDegrees ? BendKind.Reversal
                : degrees > SharpOverDegrees + AngleToleranceDegrees ? BendKind.Sharp : BendKind.Bend;
        }

        /// <summary>
        /// The bends of an accepted route (its horizontal course; Y ignored), in the order they are reached.
        /// <paramref name="incomingHeadingX"/>/<paramref name="incomingHeadingZ"/>: the heading the flyer arrived with from an
        /// earlier voluntary order in the same turn, or null for a first order (its initial heading is free).
        /// </summary>
        public static IList<RouteBend> Bends(IList<RoutePoint> route, float? incomingHeadingX = null, float? incomingHeadingZ = null) =>
            Plan(route, incomingHeadingX, incomingHeadingZ, null, 0f).Bends;

        /// <summary>
        /// The bends of an accepted route and the bend it ends in.
        /// <list type="bullet">
        /// <item>Zero-length pieces are dropped and points within <see cref="NoiseToleranceMetres"/> of the line through
        /// their neighbours are smoothing, not corners.</item>
        /// <item>With an incoming heading (an earlier order this turn) the first piece is measured against it.</item>
        /// <item>Turns reached within 5 ft of the one before are one bend: their signed angles are added. A bend the
        /// previous order ended in (<paramref name="prior"/>, if the flyer started this order within 5 ft of its last turn,
        /// <paramref name="metresSincePrior"/>) is continued the same way: this order pays only what the whole bend costs
        /// beyond what was already paid, and needs a check only when the whole bend needs a harder one than was already
        /// required.</item>
        /// <item>Each bend is charged at the turn where its turning first reaches its class, never earlier.</item>
        /// </list>
        /// </summary>
        public static BendPlan Plan(IList<RoutePoint> route, float? incomingHeadingX, float? incomingHeadingZ, PriorBend prior, float metresSincePrior)
        {
            var bends = new List<RouteBend>();
            var reached = new List<ReachedTurn>();
            bool heading = incomingHeadingX.HasValue && incomingHeadingZ.HasValue
                && Math.Sqrt(incomingHeadingX.Value * incomingHeadingX.Value + incomingHeadingZ.Value * incomingHeadingZ.Value) > 1e-6;
            bool priorLive = heading && prior != null && metresSincePrior <= MergeDistanceMetres;
            if (route == null || route.Count < 2) return new BendPlan(bends, priorLive ? prior : null, metresSincePrior, reached);
            List<int> kept = Simplify(route);
            if (kept.Count < 2) return new BendPlan(bends, priorLive ? prior : null, metresSincePrior, reached);
            // An earlier bend beyond 5 ft (the flyer moved on by other means since, an attack's approach for one) is
            // complete: what its turning made and was not paid or checked is settled as this order begins.
            if (heading && prior != null && !priorLive) Settle(prior, route, kept, bends, reached);
            var turns = new List<Turn>();
            if (priorLive) turns.Add(new Turn { Along = -Math.Max(0f, metresSincePrior), Signed = prior.SignedDegrees, Raw = prior.LastTurnDegrees, Vertex = -1, Prior = true });
            if (heading)
            {
                float signed = SignedDegrees(incomingHeadingX.Value, incomingHeadingZ.Value, route[kept[1]].X - route[kept[0]].X, route[kept[1]].Z - route[kept[0]].Z);
                if (Math.Abs(signed) >= NegligibleDegrees - AngleToleranceDegrees) turns.Add(new Turn { Along = 0f, Signed = signed, Raw = signed, Vertex = kept[0], AtStart = true, KeptIndex = 0 });
            }

            // Spacing is measured along the actual approved pieces (every route point), as the flyer flies them and as the
            // travel record counts them; headings come from the simplified course (owner review of candidate 2).
            var cumulative = new float[route.Count];
            for (int i = 1; i < route.Count; i++) cumulative[i] = cumulative[i - 1] + Horizontal(route[i - 1], route[i]);
            float along = 0f;
            for (int i = 1; i + 1 < kept.Count; i++)
            {
                RoutePoint a = route[kept[i - 1]], b = route[kept[i]], c = route[kept[i + 1]];
                along = cumulative[kept[i]];
                float signed = SignedDegrees(b.X - a.X, b.Z - a.Z, c.X - b.X, c.Z - b.Z);
                if (Math.Abs(signed) >= NegligibleDegrees - AngleToleranceDegrees) turns.Add(new Turn { Along = along, Signed = signed, Raw = signed, Vertex = kept[i], KeptIndex = i });
            }

            float total = cumulative[kept[kept.Count - 1]];
            // No real turn of its own: the earlier bend (if still within 5 ft) carries on, its distance growing; whatever its
            // turning already made is due and unpaid (a jog stopped after its first corner) is settled as this order begins.
            if (turns.All(t => t.Prior))
            {
                float carried = metresSincePrior + total;
                PriorBend carriedBend = priorLive ? Settle(prior, route, kept, bends, reached) : null;
                return new BendPlan(bends, carriedBend != null && carried <= MergeDistanceMetres ? carriedBend : null, carried, reached);
            }

            PriorBend tail = null;
            float tailToEnd = 0f;
            int g = 0;
            while (g < turns.Count)
            {
                int last = g;
                while (last + 1 < turns.Count && turns[last + 1].Along - turns[last].Along <= MergeDistanceMetres && !OppositeCorners(turns[last], turns[last + 1])) last++;
                // The earlier bend alone (this order's next turn is beyond 5 ft or a genuine opposite corner): it is complete,
                // and what its turning made is due and unpaid is settled as this order begins.
                if (g == last && turns[g].Prior)
                {
                    Settle(prior, route, kept, bends, reached);
                    g = last + 1;
                    continue;
                }

                float sum = 0f;
                for (int k = g; k <= last; k++) sum += turns[k].Signed;
                bool continues = turns[g].Prior;
                float paid = continues ? prior.FeePaidMetres : 0f;
                int? covered = continues ? prior.DcCovered : null;
                // The bend's class is the highest its turning reaches along its course (an earlier part's included): a later
                // return never erases a sharp turn or a reversal. Only a shallow jog (no more than a bend, back to the
                // course) is exempt (owner review of candidate 2).
                // Measured as the largest heading change between any two of the bend's headings (owner review of candidate 3):
                // the farthest left less the farthest right its heading went, its start and an earlier part included.
                float runningPeak = continues ? prior.MaxDegrees : 0f, peakRunning = 0f;
                float peakLeft = continues ? prior.LeftmostDegrees : 0f, peakRight = continues ? prior.RightmostDegrees : 0f;
                for (int k = g; k <= last; k++)
                {
                    peakRunning += turns[k].Signed;
                    peakLeft = Math.Max(peakLeft, peakRunning);
                    peakRight = Math.Min(peakRight, peakRunning);
                    runningPeak = Math.Max(runningPeak, peakLeft - peakRight);
                }

                BendKind? kind = Classify(runningPeak);
                if (kind == BendKind.Bend && ShallowReturn(sum)) kind = null;
                int? fullDc = kind.HasValue ? FullDc(kind.Value) : null;
                int? dc = fullDc.HasValue && (!covered.HasValue || fullDc.Value > covered.Value) ? fullDc : null;
                // Charged as the turns are reached (owner review of S07): at each turn, the increase of the bend's fee for
                // the class its turning has reached so far, never beyond the class of its whole turning (5 ft at the first
                // turn that makes it a bend, 5 ft more where it becomes a reversal); the bend's check sits at the turn where
                // its turning first reaches its final class.
                // The history after each turn is what was turned, paid and required by then.
                float runningSum = 0f, paidSoFar = paid, reachedPeak = continues ? prior.MaxDegrees : 0f;
                float left = continues ? prior.LeftmostDegrees : 0f, right = continues ? prior.RightmostDegrees : 0f;
                int? coveredSoFar = covered;
                bool dcPlaced = !dc.HasValue;
                for (int k = g; k <= last; k++)
                {
                    runningSum += turns[k].Signed;
                    left = Math.Max(left, runningSum);
                    right = Math.Min(right, runningSum);
                    if (turns[k].Prior) continue;
                    // The bend's turning so far, measured the same way as its whole (owner review of candidate 3).
                    reachedPeak = Math.Max(reachedPeak, left - right);
                    // Capped at the bend's class: a shallow jog that turns back to nothing pays nothing on the way.
                    BendKind? soFar = Classify(reachedPeak);
                    if (soFar.HasValue && (!kind.HasValue || soFar.Value > kind.Value)) soFar = kind;
                    float increase = soFar.HasValue ? Math.Max(0f, FullFeeMetres(soFar.Value) - paidSoFar) : 0f;
                    bool dcHere = !dcPlaced && soFar.HasValue && kind.HasValue && soFar.Value >= kind.Value;
                    if (increase > 0.0001f || dcHere)
                    {
                        BendKind shown = dcHere ? kind.Value : soFar.Value;
                        bends.Add(new RouteBend(turns[k].Vertex, Math.Max(0f, turns[k].Along), Math.Min(180f, dcHere ? runningPeak : reachedPeak), shown, turns[k].AtStart,
                            increase, dcHere ? dc : null, continues));
                        paidSoFar += increase;
                        if (dcHere) dcPlaced = true;
                    }

                    int? dcSoFar = soFar.HasValue ? FullDc(soFar.Value) : null;
                    if (dcSoFar.HasValue && (!coveredSoFar.HasValue || dcSoFar.Value > coveredSoFar.Value)) coveredSoFar = dcSoFar;
                    RoutePoint from = route[kept[turns[k].KeptIndex]], to = route[kept[turns[k].KeptIndex + 1]];
                    reached.Add(new ReachedTurn(turns[k].Vertex, new PriorBend(runningSum, paidSoFar, coveredSoFar, turns[k].Raw, reachedPeak, left, right), to.X - from.X, to.Z - from.Z));
                }

                // A check the turning never reached on the way (its sum only at the end): at the bend's last turn.
                if (!dcPlaced)
                    bends.Add(new RouteBend(turns[last].Vertex, Math.Max(0f, turns[last].Along), Math.Min(180f, runningPeak), kind.Value, turns[last].AtStart, 0f, dc, continues));

                if (last == turns.Count - 1 && total - Math.Max(0f, turns[last].Along) <= MergeDistanceMetres)
                {
                    int? coveredAfter = fullDc.HasValue && (!coveredSoFar.HasValue || fullDc.Value > coveredSoFar.Value) ? fullDc : coveredSoFar;
                    tail = new PriorBend(sum, paidSoFar, coveredAfter, turns[last].Raw, runningPeak, peakLeft, peakRight);
                    tailToEnd = Math.Max(0f, total - Math.Max(0f, turns[last].Along));
                }

                g = last + 1;
            }

            return new BendPlan(bends, tail, tailToEnd, reached);
        }

        /// <summary>
        /// Two turns of opposite direction either of which is at least <see cref="OppositeCornerDegrees"/> are two genuine
        /// corners (around an obstacle), never one bend that cancels out (owner review of S07). Smaller opposite turns
        /// within 5 ft (smoothing, a 45-degree jog) still add up.
        /// </summary>
        private static bool OppositeCorners(Turn a, Turn b) =>
            Math.Sign(a.Raw) != Math.Sign(b.Raw) && (Math.Abs(a.Raw) >= OppositeCornerDegrees - AngleToleranceDegrees || Math.Abs(b.Raw) >= OppositeCornerDegrees - AngleToleranceDegrees);

        // A bend whose turning nets back to within 5 degrees of its course (measuring error allowed) is a shallow jog.
        private static bool ShallowReturn(float signedDegrees) => Math.Abs(signedDegrees) <= JogReturnDegrees + AngleToleranceDegrees;

        // An earlier bend that this order does not continue with a turn of its own: what its turning made and what was paid
        // and required for it differ (a jog stopped after its first corner, whose planned whole cancelled out), so the rest is
        // charged, and its check required, as this order begins. Returns the bend as it then stands.
        private static PriorBend Settle(PriorBend prior, IList<RoutePoint> route, List<int> kept, List<RouteBend> bends, List<ReachedTurn> reached)
        {
            // The highest class its turning reached (a shallow jog back to the course excepted).
            BendKind? made = Classify(prior.MaxDegrees);
            if (made == BendKind.Bend && ShallowReturn(prior.SignedDegrees)) made = null;
            if (!made.HasValue) return prior;
            float due = Math.Max(0f, FullFeeMetres(made.Value) - prior.FeePaidMetres);
            int? dc = FullDc(made.Value);
            int? dcDue = dc.HasValue && (!prior.DcCovered.HasValue || dc.Value > prior.DcCovered.Value) ? dc : null;
            if (due <= 0.0001f && !dcDue.HasValue) return prior;
            bends.Add(new RouteBend(kept[0], 0f, Math.Min(180f, prior.MaxDegrees), made.Value, true, due, dcDue, true));
            int? covered = dcDue ?? prior.DcCovered;
            var settled = new PriorBend(prior.SignedDegrees, prior.FeePaidMetres + due, covered, prior.LastTurnDegrees, prior.MaxDegrees, prior.LeftmostDegrees, prior.RightmostDegrees);
            reached.Add(new ReachedTurn(kept[0], settled, 0f, 0f, true));
            return settled;
        }

        private struct Turn
        {
            public float Along;
            public float Signed;

            // The single turn's own angle (the earlier bend's last turn for the carried one): opposite corners are judged on it.
            public float Raw;
            public int Vertex;
            public bool AtStart;
            public bool Prior;
            public int KeptIndex;
        }

        /// <summary>The heading of the route's last piece of real length (for the next order this turn), or null.</summary>
        public static bool FinalHeading(IList<RoutePoint> route, out float headingX, out float headingZ)
        {
            // The last piece of the simplified course the bends were measured on (owner review of S07): a few centimetres
            // of path correction at the end is smoothing there, and must not become the next order's incoming heading.
            headingX = headingZ = 0f;
            if (route == null || route.Count < 2) return false;
            List<int> kept = Simplify(route);
            if (kept.Count < 2) return false;
            RoutePoint a = route[kept[kept.Count - 2]], b = route[kept[kept.Count - 1]];
            float dx = b.X - a.X, dz = b.Z - a.Z;
            if (Math.Sqrt(dx * dx + dz * dz) < ZeroLengthMetres) return false;
            headingX = dx;
            headingZ = dz;
            return true;
        }

        /// <summary>
        /// The heading of a route under way where the flyer now is (Pro review R24): the simplified course's piece nearest the
        /// point. A real-time order that replaces a moving one is judged from this heading, so a reversal given as a new order
        /// is checked as it would be in turn-based combat.
        /// </summary>
        public static bool HeadingAt(IList<RoutePoint> route, float x, float z, out float headingX, out float headingZ)
        {
            headingX = headingZ = 0f;
            if (route == null || route.Count < 2) return false;
            List<int> kept = Simplify(route);
            if (kept.Count < 2) return false;
            double best = double.PositiveInfinity;
            for (int i = 1; i < kept.Count; i++)
            {
                RoutePoint a = route[kept[i - 1]], b = route[kept[i]];
                float dx = b.X - a.X, dz = b.Z - a.Z;
                double length2 = dx * dx + dz * dz;
                if (Math.Sqrt(length2) < ZeroLengthMetres) continue;
                double t = Math.Max(0.0, Math.Min(1.0, ((x - a.X) * dx + (z - a.Z) * dz) / length2));
                double ox = a.X + t * dx - x, oz = a.Z + t * dz - z, off = ox * ox + oz * oz;
                if (off >= best) continue;
                best = off;
                headingX = dx;
                headingZ = dz;
            }
            return !double.IsPositiveInfinity(best);
        }

        /// <summary>
        /// The steepest slope (metres of height per metre of route) a climb resumed after a held Wings press may take without
        /// changing the maneuver the order was approved as (owner amendment of 2026-12-14, F2): under the pilot, an order
        /// approved as an ordinary ascent resumes no steeper than 45 degrees (the steep-climb boundary, DC 20), so the release
        /// neither adds a harder check nor bypasses one. Null (no maneuver limit) with the pilot off, for a descent or level
        /// order, and for an order already approved as a steep ascent.
        /// </summary>
        public static float? ResumedClimbLimit(bool pilotOn, ClimbKind approved, bool climbing) =>
            pilotOn && climbing && approved != ClimbKind.SteepAscent ? 1f : (float?)null;

        /// <summary>The climb classification: rise against the accepted horizontal route length.</summary>
        public static ClimbKind Climb(float fromHeight, float toHeight, float horizontalMetres)
        {
            float rise = toHeight - fromHeight;
            if (Math.Abs(rise) < 0.0005f) return ClimbKind.Level;
            if (rise < 0f) return ClimbKind.Descent;
            if (!(horizontalMetres > ZeroLengthMetres)) return ClimbKind.SteepAscent;
            return rise > horizontalMetres + 0.0005f ? ClimbKind.SteepAscent : ClimbKind.Ascent; // exactly 45 degrees is not steep
        }

        // The indices of the route points that are real corners: the ends, and every point further than the noise tolerance
        // from the straight line through the kept point before it and the next point (Douglas-Peucker on the horizontal
        // course), after zero-length pieces are dropped.
        private static List<int> Simplify(IList<RoutePoint> route)
        {
            var distinct = new List<int> { 0 };
            for (int i = 1; i < route.Count; i++)
            {
                if (Horizontal(route[distinct[distinct.Count - 1]], route[i]) >= ZeroLengthMetres) distinct.Add(i);
            }

            if (distinct.Count < 3) return distinct;
            var keep = new bool[distinct.Count];
            keep[0] = keep[distinct.Count - 1] = true;
            Mark(route, distinct, 0, distinct.Count - 1, keep);
            var kept = new List<int>();
            for (int i = 0; i < distinct.Count; i++) if (keep[i]) kept.Add(distinct[i]);
            return kept;
        }

        private static void Mark(IList<RoutePoint> route, List<int> idx, int first, int last, bool[] keep)
        {
            if (last - first < 2) return;
            float worst = -1f;
            int at = -1;
            for (int i = first + 1; i < last; i++)
            {
                float d = DistanceToSegment(route[idx[i]], route[idx[first]], route[idx[last]]);
                if (d > worst)
                {
                    worst = d;
                    at = i;
                }
            }

            if (worst <= NoiseToleranceMetres) return;
            keep[at] = true;
            Mark(route, idx, first, at, keep);
            Mark(route, idx, at, last, keep);
        }

        private static float DistanceToSegment(RoutePoint p, RoutePoint a, RoutePoint b)
        {
            double abx = b.X - a.X, abz = b.Z - a.Z, apx = p.X - a.X, apz = p.Z - a.Z;
            double len2 = abx * abx + abz * abz;
            double t = len2 < 1e-12 ? 0d : Math.Max(0d, Math.Min(1d, (apx * abx + apz * abz) / len2));
            double dx = a.X + abx * t - p.X, dz = a.Z + abz * t - p.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static float Horizontal(RoutePoint a, RoutePoint b)
        {
            double dx = b.X - a.X, dz = b.Z - a.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // The signed change of heading from (ax, az) to (bx, bz), in degrees, -180 to 180.
        private static float SignedDegrees(double ax, double az, double bx, double bz)
        {
            double cross = ax * bz - az * bx, dot = ax * bx + az * bz;
            return (float)(Math.Atan2(cross, dot) * 180d / Math.PI);
        }
    }

    /// <summary>
    /// What one order costs and risks under the pilot: the movement breakdown and the Fly checks it needs. Immutable; the
    /// preview, the revalidation at commitment and the execution use the same instance (<see cref="ManeuverPlan"/>).
    /// </summary>
    public sealed class ManeuverCost
    {
        private ManeuverCost(float route, float ascent, float descent, IList<RouteBend> bends, ClimbKind climb, IList<ManeuverReason> reasons, PriorBend tail = null, float tailMetresToEnd = 0f,
            IList<ReachedTurn> reached = null)
        {
            Tail = tail;
            TailMetresToEnd = tailMetresToEnd;
            Reached = new ReadOnlyCollection<ReachedTurn>(reached ?? new List<ReachedTurn>());
            RouteMetres = route;
            AscentMetres = ascent;
            DescentMetres = descent;
            Bends = new ReadOnlyCollection<RouteBend>(bends ?? new List<RouteBend>());
            TurnFeeMetres = Bends.Sum(b => b.FeeMetres);
            Climb = climb;
            Reasons = new ReadOnlyCollection<ManeuverReason>(reasons ?? new List<ManeuverReason>());
        }

        public float RouteMetres { get; }

        /// <summary>
        /// The climb's share of the order's base cost beyond the route walked (Sprint 08, one continuous flight):
        /// max(H, V) + V − H for a rise V over a horizontal route H. Ordinary Wings ascend at half speed at 45°, so a climb
        /// no steeper than that costs H + V, and a steeper one costs twice its rise (2V when H = 0, as a vertical climb).
        /// </summary>
        public float AscentMetres { get; }

        /// <summary>
        /// The descent's share of the order's base cost beyond the route walked: max(H, V) − H. Wings descend at normal
        /// speed, so a descent no steeper than 45° costs nothing more than its route, and a steeper one its extra drop.
        /// </summary>
        public float DescentMetres { get; }

        public ReadOnlyCollection<RouteBend> Bends { get; }

        public float TurnFeeMetres { get; }

        /// <summary>The bend the route ends in, for the next order this turn if this one arrives (<see cref="BendPlan.Tail"/>).</summary>
        public PriorBend Tail { get; }

        public float TailMetresToEnd { get; }

        /// <summary>The bend history once each turn of the route is reached (<see cref="BendPlan.Reached"/>).</summary>
        public ReadOnlyCollection<ReachedTurn> Reached { get; }

        public ClimbKind Climb { get; }

        /// <summary>Every reason the order needs a Fly check (the order makes one roll against the highest).</summary>
        public ReadOnlyCollection<ManeuverReason> Reasons { get; }

        public float TotalMetres => RouteMetres + AscentMetres + DescentMetres + TurnFeeMetres;

        /// <summary>The DC of the order's one check (the highest reason), or null when none is needed.</summary>
        public int? CheckDc => Reasons.Count == 0 ? (int?)null : Reasons.Max(r => r.Dc);

        /// <summary>
        /// The pilot's cost of an order (Sprint 08, the continuous-flight adaptation): a climb max(H, V) + V, a descent
        /// max(H, V), level travel H, plus turn charges. No second diagonal multiplier is applied.
        /// </summary>
        public static ManeuverCost Of(float routeMetres, float fromHeight, float toHeight, BendPlan plan) => Of(routeMetres, fromHeight, toHeight, plan, 1f);

        /// <summary>
        /// The pilot's cost with the source's descent share (Sprint 13: the Fly spell descends at double speed, so a descent
        /// costs max(H, V/2) and its share beyond the route max(0, V/2 − H)); 1 is the Wings' max(H, V).
        /// </summary>
        public static ManeuverCost Of(float routeMetres, float fromHeight, float toHeight, BendPlan plan, float descentShare)
        {
            ManeuverCost cost = Of(routeMetres, fromHeight, toHeight, plan?.Bends, descentShare);
            return new ManeuverCost(cost.RouteMetres, cost.AscentMetres, cost.DescentMetres, cost.Bends, cost.Climb, cost.Reasons, plan?.Tail, plan?.TailMetresToEnd ?? 0f, plan?.Reached) { DescentShare = cost.DescentShare };
        }

        public static ManeuverCost Of(float routeMetres, float fromHeight, float toHeight, IList<RouteBend> bends) => Of(routeMetres, fromHeight, toHeight, bends, 1f);

        public static ManeuverCost Of(float routeMetres, float fromHeight, float toHeight, IList<RouteBend> bends, float descentShare)
        {
            float share = descentShare > 0f ? descentShare : 1f;
            float rise = toHeight - fromHeight;
            ClimbKind climb = PilotRules.Climb(fromHeight, toHeight, routeMetres);
            var reasons = new List<ManeuverReason>();
            foreach (RouteBend bend in bends ?? new List<RouteBend>())
            {
                if (bend.Dc.HasValue)
                {
                    if (bend.Kind == BendKind.Reversal)
                    {
                        // A reversal turns through a sharp turn on its way: a failure blocks both, and a failed sharp turn
                        // refuses it (the order's one check is still the highest, DC 20).
                        reasons.Add(new ManeuverReason("reversal", bend.Dc.Value, "reversal"));
                        reasons.Add(new ManeuverReason("sharp turn on the way", FlyRules.SharpTurnDc, "sharp turn"));
                    }
                    else reasons.Add(new ManeuverReason("sharp turn " + ((int)Math.Round(bend.Degrees)) + "°", bend.Dc.Value, "sharp turn"));
                }
            }

            if (climb == ClimbKind.SteepAscent) reasons.Add(new ManeuverReason(routeMetres > PilotRules.ZeroLengthMetres ? "steep climb" : "vertical climb", FlyRules.SteepAscentDc, "steep climb"));
            float h = Math.Max(0f, routeMetres);
            float ascent = rise > 0f ? Math.Max(h, rise) + rise - h : 0f;
            float descent = rise < 0f ? Math.Max(0f, -rise * share - h) : 0f;
            return new ManeuverCost(h, ascent, descent, bends, climb, reasons) { DescentShare = share };
        }

        /// <summary>The source's descent share the cost was made with (1: the Wings; 0.5: the Fly spell's double-speed descent).</summary>
        public float DescentShare { get; private set; } = 1f;

        /// <summary>Ordinary Wings price with the maneuverability pilot disabled.</summary>
        public static float Ordinary(float routeMetres, float fromHeight, float toHeight) => FlightRates.Wings.Ordinary(routeMetres, fromHeight, toHeight);

        /// <summary>"route 4.0 m + climb 4.0 m (2 × 2.0) + turn 1.5 m = 9.5 m" style breakdown, in feet.</summary>
        public string Breakdown()
        {
            var parts = new List<string>();
            if (RouteMetres > 0f) parts.Add("move " + FlightPanelText.Feet(RouteMetres));
            if (AscentMetres > 0f) parts.Add("climb " + FlightPanelText.Feet(AscentMetres) + " (half speed)");
            if (DescentMetres > 0f) parts.Add("descend " + FlightPanelText.Feet(DescentMetres) + (DescentShare < 1f ? " (double speed)" : ""));
            foreach (RouteBend bend in Bends) parts.Add(bend + " " + FlightPanelText.Feet(bend.FeeMetres));
            return string.Join(" + ", parts.ToArray()) + " = " + FlightPanelText.Feet(TotalMetres);
        }
    }
}
