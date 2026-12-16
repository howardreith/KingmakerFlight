using System;

namespace KingmakerFlight.Core
{
    /// <summary>Optional spatial check supplied by a body that uses native placement.</summary>
    public interface IFloorClearance
    {
        string CheckHeight(float target);
    }

    /// <summary>Metres. Compare each short step with the previous low contact.
    /// The high placement ray is evidence of risk, never a new floor anchor.</summary>
    public static class FloorSafety
    {
        public const float Step = 0.2f;
        public const float Rise = 0.45f;
        public const string Missing = "cannot verify the supporting floor here";
        public const string Rebase = "the game would place this flyer on a different floor. Fly lower";
        public const string Blocked = "there is not enough clearance for the flyer";
        public const string Unknown = "higher airspace is unverified indoors. Try a low hover";

        public static string Support(float previous, float? floor, float? placement, float? sphereLift)
        {
            if (!floor.HasValue || !(Math.Abs(floor.Value - previous) <= Rise)
                || !placement.HasValue || !sphereLift.HasValue) return Missing;
            if (!(Math.Abs(placement.Value - floor.Value) <= 0.01f) || !(sphereLift.Value >= 0f && sphereLift.Value <= 0.25f))
                return Rebase;
            return null;
        }

        // An unreviewed interior has a conservative three-metre band for
        // the entire body. Open-air travel still needs support and clearance.
        public static string Body(bool outdoor, float top, bool obstructed) =>
            obstructed ? Blocked : !outdoor && !(top <= 3f) ? Unknown : null;
    }
}
