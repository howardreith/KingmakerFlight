using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A continuous order's movement in turn-based combat, charged as it is earned (Sprint 08). The game's own walk charges
    /// the horizontal distance as the flyer covers it; Flight charges only the rest of the order's base cost, in step with
    /// the progress actually flown: at progress p the order has earned <c>base × p</c>, and Flight's charge brings what was
    /// spent up to that, never beyond the order's extra (<c>base − H</c>) and never ahead of the progress. A walk that ran
    /// over is absorbed by a smaller extra charge, as far as the extra still to charge allows; whatever it cannot absorb (a
    /// shallow pilot descent has no extra at all) is the order's residual, recorded, never waived from anything else.
    /// Movement spent on anything else is not the walk (only the walk's own movement time is counted as walked), so it is
    /// never absorbed. A speed change during the order ends the reconciling: from then on the extra is charged in
    /// proportion to the progress alone.
    /// </summary>
    public sealed class ProgressCharge
    {
        public ProgressCharge(float baseMetres, float routeMetres, float speedAtApproval)
        {
            BaseMetres = Math.Max(0f, baseMetres);
            RouteMetres = Math.Max(0f, routeMetres);
            SpeedAtApproval = speedAtApproval;
        }

        /// <summary>The order's base cost before bends (metres): pilot off H + V; pilot on max(H, V) + V or max(H, V).</summary>
        public float BaseMetres { get; }

        /// <summary>The approved route's horizontal length H (metres), walked and charged by the game itself.</summary>
        public float RouteMetres { get; }

        /// <summary>The order's extra beyond its walk: base − H (metres), never negative.</summary>
        public float ExtraMetres => Math.Max(0f, BaseMetres - RouteMetres);

        public float SpeedAtApproval { get; }

        /// <summary>The walk's own movement so far (metres), from the engine's own movement time.</summary>
        public float WalkedMetres { get; private set; }

        /// <summary>Flight's extra charged so far (metres; bends are not part of it).</summary>
        public float ChargedMetres { get; private set; }

        /// <summary>The speed changed during the order: no more reconciling against the walk.</summary>
        public bool SpeedChanged { get; private set; }

        /// <summary>One tick of the order's own walk, as the engine counted it, at the unit's speed then.</summary>
        public void ObserveWalk(float seconds, float speedMetresPerSecond)
        {
            if (!(seconds > 0f) || !(speedMetresPerSecond > 0f)) return;
            if (SpeedAtApproval > 0f && Math.Abs(speedMetresPerSecond - SpeedAtApproval) > OrderReservation.SameSpeedFraction * SpeedAtApproval) SpeedChanged = true;
            WalkedMetres += seconds * speedMetresPerSecond;
        }

        /// <summary>The unit's speed as it is now: a change from the approval's ends the reconciling (also between walk ticks).</summary>
        public void NoteSpeed(float speedMetresPerSecond)
        {
            if (SpeedAtApproval > 0f && speedMetresPerSecond > 0f && Math.Abs(speedMetresPerSecond - SpeedAtApproval) > OrderReservation.SameSpeedFraction * SpeedAtApproval) SpeedChanged = true;
        }

        /// <summary>
        /// The extra due now for the order's progress fraction <paramref name="fraction"/> (0 to 1): what brings the walk
        /// and Flight's charges up to base × p, within the extra still to charge. With the speed changed, extra × p less
        /// what was charged.
        /// </summary>
        public float DueAt(float fraction, bool final = false)
        {
            float p = fraction < 0f ? 0f : fraction > 1f ? 1f : fraction;
            // The last few centimetres of the extra wait for the end (native run 20261213T070324Z: the walk's own ticks lag
            // the progress by a frame, and its stopping overrun comes after the progress reached the end), so that an
            // overrun can still be absorbed then.
            float holdback = final ? 0f : Math.Min(ExtraMetres, HoldbackMetres);
            float left = ExtraMetres - holdback - ChargedMetres;
            if (left <= 0f) return 0f;
            float due = SpeedChanged ? ExtraMetres * p - ChargedMetres : BaseMetres * p - WalkedMetres - ChargedMetres;
            return due <= 0f ? 0f : Math.Min(due, left);
        }

        /// <summary>Flight charged this much of the extra (metres).</summary>
        public void Charged(float metres)
        {
            if (metres > 0f) ChargedMetres += metres;
        }

        /// <summary>The extra kept back until the order ends (metres), as far as the extra goes.</summary>
        public const float HoldbackMetres = 0.1f;

        /// <summary>
        /// What the order cost beyond its base so far (metres): the walk and Flight's extra together, less the base at
        /// the progress reached. Positive only when the walk ran over by more than the extra could absorb.
        /// <paramref name="spentWalkMetres"/>, when known, is what the turn was actually charged for the walk (its drop in
        /// movement less Flight's own charges): the walk is never counted above it (the engine stops the turn's movement at
        /// zero, while its movement time can count a little further), and the progress is taken as at least the share of
        /// the route that walk covered (a flight stopped a frame after its last charge has no residual for that frame).
        /// </summary>
        public float ResidualAt(float fraction, float? spentWalkMetres = null)
        {
            float p = fraction < 0f ? 0f : fraction > 1f ? 1f : fraction;
            float walked = spentWalkMetres.HasValue ? Math.Min(WalkedMetres, Math.Max(0f, spentWalkMetres.Value)) : WalkedMetres;
            if (RouteMetres > 0f) p = Math.Max(p, Math.Min(1f, walked / RouteMetres));
            return Math.Max(0f, walked + ChargedMetres - BaseMetres * p);
        }
    }
}
