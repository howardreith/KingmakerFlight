using System;

namespace KingmakerFlight.Core
{
    /// <summary>A paid change in place. The writer and its source checks remain in FlightController.
    /// Cost follows distance actually placed, independently of the animation clock.</summary>
    public sealed class VerticalMotion
    {
        private readonly FlightController controller;
        private readonly IFlightBody body;
        private readonly IMovementBudget budget;
        private readonly object turn;
        private readonly float from, to, seconds;
        private readonly string source;
        private long? serial;
        private double elapsed;
        private bool stopped;
        private bool held;
        private bool writing;

        public FlightQuote Quote { get; }
        public bool Landing => !Quote.To.HasValue;
        public bool TakingOff => !Quote.From.HasValue;
        public bool Finished { get; private set; }
        public bool Writing => writing;
        public float Height { get; private set; }
        public float SpentSeconds { get; private set; }
        public float Duration => seconds;
        public string Reason { get; private set; }
        public bool CanRedirect => !writing && !Finished && Height >= controller.Limits.Minimum;

        public VerticalMotion(FlightController controller, IFlightBody body, FlightQuote quote,
            string source, IMovementBudget budget, float speed)
        {
            if (!quote.Allowed || !(speed > 0) || quote.From == quote.To ||
                (quote.Charged && (budget == null || !budget.IsActing(body.Id))))
                throw new ArgumentException("A legal height order and its movement budget are required.");
            this.controller = controller;
            this.body = body;
            this.budget = budget;
            this.source = source;
            Quote = quote;
            turn = quote.Charged ? budget.TurnIdentity(body.Id) : null;
            serial = controller.FlightSerial(body.Id);
            Height = from = quote.From.GetValueOrDefault();
            to = quote.To.GetValueOrDefault();
            // Allow a readable launch and a slower flare. The price always comes from the quote.
            float rate = Landing ? Math.Min(2.4f, speed * 0.6f) : to > from ? speed * 0.5f : speed;
            seconds = Math.Max(Landing ? 0.72f : TakingOff ? 0.45f : 0.24f, Math.Abs(to - from) / Math.Max(0.1f, rate));
        }

        private bool SameTurn => !Quote.Charged || (turn != null && ReferenceEquals(turn, budget.TurnIdentity(body.Id))
            && budget.IsActing(body.Id));

        // A press owns the interval only while this exact order still exists. Keep checking
        // authority and available movement during the hold. Do not advance the easing clock.
        public bool Hold()
        {
            if (held || !CanRedirect) return false;
            return held = true;
        }

        public void Resume() => held = false;

        public void Stop()
        {
            if (Finished) return;
            if (Landing && Height < controller.Limits.Minimum) return;
            stopped = true;
            if (!writing) Finish("stopped");
        }

        // No write on transfer. A protected descent takes over at precisely the last owned height.
        public void Transfer() { Finished = true; Reason = "transferred"; }

        private void Finish(string reason)
        {
            Finished = true;
            Reason = reason;
            if (Height < controller.Limits.Minimum && serial.HasValue && controller.FlightSerial(body.Id) == serial
                && controller.IsAirborne(body.Id))
                controller.Land(body);
        }

        public void Tick(float gameSeconds)
        {
            if (Finished || writing || !(gameSeconds > 0f)) return;
            if (!SameTurn || serial != controller.FlightSerial(body.Id)
                || controller.OwnedAltitude(body.Id) != (serial.HasValue ? Height : (float?)null))
            {
                Finish("flight or turn changed");
                return;
            }
            if (Quote.Charged && (Math.Abs(budget.SpeedMetresPerSecond(body.Id) - Quote.SpeedMetresPerSecond) > 0.0001f
                || budget.RemainingSeconds(body.Id) + 0.000001f < Quote.CostSeconds - SpentSeconds))
            {
                Finish("movement changed");
                return;
            }
            if (Landing && controller.LandPrecheck(body) != null) { Finish("landing blocked"); return; }
            if (held) return;
            elapsed += gameSeconds;
            double t = Math.Min(1d, elapsed / seconds);
            double eased = t * t * (3d - 2d * t);
            float next = t >= 1 ? to : (float)(from + (to - from) * eased);
            if (next == Height) return;
            writing = true;
            string failure;
            try
            {
                if (next == 0 && Landing)
                {
                    failure = controller.Land(body) ? null : "touchdown pending";
                }
                else if (!serial.HasValue)
                {
                    failure = controller.BeginRise(body, to, next, source);
                    if (failure == null) serial = controller.FlightSerial(body.Id);
                }
                else
                {
                    failure = next < controller.Limits.Minimum ? controller.TryDescendTo(body, next)
                        : controller.TrySetAltitude(body, next);
                    if (Landing && failure == FlightController.DescentContact && controller.Land(body))
                    {
                        next = 0f;
                        failure = null;
                    }
                }

                if (failure == null)
                {
                    Height = next;
                    if (Quote.Charged && SameTurn)
                    {
                        float earned = next == to ? Quote.CostSeconds : Quote.CostSeconds * ((next - from) / (to - from));
                        float due = Math.Min(earned - SpentSeconds, budget.RemainingSeconds(body.Id));
                        if (due > 0f)
                        {
                            SpentSeconds += due;
                            budget.Spend(body.Id, due);
                        }
                    }
                }
            }
            finally { writing = false; }
            if (Finished) return;
            if (failure != null || stopped) Finish(failure ?? "stopped");
            else if (Height == to) { Finished = true; Reason = "arrived"; }
        }
    }
}
