using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Pro F1 (2026-12-28), `s18-walk-owner-open`: which of the game's own walks Flight holds as the player's when a later
    /// Ctrl return replaces it, with the pilot and destination controls off and a Wings flyer on its own turn:
    /// <list type="bullet">
    /// <item>A second plain ground click B while walk A is under way: whether the game makes B the running move (recorded by
    /// identity) and, before the return, which walk Flight tracks; then the return in time and late.</item>
    /// <item>At Vordakai's arch, a walk north from 2.5 m held for Flight's descent before the arch (a lower hover fits, the
    /// flyer stays airborne) and going on low: which walk Flight tracks after the descent; then the return in time and late.</item>
    /// </list>
    /// The returns are the native samples' own (delayed route answers, the hold sampled every frame, the commit event).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // The walk Flight tracks as the player's (its private record, read by reflection: the same on the product before and
        // after Pro F1): the move's identity and whether it still counts as current, or "none".
        private string TrackedWalk()
        {
            try
            {
                var aimType = product.Assembly.GetType("KingmakerFlight.Native.FlightAim");
                // A field before Pro F1's fix, a property over Core.WalkOwnership after it.
                const BindingFlags anyStatic = BindingFlags.Static | BindingFlags.NonPublic, anyInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                object walk = aimType.GetField("nativeWalk", anyStatic)?.GetValue(null) ?? aimType.GetProperty("nativeWalk", anyStatic)?.GetValue(null, null);
                if (walk == null) return "none";
                object move = walk.GetType().GetField("Move", anyInstance)?.GetValue(walk) ?? walk.GetType().GetProperty("Move", anyInstance)?.GetValue(walk, null);
                bool current = (bool)walk.GetType().GetProperty("Current", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(walk, null);
                return CommandId(move) + (current ? " current" : " not current");
            }
            catch (Exception exception) { return "unread: " + exception.GetType().Name; }
        }

        private IEnumerator WalkOwner(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's pointer for plain clicks, injected Ctrl motion and resolved returns with delayed route answers",
                ["pilot"] = false, ["destinations"] = false };
            stages.Add(new JObject { ["label"] = "walk-owner", ["record"] = record });
            bool initial = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("walk owner", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initial);
            }));
            record["pilotSwitch"] = product.SetPilot(false);
            product.SetDestinationControls(false);
            yield return WithSourceWatch(WalkOwnerSecond(a, b, record), a, b);
            // Blocked after two attempts (s18-p1a: the arch's fight never began; s18-p1b: the turn had left the flyer by the
            // walk's click): not run again; both samples listed as not shown. Its rule is covered by NativeWalkOwnershipTests.
            var blocked = new JObject { ["blocked"] = "s18-p1a 20261228T210623Z, 211234Z; s18-p1b 20261228T212529Z, 212754Z" };
            record["descent"] = blocked;
            foreach (string sample in new[] { "inTime", "late" })
            {
                blocked[sample + "Setup"] = new JObject { ["ready"] = false };
                CheckWhen(false, "a fight at Vordakai's arch reaching the flyer's own turn at 2.5 m by the walk's click (blocked after two attempts)",
                    "direct reversal: descent " + sample, () => false, blocked);
            }
            evidence.WriteJson("walk-owner", record);
        }

        // Part 1: the second plain click, in the opening area.
        private IEnumerator WalkOwnerSecond(UnitEntityData a, UnitEntityData b, JObject record)
        {
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Unarmour(a, record);
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            Vector3 home = GroundOf(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + Vector3.Cross(Vector3.up, AwayFromCamera(a)).normalized * 8f);
            if (enemy == null) { Check("walk owner setup: native opponent", false, record); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            Select(a);
            yield return Seconds(.5f);
            ObserveRouteCallbacks();
            record["delayInstalled"] = InstallRouteAnswerDelay();
            bool ready = TurnBasedReady() && turn?.Unit == a && ReferenceEquals(CurrentTurn, turn) && !product.PilotEnabled
                && !product.DestinationControls && LandedState(a) && (bool)record["delayInstalled"];
            Check("walk owner setup: a grounded Wings flyer on its own turn, the pilot and destination controls off, route answers delayable", ready, record);
            if (!ready) yield break;
            var input = new DestinationSample { Ground = home, Y = Screen.height * .35f };
            StartInjector();
            AimInjector.Destination = input;
            yield return Frames(5);
            var samples = new JObject();
            record["second"] = samples;
            foreach (string sample in new[] { "inTime", "late" })
            {
                if (sample != "inTime")
                {
                    var prior = CurrentTurn;
                    if (prior?.Unit != a || !LandedState(a)) break;
                    yield return EndTurn(prior);
                    TurnController next = null;
                    yield return FlyerTurn(a, prior, t => next = t);
                    if (next == null) break;
                    turn = next;
                }
                yield return ReverseTurn(a, turn, input, false, false, samples, sample, "second");
            }
            AimInjector.Destination = null;
            yield return EndCombatHere(enemy);
        }

        // Part 2: the automatic descent at Vordakai's arch, each sample in a fight of its own begun at 2.5 m (s18-p1a, s18-p1b; not
        // called while blocked).
        private IEnumerator WalkOwnerDescent(UnitEntityData a, UnitEntityData b, JObject record)
        {
            var samples = new JObject();
            record["descent"] = samples;
            var site = CeilingPoints.All.Single(p => p.Id == "VT2");
            var visit = new JObject();
            samples["site"] = visit;
            yield return VisitPoint(site, visit);
            if (!(bool)visit["loaded"]) { Check("walk owner descent setup: Vordakai's arch loaded", false, visit); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            StartInjector();
            ObserveRouteCallbacks();
            visit["delayInstalled"] = InstallRouteAnswerDelay();
            foreach (string sample in new[] { "inTime", "late" })
            {
                var setup = new JObject();
                samples[sample + "Setup"] = setup;
                yield return WorldStart(a, South, "walk-owner-" + sample);
                Unarmour(a, setup);
                var launch = Outcome(a, "ascend");
                yield return Frames(12);
                setup["climb"] = product.TrySetAltitude(a, 2.5f);
                yield return Seconds(2.5f);
                setup["height"] = product.OwnedAltitude(a);
                // s18-p1a (20261228T210623Z, 211234Z): spawned 7 m past North, 12 m from the flyer beyond the arch, the fight never
                // began (not in combat for 45 s). Now 6 m behind the start, clear of the walk north (s16-indoor's arch fight began
                // with its enemy 7 m from the flyer).
                UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, South + (South - North).normalized * 6f);
                setup["enemyDistance"] = enemy == null ? (JToken)null : Math.Round((enemy.Position - a.Position).To2D().magnitude, 3);
                TurnController turn = null;
                if (enemy != null && launch?.Accepted == true)
                {
                    enemy.IsBrainActive = false;
                    RaiseHitPoints(enemy);
                    RaiseHitPoints(a);
                    EnableTurnBased();
                    StartCombat(enemy, a);
                    var wait = new JArray();
                    setup["combat"] = wait;
                    yield return WaitForTurnBased(45f, wait);
                    for (int round = 0; round < 4 && turn?.Unit != a; round++)
                        yield return FlyerTurn(a, turn, found => turn = found);
                    Select(a);
                    Focus(a);
                    yield return Seconds(.5f);
                }
                bool ready = turn?.Unit == a && ReferenceEquals(CurrentTurn, turn) && (product.OwnedAltitude(a) ?? 0f) >= 2.3f
                    && !product.PilotEnabled && (bool)visit["delayInstalled"];
                setup["ready"] = ready;
                // Not reached, the sample is listed as not shown; reached, its return is judged by the native sample's own check.
                if (!ready) CheckWhen(false, "the flyer at 2.5 m south of the arch on its own turn, the pilot off, route answers delayable",
                    "direct reversal: descent " + sample, () => false, setup);
                if (ready)
                {
                    var input = new DestinationSample { Ground = South, Y = Screen.height * .35f };
                    AimInjector.Destination = input;
                    yield return Frames(5);
                    yield return ReverseTurn(a, turn, input, false, false, samples, sample, "descent");
                    AimInjector.Destination = null;
                }
                if (enemy != null) yield return EndCombatHere(enemy);
            }
        }
    }
}
