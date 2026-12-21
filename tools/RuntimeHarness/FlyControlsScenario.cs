using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage D round 3 (Codex R1-F7 on PR #39): the player's controls and the world fallbacks on the Fly spell,
    /// not on Wings. A Wizard recruit casts Fly on the wingless main character through the game's own cast; then the
    /// qualified Wings scenarios' own cells run on that spell flight, with the spell's prices where a cell has a price:
    /// <list type="bullet">
    /// <item>"s13-fly-controls-open" (pilot off) and "s13-fly-controls-pilot-open" (pilot on): the experimental destination
    /// controls' cells of "s09-destinations" (the grounded PageUp takeoff, the ordinary level click, the PageUp/PageDown
    /// preview over the flyer, the Page keys' fallback, the first Ctrl+wheel edit, level, vertical and combined orders in
    /// turn-based combat with their forecasts and debits, a changed approval refused and recovered, cancels, unclaimed
    /// Shift/UI input, delayed routes and the native handover), then the spell's price table (level 4 m; 4 m forward and
    /// 2 m up; 2 m straight up; 4 m straight down, carried out; 4 m forward and 2 m down), each previewed with its quote
    /// against the spell's formula and cancelled with nothing spent;</item>
    /// <item>"s13-fly-pad-open": in gamepad mode, the "s09-pad-floor" cells (entry and takeoff, cursor, forced close,
    /// pending cancel, a refused roof, approval and recovery, vertical, level and combined orders, landing, exit);</item>
    /// <item>"s13-fly-realtime-open": the existing grounded fallback for real-time combat on the spell: an aimed order under
    /// way when real-time combat starts is ended and the flyer landed, the spell going on; the Fly command refused in
    /// real-time combat; the combat switched to turn-based, where the command takes off on the flyer's turn; switched back to
    /// real time, which lands it again.</item>
    /// </list>
    /// Input tier: the product's input injection (mouse, keys, wheel) and injected Rewired buttons and axes; the moves are
    /// the game's own; the pilot's dice are fixed at 20 by the harness where a check is rolled. Physical input is not
    /// observed. The flight-source watch requires every takeoff bound to the very Fly effect on the flyer and no Wings grant.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // The spell's prices for the reused destination and pad cells (FLY-SPELL.md, "Height prices"): up H + 2V with the
        // pilot off and max(H, V) + V with it on; down H + V/2 off and max(H, V/2) on. Off: the Wings' Sprint 8 prices.
        private bool flySpellPrices;

        // The gamepad cells cast the spell instead of granting the Wings.
        private bool padFlySpell;

        // The stack's Fly buff the flyer's effect uses (from the cast's own effect), for the source watch.
        private string flySpellBuff;

        private static float SpellUpPrice(float h, float v, bool pilot) => pilot ? Math.Max(h, v) + v : h + 2f * v;

        private static float SpellDownPrice(float h, float v, bool pilot) => pilot ? Math.Max(h, v / 2f) : h + v / 2f;

        private IEnumerator FlyControls(UnitEntityData a, UnitEntityData b, bool pilot)
        {
            var record = new JObject { ["pilot"] = pilot };
            stages.Add(new JObject { ["label"] = "fly-controls", ["record"] = record });
            yield return FlySpellSetup(a, record);
            if (flySpellBuff == null) yield break;
            yield return WithSourceWatch(CombatGlide(a, b, pilot, destinations: true, flySpell: true), a, b, () => flySpellBuff);
        }

        // The Fly controls' recipient and the setup cast's effect instance, stamped on each control cell's record (Codex R2-F1
        // of stage D, round 4); null outside those scenarios.
        private string controlsRecipient, controlsInstance;

        private static readonly string[] ControlCellPrefixes = { "destination ", "fly price table:", "pad order", "pad landing:", "fly realtime" };

        /// <summary>A control cell's record carries the recipient and the setup cast's instance it was measured on.</summary>
        private void StampControlCell(string name, JToken data)
        {
            if (controlsRecipient == null || !ControlCellPrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal))) return;
            foreach (JObject cell in data is JArray rows ? rows.OfType<JObject>() : data is JObject one ? new[] { one } : new JObject[0])
            {
                cell["unit"] = controlsRecipient;
                cell["effectInstance"] = controlsInstance;
            }
        }

        private IEnumerator FlyPad(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-pad", ["record"] = record });
            padFlySpell = true;
            flySpellPrices = true;
            yield return WithSourceWatch(PadDestinationRun(a, b, false, false, "s13-fly-pad"), a, b, () => flySpellBuff);
            record["flySpellBuff"] = flySpellBuff;
        }

        /// <summary>
        /// The Wizard's Fly on the main character (no Wings), checked grounded on that effect with the stack's buff recorded;
        /// from here the destination cells price at the spell's rates.
        /// </summary>
        private IEnumerator FlySpellSetup(UnitEntityData a, JObject record)
        {
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            string[] effects = product.FlyEffects(a);
            string[] effect = effects.Length == 1 ? effects[0].Split('|') : null;
            record["caster"] = wizard?.UniqueId;
            record["recipient"] = a.UniqueId;
            record["effects"] = new JArray(effects);
            record["grantedWings"] = wingsGrants.Count;
            record["groundedAfterCast"] = LandedState(a);
            // Round 4 (Codex R2-F1 of stage D): from here every control cell names its actor and the bound effect instance.
            record["dRound"] = 4;
            controlsRecipient = a.UniqueId;
            controlsInstance = effect != null && effect.Length >= 10 ? effect[9] : null;
            bool ok = wizard != null && effect != null && effect.Length >= 10 && effect[2] == wizard.UniqueId && effect[3] == "5"
                && wingsGrants.Count == 0 && LandedState(a);
            Check("fly controls setup: a Wizard's Fly on the wingless main character at caster level 5 (one effect, its caster the Wizard), the recipient still on the ground", ok, record);
            if (!ok) yield break;
            flySpellBuff = effect[1];
            flySpellPrices = true;
        }

        /// <summary>
        /// The mission's price table on the spell, on the flyer's turn: each order previewed with the experimental controls
        /// (a hover, Ctrl+wheel detents, Page keys), its quote checked against the spell's formula and the route it shows,
        /// then cancelled with nothing spent or rolled; the straight 4 m descent is carried out for exactly its quote.
        /// </summary>
        private IEnumerator FlyPriceTable(UnitEntityData a, TurnController turn, Vector3 home, Vector3 dir, bool pilot, JObject record)
        {
            var sample = new DestinationSample();
            AimInjector.Destination = sample;
            var rows = new JArray();
            record["priceTable"] = rows;
            Func<float> available = () => turn.GetRemainingTime() * a.CurrentSpeedMps;

            // The preceding handover just queued a native enemy click. Its
            // turn can still be current while it ends. Never measure a quote
            // against that controller or set up an enemy turn as the flyer.
            IEnumerator PositionRow(float from, bool fresh)
            {
                if (fresh)
                {
                    var previous = CurrentTurn;
                    if (previous?.Unit == a) yield return EndTurn(previous);
                    else previous = null;
                    int? prior = ForcedDice.Always;
                    TurnController next = null;
                    try
                    {
                        ForcedDice.Always = 20;
                        yield return FlyerTurn(a, previous, t => next = t);
                    }
                    finally { ForcedDice.Always = prior; }
                    if (next == null || next == previous) throw new InvalidOperationException("No fresh flyer turn for the price table");
                    turn = next;
                    Select(a);
                    yield return Seconds(.7f);
                }
                else yield return FlyerTurnNow(a, t => turn = t);

                if (turn?.Unit != a || turn != CurrentTurn) throw new InvalidOperationException("Price setup lost the flyer turn");
                yield return CombatPosition(a, turn, home, from);
                for (int i = 0; i < 40 && a.View.MovementAgent.IsReallyMoving; i++) yield return Seconds(.05f);
                yield return Frames(3);
                bool acting = turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting;
                if (!ScenarioChecks.PriceReady(turn == CurrentTurn && turn.Unit == a, acting && TurnBasedReady(),
                    a.View.MovementAgent.IsReallyMoving, available()))
                    throw new InvalidOperationException("Unsettled price setup: turn " + turn.Status + ", budget " + available());
            }

            IEnumerator Row(string name, float from, int wheel, int page, float forward, bool carry)
            {
                sample.Ctrl = false; sample.Wheel = 0; sample.Page = 0;
                sample.Ui = true; sample.Ground = null;
                yield return ClearPreview(sample);
                yield return PositionRow(from, rows.Count == 0);
                float start = product.OwnedAltitude(a) ?? -1f;
                float budget = available();
                int committed = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], moves = MoveOrderCounter.Count;
                Vector3 origin = GroundOf(a), point = origin;
                float[] incoming = forward > 0f ? product.TravelHeadingOf(a) : null;
                var courseChecks = new JArray();
                bool fellBack = false;
                string blockedReason = null;
                if (forward > 0f)
                {
                    // Exactly `forward` metres level from the flyer's own position, on clear ground, along the flyer's incoming
                    // heading this turn when it has one: the mission's table excludes bend fees, and with the pilot on a point
                    // off that heading adds a sharp-turn fee and a check (run 20261218T232353Z: 92 degrees off). A point is
                    // usable only if its previewed route is straight: the route within 1 cm of the point's distance and no bend
                    // or sharp turn in the label (run 20261219T014947Z: the point lay on the heading, the pathfinder went round
                    // something, 4.096 m with a 26 degree bend). With no incoming heading any course is a fresh start.
                    bool straight = false;
                    IEnumerable<Vector3> courses = incoming != null ? new[] { new Vector3(incoming[0], 0f, incoming[1]).normalized } : Directions(dir);
                    for (int pass = 0; pass < 2 && !straight; pass++)
                    {
                        if (pass == 1)
                        {
                            // The incoming heading's point was blocked or its route bent: a fresh turn of the flyer's has no
                            // incoming heading (test setup), then the first clear, straight course from the same home point.
                            fellBack = true;
                            sample.Ui = true; sample.Ground = null;
                            yield return ClearPreview(sample);
                            yield return PositionRow(from, true);
                            start = product.OwnedAltitude(a) ?? -1f;
                            budget = available();
                            committed = product.AimOrdersCommitted; rolls = product.PilotCheckCounts[0]; moves = MoveOrderCounter.Count;
                            origin = GroundOf(a);
                            incoming = product.TravelHeadingOf(a);
                            courses = Directions(dir);
                        }

                        foreach (Vector3 heading in courses)
                        {
                            Vector3 candidate = Node(origin + heading * forward);
                            var check = new JObject { ["pass"] = pass, ["heading"] = new JArray(heading.x, heading.z) };
                            courseChecks.Add(check);
                            if ((candidate - (origin + heading * forward)).To2D().magnitude > 0.2f)
                            {
                                check["result"] = "no clear node at the point";
                                continue;
                            }

                            point = candidate;
                            sample.Ui = false;
                            sample.Ground = point;
                            sample.X += 20f;
                            // The route for this point, not a previous one: wait for the preview's own ground to be this point.
                            for (int i = 0; i < 60 && !(product.AimRouteMetres.HasValue && SameDestination(product.AimGround, new[] { point.x, point.y, point.z })); i++) yield return null;
                            yield return Seconds(0.5f);
                            float distance = (point - origin).To2D().magnitude;
                            float routed = product.AimRouteMetres ?? -1f;
                            string shown = product.AimLabel ?? "";
                            bool bent = shown.Contains("sharp") || shown.Contains("bend") || shown.Contains("°");
                            check["pointDistance"] = distance;
                            check["routeMetres"] = routed;
                            check["label"] = shown;
                            straight = Math.Abs(routed - distance) <= 0.01f && !bent;
                            check["result"] = straight ? "straight" : routed < 0f ? "no route preview" : bent ? "the route bends" : "the route differs from the point distance";
                            if (straight) break;
                            blockedReason = (string)check["result"];
                            if (pass == 0 && incoming != null) break;
                        }
                    }
                }

                for (int i = 0; i < Math.Abs(wheel); i++)
                {
                    sample.Ctrl = true;
                    sample.Wheel = Math.Sign(wheel);
                    yield return Frames(3);
                }

                sample.Ctrl = false;
                for (int i = 0; i < Math.Abs(page); i++)
                {
                    sample.Page = Math.Sign(page);
                    yield return Frames(4);
                }

                yield return Seconds(0.6f);
                float rise = (product.AimTarget ?? -1f) - start;
                float h = forward > 0f ? product.AimRouteMetres ?? -1f : 0f;
                float expected = rise >= 0f ? SpellUpPrice(h, rise, pilot) : SpellDownPrice(h, -rise, pilot);
                var row = new JObject
                {
                    ["name"] = name, ["pilot"] = pilot, ["from"] = start, ["origin"] = new JArray(origin.x, origin.y, origin.z), ["point"] = new JArray(point.x, point.y, point.z),
                    ["pointDistance"] = (point - origin).To2D().magnitude,
                    ["incomingHeading"] = incoming == null ? null : new JArray(incoming[0], incoming[1]),
                    ["courseChecks"] = courseChecks, ["fellBack"] = fellBack, ["blockedReason"] = blockedReason,
                    ["offHeadingDegrees"] = incoming == null || forward <= 0f ? 0f : Vector3.Angle(new Vector3(incoming[0], 0f, incoming[1]), (point - origin).To2D().magnitude > 0.01f ? new Vector3(point.x - origin.x, 0f, point.z - origin.z) : Vector3.forward), ["target"] = product.AimTarget, ["sequence"] = product.AimSequenceName,
                    ["routeMetres"] = forward > 0f ? product.AimRouteMetres : 0f, ["quote"] = product.AimCostMetres, ["expected"] = expected,
                    ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel, ["available"] = budget, ["previewSpend"] = budget - available(),
                    ["previewRolls"] = product.PilotCheckCounts[0] - rolls,
                };
                rows.Add(row);
                if (carry)
                {
                    sample.Enter = sample.EnterHeld = true;
                    yield return Frames(5);
                    sample.EnterHeld = false;
                    yield return Seconds(2f);
                    row["spent"] = budget - available();
                    row["end"] = product.OwnedAltitude(a);
                }
                else
                {
                    // The cancel: the pointer off the ground (onto the bar), then Escape, waited for until the preview is gone.
                    sample.Ctrl = false; sample.Ui = true; sample.Ground = null;
                    yield return ClearPreview(sample);
                    row["spent"] = budget - available();
                    row["previewCleared"] = !product.AimActive;
                }

                row["committed"] = product.AimOrdersCommitted - committed;
                row["moves"] = MoveOrderCounter.Count - moves;
                row["rolls"] = product.PilotCheckCounts[0] - rolls;
            }

            // Mission table (pilot off / on): level 4 m costs 4; 4 m forward and 2 m up 8 / 6; 2 m straight up 4; 4 m straight
            // down 2; 4 m forward and 2 m down 5 / 4. Each quote is also checked against the formula for the route shown.
            yield return Row("level 4 m", 2.5f, 0, 0, 4f, false);
            yield return Row("4 m forward and 2 m up", 0.5f, 2, 0, 4f, false);
            yield return Row("2 m straight up", 0.5f, 0, 2, 0f, false);
            yield return Row("4 m straight down", 4.5f, 0, -4, 0f, true);
            yield return Row("4 m forward and 2 m down", 2.5f, -2, 0, 4f, false);
            float[] table = pilot ? new[] { 4f, 6f, 4f, 2f, 4f } : new[] { 4f, 8f, 4f, 2f, 5f };
            string[] kinds = { "MoveOnly", "Diagonal", "VerticalOnly", "VerticalOnly", "Diagonal" };
            float[] rises = { 0f, 2f, 2f, -4f, -2f };
            bool all = rows.Count == 5;
            for (int i = 0; all && i < 5; i++)
            {
                JObject row = (JObject)rows[i];
                float quote = (float?)row["quote"] ?? -1f;
                float route = (float?)row["routeMetres"] ?? -1f;
                bool carried = i == 3;
                string label = (string)row["label"] ?? "";
                // No bend fee of any kind for these rows (the mission's table excludes them): no sharp turn, bend or turning check.
                bool bendFree = !label.Contains("sharp") && !label.Contains("bend") && !label.Contains("°") && (float)row["offHeadingDegrees"] < 5f
                    && (i == 2 || i == 3 || Math.Abs(route - (float)row["pointDistance"]) <= 0.01f);
                row["bendFree"] = bendFree;
                bool ok = bendFree && (bool)row["allowed"] && (string)row["sequence"] == kinds[i]
                    && Math.Abs(((float?)row["target"] ?? -9f) - (float)row["from"] - rises[i]) < 0.01f
                    && Math.Abs(quote - (float)row["expected"]) < 0.05f && (i == 2 || i == 3 || (Math.Abs(route - 4f) < 0.2f && Math.Abs((float)row["pointDistance"] - 4f) < 0.2f))
                    && Math.Abs(quote - table[i]) < 0.25f && Math.Abs((float)row["previewSpend"]) < 0.002f && (int)row["previewRolls"] == 0
                    && (carried
                        ? (int)row["committed"] == 1 && (int)row["moves"] == 0 && Math.Abs((float)row["spent"] - quote) < 0.01f && Math.Abs(((float?)row["end"] ?? -1f) - 0.5f) < 0.01f
                        : (int)row["committed"] == 0 && (int)row["moves"] == 0 && Math.Abs((float)row["spent"]) < 0.002f && (bool)row["previewCleared"]);
                row["passed"] = ok;
                all &= ok;
            }

            Check("fly price table: on the spell (pilot " + (pilot ? "on" : "off") + ") level 4 m, 4 m forward and 2 m up, 2 m straight up, 4 m straight down and 4 m forward and 2 m down are each quoted at the spell's rates for the route shown (" + string.Join(", ", table.Select(x => x.ToString("0"))) + " for 4 m routes), nothing spent or rolled on a cancelled preview, the straight descent carried out for exactly its quote", all, rows);
        }

        /// <summary>Escape (held for a few frames) until the preview is gone, at most about a second.</summary>
        private IEnumerator ClearPreview(DestinationSample sample)
        {
            for (int attempt = 0; attempt < 4 && product.AimActive; attempt++)
            {
                sample.Escape = sample.EscapeHeld = true;
                yield return Frames(4);
                sample.EscapeHeld = false;
                for (int i = 0; i < 12 && product.AimActive; i++) yield return null;
            }
        }

        /// <summary>The existing grounded fallback for real-time combat, on the spell (see the class summary).</summary>
        private IEnumerator FlyRealTime(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-realtime", ["record"] = record });
            EnsureMoveOrderCounter();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyRealTime", () => LandIfHeld(a)));
            Unarmour(a, record);
            yield return FlySpellSetup(a, record);
            if (flySpellBuff == null) yield break;
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            record["turnBasedSettingBefore"] = turnBasedBefore;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreTurnBasedSetting", () => turnBased.CurrentValue = turnBasedBefore));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            Select(a);
            Focus(a);
            yield return Seconds(1f);

            // 1. Airborne on the spell with an aimed order under way when real-time combat starts.
            var start = new JObject();
            record["combatStart"] = start;
            start["takeoffClick"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            yield return ClimbToStageAltitude(a, start);
            start["onSpell"] = product.FlyingOnSpell(a);
            string effectBefore = product.FlyEffects(a).FirstOrDefault();
            start["effectBefore"] = effectBefore;
            Vector3 ground = GroundOf(a);
            Vector3? target = null;
            Vector3 heading = AwayFromCamera(a);
            foreach (Vector3 direction in Directions(AwayFromCamera(a)))
            {
                Vector3 candidate = Node(ground + direction * 6f);
                if ((candidate - (ground + direction * 6f)).To2D().magnitude > 0.4f) continue;
                target = candidate;
                heading = direction;
                break;
            }

            if (!target.HasValue || !((string)start["takeoffClick"] ?? "").Contains("flying at") || !ClimbedToStageAltitude(start) || product.FlyingOnSpell(a) != true)
            {
                start["error"] = target.HasValue ? "no spell flight at 3 m" : "no open 6 m route";
                Check("fly realtime start: real-time combat starting during an aimed order on the spell ended the order and landed the flyer, the spell going on (the same effect)", false, record);
                yield break;
            }

            yield return AimTo(a, target.Value, 0f, start, "preview");
            int ended = product.AimOrdersEndedByRelease;
            Vector3 from = a.Position;
            yield return ClickAim(start, "click");
            yield return ReleaseAim();
            for (float w = 0f; w < 8f && (a.Position - from).To2D().magnitude < 1f; w += 0.02f) yield return Seconds(0.02f);
            start["movedBeforeCombat"] = (a.Position - from).To2D().magnitude;
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, ground - heading * 5f);
            if (enemy == null)
            {
                start["error"] = "no enemy could be spawned";
                Check("fly realtime start: real-time combat starting during an aimed order on the spell ended the order and landed the flyer, the spell going on (the same effect)", false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            int frames = 0;
            for (; frames < 300 && (product.AimOrdersEndedByRelease == ended || product.OwnedAltitude(a).HasValue); frames++) yield return null;
            yield return Seconds(2f);
            string effectAfter = product.FlyEffects(a).FirstOrDefault();
            start["framesToEnd"] = frames;
            start["ordersEndedByRelease"] = product.AimOrdersEndedByRelease - ended;
            start["inCombat"] = Game.Instance.Player.IsInCombat;
            start["turnBasedCombat"] = TurnBasedReady();
            start["ownedHeight"] = product.OwnedAltitude(a);
            start["grounded"] = LandedUnit(a);
            start["lastOrder"] = product.AimLastOrder;
            start["effectAfter"] = effectAfter;
            start["moving"] = a.View.MovementAgent.IsReallyMoving;
            bool sameEffect = effectBefore != null && effectAfter != null && effectBefore.Split('|').Length >= 10 && effectAfter.Split('|').Length >= 10
                && effectBefore.Split('|')[9] == effectAfter.Split('|')[9] && effectBefore.Split('|')[1] == flySpellBuff;
            bool startOk = (int)start["click"]["committed"] == 1 && (float)start["movedBeforeCombat"] >= 1f && (int)start["ordersEndedByRelease"] == 1
                && (bool)start["inCombat"] && !(bool)start["turnBasedCombat"] && (float?)start["ownedHeight"] == null && (bool)start["grounded"]
                && !(bool)start["moving"] && sameEffect;
            Check("fly realtime start: real-time combat starting during an aimed order on the spell ended the order and landed the flyer, the spell going on (the same effect)", startOk, start);

            // 2. The command in real-time combat: refused, nothing lifted.
            var refusal = new JObject { ["shown"] = product.FlyCommandShown(a) };
            record["refusal"] = refusal;
            refusal["click"] = product.ClickFlyCommand(a);
            yield return Seconds(1f);
            refusal["grounded"] = LandedUnit(a);
            refusal["ownedHeight"] = product.OwnedAltitude(a);
            refusal["message"] = product.PlayerMessage;
            string said = ((string)refusal["click"] ?? "") + " " + ((string)refusal["shown"] ?? "") + " " + ((string)refusal["message"] ?? "");
            // The click reports the command it was ("Name|TakeOff|cannot takeoff: ..."): refused when it did not fly
            // (run 20261218T225814Z: refused correctly, the harness read the command's name as a takeoff).
            Check("fly realtime refusal: in real-time combat the Fly command takes no one off (the turn-based mode named), the flyer stays on the ground",
                !((string)refusal["click"] ?? "").Contains("flying at") && ((string)refusal["click"] ?? "").Contains("cannot") && (bool)refusal["grounded"] && (float?)refusal["ownedHeight"] == null && said.Contains("turn-based"), refusal);

            // 3. Switched to turn-based during the combat: on the flyer's turn the command takes off on the spell.
            var toTurns = new JObject();
            record["toTurnBased"] = toTurns;
            EnableTurnBased();
            var wait = new JArray();
            toTurns["wait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            toTurns["flyerTurn"] = turn?.Unit == a;
            if (turn?.Unit == a)
            {
                Select(a);
                yield return Seconds(1f);
                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(0.2f);
                // The turn's movement time, read on the flyer's live turn just before the click, converted at the spell's
                // speed after the takeoff (the takeoff is charged at the spell's speed, not the ground's: run 20261218T225814Z
                // read the baseline at the ground speed and the rest at the spell's, -11.5 m).
                TurnController live = CurrentTurn;
                float secondsBefore = live.GetRemainingTime();
                toTurns["groundSpeed"] = a.CurrentSpeedMps;
                toTurns["click"] = product.ClickFlyCommand(a);
                yield return Seconds(1.5f);
                toTurns["sameTurn"] = ReferenceEquals(CurrentTurn, live);
                toTurns["airSpeed"] = a.CurrentSpeedMps;
                toTurns["spent"] = (secondsBefore - live.GetRemainingTime()) * a.CurrentSpeedMps;
                toTurns["onSpell"] = product.FlyingOnSpell(a);
            }

            Check("fly realtime to turn-based: the combat switched to turn-based; on the flyer's turn the Fly command takes off on the spell at 0.5 m for the takeoff's 0.5 m of movement",
                TurnBasedReady() && (bool)toTurns["flyerTurn"] && ((string)toTurns["click"] ?? "").Contains("flying at 0.5 m") && (bool?)toTurns["sameTurn"] == true && toTurns["onSpell"]?.Type == JTokenType.Boolean && (bool)toTurns["onSpell"]
                && ReachedStep(a, PlayerTakeoffAltitude) && Math.Abs(((float?)toTurns["spent"] ?? -1f) - 0.5f) < 0.02f, toTurns);

            // 4. Switched back to real time: the existing fallback lands the flyer again; the spell goes on.
            var back = new JObject();
            record["toRealTime"] = back;
            bool airborne = product.OwnedAltitude(a).HasValue;
            turnBased.CurrentValue = false;
            int waited = 0;
            for (; waited < 300 && product.OwnedAltitude(a).HasValue; waited++) yield return null;
            yield return Seconds(1.5f);
            back["airborneBefore"] = airborne;
            back["frames"] = waited;
            back["inCombat"] = Game.Instance.Player.IsInCombat;
            back["turnBasedCombat"] = TurnBasedReady();
            back["grounded"] = LandedUnit(a);
            back["ownedHeight"] = product.OwnedAltitude(a);
            back["effect"] = product.FlyEffects(a).FirstOrDefault();
            Check("fly realtime from turn-based: switching the combat back to real time lands the spell flyer, the spell going on",
                airborne && (bool)back["inCombat"] && !(bool)back["turnBasedCombat"] && (bool)back["grounded"] && (float?)back["ownedHeight"] == null
                && ((string)back["effect"] ?? "").Split('|').ElementAtOrDefault(1) == flySpellBuff, back);

            // 5. Grounded by the fallback, the flyer walks (Codex R1-F7 of stage D, round 4): a native move to a clear point about
            // 3 m away, measured along the ground in the same real-time combat (on the support all the way, no flight).
            var walk = new Trip();
            record["walkAfter"] = walk.Row;
            // Prevent the party AI from issuing a second move before ObserveTrip samples
            // the stopped agent. Combat remains live and the ordinary move must still finish.
            bool brain = a.IsBrainActive;
            walk.Row["brainBefore"] = brain;
            Action restoreBrain = () => { if (brain && !a.IsBrainActive) a.IsBrainActive = true; };
            var undo = new KeyValuePair<string, Action>("restore walk AI", restoreBrain);
            scenarioCleanups.Add(undo);
            a.IsBrainActive = false;
            walk.Row["brainDuring"] = a.IsBrainActive;
            Vector3? dest = null;
            // Run 20261219T081338Z: the move issued right after the switch back to real time never started (no order, no travel,
            // the command never finished). Before the walk: the game running (a combat's automatic pause is resumed, as a player
            // resumes it; recorded) and the flyer able to move (bounded wait), nothing pending; then the ordinary native move.
            walk.Row["pausedBeforeWalk"] = Game.Instance.IsPaused;
            if (Game.Instance.IsPaused)
            {
                Game.Instance.IsPaused = false;
                walk.Row["resumed"] = "the game was paused after the switch to real time; resumed for the walk (as a player resumes it)";
            }

            a.Commands.InterruptAll();
            float ready = 0f;
            for (; ready < 3f && (Game.Instance.IsPaused || !a.Descriptor.State.CanMove || a.View.MovementAgent.IsReallyMoving); ready += 0.1f) yield return Seconds(0.1f);
            walk.Row["readyAfterSeconds"] = ready;
            walk.Row["canMove"] = a.Descriptor.State.CanMove;
            walk.Row["pausedAtWalk"] = Game.Instance.IsPaused;
            Vector3 walkFrom = GroundOf(a);
            foreach (Vector3 direction in Directions(AwayFromCamera(a)))
            {
                Vector3 candidate = Node(walkFrom + direction * 3f);
                if ((candidate - (walkFrom + direction * 3f)).To2D().magnitude > 0.4f) continue;
                dest = candidate;
                break;
            }

            walk.Row["from"] = NativeProbe.V(walkFrom);
            walk.Row["destination"] = dest.HasValue ? NativeProbe.V(dest.Value) : null;
            if (dest.HasValue) yield return ObserveTrip(a, dest.Value, walkFrom.y, 0f, walk);
            walk.Row["walked"] = (a.Position - walkFrom).To2D().magnitude;
            walk.Row["inCombat"] = Game.Instance.Player.IsInCombat;
            walk.Row["turnBasedCombat"] = TurnBasedReady();
            walk.Row["grounded"] = LandedUnit(a);
            walk.Row["ownedHeight"] = product.OwnedAltitude(a);
            restoreBrain();
            walk.Row["brainRestored"] = a.IsBrainActive == brain;
            if ((bool)walk.Row["brainRestored"]) scenarioCleanups.Remove(undo);
            Check("fly realtime walk: after the fallback has grounded the flyer, it walks a measured route of about 3 m on the ground in the same real-time combat",
                dest.HasValue && (bool)walk.Row["brainRestored"] && walk.Passed && (float)walk.Row["walked"] >= 2.5f && (bool)walk.Row["inCombat"] && !(bool)walk.Row["turnBasedCombat"]
                && (bool)walk.Row["grounded"] && walk.Row["ownedHeight"].Type == JTokenType.Null, walk.Row);
        }

        /// <summary>
        /// Stage D round 4 (Codex R1-F7): the qualified high passage on the Fly spell over real terrain: in the throne room
        /// (TR2), the Wizard's Fly on the wingless main character, then the existing chandelier crossing (r01-throne-crossing,
        /// until now on Wings): the 5.5 m crossing under the chandelier refused before any dispatch, debit or roll, the
        /// descent, the legal low crossing under the light both ways, the rise, the landing and a measured walk. The artificial
        /// roof of the gamepad cell stays a separate control.
        /// </summary>
        private IEnumerator FlyCrossing(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-crossing", ["record"] = record });
            var site = CeilingPoints.All.Single(p => p.Id == "TR2");
            var data = new JObject();
            record["site"] = data;
            yield return VisitPoint(site, data);
            if (!(bool)data["loaded"]) { Check("passage: loaded", false, data); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }

            // The research load leaves the game paused (CeilingResearch.LoadForResearch ends paused), and a cast queued in a
            // paused game never runs (run 20261219T081228Z: cast result None, no effect, the slot unspent). As the air trials
            // do before their cast in this room (FlyTrial.FlyPrepareWriter): nothing pending, running, the recipient at the
            // aisle's start, selected.
            a.Commands.InterruptAll();
            LandIfHeld(a);
            record["pausedAfterLoad"] = Game.Instance.IsPaused;
            Game.Instance.IsPaused = false;
            a.Position = AisleHome;
            Select(a);
            yield return Seconds(0.8f);
            Unarmour(a, record);
            yield return FlySpellSetup(a, record);
            if (flySpellBuff == null) yield break;
            // The Wizard stands aside (test setup), clear of the aisle the crossing flies and of the walk back, as in the air
            // trials: beside the aisle and behind the start.
            string casterId = (string)record["caster"];
            UnitEntityData wizard = Game.Instance.Player.Party.FirstOrDefault(u => u.UniqueId == casterId);
            if (wizard != null)
            {
                wizard.Commands.InterruptAll();
                wizard.Position = AisleHome + new Vector3(-1.5f, 0, -1f);
                record["wizardAt"] = NativeProbe.V(wizard.Position);
            }

            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            Check("passage: loaded", !product.PilotEnabled && product.DestinationControls && !product.OwnedAltitude(a).HasValue,
                new JObject { ["site"] = "TR2", ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid, ["bystanders"] = clearedBystanders.Count,
                    ["source"] = "the Fly spell (" + flySpellBuff + ")" });
            scenarioCleanups.Add(new KeyValuePair<string, Action>("land after the spell crossing", () => LandIfHeld(a)));
            yield return WithSourceWatch(CrossWithKeys(a, input, Passage.Throne, grantWings: false), a, b, () => flySpellBuff);
        }
    }
}
