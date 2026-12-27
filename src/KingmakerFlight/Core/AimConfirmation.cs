using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// The game side of an aim's confirmation (Codex round 10, R2-F7): the pathfinder, the clock and pause, the drawing, the
    /// flyer's position and owner, the route geometry and the order's effects. FlightAim implements it over the game; the
    /// tests implement it with a controlled clock, a scheduled route agent and counted effects.
    /// </summary>
    public interface IAimWorld<TRoute> : IConfirmationHost, IOrderEffects where TRoute : class
    {
        /// <summary>The aim this confirmation belongs to was cleared or replaced.</summary>
        bool Ended { get; }

        /// <summary>The order the flyer is moving under now (null at rest).</summary>
        object MovingOwner { get; }

        float? Height { get; }
        bool Continuing { get; }
        bool HasDestination { get; }
        bool ExplicitDestination { get; }

        /// <summary>A height-only order whose flyer moved more than 5 cm since it was shown.</summary>
        bool VerticalMoved { get; }

        bool CanAct { get; }
        bool PointerModeDefault { get; }
        bool SameApprovedPath();
        int Count(TRoute route);
        TRoute Copy(TRoute route);

        /// <summary>The quote from where the flyer is now (the preview's).</summary>
        AimQuote Requote();

        /// <summary>The quote the decision is made on (refused outright when the flyer is no longer airborne).</summary>
        AimQuote DecisionQuote();

        void FollowFlyer();

        /// <summary>Draws the preview; the drawing calls <see cref="AimConfirmation{TRoute,TPoint}.Render"/>.</summary>
        void Draw();

        void PreviewWhenStill();
        void EndReview();
        void Recheck(object owner);
        void RememberCommands();
        void NoteHeld(float allowedAt);
        void Trace(string note);
        void Show(string message);
        void Clear(string reason);
        void CancelSuperseded();
        void CancelBy(string why);
        void SettleEndedOwner();
        void ReviewRedirect();
        void RefuseRoute(string why);
        void OfferTerms();
        void ReleaseUnlessHeld();
        void TargetAtHandoff();
        void FollowOverFlyer();
        void ResetRefreshes();
    }

    /// <summary>
    /// An aim's confirmation, as both input devices handle it (Codex round 10, R2-F7): what the preview rendered (the shown
    /// offer and the last allowed one), the route state the pathfinder's preview and verification answers change, and the
    /// press: the pad's (and the Ctrl-held aim's) through <see cref="PadFrame"/>, the mouse's destination click through
    /// <see cref="MouseConfirm"/> and <see cref="MouseFrame"/>; both decide through <see cref="Decide"/>. Generic over the
    /// game's route and point so the same code runs in the game and in the tests.
    /// </summary>
    public sealed class AimConfirmation<TRoute, TPoint> where TRoute : class
    {
        public readonly HeldOffer Offer = new HeldOffer();
        public readonly ConfirmationWindow Window = new ConfirmationWindow();

        public bool VerticalOnly;
        public AimQuote Quote;
        public bool QuoteShown;
        public TRoute Route, FoundRoute;
        public string RouteProblem = AimRoute.Pending;
        public bool Waiting;

        public TRoute DrawnRoute, DrawnFoundRoute;
        public TPoint DrawnFrom;
        public object DrawnOwner;
        public float DrawnMovement;

        public AimQuote AllowedQuote;
        public TRoute AllowedRoute, AllowedFoundRoute;
        public TPoint AllowedFrom;
        public object AllowedOwner;
        public float AllowedMovement;

        public AimApproval? Approval;
        public object ApprovedOwner;
        public float ApprovedMovement;
        public TRoute ShownRoute, ShownFoundRoute;
        public TPoint ShownFrom;
        public bool CommitRequested;
        public bool HeightInstructed;
        public bool CtrlReleasedSinceClick;
        public string Superseded;

        private readonly Func<TRoute, TRoute> copy;

        public AimConfirmation(Func<TRoute, TRoute> copy) { this.copy = copy; }

        private TRoute Copy(TRoute route) => route == null ? null : copy(route);

        /// <summary>One drawn frame: the offer as rendered, and the last allowed one.</summary>
        public void Render(TPoint flyerAt, object owner, float movement, float now)
        {
            DrawnRoute = Route == null || !Quote.Allowed ? null : Copy(Route);
            DrawnFoundRoute = Copy(FoundRoute);
            DrawnFrom = flyerAt;
            DrawnOwner = owner;
            DrawnMovement = movement;
            // What this frame renders, as the held-click rule reads it: an allowed offer, the searching cue, or anything else.
            Offer.Rendered(DrawnRoute != null ? RenderedCue.Allowed
                : Route == null && RouteProblem == AimRoute.Pending ? RenderedCue.Searching : RenderedCue.Other, now);
            if (DrawnRoute == null) return;
            AllowedQuote = Quote;
            AllowedRoute = DrawnRoute;
            AllowedFoundRoute = DrawnFoundRoute;
            AllowedFrom = DrawnFrom;
            AllowedOwner = DrawnOwner;
            AllowedMovement = DrawnMovement;
        }

        /// <summary>The player edited the request (its height): what was shown is no longer what a press approves.</summary>
        public void Edited()
        {
            QuoteShown = false;
            Offer.Edited();
        }

        /// <summary>The pathfinder's answer arrives (preview or verification): the wait ends and the answer is timed.</summary>
        public bool Answering(float now)
        {
            if (!Waiting) return false;
            Waiting = false;
            Window.Answered(now);
            return true;
        }

        /// <summary>
        /// The check did not come back in time: the press approves nothing any more and the route is asked afresh by the
        /// preview; the label then shows the quote from where the flyer is now, made without the route (the caller quotes it
        /// after this reset).
        /// </summary>
        public void Expire()
        {
            CommitRequested = Waiting = QuoteShown = false;
            Route = FoundRoute = null;
            Approval = null;
            ApprovedOwner = null;
            RouteProblem = AimRoute.AgentBusy;
        }

        /// <summary>The press's one reading (R9-F1): a held offer stands only for the moving owner it was drawn for.</summary>
        public PressSnapshot PressAt(bool shownAllowed, object movingOwner, float now) =>
            PressSnapshot.Take(Offer, shownAllowed, !VerticalOnly && AllowedRoute != null && ReferenceEquals(movingOwner, AllowedOwner), now);

        /// <summary>The pad's answer to a fresh press that approved nothing (R7-F1, R8-F2), or null.</summary>
        public string PadUnapproved(PadDestinationInput pad) =>
            pad.Unapproved && !VerticalOnly ? PressFeedback.ForUnapproved(Offer.LastCue, Quote.Refusal ?? RouteProblem) : null;

        /// <summary>Why the order as it would be made now is not the one the press approved (null: it is).</summary>
        public string Problem(AimQuote quote, IAimWorld<TRoute> world)
        {
            var approval = Approval.Value;
            float? height = world.Height;
            if (!world.HasDestination) return approval.Refusal(quote, height, HeightInstructed);
            bool advancing = world.Continuing;
            if (!advancing && (ApprovedOwner != null || (VerticalOnly && world.VerticalMoved))) return AimApproval.OrderChanged;
            return approval.RedirectRefusal(quote, height, HeightInstructed, advancing, !world.ExplicitDestination);
        }

        /// <summary>The decision: the order as it would be made now against the approval, then cancel, refuse, or roll and dispatch.</summary>
        public PressOutcome Decide(IAimWorld<TRoute> world)
        {
            AimQuote quote = world.DecisionQuote();
            Quote = quote;
            string changed = quote.Allowed && Approval.HasValue ? Problem(quote, world) : null;
            Approval = null; // one press, one decision: whatever follows needs a new press
            return ConfirmationSequence.Decide(quote, changed, world.CanAct, world);
        }

        /// <summary>
        /// One frame of the pad's (and the Ctrl-held aim's) confirmation (FlightAim.Poll): a pending press's cancellation, wait
        /// and decision; otherwise the preview, and a press on what the frame began with.
        /// </summary>
        public void PadFrame(bool pressed, bool overUi, bool cancel, PressSnapshot? carried, IAimWorld<TRoute> world)
        {
            if (CommitRequested)
            {
                // A height key, the panel or the Wings icon since the press: that instruction stands.
                if (HeightInstructed) { world.CancelSuperseded(); return; }
                if (cancel) { world.Clear("flight order cancelled"); return; }
                if (!world.PointerModeDefault) { world.Clear("flight order cancelled: ability targeting started"); return; }
                if (Superseded != null)
                {
                    // The game's Stop or Hold, or another order, came while the press waited.
                    world.CancelBy(Superseded == "stopped" ? "the character was stopped" : "the character was given another order");
                    return;
                }
                if (!VerticalOnly && ConfirmationSequence.Await(Window, world)) return;
                if (VerticalOnly)
                {
                    if (world.Paused) return;
                    CommitRequested = false;
                    world.FollowOverFlyer();
                    Decide(world);
                    return;
                }
            }
            else
            {
                if (cancel) { world.Clear("flight order cancelled"); return; }
                if (!world.PointerModeDefault) { world.Clear("flight order cancelled: ability targeting started"); return; }
                world.PreviewWhenStill();
            }

            if (CommitRequested)
            {
                world.TargetAtHandoff();
                CommitRequested = false;
                if (Route == null || !world.SameApprovedPath())
                {
                    string why = Route == null ? RouteProblem ?? "no route to that point" : "the route changed since the preview; check it again";
                    world.FollowFlyer();
                    Quote = world.Requote();
                    world.ReviewRedirect();
                    world.RefuseRoute(why);
                    world.Draw();
                    world.ReleaseUnlessHeld();
                    return;
                }
                // Follow the rechecked route for a moving handoff, or the originally displayed route for a stationary order.
                TRoute rechecked = Route;
                if (!world.Continuing) Route = ShownRoute;
                world.FollowFlyer();
                Decide(world);
                if (!world.Ended)
                {
                    // Refused with the preview kept: from here on the preview shows the route this check found.
                    Route = rechecked;
                    world.FollowFlyer();
                    Quote = world.Requote();
                    world.Draw();
                    world.ReleaseUnlessHeld();
                }
                return;
            }

            // The label and route on screen as this frame began (drawn last frame) are what a press in this frame was made on.
            AimQuote onScreen = Quote;
            bool wasShown = QuoteShown;
            TRoute routeOnScreen = DrawnRoute, foundOnScreen = DrawnFoundRoute;
            TPoint fromOnScreen = DrawnFrom;
            object shownOwner = DrawnOwner;
            float shownMovement = DrawnMovement;
            // One reading per press (R9-F1), taken before this frame's route data and draw replace what it reads.
            PressSnapshot press = !pressed || overUi ? default(PressSnapshot)
                : carried ?? PressAt(wasShown && onScreen.Allowed, world.MovingOwner, world.Now);
            bool held = press.Approves == PressApproves.HeldOffer;
            AimQuote heldQuote = AllowedQuote;
            TRoute heldRoute = AllowedRoute, heldFound = AllowedFoundRoute;
            TPoint heldFrom = AllowedFrom;
            object heldOwner = AllowedOwner;
            float heldMovement = AllowedMovement;
            world.FollowFlyer();
            Quote = world.Requote();
            if (!Quote.Allowed) world.EndReview();
            world.Draw();
            QuoteShown = true;
            if (!pressed || overUi) return;
            if (held)
            {
                world.NoteHeld(press.HeldSince.Value);
                fromOnScreen = heldFrom;
                shownOwner = heldOwner;
                shownMovement = heldMovement;
                routeOnScreen = heldRoute;
                foundOnScreen = heldFound;
                onScreen = heldQuote;
                wasShown = true;
            }
            ShownFrom = fromOnScreen;
            ApprovedOwner = shownOwner;
            ApprovedMovement = shownMovement;
            world.Recheck(shownOwner);
            // The shown or the held offer's approval; a press that approves neither still records what it was made on (its
            // shown refusal), so the order is refused with the reason the player saw.
            Approval = PressFlow.Approve(press.Approves, onScreen, onScreen) ?? AimApproval.Of(wasShown ? onScreen : Quote);
            world.Trace("click on " + AimPlan.Shown(wasShown ? onScreen : Quote).ToString().ToLowerInvariant() + (wasShown ? "" : " (not yet on screen)"));
            // No order is approved by a press that never saw it (the aim started, or its route came back, within this frame).
            if (!wasShown && Approval.HasValue && Approval.Value.ShownRefusal == null)
            {
                AimApproval unseen = Approval.Value;
                unseen.ShownRefusal = Quote.Pilot?.CheckDc != null
                    ? "the order's Fly check was not shown before the click: check it and click again"
                    : "the order was not shown before the click: check it and click again";
                Approval = unseen;
            }
            HeightInstructed = false;
            CtrlReleasedSinceClick = false;
            if (VerticalOnly && world.Paused && Quote.Allowed && Approval?.ShownRefusal == null)
            {
                CommitRequested = true;
                world.RememberCommands();
                return;
            }
            // A press that approves nothing (a refusal or a neutral cue, or never saw the order) is decided at once.
            if (!held && (VerticalOnly || !Quote.Allowed || Route == null || Approval?.ShownRefusal != null || routeOnScreen == null))
            {
                Decide(world);
                return;
            }
            // A plan with a route: the route is found again and the order decided once it is back, on the route as drawn.
            ShownRoute = Copy(routeOnScreen);
            ShownFoundRoute = Copy(foundOnScreen);
            CommitRequested = true;
            world.RememberCommands();
            if (Window.Open(world.Now, world.Paused)) world.RequestRoute();
        }

        /// <summary>The mouse's destination click (FlightDestinations): it approves the shown offer, the held one, or nothing.</summary>
        public void MouseConfirm(PressSnapshot press, bool ctrl, IAimWorld<TRoute> world)
        {
            if (press.Approves == PressApproves.HeldOffer)
            {
                // The price last shown, its route and owner, held for the search.
                world.NoteHeld(press.HeldSince.Value);
                Approval = PressFlow.Approve(press.Approves, Quote, AllowedQuote);
                ApprovedOwner = AllowedOwner;
                ApprovedMovement = AllowedMovement;
                ShownRoute = Copy(AllowedRoute);
                ShownFoundRoute = Copy(AllowedFoundRoute);
                ShownFrom = AllowedFrom;
            }
            else
            {
                Approval = PressFlow.Approve(press.Approves == PressApproves.ShownOffer ? press.Approves : PressApproves.Nothing, Quote, AllowedQuote);
                ApprovedOwner = DrawnOwner;
                ApprovedMovement = DrawnMovement;
                ShownRoute = DrawnRoute;
                ShownFoundRoute = DrawnFoundRoute;
                ShownFrom = DrawnFrom;
            }
            CommitRequested = true;
            CtrlReleasedSinceClick = !ctrl;
            world.ResetRefreshes();
            world.Recheck(ApprovedOwner);
            world.RememberCommands();
            if (Window.Open(world.Now, world.Paused, !VerticalOnly)) world.RequestRoute();
            world.Draw();
        }

        /// <summary>One frame of the mouse's preview while no click is pending (FlightDestinations.PollMouse).</summary>
        public void MousePreview(IAimWorld<TRoute> world)
        {
            world.PreviewWhenStill();
            world.FollowFlyer();
            Quote = world.Requote();
            if (!Quote.Allowed) world.EndReview();
            world.Draw();
            QuoteShown = Quote.Allowed;
        }

        /// <summary>
        /// One frame of the mouse's pending click (FlightDestinations.PollMouse): its cancellation, wait, the route compared,
        /// and the decision; terms that changed or a click that approved nothing ask for the price to be checked again.
        /// </summary>
        public void MouseFrame(IAimWorld<TRoute> world)
        {
            if (HeightInstructed) { world.CancelSuperseded(); return; }
            if (Superseded != null) { world.Clear(null); return; }
            if (VerticalOnly && world.Paused) return;
            bool samePath = VerticalOnly;
            if (!VerticalOnly)
            {
                if (ConfirmationSequence.Await(Window, world)) return;
                world.SettleEndedOwner();
                samePath = world.SameApprovedPath();
                // An order from rest flies the route that was drawn once the fresh search confirms it.
                if (samePath && !world.Continuing && ShownRoute != null && world.Count(ShownRoute) >= 2) Route = Copy(ShownRoute);
                if (Route != null) world.FollowFlyer();
            }
            world.TargetAtHandoff();
            CommitRequested = false;
            Quote = world.Requote();
            bool needsTerms = Quote.Charged || Quote.Pilot?.CheckDc != null;
            if (needsTerms && Quote.Allowed && (!Approval.HasValue || Problem(Quote, world) != null || !samePath))
            {
                Approval = null;
                world.OfferTerms();
                QuoteShown = true;
                world.Draw();
                world.Show("Check the movement cost and click again to fly.");
                return;
            }
            if (!needsTerms) Approval = null;
            world.EndReview();
            Decide(world);
        }
    }
}
