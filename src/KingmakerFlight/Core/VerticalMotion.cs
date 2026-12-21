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
        private readonly Func<string, float> takeoffSpeed;
        private readonly float initialSpeed;
        public string Source => source;
        public bool Acquired => TakingOff && serial.HasValue;
        private long? serial;
        private double elapsed;
        private bool stopped;
        private bool held;
        private bool writing;
        private bool recovering;
        private float progressSpent;
        private FlightRecord touchdown;
        private DescentCharge remainder;
        internal const float BalanceTolerance = 0.000001f;

        public FlightQuote Quote { get; }
        public bool Landing => !Quote.To.HasValue;
        public bool TakingOff => !Quote.From.HasValue;
        public bool Finished { get; private set; }
        public bool Writing => writing;
        public float Height { get; private set; }
        public float SpentSeconds => progressSpent + (remainder?.SpentSeconds ?? 0f);
        public float SpentMetres => SpentSeconds * Quote.SpeedMetresPerSecond;
        public float? RemainingMetres => Quote.Charged && SameTurn
            ? (float?)(Math.Max(0f, budget.RemainingSeconds(body.Id)) * budget.SpeedMetresPerSecond(body.Id)) : null;
        public bool TouchingDown => touchdown != null && !Finished;
        public float Duration => seconds;
        public string Reason { get; private set; }
        public bool CanRedirect => !writing && !Finished && !TouchingDown && Height >= controller.Limits.Minimum;

        public VerticalMotion(FlightController controller, IFlightBody body, FlightQuote quote,
            string source, IMovementBudget budget, float speed, Func<string, float> takeoffSpeed = null)
        {
            if (!quote.Allowed || !(speed > 0) || quote.From == quote.To ||
                (quote.Charged && (budget == null || !budget.IsActing(body.Id))))
                throw new ArgumentException("A legal height order and its movement budget are required.");
            this.controller = controller;
            this.body = body;
            this.budget = budget;
            this.source = source;
            this.takeoffSpeed = takeoffSpeed;
            initialSpeed = speed;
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
            if (Finished || TouchingDown) return;
            if (Landing && Height < controller.Limits.Minimum) return;
            stopped = true;
            if (!writing) Finish("stopped");
        }

        internal void Fault()
        {
            if (Finished || (TouchingDown && touchdown.Releasing.HasValue)) return;
            touchdown = null;
            remainder?.Cancel();
            Finish("flight interrupted");
        }

        // No write on transfer. A protected descent takes over at precisely the last owned height.
        public void Transfer() { Finished = true; Reason = "transferred"; }

        private void Finish(string reason)
        {
            Reason = reason;
            // A low transition cannot be left as a permanent hover. Keep the order
            // (and the save guard) until safe placement, transfer or another writer.
            recovering = Height < controller.Limits.Minimum && OwnsTransition;
            Finished = !recovering;
        }

        private bool OwnsTransition => serial.HasValue && controller.FlightSerial(body.Id) == serial
            && controller.OwnedAltitude(body.Id) == Height;

        private void Recover()
        {
            if (!OwnsTransition) { Finished = true; return; }
            if (controller.LandPrecheck(body) != null) return;
            writing = true;
            try { TouchDown(); }
            finally { writing = false; }
        }

        // At contact the controller owns the last carrier store, including any later retry.
        // Leave only the unearned balance with that store. Placement can finish afterwards.
        private void TouchDown()
        {
            touchdown = controller.Find(body.Id);
            // A low voluntary landing still owes its original-turn remainder
            // when a speed change or independent debit forces contact. An
            // interrupted launch or a protected transfer never earns this fee.
            if (Landing && Quote.Charged && SameTurn && OwnsTransition)
                remainder = new DescentCharge(budget, body.Id, Math.Max(0f, Quote.CostSeconds - progressSpent));
            bool done = controller.Land(body, remainder, out string refusal);
            if (done || touchdown?.Releasing != null) ObserveTouchdown();
            else
            {
                remainder?.Cancel();
                touchdown = null;
                if (Height >= controller.Limits.Minimum || !OwnsTransition) Finish(refusal ?? "landing interrupted");
            }
        }

        private void ObserveTouchdown()
        {
            if (ReferenceEquals(controller.Find(body.Id), touchdown)) return;
            Finished = true;
            if (touchdown.RestoredByFlight == true) Height = 0f;
            if (!recovering)
                Reason = touchdown.RestoredByFlight == true && touchdown.Releasing == ReleaseReason.Landed
                    ? "arrived" : "landing interrupted";
        }

        private void PayProgress(float next)
        {
            if (!Quote.Charged || !SameTurn) return;
            float earned;
            if (next == to) earned = Quote.CostSeconds;
            else if (TakingOff && to > Quote.MinimumTakeoff && Quote.MinimumTakeoff > 0f)
            {
                float minimum = Quote.MinimumTakeoff;
                float initial = Math.Min(next, minimum);
                float climb = (Quote.Metres - minimum) * ((next - initial) / (to - minimum));
                earned = (initial + climb) / Quote.SpeedMetresPerSecond;
            }
            else earned = Quote.CostSeconds * ((next - from) / (to - from));
            float before = budget.RemainingSeconds(body.Id);
            float due = Math.Min(earned - progressSpent, before);
            if (!(due > 0f)) return;
            budget.Spend(body.Id, due);
            // Adding to the native cooldown rounds differently from summing our deltas.
            // Carry that rounding into the next instalment, never a separate actor's debit.
            float observed = SameTurn ? before - budget.RemainingSeconds(body.Id) : due;
            progressSpent += Math.Abs(observed - due) <= BalanceTolerance ? observed : due;
        }

        public void Tick(float gameSeconds, bool landingPress = false)
        {
            if (Finished || writing || !(gameSeconds > 0f)) return;
            if (TouchingDown) { ObserveTouchdown(); return; }
            if (recovering) { Recover(); return; }
            if (!SameTurn || serial != controller.FlightSerial(body.Id)
                || controller.OwnedAltitude(body.Id) != (serial.HasValue ? Height : (float?)null))
            {
                Finish("flight or turn changed");
                return;
            }
            // Until the first write there is no airborne speed override yet.
            // Query this order's exact effect even after a button preference has ended.
            bool launching = TakingOff && !Acquired && takeoffSpeed != null;
            float speed = launching ? takeoffSpeed(source) : Quote.Charged ? budget.SpeedMetresPerSecond(body.Id) : initialSpeed;
            if (!(speed > 0f) || Math.Abs(speed - (Quote.Charged ? Quote.SpeedMetresPerSecond : initialSpeed)) > .0001f
                || (Quote.Charged && budget.RemainingSeconds(body.Id) + BalanceTolerance < Quote.CostSeconds - SpentSeconds))
            {
                Finish("movement changed");
                return;
            }
            if (Landing && controller.LandPrecheck(body) != null)
            {
                if (Height >= controller.Limits.Minimum) Finish("landing blocked");
                return;
            }
            // The landing price was rendered after the previous step. Keep it stable only
            // for this order's press frame, after the ordinary ownership and budget checks.
            if (held || (landingPress && CanRedirect)) return;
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
                    TouchDown();
                    return;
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
                    if (Landing && failure == FlightController.DescentContact)
                    {
                        TouchDown();
                        return;
                    }
                }

                if (failure == null)
                {
                    Height = next;
                    PayProgress(next);
                }
            }
            finally { writing = false; }
            if (Finished) return;
            if (failure != null || stopped) Finish(failure ?? "stopped");
            else if (Height == to) { Finished = true; Reason = "arrived"; }
        }
    }
}
