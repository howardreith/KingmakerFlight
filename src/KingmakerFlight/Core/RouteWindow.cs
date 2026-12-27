namespace KingmakerFlight.Core
{
    /// <summary>Horizontal continuity of one accepted exploration walk.</summary>
    public sealed class WalkTrace
    {
        private float x, z;
        private bool broken, measuring;
        public float Metres { get; private set; }

        /// <summary>
        /// Continuation 2 (Pro review R46): the most the flyer may be nudged between two ticks of its own walk and still be on
        /// it. The pad's walk broke on 1 mm (s17-h7 20261225T102810Z), which left the running order without an owner; a
        /// teleport is metres. A nudge is followed and counted as walked. With the game's step for the tick (see
        /// <see cref="Begin"/>) a move between ticks may be one step: the pad's walk then broke on 53 mm, one step at its
        /// speed (s17-h8 20261225T120053Z).
        /// </summary>
        public const float Nudge = .01f;

        public WalkTrace(float x, float z) { this.x = x; this.z = z; }
        private float Gap(float px, float pz) =>
            (float)System.Math.Sqrt((px - x) * (px - x) + (pz - z) * (pz - z));

        public bool At(float px, float pz) => !broken && Gap(px, pz) <= Nudge;

        /// <summary>How far a point is from where the walk was last followed (diagnostics).</summary>
        public float Distance(float px, float pz) => Gap(px, pz);

        /// <summary>Whether the walk's continuity is broken (diagnostics).</summary>
        public bool Broken => broken;

        private bool Within(float px, float pz, float limit) => !broken && Gap(px, pz) <= System.Math.Max(Nudge, limit);

        /// <summary>Nudges between ticks followed so far, in metres (diagnostics; also in <see cref="Metres"/>).</summary>
        public float Nudged { get; private set; }

        /// <summary>Why the walk is not at a point (diagnostics): broken, or how far off it is (metres).</summary>
        public string Why(float px, float pz) => broken ? "broken: " + BrokenBy : Gap(px, pz).ToString("0.000") + " m off";

        /// <summary>What broke the walk's continuity, once (diagnostics).</summary>
        public string BrokenBy { get; private set; }

        private void Break(string why)
        {
            if (!broken) BrokenBy = why;
            broken = true;
        }

        /// <summary>
        /// The start of a tick of the walk. On its own move the flyer may have moved since the last tick by up to
        /// <paramref name="step"/> (the game's step for one tick at its speed, at least <see cref="Nudge"/>), which is followed and
        /// counted as walked; more, or any move on a tick it does not own, breaks the walk.
        /// </summary>
        public void Begin(float px, float pz, bool ownsMove, float step = Nudge)
        {
            bool within = ownsMove ? Within(px, pz, step) : At(px, pz);
            measuring = ownsMove && within;
            if (!within) Break("moved " + Gap(px, pz).ToString("0.000") + " m between ticks" + (ownsMove ? " (over " + System.Math.Max(Nudge, step).ToString("0.000") + " m)" : " (not its move)"));
            else if (measuring)
            {
                float nudge = Gap(px, pz);
                Metres += nudge;
                Nudged += nudge;
                x = px;
                z = pz;
            }
        }

        public void End(float px, float pz, float limit)
        {
            float step = Gap(px, pz);
            if (measuring && step <= limit)
            {
                Metres += step;
                x = px;
                z = pz;
            }
            else if (!At(px, pz)) Break(measuring ? "a step of " + step.ToString("0.000") + " m over the allowance " + limit.ToString("0.000") + " m" : "moved " + step.ToString("0.000") + " m in a tick it did not own");
            measuring = false;
        }
    }

    /// <summary>One horizontal destination. Only a new endpoint or a displaced
    /// start can earn another stationary preview. A click never waits for it.</summary>
    public sealed class RouteWindow
    {
        private const float Dwell = .15f;
        private float earliest;
        private bool offered;
        public int Generation { get; private set; }
        public RouteWindow(float now) { Motion(now); }

        // Cursor and height edits postpone the first preview without expiring a usable path.
        public void Motion(float now)
        {
            EndReview();
            earliest = now + Dwell;
        }

        // Only a deliberate order which returned reviewable terms can hold an order.
        // A preview alone must never immobilize the actor. Real time bounds both
        // the decision and the one subsequent verification, independently of pause.
        private object reviewedOrder;
        private float reviewUntil;
        public void Offer(object order, float now)
        {
            reviewedOrder = order;
            reviewUntil = now + 1.5f;
        }

        public bool Reviewing(object order, float now) =>
            order != null && ReferenceEquals(order, reviewedOrder) && now < reviewUntil;

        public void Recheck(object order, float now)
        {
            if (Reviewing(order, now)) Offer(order, now);
            else EndReview();
        }

        public void EndReview() => reviewedOrder = null;

        public void StartMoved(float now, bool sameCourse = false)
        {
            Generation++;
            offered = false;
            // A stationary pointer or stick has already earned the dwell, even
            // when the unit is still following the player's earlier order.
            if (!sameCourse) Motion(now);
        }

        // A callback can run between polls, including after a long frame.
        // A completed answer and an agent retry have the same cut-off.
        public static bool Expired(float now, float deadline, float answeredAt) =>
            now >= deadline || answeredAt > deadline;

        public bool PreviewDue(float now, bool horizontal, bool needsPreview) =>
            horizontal && needsPreview && !offered && now >= earliest;

        // Stamp before the agent call. An answer may arrive synchronously.
        public int Begin()
        {
            offered = true;
            return ++Generation;
        }

        public bool Accepts(int generation, bool stillOwned, bool waiting) =>
            stillOwned && waiting && generation > 0 && generation == Generation;
    }
}
