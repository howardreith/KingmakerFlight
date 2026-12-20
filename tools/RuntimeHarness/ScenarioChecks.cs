using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The pass/fail rules of the native checks, separated from game access so the offline tests can show each rule
    /// failing on a no-op, a refused transition or a missing measurement. Every rule requires its precondition to have
    /// been observed: a check never passes because something was not measured.
    /// </summary>
    internal static class ScenarioChecks
    {
        internal static bool PriceReady(bool flyerTurn, bool acting, bool moving, float budget) =>
            flyerTurn && acting && !moving && Math.Abs(budget - 12f) < .002f;

        internal static bool StandardRetained(bool hasAction, bool abilityAvailable, float cooldown, string prediction) =>
            hasAction && abilityAvailable && cooldown == 0f &&
            (prediction == "Available" || prediction == "WillBeUsed" || prediction == "WillBeLost");

        // Install the undo before the game can raise an event or throw. A
        // counted condition can be shared. We own only our single increment.
        // There is deliberately no write to panic, commands, buffs or pause.
        internal static bool AcquireCondition(bool present, bool immune, Func<bool> sameState,
            Func<bool> stillPresent, Action add, Action remove, Action<Action> register)
        {
            if (present || immune) return false;
            bool released = false;
            register(() =>
            {
                if (released) return;
                if (sameState() && stillPresent()) remove();
                released = true;
            });
            add();
            return true;
        }

        // The diagnostic snapshot is optional for release. Always read the
        // authoritative owner separately. The landing API itself refuses
        // foreign carriers if that second read is unavailable.
        internal static void ReleaseMember(bool installed, Action diagnostic, Func<float?> readOwned,
            Action guardedLand, Action checkForeign, Action<string, Action> attempt)
        {
            attempt("read", diagnostic);
            bool known = false;
            float? owned = null;
            if (installed) attempt("ownedRead", () => { owned = readOwned(); known = true; });
            if (installed && (!known || owned.HasValue)) attempt("release", guardedLand);
            else attempt("foreignCheck", checkForeign);
        }

        internal static bool SupportedMember(float? above, float? viewAbove) =>
            above.HasValue && Math.Abs(above.Value) <= HeightTolerance &&
            viewAbove.HasValue && Math.Abs(viewAbove.Value) <= HeightTolerance;

        // A late clean endpoint cannot erase an airborne error. The near
        // test uses the measured triangle in the same way as Crossing.
        internal static bool ColdPassage(int samples, int nearLight, float peak, float corrected,
            float maxOffset, bool continuous) =>
            continuous && samples >= 5 && nearLight > 0 && peak >= 0 && peak <= HeightTolerance &&
            corrected >= 0 && corrected <= HeightTolerance && maxOffset >= 0 && maxOffset <= .5f;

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
        /// A native move order while airborne: the unit moved and stopped near its target; at least
        /// <paramref name="minSamples"/> frames were sampled with the ground found under every one; the entity stayed at
        /// the flight altitude above the sampled surface throughout (within 0.15 m, the same tolerance as a grounded move);
        /// the carrier never changed and the product owned the unit at that altitude on every sampled frame.
        /// </summary>
        public static bool AirborneMove(bool moved, bool stopped, int samples, int framesWithoutGround, float maxDeviationFromAltitude, float travelled, float remaining,
            float maxCarrierError, bool ownedThroughout, int minSamples = 10) =>
            moved && stopped && samples >= minSamples && framesWithoutGround == 0 && maxDeviationFromAltitude <= 0.15f && travelled > 1f && remaining < 0.6f
            && maxCarrierError <= 0.002f && ownedThroughout;

        /// <summary>
        /// An idle hold: enough samples; the unit idle throughout; entity and view each stayed within 1 cm of where the hold
        /// began (in all three axes, so drift the two share is caught too); no entity/view split; height above the
        /// measured reference surface stayed at the altitude; carrier unchanged; still owned at that altitude; and the writer
        /// trace of the hold stage shows no position writer at all for the unit (an idle hold has nothing to place).
        /// </summary>
        public static bool Hold(int samples, bool movedDuringHold, float maxEntityDisplacement, float maxViewDisplacement, float maxEntityViewDelta,
            float? minAboveSurface, float? maxAboveSurface, float maxCarrierError, float? ownedAltitude, float altitude, IDictionary<string, int> holdWriters, int minSamples = 30) =>
            samples >= minSamples && !movedDuringHold && maxEntityDisplacement < 0.01f && maxViewDisplacement < 0.01f && maxEntityViewDelta < 0.01f
            && minAboveSurface.HasValue && maxAboveSurface.HasValue && Math.Abs(minAboveSurface.Value - altitude) <= HeightTolerance && Math.Abs(maxAboveSurface.Value - altitude) <= HeightTolerance
            && maxCarrierError < 0.001f && ownedAltitude.HasValue && Math.Abs(ownedAltitude.Value - altitude) < 0.002f && NoWriters(holdWriters);

        /// <summary>The writer-trace entry of the product's own placement (UnitFlightBody.Place calling the engine).</summary>
        public const string ProductPlacement = "ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place";

        /// <summary>How many calls the trace attributed to <paramref name="writer"/> in one stage (a stage never traced is 0).</summary>
        public static int WriterCount(IDictionary<string, int> writers, string writer) =>
            writers != null && writers.TryGetValue(writer, out int count) ? count : 0;

        /// <summary>No position writer of any kind was traced for the unit in the stage (the trace records only calls).</summary>
        public static bool NoWriters(IDictionary<string, int> writers) => writers == null || writers.Values.All(c => c <= 0);

        /// <summary>
        /// The sweep stage's writer trace: every traced call is the product's own placement, and there is at least one per
        /// accepted altitude change; any other writer (an engine placement, a movement write, another mod) fails.
        /// </summary>
        public static bool SweepWritersOnlyProduct(IDictionary<string, int> sweepWriters, int acceptedChanges) =>
            acceptedChanges > 0 && sweepWriters != null && sweepWriters.All(w => w.Value <= 0 || w.Key == ProductPlacement)
            && WriterCount(sweepWriters, ProductPlacement) >= acceptedChanges;

        /// <summary>
        /// Same-value handoff: the unit was airborne and owned by the product; a supported native writer was acting on it
        /// throughout the observation; afterwards the product holds no record, the carrier still holds exactly the value
        /// the product had written (nothing restored it), and the stage's trace shows no product placement.
        /// </summary>
        public static bool HandoffYielded(bool airborneBefore, int ownedBefore, bool nativeWriterActive, int? ownedAfter, bool ownedAltitudeAfter,
            float? carrierAfter, float handoffValue, IDictionary<string, int> handoffWriters) =>
            airborneBefore && ownedBefore == 1 && nativeWriterActive && ownedAfter == 0 && !ownedAltitudeAfter
            && carrierAfter.HasValue && carrierAfter.Value == handoffValue && WriterCount(handoffWriters, ProductPlacement) == 0;

        /// <summary>
        /// The harness's own cleanup of its temporary carrier value: it yielded (wrote nothing) while the native writer was
        /// active, leaving the carrier exactly as it was, and once the writer was gone it undid exactly its own value
        /// (carrier 0, entity on its surface).
        /// </summary>
        public static bool HarnessCleanupYielded(bool restoredWhileWriterActive, float? carrierWhileWriterActive, float heldValue, bool restoredAfterWriterGone,
            float? carrierAfter, float? entityAboveSurfaceAfter) =>
            !restoredWhileWriterActive && carrierWhileWriterActive.HasValue && carrierWhileWriterActive.Value == heldValue
            && restoredAfterWriterGone && Grounded(carrierAfter, entityAboveSurfaceAfter);

        /// <summary>
        /// A foreign assignment while the product owns the unit (R3-F3): the product owned the unit at the requested
        /// altitude with no native-writer marker present; a distinct writer assigned a value (exactly the requested
        /// altitude, a copy-back of the carrier's own bits, or the product's marked bits) and the carrier read back exactly
        /// that value; the product's setter hook observed at least one foreign write; the product relinquished ownership
        /// before the landing request, the landing request returned false (nothing to restore), the carrier still holds
        /// exactly the foreign bits, nothing is owned, and the trace shows no product placement from the assignment on.
        /// </summary>
        public static bool SameValueHandoffYielded(int ownedBefore, bool markerAbsentThroughout, float foreignValue, float? assignedReadBack, int foreignWritesObserved,
            int? ownedAfterAssignment, bool? landReturned, float? carrierFinal, int? ownedFinal, int productPlacementsAfterAssignment) =>
            ownedBefore == 1 && markerAbsentThroughout && assignedReadBack.HasValue && FloatBits(assignedReadBack.Value) == FloatBits(foreignValue)
            && foreignWritesObserved >= 1 && ownedAfterAssignment == 0 && landReturned == false && carrierFinal.HasValue
            && FloatBits(carrierFinal.Value) == FloatBits(foreignValue) && ownedFinal == 0 && productPlacementsAfterAssignment == 0;

        /// <summary>
        /// The carrier value the product writes for a requested altitude: that altitude with the lowest bit of its IEEE-754
        /// pattern flipped, the ownership marker (docs/NATIVE-CONTRACT.md). Derived here independently of the product, so
        /// an admission guard built on it refuses (rather than follows) any change to the product's marker.
        /// </summary>
        public static float ProductMarkedCarrier(float requested) =>
            BitConverter.ToSingle(BitConverter.GetBytes(FloatBits(requested) ^ 1), 0);

        /// <summary>The exact IEEE-754 bit pattern of a value.</summary>
        public static int FloatBits(float value) => BitConverter.ToInt32(BitConverter.GetBytes(value), 0);

        /// <summary>A value's bit pattern as hexadecimal, for evidence.</summary>
        public static string BitsHex(float value) => "0x" + FloatBits(value).ToString("X8");

        /// <summary>
        /// The admission guard a handoff stage applies immediately before it claims or changes anything: the product owns
        /// the participant at exactly the requested altitude, the live carrier holds exactly the product's marked bits for
        /// that altitude (a plain or nearby value is another writer's, however close), no supported native writer is
        /// active and no pit part is present. Null admits; otherwise the reason for refusing, and the stage must then
        /// leave the carrier, any part and the placement untouched.
        /// </summary>
        public static string HandoffAdmissionRefusal(float requested, float? ownedAltitude, float? carrier, bool nativeWriterActive, bool pitPartPresent)
        {
            if (!ownedAltitude.HasValue) return "not owned by the product";
            if (FloatBits(ownedAltitude.Value) != FloatBits(requested))
                return "owned at " + BitsHex(ownedAltitude.Value) + ", not the requested " + BitsHex(requested);
            if (!carrier.HasValue) return "carrier unreadable";
            float expected = ProductMarkedCarrier(requested);
            if (FloatBits(carrier.Value) != FloatBits(expected))
                return "carrier " + BitsHex(carrier.Value) + " is not the product's marked " + BitsHex(expected) + " (another writer's value)";
            if (nativeWriterActive) return "a supported native writer is already active";
            if (pitPartPresent) return "a pit part is already present";
            return null;
        }

        /// <summary>
        /// The admission guard for taking over the carrier during the Fly spell's descent (Codex R2-F1 of stage C), applied
        /// in the same frame as the write: a live descent, the game running (a paused descent does not advance), no carrier
        /// write the harness already holds, and the handoff guard at the descent's own current altitude (owned by the product,
        /// the live carrier exactly its marked bits for that altitude, no native writer, no pit part). Null admits;
        /// otherwise the reason, and nothing is written.
        /// </summary>
        public static string DescentInterruptionRefusal(bool descending, float? ownedAltitude, float? carrier, bool nativeWriterActive, bool pitPartPresent, bool paused, bool harnessWriteHeld)
        {
            if (!descending) return "no live descent";
            if (paused) return "the game is paused (the descent does not advance)";
            if (harnessWriteHeld) return "the harness already holds a carrier write";
            if (!ownedAltitude.HasValue) return "not owned by the product";
            return HandoffAdmissionRefusal(ownedAltitude.Value, ownedAltitude, carrier, nativeWriterActive, pitPartPresent);
        }

        /// <summary>
        /// The ordinary-landing control for the same-value handoff: with no foreign write the landing request completed,
        /// the carrier is exactly zero and the entity on its surface, nothing is owned, and the product placed the unit.
        /// </summary>
        public static bool OrdinaryLandingControl(bool? landReturned, float? carrier, float? entityAboveSurface, int? ownedFinal, int productPlacements) =>
            landReturned == true && Grounded(carrier, entityAboveSurface) && ownedFinal == 0 && productPlacements >= 1;

        /// <summary>A refused, pending unload: the product is inactive and its host still runs (a release is still to finish).</summary>
        public const string UnloadPending = "refused-pending: inactive with the host still running";

        /// <summary>A completed shutdown: the product is inactive and its host stopped.</summary>
        public const string UnloadShutDown = "shut-down: inactive with the host stopped";

        /// <summary>The callback had no effect: the product is still active.</summary>
        public const string UnloadNoEffect = "no-effect: still active";

        /// <summary>What an unconfirmed unload callback left, from the product's measured activation and host state.</summary>
        public static string UnloadAttemptState(bool productActive, bool hostRunning) =>
            productActive ? UnloadNoEffect : hostRunning ? UnloadPending : UnloadShutDown;

        /// <summary>
        /// Teardown's settlement of a refused, pending unload: the pending release finished (no record left) before the
        /// second callback, the callback returned true, and the product ended inactive with its host stopped. Returns the
        /// problem, or null when settled.
        /// </summary>
        public static string SettledUnloadProblem(int recordsBeforeSecondCallback, bool secondCallbackReturned, bool productActive, bool hostRunning)
        {
            if (recordsBeforeSecondCallback != 0) return "the pending release had not finished before the unload was settled (" + recordsBeforeSecondCallback + " record(s))";
            if (!secondCallbackReturned) return "the second unload callback refused";
            if (productActive || hostRunning) return "after the unload the product is active=" + productActive + ", host running=" + hostRunning + " (expected inactive with the host stopped)";
            return null;
        }

        /// <summary>
        /// The first call of the loader's unload callback, made while a release could not complete: it returned false, a
        /// release is pending and its record kept, the product no longer accepts flight, and its per-frame host still runs.
        /// </summary>
        public static bool UnloadRefusedWhilePending(bool? callbackReturned, int? pendingReleases, int? productRecords, bool? productActive, bool? hostRunning) =>
            callbackReturned == false && pendingReleases >= 1 && productRecords >= 1 && productActive == false && hostRunning == true;

        /// <summary>
        /// After a refused unload: the product's own host finished the pending release (a refusal was observed first, the
        /// host placed the unit at least once with nothing else calling the product and the product reported this unit's
        /// completed release for the unload), the unit measured grounded and released exactly as a teardown requires, and
        /// a second call of the callback returned true, left the product inert and stopped its host.
        /// </summary>
        public static bool PendingUnloadCompleted(bool refusalObserved, int hostPlacements, bool releaseEventSeen, float? carrier, float? entityAboveSurface,
            float? entityViewDelta, int? productRecords, bool? secondCallbackReturned, bool? productActive, bool? hostRunningAfter) =>
            refusalObserved && hostPlacements >= 1 && releaseEventSeen
            && UnloadLanded(secondCallbackReturned, carrier, entityAboveSurface, entityViewDelta, productRecords, productActive) && hostRunningAfter == false;

        /// <summary>
        /// After a successful unload the product's carrier hook is confirmed absent (its lifecycle reports the removal
        /// confirmed, not merely attempted) and new flight is unavailable.
        /// </summary>
        public static bool HookRemovedAfterUnload(bool? hookReady, string hookStatus) =>
            hookReady == false && hookStatus != null && hookStatus.StartsWith("removed (", StringComparison.Ordinal) && hookStatus.Contains("confirmed absent");

        /// <summary>
        /// A nested copy-back before the store of the product's own write (a climb or a landing): the harness's callback,
        /// running inside the product's setter call ahead of its store, fired exactly once and wrote back exactly the
        /// marked bits it read; the product's own store was withheld once; the final carrier holds exactly those foreign
        /// bits; the product reported no success, placed nothing, owns nothing; and after a later landing request, tick
        /// and frames the carrier still holds the foreign bits with no product placement.
        /// </summary>
        public static bool NestedBeforeStoreKept(int fired, string copiedBits, string foreignBits, string carrierAfterBits, bool reportedSuccess,
            int withheld, int ownedAfter, bool laterLandReturned, string carrierLaterBits, int placements) =>
            fired == 1 && copiedBits == foreignBits && carrierAfterBits == foreignBits && !reportedSuccess && withheld == 1 && ownedAfter == 0
            && !laterLandReturned && carrierLaterBits == foreignBits && placements == 0;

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

        /// <summary>The entries every complete game save holds; header.json names the save.</summary>
        public static readonly string[] FixtureArchiveEntries = { "header.json", "player.json", "party.json" };

        public const string FixtureSaveName = "FLIGHT_FIXTURE_DATA";

        /// <summary>
        /// Affirmative completion of the fixture save: the bytes are a complete zip archive (end-of-central-directory record,
        /// a central directory inside the file, unique entry names), it holds header.json, player.json and party.json, each
        /// of those entries is complete (its data inside the archive, inflating to its recorded size with its recorded
        /// CRC-32) and header.json parses (<paramref name="readHeaderName"/>) to exactly the fixture's save name. Null when
        /// all hold, otherwise the reason. Stable file size is not completion; this is.
        /// </summary>
        public static string FixtureArchiveProblem(byte[] zip, Func<string, string> readHeaderName) =>
            ArchiveProblem(zip, readHeaderName, FixtureSaveName);

        public static string TrialArchiveProblem(byte[] zip, Func<string, string> readHeaderName, string expected) =>
            ArchiveProblem(zip, readHeaderName, expected);

        public static Dictionary<string, byte[]> ReadTrial(byte[] zip)
        {
            var entries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            string issue = ArchiveProblem(zip, x => "trial", "trial", entries);
            if (issue != null) throw new InvalidDataException(issue);
            return entries;
        }

        public static bool CountedOnce(Dictionary<string, byte[]> before, Dictionary<string, byte[]> after)
        {
            if (before.Count != after.Count || !before.ContainsKey("header.json")) return false;
            foreach (var pair in before)
            {
                if (!after.TryGetValue(pair.Key, out var current)) return false;
                var expected = pair.Value;
                if (pair.Key == "header.json")
                {
                    string json = Encoding.UTF8.GetString(expected);
                    const string key = "\"LoadedTimes\":";
                    int i = json.IndexOf(key, StringComparison.Ordinal);
                    if (i < 0 || i != json.LastIndexOf(key, StringComparison.Ordinal)) return false;
                    i += key.Length;
                    int end = i;
                    while (end < json.Length && json[end] >= '0' && json[end] <= '9') end++;
                    if (!int.TryParse(json.Substring(i, end - i), out int count) || count == int.MaxValue) return false;
                    expected = Encoding.UTF8.GetBytes(json.Remove(i, end - i).Insert(i, (count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)));
                }
                if (!System.Linq.Enumerable.SequenceEqual(expected, current)) return false;
            }
            return true;
        }

        private static string ArchiveProblem(byte[] zip, Func<string, string> readHeaderName, string expected, Dictionary<string, byte[]> copy = null)
        {
            if (zip == null || zip.Length < 22) return "not a zip archive: shorter than an end-of-central-directory record";
            int eocd = -1;
            for (int i = zip.Length - 22; i >= Math.Max(0, zip.Length - 22 - 0xFFFF); i--)
            {
                if (U32(zip, i) == 0x06054b50u && i + 22 + U16(zip, i + 20) == zip.Length)
                {
                    eocd = i;
                    break;
                }
            }

            if (eocd < 0) return "no end-of-central-directory record at the end of the file (truncated or not a zip)";
            int count = U16(zip, eocd + 10);
            long size = U32(zip, eocd + 12), offset = U32(zip, eocd + 16);
            if (count == 0xFFFF || offset == 0xFFFFFFFFu) return "zip64 archives are not supported";
            if (offset + size != eocd) return "the central directory does not end where the end record begins";
            var entries = new Dictionary<string, ZipEntryRecord>(StringComparer.Ordinal);
            long p = offset;
            for (int n = 0; n < count; n++)
            {
                if (p + 46 > eocd || U32(zip, (int)p) != 0x02014b50u) return "central directory entry " + n + " is malformed";
                int at = (int)p;
                int nameLength = U16(zip, at + 28), extraLength = U16(zip, at + 30), commentLength = U16(zip, at + 32);
                if (p + 46 + nameLength + extraLength + commentLength > eocd) return "central directory entry " + n + " runs past the directory";
                var entry = new ZipEntryRecord
                {
                    Flags = U16(zip, at + 8), Method = U16(zip, at + 10), Crc = U32(zip, at + 16), Compressed = U32(zip, at + 20), Size = U32(zip, at + 24),
                    LocalHeader = U32(zip, at + 42),
                };
                string name = Encoding.UTF8.GetString(zip, at + 46, nameLength);
                if (entries.ContainsKey(name)) return "duplicate entry " + name;
                entries[name] = entry;
                p += 46 + nameLength + extraLength + commentLength;
            }

            string header = null;
            foreach (string required in FixtureArchiveEntries)
            {
                if (!entries.TryGetValue(required, out ZipEntryRecord entry)) return "missing entry " + required;
                string problem = ReadEntry(zip, entry, offset, out byte[] data);
                if (problem != null) return required + ": " + problem;
                copy?.Add(required, data);
                string text = Encoding.UTF8.GetString(data).TrimStart('\uFEFF');
                if (required == "header.json") header = text;
                else if (!NonEmptyJsonObject(text)) return required + ": the state payload is empty or not a JSON object";
            }

            // Archive-wide integrity: every member (area states, fog, history, the preview image) decompresses to its
            // recorded size and CRC, not only the named ones.
            foreach (KeyValuePair<string, ZipEntryRecord> member in entries)
            {
                if (Array.IndexOf(FixtureArchiveEntries, member.Key) >= 0) continue;
                string problem = ReadEntry(zip, member.Value, offset, out byte[] data);
                copy?.Add(member.Key, data);
                if (problem != null) return member.Key + ": " + problem;
            }

            string saveName;
            try { saveName = readHeaderName(header); }
            catch (Exception exception) { return "header.json does not parse: " + exception.Message; }
            return string.Equals(saveName, expected, StringComparison.Ordinal) ? null : "header.json names the save " + (saveName ?? "<null>") + ", not " + expected;
        }

        /// <summary>A JSON object with at least one member (a structural check: braces around a "name": value pair).</summary>
        private static bool NonEmptyJsonObject(string text)
        {
            string t = (text ?? "").Trim();
            if (t.Length < 2 || t[0] != '{' || t[t.Length - 1] != '}') return false;
            string inner = t.Substring(1, t.Length - 2).Trim();
            return inner.Length > 0 && inner[0] == '"' && inner.IndexOf(':') > 0;
        }

        /// <summary>The standard zip CRC-32 (reflected polynomial 0xEDB88320).</summary>
        public static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }

            return ~crc;
        }

        private static string ReadEntry(byte[] zip, ZipEntryRecord entry, long centralDirectory, out byte[] data)
        {
            data = null;
            if ((entry.Flags & 1) != 0) return "encrypted";
            if (entry.LocalHeader + 30 > centralDirectory || U32(zip, (int)entry.LocalHeader) != 0x04034b50u) return "no local header";
            long start = entry.LocalHeader + 30 + U16(zip, (int)entry.LocalHeader + 26) + U16(zip, (int)entry.LocalHeader + 28);
            if (start + entry.Compressed > centralDirectory) return "data runs past the end of the entries (truncated)";
            var raw = new byte[entry.Compressed];
            Array.Copy(zip, start, raw, 0, raw.Length);
            if (entry.Method == 0)
            {
                data = raw;
            }
            else if (entry.Method == 8)
            {
                try
                {
                    using (var input = new DeflateStream(new MemoryStream(raw), CompressionMode.Decompress))
                    using (var output = new MemoryStream())
                    {
                        input.CopyTo(output);
                        data = output.ToArray();
                    }
                }
                catch (Exception exception)
                {
                    return "does not inflate: " + exception.Message;
                }
            }
            else
            {
                return "unsupported compression method " + entry.Method;
            }

            if (data.LongLength != entry.Size) return "inflates to " + data.LongLength + " bytes, recorded " + entry.Size;
            return Crc32(data) == entry.Crc ? null : "CRC-32 mismatch";
        }

        private static int U16(byte[] b, int i) => b[i] | (b[i + 1] << 8);

        private static uint U32(byte[] b, int i) => (uint)(b[i] | (b[i + 1] << 8) | (b[i + 2] << 16) | (b[i + 3] << 24));

        private sealed class ZipEntryRecord
        {
            public int Flags;
            public int Method;
            public uint Crc;
            public long Compressed;
            public long Size;
            public long LocalHeader;
        }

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
        /// Whether the harness may undo its own temporary carrier value: no native writer (a pit, a flight ability) is acting
        /// on the unit, and the carrier still holds exactly the harness's value. Any other value, however close, and any
        /// value while a native writer acts (even exactly the harness's), belongs to another writer and is left alone.
        /// </summary>
        public static bool HarnessCarrierIsOurs(float? harnessWrite, float? currentCarrier, bool nativeWriterActive) =>
            !nativeWriterActive && harnessWrite.HasValue && currentCarrier.HasValue && currentCarrier.Value == harnessWrite.Value;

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

    /// <summary>
    /// The undo-and-readback of a <see cref="HarnessChange{T}"/>, shared by the window-input step and the teardown so the
    /// tested decision is the running one. <see cref="Begin"/> restores the captured value only when the harness made the
    /// change and it still stands; <see cref="Verify"/> reads the state back afterwards (callers may wait in between, as
    /// the game applies a pause through its mode stack) and settles the change only when it returned to the captured value.
    /// </summary>
    internal static class HarnessUndo
    {
        /// <summary>Returns whether the setter was called (with the captured value).</summary>
        public static bool Begin<T>(HarnessChange<T> change, Func<T> read, Action<T> set)
        {
            if (!change.ShouldUndo(read())) return false;
            set(change.Before);
            return true;
        }

        /// <summary>
        /// Null when there was nothing to verify (no undo was made) or the state read back the captured value (the change
        /// is then settled); otherwise the error, and the change stays standing for a later retry.
        /// </summary>
        public static string Verify<T>(HarnessChange<T> change, bool undone, Func<T> read, string what)
        {
            if (!undone) return null;
            T now = read();
            if (EqualityComparer<T>.Default.Equals(now, change.Before))
            {
                change.Settled();
                return null;
            }

            return what + " read back " + now + " after the undo; captured " + change.Before;
        }
    }

    /// <summary>What an <see cref="OwnedUndo.Release"/> did: undone and read back, left alone, or failed (the change kept).</summary>
    internal sealed class UndoReadback
    {
        /// <summary>The harness held no standing change.</summary>
        public bool NothingHeld;

        /// <summary>The state no longer held the harness's value (someone else's): it was left alone and the change settled.</summary>
        public bool Foreign;

        /// <summary>The captured value was written back.</summary>
        public bool Undone;

        /// <summary>The readback's error (the change stays standing for teardown), or null.</summary>
        public string Error;

        public string Describe() => NothingHeld ? "nothing held" : Foreign ? "left alone: the state no longer held the harness's value"
            : Error != null ? "kept for teardown: " + Error : "restored to the captured value";
    }

    /// <summary>
    /// A temporary change the harness makes and later undoes only while it still stands (Codex R2-F1 of stage C): the change
    /// is recorded before it is made and only when the state does not already hold that value (a state someone else set is
    /// never claimed); the undo writes the captured value back only over the harness's own value, then reads the state back
    /// for a bounded time; only a confirmed readback (or a state that no longer holds the harness's value) settles it, and
    /// an undo that did not read back keeps the change standing for teardown's own undo and readback. The game, the waits
    /// and the setter are injected, so the same logic runs natively and against disposable controls.
    /// </summary>
    internal static class OwnedUndo
    {
        /// <summary>Makes the change if the state does not already hold it; true when the harness made it.</summary>
        public static bool Claim<T>(HarnessChange<T> change, Func<T> read, Action<T> set, T value)
        {
            T now = read();
            if (EqualityComparer<T>.Default.Equals(now, value)) return false;
            change.Record(now, value);
            set(value);
            return true;
        }

        /// <summary>Yields the seconds to wait between readbacks (at most <paramref name="maxSeconds"/> in all).</summary>
        public static IEnumerable<float> Release<T>(HarnessChange<T> change, Func<T> read, Action<T> set, float maxSeconds, float step, string what, UndoReadback result)
        {
            if (!change.Initiated)
            {
                result.NothingHeld = true;
                yield break;
            }

            if (!change.ShouldUndo(read()))
            {
                result.Foreign = true;
                change.Settled();
                yield break;
            }

            set(change.Before);
            result.Undone = true;
            for (float waited = 0f; waited < maxSeconds && !EqualityComparer<T>.Default.Equals(read(), change.Before); waited += step) yield return step;
            result.Error = HarnessUndo.Verify(change, true, read, what);
        }
    }

    /// <summary>What the pause-toggle sequence observed (see <see cref="PauseToggleSequence"/>).</summary>
    internal sealed class PauseToggleRun<TPress> where TPress : class
    {
        public bool Before;
        public TPress First;
        public TPress Second;
        public bool? AfterFirst;
        public bool? AfterSecond;

        /// <summary>The first press dispatched nothing: not run, and nothing of the harness's stands.</summary>
        public bool NotRun;

        public bool UndoAttempted;
        public string UndoError;
    }

    /// <summary>
    /// The window-input pause sequence the elevation scenario runs, with its change bookkeeping (shared with teardown
    /// through the same <see cref="HarnessChange{T}"/>): the change to !before is recorded before the first press; a first
    /// press that dispatched nothing settles it (not run); the second press runs only after a complete first press; the
    /// change settles only once the second transition is observed back at the captured value; otherwise the harness undoes
    /// its own standing change and reads the undo back (an error leaves the change standing for teardown to retry). The
    /// game, the presses and the waits are injected, so the same sequence runs natively and against disposable controls.
    /// </summary>
    internal static class PauseToggleSequence
    {
        public const float SettleSeconds = 0.75f;
        public const float UndoSeconds = 0.5f;

        /// <summary>
        /// Yields the seconds to wait after each dispatch and after the undo. <paramref name="progress"/> is called before
        /// every wait that follows a dispatch (with a note) and once the sequence is complete (note null).
        /// </summary>
        public static IEnumerable<float> Run<TPress>(HarnessChange<bool> change, Func<TPress> press, Func<TPress, int> eventsPosted, Func<TPress, bool> complete,
            Func<bool> read, Action<bool> set, Action<PauseToggleRun<TPress>, string> progress, PauseToggleRun<TPress> run) where TPress : class
        {
            run.Before = read();
            change.Record(run.Before, !run.Before);
            run.First = press();
            if (eventsPosted(run.First) == 0)
            {
                change.Settled();
                run.NotRun = true;
                yield break;
            }

            progress(run, "first press dispatched; its effect not yet observed");
            yield return SettleSeconds;
            run.AfterFirst = read();
            if (complete(run.First))
            {
                run.Second = press();
                progress(run, "second press dispatched; its effect not yet observed");
                yield return SettleSeconds;
                run.AfterSecond = read();
            }

            if (run.AfterSecond == run.Before) change.Settled();
            progress(run, null);
            if (HarnessUndo.Begin(change, read, set))
            {
                run.UndoAttempted = true;
                yield return UndoSeconds;
                run.UndoError = HarnessUndo.Verify(change, true, read, "pause");
            }
        }
    }
}
