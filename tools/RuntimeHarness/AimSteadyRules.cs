using System;
using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The judgements of the s08-aim-steady scenario that need nothing of the game, as pure rules (offline tests cover
    /// them): what one frame of a sweep is counted as, what a neutral frame of the vertical aim is, when the recovery after
    /// an unreachable point was drawn, whether the competing search went through Flight's retry limit, and whether the
    /// filmed sweep produced its clip.
    /// </summary>
    public static class AimSteadyRules
    {
        /// <summary>The label's words for an aim at the flyer's own point and height (AimPlan.CurrentHeightHint begins with them).</summary>
        public const string CurrentHeightWords = "the current height";

        /// <summary>The label's words while the agent is busy with other searches (AimRoute.AgentBusy contains them).</summary>
        public const string AgentBusyWords = "still working out a move of its own";

        /// <summary>How close the drawn marker must be to the flyer's measured height to be at that height (metres).</summary>
        public const float SameHeightMetres = 0.05f;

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
        /// What a neutral frame is: "current-height" (the label says so and the drawn marker is at the flyer's measured
        /// height), "current-height-away" (the label says so but the marker is elsewhere, or a height is unknown), "busy"
        /// (the agent is busy with other searches) or "other" (the route still being found, or any other reason).
        /// </summary>
        public static string NeutralKind(string label, float? markerHeight, float? flyerHeight)
        {
            string text = label ?? "";
            if (text.IndexOf(CurrentHeightWords, StringComparison.Ordinal) >= 0)
                return markerHeight.HasValue && flyerHeight.HasValue && Math.Abs(markerHeight.Value - flyerHeight.Value) <= SameHeightMetres ? "current-height" : "current-height-away";
            return text.IndexOf(AgentBusyWords, StringComparison.Ordinal) >= 0 ? "busy" : "other";
        }

        /// <summary>
        /// The vertical aim (straight above the flyer, crossing its own height): never drawn refused, drawn allowed above
        /// and below, and neutral only as the current-height cue at the flyer's measured height (every neutral frame).
        /// </summary>
        public static bool VerticalHolds(int refusedFrames, int allowedFrames, int neutralFrames, int neutralAtOwnHeight) =>
            refusedFrames == 0 && allowedFrames > 30 && neutralFrames >= 1 && neutralAtOwnHeight == neutralFrames;

        /// <summary>
        /// The recovery after an unreachable point, from the product's trace lines ("f{frame} ..."): the frame of the first
        /// route answer (not "no route") at or after <paramref name="fromFrame"/>, the sweep's own first frame, and the
        /// frame of the first "drawn allowed" after that answer; null when either is missing. Lines of earlier sweeps are
        /// not looked at, so an earlier quick answer cannot stand for this one.
        /// </summary>
        public static int[] Recovery(IEnumerable<string> trace, int fromFrame)
        {
            if (trace == null) return null;
            int answered = -1;
            foreach (string line in trace)
            {
                int frame = FrameOf(line);
                if (frame < fromFrame) continue;
                if (answered < 0)
                {
                    if (line.IndexOf("route answered", StringComparison.Ordinal) >= 0 && line.IndexOf("no route", StringComparison.Ordinal) < 0) answered = frame;
                }
                else if (line.IndexOf("drawn allowed", StringComparison.Ordinal) >= 0)
                {
                    return new[] { answered, frame };
                }
            }

            return null;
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
    }
}
