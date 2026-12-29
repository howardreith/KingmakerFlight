using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 20 (B1), `s20-passage`: the game's own walk through the tavern's low doorway, with the pilot and destination
    /// controls off and a Wings flyer alone selected at the common room's indoor height on its own turn. Each cell is a fight
    /// of its own begun on the common-room side (TV5) of the doorway (TV3), the walk clicked through the game's pointer on empty
    /// floor on the back-room side (TV6):
    /// <list type="bullet">
    /// <item>Traversal: the walk held once for Flight's descent (or landing) before the doorway and carried on by that same walk,
    /// its measured positions ordered entry side → inside the opening → exit side; the final point and a fresh order after.</item>
    /// <item>The Ctrl return during the walk going on after the descent, in time and late (the native samples' delayed route
    /// answers): the in-time one holds and retires that walk once, the late one resumes it.</item>
    /// <item>Stop during the continuing walk retires it; another unit's command leaves it the flyer's.</item>
    /// </list>
    /// The materially new setup against s18-p1a/p1b (the arch's fight never reached the flyer's turn by the walk's click): the
    /// tavern fight of `s16-passage-turn`, which has reached the flyer's turn on both stacks since Sprint 16.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // ReverseTurn's descent prelude, set for the tavern (null: Vordakai's arch north, 2.3 m).
        private Vector3? descentFar;
        private float descentMinHeight = 2.3f;

        private const string PassageWalkName = "passage walk: a plain turn-based click beyond the low doorway is the game's own walk, held once for Flight's descent or landing before the doorway and carried on by that same walk, its positions ordered entry side, inside the opening, exit side, to the clicked point; a fresh order follows";

        private IEnumerator PassageWalk(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the game's pointer for plain clicks (hover, press, release), injected Ctrl motion and delayed route answers for returns",
                ["pilot"] = false, ["destinations"] = false };
            stages.Add(new JObject { ["label"] = "passage-walk", ["record"] = record });
            bool initial = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("passage walk", () =>
            {
                AimInjector.Destination = null;
                descentFar = null;
                descentMinHeight = 2.3f;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initial);
            }));
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("passage walk setup: tavern loaded", false, record); yield break; }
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
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backSide = Floor("TV6"), common = Floor("TV1");
            // The crossing plane: through the doorway's floor point, its normal from the entry side to the exit side (validated in
            // the fixture: the entry point must lie on its negative side and the exit point on its positive side).
            Vector3 normal = backSide - doorSide;
            normal.y = 0f;
            normal.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, normal);
            float Signed(Vector3 p) => Vector3.Dot(p - doorway, normal);
            float Lateral(Vector3 p) => Math.Abs(Vector3.Dot(p - doorway, across));
            record["plane"] = new JObject { ["doorway"] = Xyz(doorway), ["normal"] = Xyz(normal), ["entrySigned"] = Math.Round(Signed(doorSide), 3),
                ["exitSigned"] = Math.Round(Signed(backSide), 3) };
            Vector3 start = Node(doorway - normal * 2.2f);
            Vector3 target = Node(backSide);
            record["start"] = Xyz(start);
            record["target"] = Xyz(target);
            record["pilotSwitch"] = product.SetPilot(false);
            product.SetDestinationControls(false);
            StartInjector();
            ObserveRouteCallbacks();
            record["delayInstalled"] = InstallRouteAnswerDelay();

            // 1 · Traversal.
            var walk = new JObject();
            record["walk"] = walk;
            TurnController turn = null;
            UnitEntityData enemy = null;
            yield return PassageFight(a, start, doorSide + (common - doorSide).normalized * 2f, walk, (t, e) => { turn = t; enemy = e; });
            bool ready = PassageReady(a, turn, walk) && Signed(doorSide) < 0f && Signed(backSide) > 0f;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(target);
            bool onScreen = screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen);
            var sees = onScreen ? PointerSees(screen) : null;
            walk["pointerBefore"] = sees;
            walk["onScreen"] = onScreen;
            bool emptyFloor = (string)sees?["handler"] == "ClickGroundHandler";
            Check("passage walk setup: a Wings flyer alone selected at the tavern's indoor height on its own turn, the pilot and destination controls off, the pointer on empty floor beyond the doorway",
                ready && emptyFloor, walk);
            if (ready && emptyFloor)
            {
                yield return PassageTraverse(a, turn, screen, target, Signed, Lateral, walk);
                CheckWhen((bool?)walk["clicked"] == true, "the plain click made the flyer's own move", PassageWalkName, () => PassageCrossed(walk), walk);
            }
            if (enemy != null) yield return EndCombatHere(enemy);

            // 2 · The Ctrl return during the walk going on after the descent: in time, then late.
            descentFar = target;
            var samples = new JObject();
            record["descent"] = samples;
            foreach (string sample in new[] { "inTime", "late" })
            {
                var setup = new JObject();
                samples[sample + "Setup"] = setup;
                turn = null;
                enemy = null;
                yield return PassageFight(a, start, doorSide + (common - doorSide).normalized * 2f, setup, (t, e) => { turn = t; enemy = e; });
                descentMinHeight = Math.Max(.8f, (product.OwnedAltitude(a) ?? 0f) - .05f);
                bool sampleReady = PassageReady(a, turn, setup) && (bool)record["delayInstalled"];
                setup["ready"] = sampleReady;
                if (!sampleReady) CheckWhen(false, "the flyer at the tavern's indoor height before the doorway on its own turn, the pilot off, route answers delayable",
                    "direct reversal: descent " + sample, () => false, setup);
                else
                {
                    var input = new DestinationSample { Ground = start, Y = Screen.height * .35f };
                    AimInjector.Destination = input;
                    yield return Frames(5);
                    yield return ReverseTurn(a, turn, input, false, false, samples, sample, "descent");
                    AimInjector.Destination = null;
                }
                if (enemy != null) yield return EndCombatHere(enemy);
            }
            descentFar = null;

            // 3 · Stop during the continuing walk, and another unit's command during it.
            foreach (string cell in new[] { "stop", "other" })
            {
                var row = new JObject();
                record[cell] = row;
                turn = null;
                enemy = null;
                yield return PassageFight(a, start, doorSide + (common - doorSide).normalized * 2f, row, (t, e) => { turn = t; enemy = e; });
                bool cellReady = PassageReady(a, turn, row);
                screen = Game.GetCamera().WorldToScreenPoint(target);
                cellReady &= screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen);
                string name = cell == "stop"
                    ? "passage walk stop: Stop during the walk going on after the descent ends it there and Flight no longer holds it as the player's; nothing more is carried out and a new order is taken"
                    : "passage walk other unit: another unit's command during the walk leaves it the flyer's, tracked and carried on to the clicked point";
                if (cellReady) yield return PassageInterrupt(a, b, turn, screen, target, cell, row);
                CheckWhen(cellReady && (bool?)row["resumed"] == true, "the flyer's own turn and the walk going on after the descent", name,
                    () => cell == "stop" ? PassageStopped(row) : PassageKept(row), row);
                if (enemy != null) yield return EndCombatHere(enemy);
            }
            evidence.WriteJson("passage-walk", record);
        }

        private static JArray Xyz(Vector3 p) => new JArray(Math.Round(p.x, 3), Math.Round(p.y, 3), Math.Round(p.z, 3));

        // A fight of its own on the common-room side: the flyer placed, lifted to the room's indoor height (the highest of a
        // descending series Flight accepts), the opponent 2 m toward the common room, as `s16-passage-turn` begins its fight.
        private IEnumerator PassageFight(UnitEntityData a, Vector3 start, Vector3 enemyAt, JObject row, Action<TurnController, UnitEntityData> found)
        {
            yield return WorldStart(a, start, "s20-passage");
            Unarmour(a, row);
            Outcome(a, "ascend", row, "takeoff");
            yield return Seconds(1.5f);
            var climbs = new JArray();
            row["climbs"] = climbs;
            foreach (float h in new[] { 1.6f, 1.5f, 1.4f, 1.3f, 1.2f, 1.1f, 1f, .9f })
            {
                string refusal = product.TrySetAltitude(a, h);
                climbs.Add(h.ToString("0.0") + ": " + (refusal ?? "ok"));
                if (refusal == null) break;
            }
            yield return Seconds(2.5f);
            row["height"] = product.OwnedAltitude(a);
            var beforeSpawn = new JObject();
            row["settleBeforeSpawn"] = beforeSpawn;
            yield return SurpriseActionsSettle(a, beforeSpawn);
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, enemyAt);
            row["enemy"] = enemy != null;
            if (enemy == null) { found(null, null); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            EnableTurnBased();
            yield return SurpriseActionsSettle(a, new JObject());
            StartCombat(enemy, a);
            var wait = new JArray();
            row["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, t => turn = t);
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            row["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName).Cast<object>().ToArray());
            found(turn, enemy);
        }

        private bool PassageReady(UnitEntityData a, TurnController turn, JObject row)
        {
            float height = product.OwnedAltitude(a) ?? 0f;
            row["heightAtTurn"] = height;
            row["ownTurn"] = turn != null && turn.Unit == a && ReferenceEquals(CurrentTurn, turn);
            var selected = Game.Instance.UI.SelectionManager.SelectedUnits;
            return TurnBasedReady() && (bool)row["ownTurn"] && height >= .8f && !product.PilotEnabled && !product.DestinationControls
                && selected.Count == 1 && selected[0] == a && a.Commands.Empty;
        }

        // The traversal: the click through the game's pointer, then every second frame the flyer's measured position against the
        // crossing plane, its height, the move it runs (by identity) and the walk Flight tracks, until the walk is over.
        private IEnumerator PassageTraverse(UnitEntityData a, TurnController turn, Vector3 screen, Vector3 target,
            Func<Vector3, float> signed, Func<Vector3, float> lateral, JObject row)
        {
            float before = turn.GetRemainingTime() * a.CurrentSpeedMps;
            int descents = (int?)product.Optional("NativePassageDescents") ?? 0, landings = (int?)product.Optional("NativePassageLandings") ?? 0;
            float startHeight = product.OwnedAltitude(a) ?? 0f;
            row["startHeight"] = startHeight;
            row["remainingBefore"] = before;
            var click = new JObject();
            row["click"] = click;
            click["prediction"] = PredictionState(a);
            yield return PlayerClickAt(screen, .15f, click, when => click["prediction_" + when] = PredictionState(a));
            yield return null;
            var walkMove = a.Commands.Move;
            row["clicked"] = walkMove != null && walkMove.CreatedByPlayer && !walkMove.IsFinished;
            row["walk"] = CommandId(walkMove);
            row["trackedAtClick"] = TrackedWalk();
            var trace = new JArray();
            row["trace"] = trace;
            var moves = new HashSet<string>();
            float limit = Time.realtimeSinceStartup + 14f;
            int frame = 0;
            while (Time.realtimeSinceStartup < limit)
            {
                var move = a.Commands.Move;
                bool walking = move != null && !move.IsFinished;
                if (walking) moves.Add(CommandId(move));
                if (frame++ % 2 == 0 && trace.Count < 600)
                {
                    Vector3 p = GroundOf(a);
                    trace.Add(new JArray(Time.frameCount, Math.Round(signed(p), 3), Math.Round(lateral(p), 3), Math.Round(product.OwnedAltitude(a) ?? -1f, 3),
                        walking ? CommandId(move) : "none", TrackedWalk()));
                }
                if (!walking && frame > 20) break;
                yield return null;
            }
            yield return Seconds(.5f);
            row["moves"] = new JArray(moves.Cast<object>().ToArray());
            row["descents"] = ((int?)product.Optional("NativePassageDescents") ?? 0) - descents;
            row["landings"] = ((int?)product.Optional("NativePassageLandings") ?? 0) - landings;
            row["decision"] = (string)product.Optional("LastNativePassage");
            row["final"] = Xyz(GroundOf(a));
            row["finalToTarget"] = Math.Round((GroundOf(a) - target).To2D().magnitude, 3);
            row["finalHeight"] = product.OwnedAltitude(a);
            row["trackedAfter"] = TrackedWalk();
            row["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            row["remainingAfter"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
            row["message"] = product.PlayerMessage;
            // The fresh order: a height key on the same turn (or the next one if this one is spent).
            if (!(bool)row["sameTurn"] || turn.GetRemainingTime() < .3f)
            {
                TurnController next = null;
                yield return PlaytestNextFlyerTurn(a, turn, t => next = t);
                row["followUpTurn"] = next != null && next.Unit == a && ReferenceEquals(CurrentTurn, next) ? "next" : "none";
            }
            else row["followUpTurn"] = "same";
            var follow = Outcome(a, "ascend", row, "followUp");
            yield return Seconds(1f);
            row["followUpAccepted"] = follow?.Accepted == true;
            row["followUpHeight"] = product.OwnedAltitude(a);
        }

        // The ordered crossing: one player's move from the click to the end, held once (a descent or a landing), positions on the
        // entry side (≥ 0.3 m before the plane), then inside the opening (within 0.3 m of the plane, within 0.8 m of its centre),
        // then on the exit side (≥ 0.3 m past it), in that order and never back; the height inside the opening no higher than
        // where it was held and lower than the start; the end within 0.6 m of the clicked point; the fresh order accepted.
        private static bool PassageCrossed(JObject row)
        {
            if (!(row["trace"] is JArray trace) || ((JArray)row["moves"]).Count != 1 || (string)((JArray)row["moves"])[0] != (string)row["walk"]) return false;
            if ((int)row["descents"] + (int)row["landings"] != 1) return false;
            int entry = -1, inside = -1, exit = -1;
            float insideHeight = 9f;
            for (int i = 0; i < trace.Count; i++)
            {
                float s = (float)trace[i][1], lat = (float)trace[i][2], h = (float)trace[i][3];
                if (s <= -.3f && inside < 0) entry = i;
                if (Math.Abs(s) < .3f && lat < .8f && entry >= 0 && exit < 0) { if (inside < 0) inside = i; insideHeight = Math.Min(insideHeight, h < 0f ? 0f : h); }
                if (s >= .3f && inside >= 0 && exit < 0) exit = i;
                if (exit >= 0 && s < .3f - .05f) return false;
            }
            float start = (float)row["startHeight"];
            return entry >= 0 && inside > entry && exit > inside && insideHeight < start - .05f
                && (float)row["finalToTarget"] <= .6f && (bool)row["followUpAccepted"];
        }

        // Stop or another unit's command once the walk goes on after the descent.
        private IEnumerator PassageInterrupt(UnitEntityData a, UnitEntityData b, TurnController turn, Vector3 screen, Vector3 target, string cell, JObject row)
        {
            int descents = (int?)product.Optional("NativePassageDescents") ?? 0, landings = (int?)product.Optional("NativePassageLandings") ?? 0;
            var click = new JObject();
            row["click"] = click;
            yield return PlayerClickAt(screen, .15f, click);
            yield return null;
            var walkMove = a.Commands.Move;
            row["walk"] = CommandId(walkMove);
            row["clicked"] = walkMove != null && walkMove.CreatedByPlayer && !walkMove.IsFinished;
            float limit = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < limit && ((int?)product.Optional("NativePassageDescents") ?? 0) == descents
                && ((int?)product.Optional("NativePassageLandings") ?? 0) == landings)
                yield return null;
            row["held"] = ((int?)product.Optional("NativePassageDescents") ?? 0) + ((int?)product.Optional("NativePassageLandings") ?? 0) - descents - landings;
            Vector3 anchor = GroundOf(a);
            limit = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < limit && (GroundOf(a) - anchor).To2D().magnitude < .15f) yield return null;
            row["resumed"] = (int)row["held"] == 1 && walkMove != null && ReferenceEquals(walkMove, a.Commands.Move) && !walkMove.IsFinished
                && (GroundOf(a) - anchor).To2D().magnitude >= .15f;
            row["trackedBefore"] = TrackedWalk();
            if (!(bool)row["resumed"]) yield break;
            if (cell == "stop")
            {
                Game.Instance.UI.SelectionManager.Stop();
                yield return Frames(3);
                Vector3 at = GroundOf(a);
                row["trackedAfter"] = TrackedWalk();
                row["walkFinished"] = walkMove.IsFinished;
                yield return Seconds(1.5f);
                row["afterStop"] = Math.Round((GroundOf(a) - at).To2D().magnitude, 3);
                row["moveAfter"] = CommandId(a.Commands.Move);
                var next = Outcome(a, "ascend", row, "afterStopOrder");
                yield return Seconds(1f);
                row["nextAccepted"] = next?.Accepted == true;
            }
            else
            {
                bool bPresent = b != null && b.IsInGame && b.View != null && b != a;
                row["otherPresent"] = bPresent;
                if (bPresent)
                {
                    Vector3 bTo = Node(GroundOf(b) + Vector3.Cross(Vector3.up, normalOf(target - GroundOf(b))) * 1.5f);
                    var other = new UnitMoveTo(bTo, .3f) { CreatedByPlayer = true };
                    b.Commands.Run(other);
                    row["otherCommand"] = CommandId(other);
                    yield return Frames(3);
                    row["trackedAfterOther"] = TrackedWalk();
                    row["sameWalkAfterOther"] = ReferenceEquals(walkMove, a.Commands.Move) && !walkMove.IsFinished;
                }
                limit = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < limit && !walkMove.IsFinished) yield return null;
                yield return Seconds(.5f);
                row["finalToTarget"] = Math.Round((GroundOf(a) - target).To2D().magnitude, 3);
                row["walkResult"] = walkMove.IsFinished ? walkMove.Result.ToString() : "running";
                row["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            }
        }

        private static Vector3 normalOf(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private static bool Tracks(JObject row, string key) => ((string)row[key] ?? "").StartsWith((string)row["walk"] + " current", StringComparison.Ordinal);

        private static bool PassageStopped(JObject row) =>
            Tracks(row, "trackedBefore") && (string)row["trackedAfter"] == "none" && (bool)row["walkFinished"] && (float)row["afterStop"] < .1f
            && (string)row["moveAfter"] == CommandId(null) && (bool)row["nextAccepted"];

        private static bool PassageKept(JObject row) =>
            Tracks(row, "trackedBefore") && (bool?)row["otherPresent"] == true && Tracks(row, "trackedAfterOther") && (bool)row["sameWalkAfterOther"]
            && (float)row["finalToTarget"] <= .6f;
    }
}
