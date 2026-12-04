using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The pass/fail rules of the native checks, separated from game access so the offline tests can show each rule
    /// failing on a no-op, a refused transition or a missing measurement. Every rule requires its precondition to have
    /// been observed: a check never passes because something was not measured.
    /// </summary>
    internal static class ScenarioChecks
    {
        public const float HeightTolerance = 0.05f;
        public const float GroundTolerance = 0.1f;

        /// <summary>A transition to <paramref name="expected"/> was accepted and the unit was measured there.</summary>
        public static bool ReachedAltitude(string refusal, float? measuredAboveSurface, float expected) =>
            refusal == null && measuredAboveSurface.HasValue && Math.Abs(measuredAboveSurface.Value - expected) <= HeightTolerance;

        /// <summary>
        /// The unit was measured on its surface with an exactly empty carrier. The carrier reads back exactly what was
        /// written and the product treats any nonzero value as another writer's, so no tolerance applies to it; only the
        /// position keeps a geometric tolerance.
        /// </summary>
        public static bool Grounded(float? carrier, float? measuredAboveSurface) =>
            carrier.HasValue && carrier.Value == 0f && measuredAboveSurface.HasValue && Math.Abs(measuredAboveSurface.Value) <= GroundTolerance;

        /// <summary>
        /// A grounded move order: the unit moved, every sampled frame found the ground under it, at least
        /// <paramref name="minSamples"/> frames were sampled, it stayed on the surface, it stopped near the target and the
        /// carrier, sampled on every frame of the move, was exactly zero throughout (<paramref name="maxAbsCarrier"/> is the
        /// largest absolute carrier seen; NaN fails).
        /// </summary>
        public static bool GroundedMove(bool moved, bool stopped, int samples, int framesWithoutGround, float maxDistanceFromSurface, float travelled, float remaining, float maxAbsCarrier, int minSamples = 10) =>
            moved && stopped && samples >= minSamples && framesWithoutGround == 0 && maxDistanceFromSurface <= 0.15f && travelled > 1f && remaining < 0.6f && maxAbsCarrier == 0f;

        /// <summary>
        /// An idle hold: enough samples; the unit idle throughout; entity and view each stayed within 1 cm of where the hold
        /// began (in all three axes, so drift the two share is caught too); no entity/view split; height above the
        /// measured reference surface stayed at the altitude; carrier unchanged; still owned at that altitude.
        /// </summary>
        public static bool Hold(int samples, bool movedDuringHold, float maxEntityDisplacement, float maxViewDisplacement, float maxEntityViewDelta,
            float? minAboveSurface, float? maxAboveSurface, float maxCarrierError, float? ownedAltitude, float altitude, int minSamples = 30) =>
            samples >= minSamples && !movedDuringHold && maxEntityDisplacement < 0.01f && maxViewDisplacement < 0.01f && maxEntityViewDelta < 0.01f
            && minAboveSurface.HasValue && maxAboveSurface.HasValue && Math.Abs(minAboveSurface.Value - altitude) <= HeightTolerance && Math.Abs(maxAboveSurface.Value - altitude) <= HeightTolerance
            && maxCarrierError < 0.001f && ownedAltitude.HasValue && Math.Abs(ownedAltitude.Value - altitude) < 0.002f;

        /// <summary>Each sweep point was accepted and measured at its labelled altitude.</summary>
        public static bool SweepMeasured(IList<SweepPoint> points, IEnumerable<float> expectedAltitudes) =>
            points != null && points.Count > 0 && expectedAltitudes.All(a => points.Any(p => Math.Abs(p.Label - a) < 0.001f && ReachedAltitude(p.Refusal, p.MeasuredAboveSurface, a)));

        /// <summary>
        /// The native melee query changes with altitude: both directions answered at every point, they agree, the lowest
        /// point is in reach and the highest is not.
        /// </summary>
        public static bool ReachChangesWithAltitude(IList<SweepPoint> points) =>
            points != null && points.Count >= 2 && points.All(p => p.FlyerReaches.HasValue && p.ReferenceReaches.HasValue && p.FlyerReaches == p.ReferenceReaches)
            && points.First().FlyerReaches == true && points.Last().FlyerReaches == false;

        /// <summary>
        /// The product completed a restoring release of this unit because its area unloaded (the event ends with exactly
        /// "(AreaUnloading)": not a discard of a gone entity, not a pending or foreign outcome), after the reload began, and
        /// the reloaded unit is grounded and unowned.
        /// </summary>
        public static bool AreaUnloadReleased(IList<string> eventsSinceReload, string unitId, bool wasAirborne, float? reloadedCarrier, bool reloadedOwned) =>
            wasAirborne && eventsSinceReload != null && eventsSinceReload.Any(e => e.Contains("released " + unitId + " ") && e.EndsWith("(AreaUnloading)", StringComparison.Ordinal))
            && reloadedCarrier.HasValue && reloadedCarrier.Value == 0f && !reloadedOwned;

        /// <summary>
        /// A successful teardown: measured after cleanup, the carrier is exactly zero, the entity is on its surface, the view
        /// sits on the entity, and the product holds no record at all (pending releases included).
        /// </summary>
        public static bool TeardownSucceeded(float? carrier, float? entityAboveSurface, float? entityViewDelta, int? productRecords) =>
            carrier.HasValue && carrier.Value == 0f && entityAboveSurface.HasValue && Math.Abs(entityAboveSurface.Value) <= GroundTolerance
            && entityViewDelta.HasValue && entityViewDelta.Value < 0.01f && productRecords.HasValue && productRecords.Value == 0;

        /// <summary>
        /// The loader's registered unload callback, invoked while the unit was airborne, returned true (the product unloaded)
        /// and, measured afterwards, the unit is grounded and released exactly as a successful teardown requires (carrier
        /// exactly zero, entity on its surface, view on the entity, no product record) and the product no longer accepts flight.
        /// </summary>
        public static bool UnloadLanded(bool? callbackReturned, float? carrier, float? entityAboveSurface, float? entityViewDelta, int? productRecords, bool? productActive) =>
            callbackReturned == true && TeardownSucceeded(carrier, entityAboveSurface, entityViewDelta, productRecords) && productActive == false;

        /// <summary>
        /// Unity's company identity inside the process must be exactly the test company (it names the persistent-data and
        /// PlayerPrefs locations). Null when it matches, otherwise the reason (an unread identity fails too).
        /// </summary>
        public static string CompanyMismatch(string companyName, string testCompany) =>
            !string.IsNullOrEmpty(testCompany) && string.Equals(companyName, testCompany, StringComparison.Ordinal)
                ? null
                : "Unity company identity is not the test company: " + (companyName ?? "<null>") + " (expected " + testCompany + ")";

        /// <summary>Whether a file name is a manual save of the fixture tool (Manual_*FLIGHT_FIXTURE_DATA*.zks).</summary>
        public static bool IsFixtureManualSave(string path)
        {
            string name = Path.GetFileName(path ?? "");
            return name.StartsWith("Manual_", StringComparison.OrdinalIgnoreCase) && name.IndexOf("FLIGHT_FIXTURE_DATA", StringComparison.OrdinalIgnoreCase) >= 0
                && name.EndsWith(".zks", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The files present after that were not present before (full paths, case-insensitive), sorted.</summary>
        public static List<string> NewFiles(IEnumerable<string> before, IEnumerable<string> after)
        {
            var old = new HashSet<string>(before ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            return (after ?? Enumerable.Empty<string>()).Where(f => !old.Contains(f)).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// The fixture save is certified only when, after every attempt has completed, exactly one new save file exists in
        /// the run profile's save folder, it is a manual fixture save inside the run profile, and it is the file whose
        /// completed write was observed. Any additional new save (a second attempt that also wrote) fails.
        /// </summary>
        public static bool FixtureSaveCertified(IList<string> newSaveFiles, string observedPath, string runProfile) =>
            newSaveFiles != null && newSaveFiles.Count == 1 && observedPath != null && string.Equals(newSaveFiles[0], observedPath, StringComparison.OrdinalIgnoreCase)
            && IsFixtureManualSave(observedPath) && PathInside(observedPath, runProfile);

        /// <summary>
        /// The run profile must be exactly &lt;lab&gt;\runtime-profiles\&lt;runId&gt;, the lab being the one that holds the
        /// launched copy (&lt;lab&gt;\game-copy\&lt;copy&gt;\Kingmaker_Data is the game's data path). Null when it matches.
        /// </summary>
        public static string RunProfileMismatch(string root, string runId, string dataPath)
        {
            if (string.IsNullOrEmpty(runId) || runId.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || runId.Contains("..")) return "Invalid run id: " + runId;
            string data = Path.GetFullPath(dataPath).TrimEnd('\\', '/');
            string copy = Path.GetDirectoryName(data);
            string copies = copy == null ? null : Path.GetDirectoryName(copy);
            if (copies == null || !string.Equals(Path.GetFileName(copies), "game-copy", StringComparison.OrdinalIgnoreCase)) return "The running game is not a lab game copy: " + dataPath;
            string expected = Path.Combine(Path.Combine(Path.GetDirectoryName(copies), "runtime-profiles"), runId);
            string actual = Path.GetFullPath(root).TrimEnd('\\', '/');
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase) ? null : "Run profile " + root + " is not this lab's profile for run " + runId + " (" + expected + ")";
        }

        /// <summary>Whether a path is the root itself or below it, on a directory-separator boundary (never a name prefix).</summary>
        public static bool PathInside(string path, string root)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root)) return false;
            string p = Path.GetFullPath(path.Replace('/', '\\')).TrimEnd('\\') + "\\";
            string r = Path.GetFullPath(root.Replace('/', '\\')).TrimEnd('\\') + "\\";
            return p.StartsWith(r, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The actual in-process destinations against their expected roots: Unity's persistent-data path must be exactly the
        /// test company's profile (localLow\testCompany\product), its player log inside the run's evidence, and the game's
        /// saves and area cache inside the run profile. Null when all hold, otherwise the reason.
        /// </summary>
        public static string IsolationMismatch(string unityPersistent, string consoleLog, string localLow, string testCompany, string product,
            string evidenceDir, string runProfile, string savePath, string areaFolder)
        {
            string expectedUnity = Path.Combine(Path.Combine(localLow, testCompany), product);
            string unity = string.IsNullOrEmpty(unityPersistent) ? "" : Path.GetFullPath(unityPersistent.Replace('/', '\\')).TrimEnd('\\');
            if (!string.Equals(unity, Path.GetFullPath(expectedUnity).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return "Unity persistent data is not the test profile: " + unityPersistent + " (expected " + expectedUnity + ")";
            if (!PathInside(consoleLog, evidenceDir)) return "Unity's player log is not inside the run evidence: " + consoleLog;
            if (!PathInside(savePath, runProfile)) return "Saves are not inside the run profile: " + savePath;
            if (!PathInside(areaFolder, runProfile)) return "The area cache is not inside the run profile: " + areaFolder;
            return null;
        }

        /// <summary>
        /// Whether the carrier still holds exactly the harness's own temporary write, so the harness may undo it. Any other
        /// value, however close, belongs to another writer and is left alone.
        /// </summary>
        public static bool HarnessCarrierIsOurs(float? harnessWrite, float? currentCarrier) =>
            harnessWrite.HasValue && currentCarrier.HasValue && currentCarrier.Value == harnessWrite.Value;

        /// <summary>
        /// The deadline proof: when the host's deadline stopped the run the product still held the participant (an active
        /// release was needed), and the teardown that followed released it to the ground.
        /// </summary>
        public static bool DeadlineReleased(int? recordsAtExpiry, float? carrierAtExpiry, bool teardownGrounded) =>
            recordsAtExpiry.HasValue && recordsAtExpiry.Value > 0 && carrierAtExpiry.HasValue && carrierAtExpiry.Value > 0f && teardownGrounded;

        internal sealed class SweepPoint
        {
            public float Label;
            public string Refusal;
            public float? MeasuredAboveSurface;
            public bool? FlyerReaches;
            public bool? ReferenceReaches;
        }
    }

    /// <summary>
    /// A game state the harness may change (pause, the product's loader activation). Only a change the harness initiated
    /// is ever undone, back to the value it observed immediately before its first change, and only while the state
    /// still holds the value the harness set: an external change, or a later one by someone else, survives teardown.
    /// </summary>
    internal sealed class HarnessChange<T>
    {
        public bool Initiated { get; private set; }
        public T Before { get; private set; }
        public T Set { get; private set; }

        /// <summary>Records a change the harness is about to make (the first one keeps its observed starting value).</summary>
        public void Record(T before, T set)
        {
            if (!Initiated)
            {
                Initiated = true;
                Before = before;
            }

            Set = set;
        }

        /// <summary>The harness itself put the state back: nothing is left to undo.</summary>
        public void Settled() => Initiated = false;

        /// <summary>Whether teardown must restore <see cref="Before"/>: the harness changed it and it still holds that change.</summary>
        public bool ShouldUndo(T current) => Initiated && System.Collections.Generic.EqualityComparer<T>.Default.Equals(current, Set);
    }
}
