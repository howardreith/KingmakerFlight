using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The flight-source requirement ordinary players depend on, held for the scenarios from Sprint 07 on (owner amendment of
    /// 2026-12-14, F3): with the product's developer override off, every Wings grant the scenario made succeeded, every
    /// takeoff of its flyers had a recognized active Wings source and the flight bound to that source, and no airborne frame
    /// had a flight bound to no source. A scenario that ends a source on purpose (the source-lost landing) still passes: the
    /// requirement is on the takeoff and the binding, not on keeping the source.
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
            var unbound = new JArray();
            record["takeoffs"] = takeoffs;
            record["unboundAirborne"] = unbound;
            record["grants"] = wingsGrants;
            record["allowUnsourcedFlight"] = product.AllowUnsourcedFlight;
            UnitEntityData[] units = { a, b };
            var airborne = new bool[units.Length];
            int airborneFrames = 0, unboundFrames = 0;
            var host = new GameObject("FlightHarnessSourceWatch");
            host.AddComponent<SourceWatchProbe>();
            SourceWatchProbe.Failure = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopSourceWatch", () =>
            {
                SourceWatchProbe.Each = null;
                if (host != null) UnityEngine.Object.Destroy(host);
            }));
            SourceWatchProbe.Each = () =>
            {
                for (int i = 0; i < units.Length; i++)
                {
                    UnitEntityData unit = units[i];
                    if (unit == null || unit.Destroyed) continue;
                    bool up = product.OwnedAltitude(unit).HasValue;
                    if (up)
                    {
                        airborneFrames++;
                        if (product.SourcedFlightOf(unit) == null)
                        {
                            unboundFrames++;
                            if (unbound.Count < 10) unbound.Add(new JArray(Time.frameCount, unit.CharacterName));
                        }
                    }

                    if (up && !airborne[i] && takeoffs.Count < 100)
                    {
                        string active = product.ActiveFlightSource(unit), boundTo = product.BoundFlightSource(unit);
                        takeoffs.Add(new JObject
                        {
                            ["frame"] = Time.frameCount, ["unit"] = unit.CharacterName, ["activeSource"] = active, ["boundSource"] = boundTo,
                            ["bound"] = active != null && boundTo == active,
                        });
                    }

                    airborne[i] = up;
                }
            };

            yield return body;

            SourceWatchProbe.Each = null;
            UnityEngine.Object.Destroy(host);
            record["probeFailure"] = SourceWatchProbe.Failure;
            record["airborneFrames"] = airborneFrames;
            record["unboundFrames"] = unboundFrames;
            bool grantsOk = wingsGrants.Count >= 1 && wingsGrants.All(g => (bool?)g["failed"] == false);
            bool takeoffsOk = takeoffs.Count >= 1 && takeoffs.All(t => (bool?)t["bound"] == true);
            Check("flight source: the developer override off; every Wings grant succeeded; every takeoff of the flyers had a recognized active Wings source with the flight bound to it; no airborne frame had a flight bound to no source",
                !product.AllowUnsourcedFlight && SourceWatchProbe.Failure == null && grantsOk && takeoffsOk && unboundFrames == 0, record);
        }
    }
}
