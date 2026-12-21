using System;

namespace KingmakerFlight.Core
{
    /// <summary>Visual state only. Sample the mechanical X/Z once per game frame after motion.</summary>
    public sealed class CruisePose
    {
        private bool sampled, oriented;
        private float lastX, lastZ, vx, vz, travel, bank, returnWeight;
        public float Yaw { get; private set; }
        public float Weight => Ease(travel);
        public float Lean => 66f * Weight;
        public float LegPitch => 54f * Weight;
        public float Bank => bank * Weight;
        public float UpperWeight => Ease(returnWeight);

        private static float Ease(float x) => x * x * (3f - 2f * x);
        private static float Clamp(float value, float bound) => Math.Max(-bound, Math.Min(value, bound));
        private static float Follow(float seconds, float tau) => (float)(1d - Math.Exp(-seconds / tau));

        public void Reset()
        {
            sampled = oriented = false;
            vx = vz = travel = bank = returnWeight = Yaw = 0f;
        }

        public void Observe(float x, float z, float seconds, bool acting)
        {
            if (acting) returnWeight = 0f;
            if (!(seconds > 0f)) return;
            if (!sampled)
            {
                sampled = true;
                lastX = x;
                lastZ = z;
                return;
            }
            float dx = x - lastX, dz = z - lastZ;
            lastX = x;
            lastZ = z;
            float square = dx * dx + dz * dz;
            if (seconds > .35f || square > 4f || square > 400f * seconds * seconds)
            {
                // A warp, a long gap or a discontinuous sample cannot supply a heading.
                Reset();
                return;
            }

            if (!acting) returnWeight = Math.Min(1f, returnWeight + seconds / .24f);
            float alpha = Follow(seconds, .075f);
            vx += (dx / seconds - vx) * alpha;
            vz += (dz / seconds - vz) * alpha;
            float speed = (float)Math.Sqrt(vx * vx + vz * vz);
            float turn = 0f;
            if (speed >= HoverPose.TravelSpeed && square > 1e-10f)
            {
                float target = (float)(Math.Atan2(vx, vz) * 180.0 / Math.PI);
                if (!oriented) Yaw = target;
                oriented = true;
                float angle = (target - Yaw + 540f) % 360f - 180f;
                turn = Clamp(angle, 360f * seconds);
                Yaw = (Yaw + turn + 540f) % 360f - 180f;
            }

            // A small dead band lets the animation bridge a single stalled frame at a corner.
            bool moving = speed >= (travel > 0f ? .32f : HoverPose.TravelSpeed);
            travel = HoverPose.TravelWeight(travel, moving && !acting ? HoverPose.TravelSpeed : 0f, seconds);
            bank += (Clamp(-turn / seconds * .05f, 16f) - bank) * Follow(seconds, .13f);
            if (travel <= 0f) { bank = 0f; oriented = false; }
        }
    }
}
