using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 A3 (owner item 4), `s16-attack-open`: Acid Splash as the actual default attack (the game's auto-use ability) of
    /// an airborne Wings flyer, the pilot and destination controls on, turn-based combat. The enemy is clicked through the
    /// game's own unit click handler (never a manual cast): out of range the flyer approaches to legal range at its height and
    /// the real cast resolves once; in range on the next turn it casts without moving. Casts are counted from the rulebook.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string AcidSplashGuid = "0c852a2405dd9f14a8bbcfaf245ff823";

        // Pro review R25: the indoor attack scenario's cap cell alone, from a fresh load (`s16-attack-indoor-cap`).
        private bool attackIndoorCap;

        // Pro review R21: an enemy click whose approach is held for a passage pauses the game for 10 s inside the hold.
        private bool pauseNativeHold;

        private sealed class CastCounter : IGlobalRulebookHandler<RuleCastSpell>
        {
            public UnitEntityData Caster;
            public int Casts;
            public string Last;

            // The second freeze's review, finding 2: a cast attempt, its result and its spell and target kept apart. Intended
            // counts only a successful cast of Spell at Target (when both are set).
            public Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility Spell;
            public UnitEntityData Target;
            public int Attempts, Intended;

            public void OnEventAboutToTrigger(RuleCastSpell evt)
            {
                if (evt.Initiator == Caster) Attempts++;
            }

            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                if (evt.Initiator != Caster) return;
                Casts++;
                Last = evt.Spell?.Blueprint?.name + (evt.Success ? " success" : " failed") + " at " + (evt.SpellTarget?.Unit?.CharacterName ?? "a point");
                if (evt.Success && Spell != null && Target != null && evt.Spell?.Blueprint == Spell && evt.SpellTarget?.Unit == Target) Intended++;
            }
        }

        private IEnumerator PlaytestAttack(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's unit click handler on an enemy, auto-use Acid Splash", ["pilot"] = true, ["destinations"] = true };
            stages.Add(new JObject { ["label"] = "attack", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("attack", () =>
            {
                EventBus.Unsubscribe(counter);
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                try { a.AutoUseAbility = null; } catch (Exception) { }
            }));
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("attack setup: the flight source", false, record); yield break; }
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            record["autoUse"] = a.AutoUseAbility?.Blueprint?.name;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(.5f);
            record["pilotSwitch"] = product.SetPilot(true);
            product.SetDestinationControls(true);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 8f);
            if (enemy == null) { Check("attack setup: native opponent", false, record); yield break; }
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
            // Combat starts only near the enemy: on the flyer's turn it is moved out of Acid Splash's range (test setup).
            Vector3 away = home + right * 16f;
            if (Physics.Raycast(away + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) away = floor.point;
            enemy.Position = away;
            yield return Seconds(.5f);
            float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
            record["approachRadius"] = range;
            record["startDistance"] = a.DistanceTo(enemy);
            record["setupState"] = new JObject { ["turnBased"] = TurnBasedReady(), ["actor"] = turn?.Unit?.CharacterName, ["height"] = product.OwnedAltitude(a),
                ["available"] = a.GetAvailableAutoUseAbility()?.Blueprint?.name, ["canTarget"] = a.AutoUseAbility?.CanTarget(new Kingmaker.Utility.TargetWrapper(enemy)),
                ["unavailable"] = a.AutoUseAbility?.IsAvailable };
            bool ready = TurnBasedReady() && turn?.Unit == a && ReachedStep(a, .5f) && a.AutoUseAbility != null
                && a.GetAvailableAutoUseAbility() != null && a.DistanceTo(enemy) > range + .5f;
            Check("attack setup: an airborne flyer with Acid Splash as its default attack, the enemy out of range", ready, record);
            if (!ready) yield break;

            var far = new JObject { ["case"] = "out of range" };
            record["far"] = far;
            yield return PlaytestEnemyClick(a, enemy, turn, counter, far);
            bool approached = (int)far["casts"] == 1 && (float)far["moved"] > 1f && (float)far["finalDistance"] <= range + .25f
                && Math.Abs(((float?)far["height"] ?? -1f) - .5f) < .02f && !((string)far["message"] ?? "").Contains("cannot");
            Check("attack approach: an out-of-range enemy click approaches to legal range at the flyer's height and casts once", approached, far);
            if (!approached && ReferenceEquals(turn, CurrentTurn))
            {
                // Diagnostic (recorded, not a check): a plain native move toward the enemy for the airborne flyer, as Flight
                // would issue it (its own command, so the pilot does not refuse it).
                var probe = new JObject();
                record["probeMove"] = probe;
                Vector3 toward = enemy.Position - a.Position;
                toward.y = 0f;
                Vector3 goal = ObstacleAnalyzer.GetNearestNode(enemy.Position - toward.normalized * (range - .8f)).clampedPosition;
                Vector3 from = a.Position;
                probe["goal"] = goal.ToString("F2");
                probe["result"] = product.Optional("ProbeMoveFor") == null ? "no product probe" : "";
                // The pilot refuses a native move of the game's for the acting flyer; the probe runs with it off.
                product.SetPilot(false);
                var move = new UnitMoveTo(goal, .3f) { CreatedByPlayer = true };
                a.Commands.Run(move);
                for (float w = 0f; w < 8f && !move.IsFinished; w += .1f) yield return Seconds(.1f);
                product.SetPilot(true);
                probe["moved"] = (a.Position - from).To2D().magnitude;
                probe["distanceAfter"] = a.DistanceTo(enemy);
                probe["finished"] = move.IsFinished;
                probe["moveResult"] = move.Result.ToString();
                probe["message"] = product.PlayerMessage;
                probe["events"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(6).Reverse().Cast<object>().ToArray());
            }

            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            Select(a);
            yield return Seconds(.5f);
            var near = new JObject { ["case"] = "in range" };
            record["near"] = near;
            if (next != null && next.Unit == a) yield return PlaytestEnemyClick(a, enemy, next, counter, near);
            bool inRange = next != null && (int?)near["casts"] == 1 && ((float?)near["moved"] ?? 1f) < .1f;
            Check("attack in range: an enemy click in range casts once without moving", inRange, near);
            evidence.WriteJson("attack", record);
        }

        private IEnumerator PlaytestEnemyClick(UnitEntityData a, UnitEntityData enemy, TurnController turn, CastCounter counter, JObject row,
            bool playerPointer = false)
        {
            int casts = counter.Casts;
            Vector3 start = a.Position;
            float speed = a.CurrentSpeedMps;
            float before = turn.GetRemainingTime();
            bool standard = a.HasStandardAction();
            row["standardBefore"] = standard;
            int stale = (int?)product.Optional("StaleApproachPathsCleared") ?? 0;
            bool clicked;
            if (playerPointer)
            {
                // R2-F6: the player's click through the game's own pointer where its hit test finds the enemy; otherwise the unit
                // handler's click, labelled as a control.
                var tries = new JArray();
                row["pointerTries"] = tries;
                if (!UnitUnderPointer(enemy, out Vector2 at, tries))
                {
                    Focus(enemy);
                    yield return Seconds(.4f);
                }
                bool under = UnitUnderPointer(enemy, out at, tries);
                row["targetUnderPointer"] = under;
                row["click"] = under ? "player" : "unit handler (control): the enemy not under the game's pointer";
                if (under) yield return PlayerClickAt(at, .4f, row);
                clicked = under || Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            }
            else clicked = Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            row["clicked"] = clicked;
            yield return Frames(2);
            row["command"] = a.Commands.Standard?.GetType().Name ?? a.Commands.Move?.GetType().Name;
            // Who the command is for, and where everyone stands (the spell's Wizard included).
            var standardCommand = a.Commands.Standard;
            row["commandTarget"] = standardCommand?.Target?.Unit?.CharacterName ?? (standardCommand?.Target != null ? "point " + standardCommand.Target.Point : null);
            row["commandAbility"] = (standardCommand as UnitUseAbility)?.Spell?.Blueprint?.name;
            row["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName).Cast<object>().ToArray());
            row["positions"] = new JObject { ["flyer"] = a.Position.ToString("F2"), ["enemy"] = enemy.Position.ToString("F2"),
                ["wizard"] = playtestWizard?.Position.ToString("F2") };
            var path = new JArray();
            float end = Time.realtimeSinceStartup + 12f;
            int holds = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0);
            bool paused = false;
            while (Time.realtimeSinceStartup < end && counter.Casts == casts && ReferenceEquals(turn, CurrentTurn))
            {
                yield return null;
                // Pro review R21: where the game's approach is held for a passage's descent or landing, a 10 s pause inside the
                // hold (its deadline runs on game time, so the approach goes on after it).
                if (pauseNativeHold && !paused && ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0) > holds)
                {
                    paused = true;
                    Game.Instance.IsPaused = true;
                    yield return SecondsRealtime(10f);
                    Game.Instance.IsPaused = false;
                    end = Time.realtimeSinceStartup + 12f;
                    row["pausedHold"] = true;
                }
                if (Time.frameCount % 5 == 0) path.Add(new JArray(Math.Round(a.DistanceTo(enemy), 3), Math.Round(product.OwnedAltitude(a) ?? -1f, 3)));
                if (a.Commands.Empty && Time.realtimeSinceStartup > end - 9f) break;
            }
            yield return Seconds(1.5f);
            row["path"] = path;
            row["endPosition"] = a.Position.ToString("F2");
            row["wizardEnd"] = playtestWizard?.Position.ToString("F2");
            row["casts"] = counter.Casts - casts;
            row["lastCast"] = counter.Last;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["finalDistance"] = a.DistanceTo(enemy);
            row["height"] = product.OwnedAltitude(a);
            row["spentMove"] = (before - turn.GetRemainingTime()) * speed;
            row["standardAfter"] = a.HasStandardAction();
            row["stalePathsCleared"] = ((int?)product.Optional("StaleApproachPathsCleared") ?? 0) - stale;
            row["message"] = product.PlayerMessage;
            // How the click's command ended, and whatever replaced or stopped it.
            row["commandsAfter"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(" + c.Result + ")" : "")).Cast<object>().ToArray());
            row["superseded"] = product.AimLastSuperseded;
            row["landed"] = !product.OwnedAltitude(a).HasValue;
            row["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            row["floorStop"] = product.PlayerMessage;
            row["stalePathsCleared"] = (int?)product.Optional("StaleApproachPathsCleared");
            row["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
        }
    }
}
