using System;

namespace KingmakerFlight.Core
{
    /// <summary>Height and pointer ownership of one mouse/keyboard destination preview.</summary>
    public sealed class DestinationPlan
    {
        public const float RetargetPixels = 6f;

        public static bool InOwnColumn(float distanceToSnappedPoint, float floorDelta = 0f) =>
            distanceToSnappedPoint <= AimPlan.VerticalOnlyRadius && Math.Abs(floorDelta) <= FloorSafety.Rise;

        public bool NeedsColumnRefresh(bool vertical, float distanceToSnappedPoint, float floorDelta = 0f) =>
            !OverFlyer && vertical != InOwnColumn(distanceToSnappedPoint, floorDelta);

        // A level redirect samples the actual altitude when the path is accepted.
        // An explicit height is a snapshot. Later changes to the editor cannot alter a sibling.
        public float AtHandoff(float current) => Explicit ? Height : current;

        public DestinationPlan ForMember(float current, long serial, string token, object memberTurn) =>
            new DestinationPlan(AtHandoff(current), serial, token, memberTurn) { Explicit = Explicit };

        public static bool Available(bool aimReady, bool bindingsReady) => aimReady && bindingsReady;
        private bool sampled;
        private float pointerX, pointerY;
        public bool Explicit { get; private set; }
        public bool OverFlyer { get; private set; }
        private bool stickMark;

        // Stick input selects a floor mark even when it lands within the
        // current column. Subsequent height input must not unpin that mark.
        public void MarkWithStick()
        {
            stickMark = true;
            OverFlyer = false;
        }

        // A quick combat click can return a price for a level redirect. It needs a
        // second click even in the default mouse mode. This never pins a height.
        private bool offered;
        public bool NeedsDecision => Explicit || offered;
        public void OfferTerms() => offered = true;
        public void ChangePoint() => offered = false;
        public float Height { get; private set; }

        private readonly long flight;
        private readonly string source;
        private readonly object turn;

        public DestinationPlan(float height, long flight = -1, string source = null, object turn = null)
        {
            Height = height;
            this.flight = flight;
            this.source = source;
            this.turn = turn;
        }

        public bool Matches(long currentFlight, string currentSource, object currentTurn) =>
            flight == currentFlight && source == currentSource && ReferenceEquals(turn, currentTurn);

        /// <summary>A Page key with no explicit plan always starts at the flyer's column.</summary>
        public bool StartOverFlyer(bool pageKey) => pageKey && !Explicit;

        public void EditHeight(float current, int steps, AltitudeLimits limits) =>
            Nudge(current, steps * FlightDefaults.Step, limits);

        public void Nudge(float current, float metres, AltitudeLimits limits)
        {
            if (metres == 0f) return;
            if (!Explicit) OverFlyer = !stickMark;
            Height = Math.Max(limits.Minimum, Math.Min(limits.Maximum,
                (Explicit ? Height : current) + metres));
            Explicit = true;
        }

        /// <summary>Whether a world-position sample should update the endpoint. UI gaps have no displacement.</summary>
        public bool TrackPointer(bool world, float x, float y, bool editing)
        {
            if (!world)
            {
                sampled = false;
                return false;
            }

            bool follow = !Explicit;
            if (sampled && Explicit && !editing)
            {
                float dx = x - pointerX, dy = y - pointerY;
                follow = dx * dx + dy * dy > RetargetPixels * RetargetPixels;
            }
            if (follow) OverFlyer = false;
            if (!sampled || follow || editing)
            {
                pointerX = x;
                pointerY = y;
                sampled = true;
            }
            // Passive hover follows the current floor hit even on the first detent.
            // Once explicit, edits only update the screen baseline and the height.
            return follow;
        }

        public static bool WorldMove(bool floor, bool ui, bool shift, bool nativeStep) =>
            floor && !ui && !shift && !nativeStep;

        /// <summary>How far the floor under a still pointer may drift (camera settling, a different hit) and keep a level preview.</summary>
        public const float KeepWorldMetres = 0.25f;

        /// <summary>
        /// Sprint 16 (owner item 6): a level preview stays on the floor point it was drawn for while the pointer stays within
        /// the retarget tolerance of where it was drawn, so a click there approves the drawn offer instead of starting a new,
        /// unseen one. An explicit plan has its own pin and retarget rule.
        /// </summary>
        public bool KeepsDrawnPoint(float anchorX, float anchorY, float x, float y, float worldMetres)
        {
            if (Explicit || !(worldMetres <= KeepWorldMetres)) return false;
            float dx = x - anchorX, dy = y - anchorY;
            return dx * dx + dy * dy <= RetargetPixels * RetargetPixels;
        }

        public bool Pinned { get; private set; }
        private float initial, lastY, offset;
        public float Offset => offset;

        public void Pin(float current, float x, float y)
        {
            OverFlyer = false;
            initial = Explicit ? Height : current;
            Height = initial;
            Explicit = Pinned = sampled = true;
            pointerX = x;
            pointerY = lastY = y;
            offset = 0;
        }

        public void Adjust(float y, float screenHeight, float seconds, AltitudeLimits limits)
        {
            if (!Pinned) return;
            offset = AimGesture.Advance(offset, y - lastY, y, screenHeight, seconds, initial, limits);
            lastY = y;
            Height = AimGesture.TargetHeight(initial, offset, limits);
        }

        public void Release(float x, float y)
        {
            Pinned = false;
            pointerX = x;
            pointerY = y;
            sampled = true;
        }

        public bool OwnsCancel(bool pending) => NeedsDecision || pending;
        public bool AcceptsEnter(bool shownAllowed, bool editedThisPoll) => Explicit && shownAllowed && !editedThisPoll;
    }

    /// <summary>A press claimed by Flight belongs to it until the end of its release frame.</summary>
    public sealed class CtrlClick
    {
        private string submitted;
        public bool Duplicate(bool held, string selection) =>
            held && submitted != null && string.Equals(selection, submitted, StringComparison.Ordinal);
        public void Consume(string selection) => submitted = selection;
        public void Release() => submitted = null;
    }

    /// <summary>Key edges claimed by Flight remain owned through the release frame.</summary>
    public sealed class DestinationPress
    {
        private int lastFrame = -1;
        public bool Held { get; private set; }
        public bool Owns(int frame) => Held || frame == lastFrame;

        public void Claim(int frame)
        {
            Held = true;
            lastFrame = frame;
        }

        public bool FreshDown(int frame, bool down, bool held)
        {
            if (!Held) return down;
            lastFrame = frame;
            Held = held || down;
            return false;
        }

        public void Reset()
        {
            Held = false;
            lastFrame = -1;
        }
    }
}
