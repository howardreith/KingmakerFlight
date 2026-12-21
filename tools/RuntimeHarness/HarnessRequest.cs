using Newtonsoft.Json;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One scripted native run, read from the path given by the -kmfRequest=&lt;path&gt; launch argument.</summary>
    public sealed class HarnessRequest
    {
        [JsonProperty("runId")] public string RunId;
        [JsonProperty("scenario")] public string Scenario;
        [JsonProperty("evidenceDir")] public string EvidenceDir;

        /// <summary>Replacement persistent-data root: holds the run's disposable "Saved Games" and "Areas".</summary>
        [JsonProperty("profileDir")] public string ProfileDir;

        /// <summary>Fixture file name inside profileDir\Saved Games (a fresh copy made by the launcher).</summary>
        [JsonProperty("save")] public string Save;
        [JsonProperty("writer")] public string Writer;
        [JsonProperty("inputSha256")] public string InputSha256;

        /// <summary>Third-party mods the launcher staged beside Flight (for example "CallOfTheWild"); empty for Flight alone.</summary>
        [JsonProperty("withMods")] public string[] WithMods = new string[0];

        /// <summary>The launcher's staging receipt for each third-party mod: what the loaded entries must match.</summary>
        [JsonProperty("stagedMods")] public StagedMod[] StagedMods = new StagedMod[0];

        public sealed class StagedMod
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("version")] public string Version;
            [JsonProperty("assembly")] public string Assembly;
            [JsonProperty("assemblySha256")] public string AssemblySha256;
        }

        [JsonProperty("timeoutSeconds")] public double TimeoutSeconds = 900;

        /// <summary>
        /// Absolute UTC time by which the scenario must stop and start its teardown, set by the launcher from its own
        /// launch time with a reserve for teardown and exit before the launcher's outer deadline.
        /// </summary>
        [JsonProperty("scenarioDeadlineUtc")] public System.DateTime? ScenarioDeadlineUtc;
        [JsonProperty("exitAfterCompletion")] public bool ExitAfterCompletion = true;

        /// <summary>Capture a frame every N rendered frames while recording a transition (0 disables recording).</summary>
        [JsonProperty("recordEveryFrames")] public int RecordEveryFrames = 3;
    }
}
