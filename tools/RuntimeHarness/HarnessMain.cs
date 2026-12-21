using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
        private static bool finished;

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
            // The inventory reads the library as the game and its mods built it: no request, and (Sprint 14, when Flight's own
            // Fly is otherwise always registered) the lab's request to leave Flight's spell out. The unrequested control and
            // the Sprint 14 ordinary-play scenarios make no request at all: what they see is what a player's game holds.
            if (request.Scenario == "s13-spell-inventory") result["flySpellSuppress"] = CallFlySpellApi("SuppressFlySpellForLab", "suppressed");
            else if (request.Scenario == "s13-spell-survey")
                result["flySpellRequest"] = RequestFlySpell();
            else if (request.Scenario == "s15-mass-open" || request.Scenario == "s15-mass-dispel-open"
                || request.Scenario == "s15-mass-turn-open" || request.Scenario == "s15-mass-formation-open"
                || ElevationScenario.SharedSaveScenario(request.Scenario))
                result["massRequest"] = CallFlySpellApi("RequestMassFlyForLab", "requested");
            if (request.Scenario == "s14-fly-delayed-open")
            {
                if (Application.companyName != ProfileIsolation.TestCompany || Kingmaker.Blueprints.ResourcesLibrary.LibraryObject != null)
                    throw new InvalidOperationException("Expected isolated launch before library registration");
                ProductAccess api = ProductAccess.Find();
                api.SetEnabled(false);
                result["earlyDisable"] = !api.Active && api.SpellFlightOption && api.SpellOptionInFile == true;
            }
            modEntry.OnUpdate = OnUpdate;
            modEntry.Logger.Log("Harness run " + request.RunId + " armed.");
            return true;
        }

        /// <summary>
        /// Sprint 13: asks Flight, before the blueprint library loads, to register its own Fly for this lab run (its saved
        /// option is left alone). "absent" when Flight is not loaded, "late" when the library had already loaded.
        /// </summary>
        private static string RequestFlySpell() => CallFlySpellApi("RequestFlySpellForLab", "requested");

        // One of Flight's lab spell requests, before the library loads: the accepted word, "refused: why", or "absent".
        private static string CallFlySpellApi(string method, string accepted)
        {
            Type api = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "KingmakerFlight")
                .Select(a => a.GetType("KingmakerFlight.Native.FlightApi")).FirstOrDefault(t => t != null);
            if (api == null) return "absent";
            MethodInfo call = api.GetMethod(method);
            if (call == null) return "absent: " + method;
            string refusal = (string)call.Invoke(null, null);
            return refusal == null ? accepted : "refused: " + refusal;
        }

        private static void OnUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
        {
            if (started || Kingmaker.Game.Instance?.SaveManager == null) return;
            started = true;
            try
            {
                // Isolation before any save-list work: the game must never resolve the owner's profile in a harness run.
                // Unity's in-process company identity (which names its persistent-data and PlayerPrefs locations) must be
                // exactly the test company; anything else fails closed before anything is redirected.
                string company = Application.companyName;
                string companyMismatch = ScenarioChecks.CompanyMismatch(company, ProfileIsolation.TestCompany);
                if (companyMismatch != null)
                {
                    result["isolation"] = new JObject { ["unityCompanyName"] = company, ["failure"] = companyMismatch };
                    throw new InvalidOperationException("Profile isolation failed: " + companyMismatch);
                }

                JObject isolation = ProfileIsolation.Apply(harmony, request.ProfileDir, request.RunId, request.EvidenceDir);
                SaveBoundary.Install(harmony, request);
                isolation["unityCompanyName"] = company;
                result["isolation"] = isolation;
                evidence.WriteJson("runtime-stage-isolated.json", result);
            }
            catch (Exception exception)
            {
                Finish(exception);
                return;
            }

            var host = new GameObject("KingmakerFlightHarnessHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<HarnessHost>().Begin(new ElevationScenario(request, evidence, result), request.ScenarioDeadlineUtc);
        }

        private static readonly string[] RequiredElevationStills = { "01-before.png", "02-elevated.png", "03-elevated-6m.png", "04-restored.png" };
        private static readonly string[] RequiredControlsStills = { "b01-before.png", "b02-takeoff.png", "b03-readout.png", "b04-after-airborne-move.png", "b05-landed.png" };

        /// <summary>
        /// The single end of every run (success, scenario error, timeout), called after the scenario's teardown ran. A run
        /// is "passed" only when every check passed, the teardown left the unit grounded and released with no cleanup
        /// error, and (for the elevation scenario) every required still exists and is non-empty. An exception or timeout
        /// makes it "error"; every outcome keeps the teardown record.
        /// </summary>
        internal static void Finish(Exception failure)
        {
            if (finished) return;
            finished = true;
            var problems = new JArray();
            foreach (JToken check in (result["checks"] as JArray) ?? new JArray())
            {
                if (!(bool)check["passed"]) problems.Add("check failed: " + check["name"]);
            }

            var teardown = result["teardown"] as JObject;
            if (teardown != null)
            {
                if (teardown["grounded"]?.Type != JTokenType.Boolean || !(bool)teardown["grounded"]) problems.Add("teardown did not leave the unit grounded and released");
                if (teardown["error"] != null) problems.Add("teardown error: " + teardown["error"]);
            }

            string[] requiredStills = request?.Scenario == "s01a-elevation" ? RequiredElevationStills : request?.Scenario == "s01b-controls" ? RequiredControlsStills : null;
            if (requiredStills != null)
            {
                var stills = (result["stills"] as JArray) ?? new JArray();
                foreach (string name in requiredStills)
                {
                    if (!stills.Any(s => (string)s["name"] == name && (long)s["bytes"] > 0)) problems.Add("required still missing or empty: " + name);
                }
            }

            result["problems"] = problems;
            if (failure != null)
            {
                result["status"] = "error";
                result["failure"] = failure.ToString();
            }
            else
            {
                result["status"] = problems.Count == 0 && teardown != null ? "passed" : "failed";
            }

            result["finishedUtc"] = DateTime.UtcNow.ToString("o");
            evidence?.WriteJson("runtime-result.json", result);
            entry?.Logger.Log("Harness run finished: " + result["status"] + (teardown != null ? "; teardown grounded=" + teardown["grounded"] : ""));
            if (request == null || request.ExitAfterCompletion) Application.Quit();
        }

        internal static void RecordTeardownError(Exception exception)
        {
            var teardown = result["teardown"] as JObject ?? new JObject();
            teardown["error"] = (string)teardown["error"] + "teardown threw: " + exception.Message + "; ";
            teardown["grounded"] = false;
            result["teardown"] = teardown;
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

    /// <summary>
    /// Runs the scenario coroutine, records frames while asked, stops at the launcher-given deadline, and on every outcome
    /// runs the scenario's teardown (bounded) before the run is finished.
    /// </summary>
    internal sealed class HarnessHost : MonoBehaviour
    {
        private const float TeardownSeconds = 30f;
        private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private ElevationScenario scenario;
        private DateTime deadlineUtc;
        private bool done;

        public void Begin(ElevationScenario run, DateTime? scenarioDeadlineUtc)
        {
            scenario = run;
            deadlineUtc = scenarioDeadlineUtc ?? DateTime.UtcNow.AddMinutes(15);
            run.ShortenDeadline = ShortenDeadline;
            StartCoroutine(Drive(run.Run()));
        }

        private void Update()
        {
            if (done) return;
            scenario.OnFrame();
            if (DateTime.UtcNow > deadlineUtc)
            {
                scenario.RecordInterruption("deadline");
                End(new TimeoutException("scenario reached its deadline"));
            }
        }

        /// <summary>Brings the deadline forward (never later); the deadline proof uses it after a confirmed takeoff.</summary>
        public void ShortenDeadline(DateTime utc)
        {
            if (utc < deadlineUtc) deadlineUtc = utc;
        }

        private void End(Exception failure)
        {
            if (done) return;
            done = true;
            StopAllCoroutines();
            // Disposing the suspended iterators runs their finally blocks.
            while (stack.Count > 0)
            {
                try { (stack.Pop() as IDisposable)?.Dispose(); }
                catch (Exception) { }
            }

            StartCoroutine(TeardownThenFinish(failure));
        }

        private IEnumerator TeardownThenFinish(Exception failure)
        {
            IEnumerator teardown = scenario.Teardown();
            float started = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - started < TeardownSeconds)
            {
                bool more;
                try { more = teardown.MoveNext(); }
                catch (Exception exception)
                {
                    HarnessMain.RecordTeardownError(exception);
                    break;
                }

                if (!more) break;
                yield return teardown.Current;
            }

            HarnessMain.Finish(failure);
        }

        // Steps an enumerator manually (nested enumerators included) so an exception anywhere ends the run as an error.
        private IEnumerator Drive(IEnumerator root)
        {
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
                    End(exception);
                    yield break;
                }

                if (current is IEnumerator nested) stack.Push(nested);
                else yield return current;
            }

            End(null);
        }
    }
}
