using System;
using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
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
        /// The vertical aim (straight above the flyer, crossing its own height): never drawn refused; drawn allowed on
        /// enough frames above and enough below the flyer, with the ring on the aimed side on every allowed frame; and
        /// neutral only as the current-height cue at the flyer's own altitude and height (every neutral frame).
        /// </summary>
        public static bool VerticalHolds(int refusedFrames, int allowedAbove, int allowedBelow, int allowedMisplaced, int neutralFrames, int neutralAtOwnHeight) =>
            refusedFrames == 0 && allowedAbove >= AllowedFramesEachSide && allowedBelow >= AllowedFramesEachSide && allowedMisplaced == 0
            && neutralFrames >= 1 && neutralAtOwnHeight == neutralFrames;

        private static bool Same(float? a, float? b, float tolerance) => a.HasValue && b.HasValue && Math.Abs(a.Value - b.Value) <= tolerance;

        /// <summary>
        /// The recovery after an unreachable point: the frame of the recovery sweep's own route answer (the first answer
        /// that is not "no route" in its trace lines, at or after <paramref name="fromFrame"/>, the sweep's first frame),
        /// and the first frame at or after it on which the harness itself observed the live endpoint ring drawn allowed
        /// (<paramref name="observedAllowedFrames"/>); null when either is missing. The product's own "drawn allowed" line
        /// comes before the ring is shown and is not the end of the recovery (<see cref="ProductDrawnAllowed"/> keeps it as
        /// a diagnostic). Lines of earlier sweeps are not looked at.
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
        /// What the mouse moves posted to the game window did to Unity's pointer, from the sweep's own measurements: how far
        /// Unity's pointer travelled (pixels, lowest to highest) and on how many of the sweep's frames it was on the posted
        /// path (within <see cref="PointerOnPathPixels"/> of the posted height of that frame or the one before). The game's
        /// own pointer is exercised only when it travelled at least the threshold and followed the posted path on nearly
        /// every frame; travel that does not follow the path (an unrelated movement) is not credited. Returns whether it was
        /// exercised, and the record's wording.
        /// </summary>
        public static bool PointerExercised(int movesPosted, float travelPixels, int framesOnPath, int frames, out string outcome)
        {
            string travel = travelPixels.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " px";
            string posted = movesPosted + " mouse moves were posted to the game window";
            if (movesPosted <= 0) { outcome = "not exercised: no mouse moves were posted"; return false; }
            if (travelPixels < 0.5f) { outcome = "not exercised: " + posted + " and Unity's pointer did not move (0 px)"; return false; }
            if (travelPixels < PointerTravelThresholdPixels)
            {
                outcome = "not exercised: " + posted + " and Unity's pointer travelled " + travel + ", below the " + PointerTravelThresholdPixels.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " px needed to count";
                return false;
            }

            string followed = " and was on the posted path on " + framesOnPath + " of " + frames + " frames";
            if (frames <= 0 || framesOnPath < PointerFollowedShare * frames)
            {
                outcome = "not exercised: " + posted + "; Unity's pointer travelled " + travel + followed + ", so its movement is not the posted sweep's";
                return false;
            }

            outcome = "exercised: " + posted + "; Unity's pointer travelled " + travel + followed;
            return true;
        }
    }
}
