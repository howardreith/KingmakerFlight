using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using KingmakerFlight.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        // Continuation 2 (Pro review R32/R50): every support check casts its contact ray from the same height over the floor
        // point, the minimum hover plus 2 m. The route sweep used to start it 2 m over the body or the previous station, so
        // above the minimum hover a surface between the two origins (a beam, a lintel's top) answered the sweep and not the caps,
        // and the two disagreed over the same point. The body's own clearance is the capsule sweep's (Obstructed).
        private static float ContactFrom(Vector3 floor) => floor.y + Main.Limits.Minimum + 2f;

        // The second freeze's review (Codex R2-F1): support sampling and placement prediction are two questions. ContactFrom
        // answers the first (the floor and its lift, from one origin for every check, R32). The second is where the game's own
        // movement will put the character: its placement ray starts 2 m above the raised body (FloorGuard leaves that
        // calculation native), so a surface above the swept capsule but below that origin, a thin beam or an upper floor's
        // edge, would become the character's new floor. d2633d7 moved every contact ray to the low origin and dropped that
        // prediction; it is restored here, before travel is accepted (Route) and before a shifted write (Shift). A refusal
        // reads as Rebase: the move would leave the floor it is over.
        private static string Placement(Vector3 floor, float origin)
        {
            if (!Physics.Raycast(new Vector3(floor.x, origin, floor.z), Vector3.down, out RaycastHit ray, 100f, Ground)) return FloorSafety.Missing;
            return FloorSafety.Support(floor.y, floor.y, ray.point.y, 0f);
        }

        // The highest altitude above the support at which the placement ray from 2 m over the body still meets this floor first
        // (the planner's share of the same prediction, so the caps and the sweep agree): the lowest placement-mask surface over
        // the point, less the 2 m origin.
        private static float PlacementCap(RaycastHit low, float lift, float limit)
        {
            float bottom = low.point.y + lift + 0.3f;
            if (!Physics.Raycast(new Vector3(low.point.x, bottom, low.point.z), Vector3.up, out RaycastHit above, limit + 2.5f, Ground))
                return float.PositiveInfinity;
            return bottom + above.distance - (low.point.y + lift) - 2f;
        }

        private static bool Obstacle(Collider c) => c != null && c.GetComponentInParent<UnitEntityView>() == null;

        /// <summary>
        /// The lab's side-by-side cost measurement only (Codex rounds 7 to 9, R2-F3): while set, the route sweep takes no fine
        /// station beside a step (the 0.2 m comb it took before R44), and the planner's caps are refined by the rule they had
        /// before R44 (any positive lift a step). Set and cleared inside FlightAim.LabRouteCost on the calling thread; never set
        /// otherwise.
        /// </summary>
        [ThreadStatic] internal static bool LabCombOnly;

        private static string Describe(Collider c) => c.name + " layer " + c.gameObject.layer + " bounds " + c.bounds.min.y.ToString("0.00")
            + ".." + c.bounds.max.y.ToString("0.00");

        // The collider the last refused capsule met (a diagnostic the route refusal carries, R2-F1 follow-up).
        private static string obstructedBy;

        private static bool Obstructed(Vector3 previous, Vector3 feet, float radius, float height)
        {
            Vector3 lo = Vector3.up * radius, hi = Vector3.up * (height - radius);
            Vector3 shift = feet - previous;
            obstructedBy = null;
            if (shift.sqrMagnitude > 0.000001f)
            {
                int n = Physics.CapsuleCastNonAlloc(previous + lo, previous + hi, radius, shift.normalized,
                    sweep, shift.magnitude, Solid, QueryTriggerInteraction.Ignore);
                if (n == sweep.Length) { obstructedBy = "too many colliders"; return true; }
                for (int i = 0; i < n; i++) if (Obstacle(sweep[i].collider)) { obstructedBy = Describe(sweep[i].collider); return true; }
            }

            int count = Physics.OverlapCapsuleNonAlloc(feet + lo, feet + hi, radius, overlaps, Solid, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) { obstructedBy = "too many colliders"; return true; }
            for (int i = 0; i < count; i++) if (Obstacle(overlaps[i])) { obstructedBy = Describe(overlaps[i]) + " (overlap)"; return true; }
            return false;
        }

        // Unity materializes names as strings. Keep only the last two
        // scene identities for this synchronous check. Never reuse a
        // contact, clearance or part selection between samples.
        private struct SceneNames
        {
            private Scene map, surface;
            private string mapName, surfaceName;

            public AirspaceKey Key(string area, string part, Scene currentMap, Scene currentSurface)
            {
                if (mapName == null || map != currentMap)
                {
                    map = currentMap;
                    mapName = map.name;
                }
                if (surfaceName == null || surface != currentSurface)
                {
                    surface = currentSurface;
                    surfaceName = surface.name;
                }
                return new AirspaceKey(area, part, mapName, surfaceName);
            }
        }

        // LocalMapArea resolves only X/Z. It identifies a part but cannot
        // identify the floor. Keep the live low ray, area variant, map and
        // support scenes together for every sample, including actual shifts.
        private static AirColumn Column(RaycastHit low, float top, float radius, ref SceneNames names)
        {
            Vector3 p = low.point;
            var area = Game.Instance?.CurrentlyLoadedArea;
            LocalMapArea map = LocalMapArea.GetClosest(p);
            var part = map?.AreaPart;
            if (area == null || part == null || low.collider == null)
                return new AirColumn(default(AirspaceKey), false, p.x, p.z, p.y, top);
            bool outside = !part.IsIndoor && Contains(map.Bounds, p, radius);
            if (outside)
            {
                // A mixed-map boundary touched by the body is not proof
                // of sky. Include half a sample on either side of a crossing.
                var maps = LocalMapArea.All;
                float pad = radius + FloorSafety.Step * 0.5f;
                for (int i = 0; i < maps.Count; i++)
                {
                    var m = maps[i];
                    if (m == null || m == map || m.AreaPart?.IsIndoor == false) continue;
                    Bounds box = m.Bounds;
                    if (p.x + pad >= box.min.x && p.x - pad <= box.max.x
                        && p.z + pad >= box.min.z && p.z - pad <= box.max.z) { outside = false; break; }
                }
            }

            var key = names.Key(area.AssetGuid, part.AssetGuid, map.gameObject.scene, low.collider.gameObject.scene);
            return new AirColumn(key, outside, p.x, p.z, p.y, top);
        }

        private static bool Contains(Bounds b, Vector3 p, float radius) =>
            p.x - radius >= b.min.x && p.x + radius <= b.max.x && p.z - radius >= b.min.z && p.z + radius <= b.max.z;

        // A read-only diagnostic used by the native survey. Same decision
        // source as a live route. Never caches permission or moves a unit.
        internal static Clearance InspectColumn(Vector3 floor, float top, float radius)
        {
            if (!Low(floor, floor.y, out RaycastHit low)) return new Clearance(AirspaceLimit.Invalid, null, float.NegativeInfinity);
            var names = new SceneNames();
            var col = Column(low, top, radius, ref names);
            return RoomBook.Reviewed.Check(col, col, radius);
        }

        /// <summary>
        /// Sprint 16 (owner item 10): the legal altitude range for this flyer over one support point. Pro review R6: the one
        /// decision the route samples use too (CapOver): the low ray, the sphere contact's lift, the body, the reviewed airspace
        /// and the first solid surface above the body (a beam, a chandelier, a lintel), so an endpoint is never offered at a
        /// height the sweep refuses. Unknown when the floor or the airspace cannot be read (the route sweep then decides, as
        /// before). Kept for a second per support point: previews ask for it on every refresh.
        /// </summary>
        internal static Headroom HeadroomAt(UnitEntityData unit, Vector3 ground)
        {
            try
            {
                if (unit?.View == null || !FloorGuard.Ready) return Headroom.Unknown;
                string key = unit.UniqueId + "|" + Mathf.RoundToInt(ground.x * 20f) + "|" + Mathf.RoundToInt(ground.y * 20f) + "|" + Mathf.RoundToInt(ground.z * 20f);
                if (headroomCache.TryGetValue(key, out KeyValuePair<float, Headroom> kept) && Time.realtimeSinceStartup - kept.Key < HeadroomCacheSeconds)
                    return kept.Value;
                Headroom room = ReadHeadroom(unit, ground);
                if (headroomCache.Count > 256) headroomCache.Clear();
                headroomCache[key] = new KeyValuePair<float, Headroom>(Time.realtimeSinceStartup, room);
                HeadroomReads++;
                return room;
            }
            catch (Exception) { return Headroom.Unknown; }
        }

        private const float HeadroomCacheSeconds = 1f;

        private static readonly Dictionary<string, KeyValuePair<float, Headroom>> headroomCache = new Dictionary<string, KeyValuePair<float, Headroom>>(StringComparer.Ordinal);

        /// <summary>Headroom probes actually made since load (cache misses), for the lab.</summary>
        internal static int HeadroomReads { get; private set; }

        internal static void ForgetHeadroom() => headroomCache.Clear();

        private static Headroom ReadHeadroom(UnitEntityData unit, Vector3 ground)
        {
            AltitudeLimits limits = Main.Limits;
            if (!Low(ground, ground.y, out RaycastHit low)) return Headroom.Unknown;
            float radius = unit.Corpulence;
            float body = Mathf.Max(2f * radius, 1.8f * unit.View.GetSizeScale());
            var names = new SceneNames();
            float cap = CapOver(low, radius, body, limits, ref names, out AirspaceLimit binding, out bool overhead, out string why, out float _);
            if (float.IsNegativeInfinity(cap) || binding == AirspaceLimit.Invalid) return Headroom.Unknown;
            if (binding == AirspaceLimit.None && !overhead) return Headroom.From(limits, float.PositiveInfinity, 0f, null);
            string reason = overhead ? "overhead" : binding == AirspaceLimit.Unverified ? "indoor limit" : binding == AirspaceLimit.Passage ? "low passage" : "room ceiling";
            // From() takes the room left above the band's top and applies the margin itself.
            return Headroom.From(limits, cap + Headroom.Margin - limits.Maximum, 0f, reason);
        }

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

        /// <summary>
        /// Sprint 16 (owner item 9): the highest legal altitude at each sample of a route, sampled as the route sweep samples it:
        /// the reviewed airspace with the support lift, and the first solid surface above the body (a lintel, a beam), less
        /// the headroom margin. A sample whose floor cannot be followed ends the list with an impossible cap.
        /// </summary>
        /// <summary>The last route's sampled headroom, one "along air physical lift x z" line per sample (diagnostics and the lab).</summary>
        internal static readonly List<string> LastCaps = new List<string>();

        /// <summary>Where the last refused route sweep refused: "reason @ along m, altitude m, x z" (diagnostics and the lab).</summary>
        internal static string LastRefusal { get; private set; }

        private static string By(string refusal) => refusal == FloorSafety.Blocked && obstructedBy != null ? ", by " + obstructedBy : "";

        /// <summary>How far along its route the last refused sweep refused (metres; 0 at the start).</summary>
        internal static float LastRefusalAlong { get; private set; }

        /// <summary>The last route sweep's stations, and how many of them were the extra ones beside a step (R44; the lab).</summary>
        internal static int LastSweepStations { get; private set; }

        internal static int LastSweepFine { get; private set; }

        internal static List<HeadroomSample> CapsAlong(UnitFlightBody body, List<Vector3> path)
        {
            var caps = new List<HeadroomSample>();
            LastCaps.Clear();
            try
            {
                UnitEntityData unit = body.Unit;
                if (unit?.View == null || !FloorGuard.Ready || path == null || path.Count < 2) return caps;
                AltitudeLimits limits = Main.Limits;
                Vector3 here = unit.View.transform.position;
                float floorY = body.Support ?? here.y;
                if (!Low(here, floorY, out RaycastHit start)) return caps;
                float radius = unit.Corpulence;
                float height = Mathf.Max(2f * radius, 1.8f * unit.View.GetSizeScale());
                var names = new SceneNames();
                float along = 0f;
                Vector3 last = start.point;
                floorY = start.point.y;
                // R32: the previous station's support (its point, lift and floor level) decides whether the caps between it and
                // the next need finer samples (HeadroomSampling: beside a step, every 2.5 cm).
                Vector3 previousPoint = start.point;
                float previousAlong = 0f, previousLift = 0f, previousFloor = floorY;
                foreach (Vector3 end in path)
                {
                    float distance = (end - last).To2D().magnitude;
                    int steps = Mathf.CeilToInt(distance / FloorSafety.Step);
                    for (int j = 1; j <= steps; j++)
                    {
                        float fraction = (float)j / steps;
                        Vector3 point = Vector3.Lerp(last, end, fraction);
                        float at = along + distance * fraction;
                        if (!Low(point, floorY, out RaycastHit low))
                        {
                            caps.Add(new HeadroomSample(at, float.NegativeInfinity));
                            LastCaps.Add(at.ToString("0.00") + " floor lost");
                            return caps;
                        }
                        float cap = CapAt(low, radius, height, limits, ref names, out string why, out float lift);
                        // Under the lab's comb (the before-R44 policy) the caps keep their refinement by the former lift rule.
                        int extra = LabCombOnly ? HeadroomSampling.BetweenBeforeR44(at - previousAlong, previousLift, lift, previousFloor, low.point.y)
                            : HeadroomSampling.Between(at - previousAlong, previousLift, lift, previousFloor, low.point.y);
                        for (int k = 1; k <= extra; k++)
                        {
                            float share = (float)k / (extra + 1);
                            float fine = previousAlong + (at - previousAlong) * share;
                            if (!Low(Vector3.Lerp(previousPoint, point, share), previousFloor, out RaycastHit under))
                            {
                                caps.Add(new HeadroomSample(fine, float.NegativeInfinity));
                                LastCaps.Add(fine.ToString("0.00") + " floor lost");
                                return caps;
                            }
                            float fineCap = CapAt(under, radius, height, limits, ref names, out string fineWhy, out float _);
                            caps.Add(new HeadroomSample(fine, fineCap));
                            if (LastCaps.Count < 240) LastCaps.Add(fine.ToString("0.00") + " " + fineCap.ToString("0.00") + " fine " + fineWhy);
                        }
                        floorY = low.point.y;
                        caps.Add(new HeadroomSample(at, cap));
                        if (LastCaps.Count < 240) LastCaps.Add(at.ToString("0.00") + " " + cap.ToString("0.00") + " " + why);
                        previousPoint = point;
                        previousAlong = at;
                        previousLift = lift;
                        previousFloor = low.point.y;
                    }
                    along += distance;
                    last = end;
                }
            }
            catch (Exception e) { Main.Log("Headroom sampling unavailable: " + e.Message); }
            return caps;
        }

        /// <summary>
        /// The highest altitude the reviewed airspace allows over one support point, and the limit that binds there. The check
        /// reports one limit at a time (a low roof before the unverified indoor band, say), so it is asked again at each
        /// lower height it names until none binds.
        /// </summary>
        private static float AirCap(RaycastHit low, float lift, float radius, float height, AltitudeLimits limits, ref SceneNames names, out AirspaceLimit binding)
        {
            float altitude = limits.Maximum;
            binding = AirspaceLimit.None;
            for (int i = 0; i < 6; i++)
            {
                AirColumn column = Column(low, low.point.y + lift + altitude + height, radius, ref names);
                Clearance clearance = RoomBook.Reviewed.Check(column, column, radius);
                if (clearance.Limit == AirspaceLimit.Invalid)
                {
                    binding = AirspaceLimit.Invalid;
                    return float.NegativeInfinity;
                }
                if (clearance.Limit == AirspaceLimit.None) return altitude;
                binding = clearance.Limit;
                // Remaining is negative: how far the body top at this altitude is above the binding limit.
                altitude += clearance.Remaining;
                if (altitude < 0f) return altitude;
            }
            return altitude;
        }

        private static float CapAt(RaycastHit low, float radius, float height, AltitudeLimits limits, ref SceneNames names, out string why, out float lift) =>
            CapOver(low, radius, height, limits, ref names, out AirspaceLimit _, out bool _, out why, out lift);

        // The one headroom decision over a support point (Pro review R6), for an endpoint and for every route sample: the
        // highest legal altitude, less the margin; the airspace limit that binds and whether a solid surface binds instead.
        private static float CapOver(RaycastHit low, float radius, float height, AltitudeLimits limits, ref SceneNames names,
            out AirspaceLimit binding, out bool overheadBinds, out string why, out float lift)
        {
            why = "contact";
            binding = AirspaceLimit.Invalid;
            overheadBinds = false;
            if (Contact(low.point, ContactFrom(low.point), out lift) != null) return float.NegativeInfinity;
            float air = AirCap(low, lift, radius, height, limits, ref names, out binding);
            // The first solid surface above the body: rays up from the centre and the body's edge (a lintel is often one
            // mesh with its wall, which a sphere starting against the jamb never reports).
            // (Started 0.3 m up so an edge ray on a slope does not begin inside the floor.)
            float bottom = low.point.y + lift + 0.3f;
            float overhead = float.PositiveInfinity;
            for (int k = 0; k < 5; k++)
            {
                Vector3 edge = k == 0 ? Vector3.zero : new Vector3(k == 1 ? radius : k == 2 ? -radius : 0f, 0f, k == 3 ? radius : k == 4 ? -radius : 0f);
                int n = Physics.RaycastNonAlloc(new Vector3(low.point.x, bottom, low.point.z) + edge, Vector3.up, sweep, limits.Maximum + height,
                    Solid, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < n; h++)
                    if (Obstacle(sweep[h].collider)) overhead = Mathf.Min(overhead, sweep[h].distance);
            }
            float physical = float.IsPositiveInfinity(overhead) ? limits.Maximum : bottom + overhead - (low.point.y + lift) - height;
            // R2-F1: the placement prediction binds like a solid surface (the character would be carried onto it).
            float placement = PlacementCap(low, lift, limits.Maximum);
            if (placement < physical) physical = placement;
            overheadBinds = physical < air && physical < limits.Maximum;
            why = "air " + air.ToString("0.00") + " " + binding + " physical " + physical.ToString("0.00") + " lift " + lift.ToString("0.00")
                + (float.IsPositiveInfinity(placement) ? "" : " placement " + placement.ToString("0.00"))
                + " at " + low.point.x.ToString("0.00") + " " + low.point.y.ToString("0.00") + " " + low.point.z.ToString("0.00");
            return Mathf.Min(air, physical) - Headroom.Margin;
        }

        // R44: a quote passes HeadroomSampling.QuoteStrictness (the body judged that much higher); a recheck of a running
        // order passes none. Both take the extra stations beside a step by the caps' rule, so a quote sees what a recheck sees.
        internal static string Route(UnitFlightBody body, float from, float target, List<Vector3> path = null, int first = 0,
            Trajectory travel = null, int piece = 0, bool held = false, Trajectory planned = null, Vector3? origin = null, float strictness = 0f,
            float trail = 0f, bool fine = true)
        {
            LastRefusalAlong = -1f;
            LastSweepStations = 0;
            LastSweepFine = 0;
            try
            {
                UnitEntityData unit = body.Unit;
                if (unit?.View == null || !FloorGuard.Ready) return FloorSafety.Missing;
                // A later part of a planned course is swept from its own start (a ground point on the route), not from the flyer.
                Vector3 here = origin ?? unit.View.transform.position;
                float floorY = origin?.y ?? body.Support ?? here.y;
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
                string unverified = null, unverifiedAt = null;
                var names = new SceneNames();
                AirColumn? prior = null;
                float inspectedAlong = 0f;
                // The support contact is taken once a station: a route station's decides its extra stations before it is
                // inspected itself.
                string Inspect(RaycastHit sample, float altitude, string contact, float lift)
                {
                    Vector3 floor = sample.point;
                    LastSweepStations++;
                    if (contact != null) return contact;
                    // R2-F1: the game's placement ray from 2 m over the body (as before d2633d7: the higher of the previous
                    // station and this body, plus 2 m) must meet this floor first.
                    string placed = Placement(floor, Mathf.Max(previous.y, floor.y + altitude + strictness) + 2f);
                    if (placed != null) return placed;
                    Vector3 feet = floor + Vector3.up * (altitude + lift + strictness);
                    if (Obstructed(previous, feet, radius, height)) return FloorSafety.Blocked;
                    AirColumn next = Column(sample, feet.y + height, radius, ref names);
                    var allowed = RoomBook.Reviewed.Check(prior ?? next, next, radius);
                    string refusal = FloorSafety.Explain(allowed);
                    previous = feet;
                    prior = next;
                    // Prefer a specific measured hazard further along the
                    // segment over the generic unverified-interior warning.
                    if (refusal == FloorSafety.Unknown)
                    {
                        // R44: the first place the band was met, with the height and the cap there (a refusal is rare; the cap is
                        // worked out only then).
                        if (unverified == null)
                        {
                            float cap = CapAt(sample, radius, height, Main.Limits, ref names, out string _, out float _);
                            unverifiedAt = inspectedAlong.ToString("0.00") + " m along, " + altitude.ToString("0.000") + " m (+" + strictness.ToString("0.000")
                                + "), lift " + lift.ToString("0.000") + ", cap " + cap.ToString("0.000") + ", at " + floor.x.ToString("0.00") + " "
                                + floor.y.ToString("0.000") + " " + floor.z.ToString("0.00");
                        }
                        unverified = refusal;
                        return null;
                    }
                    return refusal;
                }

                string ContactAt(RaycastHit sample, float altitude, out float lift) => Contact(sample.point, ContactFrom(sample.point), out lift);

                float startAltitude = total > 0.001f ? from : target;
                string startContact = ContactAt(start, startAltitude, out float startLift);
                string refusalAtStart = Inspect(start, startAltitude, startContact, startLift);
                if (refusalAtStart != null)
                {
                    LastRefusal = refusalAtStart + " @ start, " + from.ToString("0.00") + " m, at " + start.point.x.ToString("0.00") + " "
                        + start.point.y.ToString("0.00") + " " + start.point.z.ToString("0.00") + By(refusalAtStart);
                    LastRefusalAlong = 0f;
                }
                if (refusalAtStart != null || total <= 0.001f) return refusalAtStart ?? unverified;
                last = start.point;
                floorY = start.point.y;
                // A quote's trail (Codex round 5, R2-F3): each station judged at the higher of the plan there and the plan a
                // trail earlier, where the written height can still be on a descent. A recheck of a running leg has none.
                float Planned(float at) => planned != null ? planned.AltitudeAt(at) : Mathf.Lerp(from, target, at / total);
                float AltitudeAt(float at, Vector3 point) => travel != null ? travel.Forecast(piece, point.x, point.z, from, held)
                    : trail > 0f ? HeadroomSampling.QuotedHeight(Planned, at, trail) : Planned(at);
                string Refused(string refusal, float at, float altitude, RaycastHit low)
                {
                    LastRefusalAlong = at;
                    LastRefusal = refusal + " @ " + at.ToString("0.00") + " m along, " + altitude.ToString("0.00") + " m, at "
                        + low.point.x.ToString("0.00") + " " + low.point.y.ToString("0.00") + " " + low.point.z.ToString("0.00") + By(refusal);
                    return refusal;
                }
                // The previous station (R44): its point, how far along, its support lift and floor level decide the extra stations
                // before the next (HeadroomSampling, the caps' rule).
                Vector3 previousPoint = start.point;
                float previousAlong = 0f, previousLift = startLift, previousFloor = start.point.y;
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
                        float at = along + distance * fraction;
                        float altitude = AltitudeAt(at, point);
                        string contact = ContactAt(low, altitude, out float lift);
                        // `fine` false only for the lab's side-by-side cost measurement (the 0.2 m comb before R44).
                        int extra = fine && !LabCombOnly ? HeadroomSampling.Between(at - previousAlong, previousLift, lift, previousFloor, low.point.y) : 0;
                        for (int k = 1; k <= extra; k++)
                        {
                            float share = (float)k / (extra + 1);
                            Vector3 finePoint = Vector3.Lerp(previousPoint, point, share);
                            if (!Low(finePoint, previousFloor, out RaycastHit under)) return FloorSafety.Missing;
                            float fineAt = previousAlong + (at - previousAlong) * share;
                            float fineAltitude = AltitudeAt(fineAt, finePoint);
                            LastSweepFine++;
                            inspectedAlong = fineAt;
                            string fineRefusal = Inspect(under, fineAltitude, ContactAt(under, fineAltitude, out float fineLift), fineLift);
                            if (fineRefusal != null) return Refused(fineRefusal, fineAt, fineAltitude, under);
                        }
                        floorY = low.point.y;
                        inspectedAlong = at;
                        string refusal = Inspect(low, altitude, contact, lift);
                        if (refusal != null) return Refused(refusal, at, altitude, low);
                        previousPoint = point;
                        previousAlong = at;
                        previousLift = lift;
                        previousFloor = low.point.y;
                    }

                    along += distance;
                    last = end;
                }

                if (unverified != null) LastRefusal = unverified + " @ " + unverifiedAt + " (the unverified band, first met there, reported last)";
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
            string refusal = Contact(hit.point, ContactFrom(hit.point), out float lift) ?? Placement(hit.point, here.y + shift.y + 2f);
            if (refusal != null) return refusal;
            float radius = unit.Corpulence;
            float height = Mathf.Max(radius * 2f, 1.8f * unit.View.GetSizeScale());
            Vector3 feet = hit.point + Vector3.up * (unit.FlyHeight + lift);
            if (Obstructed(here, feet, radius, height)) return FloorSafety.Blocked;
            if (!Low(here, body.Support.Value, out RaycastHit start)) return FloorSafety.Missing;
            var names = new SceneNames();
            return FloorSafety.Explain(RoomBook.Reviewed.Check(
                Column(start, here.y + height, radius, ref names), Column(hit, feet.y + height, radius, ref names), radius));
        }
    }
}
