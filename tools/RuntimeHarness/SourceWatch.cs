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
    /// name: review R6-F1 on PR #23), and every airborne frame's flight was bound to a buff of the flyer's own still on it.
    /// A source that ends on purpose (the source-lost landing) leaves the flight on an ended source only until it lands
    /// (<see cref="SourceRules.StaleStretchLanded"/>); a foreign or missing binding always fails.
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

        /// <summary>Runs <paramref name="body"/> with the flight-source watch on its flyers and adds the required "flight source" check.</summary>
        private IEnumerator WithSourceWatch(IEnumerator body, UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            result["flightSource"] = record;
            var takeoffs = new JArray();
            var faults = new JArray();
            var staleStretches = new JArray();
            record["takeoffs"] = takeoffs;
            record["faultSamples"] = faults;
            record["faultColumns"] = "frame, unit, binding (unbound or foreign)";
            record["staleStretches"] = staleStretches;
            record["grants"] = wingsGrants;
            record["allowUnsourcedFlight"] = product.AllowUnsourcedFlight;
            UnitEntityData[] units = { a, b };
            var airborne = new bool[units.Length];
            var staleSince = new float?[units.Length];
            var staleFrom = new int[units.Length];
            var counts = new Dictionary<string, int> { ["bound"] = 0, ["stale"] = 0, ["foreign"] = 0, ["unbound"] = 0 };
            var host = new GameObject("FlightHarnessSourceWatch");
            host.AddComponent<SourceWatchProbe>();
            SourceWatchProbe.Failure = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopSourceWatch", () =>
            {
                SourceWatchProbe.Each = null;
                if (host != null) UnityEngine.Object.Destroy(host);
            }));

            void CloseStale(int i, bool landed)
            {
                if (!staleSince[i].HasValue) return;
                float seconds = Time.realtimeSinceStartup - staleSince[i].Value;
                staleStretches.Add(new JObject
                {
                    ["unit"] = units[i].CharacterName, ["fromFrame"] = staleFrom[i], ["toFrame"] = Time.frameCount, ["seconds"] = Math.Round(seconds, 3),
                    ["endedLanded"] = landed, ["accepted"] = SourceRules.StaleStretchLanded(seconds, landed),
                });
                staleSince[i] = null;
            }

            SourceWatchProbe.Each = () =>
            {
                for (int i = 0; i < units.Length; i++)
                {
                    UnitEntityData unit = units[i];
                    if (unit == null || unit.Destroyed) continue;
                    bool up = product.OwnedAltitude(unit).HasValue;
                    if (!up)
                    {
                        CloseStale(i, true);
                        airborne[i] = false;
                        continue;
                    }

                    bool hasToken = product.SourcedFlightOf(unit) != null;
                    var boundBuff = product.BoundSourceBuff(unit) as Buff;
                    UnitEntityData boundOwner = boundBuff?.Owner?.Unit;
                    bool onUnit = boundBuff != null && unit.Descriptor.Buffs.Enumerable.Contains(boundBuff);
                    string binding = SourceRules.Binding(unit, hasToken, boundBuff, boundOwner, onUnit);
                    counts[binding]++;
                    if ((binding == "unbound" || binding == "foreign") && faults.Count < 20) faults.Add(new JArray(Time.frameCount, unit.CharacterName, binding));
                    if (binding == "stale" && !staleSince[i].HasValue)
                    {
                        staleSince[i] = Time.realtimeSinceStartup;
                        staleFrom[i] = Time.frameCount;
                    }
                    else if (binding != "stale") CloseStale(i, false);

                    if (!airborne[i] && takeoffs.Count < 100)
                    {
                        var active = product.ActiveSourceBuff(unit) as Buff;
                        UnitEntityData other = units[1 - i];
                        var otherActive = other == null || other.Destroyed ? null : product.ActiveSourceBuff(other) as Buff;
                        takeoffs.Add(new JObject
                        {
                            ["frame"] = Time.frameCount, ["unit"] = unit.CharacterName, ["activeSource"] = active?.Blueprint?.name, ["boundSource"] = boundBuff?.Blueprint?.name,
                            ["binding"] = binding, ["activeIsBoundInstance"] = active != null && ReferenceEquals(active, boundBuff),
                            ["activeOwnedByFlyer"] = active != null && ReferenceEquals(active.Owner?.Unit, unit),
                            ["otherFlyerActiveSource"] = otherActive?.Blueprint?.name, ["otherFlyerActiveIsThisBinding"] = otherActive != null && ReferenceEquals(otherActive, boundBuff),
                            ["bound"] = SourceRules.TakeoffBound(unit, active, active?.Owner?.Unit, binding, boundBuff),
                        });
                    }

                    airborne[i] = true;
                }
            };

            yield return body;

            SourceWatchProbe.Each = null;
            UnityEngine.Object.Destroy(host);
            for (int i = 0; i < units.Length; i++)
                if (units[i] != null && staleSince[i].HasValue) CloseStale(i, !product.OwnedAltitude(units[i]).HasValue);
            record["probeFailure"] = SourceWatchProbe.Failure;
            // (An explicit object: this Newtonsoft serializes a dictionary as an array; run 20261214T185534Z.)
            record["airborneSamples"] = new JObject { ["bound"] = counts["bound"], ["stale"] = counts["stale"], ["foreign"] = counts["foreign"], ["unbound"] = counts["unbound"] };
            bool grantsOk = wingsGrants.Count >= 1 && wingsGrants.All(g => (bool?)g["failed"] == false);
            bool takeoffsOk = takeoffs.Count >= 1 && takeoffs.All(t => (bool?)t["bound"] == true && (bool?)t["otherFlyerActiveIsThisBinding"] == false);
            bool staleOk = staleStretches.All(s => (bool?)s["accepted"] == true);
            Check("flight source: the developer override off; every Wings grant succeeded; every takeoff of the flyers was bound to the very Wings buff active on that flyer (by identity, not name); every airborne frame's flight was bound to a buff of the flyer's own still on it, except while an ended source's flight was landing (within 5 s)",
                !product.AllowUnsourcedFlight && SourceWatchProbe.Failure == null && grantsOk && takeoffsOk && counts["unbound"] == 0 && counts["foreign"] == 0 && staleOk, record);
        }
    }
}
