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
    internal sealed partial class ElevationScenario
    {
        private bool FlyTrial => request.Scenario.StartsWith("s13-air-", StringComparison.Ordinal);

        private bool RetryTrial => request.Scenario == "s13-air-retry-write";

        private string FlyBuffName => WithCallOfTheWild ? "FlyBuff" : "KingmakerFlightFlyBuff";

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
            Game.Instance.IsPaused = false;
            flyer.Position = AisleHome;
            Select(flyer);
            yield return Seconds(0.8f);
            var cast = new JObject();
            trial["flyCast"] = cast;
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(flyer, cast, w => wizard = w);
            flyer.Position = AisleHome;
            Select(flyer);
            Focus(flyer);
            yield return Seconds(1f);
            RequireSave("spell cast", wizard != null && product.FlyEffects(flyer).Length == 1 && product.ActiveFlightSource(flyer) == FlyBuffName, cast);
            trial["takeoff"] = product.ClickFlyCommand(flyer);
            yield return Frames(8);
            RequireSave("sourced takeoff", ((string)trial["takeoff"] ?? "").Contains("|TakeOff|") && product.FlyingOnSpell(flyer), trial["takeoff"]);
            trial["climb"] = product.TrySetAltitude(flyer, 2.5f);
            yield return Seconds(.6f);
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
            yield return WatchDescent(flyer, descent, false);
            SaveBoundary.Verify();
            RequireSave("descent save refused", SaveBoundary.Probes == 1 && SaveBoundary.Prepared == 0 && SaveBoundary.Requests == 0
                && ((string)probe["message"] ?? "").Contains("land before saving") && (bool)probe["stillDescending"]
                && (bool?)descent["grounded"] == true && ((string)descent["last"] ?? "").Contains("|Expired|"), probe);
            yield return Frames(6);
        }

        /// <summary>The cold reader's play for the Fly trials (in place of the Wings reader's play).</summary>
        private IEnumerator FlyLoadedPlay(float first)
        {
            Game.Instance.IsPaused = false;
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            var effect = product?.FlyEffects(flyer) ?? new string[0];
            trial["effectAfterLoad"] = new JArray(effect);
            if (first > 0)
            {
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
                yield return TravelAfterLoad(AisleGoal, .5f, "airMove");
                RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
                // Climb at the far end, as high as Flight allows there (4 m, else 3 m).
                string climb = product.TrySetAltitude(flyer, 4f);
                float top = 4f;
                if (climb != null) { trial["climb4"] = climb; top = 3f; climb = product.TrySetAltitude(flyer, top); }
                yield return Seconds(1.2f);
                trial["climb"] = climb;
                RequireSave("climbed", climb == null && ReachedStep(flyer, top), new JObject { ["top"] = top, ["refusal"] = climb });
                var descent = new JObject();
                trial["descent"] = descent;
                descent["shortened"] = ShortenEffect(FlyBuffOn(flyer), 1f);
                yield return WatchDescent(flyer, descent, true);
                var companion = Snapshot(second, 1.5f);
                trial["companionAfterDescent"] = companion;
                RequireSave("safe descent", DescentHeld(descent, "Expired", true), descent);
                RequireSave("independent party", (bool)companion["ok"] && Unchanged((JObject)trial["companion"], companion), companion);
                Select(second);
                var otherLanding = Outcome(second, "land", trial, "otherLanding");
                yield return Frames(8);
                trial["otherLanded"] = Snapshot(second, 0);
                RequireSave("companion landed", otherLanding != null && otherLanding.Accepted && (bool)trial["otherLanded"]["ok"] && product.OwnedCount == 0, trial["otherLanded"]);
                trial["unlit"] = product.FlyCommandShown(flyer);
                RequireSave("command gone", trial["unlit"].Type == JTokenType.Null && product.FlyEffects(flyer).Length == 0, trial["unlit"]);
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
