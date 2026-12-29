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

        private const string PassageWalkName = "passage walk: a plain turn-based click beyond the tavern's doorway is the game's own walk, carried by that same walk with its positions ordered entry side, inside the measured opening, exit side, to the clicked point: held once for Flight's descent or landing where the doorway needs it, else at an unchanged height; a fresh order follows";
        private const string ArchWalkName = "passage arch walk: a plain turn-based click beyond Vordakai's arch from 2.5 m is the game's own walk, held once for Flight's descent (no landing) and carried on by that same walk, which Flight still holds as the player's, ordered south of the arch, under it, north of it, lower under it than at the start, to the clicked point; a fresh order follows";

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
            record["pilotSwitch"] = product.SetPilot(false);
            product.SetDestinationControls(false);
            yield return PassageTavern(a, record);
            yield return PassageArch(a, b, record);
            evidence.WriteJson("passage-walk", record);
        }

        private void ClearBystanders()
        {
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
        }

        // A · the tavern's low doorway (TV5 → TV3 → TV6): no hover fits it from the room's indoor height (s20-1 20261229T161412Z:
        // Flight landed on the near side and the same walk went on through), so its walk is traversal and landing only.
        private IEnumerator PassageTavern(UnitEntityData a, JObject record)
        {
            var tavern = new JObject();
            record["tavern"] = tavern;
            yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "TV5"), tavern);
            if (!(bool)tavern["loaded"]) { Check("passage walk setup: tavern loaded", false, tavern); yield break; }
            ClearBystanders();
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backSide = Floor("TV6"), common = Floor("TV1");
            Vector3 normal = backSide - doorSide;
            normal.y = 0f;
            normal.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, normal);
            // s20-1: TV3 is an estimate (the walk crossed about 1 m to its side): the opening and the wall are measured.
            var opening = MeasureOpening(doorway, normal, across);
            tavern["opening"] = opening;
            Vector3 plane = doorway + normal * (float)opening["plane"] + across * (float)opening["centre"];
            float Signed(Vector3 p) => Vector3.Dot(p - plane, normal);
            float Lateral(Vector3 p) => Math.Abs(Vector3.Dot(p - plane, across));
            tavern["plane"] = new JObject { ["point"] = Xyz(plane), ["normal"] = Xyz(normal), ["entrySigned"] = Math.Round(Signed(doorSide), 3),
                ["exitSigned"] = Math.Round(Signed(backSide), 3) };
            Vector3 start = Node(plane - normal * 2.2f);
            // Codex R1-F3: the route to TV2 (the back room), as the mission names it; TV6 is the doorway's back-room side.
            Vector3 target = Node(Floor("TV2"));
            tavern["start"] = Xyz(start);
            tavern["target"] = Xyz(target);
            StartInjector();
            var walk = new JObject { ["openingMeasured"] = opening["measured"], ["openingHalf"] = opening["half"], ["lintel"] = opening["lintel"] };
            tavern["walk"] = walk;
            TurnController turn = null;
            UnitEntityData enemy = null;
            yield return PassageFight(a, start, doorSide + (common - doorSide).normalized * 2f, walk, new[] { 1.6f, 1.5f, 1.4f, 1.3f, 1.2f, 1.1f, 1f, .9f }, false,
                (t, e) => { turn = t; enemy = e; });
            bool ready = PassageReady(a, turn, walk, .8f) && Signed(doorSide) < 0f && Signed(backSide) > 0f;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(target);
            bool emptyFloor = PointerOnFloor(screen, walk);
            Check("passage walk setup: a Wings flyer alone selected at the tavern's indoor height on its own turn, the pilot and destination controls off, the pointer on empty floor beyond the doorway",
                ready && emptyFloor, walk);
            if (ready && emptyFloor)
            {
                yield return PassageTraverse(a, turn, screen, target, Signed, Lateral, walk);
                CheckWhen((bool?)walk["clicked"] == true, "the plain click made the flyer's own move", PassageWalkName, () => PassageCrossed(walk, false), walk);
            }
            if (enemy != null) yield return EndCombatHere(enemy);

            // Codex R1-F3: the mandatory landing case. No hover fits a path along the jamb (s20-1): from 2.2 m before the estimated
            // doorway point, toward TV2, then (if that path clears) toward TV6 as s20-1 did; each attempt recorded. Credited: one
            // landing completed on the near side (grounded at every reading inside the opening), the same walk across the plane in
            // order, a grounded end on the clicked point, the fresh order.
            Vector3 jambStart = Node(doorway - normal * 2.2f);
            var landing = new JObject();
            tavern["landing"] = landing;
            var attempts = new JArray();
            landing["attempts"] = attempts;
            foreach (Vector3 goal in new[] { target, Node(backSide) })
            {
                var row = new JObject { ["openingMeasured"] = opening["measured"], ["openingHalf"] = opening["half"], ["goal"] = Xyz(goal), ["start"] = Xyz(jambStart) };
                attempts.Add(row);
                turn = null;
                enemy = null;
                yield return PassageFight(a, jambStart, doorSide + (common - doorSide).normalized * 2f, row, new[] { 1.6f, 1.5f, 1.4f, 1.3f, 1.2f, 1.1f, 1f, .9f }, false,
                    (t, e) => { turn = t; enemy = e; });
                Vector3 goalScreen = Game.GetCamera().WorldToScreenPoint(goal);
                bool cellReady = PassageReady(a, turn, row, .8f) && PointerOnFloor(goalScreen, row);
                if (cellReady) yield return PassageTraverse(a, turn, goalScreen, goal, Signed, Lateral, row);
                if (enemy != null) yield return EndCombatHere(enemy);
                if ((int?)row["landings"] == 1) break;
            }
            var landed = (JObject)attempts.Last;
            CheckWhen((bool?)landed["clicked"] == true && (int?)landed["landings"] == 1, "a path along the jamb on which Flight lands for the doorway (the plain click made the flyer's own move)",
                "passage walk landing: where no hover fits the doorway, the plain click's own walk is held once for a landing on the near side, goes on grounded across the opening in order to the clicked point, and a fresh order follows",
                () => PassageLanded(landed), landed);
        }

        // The landing case: one landing and no descent, every reading inside the opening grounded (the landing completed before the
        // plane), the ordered crossing, a grounded end within 0.6 m of the clicked point, the same move throughout, the fresh order.
        private static bool PassageLanded(JObject row)
        {
            if (!(row["trace"] is JArray trace) || ((JArray)row["moves"]).Count != 1 || (string)((JArray)row["moves"])[0] != (string)row["walk"]) return false;
            if ((int)row["landings"] != 1 || (int)row["descents"] != 0 || row["finalHeight"]?.Type != JTokenType.Null) return false;
            float half = (float)row["openingHalf"];
            int entry = -1, inside = -1, exit = -1;
            for (int i = 0; i < trace.Count; i++)
            {
                float s = (float)trace[i][1], lat = (float)trace[i][2], h = (float)trace[i][3];
                if (s <= -.3f && inside < 0) entry = i;
                if (Math.Abs(s) < .3f && lat <= half && entry >= 0 && exit < 0)
                {
                    if (inside < 0) inside = i;
                    if (h >= 0f) return false;
                }
                if (s >= .3f && inside >= 0 && exit < 0) exit = i;
                if (exit >= 0 && s < .3f - .05f) return false;
            }
            return entry >= 0 && inside > entry && exit > inside && (float)row["finalToTarget"] <= .6f && (bool)row["followUpAccepted"];
        }

        // B · Vordakai's arch from 2.5 m (South → North): a lower hover fits, so the walk is held for a descent and goes on airborne,
        // still the player's. The materially new setup against s18-p1a/p1b: the surprise window settled before the opponent and
        // before the fight (as the tavern's fights), the flyer's second turn taken, and the turn required to stay the flyer's for
        // a second before the click.
        private IEnumerator PassageArch(UnitEntityData a, UnitEntityData b, JObject record)
        {
            var arch = new JObject();
            record["arch"] = arch;
            var site = CeilingPoints.All.Single(p => p.Id == "VT2");
            yield return VisitPoint(site, arch);
            if (!(bool)arch["loaded"]) { Check("passage arch setup: Vordakai's arch loaded", false, arch); yield break; }
            ClearBystanders();
            // s20-3..s20-7: the fights in about the first two minutes after the arch's area loads lose the flyer's turn before the
            // click (no unit acting, or the ally), the later ones hold it; s20-5 FA, whose fights each began after 60 s of real time
            // paused, held every turn. The area is left paused for 90 s of real time before the first (settling) fight.
            Game.Instance.IsPaused = true;
            float settled = Time.realtimeSinceStartup;
            yield return SecondsRealtime(90f);
            arch["settleSeconds"] = Math.Round(Time.realtimeSinceStartup - settled, 1);
            Vector3 normal = North - South;
            normal.y = 0f;
            normal.Normalize();
            Vector3 under = new Vector3(site.X, site.Y, site.Z);
            if (Beneath(under, site.Y, out RaycastHit underHit)) under = underHit.point;
            Vector3 across = Vector3.Cross(Vector3.up, normal);
            float Signed(Vector3 p) => Vector3.Dot(p - under, normal);
            float Lateral(Vector3 p) => Math.Abs(Vector3.Dot(p - under, across));
            Vector3 target = Node(North + normal * 2.5f);
            Vector3 enemyAt = South - normal * 6f;
            arch["plane"] = new JObject { ["point"] = Xyz(under), ["normal"] = Xyz(normal), ["southSigned"] = Math.Round(Signed(South), 3), ["targetSigned"] = Math.Round(Signed(target), 3) };
            StartInjector();
            ObserveRouteCallbacks();
            arch["delayInstalled"] = InstallRouteAnswerDelay();
            var heights = new[] { 2.5f };

            // s20-3..s20-6: the first fight after the arch's area loads lost the flyer's turn before the click in 5 of 8 runs (every
            // CotW run), the later fights in 1 of 32. A settling fight of the same setup runs first and judges no cell; its own
            // turn reading is recorded.
            var settle = new JObject();
            arch["settlingFight"] = settle;
            TurnController settleTurn = null;
            UnitEntityData settleEnemy = null;
            yield return PassageFight(a, South, enemyAt, settle, heights, true, (t, e) => { settleTurn = t; settleEnemy = e; });
            settle["ready"] = PassageReady(a, settleTurn, settle, 2.3f);
            if (settleEnemy != null) yield return EndCombatHere(settleEnemy);

            var walk = new JObject { ["openingMeasured"] = true, ["openingHalf"] = 9f };
            arch["walk"] = walk;
            TurnController turn = null;
            UnitEntityData enemy = null;
            yield return PassageFight(a, South, enemyAt, walk, heights, true, (t, e) => { turn = t; enemy = e; });
            bool ready = PassageReady(a, turn, walk, 2.3f) && Signed(South) < 0f && Signed(target) > 0f;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(target);
            bool emptyFloor = PointerOnFloor(screen, walk);
            Check("passage arch setup: a Wings flyer alone selected at 2.5 m south of the arch on its own turn (its second, held for a second), the pilot and destination controls off, the pointer on empty floor north of it",
                ready && emptyFloor, walk);
            if (ready && emptyFloor)
            {
                yield return PassageTraverse(a, turn, screen, target, Signed, Lateral, walk);
                CheckWhen((bool?)walk["clicked"] == true, "the plain click made the flyer's own move", ArchWalkName, () => PassageCrossed(walk, true), walk);
            }
            if (enemy != null) yield return EndCombatHere(enemy);

            // The Ctrl return during the walk going on after the descent: in time, then late (s18-walk-owner's samples).
            descentFar = null;
            descentMinHeight = 2.3f;
            var samples = new JObject();
            arch["descent"] = samples;
            foreach (string sample in new[] { "inTime", "late" })
            {
                var setup = new JObject();
                samples[sample + "Setup"] = setup;
                turn = null;
                enemy = null;
                yield return PassageFight(a, South, enemyAt, setup, heights, true, (t, e) => { turn = t; enemy = e; });
                // Codex R1-F7: the return's outbound walk is clicked through the game's pointer on empty floor (on screen).
                bool sampleReady = PassageReady(a, turn, setup, 2.3f) && (bool)arch["delayInstalled"]
                    && PointerOnFloor(Game.GetCamera().WorldToScreenPoint(target), setup);
                setup["ready"] = sampleReady;
                if (!sampleReady) CheckWhen(false, "the flyer at 2.5 m south of the arch on its own turn, held for a second, the pilot off, route answers delayable",
                    "direct reversal: descent " + sample, () => false, setup);
                else
                {
                    var input = new DestinationSample { Ground = South, Y = Screen.height * .35f };
                    AimInjector.Destination = input;
                    yield return Frames(5);
                    yield return ReverseTurn(a, turn, input, false, false, samples, sample, "descent");
                    AimInjector.Destination = null;
                }
                if (enemy != null) yield return EndCombatHere(enemy);
            }

            // Stop during the continuing walk, and another unit's command during it.
            foreach (string cell in new[] { "stop", "other" })
            {
                var row = new JObject();
                arch[cell] = row;
                turn = null;
                enemy = null;
                yield return PassageFight(a, South, enemyAt, row, heights, true, (t, e) => { turn = t; enemy = e; });
                bool cellReady = PassageReady(a, turn, row, 2.3f);
                screen = Game.GetCamera().WorldToScreenPoint(target);
                cellReady &= PointerOnFloor(screen, row);
                string name = cell == "stop"
                    ? "passage walk stop: Stop during the walk going on after the descent ends it there and Flight no longer holds it as the player's; nothing more is carried out and a new order is taken"
                    : "passage walk other unit: another unit's command during the walk leaves it the flyer's, tracked and carried on to the clicked point";
                if (cellReady) yield return PassageInterrupt(a, b, turn, screen, target, cell, row);
                CheckWhen(cellReady && (bool?)row["resumed"] == true && (cell == "stop" || (bool?)row["otherAccepted"] == true),
                    cell == "stop" ? "the flyer's own turn and the walk going on after the descent" : "the flyer's own turn, the walk going on after the descent, and the other unit's command accepted", name,
                    () => cell == "stop" ? PassageStopped(row) : PassageKept(row), row);
                if (enemy != null) yield return EndCombatHere(enemy);
            }
        }

        private static bool PointerOnFloor(Vector3 screen, JObject row)
        {
            bool onScreen = screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen);
            var sees = onScreen ? PointerSees(screen) : null;
            row["pointerBefore"] = sees;
            row["onScreen"] = onScreen;
            return (string)sees?["handler"] == "ClickGroundHandler";
        }

        // The doorway measured: horizontal rays at 1 m along the crossing normal, every 10 cm across ±3 m of the estimated point,
        // from 1.5 m before it and from 1.5 m past it back; the open run nearest the estimate is the opening (its centre and
        // half-width across), the wall's two faces where the rays beside it stop (the crossing plane midway).
        private static JObject MeasureOpening(Vector3 doorway, Vector3 normal, Vector3 across)
        {
            var row = new JObject();
            var open = new List<float>();
            var front = new List<float>();
            var back = new List<float>();
            var pattern = new System.Text.StringBuilder();
            for (int i = -30; i <= 30; i++)
            {
                float l = i * .1f;
                Vector3 o = doorway + across * l + Vector3.up;
                bool f = Physics.Raycast(o - normal * 1.5f, normal, out RaycastHit fh, 3f, NativeProbe.GroundMask);
                bool r = Physics.Raycast(o + normal * 1.5f, -normal, out RaycastHit rh, 3f, NativeProbe.GroundMask);
                if (!f && !r) open.Add(l);
                if (f) front.Add(fh.distance - 1.5f);
                if (r) back.Add(1.5f - rh.distance);
                pattern.Append(!f && !r ? '.' : '#');
            }
            row["pattern"] = pattern.ToString();
            // The contiguous open run nearest 0.
            float bestLo = 0f, bestHi = -1f, bestGap = 99f;
            for (int k = 0; k < open.Count; )
            {
                int j = k;
                while (j + 1 < open.Count && open[j + 1] - open[j] < .15f) j++;
                float lo = open[k], hi = open[j];
                float gap = lo <= 0f && hi >= 0f ? 0f : Math.Min(Math.Abs(lo), Math.Abs(hi));
                if (gap < bestGap) { bestGap = gap; bestLo = lo; bestHi = hi; }
                k = j + 1;
            }
            bool measured = bestHi >= bestLo && bestHi - bestLo >= .4f && front.Count > 0 && back.Count > 0;
            row["measured"] = measured;
            row["centre"] = measured ? Math.Round((bestLo + bestHi) / 2f, 3) : 0.0;
            row["half"] = measured ? Math.Round((bestHi - bestLo) / 2f, 3) : 0.0;
            float frontFace = front.Count > 0 ? front.Min() : 0f, backFace = back.Count > 0 ? back.Max() : 0f;
            row["frontFace"] = Math.Round(frontFace, 3);
            row["backFace"] = Math.Round(backFace, 3);
            row["plane"] = measured ? Math.Round((frontFace + backFace) / 2f, 3) : 0.0;
            // s20-2: the lintel's height above the floor at the opening's centre (an upward ray from 0.2 m), recorded beside the walk.
            Vector3 centre = doorway + normal * (float)row["plane"] + across * (float)row["centre"] + Vector3.up * .2f;
            row["lintel"] = measured && Physics.Raycast(centre, Vector3.up, out RaycastHit lintel, 6f, NativeProbe.GroundMask) ? (JToken)Math.Round(.2f + lintel.distance, 3) : null;
            return row;
        }

        private static JArray Xyz(Vector3 p) => new JArray(Math.Round(p.x, 3), Math.Round(p.y, 3), Math.Round(p.z, 3));

        // A fight of its own on the common-room side: the flyer placed, lifted to the room's indoor height (the highest of a
        // descending series Flight accepts), the opponent 2 m toward the common room, as `s16-passage-turn` begins its fight.
        private IEnumerator PassageFight(UnitEntityData a, Vector3 start, Vector3 enemyAt, JObject row, float[] heights, bool secondTurn,
            Action<TurnController, UnitEntityData> found)
        {
            // s20-3 (CotW 20261229T165120Z): a fight that lost the flyer's turn had not ended when the next setup began, and the
            // flyer was not controllable there; each fight begins once the previous one is over (the wait recorded).
            float ended = 0f;
            for (; ended < 20f && Game.Instance.Player.IsInCombat; ended += .25f) yield return SecondsRealtime(.25f);
            row["previousCombatWait"] = ended;
            row["previousCombatOver"] = !Game.Instance.Player.IsInCombat;
            yield return WorldStart(a, start, "s20-passage");
            // s20-4 (both stacks): after the arch's area loaded the flyer was not directly controllable for a while (its selection
            // empty at its turn, takeoffs refused "only controllable party members can fly"), then was again; each fight begins
            // once it is controllable in the game's default mode (the wait recorded; s20-5 waited before WorldStart's unpause).
            float control = 0f;
            for (; control < 60f && !(a.IsDirectlyControllable && Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Default); control += .25f)
                yield return SecondsRealtime(.25f);
            row["controlWait"] = control;
            row["controllable"] = a.IsDirectlyControllable;
            row["mode"] = Game.Instance.CurrentMode.ToString();
            Unarmour(a, row);
            Outcome(a, "ascend", row, "takeoff");
            yield return Seconds(1.5f);
            var climbs = new JArray();
            row["climbs"] = climbs;
            foreach (float h in heights)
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
            if (secondTurn && turn?.Unit == a)
            {
                TurnController next = null;
                yield return PlaytestNextFlyerTurn(a, turn, t => next = t);
                turn = next;
                row["secondTurn"] = turn?.Unit == a;
            }
            Select(a);
            Focus(a);
            yield return Seconds(.5f);
            // The turn held: the flyer's for a full second before anything is clicked (s18-p1b: by the click the turn had moved on).
            bool held = turn?.Unit == a;
            for (float w = 0f; w < 1f && held; w += .1f)
            {
                yield return Seconds(.1f);
                held = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            }
            row["turnHeld"] = held;
            if (!held) row["turnTakenBy"] = CurrentTurn?.Unit?.CharacterName ?? "none";
            row["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName).Cast<object>().ToArray());
            found(turn, enemy);
        }

        private bool PassageReady(UnitEntityData a, TurnController turn, JObject row, float minHeight)
        {
            float height = product.OwnedAltitude(a) ?? 0f;
            row["heightAtTurn"] = height;
            row["ownTurn"] = turn != null && turn.Unit == a && ReferenceEquals(CurrentTurn, turn);
            var selected = Game.Instance.UI.SelectionManager.SelectedUnits;
            return TurnBasedReady() && (bool)row["ownTurn"] && (bool?)row["turnHeld"] == true && height >= minHeight && !product.PilotEnabled && !product.DestinationControls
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

        // The ordered crossing: one player's move from the click to the end, held once (the tavern: a descent or a landing; the
        // arch: a descent, no landing), positions on the entry side (>= 0.3 m before the plane), then inside the opening (within
        // 0.3 m of the plane and within the measured half-width of its centre), then on the exit side (>= 0.3 m past it), in that
        // order and never back; the height inside the opening lower than the start; at the arch every walking reading up to the
        // exit side tracked by Flight as that walk, current; the end within 0.6 m of the clicked point; the fresh order accepted.
        private static bool PassageCrossed(JObject row, bool arch)
        {
            if (!(row["trace"] is JArray trace) || ((JArray)row["moves"]).Count != 1 || (string)((JArray)row["moves"])[0] != (string)row["walk"]) return false;
            int holds = (int)row["descents"] + (int)row["landings"];
            if (arch ? (int)row["descents"] != 1 || (int)row["landings"] != 0 : holds > 1) return false;
            if ((bool?)row["openingMeasured"] != true) return false;
            float half = (float)row["openingHalf"];
            string tracked = (string)row["walk"] + " current";
            int entry = -1, inside = -1, exit = -1;
            float insideHeight = 9f;
            for (int i = 0; i < trace.Count; i++)
            {
                float s = (float)trace[i][1], lat = (float)trace[i][2], h = (float)trace[i][3];
                if (arch && exit < 0 && (string)trace[i][4] != "none" && (string)trace[i][5] != tracked) return false;
                if (s <= -.3f && inside < 0) entry = i;
                if (Math.Abs(s) < .3f && lat <= half && entry >= 0 && exit < 0) { if (inside < 0) inside = i; insideHeight = Math.Min(insideHeight, h < 0f ? 0f : h); }
                if (s >= .3f && inside >= 0 && exit < 0) exit = i;
                if (exit >= 0 && s < .3f - .05f) return false;
            }
            float start = (float)row["startHeight"];
            // A hold lowers the flyer through the opening; with none (s20-2: the doorway's centre clears the indoor limit) the
            // height through it stays as it was.
            bool height = holds == 1 ? insideHeight < start - .05f : insideHeight >= start - .02f;
            return entry >= 0 && inside > entry && exit > inside && height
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
                row["walkResult"] = walkMove.IsFinished ? walkMove.Result.ToString() : "running";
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
                    // Codex R1-F6: the other unit's own command accepted (running on its list, or finished in success).
                    row["otherAccepted"] = b.Commands.Raw.Contains(other) && !other.IsFinished || other.IsFinished && other.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success;
                    row["otherResult"] = other.IsFinished ? other.Result.ToString() : "running";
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
