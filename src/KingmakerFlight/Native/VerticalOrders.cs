using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        private sealed class RiseOrDescent
        {
            internal UnitEntityData Unit;
            internal VerticalMotion Motion;
            internal Vector3 Anchor;
            internal int Started;
            internal Action<VerticalMotion> KeyReceipt;
            internal string StopCause;

            // The stopping step of a walk this order interrupted (Core StoppingStep): frames left to observe it, the walk's
            // heading at the interrupt, and the step followed (once).
            internal int StoppingTicks;
            internal Vector2 StopHeading;
            internal float Followed;

            // Sprint 20 (B3, Codex R1-F2): the game's walk to an exit this descent follows while it is the unit's unfinished
            // command; null once it is over (the ordinary sideways rule from there).
            internal Kingmaker.UnitLogic.Commands.Base.UnitCommand FollowedWalk;

            // Codex R1-F1: told once the order has settled (the low-passage log line with the movement actually charged).
            internal Action<VerticalMotion> Settled;
        }

        /// <summary>Stopping steps of interrupted walks followed by height changes since load (the lab).</summary>
        internal static int StoppingStepsFollowed { get; private set; }

        /// <summary>How the latest height change that did not arrive ended, and what stopped it (the lab and the log; Sprint 17).</summary>
        internal static string LastVerticalEnd { get; private set; }

        // Set when FinishVertical has told the player how a takeoff ended, so the tick adds no second line.
        private static bool takeoffEndShown;

        private static readonly Dictionary<string, RiseOrDescent> vertical = new Dictionary<string, RiseOrDescent>();

        // Set while a descent or landing for a low passage is started under one of the game's own moves (NativePassage):
        // that move is held, never replaced, and goes on once the height is made.
        private static int keepingWalk;
        // Set while the exit gather starts a descent under the unit's walk to the exit (that walk), which keeps moving the flyer.
        private static Kingmaker.UnitLogic.Commands.Base.UnitCommand followedExitWalk;
        /// <summary>
        /// The unit's current flight order (a course or a height change), or null: a climb confirmed by key is bound to the
        /// order it was offered over (Sprint 18, A3).
        /// </summary>
        internal static object CurrentOrderOf(UnitEntityData unit)
        {
            if (unit == null) return null;
            if (legs.TryGetValue(unit.UniqueId, out PendingLeg leg)) return leg;
            return vertical.TryGetValue(unit.UniqueId, out RiseOrDescent order) ? order : null;
        }

        internal static bool Landing(UnitEntityData unit) => unit != null && vertical.TryGetValue(unit.UniqueId, out var v)
            && !v.Motion.Finished && v.Motion.Landing;

        internal static VerticalMotion VerticalFor(UnitEntityData unit) =>
            unit != null && vertical.TryGetValue(unit.UniqueId, out var order) && ReferenceEquals(unit, order.Unit)
                ? order.Motion : null;

        // Codex R1-F1: what to tell once the unit's current height order settles; false when it has none.
        internal static bool BindSettled(UnitEntityData unit, Action<VerticalMotion> settled)
        {
            if (unit == null || !vertical.TryGetValue(unit.UniqueId, out var order) || !ReferenceEquals(unit, order.Unit)) return false;
            order.Settled = settled;
            return true;
        }

        internal static void BindKeyReceipt(UnitEntityData unit, Action<VerticalMotion> receipt)
        {
            if (vertical.TryGetValue(unit.UniqueId, out var order) && ReferenceEquals(unit, order.Unit))
                order.KeyReceipt = receipt;
        }

        internal static ControlResult BeginVertical(IFlightBody body, FlightQuote quote, ControlContext context)
        {
            var unit = ((UnitFlightBody)body).Unit;
            string id = body.Id;
            ControlResult Refuse(string why) => new ControlResult(quote.Action, why, quote.From, quote.From, 0f, quote.Mode);
            if (!FlightInput.InOrdinaryPlay() || !FlightPilot.PlayerDirected(unit) || !unit.Descriptor.State.CanMove)
                return Refuse("the character cannot move now");
            if (!Replaceable(unit)) return Refuse("wait for a safe height");
            if (vertical.TryGetValue(id, out var old) && old.Motion.Quote.To == quote.To)
                return Refuse("already on the way");
            var walk = unit.Commands.Move;
            if (keepingWalk == 0 && walk != null && !walk.IsFinished && !IsOwnLegMove(unit, walk) && (!walk.CreatedByPlayer || unit.Commands.HasAiCommand()))
                return Refuse("another movement is controlling this character");
            float speed = FlightApi.FlightSpeedMps(unit);
            if (!(speed > 0f)) return Refuse("no movement speed");
            float climb = quote.To.GetValueOrDefault() - (quote.From ?? Main.TakeoffAltitude);
            if (climb > 0f && context.PilotClimbGate != null)
            {
                string refusal = context.PilotClimbGate(climb);
                if (refusal != null) return Refuse(refusal);
            }
            if (!FlightApi.Active || !ReferenceEquals(walk, unit.Commands.Move) || FlightApi.OwnedAltitude(unit) != quote.From)
                return Refuse("the command changed during approval");
            bool keepWalk = keepingWalk > 0;
            var motion = new VerticalMotion(FlightApi.Controller, body, quote, context.Source, context.Budget, speed,
                token => FlightApi.TakeoffSpeed(unit, token));
            // Whatever stops the moving agent here (the retired course's leg or the walk below), its stopping step follows
            // (s18-c3: the pad's column order retired a moving leg first, so the walk read finished).
            bool stoppedWalk = !keepWalk && unit.View?.AgentASP?.IsReallyMoving == true;
            Vector2 stopHeading = stoppedWalk ? unit.View.AgentASP.MoveDirection : Vector2.zero;
            RetireCourse(unit);
            if (!keepWalk && walk != null && !walk.IsFinished && ReferenceEquals(walk, unit.Commands.Move))
            {
                issuing++;
                try { walk.Interrupt(false); }
                finally { issuing--; }
            }
            RememberCommands(unit);
            vertical[id] = new RiseOrDescent
            {
                Unit = unit, Motion = motion, Anchor = unit.Position, Started = Time.frameCount, StoppingTicks = stoppedWalk ? StoppingStep.Ticks : 0, StopHeading = stopHeading,
                FollowedWalk = keepWalk ? followedExitWalk : null,
            };
            return new ControlResult(quote.Action, null, quote.From, quote.From, 0f, quote.Mode, pending: true);
        }

        /// <summary>
        /// One movement tick of the game's agent for <paramref name="unit"/> (FloorGuard's tick hooks): if a height change of
        /// the unit interrupted a moving walk and still awaits that walk's stopping step, a step made in this tick that
        /// StoppingStep accepts moves the order's anchor by exactly that step, once (Codex R1-F4).
        /// </summary>
        internal static void StoppingTick(UnitEntityData unit, Vector3 before, Vector3 after, float deltaSeconds)
        {
            if (unit == null || !vertical.TryGetValue(unit.UniqueId, out var order) || order.StoppingTicks <= 0 || order.Motion.Finished) return;
            Vector3 step = after - before;
            if (!StoppingStep.Follows(step.x, step.z, order.StopHeading.x, order.StopHeading.y, unit.CurrentSpeedMps, deltaSeconds)) return;
            order.Anchor += new Vector3(step.x, 0f, step.z);
            order.Followed = new Vector2(step.x, step.z).magnitude;
            order.StoppingTicks = 0;
            StoppingStepsFollowed++;
        }

        private static void FinishVertical(string id, RiseOrDescent order)
        {
            if (order.Motion.Writing || !vertical.TryGetValue(id, out var current) || current != order) return;
            vertical.Remove(id);
            var motion = order.Motion;
            if (motion.Reason != "arrived")
            {
                LastVerticalEnd = Time.frameCount + " " + order.Unit?.CharacterName + " " + motion.Quote.Action + " " + motion.Reason + " at "
                    + motion.Height.ToString("0.000") + " m" + (order.StopCause != null ? " (" + order.StopCause + ")" : "");
                Main.Log("Vertical order ended: " + LastVerticalEnd);
                // R36: a takeoff that ends short says whether the flyer landed or still flies, whatever ended it.
                if (motion.TakingOff && motion.Reason != "transferred" && order.Unit != null)
                {
                    takeoffEndShown = true;
                    FlightInput.ShowMessage(HeightChangeEnds.TakeoffEnded(order.Unit.CharacterName, FlightApi.OwnedAltitude(order.Unit), FlightApi.Controller?.Limits.Minimum ?? Main.TakeoffAltitude));
                }
            }
            if (motion.Quote.Charged)
                FlightApi.RecordContinuousSettlement("vertical=" + motion.Quote.Action + " quote=" + motion.Quote.Metres.ToString("0.0000")
                    + " charged=" + (motion.SpentSeconds * motion.Quote.SpeedMetresPerSecond).ToString("0.0000")
                    + " height=" + motion.Height.ToString("0.0000") + " outcome=" + motion.Reason);
            if (orderMarker != null && orderMarker.Unit == order.Unit) ClearOrderMarker("vertical order ended");
            order.KeyReceipt?.Invoke(motion);
            order.Settled?.Invoke(motion);
        }

        /// <summary>
        /// Ends a height change under way for the unit where it is, settled for the height actually made (a hit to the wings
        /// during a paid ascent, Pro review R18 / S16-08).
        /// </summary>
        internal static void StopVerticalFor(UnitEntityData unit)
        {
            if (unit != null) StopVertical(unit.UniqueId, false);
        }

        private static void StopVertical(string id, bool transfer)
        {
            if (!vertical.TryGetValue(id, out var order)) return;
            if (order.StopCause == null) order.StopCause = (transfer ? "transferred by " : "stopped by ") + Caller();
            if (transfer) order.Motion.Transfer();
            else order.Motion.Stop();
            if (order.Motion.Finished) FinishVertical(id, order);
        }

        internal static void TickVertical()
        {
            if (vertical.Count == 0 || GamePaused()) return;
            float seconds = Game.Instance?.TimeController?.GameDeltaTime ?? 0f;
            foreach (var pair in vertical.ToArray())
            {
                var order = pair.Value;
                var unit = order.Unit;
                var motion = order.Motion;
                if (motion.Finished) { FinishVertical(pair.Key, order); continue; }
                if (order.Started == Time.frameCount) continue;
                if (unit == null || unit.Destroyed || FlyDescent.Descending(unit))
                {
                    order.StopCause = unit == null || unit.Destroyed ? "unit gone" : "protected descent";
                    StopVertical(pair.Key, true);
                    continue;
                }
                // The window in which the interrupted walk's stopping step may be observed (in the movement tick: StoppingTick).
                if (order.StoppingTicks > 0) order.StoppingTicks--;
                // Codex R1-F2: the exit walk is followed only while it is still this unit's unfinished command; once it is over
                // (arrived, cancelled or replaced) the ordinary rule applies from where the flyer then stands.
                bool following = order.FollowedWalk != null && !order.FollowedWalk.IsFinished && unit.Commands.Raw.Contains(order.FollowedWalk);
                if (order.FollowedWalk != null && !following)
                {
                    order.FollowedWalk = null;
                    order.Anchor = unit.Position;
                }
                float moved = (unit.Position - order.Anchor).To2D().magnitude;
                bool interrupted = !FlightInput.InOrdinaryPlay() || FlightInput.CurrentCombatMode() != motion.Quote.Mode
                    || !FlightPilot.PlayerDirected(unit) || !unit.Descriptor.State.CanMove
                    || VerticalAnchor.MovedAway(following, moved, VerticalAnchor.WalkStep(unit.CurrentSpeedMps, seconds));
                if (following && !interrupted) order.Anchor = unit.Position;
                if (interrupted && order.StopCause == null)
                    order.StopCause = !FlightInput.InOrdinaryPlay() ? "not ordinary play: " + Game.Instance?.CurrentMode
                        : FlightInput.CurrentCombatMode() != motion.Quote.Mode ? "combat mode " + FlightInput.CurrentCombatMode() + ", quoted " + motion.Quote.Mode
                        : !FlightPilot.PlayerDirected(unit) ? "not player-directed"
                        : !unit.Descriptor.State.CanMove ? "cannot move"
                        : "moved " + moved.ToString("0.000") + " m sideways" + (following ? " in one tick of the exit walk" : "");
                try
                {
                    if (interrupted) motion.Stop();
                    if (!motion.Finished) motion.Tick(seconds, KeepLandingPrice(unit) || Reviewing(unit, order));
                }
                catch (Exception exception)
                {
                    // The controller owns recovery of a faulted write. Do not advance
                    // that motion again or skip the other members of the formation.
                    Main.Log("Vertical flight interrupted: " + exception.Message);
                    if (order.StopCause == null) order.StopCause = "fault: " + exception.Message;
                    motion.Fault();
                }
                if (motion.Finished)
                {
                    takeoffEndShown = false;
                    FinishVertical(pair.Key, order);
                    if (!takeoffEndShown && order.KeyReceipt == null && motion.Reason != "arrived" && motion.Reason != "transferred" && motion.Reason != "stopped")
                        FlightInput.ShowMessage(unit.CharacterName + ": " + motion.Reason + ".");
                }
            }
        }
    }
}
