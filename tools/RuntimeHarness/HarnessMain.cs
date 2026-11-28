using System;
using System.Collections;
using System.IO;
using Harmony12;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Test-only UMM entry point. Inert unless the game was launched with -kmfRequest=&lt;path&gt;. Never packaged with the
    /// product; the launcher installs it only into the disposable game copy and removes it afterwards.
    /// </summary>
    public static class HarnessMain
    {
        private const string RequestArgument = "-kmfRequest=";
        private static UnityModManager.ModEntry entry;
        private static HarnessRequest request;
        private static Evidence evidence;
        private static JObject result;
        private static HarmonyInstance harmony;
        private static bool started;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            entry = modEntry;
            string requestPath = FindRequestPath();
            if (requestPath == null)
            {
                modEntry.Logger.Log("No " + RequestArgument + " argument; harness inactive.");
                return true;
            }

            request = JsonConvert.DeserializeObject<HarnessRequest>(File.ReadAllText(requestPath));
            evidence = new Evidence(request.EvidenceDir);
            result = new JObject { ["runId"] = request.RunId, ["scenario"] = request.Scenario, ["requestPath"] = requestPath, ["status"] = "running" };
            harmony = HarmonyInstance.Create("howardreith.kingmaker.flight.runtimeharness");
            modEntry.OnUpdate = OnUpdate;
            modEntry.Logger.Log("Harness run " + request.RunId + " armed.");
            return true;
        }

        private static void OnUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
        {
            if (started || Kingmaker.Game.Instance?.SaveManager == null) return;
            started = true;
            try
            {
                // Isolation before any save-list work: the game must never resolve the owner's profile in a harness run.
                result["isolation"] = ProfileIsolation.Apply(harmony, request.ProfileDir);
                evidence.WriteJson("runtime-stage-isolated.json", result);
            }
            catch (Exception exception)
            {
                Fail("isolation: " + exception);
                return;
            }

            var host = new GameObject("KingmakerFlightHarnessHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<HarnessHost>().Begin(new ElevationScenario(request, evidence, result, harmony));
        }

        internal static void Finish(ElevationScenario scenario, Exception failure)
        {
            if (failure != null)
            {
                Fail(failure.ToString());
                return;
            }

            bool allPassed = true;
            foreach (JToken check in (JArray)result["checks"]) allPassed &= (bool)check["passed"];
            result["status"] = allPassed ? "passed" : "failed";
            result["finishedUtc"] = DateTime.UtcNow.ToString("o");
            evidence.WriteJson("runtime-result.json", result);
            entry.Logger.Log("Harness run finished: " + result["status"]);
            if (request.ExitAfterCompletion) Application.Quit();
        }

        private static void Fail(string reason)
        {
            result["status"] = "error";
            result["failure"] = reason;
            result["finishedUtc"] = DateTime.UtcNow.ToString("o");
            evidence?.WriteJson("runtime-result.json", result);
            entry?.Logger.Log("Harness run error: " + reason);
            if (request == null || request.ExitAfterCompletion) Application.Quit();
        }

        private static string FindRequestPath()
        {
            foreach (string argument in Environment.GetCommandLineArgs())
            {
                if (argument.StartsWith(RequestArgument, StringComparison.OrdinalIgnoreCase)) return argument.Substring(RequestArgument.Length).Trim('"');
            }

            return null;
        }
    }

    /// <summary>Runs the scenario coroutine, records frames while asked, and enforces the request's overall timeout.</summary>
    internal sealed class HarnessHost : MonoBehaviour
    {
        private ElevationScenario scenario;
        private float deadline;
        private bool done;

        public void Begin(ElevationScenario run)
        {
            scenario = run;
            deadline = Time.realtimeSinceStartup + 1200f;
            StartCoroutine(Drive(run.Run()));
        }

        private void Update()
        {
            if (done) return;
            scenario.OnFrame();
            if (Time.realtimeSinceStartup > deadline)
            {
                done = true;
                StopAllCoroutines();
                HarnessMain.Finish(scenario, new TimeoutException("scenario exceeded its deadline"));
            }
        }

        // Steps an enumerator manually (nested enumerators included) so an exception anywhere ends the run as an error.
        private IEnumerator Drive(IEnumerator root)
        {
            var stack = new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                object current;
                try
                {
                    if (!stack.Peek().MoveNext())
                    {
                        stack.Pop();
                        continue;
                    }

                    current = stack.Peek().Current;
                }
                catch (Exception exception)
                {
                    done = true;
                    HarnessMain.Finish(scenario, exception);
                    yield break;
                }

                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }

            done = true;
            HarnessMain.Finish(scenario, null);
        }
    }
}
