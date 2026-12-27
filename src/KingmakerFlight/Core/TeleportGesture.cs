using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R23, owner item 5): the arrival height of a point teleport aimed for a flying
    /// caster, chosen as a destination order's height is (D1): a new Ctrl press over a floor point pins that point, and
    /// vertical mouse motion with Ctrl held sets the height; releasing Ctrl keeps the edit, and the floor point stays pinned
    /// until the pointer moves more than <see cref="DestinationPlan.RetargetPixels"/> from where Ctrl was released. The
    /// wheel stays the camera's. A Ctrl already held when the targeting started pins nothing until it is pressed again.
    /// </summary>
    public sealed class TeleportGesture
    {
        private bool ctrlWas, kept;
        private float initial, lastY, offset, releaseX, releaseY;

        /// <summary>The arrival height (metres above the target floor) and whether the floor point is pinned by Ctrl now.</summary>
        public float Height { get; private set; }

        public bool Pinned { get; private set; }

        /// <summary>Whether a pinned floor point applies at this pointer (pinned, or kept since the release).</summary>
        public bool KeepsFloor(float x, float y)
        {
            if (Pinned) return true;
            if (!kept) return false;
            float dx = x - releaseX, dy = y - releaseY;
            if (dx * dx + dy * dy <= DestinationPlan.RetargetPixels * DestinationPlan.RetargetPixels) return true;
            kept = false;
            return false;
        }

        /// <summary>The targeting started: the caster's current height, and Ctrl as it is held now.</summary>
        public void Begin(float height, bool ctrlHeld)
        {
            Height = height;
            ctrlWas = ctrlHeld;
            Pinned = kept = false;
            offset = 0f;
        }

        /// <summary>
        /// One frame: true when a new Ctrl press pins the floor point under the pointer on this frame (the caller records
        /// it). Without a floor point under the pointer a press pins nothing.
        /// </summary>
        public bool Tick(bool ctrlHeld, bool floorUnderPointer, float x, float y, float screenHeight, float seconds, AltitudeLimits limits)
        {
            bool pinned = false;
            if (ctrlHeld && !ctrlWas && floorUnderPointer)
            {
                initial = Height;
                offset = 0f;
                lastY = y;
                Pinned = kept = true;
                pinned = true;
            }
            else if (ctrlHeld && Pinned)
            {
                offset = AimGesture.Advance(offset, y - lastY, y, screenHeight, seconds, initial, limits);
                lastY = y;
                Height = AimGesture.TargetHeight(initial, offset, limits);
            }
            else if (!ctrlHeld && Pinned)
            {
                Pinned = false;
                releaseX = x;
                releaseY = y;
            }
            ctrlWas = ctrlHeld;
            return pinned;
        }

        /// <summary>The height lowered to what the destination allows (the ability's range in three dimensions).</summary>
        public void Limit(float highest, float minimum) => Height = Math.Max(minimum, Math.Min(Height, highest));
    }
}
