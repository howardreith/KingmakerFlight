using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>Continuous vertical motion in pixels normalized to a 1080-line display.</summary>
    public static class AimGesture
    {
        public const float DeadZonePixels = 5f;
        public const float PixelsPerMetre = 60f;

        /// <summary>
        /// The key held for the gesture, as the hints name it. Ctrl, by the owner's decision in the Sprint 06 review: the
        /// first choice, Shift, is the game's five-foot step in turn-based combat and its add-to-selection key. With an
        /// airborne flyer selected the game's own Ctrl click (a click on the ground even over a character) is Flight's aim.
        /// </summary>
        public const string Modifier = "Ctrl";

        /// <summary>
        /// The two lines the altitude readout shows while aiming. The hints are part of the readout in the screen's
        /// upper left (owner review of Sprint 06, second round): drawn above the game's bar, where they first were, they
        /// lay across its turn-based movement and action bar.
        /// </summary>
        public const string Hint = "Aiming: move the mouse up or down for height (hold it at the screen's top or bottom edge to keep going)";

        public const string HintConfirm = "Click to fly · Release Ctrl to keep height · Esc to cancel";
        public const string HintWaiting = "Esc to cancel";

        /// <summary>What the readout's line for a flying character adds when the gesture would aim for it.</summary>
        public const string SelectedHint = Modifier + " + mouse to aim";

        /// <summary>The keys in a flying character's readout line; the aim is named for the character it would aim for.</summary>
        public static string ReadoutKeys(bool aimable) => "(PgUp/PgDn altitude, End land" + (aimable ? ", " + SelectedHint : "") + ")";

        /// <summary>A pointer this close (pixels) to the screen's top or bottom edge is pushed against it.</summary>
        public const float EdgePixels = 3f;

        public const float EdgePixelsPerSecond = 80f;
        public static float Scale(float screenHeight) => screenHeight > 0 ? 1080f / screenHeight : 1f;

        /// <summary>
        /// The gesture's accumulated vertical motion after one frame. The pointer's own motion is added; while the pointer is
        /// pushed against the screen's top (bottom) edge, where it cannot move farther, the motion keeps growing (shrinking)
        /// with time, so a point pinned near an edge still reaches every height. The pinned point is not part of this: it
        /// never changes. The result stays within the motion that spans the altitude limits, so reversing responds at once.
        /// </summary>
        public static float Advance(float offsetPixels, float pointerDeltaPixels, float pointerY, float screenHeight, float seconds, float startHeight, AltitudeLimits limits)
        {
            float next = offsetPixels + pointerDeltaPixels * Scale(screenHeight);
            if (screenHeight > 0f && seconds > 0f)
            {
                float push = EdgePixelsPerSecond * Math.Min(seconds, 0.1f);
                if (pointerY >= screenHeight - 1f - EdgePixels) next += push;
                else if (pointerY <= EdgePixels) next -= push;
            }

            float up = DeadZonePixels + PixelsPerMetre * Math.Max(0f, limits.Maximum - startHeight);
            float down = DeadZonePixels + PixelsPerMetre * Math.Max(0f, startHeight - limits.Minimum);
            return Math.Max(-down, Math.Min(up, next));
        }

        /// <summary>
        /// The target height for a vertical pointer motion of <paramref name="deltaPixels"/> (positive: up) since the modifier
        /// went down, starting from <paramref name="startHeight"/>: continuous metres, clamped to the limits.
        /// </summary>
        public static float TargetHeight(float startHeight, float deltaPixels, AltitudeLimits limits)
        {
            float magnitude = Math.Abs(deltaPixels);
            float metres = Math.Max(0f, magnitude - DeadZonePixels) / PixelsPerMetre;
            float target = startHeight + Math.Sign(deltaPixels) * metres;
            return Math.Max(limits.Minimum, Math.Min(limits.Maximum, target));
        }
    }

    /// <summary>A point of a route, with no game types.</summary>
    public struct RoutePoint
    {
        public float X, Y, Z;

        public RoutePoint(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    /// <summary>
    /// Whether a finished route search is the route to the pinned destination, and the route as it is then shown,
    /// compared at the click and flown. The destination is one navmesh node, chosen once when the point was pinned. The
    /// path must end on that node: either the search's own end node is that node, or the path's last point lies on that
    /// node's own surface (a point on an edge or corner it shares with a neighbour). Nothing else is looked up for any
    /// point of the route: on stacked floors or overlapping graphs a node found under or over a point could be another
    /// floor's, so the pathfinder's own points are kept as they are, and only the last is set to the pinned point.
    /// </summary>
    public static class AimRoute
    {
        public const string NoRoute = "no route to that point";

        /// <summary>The route has been asked for and not answered yet (a first search, or one asked again).</summary>
        public const string Pending = "finding the route...";

        /// <summary>The path's last point must be within this horizontal distance of the pinned point (metres).</summary>
        public const float EndTolerance = 0.3f;

        /// <summary>
        /// A last point this close (in three dimensions, metres) to the destination node's own surface lies on it. Measured
        /// natively at 0.00 to 0.03 m (run 20261209T191829Z); another floor is metres away.
        /// </summary>
        public const float OnNodeTolerance = 0.25f;

        /// <param name="complete">The search finished with a complete path and no error.</param>
        /// <param name="path">The pathfinder's own points.</param>
        /// <param name="terminalNode">The node the search itself ended on, or null when the path does not say.</param>
        /// <param name="destinationNode">The node the pinned point was snapped to.</param>
        /// <param name="endToDestinationNode">The distance, in three dimensions, from the path's last point to the destination
        /// node's own surface; float.MaxValue when it cannot be measured.</param>
        /// <param name="destination">The pinned point.</param>
        /// <param name="route">The accepted route, or null.</param>
        /// <returns>Null when the route is accepted, else the refusal.</returns>
        public static string Accept(bool complete, IList<RoutePoint> path, object terminalNode, object destinationNode, float endToDestinationNode,
            RoutePoint destination, out List<RoutePoint> route) =>
            Accept(complete, path, terminalNode, destinationNode, endToDestinationNode, destination, null, out route);

        /// <summary>
        /// <see cref="Accept(bool, IList{RoutePoint}, object, object, float, RoutePoint, out List{RoutePoint})"/> with the
        /// flyer's own ground point: the accepted route begins there, as it ends at the pinned point. The pathfinder's
        /// first point is where it snapped the search's start (with its clearance from the navmesh's edges it can stand
        /// some 13 cm from the flyer), but the order is walked from where the flyer is. A route measured from the snapped
        /// start was quoted that much short or long (run 20261210T180535Z: 2.87 m shown for a 3.0 m walk); from the flyer
        /// it is the length that is walked, drawn and charged.
        /// </summary>
        public static string Accept(bool complete, IList<RoutePoint> path, object terminalNode, object destinationNode, float endToDestinationNode,
            RoutePoint destination, RoutePoint? start, out List<RoutePoint> route)
        {
            route = null;
            if (!complete || path == null || path.Count < 2 || destinationNode == null) return NoRoute;
            bool endsOnDestinationNode = ReferenceEquals(terminalNode, destinationNode) || endToDestinationNode <= OnNodeTolerance;
            if (!endsOnDestinationNode) return NoRoute;
            RoutePoint end = path[path.Count - 1];
            double dx = end.X - destination.X, dz = end.Z - destination.Z;
            if (Math.Sqrt(dx * dx + dz * dz) > EndTolerance) return NoRoute;
            route = new List<RoutePoint>(path);
            route[route.Count - 1] = destination;
            if (start.HasValue) StartAt(route, start.Value);
            return null;
        }

        /// <summary>What to do with a route search that finished without its answer being delivered.</summary>
        public enum Unanswered
        {
            /// <summary>Ask the game for the route again.</summary>
            AskAgain,

            /// <summary>Take the search as it stands (passed through the agent's own smoothing) and judge it.</summary>
            TakeAsItStands,
        }

        /// <summary>
        /// How often one aim's search is asked again before it is taken as it stands (only a confirmed click's search is
        /// asked again). Four until the second freeze's follow-up: in 20261226T052912Z the game's turn-based action
        /// prediction took the agent on twelve frames in a row after a confirming click (frames 3981-3992), the fourth
        /// repeat came at frame 3987 and the click ended as <see cref="AgentBusy"/>, a lost confirmation. As many repeats as
        /// <see cref="MaxNotTaken"/> allows frames: one a frame, about a second at the game's rate.
        /// </summary>
        public const int MaxAskAgain = MaxNotTaken;

        /// <summary>
        /// For how many frames a request the agent did not take is repeated. The game's movement agent takes no new
        /// search while it waits for a path of its own (a move just ordered): it returns nothing, and no answer ever
        /// comes. Such a request is repeated on the following frames; if the agent stays busy this long, the preview
        /// says so instead of waiting for ever.
        /// </summary>
        public const int MaxNotTaken = 30;

        public const string AgentBusy = "the character is still working out a move of its own; try again in a moment";

        /// <summary>Whether a request the agent did not take is repeated (true) or given up with <see cref="AgentBusy"/>.</summary>
        public static bool RepeatNotTaken(int repeated) => repeated < MaxNotTaken;

        /// <summary>
        /// A search that finished without its answer. The game's pathfinder serves one search at a time for each
        /// character's movement agent: when another is started on the same agent (the game's own click prediction
        /// starts one for the acting character whenever the pointer has moved), the earlier one is cancelled if it is
        /// still being calculated ("no path"), and otherwise handed back unsmoothed and without its callback (longer
        /// than the route the game would walk, and ending beside the point). Either way it says nothing about the
        /// route, so it is asked again, a bounded number of times. Taken at its word it was the "no route to that
        /// point" and "the route changed since the preview" refusals seen now and then in turn-based combat (runs
        /// 20261210T180124Z, 20261210T225652Z, 20261211T065558Z; reproduced in 20261211T073252Z).
        /// </summary>
        /// <param name="supersededOnTheAgent">The agent's pathfinder is now serving another search than this one.</param>
        /// <param name="askedAgain">How often this aim's search has been asked again already.</param>
        public static Unanswered OnUnanswered(bool supersededOnTheAgent, int askedAgain) =>
            supersededOnTheAgent && askedAgain < MaxAskAgain ? Unanswered.AskAgain : Unanswered.TakeAsItStands;

        /// <summary>
        /// Makes the route begin at the flyer's ground point as it is now (its height on the navmesh is kept). The route
        /// is walked from where the flyer is when the order is dispatched, so its first piece is measured from there
        /// every time the route is shown, approved or dispatched, not from where the flyer was when the route was found.
        /// </summary>
        public static void StartAt(IList<RoutePoint> route, RoutePoint start)
        {
            if (route == null || route.Count == 0) return;
            route[0] = new RoutePoint(start.X, route[0].Y, start.Z);
        }

        /// <summary>How far to either side of the line of a route's first piece a moving flyer may be while the route is kept (metres).</summary>
        public const float FirstPieceSide = 0.3f;

        /// <summary>
        /// Continuation 2 (Pro review R46): whether a route found for a moving flyer still holds from where the flyer is now:
        /// it is within <see cref="FirstPieceSide"/> of the line through the route's found start and its next point, and has
        /// not reached that next point. A reversal carries the flyer backwards along that line, away from the route; before,
        /// the route was kept only while the straight line to its next point stayed within 0.3 m of the route itself, so it
        /// was searched again after 0.3 m of travel, every few frames, and a click on a frame between searches found nothing to
        /// approve. The straight line from the flyer to the next point must also be walkable (the caller traces it).
        /// </summary>
        public static bool KeepsFirstPiece(RoutePoint foundStart, RoutePoint next, RoutePoint flyer)
        {
            double ax = next.X - foundStart.X, az = next.Z - foundStart.Z;
            double length = Math.Sqrt(ax * ax + az * az);
            if (length < 0.05) return false;
            double ux = ax / length, uz = az / length, px = flyer.X - foundStart.X, pz = flyer.Z - foundStart.Z;
            double along = px * ux + pz * uz, side = Math.Abs(px * uz - pz * ux);
            return along < length - 0.05 && side <= FirstPieceSide;
        }

        /// <summary>The route's horizontal length in metres: what a walk along it is charged.</summary>
        public static float Length(IList<RoutePoint> route)
        {
            double metres = 0d;
            for (int i = 1; route != null && i < route.Count; i++)
            {
                double dx = route[i].X - route[i - 1].X, dz = route[i].Z - route[i - 1].Z;
                metres += Math.Sqrt(dx * dx + dz * dz);
            }

            return (float)metres;
        }
    }

    /// <summary>The order's two legs, in the order they are executed.</summary>
    public enum AimSequence
    {
        /// <summary>No height change: the move alone (at the current height).</summary>
        MoveOnly,

        /// <summary>No horizontal route: the height change alone, above the flyer's own ground point.</summary>
        VerticalOnly,

        /// <summary>
        /// The move and the height change together (Sprint 08): one continuous flight along the route that gains or loses
        /// height as it goes (<see cref="Trajectory"/>), in and out of combat. In turn-based combat its movement is charged
        /// as it is earned (<see cref="ProgressCharge"/>).
        /// </summary>
        Diagonal,
    }

    /// <summary>What the aim's preview shows (Sprint 08): a legal order, a neutral cue (nothing decided yet), or a refusal.</summary>
    public enum AimShown
    {
        Allowed,
        Neutral,
        Refused,
    }

    /// <summary>What the aimed order would do and cost, decided from the game's route and the live turn, changing nothing.</summary>
    public struct AimQuote
    {
        public float FromHeight;
        public float ToHeight;

        /// <summary>
        /// Sprint 16 (owner item 9): when the order was lowered for a low passage, how far along the route its height change is
        /// complete, and the notice it leaves; null when it flies its own straight height change.
        /// </summary>
        public float? ReachByMetres;
        public string Passage;

        /// <summary>
        /// Sprint 16 (owner item 9): even the lowest hover does not fit through a passage on the route, so the order flies to the
        /// near side at the minimum hover, lands there and walks the rest of its route on the ground. The price includes the
        /// landing and the walk; <see cref="ToHeight"/> is the hover it lands from.
        /// </summary>
        public bool LandsToWalk;

        /// <summary>
        /// What the order costs at turn-based prices, charged or not (Pro review R11): real time pays it in elapsed game time.
        /// </summary>
        public float PriceMetres;

        /// <summary>The order is a planned course carried out in stages (CoursePlanner), its cost the sum of theirs.</summary>
        public bool Staged;

        /// <summary>The native ground route's horizontal length in metres (0 for a vertical-only order).</summary>
        public float RouteMetres;

        public float VerticalMetres => Math.Abs(ToHeight - FromHeight);

        public AimSequence Sequence;

        public CombatMode Mode;

        /// <summary>The order spends movement (turn-based combat, on the flyer's own turn).</summary>
        public bool Charged;

        /// <summary>The movement the whole order spends, in metres of walking (route plus a metre per metre of height).</summary>
        public float CostMetres;

        /// <summary>The flyer's movement left this turn, in metres (0 when it is not charged).</summary>
        public float RemainingMetres;

        /// <summary>Why the order would be refused now; null when it would be carried out.</summary>
        public string Refusal;

        public bool Allowed => Refusal == null;

        /// <summary>
        /// The order is not allowed now, but nothing has refused it either (Sprint 08): its route is still being found or
        /// could not be asked for yet (<see cref="AimRoute.Pending"/>, <see cref="AimRoute.AgentBusy"/>), or it would change
        /// nothing (<see cref="AimPlan.NothingToDo"/>). It is drawn with a quiet neutral cue, never as a refusal; a click on
        /// it approves nothing.
        /// </summary>
        public bool Unsettled;

        /// <summary>
        /// The maneuverability pilot's cost and checks for this order (Sprint 07), or null when the pilot does not apply
        /// (off, out of combat, not the flyer's turn, or an unqualified source). When set, <see cref="CostMetres"/> is its total.
        /// </summary>
        public ManeuverCost Pilot;

        /// <summary>The terms the quote was made on (speed, source, flight, turn: FlightApi.OrderTerms), or null when not read.</summary>
        public string Terms;

        /// <summary>The flyer's Fly modifier the check would be rolled with (null: none needed or none readable).</summary>
        public FlyModifier PilotModifier;

        /// <summary>
        /// What the end of the turn would need if the order is flown in full (the turn's flight so far plus this route), or
        /// null when not projected (no pilot, or the order is refused: a refused order shows no hypothetical outcome).
        /// </summary>
        public SustainKind? ProjectedSustain;

        /// <summary>The chance of staying aloft at the turn's end after the order (null: no check, or it cannot be made).</summary>
        public float? ProjectedChance;

        /// <summary>The projected turn end is within the stopping variance of half a move: the actual flight decides.</summary>
        public bool ProjectionNearThreshold;

        /// <summary>The chance the order's one Fly check succeeds, or null when it needs none or it cannot be made.</summary>
        public float? PilotChance => Pilot?.CheckDc != null && PilotModifier != null && PilotModifier.Available
            ? FlyRules.Chance(PilotModifier.Total, Pilot.CheckDc.Value) : (float?)null;
    }

    /// <summary>
    /// What the pilot's check for an order depends on besides the order itself (Sprint 07): the flyer's Fly modifier, and
    /// the maneuvers it failed earlier in this turn (a failed maneuver cannot be tried again in the same turn).
    /// </summary>
    public sealed class PilotCheckContext
    {
        public FlyModifier Modifier;

        public ICollection<string> FailedThisTurn;

        /// <summary>The combat mode the order is made in (a real-time refusal names the round, not the turn).</summary>
        public CombatMode Mode;
    }

    /// <summary>
    /// What the player approved with the click (owner review of Sprint 06, second round). The click is one decision: a
    /// height to start from, a sequence of legs and a cost. Between the click and the order's dispatch the game checks
    /// the route again, which can take over a second, and the order is then made from the situation as it is. Without
    /// this record a height key pressed in that time turned an approved level move into a move followed by a descent
    /// back to the old height, at a higher cost: the newer instruction undone, with movement spent on undoing it. The
    /// order is dispatched only as the click approved it (<see cref="Refusal"/>).
    /// </summary>
    public struct AimApproval
    {
        /// <summary>
        /// The dispatched order may cost this much more than the approved one and still be the approved order (metres):
        /// arithmetic only. A millimetre is a thirtieth of the smallest step the label shows (a tenth of a foot).
        /// </summary>
        public const float CostRounding = 0.001f;

        /// <summary>
        /// A height command was given after the click. It says nothing about the height itself: the command may have
        /// been refused (third owner review of Sprint 06: "the character's height was changed" was shown for a Page
        /// Up that was refused for lack of movement).
        /// </summary>
        public const string HeightInstructed = "a newer height command was given";

        /// <summary>The flyer is not at the height the click was made at, whatever moved it.</summary>
        public const string HeightChanged = "the character's height changed since the click";

        /// <summary>
        /// The line added to the newer command's own message when it ends a waiting flight order. The command's
        /// message (what it cost, or why it was refused) is the player's latest feedback and is never replaced.
        /// </summary>
        public const string PendingCancelled = "Pending flight order cancelled.";

        public const string OrderChanged = "the order is no longer the one that was shown; check it again";

        public const string TermsChanged = "the order's speed, source or turn changed since it was shown; nothing was done: check it again";

        /// <summary>The terms the label showed (speed, source, flight, turn), or null.</summary>
        public string Terms;

        public float FromHeight;
        public float ToHeight;
        public AimSequence Sequence;
        public bool Charged;
        public float CostMetres;

        /// <summary>The pilot's check DC the label showed (null: none). A dispatched order needing a higher one is not the approved order.</summary>
        public int? CheckDc;

        /// <summary>The Fly modifier the label's chance was shown with (null: none shown). A lower one is a worse risk.</summary>
        public int? CheckModifier;

        /// <summary>The maneuvers a failure would block, as shown. A dispatched order that would block another is not the approved order.</summary>
        public string[] CheckKeys;

        /// <summary>The projected turn end the label showed, and its chance (owner review of candidate 2).</summary>
        public SustainKind? ShownSustain;

        public float? ShownSustainChance;

        /// <summary>
        /// The refusal the label showed when the button went down, or null. A click on a label that said "refused"
        /// (still finding the route, the previous order still running) approves nothing, also if the reason has gone
        /// by the time the click is read: it is refused with the reason that was shown, and the next click is made on
        /// a label that says what it will do.
        /// </summary>
        public string ShownRefusal;

        /// <summary>
        /// How long after an allowed price was last on screen a click made while the preview is finding its route again still
        /// approves that price (seconds; Pro review R46). The click is held for its search, and the order then follows the
        /// approval rule as any click does: the same or a better price is carried out, a dearer one is asked once, and a search
        /// that does not return by the click's deadline ends it with nothing spent.
        /// </summary>
        public const float HeldClickWindow = 0.5f;

        /// <summary>Whether a click while the route is being found again approves the price last shown (R46).</summary>
        public static bool HoldsForSearch(bool routePending, float? allowedShownAt, float clickAt) =>
            routePending && allowedShownAt.HasValue && clickAt >= allowedShownAt.Value && clickAt - allowedShownAt.Value <= HeldClickWindow;

        /// <summary>The approval a click gives: the quote as it was shown, from the height the flyer then had.</summary>
        public static AimApproval Of(AimQuote shown) => new AimApproval
        {
            FromHeight = shown.FromHeight, ToHeight = shown.ToHeight, Sequence = shown.Sequence, Charged = shown.Charged, CostMetres = shown.CostMetres,
            CheckDc = shown.Pilot?.CheckDc, ShownRefusal = shown.Refusal,
            CheckModifier = shown.PilotModifier != null && shown.PilotModifier.Available ? shown.PilotModifier.Total : (int?)null,
            CheckKeys = shown.Pilot?.Reasons.Select(r => r.Key).Distinct().ToArray(),
            ShownSustain = shown.ProjectedSustain, ShownSustainChance = shown.ProjectedChance, Terms = shown.Terms,
        };

        /// <summary>The result of <see cref="Refusal"/> is a height instruction newer than the click: the order is cancelled, not offered again.</summary>
        public static bool Cancels(string refusal) => refusal == HeightChanged || refusal == HeightInstructed;

        /// <summary>
        /// Why the order as it would be dispatched now is not the one this click approved, or null when it is.
        /// <list type="bullet">
        /// <item>A height command was given since the click (<paramref name="heightInstructedSince"/>), or the flyer is
        /// not at the height it was approved from: the newer instruction stands and the click is cancelled.</item>
        /// <item>The legs are no longer the approved ones, the order would now be charged when it was not, or it would
        /// cost more than was shown (the flyer drifted from where the route was measured): it needs the player's
        /// approval again, with the new figure on the label.</item>
        /// </list>
        /// A cost that fell is still the approved order.
        /// </summary>
        public string Refusal(AimQuote now, float? heightNow, bool heightInstructedSince) =>
            Refusal(now, heightNow, heightInstructedSince, false);

        // Only the native owner of a still-running order can attest continuity.
        // Rebase the displayed starting height and allow a lower price. Keep
        // target, direction, check, consequences, spell and turn checks intact.
        public string RedirectRefusal(AimQuote now, float? height, bool instructed, bool continuing, bool level)
        {
            if (!continuing || !height.HasValue || instructed) return Refusal(now, height, instructed, true);
            if (!now.Allowed || Terms == "unreadable" || now.Terms != Terms) return TermsChanged;
            var rebased = this;
            rebased.FromHeight = height.Value;
            if (level && Sequence == AimSequence.MoveOnly && now.Sequence == AimSequence.MoveOnly)
                rebased.ToHeight = height.Value;
            else if (Math.Sign(ToHeight - FromHeight) != Math.Sign(now.ToHeight - now.FromHeight))
                return OrderChanged;
            if (Charged && now.Charged && now.CostMetres < CostMetres)
                rebased.CostMetres = now.CostMetres;
            return rebased.Refusal(now, height, false, true);
        }

        public string Refusal(AimQuote now, float? heightNow, bool heightInstructedSince, bool matchDisplayedQuote)
        {
            if (heightInstructedSince) return HeightInstructed;
            if (!heightNow.HasValue || Math.Abs(heightNow.Value - FromHeight) > 0.001f) return HeightChanged;
            if (ShownRefusal != null) return ShownRefusal;
            // The speed it was priced at, its source, its flight and its turn are part of the approval (Codex R1-F3).
            if (Terms != null && !string.Equals(now.Terms, Terms, StringComparison.Ordinal)) return TermsChanged;
            if (now.Sequence != Sequence || Math.Abs(now.ToHeight - ToHeight) > 0.001f || (now.Charged && !Charged)) return OrderChanged;
            if (now.Charged && now.CostMetres > CostMetres + CostRounding)
                return "the order would cost more than was shown (" + FlightPanelText.Feet(now.CostMetres) + ", shown " + FlightPanelText.Feet(CostMetres) + "): the character has moved; check it again";
            // A Fly check the label did not show (or a harder one) is not the approved order either (Codex review of S07-B).
            int? dcNow = now.Pilot?.CheckDc;
            if (dcNow.HasValue && (!CheckDc.HasValue || dcNow.Value > CheckDc.Value))
                return "the order would now need a Fly check of DC " + dcNow.Value + (CheckDc.HasValue ? " (shown DC " + CheckDc.Value + ")" : " that was not shown") + ": the character has moved; check it again";
            // The shown risk is part of the approval (owner review of S07): a lower Fly modifier (a worse chance), or a
            // failure that would now block a maneuver the label did not name, needs a fresh look and click.
            if (dcNow.HasValue && now.PilotModifier != null && now.PilotModifier.Available && (!CheckModifier.HasValue || now.PilotModifier.Total < CheckModifier.Value))
                return "the Fly check's chance is not the one shown (Fly " + FlyCheckText.Signed(now.PilotModifier.Total) + (CheckModifier.HasValue ? ", shown " + FlyCheckText.Signed(CheckModifier.Value) : "") + "): check it again";
            // The turn's end the order leads to is part of the decision (owner review of candidate 2): a worse forecast (a
            // check where none was shown, a harder one, a lower chance) needs a fresh click; a cheaper order with the same
            // forecast is still the approved one.
            // A chance that can no longer be read (the check could not be made: a landing) counts as none at all.
            if (now.ProjectedSustain.HasValue && (!ShownSustain.HasValue || SustainRules.Severity(now.ProjectedSustain.Value) > SustainRules.Severity(ShownSustain.Value)
                || (SustainRules.Severity(now.ProjectedSustain.Value) == SustainRules.Severity(ShownSustain.Value) && SustainRules.Dc(now.ProjectedSustain.Value).HasValue
                    && ShownSustainChance.HasValue && (now.ProjectedChance ?? 0f) < ShownSustainChance.Value - 0.0001f)))
                return "the turn's end after this order is not the one shown (now " + SustainRules.Name(now.ProjectedSustain.Value).ToLowerInvariant() + "): check it again";
            if (dcNow.HasValue)
            {
                string[] shownKeys = CheckKeys;
                string added = now.Pilot.Reasons.Select(r => r.Key).FirstOrDefault(k => shownKeys == null || !shownKeys.Contains(k));
                if (added != null) return "a failure would now also block " + added + "s " + ManeuverEligibility.BlockedFor(now.Mode) + ", which was not shown: check it again";
            }

            if (matchDisplayedQuote)
            {
                AimApproval current = Of(now);
                if (Charged != current.Charged || Math.Abs(CostMetres - current.CostMetres) > CostRounding
                    || CheckDc != current.CheckDc || CheckModifier != current.CheckModifier || ShownSustain != current.ShownSustain
                    || ShownSustainChance != current.ShownSustainChance
                    || !new HashSet<string>(CheckKeys ?? new string[0]).SetEquals(current.CheckKeys ?? new string[0]))
                    return OrderChanged;
            }
            return null;
        }
    }

    /// <summary>What the aim preview draws for one plan.</summary>
    public struct AimPresentation
    {
        /// <summary>The verified ground route from the flyer to the footprint, as a polyline.</summary>
        public bool Route;

        /// <summary>The ring on the reference surface under the destination (secondary).</summary>
        public bool Footprint;

        /// <summary>The vertical cue from the footprint up to the chosen altitude.</summary>
        public bool Vertical;

        /// <summary>The primary destination marker, at the aerial endpoint.</summary>
        public bool Endpoint;
    }

    /// <summary>
    /// How an aimed destination is presented (Sprint 06, charter 1.2). The destination the player chooses is the point in
    /// the air: its marker is the primary one, a subtle footprint ring shows the horizontal position on the reference
    /// surface, and a vertical cue joins the two. Out of combat nothing else is drawn: no line from the flyer to the ground
    /// point (it read as a ground move followed by a jump) and none to the aerial point. In turn-based combat the verified
    /// ground route is drawn as well, because its shape and length are what the turn's movement pays for. This is
    /// presentation only: the same route is searched, validated, compared at the click and flown in both modes.
    /// </summary>
    public static class AimPreview
    {
        public static void PlaceLabel(float screenWidth, float screenHeight, bool combat, bool pad, float left,
            float width, float height, float[] status, ref float x, ref float y)
        {
            const float gap = 6f;
            float top = combat && !pad ? screenHeight * 0.11f : 4f;
            float bottom = screenHeight * (combat ? 0.70f : 0.76f);
            float right = screenWidth - width - 4f;
            x = Math.Max(left, Math.Min(right, x));
            y = Math.Max(top, Math.Min(bottom - height, y));
            if (status == null || status.Length < 4) return;
            float beside = status[0] + status[2] + gap, below = status[1] + status[3] + gap;
            if (x >= beside || x + width <= status[0] || y >= below || y + height <= status[1]) return;
            if (beside <= right) x = beside;
            else if (below + height <= bottom) y = below;
            else if (status[1] - height - gap >= top) y = status[1] - height - gap;
        }

        /// <summary>The opacity of the footprint ring and of the vertical cue relative to the endpoint marker (1).</summary>
        public const float FootprintOpacity = 0.45f;

        public const float VerticalOpacity = 0.7f;

        /// <summary>How long the confirmation marker of an order that has no later leg (a height change alone) stays, in seconds.</summary>
        public const float ConfirmationSeconds = 1f;

        public static AimPresentation For(CombatMode mode) => new AimPresentation
        {
            Route = mode == CombatMode.TurnBased,
            Footprint = true,
            Vertical = true,
            Endpoint = true,
        };

        /// <summary>
        /// Why the confirmation marker of a committed order is removed now, or null while it stays. The marker stands at
        /// the order's aerial endpoint while the order is being carried out (<paramref name="orderRunning"/>: a later leg
        /// of it is still pending), or for <see cref="ConfirmationSeconds"/> when the order was complete at the click. It
        /// never outlives the situation it was given in: another selection, another combat mode, the game leaving ordinary
        /// play, a switch to the gamepad or the flight ending removes it at once. (Stop, Hold and a newer order end it
        /// where they are heard, in the command hooks: <see cref="MarkerStopped"/>.)
        /// </summary>
        public static string MarkerEnds(bool hadLaterLeg, bool orderRunning, float secondsShown, bool sameSelection, bool sameMode, bool ordinaryPlay, bool sameFlight, bool mouseMode = true)
        {
            if (!ordinaryPlay) return "the game left ordinary play";
            if (!mouseMode) return "the game switched to the gamepad";
            if (!sameFlight) return "the flight ended";
            if (!sameSelection) return "the selection changed";
            if (!sameMode) return "the combat mode changed";
            if (hadLaterLeg) return orderRunning ? null : "the order is over";
            return secondsShown >= ConfirmationSeconds ? "shown" : null;
        }

        /// <summary>
        /// Why the confirmation ends when something else is asked of its character: the game's Stop or Hold ("stopped") or
        /// any command Flight did not issue. This holds for a height change that was complete at the click too: its
        /// moment of confirmation does not outlast the player's next instruction.
        /// </summary>
        public static string MarkerStopped(string what) => what == "stopped" ? "the character was stopped" : "the character was given another order";
    }

    /// <summary>
    /// The movement a combined order was approved for (owner review of Sprint 06). The order is approved once, before
    /// either leg, against the turn's movement left: its previewed route plus its height change. The route is then walked
    /// by the game, which charges what it walked, and that is not the previewed length to the millimetre. Measured on a
    /// route of one straight piece: between 4.9 cm less and 1.4 cm more, in 117 orders. A route of several pieces is
    /// walked piece by piece and each new start costs a little more: up to about 8 cm more on six pieces. Without a rule
    /// for that difference an order approved with exactly its quote could walk and then find too little left for its
    /// height change. The rule (<see cref="Settle"/>): the height change on arrival is settled against this approval,
    /// not against whatever the walk left.
    /// <list type="bullet">
    /// <item>The walk was charged the previewed route or less: nothing to settle. The height change is charged in full
    /// and the order costs its displayed total or less.</item>
    /// <item>The walk was charged more than the route, by no more than <see cref="RouteVarianceMetres"/> for each
    /// straight piece of the route and no more than the height change itself: it is still the approved route. The
    /// excess is not charged again, so the height change is carried out and the order as a whole costs exactly its
    /// displayed total, never more.</item>
    /// <item>The walk was charged more than that, or the character's speed is no longer the speed the order was
    /// approved at (an effect on the way): the approval no longer measures the turn. Nothing is settled or forgiven;
    /// the height change is decided by the ordinary rule, as it was before this rule existed: carried out at its
    /// ordinary cost when the movement left covers it, refused with that reason when it does not.</item>
    /// </list>
    /// Whatever the turn was charged between the approval and the arrival counts as the walk: within the bound a debit
    /// from elsewhere cannot be told from the walk's own, and is settled like it.
    /// </summary>
    public sealed class OrderReservation
    {
        /// <summary>
        /// For each straight piece of the route, the most by which the native walk's charge may exceed the previewed
        /// route and still be settled as that route (metres). Measured: 1.4 cm at most on one piece (117 orders), about
        /// 8 cm on six (docs/evidence/s06).
        /// </summary>
        public const float RouteVarianceMetres = 0.05f;

        /// <summary>Speeds within this fraction of each other are the same speed (float noise).</summary>
        public const float SameSpeedFraction = 0.001f;

        /// <summary>The bound's own rounding (metres): seconds turned into metres do not land on the bound exactly.</summary>
        public const float BoundRounding = 0.0001f;

        /// <summary>
        /// The longest movement tick that can be taken as the native walk's own stopping variance (seconds): a tick longer
        /// than this (a frame hitch) is not allowed for more. Twentieth of a second.
        /// </summary>
        public const float MaxVarianceTickSeconds = 0.05f;

        public OrderReservation(float routeMetres, float verticalMetres, float speedMetresPerSecond, float remainingSecondsAtApproval, int routePieces = 1)
        {
            RouteMetres = Math.Max(0f, routeMetres);
            VerticalMetres = Math.Abs(verticalMetres);
            SpeedMetresPerSecond = speedMetresPerSecond;
            RemainingSecondsAtApproval = remainingSecondsAtApproval;
            RoutePieces = Math.Max(1, routePieces);
        }

        public float RouteMetres { get; }

        public float VerticalMetres { get; }

        /// <summary>The unit's speed at the approval: the reservation is kept in the units the quote showed.</summary>
        public float SpeedMetresPerSecond { get; }

        public float RemainingSecondsAtApproval { get; }

        /// <summary>The straight pieces the route is walked in (at least one).</summary>
        public int RoutePieces { get; }

        /// <summary>
        /// Movement Flight itself charged during the order apart from the walk (the maneuverability pilot's turn charges),
        /// in metres: it is not part of what the walk was charged (owner review of candidate 2).
        /// </summary>
        public float FlightChargedMetres { get; private set; }

        /// <summary>The longest movement tick observed during this order's own walk (seconds; zero: none observed).</summary>
        public float LongestWalkTickSeconds { get; private set; }

        /// <summary>The engine's movement time for the turn when the order was approved (native evidence; null: not recorded).</summary>
        public float? TimeMovedAtApproval { get; set; }

        /// <summary>
        /// The walk's own movement time as the engine counted it (TurnController.TimeMoved's growth since the approval),
        /// recorded as the order arrives; null when not known. Movement spent on anything else never shows here.
        /// </summary>
        public float? WalkSeconds { get; private set; }

        /// <summary>The engine's own count of the walk's movement time (seconds), recorded as the order arrives.</summary>
        public void RecordWalkTime(float seconds)
        {
            if (!float.IsNaN(seconds)) WalkSeconds = Math.Max(0f, seconds);
        }

        /// <summary>How much of an excess the walk's own movement time must explain, at most, to be forgiven (5 mm of arithmetic).</summary>
        public const float ExplainToleranceMetres = 0.002f;

        /// <summary>Flight charged this much movement for the order outside the walk (a turn charge).</summary>
        public void RecordFlightCharge(float metres)
        {
            if (metres > 0f) FlightChargedMetres += metres;
        }

        /// <summary>
        /// One tick of the order's own walk, as the engine counted it (TurnController.TimeMoved grew by this much while the
        /// walk ran). The walk can stop up to one such tick past its point: the bound for each piece allows for the longest.
        /// </summary>
        public void ObserveWalkTick(float seconds)
        {
            if (seconds > LongestWalkTickSeconds && !float.IsNaN(seconds)) LongestWalkTickSeconds = seconds;
        }

        /// <summary>
        /// The variance allowed for each straight piece: 5 cm (Sprint 06's measurement), or one observed walk tick at the
        /// approval's speed if longer (a tick at 30 ft and 60 frames a second is 5.08 cm), never more than one tick of
        /// <see cref="MaxVarianceTickSeconds"/>.
        /// </summary>
        public float VariancePerPieceMetres => Math.Max(RouteVarianceMetres, Math.Min(LongestWalkTickSeconds, MaxVarianceTickSeconds) * Math.Max(0f, SpeedMetresPerSecond));

        /// <summary>The displayed maximum: the whole order's cost in metres.</summary>
        public float TotalMetres => RouteMetres + VerticalMetres + FlightChargedMetres;

        /// <summary>
        /// The most the walk's charge may exceed the route and be settled: the bound for each piece of the route, and
        /// never more than the height change (more could not be made good, and the total would be exceeded).
        /// </summary>
        public float SettledUpToMetres => Math.Min(VariancePerPieceMetres * RoutePieces, VerticalMetres);

        /// <summary>
        /// What the walk was charged since the approval, in metres at the approval's speed: the turn's drop in movement less
        /// what Flight itself charged meanwhile. Anything else spent meanwhile counts against the walk, so it is never
        /// forgiven beyond the bound (another action's resources are not restored).
        /// </summary>
        public float WalkedMetres(float remainingSecondsNow) => (RemainingSecondsAtApproval - remainingSecondsNow) * SpeedMetresPerSecond - FlightChargedMetres;

        /// <summary>Settles the arrival from the turn's movement left and the unit's speed as they are now.</summary>
        public OrderSettlement Settle(float remainingSecondsNow, float speedNow)
        {
            float walked = WalkedMetres(remainingSecondsNow);
            if (!(SpeedMetresPerSecond > 0f) || !(speedNow > 0f) || Math.Abs(speedNow - SpeedMetresPerSecond) > SameSpeedFraction * SpeedMetresPerSecond)
                return new OrderSettlement(OrderSettlement.SpeedChanged, 0f, walked);
            float over = walked - RouteMetres;
            if (over <= 0f) return new OrderSettlement(OrderSettlement.AsWalked, 0f, walked);
            // A tenth of a millimetre for the arithmetic: an excess exactly at the bound is within it.
            if (over > SettledUpToMetres + BoundRounding) return new OrderSettlement(OrderSettlement.BeyondBound, 0f, walked);
            // With the engine's own count of the walk, only the excess that count explains is the walk's: movement spent on
            // anything else meanwhile is never forgiven (owner review of candidate 2).
            if (WalkSeconds.HasValue)
            {
                float explained = Math.Max(0f, WalkSeconds.Value * SpeedMetresPerSecond - RouteMetres);
                if (over > explained + ExplainToleranceMetres) return new OrderSettlement(OrderSettlement.Unexplained, 0f, walked);
            }

            return new OrderSettlement(OrderSettlement.Settled, over / SpeedMetresPerSecond, walked);
        }
    }

    /// <summary>How an approved order's arrival was settled (<see cref="OrderReservation.Settle"/>).</summary>
    public struct OrderSettlement
    {
        public const string AsWalked = "as walked";
        public const string Settled = "settled";
        public const string BeyondBound = "not settled: the walk was charged more than the approved route allows for";
        public const string SpeedChanged = "not settled: the speed changed since the approval";

        public const string Unexplained = "not settled: movement was spent on something else during the walk";

        public OrderSettlement(string outcome, float forgivenSeconds, float walkedMetres)
        {
            Outcome = outcome;
            ForgivenSeconds = forgivenSeconds;
            WalkedMetres = walkedMetres;
        }

        /// <summary>One of the outcomes above; null when there was nothing to settle (no approval, not the unit's turn).</summary>
        public string Outcome { get; }

        /// <summary>The part of the walk's charge beyond the previewed route that is not charged again (seconds).</summary>
        public float ForgivenSeconds { get; }

        public float WalkedMetres { get; }
    }

    /// <summary>
    /// The turn's budget as an approved order's arrival sees it: the seconds the walk was charged beyond its previewed
    /// route (<see cref="OrderReservation.Settle"/>) count as still there for the height change's affordability, and are
    /// taken off what the height change then spends, once. Everything else is the turn's own budget.
    /// </summary>
    public sealed class SettledBudget : IMovementBudget
    {
        private readonly IMovementBudget inner;
        private float forgiven;

        public SettledBudget(IMovementBudget inner, float forgivenSeconds)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            forgiven = Math.Max(0f, forgivenSeconds);
        }

        /// <summary>The seconds not charged again so far (0 until the height change is spent).</summary>
        public float ForgivenSeconds { get; private set; }

        public bool IsActing(string unitId) => inner.IsActing(unitId);

        public float RemainingSeconds(string unitId) => inner.RemainingSeconds(unitId) + forgiven;

        public float SpeedMetresPerSecond(string unitId) => inner.SpeedMetresPerSecond(unitId);

        public void Spend(string unitId, float seconds)
        {
            float waived = Math.Min(forgiven, Math.Max(0f, seconds));
            forgiven -= waived;
            ForgivenSeconds += waived;
            inner.Spend(unitId, seconds - waived);
        }

        public object TurnIdentity(string unitId) => inner.TurnIdentity(unitId);
    }

    /// <summary>
    /// The height change that completes an approved combined order, as the game adapter carries it out: settled against
    /// the approval, then the ordinary command on the settled budget. One path for the product and its tests.
    /// </summary>
    public static class ApprovedOrder
    {
        /// <summary>
        /// Carries out the arrival's height change to <paramref name="target"/> (null lands). With no
        /// <paramref name="reservation"/>, or outside the unit's own turn in turn-based combat, it is the ordinary command.
        /// </summary>
        public static ControlResult Arrive(FlightControls controls, IFlightBody body, float? target, ControlContext context, OrderReservation reservation, out OrderSettlement settlement)
        {
            settlement = default(OrderSettlement);
            if (controls == null) throw new ArgumentNullException(nameof(controls));
            IMovementBudget turn = context.Budget;
            if (reservation == null || body == null || context.Mode != CombatMode.TurnBased || turn == null || !turn.IsActing(body.Id))
                return controls.ExecuteTo(body, target, context);

            settlement = reservation.Settle(turn.RemainingSeconds(body.Id), turn.SpeedMetresPerSecond(body.Id));
            if (!(settlement.ForgivenSeconds > 0f)) return controls.ExecuteTo(body, target, context);
            var settled = new SettledBudget(turn, settlement.ForgivenSeconds);
            context.Budget = settled; // the caller's context is its own copy
            ControlResult result = controls.ExecuteTo(body, target, context);

            // What was spent is what the turn was charged: the part of the walk's charge not charged again is not in it.
            // The receipt likewise (ControlResult.WithWaived): the cost a message reports is what the turn was charged.
            return settled.ForgivenSeconds > 0f ? result.WithWaived(settled.ForgivenSeconds) : result;
        }
    }

    /// <summary>The combined order's rules: one quote for the route and the height change, refused before either leg.</summary>
    public static class AimPlan
    {
        /// <summary>A destination this close (horizontally, metres) to the flyer's ground point is a vertical-only order.</summary>
        public const float VerticalOnlyRadius = 0.5f;

        /// <summary>
        /// How an order is flown for a route length and a height change: a move with a height change is one continuous
        /// flight (<see cref="AimSequence.Diagonal"/>), in and out of combat. Level travel and a change of height alone stay
        /// their own cases.
        /// </summary>
        public static AimSequence SequenceFor(float routeMetres, float fromHeight, float toHeight, bool turnBased = false)
        {
            bool moves = routeMetres > 0f;
            if (!moves) return AimSequence.VerticalOnly;
            return toHeight == fromHeight ? AimSequence.MoveOnly : AimSequence.Diagonal;
        }

        /// <summary>
        /// The quote for an airborne flyer's aimed order. <paramref name="routeProblem"/> is why the native route cannot be
        /// used (no path, a partial path, not computed yet), or null. In turn-based combat the order is charged on the flyer's
        /// own turn only, and refused unless the movement left covers the route and the height change together.
        /// </summary>
        public static AimQuote Quote(float fromHeight, float toHeight, float routeMetres, string routeProblem, CombatMode mode, bool ownTurn,
            float remainingMetres, string otherRefusal = null) => Quote(fromHeight, toHeight, routeMetres, routeProblem, mode, ownTurn, remainingMetres, otherRefusal, null);

        /// <summary>
        /// <see cref="Quote(float, float, float, string, CombatMode, bool, float, string)"/> with the maneuverability pilot's
        /// cost (<paramref name="pilot"/>, null when it does not apply): a charged order then costs the pilot's total (the
        /// route once, twice the rise, the descent, the turn charges) and carries its checks.
        /// </summary>
        public static AimQuote Quote(float fromHeight, float toHeight, float routeMetres, string routeProblem, CombatMode mode, bool ownTurn,
            float remainingMetres, string otherRefusal, ManeuverCost pilot) => Quote(fromHeight, toHeight, routeMetres, routeProblem, mode, ownTurn, remainingMetres, otherRefusal, pilot, null);

        /// <summary>
        /// The quote with the pilot's check context: an order that needs a Fly check is refused before the click when the
        /// check cannot be made (an input missing: no modifier is made up) or when it is a maneuver the flyer failed earlier
        /// in this turn.
        /// </summary>
        public static AimQuote Quote(float fromHeight, float toHeight, float routeMetres, string routeProblem, CombatMode mode, bool ownTurn,
            float remainingMetres, string otherRefusal, ManeuverCost pilot, PilotCheckContext check) =>
            Quote(fromHeight, toHeight, routeMetres, routeProblem, mode, ownTurn, remainingMetres, otherRefusal, pilot, check, FlightRates.Wings);

        /// <summary>
        /// The quote with the flight source's rates (Sprint 13): with the pilot off a charged order costs the route plus the
        /// height at the source's rates (<see cref="FlightRates.Ordinary"/>); the Wings' rates are 0.1.2's.
        /// </summary>
        public static AimQuote Quote(float fromHeight, float toHeight, float routeMetres, string routeProblem, CombatMode mode, bool ownTurn,
            float remainingMetres, string otherRefusal, ManeuverCost pilot, PilotCheckContext check, FlightRates rates)
        {
            var quote = new AimQuote
            {
                FromHeight = fromHeight,
                ToHeight = toHeight,
                RouteMetres = Math.Max(0f, routeMetres),
                Mode = mode,
            };
            quote.Sequence = SequenceFor(quote.RouteMetres, fromHeight, toHeight, mode == CombatMode.TurnBased);
            quote.Charged = mode == CombatMode.TurnBased && ownTurn;
            // In real-time combat the pilot still judges the order (its check, its maneuvers' failures), though nothing is
            // charged against a turn: its price is paid in game time instead (Pro review R11/R12).
            quote.Pilot = quote.Charged || mode == CombatMode.RealTime ? pilot : null;
            quote.PriceMetres = quote.Pilot != null ? quote.Pilot.TotalMetres : rates.Ordinary(quote.RouteMetres, fromHeight, toHeight);
            quote.CostMetres = !quote.Charged ? 0f : quote.Pilot != null ? quote.Pilot.TotalMetres : rates.Ordinary(quote.RouteMetres, fromHeight, toHeight);
            quote.RemainingMetres = quote.Charged ? Math.Max(0f, remainingMetres) : 0f;
            // Known refusals come before anything still undecided (independent review of Sprint 08 A): another character's
            // turn, and a height change that alone costs more than the movement left whatever the route (every order costs
            // at least its height change), are refused even while the route is still being found.
            if (otherRefusal != null) quote.Refusal = otherRefusal;
            else if (mode == CombatMode.TurnBased && !ownTurn) quote.Refusal = "it is not this character's turn";
            else if (routeProblem != null && quote.Charged && HeightAloneMetres(quote, pilot, rates) > quote.RemainingMetres)
                quote.Refusal = "not enough movement left: " + FlightPanelText.Feet(HeightAloneMetres(quote, pilot, rates)) + " needed for the height alone, " + FlightPanelText.Feet(quote.RemainingMetres) + " left";
            else if (routeProblem != null) quote.Refusal = routeProblem;
            else if (quote.Sequence == AimSequence.VerticalOnly && quote.VerticalMetres == 0f) quote.Refusal = NothingToDo;
            else if (quote.Charged && quote.CostMetres > quote.RemainingMetres)
                quote.Refusal = "not enough movement left: " + FlightPanelText.Feet(quote.CostMetres) + " needed, " + FlightPanelText.Feet(quote.RemainingMetres) + " left";
            // With the check's context (the flyer's modifier and failures this turn), an order that cannot be tried is refused.
            if (quote.Pilot?.CheckDc != null && check != null)
            {
                quote.PilotModifier = check.Modifier;
                if (quote.Refusal == null) quote.Refusal = PilotCheckRefusal(quote.Pilot, check);
            }

            quote.Unsettled = quote.Refusal != null && otherRefusal == null && (quote.Refusal == AimRoute.Pending || quote.Refusal == AimRoute.AgentBusy || quote.Refusal == NothingToDo);
            return quote;
        }

        /// <summary>The refusal of a new order while the character's previous flight order is still being carried out.</summary>
        public const string Busy = "the previous flight order is still being carried out; wait for it, or stop the character first";

        // The least any route could cost for the height change alone: a climb under the pilot at least twice its rise
        // (max(H, V) + V); otherwise the height change at the source's rates (a descent under the pilot: its share).
        private static float HeightAloneMetres(AimQuote quote, ManeuverCost pilot, FlightRates rates) =>
            pilot != null && quote.ToHeight > quote.FromHeight ? 2f * quote.VerticalMetres
            : pilot != null ? quote.VerticalMetres * pilot.DescentShare
            : rates.Height(quote.FromHeight, quote.ToHeight);

        /// <summary>An order to the point the character is at, at the height it is at: it would change nothing.</summary>
        public const string NothingToDo = "nothing to do: that is where the character is";

        /// <summary>The label's neutral line for an aim at the character's own point and height.</summary>
        public const string CurrentHeightHint = "the current height: move the mouse up or down";

        /// <summary>How the preview is drawn for a quote: allowed (green), neutral (a quiet cue) or refused (red).</summary>
        public static AimShown Shown(AimQuote quote) => quote.Allowed ? AimShown.Allowed : quote.Unsettled ? AimShown.Neutral : AimShown.Refused;

        /// <summary>The label at the elevated endpoint: the target height, then the cost line or the refusal.</summary>
        /// <summary>Why an order needing a Fly check cannot be tried now (a failed maneuver this turn, a check that cannot be made), or null.</summary>
        public static string PilotCheckRefusal(ManeuverCost pilot, PilotCheckContext check)
        {
            if (pilot?.CheckDc == null) return null;
            if (check?.FailedThisTurn != null)
            {
                foreach (ManeuverReason reason in pilot.Reasons)
                {
                    if (check.FailedThisTurn.Contains(reason.Key)) return "a failed " + reason.Key + " cannot be tried again " + ManeuverEligibility.RetryAfter(check.Mode) + FailedAlternatives(reason.Key, check.Mode);
                }
            }

            if (check?.Modifier == null) return "the Fly check cannot be made: the Fly modifier could not be read";
            if (!check.Modifier.Available) return "the Fly check cannot be made: " + check.Modifier.Missing + " unavailable";
            return null;
        }

        /// <summary>
        /// What remains open after a failed maneuver (owner item 6): the restriction is the turn's, so the player is told which
        /// orders still fly and when it ends. A turn is measured from the heading the flyer arrived with.
        /// </summary>
        public static string FailedAlternatives(string key) => FailedAlternatives(key, CombatMode.TurnBased);

        /// <summary>The same in <paramref name="mode"/>: in real time the maneuver opens again when the flyer's round completes (Sprint 18).</summary>
        public static string FailedAlternatives(string key, CombatMode mode)
        {
            string when = mode == CombatMode.RealTime ? "when this flyer's round of combat time completes" : "next turn";
            switch (key)
            {
                case "sharp turn":
                case "reversal":
                    return ". Fly on within 45° of your heading, change height in place or land; turning is open again " + when;
                case "steep climb":
                    return ". Climb no steeper than the distance flown, fly level or descend; steep climbs are open again " + when;
                default:
                    return "; it is open again " + when;
            }
        }

        /// <summary>
        /// Adds to <paramref name="quote"/> what the end of the turn would need if the order is flown in full: the turn's
        /// flight so far (<paramref name="airborneBefore"/>) plus the route. Only for an allowed order under the pilot.
        /// </summary>
        public static void Project(ref AimQuote quote, float airborneBefore, float? normalMoveMetres, bool automaticHover, FlyModifier modifier)
        {
            quote.ProjectedSustain = null;
            quote.ProjectedChance = null;
            quote.ProjectionNearThreshold = false;
            if (quote.Pilot == null || !quote.Allowed) return;
            float after = airborneBefore + quote.Pilot.RouteMetres;
            SustainKind kind = SustainRules.Classify(true, after, normalMoveMetres, automaticHover);
            quote.ProjectedSustain = kind;
            int? dc = SustainRules.Dc(kind);
            quote.ProjectedChance = dc.HasValue && modifier != null && modifier.Available ? FlyRules.Chance(modifier.Total, dc.Value) : (float?)null;
            quote.ProjectionNearThreshold = normalMoveMetres.HasValue && Math.Abs(after - normalMoveMetres.Value / 2f) <= ProjectionVarianceMetres;
        }

        /// <summary>Within this of half a move the projection may go either way with the walk's normal stopping variance.</summary>
        public const float ProjectionVarianceMetres = 0.15f;

        /// <summary>The label's projection line, or null.</summary>
        public static string ProjectionText(AimQuote quote)
        {
            if (!quote.ProjectedSustain.HasValue || !quote.Allowed) return null;
            SustainKind kind = quote.ProjectedSustain.Value;
            int? dc = SustainRules.Dc(kind);
            string text = "after this order, turn end: " + SustainRules.Name(kind) + (dc.HasValue
                ? " · DC " + dc.Value + " · " + (quote.ProjectedChance.HasValue ? FlyCheckText.Percent(quote.ProjectedChance.Value) + " to stay up · failure lands here" : "the check cannot be made: lands at turn end")
                : " · no check at turn end");
            return text + (quote.ProjectionNearThreshold ? " (close to half a move: the actual flight decides)" : "");
        }

        private static string PluralKey(string key) => key == "sharp turn" ? "sharp turns" : key == "reversal" ? "reversals" : key == "steep climb" ? "steep climbs" : key;

        public static string Label(AimQuote quote) => Label(quote, false);

        public static string Label(AimQuote quote, bool destination)
        {
            string height = quote.ToHeight.ToString("0.0") + " m";
            if (quote.Unsettled)
            {
                string hint = destination ? "current height · PageUp / PageDown or Ctrl + mouse to adjust" : CurrentHeightHint;
                return height + " · " + (quote.Refusal == NothingToDo ? hint : quote.Refusal);
            }
            if (!quote.Allowed) return height + " · refused: " + quote.Refusal;
            if (quote.Mode == CombatMode.OutOfCombat) return height + " · free out of combat";
            // Real time (Sprint 18, R1-F3): no turn movement, but the pilot's check and its consequence are shown as in turn-based combat.
            if (quote.Mode == CombatMode.RealTime) return height + " · real time: takes game time, no turn movement" + PilotRisk(quote, " · ");
            if (!quote.Charged) return height + " · no movement cost";
            // Subtract in metres before formatting. Only horizontal travel
            // has a native final step whose length can differ from the quote.
            string cost = destination
                ? height + " · Cost " + FlightPanelText.Feet(quote.CostMetres)
                    + (quote.Sequence == AimSequence.VerticalOnly ? " · Left " : " · Est. left ")
                    + FlightPanelText.Feet(Math.Max(0f, quote.RemainingMetres - quote.CostMetres))
                : height + " · costs " + FlightPanelText.Feet(quote.CostMetres) + " of " + FlightPanelText.Feet(quote.RemainingMetres) + " left";
            if (quote.Pilot == null) return cost;
            // The pilot's breakdown, and its check (the order's one roll) when it needs one.
            return cost + (destination ? "\n(" : " (") + quote.Pilot.Breakdown() + ")" + PilotRisk(quote, " · ");
        }

        // The order's one Fly check, its chance and what a failure blocks, in the quote's combat mode ("" when none is needed).
        private static string PilotRisk(AimQuote quote, string separator)
        {
            if (quote.Pilot == null || !quote.Pilot.CheckDc.HasValue) return "";
            return separator + "Fly check DC " + quote.Pilot.CheckDc.Value + " (" + string.Join(", ", quote.Pilot.Reasons.Select(r => r.What).ToArray()) + ")"
                + (quote.PilotChance.HasValue ? ": Fly " + FlyCheckText.Signed(quote.PilotModifier.Total) + ", " + FlyCheckText.Percent(quote.PilotChance.Value) + " to succeed; on a failure the order is not carried out"
                    + " and " + string.Join(" and ", quote.Pilot.Reasons.Select(r => PluralKey(r.Key)).Distinct().ToArray()) + " are blocked " + ManeuverEligibility.BlockedFor(quote.Mode) : " · chance unavailable");
        }
    }
}
