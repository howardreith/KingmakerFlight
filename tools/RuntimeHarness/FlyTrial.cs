using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage D: the Fly spell's airborne saves, run through the Sprint 12 persistence trial (its fixed slots,
    /// counted operations, cold positions and transfers) with the spell as the flyer's source.
    /// <list type="bullet">
    /// <item>"s13-air-write": in the throne room, a companion takes off on Red Wings to 1.5 m; a Wizard recruit casts Fly on
    /// the main character (no Wings), who takes off on the recipient's Fly command and climbs to 2.5 m; the Wizard stays on
    /// the ground. One save.</item>
    /// <item>"s13-air-read": cold load; the main character resumes on the same Fly effect (same end time) and the companion on
    /// its Wings; the main character crosses under the chandelier at 0.5 m, climbs at the far end, then the spell expires
    /// (remaining time shortened, test setup) and it drifts down safely while the companion stays up; the companion lands;
    /// the main character walks.</item>
    /// <item>"s13-air-retry-write": the main character alone; its spell expires in flight; a save asked for during the descent
    /// is refused before any slot is prepared; after it lands, one save succeeds.</item>
    /// <item>"s13-air-absent-write" (Call of the Wild): the airborne save loads with Flight removed (grounded); walk; one save.
    /// "s13-air-return-read": Flight back; grounded, the spell still on; the command takes off and lands; walk.</item>
    /// </list>
    /// </summary>
    /// <summary>A caption drawn at the top of the screen while a demonstration clip records (the lab's own evidence only).</summary>
    internal sealed class DemoCaption : MonoBehaviour
    {
        public static string Text;

        private static readonly Action<Rect, string> Box = (Action<Rect, string>)Delegate.CreateDelegate(
            typeof(Action<Rect, string>), Type.GetType("UnityEngine.GUI, UnityEngine.IMGUIModule", true)
                .GetMethod("Box", new[] { typeof(Rect), typeof(string) }));

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(Text)) Box(new Rect(Screen.width / 2f - 300f, 6f, 600f, 30f), "Flight lab · Fly spell · " + Text);
        }
    }

    internal sealed partial class ElevationScenario
    {
        private ClipRecorder demoFilm;
        private bool demoFilming;

        /// <summary>Starts recording an annotated demonstration clip alongside the trial (one frame every 6, 480 px wide).</summary>
        private void StartDemoClip(string caption)
        {
            var host = UnityEngine.Object.FindObjectOfType<HarnessHost>();
            if (host == null) return;
            if (host.GetComponent<DemoCaption>() == null) host.gameObject.AddComponent<DemoCaption>();
            DemoCaption.Text = caption;
            demoFilm = new ClipRecorder(480, 1f);
            demoFilming = true;
            host.StartCoroutine(demoFilm.Record(60f, 6, () => !demoFilming));
        }

        private void StopDemoClip(string name, JObject destination = null)
        {
            demoFilming = false;
            DemoCaption.Text = null;
            if (demoFilm == null) return;
            (destination ?? trial)["clip"] = new JObject { ["file"] = "clips/" + name + ".gif", ["frames"] = demoFilm.FrameCount,
                ["bytes"] = demoFilm.Save(System.IO.Path.Combine(evidence.Directory, "clips", name + ".gif")), ["failure"] = demoFilm.Failure };
            demoFilm = null;
        }

        private static IEnumerator NoTrigger()
        {
            yield break;
        }

        private bool FlyTrial => request.Scenario.StartsWith("s13-air-", StringComparison.Ordinal);

        private bool RetryTrial => request.Scenario == "s13-air-retry-write";

        private string FlyBuffName => WithCallOfTheWild ? "FlyBuff" : "KingmakerFlightFlyBuff";

        private string FlyBuffGuid => WithCallOfTheWild ? CotwFlyBuffGuid : FlightFlyBuffGuid;

        private string FlyAbilityGuid => WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid;

        /// <summary>
        /// What a trial archive holds about the flight (Codex R1-F3 of stage D): both flyers' saved carrier and positions, the
        /// main character's Fly effects with their own cast's caster, level and end time, the save's game time and the caster's
        /// Fly spellbook; and, for a reader, the same facts live in the same frame. The rule marks a record of this round.
        /// </summary>
        private void RecordFlyState(string archiveKey, string liveKey, byte[] archive)
        {
            trial["stateRule"] = SavedFlightState.Rule;
            trial["dRound"] = 4;
            trial[archiveKey] = SavedFlightState.Read(archive, flyer.UniqueId, FlyBuffGuid, FlyAbilityGuid, flyer.UniqueId, second?.UniqueId);
            if (liveKey == null) return;
            trial[liveKey] = SavedFlightState.Live(flyer, FlyBuffGuid, FlyAbilityGuid);
            // Right after the load: what the save left untouched (Codex R1-F3 of stage D, round 4), against the writer's record.
            trial["unrelatedAtLoad"] = UnrelatedState();
        }

        /// <summary>The roles' unrelated state now: the recipient, the Wings companion and the grounded Wizard (the third member).</summary>
        private JObject UnrelatedState()
        {
            UnitEntityData third = Game.Instance.Player.Party.FirstOrDefault(u => u != flyer && u != second && u.View != null);
            return SavedFlightState.Unrelated(FlyAbilityGuid, DiagnoseWings.Select(w => w[2]).ToArray(),
                Tuple.Create("recipient", flyer), Tuple.Create("companion", second), Tuple.Create("wizard", third));
        }

        private IEnumerator FlyPrepareWriter()
        {
            var site = new JObject();
            yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "TR2"), site);
            if (!(bool)site["loaded"]) throw new InvalidOperationException("Missing throne room.");
            if (!RetryTrial)
            {
                yield return WorldStart(second, AisleGoal + new Vector3(-.625f, 0, .375f), "companion");
                trial["secondTakeoff"] = product.TryTakeOff(second, 1.5f);
            }

            flyer.Commands.InterruptAll();
            LandIfHeld(flyer);
            TrialUnpause();
            flyer.Position = AisleHome;
            Select(flyer);
            yield return Seconds(0.8f);
            var cast = new JObject();
            trial["flyCast"] = cast;
            UnitEntityData wizard = null;
            if (!RetryTrial) StartDemoClip("a Wizard learns and prepares Fly and casts it on a companion without Wings");
            yield return CastFlyWithWizard(flyer, cast, w => wizard = w);
            // The Wizard stands aside (test setup), clear of the aisle the reader crosses under the chandelier and of the walk
            // back to its start: beside the aisle and behind the start.
            if (wizard != null)
            {
                wizard.Commands.InterruptAll();
                wizard.Position = AisleHome + new Vector3(-1.5f, 0, -1f);
                trial["wizardAt"] = NativeProbe.V(wizard.Position);
            }

            flyer.Position = AisleHome;
            Select(flyer);
            Focus(flyer);
            yield return Seconds(1f);
            RequireSave("spell cast", wizard != null && product.FlyEffects(flyer).Length == 1 && product.ActiveFlightSource(flyer) == FlyBuffName, cast);
            DemoCaption.Text = "the companion stays on the floor until the Fly command takes off: 0.5 m";
            trial["takeoff"] = product.ClickFlyCommand(flyer);
            yield return Frames(8);
            RequireSave("sourced takeoff", ((string)trial["takeoff"] ?? "").Contains("|TakeOff|") && product.FlyingOnSpell(flyer), trial["takeoff"]);
            yield return Seconds(1.5f);
            DemoCaption.Text = "climb to 2.5 m, then save (a Wings companion hovers at 1.5 m)";
            trial["climb"] = product.TrySetAltitude(flyer, 2.5f);
            yield return Seconds(2f);
            if (!RetryTrial) StopDemoClip("s13-demo-cast-and-takeoff");
        }

        /// <summary>The retry writer's descent: a save asked for while the spell's descent runs is refused before any slot.</summary>
        private IEnumerator DescentProbe()
        {
            var probe = new JObject();
            trial["descentProbe"] = probe;
            probe["shortened"] = ShortenEffect(FlyBuffOn(flyer), 0.5f);
            yield return WaitFor("the descent", 10, () => product.FlyDescending(flyer));
            yield return WaitFor("native save permission", 10, SaveAllowedNow);
            var info = Game.Instance.SaveManager.CreateNewSave("FLIGHT_S13_DESCENT");
            SaveBoundary.Probe(info);
            probe["heightAtRequest"] = product.OwnedAltitude(flyer);
            Game.Instance.SaveGame(info);
            probe["message"] = product.PlayerMessage;
            probe["stillDescending"] = product.FlyDescending(flyer);
            var descent = new JObject();
            probe["descent"] = descent;
            // The descent is already running (the spell ended before the save was asked for).
            yield return WatchDescent(flyer, descent, false, NoTrigger());
            SaveBoundary.Verify();
            // The refused save's own counts (Codex R1-F4 of stage D, round 4): no request and no slot prepared for it.
            probe["probes"] = SaveBoundary.Probes;
            probe["requests"] = SaveBoundary.Requests;
            probe["prepared"] = SaveBoundary.Prepared;
            RequireSave("descent save refused", SaveBoundary.Probes == 1 && SaveBoundary.Prepared == 0 && SaveBoundary.Requests == 0
                && ((string)probe["message"] ?? "").Contains("land before saving") && (bool)probe["stillDescending"]
                && (bool?)descent["grounded"] == true && ((string)descent["last"] ?? "").Contains("|Expired|"), probe);
            yield return Frames(6);
        }

        /// <summary>The cold reader's play for the Fly trials (in place of the Wings reader's play).</summary>
        private IEnumerator FlyLoadedPlay(float first)
        {
            TrialUnpause();
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            var effect = product?.FlyEffects(flyer) ?? new string[0];
            trial["effectAfterLoad"] = new JArray(effect);
            if (first > 0)
            {
                StartDemoClip("after the restart: resumed at 2.5 m on the same spell");
                yield return Seconds(1.5f);
                trial["lit"] = product.FlyCommandShown(flyer);
                RequireSave("command lit", ((string)trial["lit"] ?? "").EndsWith("|True") && product.FlyingOnSpell(flyer) && effect.Length == 1, trial["lit"]);
                Select(second);
                yield return Frames(4);
                Select(flyer);
                string refusal = product.TrySetAltitude(flyer, .5f);
                trial["heightChange"] = refusal;
                yield return Frames(8);
                var ready = Snapshot(flyer, .5f);
                trial["beforeTravel"] = ready;
                RequireSave("height accepted and settled", refusal == null && (bool)ready["ok"] && (long)ready["serial"] == (long)trial["first"]["serial"] && ReachedStep(flyer, .5f), ready);
                DemoCaption.Text = "descend to 0.5 m and fly under the chandelier";
                // The Wings companion hovers beside the aisle's goal: the goal is shifted as in the Sprint 12 pair trial, so the
                // walk keeps to the aisle under the chandelier instead of routing around the companion.
                yield return TravelAfterLoad(AisleGoal + new Vector3(.4f, 0, -.4f), .5f, "airMove");
                RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
                DemoCaption.Text = "climb at the far end";
                // Climb at the far end, as high as Flight allows there (4 m, else 3 m).
                string climb = product.TrySetAltitude(flyer, 4f);
                float top = 4f;
                if (climb != null) { trial["climb4"] = climb; top = 3f; climb = product.TrySetAltitude(flyer, top); }
                yield return Seconds(1.2f);
                trial["climb"] = climb;
                RequireSave("climbed", climb == null && ReachedStep(flyer, top), new JObject { ["top"] = top, ["refusal"] = climb });
                var descent = new JObject();
                trial["descent"] = descent;
                DemoCaption.Text = "the spell ends: drifting down at 60 ft per round, orders refused";
                descent["shortened"] = false;
                yield return WatchDescent(flyer, descent, true, Shorten(flyer, descent, 1f));
                DemoCaption.Text = "safely on the ground; the Wings companion is still flying";
                yield return Seconds(2f);
                StopDemoClip("s13-demo-resume-and-descent");
                var companion = Snapshot(second, 1.5f);
                trial["companionAfterDescent"] = companion;
                RequireSave("safe descent", TraceHeld(descent, "Expired"), descent);
                RequireSave("independent party", (bool)companion["ok"] && Unchanged((JObject)trial["companion"], companion), companion);
                Select(second);
                var otherLanding = Outcome(second, "land", trial, "otherLanding");
                yield return Frames(8);
                // FINAL r2 (20261231T090352Z, 090607Z): the companion was still landing from 1.5 m after the fixed 8 frames ("Already
                // landing"); the landing is awaited for at most 4 s more (the conditions are unchanged).
                yield return Until(4f, () => LandedState(second));
                trial["otherLanded"] = Snapshot(second, 0);
                RequireSave("companion landed", otherLanding != null && otherLanding.Accepted && (bool)trial["otherLanded"]["ok"] && product.OwnedCount == 0, trial["otherLanded"]);
                trial["unlit"] = product.FlyCommandShown(flyer);
                RequireSave("command gone", (string)trial["unlit"] == null && product.FlyEffects(flyer).Length == 0, trial["unlit"]);
            }
            else if (request.Scenario == "s13-air-return-read")
            {
                trial["shown"] = product.FlyCommandShown(flyer);
                trial["takeoff"] = product.ClickFlyCommand(flyer);
                yield return Seconds(1.2f);
                bool up = product.FlyingOnSpell(flyer) && ReachedStep(flyer, .5f);
                trial["land"] = product.ClickFlyCommand(flyer);
                yield return Seconds(1.5f);
                RequireSave("spell flight after return", effect.Length == 1 && ((string)trial["shown"] ?? "").Contains("|Fly|") && up && product.OwnedAltitude(flyer) == null, trial);
            }

            Vector3 to = Removal ? AisleWalk : request.Scenario == "s13-air-return-read" ? AisleHome : flyer.Position + Vector3.forward * -1.6f;
            yield return TravelAfterLoad(to, 0, "walk");
            RequireSave("walk away", (bool)trial["walk"]["ok"]);
            evidence.Shot("cold-walk");
            yield return Frames(6);
        }
    }
}
