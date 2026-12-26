using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A continuous order's movement in turn-based combat, charged as it is earned (Sprint 08). The game's own walk charges
    /// the horizontal distance as the flyer covers it; Flight charges only the rest of the order's base cost, the extra
    /// (<c>base − H</c>), which the order's height change causes. Horizontal and vertical work are counted apart (owner
    /// amendment of 2026-12-14, F1: a held Wings press stops the height while the route goes on, so one fraction for both
    /// undercharged a released climb): with the fraction h of the route flown and the fraction v of the height change
    /// actually made, the order has earned <c>H × h + extra × v</c>, and Flight's charge brings what was spent up to that,
    /// never beyond the extra and never ahead of the progress. A walk that ran
    /// over is absorbed by a smaller extra charge, as far as the extra still to charge allows; whatever it cannot absorb (a
    /// shallow pilot descent has no extra at all) is the order's residual, recorded, never waived from anything else.
    /// Movement spent on anything else is not the walk (only the walk's own movement time is counted as walked), so it is
    /// never absorbed. A speed change during the order ends the reconciling: from then on the extra is charged in
    /// proportion to the height made alone.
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

        /// <summary>Confirmed horizontal travel left unpaid by the native walk and settled at arrival.</summary>
        public float ArrivalWalkMetres { get; private set; }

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
        /// The extra due now for the fraction <paramref name="horizontal"/> of the route flown and the fraction
        /// <paramref name="vertical"/> of the height change made (each 0 to 1): what brings the walk and Flight's charges up
        /// to <c>H × h + extra × v</c>, within the extra still to charge. With the speed changed, extra × v less what was
        /// charged.
        /// </summary>
        public float DueAt(float horizontal, float vertical, bool final = false)
        {
            // The last few centimetres of the extra wait for the end (native run 20261213T070324Z: the walk's own ticks lag
            // the progress by a frame, and its stopping overrun comes after the progress reached the end), so that an
            // overrun can still be absorbed then.
            float holdback = final ? 0f : Math.Min(ExtraMetres, Holdback);
            // On a multi-piece route the walk can already have consumed some of the extra before the
            // last tick. Reserve the holdback from the extra still available after that known overrun.
            // The ending balance uses the actual walk and progress, including a Stop or a changed speed.
            float walkedBeyondProgress = !final && !SpeedChanged
                ? Math.Max(0f, WalkedMetres - RouteMetres * Clamp01(horizontal))
                : 0f;
            float left = ExtraMetres - walkedBeyondProgress - holdback - ChargedMetres;
            if (left <= 0f) return 0f;
            float due = SpeedChanged ? ExtraMetres * Clamp01(vertical) - ChargedMetres : EarnedAt(horizontal, vertical) - WalkedMetres - ChargedMetres;
            return due <= 0f ? 0f : Math.Min(due, left);
        }

        /// <summary>Final extra using the route's verified movement and its last successful altitude write.</summary>
        public float DueAtEnd(Trajectory route) => DueAt(route.ConfirmedFraction, route.WrittenChangeFraction, true);

        /// <summary>
        /// The entire unpaid base at interruption, before applying the live budget.
        /// A hold or a replacement height command changes what was written, never
        /// the price of the same verified step. Count neither positional correction
        /// nor the new command. Native walk and prior Flight debits stay distinct.
        /// </summary>
        public float DueOnInterruption(Trajectory route, out float extra)
        {
            extra = DueAtEnd(route);
            return extra + WalkDueOnArrival(route.ConfirmedMetres, route.WrittenChangeFraction, extra);
        }

        /// <summary>What the order has earned at these fractions: the route's share of the walk and the height's share of the extra (metres).</summary>
        public float EarnedAt(float horizontal, float vertical) => RouteMetres * Clamp01(horizontal) + ExtraMetres * Clamp01(vertical);

        /// <summary>
        /// At arrival or interruption the native move can reach the exact point while its turn debit covers slightly less distance.
        /// Settle only confirmed travel, after accounting for the height charge due in the same write. A physical
        /// shortfall completed only for the altitude calculation is excluded by the caller.
        /// </summary>
        public float WalkDueOnArrival(float confirmedMetres, float vertical, float extraDue)
        {
            if (SpeedChanged) return 0f;
            float confirmed = Math.Min(RouteMetres, Math.Max(0f, confirmedMetres));
            float missingWalk = confirmed - WalkedMetres - ArrivalWalkMetres;
            float unpaid = missingWalk + ExtraMetres * Clamp01(vertical) - ChargedMetres - extraDue;
            return Math.Max(0f, Math.Min(missingWalk, unpaid));
        }

        public void ChargedArrivalWalk(float metres) => ArrivalWalkMetres += Math.Max(0f, metres);

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        /// <summary>Flight charged this much of the extra (metres).</summary>
        public void Charged(float metres)
        {
            if (metres > 0f) ChargedMetres += metres;
        }

        /// <summary>The least extra kept back until the order ends (metres), as far as the extra goes.</summary>
        public const float HoldbackMetres = 0.1f;

        /// <summary>
        /// The walk's stopping overrun is about one or two frames of travel at the order's speed (Wings at 30 ft: about 5 cm;
        /// the Fly spell at 60 ft: up to about 19 cm, native 20261218T225618Z), so the extra kept back is that much time of
        /// travel at the approval's speed, never less than <see cref="HoldbackMetres"/> (seconds).
        /// </summary>
        public const float HoldbackSeconds = 0.05f;

        /// <summary>The extra kept back until the order ends (metres): <see cref="HoldbackSeconds"/> of travel at the approval's speed, at least <see cref="HoldbackMetres"/>.</summary>
        public float Holdback => StoppingAllowance(SpeedAtApproval);

        /// <summary>
        /// The game's stopping overrun allowed on arrival (metres): <see cref="HoldbackSeconds"/> of travel at
        /// <paramref name="speed"/>, at least <see cref="HoldbackMetres"/>. The owner's Q4 decision (b), 2026-12-26: a level
        /// order keeps its quote, and on arrival it may be charged over the quote by up to this much, the game counting its
        /// stopping frame (that it charges a walker's stop alike is not shown: that cell is blocked). The lab's
        /// paid-not-above-quote term is widened by this rule, no other number.
        /// </summary>
        public static float StoppingAllowance(float speed) => Math.Max(HoldbackMetres, speed > 0f ? speed * HoldbackSeconds : 0f);

        /// <summary>
        /// What the order cost beyond its base so far (metres): the walk and Flight's extra together, less the base at
        /// the progress reached. Positive only when the walk ran over by more than the extra could absorb.
        /// <paramref name="spentWalkMetres"/>, when known, is what the turn was actually charged for the walk (its drop in
        /// movement less Flight's own charges): the walk is never counted above it (the engine stops the turn's movement at
        /// zero, while its movement time can count a little further), and the route flown is taken as at least the share of
        /// the route that walk covered (a flight stopped a frame after its last charge has no residual for that frame).
        /// </summary>
        public float ResidualAt(float horizontal, float vertical, float? spentWalkMetres = null)
        {
            float h = Clamp01(horizontal);
            float walked = spentWalkMetres.HasValue ? Math.Min(WalkedMetres, Math.Max(0f, spentWalkMetres.Value)) : WalkedMetres;
            if (RouteMetres > 0f) h = Math.Max(h, Math.Min(1f, walked / RouteMetres));
            return Math.Max(0f, walked + ArrivalWalkMetres + ChargedMetres - EarnedAt(h, vertical));
        }
    }
}
