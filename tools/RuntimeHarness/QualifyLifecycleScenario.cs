using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.Enums.Damage;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 (S17-1), `s17-lifecycle`: the events that end, or must not end, a planned course, each once in game. In the
    /// tavern, out of combat, with destination controls on and a Wings flyer: the owner's pictured course (beside the low
    /// inner doorway at 0.5 m, an order into the back room: a short flight, a landing, a walk through). Each cell starts the
    /// course afresh, fires one event in a named stage and records what the course and the character did after it.
    /// Kept by design: a selection change and a pause (the walk goes on; nothing moves while paused), the Wings turned off
    /// after the landing has begun (the rest is a ground walk). Ended: combat starting (the walk stops), Flight disabled
    /// (every move Flight issued stops), the character falling unconscious (no walk is ordered again).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator QualifyLifecycle(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected pointer and floor point, resolved game ground click", ["destinations"] = true };
            stages.Add(new JObject { ["label"] = "lifecycle", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("lifecycle", () =>
            {
                AimInjector.Destination = null;
                Game.Instance.IsPaused = false;
                if (!product.Active) product.SetEnabled(true);
                a.Descriptor.Damage = 0;
                LandIfHeld(a, b);
                product.SetDestinationControls(initialDestinations);
            }));
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("lifecycle setup: tavern loaded", false, record); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backRoom = Floor("TV2"), common = Floor("TV1");
            product.SetDestinationControls(true);
            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            RaiseHitPoints(a);

            // The pictured start: the nearest point beside the doorway where a takeoff fits.
            float? fromDoorway = null;
            foreach (float d in new[] { .8f, 1.2f, 1.6f, 2f, 2.5f })
            {
                Vector3 outside = doorway + (doorSide - doorway).normalized * d;
                if (Beneath(outside, doorway.y, out RaycastHit outsideHit)) outside = outsideHit.point;
                yield return WorldStart(a, outside, "lifecycle");
                Outcome(a, "ascend");
                yield return Seconds(1.5f);
                if (product.OwnedAltitude(a).HasValue) { fromDoorway = d; break; }
            }
            record["fromDoorway"] = fromDoorway;
            Check("lifecycle setup: a Wings flyer at 0.5 m beside the tavern's low doorway, destination controls on", fromDoorway.HasValue, record);
            if (!fromDoorway.HasValue) yield break;
            Vector3 start = doorway + (doorSide - doorway).normalized * fromDoorway.Value;
            if (Beneath(start, doorway.y, out RaycastHit startHit)) start = startHit.point;

            // One cell: the course afresh, the event in the named stage, then what followed.
            IEnumerator Cell(string name, string atStep, Func<IEnumerator> fire, float watchSeconds, JObject row, Action prepare = null)
            {
                record[name] = row;
                Game.Instance.IsPaused = false;
                if (!product.Active) { product.SetEnabled(true); yield return Seconds(1f); }
                yield return WorldStart(a, start, "lifecycle " + name);
                Outcome(a, "ascend", row, "takeoff");
                yield return Seconds(1.5f);
                // R2a: what the cell needs at the start, after the world start moved the character (cell 7's fight).
                if (prepare != null)
                {
                    prepare();
                    yield return Seconds(1f);
                    row["inCombatAtCourse"] = Game.Instance.Player.IsInCombat;
                }
                Select(a);
                Game.Instance.UI.SelectionManager.UnselectUnit(b);
                Focus(a);
                yield return Seconds(.3f);
                Vector3 goal = backRoom;
                goal.y = FloorAt(goal, GroundOf(a).y);
                Vector3 screen = Game.GetCamera().WorldToScreenPoint(goal);
                input.Ui = false;
                input.Ground = goal;
                input.X = screen.x;
                input.Y = screen.y;
                yield return Seconds(.8f);
                int dropped = (int?)product.Optional("CoursesDropped") ?? 0;
                int completed = (int?)product.Optional("CoursesCompleted") ?? 0;
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, goal, 0, false, false);
                for (float w = 0f; w < 10f && (string)product.Optional("CourseStepNow") != atStep; w += .05f)
                    yield return Seconds(.05f);
                row["stepAtEvent"] = (string)product.Optional("CourseStepNow");
                // In the walk: a metre into it, so the event meets a walk under way.
                if (atStep == "walking")
                {
                    Vector3 walkFrom = a.Position;
                    for (float w = 0f; w < 4f && (a.Position - walkFrom).To2D().magnitude < 1f; w += .05f) yield return Seconds(.05f);
                }
                // R2-F10: the stage again as the event fires (the walk's metre can take up to 4 s after the stage was reached).
                row["stepAtFire"] = (string)product.Optional("CourseStepNow");
                Vector3 at = a.Position;
                row["at"] = new JArray(at.x, at.z);
                yield return fire();
                // The game needs a moment to act on the event (the walk's interrupt, a combat mode settling).
                yield return Seconds(1.5f);
                Vector3 settled = a.Position;
                row["movedInSettle"] = (settled - at).To2D().magnitude;
                yield return Seconds(watchSeconds);
                row["movedAfter"] = (a.Position - settled).To2D().magnitude;
                row["droppedDelta"] = ((int?)product.Optional("CoursesDropped") ?? 0) - dropped;
                row["completedDelta"] = ((int?)product.Optional("CoursesCompleted") ?? 0) - completed;
                row["stage"] = (string)product.Optional("LandWalkStage");
                row["stepNow"] = (string)product.Optional("CourseStepNow");
                row["walkResult"] = (string)product.Optional("LastWalkResult");
                row["airborne"] = product.OwnedAltitude(a).HasValue;
                row["legs"] = product.AimLegCount;
                row["message"] = product.PlayerMessage;
                row["commands"] = new JArray(a.Commands.Raw.Where(c => c != null && !c.IsFinished).Select(c => c.GetType().Name).Cast<object>().ToArray());
            }

            // 1 · A selection change during the walk: the walk goes on.
            var selection = new JObject();
            yield return Cell("selection", "walking", () => SelectOther(a, b), 3f, selection);
            Check("lifecycle selection: a selection change during the course's walk leaves the walk going",
                (string)selection["stepAtEvent"] == "walking" && (float)selection["movedInSettle"] + (float)selection["movedAfter"] > 1.5f, selection);

            // 2 · A pause during the walk: nothing moves while paused, the walk goes on after.
            var pause = new JObject();
            yield return Cell("pause", "walking", () => PauseFor(3f, pause, a), 3f, pause);
            Check("lifecycle pause: a pause during the course's walk moves nothing while paused, and the walk goes on after it",
                (string)pause["stepAtEvent"] == "walking" && ((float?)pause["movedWhilePaused"] ?? 9f) < .05f
                && (float)pause["movedInSettle"] + (float)pause["movedAfter"] > 1f, pause);

            // 3 · The Wings turned off once the landing has begun: the rest is a ground walk.
            var wingsOff = new JObject();
            Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility wings = null;
            yield return Cell("wingsOff", "landing", () => WingsOff(a, w => wings = w), 4f, wingsOff);
            if (wings != null) wings.IsOn = true;
            Check("lifecycle wings off: the Wings turned off during the course's landing: she lands and walks on through the passage",
                (string)wingsOff["stepAtEvent"] == "landing" && !(bool)wingsOff["airborne"]
                && (float)wingsOff["movedInSettle"] + (float)wingsOff["movedAfter"] > 2f, wingsOff);

            // 4 · Combat starts during the walk: the course ends and its walk stops.
            var combat = new JObject();
            UnitEntityData enemy = null;
            yield return Cell("combat", "walking", () => StartFight(a, common, combat, e => enemy = e), 3f, combat);
            Check("lifecycle combat: combat starting during the course's walk ends the course and stops its walk",
                (string)combat["stepAtEvent"] == "walking" && (int)combat["droppedDelta"] == 1 && (float)combat["movedAfter"] < .3f, combat);
            if (enemy != null) yield return EndCombatHere(enemy);

            // 5 · Flight disabled during the walk: every move Flight issued stops; enabled again, Flight is back.
            var disable = new JObject();
            yield return Cell("disable", "walking", () => ToggleFlight(disable), 3f, disable);
            product.SetEnabled(true);
            yield return Seconds(1f);
            disable["activeAfter"] = product.Active;
            Check("lifecycle disable: Flight disabled during the course's walk stops it; enabled again, Flight is active",
                (string)disable["stepAtEvent"] == "walking" && (float)disable["movedAfter"] < .3f && (bool)disable["activeAfter"], disable);

            // 6 · The character falls unconscious during the walk: the walk is not ordered again (last: she is healed after).
            var down = new JObject();
            yield return Cell("unconscious", "walking", () => KnockOut(a, down), 3f, down);
            a.Descriptor.Damage = 0;
            yield return Seconds(1f);
            down["recovered"] = !a.Descriptor.State.IsDead && a.Descriptor.State.CanMove;
            // Continuation 2: out of combat the game keeps the character at 1 hit point (every pass and block), so this knock-out
            // never happens; it is recorded, not judged. Cell 7 is the knock-out, in combat.
            record["unconsciousOutOfCombat"] = down;

            // 7 · Continuation 2 (Pro review R48): the knock-out reached in combat, with a real hit (out of combat the game keeps
            // the character at 1 hit point). Real-time combat with a passive enemy is under way before the course is given, so
            // the combat start does not end the course; the enemy's damage rule takes her below zero during the walk.
            var downFight = new JObject();
            UnitEntityData foe = null;
            yield return StartFight(a, common, downFight, e => foe = e);
            yield return Seconds(1f);
            downFight["inCombatBefore"] = Game.Instance.Player.IsInCombat;
            // R2a (20261226T050429Z, 060545Z): in combat 1 s after the start, out of it at the hit: the world start had moved her
            // away from the passive enemy. The enemy is brought beside the start and the fight renewed before the course.
            if (foe != null) yield return Cell("unconsciousInCombat", "walking", () => RealHit(a, foe, downFight), 3f, downFight, () =>
            {
                Vector3 behind = GroundOf(a) - (backRoom - GroundOf(a)).To2D().To3D().normalized * 3f;
                foe.Position = ObstacleAnalyzer.GetNearestNode(behind).clampedPosition;
                StartCombat(foe, a);
            });
            a.Descriptor.Damage = 0;
            // s17-h8: 1 s was not enough for her to get up (cell 8 then found no fight): waited for, up to 6 s.
            float up = 0f;
            for (; up < 6f && !(a.Descriptor.State.IsConscious && a.Descriptor.State.CanMove); up += .25f)
                yield return Seconds(.25f);
            downFight["recovered"] = !a.Descriptor.State.IsDead && a.Descriptor.State.IsConscious && a.Descriptor.State.CanMove;
            downFight["recoverySeconds"] = up;
            // s17-h9 (20261225T134129Z, 134426Z): she had not got up after 6 s with no damage; what keeps her down is recorded.
            downFight["lifeState"] = a.Descriptor.State.LifeState.ToString();
            downFight["damageAfter"] = a.Damage;
            downFight["nonLethalAfter"] = a.DamageNonLethal;
            downFight["consciousAfter"] = a.Descriptor.State.IsConscious;
            downFight["canMoveAfter"] = a.Descriptor.State.CanMove;

            // 8 · R50 (the lifecycle matrix's gap 3, WingHits.cs): a hit that knocks an airborne flyer out rolls no Fly check.
            var fallen = new JObject();
            record["fallenWingHit"] = fallen;
            bool pilotBefore = product.PilotEnabled;
            // s17-h7: the fight of cell 7 had ended by here; a new one is started.
            fallen["inCombatBefore"] = Game.Instance.Player.IsInCombat;
            if (foe != null && !Game.Instance.Player.IsInCombat)
            {
                yield return EndCombatHere(foe);
                foe = null;
            }
            if (foe == null)
            {
                yield return StartFight(a, common, fallen, e => foe = e);
                // The party joins the fight within a few ticks (s17-h8: not after one frame and one second): up to 3 s.
                float joined = 0f;
                for (; joined < 3f && foe != null && !Game.Instance.Player.IsInCombat; joined += .25f)
                    yield return Seconds(.25f);
                fallen["inCombatAfterStart"] = Game.Instance.Player.IsInCombat;
                fallen["joinSeconds"] = joined;
            }
            if (foe != null && Game.Instance.Player.IsInCombat)
            {
                // R2-F10: the pilot cannot be switched in combat; its actual state is what makes a missing wing roll evidence.
                fallen["pilotSwitch"] = product.SetPilot(true) ?? "ok";
                fallen["pilot"] = product.PilotEnabled;
                Outcome(a, "ascend", fallen, "takeoff");
                yield return Seconds(2f);
                fallen["airborne"] = product.OwnedAltitude(a).HasValue;
                int[] before = (int[])product.Optional("WingHitCounts") ?? new int[4];
                if ((bool)fallen["airborne"]) yield return RealHit(a, foe, fallen);
                yield return Seconds(1.5f);
                int[] after = (int[])product.Optional("WingHitCounts") ?? new int[4];
                fallen["wingChecks"] = after[0] - before[0];
                fallen["touchdowns"] = after[3] - before[3];
                a.Descriptor.Damage = 0;
                product.SetPilot(pilotBefore);
                yield return Seconds(1f);
            }
            CheckWhen((bool?)fallen["airborne"] == true && (bool?)fallen["knockedOut"] == true && (bool?)fallen["pilot"] == true,
                "an airborne flyer in combat with the pilot on, knocked out (alive, unconscious) by the enemy's hit",
                "lifecycle fallen wing hit: a hit that knocks an airborne flyer out rolls no Fly check",
                () => (int)fallen["wingChecks"] == 0, fallen);
            if (foe != null) yield return EndCombatHere(foe);
            // Codex round 3 (R2-F10): combat and the walk witnessed at the decisive hit itself.
            CheckWhen(QualifyRules.KnockOutShown((bool?)downFight["knockedOut"] == true, (string)downFight["stepAtDecisiveHit"], (string)downFight["stepAtFire"], "walking"),
                "combat under way and the course's walk under way at the decisive hit, and the character alive and unconscious within 1.5 s of it",
                "lifecycle unconscious in combat: a real hit that knocks the character out during the course's walk ends the course; no walk is ordered again",
                () => (float)downFight["movedAfter"] < .3f && (int)downFight["droppedDelta"] == 1, downFight);
        }

        // R48: the enemy's own damage rule, enough to take the character below zero (unconscious, not dead). The game scales
        // an enemy's damage (s17-h7 20261225T104008Z: 418 dealt, 334 taken), so the hit is repeated, sized by what the last
        // one took, up to three times.
        private IEnumerator RealHit(UnitEntityData a, UnitEntityData foe, JObject row)
        {
            int hp = a.HPLeft;
            row["hitPointsBefore"] = hp;
            row["inCombatAtHit"] = Game.Instance.Player.IsInCombat;
            var hits = new JArray();
            row["hits"] = hits;
            float taken = 1f;
            for (int i = 0; i < 3 && a.HPLeft > 0 && a.Descriptor.State.IsConscious; i++)
            {
                int before = a.HPLeft, dice = Mathf.CeilToInt((before + 2) / taken);
                // Codex round 3 (R2-F10): each hit with the combat and the course stage as it lands, and its frame.
                var hit = new JObject { ["frame"] = Time.frameCount, ["inCombat"] = Game.Instance.Player.IsInCombat, ["step"] = (string)product.Optional("CourseStepNow") };
                Rulebook.Trigger(new RuleDealDamage(foe, a, new DamageBundle(new PhysicalDamage(new DiceFormula(dice, DiceType.One), PhysicalDamageForm.Bludgeoning))));
                int took = before - a.HPLeft;
                hit["dealt"] = dice;
                hit["took"] = took;
                hit["hitPointsAfter"] = a.HPLeft;
                hits.Add(hit);
                if (took > 0) taken = Math.Max(.1f, (float)took / dice);
                yield return null;
            }
            // The decisive hit: the first that took her below zero.
            int decisiveAt = QualifyRules.DecisiveHit(hits.Select(h => (int)h["took"]).ToArray(), hits.Select(h => (int)h["hitPointsAfter"]).ToArray());
            JObject decisive = decisiveAt < 0 ? null : (JObject)hits[decisiveAt];
            row["decisiveHit"] = decisiveAt;
            row["inCombatAtDecisiveHit"] = decisive != null && (bool)decisive["inCombat"];
            row["stepAtDecisiveHit"] = decisive == null ? null : decisive["step"];
            float limit = Time.realtimeSinceStartup + 1.5f;
            do yield return null;
            while (Time.realtimeSinceStartup < limit && a.Descriptor.State.IsConscious && a.Descriptor.State.CanMove);
            // R2-F10: knocked out means alive, unconscious, in combat, by damage actually taken (not any loss of movement, not death).
            int takenTotal = hp - a.HPLeft;
            row["damageTaken"] = takenTotal;
            row["knockedOut"] = QualifyRules.KnockedOut(a.Descriptor.State.IsDead, a.Descriptor.State.IsConscious, takenTotal, (bool)row["inCombatAtDecisiveHit"]);
            row["conscious"] = a.Descriptor.State.IsConscious;
            row["hitPoints"] = a.HPLeft;
            row["dead"] = a.Descriptor.State.IsDead;
            row["inCombat"] = Game.Instance.Player.IsInCombat;
        }

        private IEnumerator SelectOther(UnitEntityData a, UnitEntityData b)
        {
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            Select(b);
            yield return null;
        }

        private IEnumerator PauseFor(float seconds, JObject row, UnitEntityData a)
        {
            Vector3 before = a.Position;
            Game.Instance.IsPaused = true;
            yield return SecondsRealtime(seconds);
            row["movedWhilePaused"] = (a.Position - before).To2D().magnitude;
            Game.Instance.IsPaused = false;
        }

        private IEnumerator WingsOff(UnitEntityData a, Action<Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility> found)
        {
            var wings = a.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(f => f.IsOn && f.Blueprint.name.IndexOf("Wings", StringComparison.OrdinalIgnoreCase) >= 0);
            found(wings);
            if (wings != null) wings.IsOn = false;
            yield return null;
        }

        private IEnumerator StartFight(UnitEntityData a, Vector3 near, JObject row, Action<UnitEntityData> found)
        {
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, near);
            row["enemy"] = enemy != null;
            found(enemy);
            if (enemy == null) yield break;
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            StartCombat(enemy, a);
            yield return null;
            row["inCombat"] = Game.Instance.Player.IsInCombat;
        }

        private IEnumerator ToggleFlight(JObject row)
        {
            product.SetEnabled(false);
            yield return null;
            row["activeWhenDisabled"] = product.Active;
        }

        private IEnumerator KnockOut(UnitEntityData a, JObject row)
        {
            a.Descriptor.Damage = a.Descriptor.Stats.HitPoints.ModifiedValue + 1;
            float limit = Time.realtimeSinceStartup + 1.5f;
            do yield return null;
            while (Time.realtimeSinceStartup < limit && a.Descriptor.State.IsConscious && a.Descriptor.State.CanMove);
            row["knockedOut"] = !a.Descriptor.State.IsConscious || !a.Descriptor.State.CanMove;
            row["conscious"] = a.Descriptor.State.IsConscious;
            row["canMove"] = a.Descriptor.State.CanMove;
            row["hitPoints"] = a.HPLeft;
            row["dead"] = a.Descriptor.State.IsDead;
        }
    }
}
