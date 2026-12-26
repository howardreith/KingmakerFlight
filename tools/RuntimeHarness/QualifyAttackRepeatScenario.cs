using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 continuation (Pro review R31, owner item 4), `s17-attack-repeat-open`: the open-sky enemy click repeated in
    /// one launch. An airborne Wings flyer with Acid Splash as its default attack, the pilot and destination controls on, in
    /// turn-based combat; on each of its turns it is put back at its home point at 0.5 m with movement to spare, the enemy is
    /// placed out of range in a new direction, and the enemy is clicked through the game's own unit click handler. Each
    /// click records the approach as the game builds it (right after the click and on the frame the command starts): the
    /// command, whether it carries a forced path and where that path ends, where the turn-based path display's stored path
    /// ends, the approach point and radius, and the stale paths Flight cleared. A click that ends farther from the enemy than
    /// it started, or casts nothing, is named with its numbers. From continuation 2 (Pro review R45/R47) every click but one
    /// control is a player's, through the game's own pointer, and the game's behaviour is the same click by the caster on the
    /// ground with Flight disabled, direction by direction (rule 7): the flyer casts wherever that walker casts.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const int AttackRepeats = 20;

        private IEnumerator QualifyAttackRepeat(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "a player's click through the game's own pointer on an out-of-range enemy, auto-use Acid Splash, repeated", ["repeats"] = AttackRepeats };
            stages.Add(new JObject { ["label"] = "attack repeat", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            var counter = new CastCounter { Caster = a };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("attack repeat", () =>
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
            if (!sourced) { Check("attack repeat setup: the flight source", false, record); yield break; }
            var acid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(AcidSplashGuid);
            var fact = acid == null ? null : a.Descriptor.AddFact(acid) as Kingmaker.UnitLogic.Abilities.Ability;
            if (fact != null) a.AutoUseAbility = fact.Data;
            counter.Spell = acid;
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(.5f);
            product.SetPilot(true);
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
            if (enemy == null) { Check("attack repeat setup: native opponent", false, record); yield break; }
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
            bool ready = TurnBasedReady() && turn?.Unit == a && ReachedStep(a, .5f) && a.AutoUseAbility != null;
            record["setupState"] = new JObject { ["turnBased"] = TurnBasedReady(), ["actor"] = turn?.Unit?.CharacterName, ["height"] = product.OwnedAltitude(a),
                ["autoUse"] = a.AutoUseAbility?.Blueprint?.name };
            Check("attack repeat setup: an airborne flyer with Acid Splash as its default attack on its own turn", ready, record);
            if (!ready) yield break;

            // Directions around the home point: the enemy is placed out of range in each in turn.
            var directions = new[] { right, -right, forward, (right + forward).normalized, (-right + forward).normalized };
            var clicks = new JArray();
            record["clicks"] = clicks;
            int cast = 0, away = 0, nothing = 0, notShown = 0;
            for (int i = 0; i < AttackRepeats; i++)
            {
                var row = new JObject { ["i"] = i };
                clicks.Add(row);
                if (i > 0) yield return FlyerTurn(a, turn, found => turn = found);
                if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn))
                {
                    row["notShown"] = "the flyer's own turn did not start";
                    notShown++;
                    continue;
                }
                Select(a);
                yield return CombatPosition(a, turn, home, .5f);
                Vector3 place = home + directions[i % directions.Length] * 16f;
                if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                enemy.Position = place;
                yield return Seconds(.5f);
                float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                row["approachRadius"] = range;
                row["startDistance"] = a.DistanceTo(enemy);
                row["height"] = product.OwnedAltitude(a);
                row["standardBefore"] = a.HasStandardAction();
                if (!ReachedStep(a, .5f) || !a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f)
                {
                    row["notShown"] = "an airborne flyer at 0.5 m with its standard action and the enemy out of range";
                    notShown++;
                    continue;
                }
                yield return AttackRepeatClick(a, enemy, turn, counter, row, true);
                if (row["notShown"] != null) { notShown++; continue; }
                float startDistance = (float)row["startDistance"];
                bool castOnce = (int)row["intendedCasts"] == 1 && (float)row["finalDistance"] <= range + .25f;
                bool walkedAway = (float)row["finalDistance"] > startDistance + .5f || (float)row["farthest"] > startDistance + 1f;
                row["verdict"] = castOnce && !walkedAway ? "cast" : walkedAway ? "walked away" : "nothing cast";
                if (castOnce && !walkedAway) cast++;
                else if (walkedAway) away++;
                else nothing++;
            }

            record["summary"] = new JObject { ["cast"] = cast, ["walkedAway"] = away, ["nothingCast"] = nothing, ["notShown"] = notShown };

            // R31 control: the same clicks by the same caster on the ground (Flight on, not airborne), one per direction, each a
            // player's click (R47).
            var grounded = new JArray();
            record["grounded"] = grounded;
            int groundCast = 0, groundShown = 0;
            for (int i = 0; i < directions.Length; i++)
            {
                var row = new JObject { ["i"] = i };
                grounded.Add(row);
                yield return FlyerTurn(a, turn, found => turn = found);
                // s17-h8 (20261225T124246Z): the landing was asked outside the caster's own turn and refused ("altitude changes
                // only on this character's own turn"), so no grounded click was shown. Asked on its turn, and waited for.
                if (turn?.Unit == a && ReferenceEquals(turn, CurrentTurn) && product.OwnedAltitude(a).HasValue)
                {
                    Outcome(a, "land", record, "landing");
                    for (float waited = 0f; waited < 3f && product.OwnedAltitude(a).HasValue; waited += .2f) yield return Seconds(.2f);
                }
                if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn) || product.OwnedAltitude(a).HasValue)
                {
                    row["notShown"] = "the caster's own turn on the ground did not start";
                    continue;
                }
                Select(a);
                SetRemainingMetres(a, turn, 12f);
                a.Position = home;
                yield return Seconds(.5f);
                Vector3 place = home + directions[i] * 16f;
                if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                enemy.Position = place;
                yield return Seconds(.5f);
                float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                row["approachRadius"] = range;
                row["startDistance"] = a.DistanceTo(enemy);
                if (!a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f)
                {
                    row["notShown"] = "a grounded caster with its standard action and the enemy out of range";
                    continue;
                }
                yield return AttackRepeatClick(a, enemy, turn, counter, row, true);
                if (row["notShown"] != null) continue;
                groundShown++;
                if ((int)row["intendedCasts"] == 1) groundCast++;
            }
            record["groundedSummary"] = new JObject { ["cast"] = groundCast, ["shown"] = groundShown };
            Check("attack repeat away: no enemy click walks the flyer away from the enemy", away == 0 && notShown < AttackRepeats, record["summary"]);
            // R31: a click that cast nothing tells the flyer's player why (the game's own approach ended short of a cast).
            int silent = clicks.Count(c => (string)c["verdict"] == "nothing cast" && !(((string)c["message"]) ?? "").Contains("was not used"));
            record["silentNothingCast"] = silent;
            CheckWhen(nothing > 0, "a click that cast nothing", "attack repeat told: every click that cast nothing tells the player why",
                () => silent == 0, record["summary"]);

            // Continuation 2 (Pro review R45): controls that change one thing each, one click per direction, recorded as above.
            // The walker with Flight disabled, and a player's click through the game's own pointer (R47: the game's hover and
            // path display follow it), against the lab's click; the flyer at 3 m against 0.5 m.
            var controls = new JObject();
            record["controls"] = controls;
            IEnumerator Control(string label, bool airborne, float height, bool player)
            {
                var rows = new JArray();
                controls[label] = rows;
                int castCount = 0, shown = 0;
                for (int i = 0; i < directions.Length; i++)
                {
                    var row = new JObject { ["i"] = i };
                    rows.Add(row);
                    yield return FlyerTurn(a, turn, found => turn = found);
                    if (turn?.Unit != a || !ReferenceEquals(turn, CurrentTurn) || product.OwnedAltitude(a).HasValue != airborne)
                    {
                        row["notShown"] = "the caster's own turn, " + (airborne ? "airborne" : "on the ground");
                        continue;
                    }
                    Select(a);
                    if (airborne)
                    {
                        // The height was reached out of combat (finding 2); here the flyer is only put back at home. No climb is
                        // asked in combat: a flyer below the height is not shown.
                        SetRemainingMetres(a, turn, 12f);
                        a.Position = new Vector3(home.x, a.Position.y, home.z);
                        yield return Seconds(.5f);
                    }
                    else
                    {
                        SetRemainingMetres(a, turn, 12f);
                        a.Position = home;
                        yield return Seconds(.5f);
                    }
                    Vector3 place = home + directions[i] * 16f;
                    if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 6f, NativeProbe.GroundMask)) place = floor.point;
                    enemy.Position = place;
                    yield return Seconds(.5f);
                    float range = a.AutoUseAbility?.GetApproachDistance(enemy) ?? 0f;
                    row["approachRadius"] = range;
                    row["startDistance"] = a.DistanceTo(enemy);
                    row["height"] = product.OwnedAltitude(a);
                    if (!a.HasStandardAction() || a.GetAvailableAutoUseAbility() == null || a.DistanceTo(enemy) <= range + .5f
                        || (airborne && !ReachedStep(a, height)))
                    {
                        row["notShown"] = "the caster with its standard action, the enemy out of range" + (airborne ? ", at " + height.ToString("0.0") + " m" : "");
                        continue;
                    }
                    yield return AttackRepeatClick(a, enemy, turn, counter, row, player);
                    if (row["notShown"] != null) continue;
                    shown++;
                    if ((int?)row["intendedCasts"] == 1) castCount++;
                }
                controls[label + " · summary"] = new JObject { ["cast"] = castCount, ["shown"] = shown };
            }

            // Flight disabled: the game's own walker, the lab's click and a player's click (the grounded control above is the
            // walker with Flight on and a player's click; the main clicks are the flyer at 0.5 m with a player's click).
            activationChange.Record(product.Active, false);
            product.SetEnabled(false);
            yield return Seconds(1f);
            yield return Control("walker, Flight disabled, lab click", false, 0f, false);
            yield return Control("walker, Flight disabled, player's click", false, 0f, true);
            product.SetEnabled(activationChange.Before);
            if (product.Active == activationChange.Before) activationChange.Settled();
            yield return Seconds(1f);
            // Airborne again: a player's click at 3 m (the height alone changed from the main clicks). The second freeze's review,
            // finding 2: in combat the climb to 3 m is a DC 20 vertical check this caster cannot make (Fly -3), and fixing the die
            // at 20 does not make it lawful. The height is reached out of combat (no check there): the fight is ended, the flyer
            // climbs to 3 m at home, and a new fight starts with the flyer already at 3 m.
            var high = new JObject();
            controls["highSetup"] = high;
            yield return EndCombatHere(enemy);
            high["combatEnded"] = !Game.Instance.Player.IsInCombat;
            a.Position = new Vector3(home.x, a.Position.y, home.z);
            yield return Seconds(.5f);
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend", high, "takeoff"); yield return Seconds(1.5f); }
            high["climbOrder"] = product.TrySetAltitude(a, 3f) ?? "ok";
            for (float waited = 0f; waited < 6f && !ReachedStep(a, 3f); waited += .2f) yield return Seconds(.2f);
            high["heightBeforeCombat"] = product.OwnedAltitude(a);
            enemy = SpawnEnemy(MeleeEnemyName, home + right * 8f);
            if (enemy != null)
            {
                enemy.IsBrainActive = false;
                RaiseHitPoints(enemy);
                RaiseHitPoints(a);
                StartCombat(enemy, a);
                yield return WaitForTurnBased(45f, new JArray());
            }
            high["inCombat"] = Game.Instance.Player.IsInCombat;
            high["heightInCombat"] = product.OwnedAltitude(a);
            yield return Control("flyer 3 m, player's click", true, 3f, true);

            // Rule 7: the game's behaviour is the walker's with Flight disabled and a player's click, direction by direction. The
            // second freeze's review, finding 2: the comparison (AttackComparison) needs a complete reference with at least one
            // cast, every expected click shown with the intended enemy under the game's pointer, and at least one positive
            // comparison; a cast is Acid Splash at that enemy and successful. Anything less is not shown, with why.
            const string GameLabel = "walker, Flight disabled, player's click";
            List<AttackClick> Read(JArray rows, Func<int, int> direction) => rows.Cast<JObject>().Select(row => new AttackClick
            {
                Direction = direction((int)row["i"]),
                Shown = row["notShown"] == null && row["casts"] != null,
                FlightActive = (bool?)row["flightActive"] ?? true,
                TargetUnderPointer = (bool?)row["targetUnderPointer"] ?? false,
                Attempts = (int?)row["attempts"] ?? 0,
                IntendedCasts = (int?)row["intendedCasts"] ?? 0,
                // Codex round 3 (R2-F4): the dispatch witnessed, the click's own command, and the enemy out of reach at the click.
                // Round 4: a player's click is witnessed when the game's own hit test found the intended enemy as the hover ended
                // and the press and release both ran (the command it then makes is the outcome, CommandMatches).
                Clicked = (string)row["click"] != "player" || ((string)row["hovered"]?["handler"] == "ClickUnitHandler"
                    && row["atPress"] != null && row["atRelease"] != null && (bool?)row["targetUnderPointer"] == true),
                CommandMatches = (bool?)row["commandIntended"] ?? false,
                RangeValid = row["startDistance"] != null && row["approachRadius"] != null && (float)row["startDistance"] > (float)row["approachRadius"],
                ApproachValid = row["finalDistance"] != null && row["approachRadius"] != null && row["startDistance"] != null
                    && ((int?)row["intendedCasts"] == 1 ? (float)row["finalDistance"] <= (float)row["approachRadius"] + .25f
                        : (float)row["finalDistance"] <= (float)row["approachRadius"] + .25f || (float)row["finalDistance"] <= (float)row["startDistance"] + .5f)
                    && ((float?)row["farthest"] ?? 0f) <= (float)row["startDistance"] + 1f,
            }).ToList();
            List<AttackClick> walkerRows = Read((JArray)controls[GameLabel], i => i), openRows = Read(clicks, i => i % directions.Length),
                groundedRows = Read(grounded, i => i), highRows = Read((JArray)controls["flyer 3 m, player's click"], i => i);
            AttackComparison.Reference game = AttackComparison.Build(walkerRows, directions.Length);
            AttackComparison.Result open = AttackComparison.Compare(game, openRows, AttackRepeats, true),
                ground = AttackComparison.Compare(game, groundedRows, directions.Length, true),
                highResult = AttackComparison.Compare(game, highRows, directions.Length, true);
            JObject Summary(AttackComparison.Result r) => new JObject { ["shown"] = r.Shown, ["why"] = r.Why, ["positive"] = r.Positive,
                ["short"] = new JArray(r.Short.Cast<object>().ToArray()) };
            // Per direction: the walker's cast, and for each set the clicks shown and the intended casts.
            var perDirection = new JArray();
            for (int d = 0; d < directions.Length; d++)
            {
                JObject Set(List<AttackClick> rows) => new JObject { ["shown"] = rows.Count(r => r.Direction == d && r.Shown),
                    ["cast"] = rows.Count(r => r.Direction == d && r.Shown && AttackComparison.Cast(r)) };
                perDirection.Add(new JObject { ["direction"] = d, ["walkerCast"] = game.Casts[d], ["open"] = Set(openRows), ["grounded"] = Set(groundedRows),
                    ["high"] = Set(highRows), ["walker"] = Set(walkerRows) });
            }
            var reference = new JObject
            {
                ["gameComplete"] = game.Complete,
                ["gameWhy"] = game.Why,
                ["gameCasts"] = new JArray(game.Casts.Cast<object>().ToArray()),
                ["perDirection"] = perDirection,
                ["open"] = Summary(open),
                ["grounded"] = Summary(ground),
                ["high"] = Summary(highResult),
                ["labClick"] = controls["walker, Flight disabled, lab click · summary"],
                ["summary"] = record["summary"],
                ["groundedSummary"] = record["groundedSummary"],
            };
            record["reference"] = reference;
            CheckWhen(game.Complete, "a complete reference: the walker with Flight disabled shown in every direction with the enemy under the game's pointer, casting in at least one",
                "attack repeat walker player: the control, the game's own walker (Flight disabled, a player's click) clicked in every direction; its casts are the reference",
                () => true, reference);
            CheckWhen(ground.Shown, "the reference complete and every grounded click shown with the enemy under the pointer, at least one where the walker cast",
                "attack repeat grounded: the control, a player's click by the caster on the ground with Flight on casts wherever the game's walker casts",
                () => ground.Passed, reference);
            CheckWhen(open.Shown, "the reference complete and all " + AttackRepeats + " flyer clicks shown with the enemy under the pointer, at least one where the walker cast",
                "attack repeat open: every out-of-range enemy click by the flyer at 0.5 m (a player's click) approaches and casts wherever the game's walker casts (" + AttackRepeats + " clicks, one launch)",
                () => open.Passed, reference);
            CheckWhen(highResult.Shown, "the reference complete and every click by the flyer at 3 m (reached out of combat) shown, at least one where the walker cast",
                "attack repeat player: a player's click by the flyer at 3 m casts wherever the game's walker casts",
                () => highResult.Passed, reference);
        }

        // One click and its approach, recorded as the game built it.
        private IEnumerator AttackRepeatClick(UnitEntityData a, UnitEntityData enemy, TurnController turn, CastCounter counter, JObject row, bool player = false)
        {
            int casts = counter.Casts, attempts = counter.Attempts, intended = counter.Intended;
            counter.Target = enemy;
            Vector3 start = a.Position;
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime(), startDistance = a.DistanceTo(enemy), farthest = startDistance;
            int stale = (int?)product.Optional("StaleApproachPathsCleared") ?? 0;
            // The second freeze's review, finding 2: whether Flight is on for this click (the game's reference needs it off).
            row["flightActive"] = product.Active;
            // Codex round 3 (R2-F5): the action and the movement before the click, on this turn.
            row["standardBefore"] = a.HasStandardAction();
            row["speed"] = speed;
            row["movementBefore"] = before * speed;
            if (player)
            {
                // R45/R47: the player's click, through the game's own pointer: hovered first (the game's path display follows
                // the pointer), then pressed and released on the enemy. The point is one where the game's own hit test finds
                // the intended enemy (finding 2), not merely its body's place on screen.
                row["click"] = "player";
                var tries = new JArray();
                row["pointerTries"] = tries;
                if (!UnitUnderPointer(enemy, out Vector2 at, tries))
                {
                    Focus(enemy);
                    yield return Seconds(.4f);
                }
                if (!UnitUnderPointer(enemy, out at, tries))
                {
                    row["targetUnderPointer"] = false;
                    row["notShown"] = "the intended enemy under the game's pointer for a player's click";
                    yield break;
                }
                row["targetUnderPointer"] = true;
                // R2-F5: the approach as the game holds it on the press frame and on the release frame (atClick, read after the
                // release, came three frames late).
                // R2-F5 (round 3): the path display also as the hover ends, before any command exists.
                yield return PlayerHover(at, .6f, row);
                row["atHover"] = ApproachRecord(a, enemy);
                yield return PlayerClickAt(at, .05f, row, stage => row[stage == "press" ? "atPress" : "atRelease"] = ApproachRecord(a, enemy));
                row["clicked"] = a.Commands.Standard != null || a.Commands.Move != null;
            }
            else
            {
                row["targetUnderPointer"] = true;
                row["clicked"] = Game.Instance.ClickEventsController.GetHandler<ClickUnitHandler>().OnClick(enemy.View.gameObject, enemy.Position, 0, false, false);
            }
            row["atClick"] = ApproachRecord(a, enemy);
            UnitCommand clickedCommand = a.Commands.Standard ?? a.Commands.Move;
            // Codex round 4 (R2-F5): the standard action watched on the click's own turn: the first frame it is gone while that
            // turn is still current (consumed by this click), else whether it was still there when the turn ended or the watch did.
            int clickFrame = Time.frameCount, actionGoneFrame = -1;
            bool turnEndedFirst = false;
            // Codex round 3 (R2-F4): the click's own command, its spell and target, as an attributable reference needs them.
            var use = clickedCommand as UnitUseAbility;
            row["commandSpell"] = use?.Spell?.Blueprint?.name;
            row["commandAtEnemy"] = clickedCommand != null && clickedCommand.Target?.Unit == enemy;
            row["commandIntended"] = use != null && counter.Spell != null && use.Spell?.Blueprint == counter.Spell && use.Target?.Unit == enemy;
            bool started = false;
            float end = Time.realtimeSinceStartup + 12f;
            while (Time.realtimeSinceStartup < end && counter.Casts == casts && ReferenceEquals(turn, CurrentTurn))
            {
                yield return null;
                UnitCommand command = a.Commands.Standard ?? a.Commands.Move;
                if (actionGoneFrame < 0 && ReferenceEquals(turn, CurrentTurn) && !a.HasStandardAction()) actionGoneFrame = Time.frameCount;
                if (!started && command != null && command.IsStarted)
                {
                    started = true;
                    row["atStart"] = ApproachRecord(a, enemy);
                }
                farthest = Math.Max(farthest, a.DistanceTo(enemy));
                if (a.Commands.Empty && Time.realtimeSinceStartup > end - 9f) break;
            }
            if (!ReferenceEquals(turn, CurrentTurn)) turnEndedFirst = true;
            else if (actionGoneFrame < 0 && !a.HasStandardAction()) actionGoneFrame = Time.frameCount;
            row["action"] = new JObject
            {
                ["clickFrame"] = clickFrame,
                ["goneFrame"] = actionGoneFrame,
                ["consumedOnTurn"] = actionGoneFrame >= 0,
                ["turnEndedBeforeRead"] = turnEndedFirst,
                ["standardAtWatchEnd"] = ReferenceEquals(turn, CurrentTurn) ? a.HasStandardAction() : (bool?)null,
                ["sameTurnAtWatchEnd"] = ReferenceEquals(turn, CurrentTurn),
                ["commandAtWatchEnd"] = clickedCommand == null ? null : (JToken)(clickedCommand.IsFinished ? "finished " + clickedCommand.Result : clickedCommand.IsStarted ? "started" : "not started"),
            };
            yield return Seconds(1.5f);
            row["casts"] = counter.Casts - casts;
            row["attempts"] = counter.Attempts - attempts;
            row["intendedCasts"] = counter.Intended - intended;
            row["lastCast"] = counter.Last;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["farthest"] = farthest;
            row["finalDistance"] = a.DistanceTo(enemy);
            // s17-i (20261224T160648Z): 16 of 20 clicks ended at the approach radius with nothing cast and the action spent;
            // the four that cast had the enemy lower than the flyer. The vertical separation at the end, and the distances.
            row["endRise"] = enemy.Position.y - a.Position.y;
            row["endAltitude"] = product.OwnedAltitude(a);
            row["endFlat"] = (a.Position - enemy.Position).To2D().magnitude;
            // R2-F5: the entity position already includes the carrier height; the 3D distance is between the two positions once.
            row["end3d"] = Vector3.Distance(a.Position, enemy.Position);
            row["spentMove"] = (before - turn.GetRemainingTime()) * speed;
            row["standardAfter"] = a.HasStandardAction();
            row["movementAfter"] = turn.GetRemainingTime() * speed;
            row["sameTurnAfter"] = ReferenceEquals(turn, CurrentTurn);
            row["heightAfter"] = product.OwnedAltitude(a);
            row["stalePathsCleared"] = ((int?)product.Optional("StaleApproachPathsCleared") ?? 0) - stale;
            row["message"] = product.PlayerMessage;
            // How the click's own command ended (the message Flight owes the flyer's player depends on it).
            row["commandEnd"] = clickedCommand == null ? null : (JToken)(clickedCommand.GetType().Name + (clickedCommand.IsStarted ? " started" : " never started") + (clickedCommand.IsFinished ? ", finished " + clickedCommand.Result : ", not finished"));
            row["commandsAfter"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(" + c.Result + ")" : "")).Cast<object>().ToArray());
        }

        // The click's command as the game holds it: its type, forced path, approach point and radius, and the turn-based path
        // display's stored path for the flyer.
        private static JObject ApproachRecord(UnitEntityData a, UnitEntityData enemy)
        {
            UnitCommand command = a.Commands.Standard ?? a.Commands.Move;
            var row = new JObject { ["frame"] = Time.frameCount, ["position"] = a.Position.ToString("F2"), ["distance"] = a.DistanceTo(enemy) };
            // Codex round 3 (R2-F5): the path display read whether or not a command exists (on the press frame there is none yet),
            // every point of it, and the pointer's world point it is expected to follow.
            var shown = Kingmaker.TurnBasedMode.PathVisualizer.Instance;
            var shownPath = shown == null || a.View == null ? null : shown.CurrentPathForUnit(a.View)?.vectorPath;
            row["storedPoints"] = shownPath == null ? null : new JArray(shownPath.Select(p => (object)p.ToString("F2")).ToArray());
            Vector3? pointer = Game.Instance.ClickEventsController.WorldPosition;
            row["pointerWorld"] = pointer.HasValue ? pointer.Value.ToString("F2") : null;
            row["storedEndToPointer"] = shownPath == null || shownPath.Count == 0 || !pointer.HasValue ? (JToken)null
                : Math.Round((shownPath.Last() - pointer.Value).To2D().magnitude, 2);
            if (command == null) { row["command"] = null; return row; }
            row["command"] = command.GetType().Name + (command.IsStarted ? " started" : "") + (command.AiAction != null ? " ai" : "");
            row["approach"] = command.ShouldUnitApproach;
            row["approachPoint"] = command.ApproachPoint.ToString("F2");
            row["approachRadius"] = command.ApproachRadius;
            var forced = command.ForcedPath?.vectorPath;
            row["forcedPath"] = forced == null ? null : (JToken)(forced.Count + " points, ends " + forced.Last().ToString("F2") + " at " + Math.Round((forced.Last() - enemy.Position).To2D().magnitude, 2) + " m from the enemy");
            row["forcedPoints"] = forced == null ? null : new JArray(forced.Select(p => (object)p.ToString("F2")).ToArray());
            var visualizer = Kingmaker.TurnBasedMode.PathVisualizer.Instance;
            var stored = visualizer == null || a.View == null ? null : visualizer.CurrentPathForUnit(a.View)?.vectorPath;
            row["storedPath"] = stored == null || stored.Count == 0 ? null : (JToken)(stored.Count + " points, ends " + stored.Last().ToString("F2") + " at " + Math.Round((stored.Last() - enemy.Position).To2D().magnitude, 2) + " m from the enemy");
            row["storedForApproach"] = visualizer == null || a.View == null || visualizer.CurrentPathForUnit(a.View) == null ? (JToken)null
                : visualizer.IsCurrentPathForPoint(a.Position, command.ApproachPoint, command.ApproachRadius);
            return row;
        }
    }
}
