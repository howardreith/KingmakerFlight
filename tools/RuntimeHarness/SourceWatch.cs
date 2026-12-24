using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The flight-source requirement ordinary players depend on, held for the scenarios from Sprint 07 on (owner amendment of
    /// 2026-12-14, F3): with the product's developer override off, every Wings grant the scenario made succeeded, every
    /// takeoff of its flyers was bound to the very buff the product's registry finds active on that flyer (identity, not
    /// name: review R6-F1 on PR #23), and every later airborne sample was still bound to that same buff while it stayed one
    /// of the product's active, unsuppressed sources on the flyer (review R7). A source lost in flight (removed, ended or
    /// suppressed) must be followed by its completed landing: a new SourceLost release of that flyer and the flyer measured
    /// grounded with nothing owned, within 5 s (<see cref="SourceRules.LossCompleted"/>; Flight letting go of the altitude
    /// alone is no landing, review R7-F1). A foreign, substituted or missing binding always fails.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        /// <summary>Every Wings grant the scenario asked for: the tag, whether the ability was granted or already there, and whether it failed.</summary>
        private readonly JArray wingsGrants = new JArray();

        /// <summary>Per rendered frame, after every Update: the source watch's sampling.</summary>
        private sealed class SourceWatchProbe : MonoBehaviour
        {
            public static Action Each;
            public static string Failure;

            private void LateUpdate()
            {
                try { Each?.Invoke(); }
                catch (Exception e)
                {
                    Each = null;
                    Failure = "frame " + Time.frameCount + ": " + e.GetType().Name + ": " + e.Message;
                }
            }
        }

        private string SourceLostReleaseSince(UnitEntityData flyer, long cursor) =>
            NewEvents(cursor).FirstOrDefault(e => e.Contains(" released " + flyer.UniqueId + " ") && e.EndsWith("(SourceLost)", StringComparison.Ordinal));

        /// <summary>
        /// Runs <paramref name="body"/> with the flight-source watch on its flyers and adds the required "flight source" check.
        /// With <paramref name="spellBuff"/> (Sprint 13 D round 3) the flyers fly on the Fly spell: no Wings may be granted and
        /// every takeoff must be bound to that stack's Fly buff (the name it gives once the body has run).
        /// </summary>
        private IEnumerator WithSourceWatch(IEnumerator body, UnitEntityData a, UnitEntityData b, Func<string> spellBuff = null)
        {
            var record = new JObject();
            result["flightSource"] = record;
            var takeoffs = new JArray();
            var faults = new JArray();
            var losses = new JArray();
            record["takeoffs"] = takeoffs;
            record["faultSamples"] = faults;
            record["faultColumns"] = "frame, unit, binding (unbound, foreign or substituted)";
            record["losses"] = losses;
            record["grants"] = wingsGrants;
            record["allowUnsourcedFlight"] = product.AllowUnsourcedFlight;
            UnitEntityData[] units = { a, b };
            var airborne = new bool[units.Length];
            var takeoffBuff = new Buff[units.Length];
            var lossSince = new float?[units.Length];
            var lossFrom = new int[units.Length];
            var lossCursor = new long[units.Length];
            var counts = new Dictionary<string, int> { ["bound"] = 0, ["lost"] = 0, ["foreign"] = 0, ["substituted"] = 0, ["unbound"] = 0 };
            var host = new GameObject("FlightHarnessSourceWatch");
            host.AddComponent<SourceWatchProbe>();
            SourceWatchProbe.Failure = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopSourceWatch", () =>
            {
                SourceWatchProbe.Each = null;
                if (host != null) UnityEngine.Object.Destroy(host);
            }));

            // A lost source's landing, looked for on every frame from the first lost sample: a new completed SourceLost release
            // of this flyer (the release event whose detail is exactly "SourceLost", as SourcePlayScenario requires) and the
            // flyer grounded with nothing owned. Closed when both are seen, or after 5 s, or at the end (not completed).
            void LookForLanding(int i, bool final)
            {
                UnitEntityData unit = units[i];
                float seconds = Time.realtimeSinceStartup - lossSince[i].Value;
                string release = SourceLostReleaseSince(unit, lossCursor[i]);
                bool grounded = LandedUnit(unit);
                if (!(release != null && grounded) && !final && seconds <= SourceRules.LossLandingSeconds) return;
                JObject probe = NativeProbe.Unit(unit, product);
                losses.Add(new JObject
                {
                    ["unit"] = unit.CharacterName, ["fromFrame"] = lossFrom[i], ["toFrame"] = Time.frameCount, ["seconds"] = Math.Round(seconds, 3),
                    ["sourceLostRelease"] = release, ["grounded"] = grounded, ["flyHeight"] = probe["flyHeight"], ["entityAboveSurface"] = probe["entityAboveSurface"],
                    ["owned"] = product.OwnedAltitude(unit).HasValue, ["completed"] = SourceRules.LossCompleted(seconds, release != null, grounded),
                });
                lossSince[i] = null;
                airborne[i] = product.OwnedAltitude(unit).HasValue;
                takeoffBuff[i] = null;
            }

            SourceWatchProbe.Each = () =>
            {
                for (int i = 0; i < units.Length; i++)
                {
                    UnitEntityData unit = units[i];
                    if (unit == null || unit.Destroyed) continue;
                    if (lossSince[i].HasValue)
                    {
                        LookForLanding(i, false);
                        continue;
                    }

                    bool up = product.OwnedAltitude(unit).HasValue;
                    if (!up)
                    {
                        airborne[i] = false;
                        takeoffBuff[i] = null;
                        continue;
                    }

                    bool hasToken = product.SourcedFlightOf(unit) != null;
                    var boundBuff = product.BoundSourceBuff(unit) as Buff;
                    UnitEntityData boundOwner = boundBuff?.Owner?.Unit;
                    bool activeSource = boundBuff != null && product.ActiveSourceBuffs(unit).Any(x => ReferenceEquals(x, boundBuff));
                    bool takingOff = !airborne[i];
                    string binding = SourceRules.Binding(unit, hasToken, boundBuff, takingOff ? null : takeoffBuff[i], boundOwner, activeSource);
                    counts[binding]++;
                    if (binding != "bound" && binding != "lost" && faults.Count < 20) faults.Add(new JArray(Time.frameCount, unit.CharacterName, binding));
                    if (takingOff && takeoffs.Count < 100)
                    {
                        var active = product.ActiveSourceBuff(unit) as Buff;
                        UnitEntityData other = units[1 - i];
                        var otherActive = other == null || other.Destroyed ? null : product.ActiveSourceBuff(other) as Buff;
                        takeoffs.Add(new JObject
                        {
                            ["frame"] = Time.frameCount, ["unit"] = unit.CharacterName, ["activeSource"] = active?.Blueprint?.name, ["boundSource"] = boundBuff?.Blueprint?.name,
                            ["recipientId"] = unit.UniqueId,
                            ["effectInstance"] = boundBuff == null ? null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(boundBuff).ToString(),
                            ["binding"] = binding, ["activeIsBoundInstance"] = active != null && ReferenceEquals(active, boundBuff),
                            ["activeOwnedByFlyer"] = active != null && ReferenceEquals(active.Owner?.Unit, unit),
                            ["otherFlyerActiveSource"] = otherActive?.Blueprint?.name, ["otherFlyerActiveIsThisBinding"] = otherActive != null && ReferenceEquals(otherActive, boundBuff),
                            ["bound"] = SourceRules.TakeoffBound(unit, active, active?.Owner?.Unit, binding, boundBuff),
                        });
                        takeoffBuff[i] = boundBuff;
                    }

                    airborne[i] = true;
                    if (binding == "lost")
                    {
                        // The source is gone from under the flight: from here its landing must complete.
                        lossSince[i] = Time.realtimeSinceStartup;
                        lossFrom[i] = Time.frameCount;
                        lossCursor[i] = product.EventsRecorded;
                    }
                }
            };

            yield return body;

            SourceWatchProbe.Each = null;
            UnityEngine.Object.Destroy(host);
            for (int i = 0; i < units.Length; i++)
                if (units[i] != null && lossSince[i].HasValue) LookForLanding(i, true);
            record["probeFailure"] = SourceWatchProbe.Failure;
            // (An explicit object: this Newtonsoft serializes a dictionary as an array; run 20261214T185534Z.)
            record["airborneSamples"] = new JObject
            {
                ["bound"] = counts["bound"], ["lost"] = counts["lost"], ["foreign"] = counts["foreign"], ["substituted"] = counts["substituted"], ["unbound"] = counts["unbound"],
            };
            string spell = spellBuff?.Invoke();
            record["spellBuff"] = spell;
            // On the spell, the only Wings granted are the moving turn's deliberate second source ("redirect", both sources on):
            // a takeoff then binds to the spell's effect while the Wings, reported first as the active source, stay unused, so
            // it is judged by its binding to the spell effect among the flyer's active sources (Pro review R22).
            bool grantsOk = spellBuff != null ? spell != null && wingsGrants.All(g => (string)g["tag"] == "redirect")
                : wingsGrants.Count >= 1 && wingsGrants.All(g => (bool?)g["failed"] == false);
            bool takeoffsOk = takeoffs.Count >= 1 && takeoffs.All(t => (bool?)t["otherFlyerActiveIsThisBinding"] == false
                && (spellBuff == null ? (bool?)t["bound"] == true : (string)t["binding"] == "bound" && (string)t["boundSource"] == spell));
            bool lossesOk = losses.All(l => (bool?)l["completed"] == true);
            if (spellBuff != null)
                Check("flight source: the developer override off; no Wings granted but the moving turn's deliberate second source; every takeoff of the flyers was bound to the very Fly spell effect active on that flyer (by identity, not name), the stack's " + (spell ?? "(no spell)") + "; every airborne sample still bound to it while it stayed an active, unsuppressed source; any source lost in flight followed by its completed landing",
                    !product.AllowUnsourcedFlight && SourceWatchProbe.Failure == null && grantsOk && takeoffsOk && counts["unbound"] == 0 && counts["foreign"] == 0
                        && counts["substituted"] == 0 && lossesOk, record);
            else Check("flight source: the developer override off; every Wings grant succeeded; every takeoff of the flyers was bound to the very Wings buff active on that flyer (by identity, not name); every airborne sample still bound to that buff while it was one of the flyer's active, unsuppressed sources; a source lost in flight followed by a completed SourceLost landing, grounded, within 5 s",
                !product.AllowUnsourcedFlight && SourceWatchProbe.Failure == null && grantsOk && takeoffsOk && counts["unbound"] == 0 && counts["foreign"] == 0
                    && counts["substituted"] == 0 && lossesOk, record);
        }
    }
}
