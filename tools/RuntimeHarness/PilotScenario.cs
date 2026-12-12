using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07-D native qualification ("s07-pilot", run as "s07-pilot-open"): the pilot switch as the mod manager's option
    /// sets it, and play with the pilot off.
    /// <list type="bullet">
    /// <item>A fresh profile loads with the pilot off and the option unsaved.</item>
    /// <item>Out of combat with everyone on the ground the option turns the pilot on and off and records the choice;
    /// with a flyer airborne, and in combat, it is refused with its reason and changes nothing.</item>
    /// <item>With the pilot off, in native turn-based combat on the flyer's turn, flight is as in 0.1.2: a climb key
    /// climbs at the first press for one metre per metre, an order at a right angle to the last costs its route and needs
    /// no check, and no die is rolled for flight.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Pilot(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "pilot", ["pilot"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landPilotParticipants", () => LandIfHeld(a, b)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilotOptionOff", () => { LandIfHeld(a, b); product.PilotOption(false); }));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);

            var option = new JObject
            {
                ["atLoad"] = product.PilotEnabled, ["savedAtLoad"] = product.PilotOptionSaved,
            };
            record["option"] = option;
            option["on"] = product.PilotOption(true) ?? "ok";
            option["onEnabled"] = product.PilotEnabled;
            option["onSaved"] = product.PilotOptionSaved;
            option["onInFile"] = product.PilotOptionInFile;
            option["off"] = product.PilotOption(false) ?? "ok";
            option["offEnabled"] = product.PilotEnabled;
            option["offSaved"] = product.PilotOptionSaved;
            option["offInFile"] = product.PilotOptionInFile;
            Check("pilot option: a fresh profile loads with the pilot off; out of combat with everyone on the ground the mod manager's option turns it on and off and saves the choice (written to the settings file each time)",
                !(bool)option["atLoad"] && !(bool)option["savedAtLoad"] && (string)option["on"] == "ok" && (bool)option["onEnabled"] && (bool)option["onSaved"]
                    && (string)option["off"] == "ok" && !(bool)option["offEnabled"] && !(bool)option["offSaved"]
                    && (bool?)option["onInFile"] == true && (bool?)option["offInFile"] == false, option);

            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            option["airborne"] = product.PilotOption(true);
            option["airborneEnabled"] = product.PilotEnabled;
            option["airborneSaved"] = product.PilotOptionSaved;
            Check("pilot option: with a flyer airborne the option is refused (land everyone first) and nothing changes",
                ((string)option["airborne"] ?? "").Contains("land everyone first") && !(bool)option["airborneEnabled"] && !(bool)option["airborneSaved"], option);

            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            int injectedBefore = product.AimInjectedFrames, gameFramesBefore = product.AimGameFrames;
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 6f);
            const string setupName = "pilot setup: native turn-based combat on A's turn, A at 3.0 m on its Red Wings, the pilot off";
            if (enemy == null || takeoff == null || !takeoff.Accepted || !ClimbedToStageAltitude(setup))
            {
                Check(setupName, false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 3 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady && !product.PilotEnabled, record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            option["inCombat"] = product.PilotOption(true);
            option["inCombatEnabled"] = product.PilotEnabled;
            Check("pilot option: in combat the option is refused (out of combat only) and nothing changes",
                ((string)option["inCombat"] ?? "").Contains("out of combat") && !(bool)option["inCombatEnabled"] && !product.PilotOptionSaved, option);

            // Pilot off: 0.1.2's rules.
            var off = new JObject();
            record["pilotOff"] = off;
            int[] counts0 = product.PilotCheckCounts;
            float speed = a.CurrentSpeedMps;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.3f);
            float h0 = product.OwnedAltitude(a) ?? 0f, r0 = turn.GetRemainingTime() * speed;
            CommandOutcome up = Outcome(a, "ascend", off, "climbKey");
            yield return Seconds(0.7f);
            off["climbSpentMetres"] = r0 - turn.GetRemainingTime() * speed;
            off["climbRiseMetres"] = (product.OwnedAltitude(a) ?? 0f) - h0;
            Check("pilot off: a climb key climbs at the first press, for one metre of movement per metre, with no check",
                up != null && up.Accepted && (float)off["climbRiseMetres"] > 0.9f && Math.Abs((float)off["climbSpentMetres"] - (float)off["climbRiseMetres"]) < 0.01f, off);

            JObject first = new JObject { ["name"] = "forward" };
            off["forward"] = first;
            yield return CheckedOrder(a, turn, Node(GroundOf(a) + forward * 3f), first, null);
            off["forwardArrived"] = (bool?)first["atPoint"] == true && (int?)first["committed"] == 1;
            JObject square = new JObject { ["name"] = "rightAngle" };
            off["rightAngle"] = square;
            yield return CheckedOrder(a, turn, Node(GroundOf(a) + right * 3f), square, null);
            off["pilotParts"] = product.AimPilotParts == null ? null : new JArray(product.AimPilotParts.Cast<object>().ToArray());
            int[] counts1 = product.PilotCheckCounts;
            off["rolled"] = counts1[0] - counts0[0];
            off["travel"] = product.TravelOf(a) == null ? null : new JArray(product.TravelOf(a).Cast<object>().ToArray());
            off["turnNote"] = product.PilotTurnNote(a);
            Check("pilot off: an order at a right angle to the last costs its route (no turn charge), shows no Fly check, is carried out, and no die is rolled for flight; nothing is tracked and the panel shows no pilot note",
                (bool)off["forwardArrived"] && (int?)square["committed"] == 1 && (bool?)square["atPoint"] == true && (float)square["spentMetres"] >= 0.9f * ((float?)square["probe"]["routeMetres"] ?? 99f) && ((string)square["label"] ?? "").IndexOf("Fly check", StringComparison.Ordinal) < 0
                    && ((string)square["label"] ?? "").IndexOf("sharp", StringComparison.Ordinal) < 0 && (int)off["rolled"] == 0 && (off["travel"] == null || off["travel"].Type == JTokenType.Null) && string.IsNullOrEmpty((string)off["turnNote"])
                    && (float)square["spentMetres"] <= (float)square["displayedTotalMetres"] + 0.1f && Math.Abs((float)square["displayedTotalMetres"] - ((float?)square["probe"]["routeMetres"] ?? 0f)) < 0.001f, off);

            // A turn with no flight at all (which under the pilot would need a hover check): ended, no check, still aloft.
            yield return EndTurn(turn);
            TurnController still = null;
            yield return FlyerTurn(a, turn, t => still = t);
            off["stationaryTurnFound"] = still != null && still.Unit == a;
            int[] e0 = product.PilotCheckCounts;
            Vector3 stillFrom = a.Position;
            if (still != null && still.Unit == a)
            {
                yield return Seconds(0.5f);
                yield return EndTurn(still);
                yield return Seconds(0.7f);
            }

            off["stationaryTurnEnded"] = still != null && still.Status == TurnController.TurnStatus.Ended;
            off["stationaryMovedMetres"] = (a.Position - stillFrom).To2D().magnitude;
            off["endOfTurnChecks"] = product.PilotCheckCounts[3] - e0[3];
            off["rolledAtEnd"] = product.PilotCheckCounts[0] - e0[0];
            Check("pilot off: the flyer's turn ends with no check and it stays aloft, also a turn with no flight at all (a hover check under the pilot)",
                (bool)off["stationaryTurnFound"] && (bool)off["stationaryTurnEnded"] && (float)off["stationaryMovedMetres"] < 0.05f
                    && (int)off["endOfTurnChecks"] == 0 && (int)off["rolledAtEnd"] == 0 && product.OwnedAltitude(a).HasValue, off);
            Check("pilot: every gesture frame was an injected read of the product's own input",
                product.AimInjectedFrames - injectedBefore > 10 && product.AimGameFrames - gameFramesBefore == 0, record);
        }
    }
}
