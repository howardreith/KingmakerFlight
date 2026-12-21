using System;
using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One phase of an injected preview sweep. A marker can precede its first GUI repaint.</summary>
    public sealed class CaptionCoverage
    {
        public int Visible { get; private set; }
        public int Fresh { get; private set; }
        public int Invalid { get; private set; }
        public bool Passed => Fresh > 0 && Invalid == 0;

        public void Observe(int frame, int repaint, float[] rect, float width, float bottom, bool firstAfterGap)
        {
            Visible++;
            if (repaint <= 0 || repaint > frame || frame - repaint > 1)
            {
                // On reacquisition the last rectangle can belong to the
                // preceding gesture. It never counts towards coverage.
                if (!firstAfterGap) Invalid++;
                return;
            }
            if (rect == null || rect.Length != 4 || !(rect[0] >= 0f && rect[1] >= 0f && rect[2] > 0f && rect[3] > 0f
                && rect[0] + rect[2] <= width && rect[1] + rect[3] <= bottom))
            {
                Invalid++;
                return;
            }
            Fresh++;
        }
    }

    /// <summary>
    /// The judgements of the s08-aim-steady scenario that need nothing of the game, as pure rules (offline tests cover
    /// them): what one frame of a sweep is counted as, what a neutral or allowed frame of the vertical aim is, when the
    /// recovery after an unreachable point was seen, whether the competing search went through Flight's retry limit,
    /// whether the filmed sweep produced its clip, and what the posted mouse moves did to Unity's pointer.
    /// </summary>
    public static class AimSteadyRules
    {
        /// <summary>The label's words for an aim at the flyer's own point and height (AimPlan.CurrentHeightHint begins with them).</summary>
        public const string CurrentHeightWords = "the current height";

        /// <summary>The label's words while the agent is busy with other searches (AimRoute.AgentBusy contains them).</summary>
        public const string AgentBusyWords = "still working out a move of its own";

        /// <summary>How close the drawn marker must be to the flyer's measured height to be at that height (metres).</summary>
        public const float SameHeightMetres = 0.05f;

        /// <summary>How close the aimed height must be to the flyer's own altitude to be that altitude (metres; aims are whole metres).</summary>
        public const float SameTargetMetres = 0.01f;

        /// <summary>The allowed frames the vertical aim must show on each side of the flyer's own height.</summary>
        public const int AllowedFramesEachSide = 10;

        /// <summary>The allowed frames the vertical aim must show in all (its sweep is 240 frames).</summary>
        public const int AllowedFramesInAll = 31;

        /// <summary>Frames of a sweep allowed to show no marker: the press's first frame, before the first draw, and one more.</summary>
        public const int MaxUndrawnFrames = 2;

        /// <summary>How far a renderer's colour channel may be from the product's colour and still be that colour.</summary>
        public const float ColourTolerance = 0.06f;

        /// <summary>The travel of Unity's pointer, in pixels, below which the posted moves do not count as moving it.</summary>
        public const float PointerTravelThresholdPixels = 100f;

        /// <summary>The share of the sweep's frames on which Unity's pointer must be on the posted path for the path to count.</summary>
        public const float PointerFollowedShare = 0.9f;

        /// <summary>How far from the posted height Unity's pointer may be on a frame and still be on the posted path (pixels).</summary>
        public const float PointerOnPathPixels = 10f;

        /// <summary>
        /// What one frame is counted as: "none", "allowed", "neutral" or "refused". A product that reports its drawn state
        /// (Sprint 08) is taken at that report, and no report means nothing is drawn: its endpoint ring has no live points,
        /// whatever colour was last asked for. Only a product without that report (0.1.3, the comparison) is judged by the
        /// refusal colour alone.
        /// </summary>
        public static string DrawnState(bool previewDrawn, bool productReportsState, string reportedState, bool drawnRefused)
        {
            if (!previewDrawn) return "none";
            if (productReportsState) return reportedState ?? "none";
            return drawnRefused ? "refused" : "allowed";
        }

        /// <summary>
        /// What a neutral frame is: "current-height" (the label says so, the sampled aimed height is the flyer's own
        /// altitude, and the drawn ring is at the flyer's measured height), "current-height-away" (the label says so but the
        /// aimed height or the ring is elsewhere, or a height is unknown: a stale cue), "busy" (the agent is busy with other
        /// searches) or "other" (the route still being found, or any other reason).
        /// </summary>
        public static string NeutralKind(string label, float? target, float? ownAltitude, float? markerHeight, float? flyerHeight)
        {
            string text = label ?? "";
            if (text.IndexOf(CurrentHeightWords, StringComparison.Ordinal) >= 0)
                return Same(target, ownAltitude, SameTargetMetres) && Same(markerHeight, flyerHeight, SameHeightMetres) ? "current-height" : "current-height-away";
            return text.IndexOf(AgentBusyWords, StringComparison.Ordinal) >= 0 ? "busy" : "other";
        }

        /// <summary>
        /// Which side of the flyer an allowed frame shows: "above" or "below" when the sampled aimed height and the drawn
        /// ring are both on that side of the flyer's own altitude and measured height, otherwise "misplaced" (the ring is
        /// not where the aim is, or a height is unknown).
        /// </summary>
        public static string AllowedSide(float? target, float? ownAltitude, float? markerHeight, float? flyerHeight)
        {
            if (!target.HasValue || !ownAltitude.HasValue || !markerHeight.HasValue || !flyerHeight.HasValue) return "misplaced";
            if (target.Value > ownAltitude.Value + SameTargetMetres && markerHeight.Value > flyerHeight.Value + SameHeightMetres) return "above";
            if (target.Value < ownAltitude.Value - SameTargetMetres && markerHeight.Value < flyerHeight.Value - SameHeightMetres) return "below";
            return "misplaced";
        }

        /// <summary>
        /// The vertical aim (straight above the flyer, crossing its own height): never drawn refused; the marker drawn on
        /// all but <see cref="MaxUndrawnFrames"/> of its frames; drawn allowed on more than 30 frames in all and on enough
        /// frames above and enough below the flyer, with the ring on the aimed side on every allowed frame; and neutral only
        /// as the current-height cue at the flyer's own altitude and height (every neutral frame).
        /// </summary>
        public static bool VerticalHolds(int refusedFrames, int allowedAbove, int allowedBelow, int allowedMisplaced, int neutralFrames, int neutralAtOwnHeight, int undrawnFrames) =>
            refusedFrames == 0 && undrawnFrames <= MaxUndrawnFrames && allowedAbove + allowedBelow >= AllowedFramesInAll
            && allowedAbove >= AllowedFramesEachSide && allowedBelow >= AllowedFramesEachSide && allowedMisplaced == 0
            && neutralFrames >= 1 && neutralAtOwnHeight == neutralFrames;

        /// <summary>
        /// What the endpoint ring's own renderer shows: "none" (no ring, or it is switched off or has no points), or the
        /// product's colour its painted colour matches within <see cref="ColourTolerance"/> per channel ("allowed",
        /// "neutral", "refused"), or "unknown". The colours are the product's own (FlightAim's Legal, Neutral and Refused).
        /// </summary>
        public static string RingState(bool present, bool active, int points, float r, float g, float b)
        {
            if (!present || !active || points <= 0) return "none";
            if (Near(r, g, b, 0.25f, 1f, 0.35f)) return "allowed";
            if (Near(r, g, b, 0.86f, 0.9f, 0.92f)) return "neutral";
            if (Near(r, g, b, 1f, 0.3f, 0.25f)) return "refused";
            return "unknown";
        }

        private static bool Near(float r, float g, float b, float r0, float g0, float b0) =>
            Math.Abs(r - r0) <= ColourTolerance && Math.Abs(g - g0) <= ColourTolerance && Math.Abs(b - b0) <= ColourTolerance;

        private static bool Same(float? a, float? b, float tolerance) => a.HasValue && b.HasValue && Math.Abs(a.Value - b.Value) <= tolerance;

        /// <summary>
        /// The recovery after an unreachable point: the frame of the recovery sweep's own route answer (the first answer
        /// that is not "no route" in its trace lines, at or after <paramref name="fromFrame"/>, the sweep's first frame),
        /// and the first frame at or after it on which the harness itself read the endpoint ring's renderer showing the
        /// allowed colour (<paramref name="observedAllowedFrames"/>, frames whose <see cref="RingState"/> was "allowed");
        /// null when either is missing. The product's own "drawn allowed" line and the colour it asked for come before the
        /// ring is painted and are not the end of the recovery (<see cref="ProductDrawnAllowed"/> keeps the line as a
        /// diagnostic). Lines of earlier sweeps are not looked at.
        /// </summary>
        public static int[] Recovery(IEnumerable<string> trace, int fromFrame, IEnumerable<int> observedAllowedFrames)
        {
            int answered = Answered(trace, fromFrame);
            if (answered < 0 || observedAllowedFrames == null) return null;
            int seen = -1;
            foreach (int frame in observedAllowedFrames)
            {
                if (frame >= answered && (seen < 0 || frame < seen)) seen = frame;
            }

            return seen < 0 ? null : new[] { answered, seen };
        }

        /// <summary>The frame of the product's own first "drawn allowed" line after the sweep's answer, or -1 (diagnostics).</summary>
        public static int ProductDrawnAllowed(IEnumerable<string> trace, int fromFrame)
        {
            int answered = Answered(trace, fromFrame);
            if (answered < 0) return -1;
            foreach (string line in trace)
            {
                int frame = FrameOf(line);
                if (frame >= answered && line.IndexOf("drawn allowed", StringComparison.Ordinal) >= 0) return frame;
            }

            return -1;
        }

        // The frame of the first route answer that is not "no route" at or after fromFrame, or -1.
        private static int Answered(IEnumerable<string> trace, int fromFrame)
        {
            if (trace == null) return -1;
            foreach (string line in trace)
            {
                int frame = FrameOf(line);
                if (frame >= fromFrame && line.IndexOf("route answered", StringComparison.Ordinal) >= 0 && line.IndexOf("no route", StringComparison.Ordinal) < 0) return frame;
            }

            return -1;
        }

        /// <summary>The frame a trace line was written on, or -1.</summary>
        public static int FrameOf(string line)
        {
            if (string.IsNullOrEmpty(line) || line[0] != 'f') return -1;
            int space = line.IndexOf(' ');
            return space > 1 && int.TryParse(line.Substring(1, space - 1), out int frame) ? frame : -1;
        }

        /// <summary>
        /// The competing search went through the retry limit and the aim came back: Flight's first search and each of its
        /// immediate repeats (<paramref name="retryLimit"/> of them) were displaced in their own asking call, the busy cue
        /// was drawn, Flight asked again under the same press afterwards, the sweep ended drawn allowed, and no frame was
        /// drawn refused.
        /// </summary>
        public static bool CompetingExercised(int displacedInAskingCall, int retryLimit, int searches, int busyFrames, int refusedFrames, string lastState) =>
            displacedInAskingCall >= retryLimit + 1 && searches >= retryLimit + 2 && busyFrames >= 1 && refusedFrames == 0 && lastState == "allowed";

        /// <summary>
        /// The filmed sweep produced its clip: one captured frame for every <paramref name="every"/>th of its steps, a
        /// written file, and no capture failure.
        /// </summary>
        public static bool Filmed(int capturedFrames, int steps, int every, long bytes, string failure) =>
            failure == null && bytes > 0 && every > 0 && capturedFrames == (steps + every - 1) / every;

        /// <summary>
        /// Whether Unity's pointer is at the posted point (both coordinates, Unity's own, within
        /// <see cref="PointerOnPathPixels"/>): the point posted for this step, or for the one before (a posted move lands a
        /// frame later).
        /// </summary>
        public static bool AtPostedPoint(float x, float y, float postedX, float postedY, float previousX, float previousY, bool hasPrevious) =>
            (Math.Abs(x - postedX) <= PointerOnPathPixels && Math.Abs(y - postedY) <= PointerOnPathPixels)
            || (hasPrevious && Math.Abs(x - previousX) <= PointerOnPathPixels && Math.Abs(y - previousY) <= PointerOnPathPixels);

        /// <summary>
        /// What the mouse moves posted to the game window did to Unity's pointer, from the sweep's own measurements of both
        /// axes: how far Unity's pointer travelled horizontally and vertically (pixels, lowest to highest), and on how many of
        /// the sweep's frames it was at the posted point (<see cref="AtPostedPoint"/>). The posted sweep is a vertical one, so
        /// the game's own pointer is exercised only when it travelled the threshold vertically and was at the posted point
        /// on nearly every frame; any other travel (horizontal, or the right heights in another column) is reported and not
        /// credited. Returns whether it was exercised, and the record's wording.
        /// </summary>
        public static bool PointerExercised(int movesPosted, float travelX, float travelY, int framesAtPostedPoint, int frames, out string outcome)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            string travel = "travelled " + travelX.ToString("0", culture) + " px horizontally and " + travelY.ToString("0", culture) + " px vertically";
            string posted = movesPosted + " mouse moves were posted to the game window";
            string atPoint = " and was at the posted point on " + framesAtPostedPoint + " of " + frames + " frames";
            if (movesPosted <= 0) { outcome = "not exercised: no mouse moves were posted"; return false; }
            if (travelX < 0.5f && travelY < 0.5f) { outcome = "not exercised: " + posted + " and Unity's pointer did not move (0 px on either axis)"; return false; }
            if (travelY < PointerTravelThresholdPixels)
            {
                outcome = "not exercised: " + posted + "; Unity's pointer " + travel + atPoint + ", below the " + PointerTravelThresholdPixels.ToString("0", culture) + " px of vertical travel the posted sweep needs to count";
                return false;
            }

            if (frames <= 0 || framesAtPostedPoint < PointerFollowedShare * frames)
            {
                outcome = "not exercised: " + posted + "; Unity's pointer " + travel + atPoint + ", so its movement is not the posted sweep's";
                return false;
            }

            outcome = "exercised: " + posted + "; Unity's pointer " + travel + atPoint;
            return true;
        }
    }
}
