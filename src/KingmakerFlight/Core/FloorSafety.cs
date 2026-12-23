using System;

namespace KingmakerFlight.Core
{
    /// <summary>Optional spatial check supplied by a body that uses native placement.</summary>
    public interface IFloorClearance
    {
        string CheckHeight(float target);
        string CheckLanding();
    }

    /// <summary>A low contact belongs to one view in one loaded area. A
    /// replacement starts with its own grounded placement, never the old Y.</summary>
    public sealed class FloorReference
    {
        private object view, scene;
        private float floor;
        public bool Bound => view != null;

        public float? At(object liveView, object liveScene) =>
            Bound && ReferenceEquals(view, liveView) && ReferenceEquals(scene, liveScene) ? floor : (float?)null;

        public void Bind(object liveView, object liveScene, float contact)
        {
            view = liveView;
            scene = liveScene;
            floor = contact;
        }

        // A replacement must actually stand on its measured walkable contact.
        // A hovering transform or an empty cast is not evidence of a floor.
        public static bool Grounded(float feet, float contact, float up, float navigationDistance) =>
            Math.Abs(feet - contact) <= 0.15f && up >= 0.6f && navigationDistance >= 0f && navigationDistance <= 0.3f;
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

        /// <summary>Sprint 16: a low passage on the route where even the minimum hover does not fit.</summary>
        public const string LandFirst = "even the lowest hover does not fit through the passage; land before it and walk through";

        /// <summary>
        /// Sprint 16 (owner item 9): a refusal that a lower flight could avoid (headroom, a low opening or an obstruction at
        /// the body's height), as opposed to a missing floor or a different floor.
        /// </summary>
        public static bool HeightBound(string refusal) =>
            refusal == Unknown || refusal == Blocked || (refusal != null && (refusal.StartsWith("too high for", StringComparison.Ordinal)
                || refusal.StartsWith("too little clearance", StringComparison.Ordinal)));

        public static string Support(float previous, float? floor, float? placement, float? sphereLift)
        {
            if (!floor.HasValue || !(Math.Abs(floor.Value - previous) <= Rise)
                || !placement.HasValue || !sphereLift.HasValue) return Missing;
            if (!(Math.Abs(placement.Value - floor.Value) <= 0.01f) || !(sphereLift.Value >= 0f && sphereLift.Value <= 0.25f))
                return Rebase;
            return null;
        }

        public static string Explain(Clearance result)
        {
            switch (result.Limit)
            {
                case AirspaceLimit.None: return null;
                case AirspaceLimit.Invalid: return Missing;
                case AirspaceLimit.Ceiling: return "too high for this room. Choose a lower height";
                case AirspaceLimit.Passage:
                    return result.Region == "Tavern stair" ? "too little clearance above the stairs. Land before climbing them"
                        : result.Region == "Chandelier" || result.Region == "Runner chandelier" ? "too high for the chandelier. Descend before crossing"
                        : result.Region == "Watchtower" ? "too high for the watchtower. Descend before crossing"
                        : "too high for the archway. Descend before crossing";
                default: return Unknown;
            }
        }

        // An unreviewed interior has a conservative three-metre band for
        // the entire body. Open-air travel still needs support and clearance.
        public static string Body(bool outdoor, float top, bool obstructed) =>
            obstructed ? Blocked : !outdoor && !(top <= 3f) ? Unknown : null;
    }
}
