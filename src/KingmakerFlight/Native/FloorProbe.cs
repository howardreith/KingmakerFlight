using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    // All heights here are measured from a low, continuous surface. A high
    // ray, even one agreeing with the navmesh, cannot establish that surface.
    internal static class FloorProbe
    {
        internal const int Ground = 2097409;
        // Exclude water / camera helpers, units, selection, the doll room,
        // ability & order volumes, cloth and helper layers. The game's
        // endpoint marker (16) itself covers a legal low destination.
        private const int Solid = ~((1 << 4) | (1 << 9) | (1 << 10) | (1 << 15)
            | (1 << 16) | (1 << 17) | (1 << 18) | (1 << 22));
        private static readonly Collider[] overlaps = new Collider[32];
        private static readonly RaycastHit[] sweep = new RaycastHit[32];

        internal static bool Low(Vector3 p, float previous, out RaycastHit hit)
        {
            p.y = previous + 0.55f;
            return Physics.Raycast(p, Vector3.down, out hit, 1.1f, Ground)
                && Mathf.Abs(hit.point.y - previous) <= FloorSafety.Rise;
        }

        // Keep a separate sphere contact. The game can lift a few cm
        // above the central ray while it traverses uneven ground.
        private static string Contact(Vector3 floor, float high, out float lift)
        {
            lift = 0f;
            Vector3 origin = new Vector3(floor.x, high, floor.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ray, 100f, Ground)
                || !Physics.SphereCast(ray.point + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim, 100f, Ground))
                return FloorSafety.Missing;
            lift = Mathf.Max(0f, 0.25f - rim.distance);
            return FloorSafety.Support(floor.y, floor.y, ray.point.y, lift);
        }

        private static bool Obstacle(Collider c) => c != null && c.GetComponentInParent<UnitEntityView>() == null;

        private static bool Obstructed(Vector3 previous, Vector3 feet, float radius, float height)
        {
            Vector3 lo = Vector3.up * radius, hi = Vector3.up * (height - radius);
            Vector3 shift = feet - previous;
            if (shift.sqrMagnitude > 0.000001f)
            {
                int n = Physics.CapsuleCastNonAlloc(previous + lo, previous + hi, radius, shift.normalized,
                    sweep, shift.magnitude, Solid, QueryTriggerInteraction.Ignore);
                if (n == sweep.Length) return true;
                for (int i = 0; i < n; i++) if (Obstacle(sweep[i].collider)) return true;
            }

            int count = Physics.OverlapCapsuleNonAlloc(feet + lo, feet + hi, radius, overlaps, Solid, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return true;
            for (int i = 0; i < count; i++) if (Obstacle(overlaps[i])) return true;
            return false;
        }

        private static bool Outdoor(Vector3 floor) =>
            LocalMapArea.GetClosest(floor)?.AreaPart?.IsIndoor == false;

        // Standing placement starts at the verified low ray. It never uses
        // the high movement cast. Only the swept descent to this support
        // matters, not permission for the height the flyer is leaving.
        internal static string Landing(UnitFlightBody body)
        {
            try
            {
                var unit = body.Unit;
                float? support = body.Support;
                if (!FloorGuard.Ready || !body.CanPlace || !support.HasValue) return FloorSafety.Missing;
                Vector3 feet = unit.View.transform.position;
                if (!Low(feet, support.Value, out RaycastHit low)) return FloorSafety.Missing;
                float radius = unit.Corpulence;
                float height = Mathf.Max(2f * radius, 1.8f * unit.View.GetSizeScale());
                // A capsule centred directly on the low ray can strike the
                // walkable rim on uneven ground. Limit bottom contact to the
                // game's own footprint allowance. A separate higher collider
                // in the column must still stop the full descending capsule.
                float offset = radius + 0.3f;
                if (!Physics.SphereCast(low.point + Vector3.up * offset, radius, Vector3.down,
                    out RaycastHit rim, offset + 0.2f, Ground, QueryTriggerInteraction.Ignore))
                    return FloorSafety.Missing;
                float lift = Mathf.Max(0f, offset - rim.distance - radius);
                if (lift > 0.25f || rim.normal.y < 0.6f) return FloorSafety.Blocked;
                Vector3 end = low.point + Vector3.up * (lift + 0.01f);
                return Obstructed(feet, end, radius, height) ? FloorSafety.Blocked : null;
            }
            catch (Exception) { return FloorSafety.Missing; }
        }

        internal static string Route(UnitFlightBody body, float from, float target, List<Vector3> path = null, int first = 0,
            Trajectory travel = null, int piece = 0, bool held = false)
        {
            try
            {
                UnitEntityData unit = body.Unit;
                if (unit?.View == null || !FloorGuard.Ready) return FloorSafety.Missing;
                Vector3 here = unit.View.transform.position;
                float floorY = body.Support ?? here.y;
                if (!Low(here, floorY, out RaycastHit start)) return FloorSafety.Missing;
                float radius = unit.Corpulence;
                float height = Mathf.Max(2f * radius, 1.8f * unit.View.GetSizeScale());
                float total = 0f;
                int count = path?.Count ?? 0;
                Vector3 last = here;
                for (int i = first; i < count; i++)
                {
                    total += (path[i] - last).To2D().magnitude;
                    last = path[i];
                }

                float along = 0f;
                Vector3 previous = start.point + Vector3.up * Mathf.Max(0.5f, from);
                // Include both ends of a vertical sweep, even on a takeoff.
                string unverified = null;
                string Inspect(Vector3 floor, float altitude)
                {
                    float high = Mathf.Max(previous.y, floor.y + altitude) + 2f;
                    string reason = Contact(floor, high, out float lift);
                    if (reason != null) return reason;
                    Vector3 feet = floor + Vector3.up * (altitude + lift);
                    string refusal = FloorSafety.Body(Outdoor(floor), altitude + lift + height,
                        Obstructed(previous, feet, radius, height));
                    previous = feet;
                    // Prefer a specific measured hazard further along the
                    // segment over the generic unverified-interior warning.
                    if (refusal == FloorSafety.Unknown) { unverified = refusal; return null; }
                    return refusal;
                }

                string refusalAtStart = Inspect(start.point, total > 0.001f ? from : target);
                if (refusalAtStart != null || total <= 0.001f) return refusalAtStart ?? unverified;
                last = start.point;
                floorY = start.point.y;
                for (int i = first; i < count; i++)
                {
                    Vector3 end = path[i];
                    float distance = (end - last).To2D().magnitude;
                    int steps = Mathf.CeilToInt(distance / FloorSafety.Step);
                    for (int j = 1; j <= steps; j++)
                    {
                        float fraction = (float)j / steps;
                        Vector3 point = Vector3.Lerp(last, end, fraction);
                        if (!Low(point, floorY, out RaycastHit low)) return FloorSafety.Missing;
                        floorY = low.point.y;
                        float altitude = travel == null ? Mathf.Lerp(from, target, (along + distance * fraction) / total)
                            : travel.Forecast(piece, point.x, point.z, from, held);
                        string refusal = Inspect(low.point, altitude);
                        if (refusal != null) return refusal;
                    }

                    along += distance;
                    last = end;
                }

                return unverified;
            }
            catch (Exception e)
            {
                Main.Log("Floor check unavailable: " + e.Message);
                return FloorSafety.Missing;
            }
        }

        // The actual native shift can differ from the route (steering,
        // avoidance or a final combat snap). Inspect it before any write.
        internal static string Shift(UnitFlightBody body, Vector3 shift)
        {
            UnitEntityData unit = body.Unit;
            Vector3 here = unit.View.transform.position;
            if (!body.Support.HasValue || !Low(here + shift, body.Support.Value, out RaycastHit hit)) return FloorSafety.Missing;
            string refusal = Contact(hit.point, here.y + shift.y + 2f, out float lift);
            if (refusal != null) return refusal;
            float radius = unit.Corpulence;
            float height = Mathf.Max(radius * 2f, 1.8f * unit.View.GetSizeScale());
            Vector3 feet = hit.point + Vector3.up * (unit.FlyHeight + lift);
            return FloorSafety.Body(Outdoor(hit.point), height + unit.FlyHeight + lift,
                Obstructed(here, feet, radius, height));
        }
    }
}
