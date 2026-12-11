using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Pathfinding;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using System.Reflection;
using Harmony12;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S04-1 native scenario ("s04-ui-panel", run as "s04-ui-panel-open" in the qualified open area): the flight panel
    /// operated with the mouse. Every panel action is a left click posted as window messages to the game's own window at
    /// the button's position (<see cref="NativeMouse"/>), and is counted only when the product's panel recorded that same
    /// button. The test flyer (the fixture's human, given the vanilla Red Wings in the isolated copy) is selected; the
    /// panel must stay hidden until it has Wings, then appear and say it can fly. Out of combat: Take off plans a free
    /// takeoff to 0.5 m (the minimum airborne height) and Confirm takes off; the flyer is then brought to 3.0 m by an
    /// explicit altitude, so the later stages keep their heights; a planned climb to 5 m is cancelled with nothing changed.
    /// In native turn-based combat, on the flyer's turn after a walk has used most of its movement: a climb beyond the
    /// movement left is shown refused with its reason, Confirm refuses it and spends nothing, Lower recovers an affordable
    /// climb and Confirm spends exactly the quoted movement; on its next turn Land, with its cost shown, lands it for
    /// exactly the quoted movement. No click on the panel may issue a move order or move the flyer.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private readonly List<JObject> panelClicks = new List<JObject>();

        private IEnumerator UiPanel(UnitEntityData flyer, UnitEntityData ally)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var panel = new JObject();
            stages.Add(new JObject { ["label"] = "ui-panel", ["panel"] = panel });
            // Sprint 06: ordinary mouse-and-keyboard play has no panel. This scenario is the diagnostic panel's: the option
            // must be off by default, and is switched on here (restored at cleanup). Everything below is as before.
            bool diagnosticDefault = product.DiagnosticPanel;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDiagnosticPanelOption", () => product.DiagnosticPanel = diagnosticDefault));
            product.DiagnosticPanel = true;
            panel["diagnosticOption"] = new JObject { ["default"] = diagnosticDefault, ["now"] = product.DiagnosticPanel, ["gamepadAvailable"] = product.GamepadAvailable };
            Check("ui panel: the diagnostic option is off by default and was switched on for this scenario (mouse-and-keyboard mode)",
                !diagnosticDefault && product.DiagnosticPanel && !product.GamepadAvailable, panel["diagnosticOption"]);
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);

            // 1. Discovery: hidden without Wings, shown with them.
            bool hadWings = flyer.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility);
            JObject withoutWings = PanelState(flyer);
            withoutWings["flyerHadWingsAbility"] = hadWings;
            panel["withoutWings"] = withoutWings;
            Check("ui panel: hidden for the selected flyer before it has Wings", !hadWings && product.ActiveFlightSource(flyer) == null && !product.PanelVisible, withoutWings);

            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            Feature granted = feature == null || hadWings ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility wings = granted == null ? null : flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (granted != null)
            {
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeGrantedWingsFeature", () =>
                {
                    if (wings != null && flyer.Descriptor.ActivatableAbilities.Enumerable.Contains(wings)) wings.IsOn = false;
                    flyer.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            if (wings != null) wings.IsOn = true;
            yield return Seconds(1f);
            JObject discovered = PanelState(flyer);
            discovered["source"] = product.ActiveFlightSource(flyer);
            panel["discovered"] = discovered;
            yield return Shot("01-panel-discovered");
            string[] lines = product.PanelLines;
            Check("ui panel: discovered: with Wings on, the panel shows the selected flyer, says it can fly and offers Take off",
                wings != null && product.ActiveFlightSource(flyer) == PlayBuff && product.PanelVisible && product.PanelUnitId == flyer.UniqueId
                && lines.Any(l => l.EndsWith(": can fly.", StringComparison.Ordinal) || l.Contains(": can fly.  Movement left"))
                && lines.Any(l => l == "[higher] Take off"), discovered);
            if (!product.PanelVisible) yield break;

            // 2. Out of combat: plan, confirm, plan again, cancel.
            var outOfCombat = new JObject();
            panel["outOfCombat"] = outOfCombat;
            yield return ClickPanel(flyer, "higher", outOfCombat, "takeoffPlan");
            if (!LastClickReceived()) yield break;
            JObject planned = (JObject)outOfCombat["takeoffPlan"]["after"];
            yield return Shot("02-takeoff-planned");
            Check("ui panel: Take off planned a takeoff to 0.5 m, free out of combat, and changed nothing",
                product.PanelPlannedAltitude == PlayerTakeoffAltitude && product.OwnedAltitude(flyer) == null && LinesContain(planned, "Take off to 0.5 m?") && LinesContain(planned, "Free out of combat."), planned);

            // Review of S06-B: a second press on the ground before confirming raised the planned takeoff to 1.5 m.
            yield return ClickPanel(flyer, "higher", outOfCombat, "takeoffPlanAgain");
            if (!LastClickReceived()) yield break;
            JObject again = (JObject)outOfCombat["takeoffPlanAgain"]["after"];
            Check("ui panel: pressed again on the ground, the button still plans the takeoff to 0.5 m and nothing higher",
                product.PanelPlannedAltitude == PlayerTakeoffAltitude && product.OwnedAltitude(flyer) == null && LinesContain(again, "Take off to 0.5 m?")
                && ((JArray)again["lines"]).Any(l => (string)l == "[higher] Take off"), again);

            yield return ClickPanel(flyer, "confirm", outOfCombat, "takeoffConfirm");
            if (!LastClickReceived()) yield break;
            yield return Seconds(1f);
            JObject tookOff = PanelState(flyer);
            tookOff["flyer"] = NativeProbe.Unit(flyer, product);
            outOfCombat["afterTakeoff"] = tookOff;
            Check("ui panel: Confirm took off to the planned 0.5 m", product.OwnedAltitude(flyer) == PlayerTakeoffAltitude && product.PanelPlannedAltitude == null && LinesContain(tookOff, "Flying at 0.5 m")
                && Raised(tookOff["flyer"], PlayerTakeoffAltitude), tookOff);

            // Every stage below was built at 3.0 m (the held Land press beside an ally at 3 m, the cancelled climb to 5 m,
            // the combat stages): the flyer is brought there by an explicit altitude, free out of combat. It is no panel
            // action, and the panel must follow it.
            var climbTo3 = new JObject();
            outOfCombat["climbTo3"] = climbTo3;
            yield return ClimbToStageAltitude(flyer, climbTo3);
            climbTo3["panel"] = PanelState(flyer);
            Check("ui panel: from the 0.5 m takeoff an explicit altitude brought the flyer to 3.0 m for the later stages, and the panel shows it",
                ClimbedToStageAltitude(climbTo3) && product.OwnedAltitude(flyer) == 3f && product.PanelPlannedAltitude == null && LinesContain((JObject)climbTo3["panel"], "Flying at 3.0 m"), climbTo3);

            // A Land press held while the selection changes to another airborne flyer (Pro S04-9-F1): the press is sent as the
            // game's event system sends a mouse press (pointer down on the button), the selection changes and the panel
            // refreshes, then the release (pointer up and click). Neither flyer may land.
            yield return HeldLandSelectionChange(flyer, ally, outOfCombat);

            yield return ClickPanel(flyer, "higher", outOfCombat, "climbPlan1");
            yield return ClickPanel(flyer, "higher", outOfCombat, "climbPlan2");
            if (!LastClickReceived()) yield break;
            JObject climbPlanned = PanelState(flyer);
            outOfCombat["climbPlanned"] = climbPlanned;
            yield return Shot("03-climb-planned");
            long eventsBefore = product.EventsRecorded;
            yield return ClickPanel(flyer, "cancel", outOfCombat, "climbCancel");
            if (!LastClickReceived()) yield break;
            yield return Seconds(0.5f);
            JObject cancelled = PanelState(flyer);
            cancelled["eventsDuringCancel"] = product.EventsRecorded - eventsBefore;
            outOfCombat["afterCancel"] = cancelled;
            Check("ui panel: Cancel discarded a planned climb to 5.0 m and changed nothing",
                LinesContain(climbPlanned, "Climb to 5.0 m?") && product.PanelPlannedAltitude == null && product.OwnedAltitude(flyer) == 3f && product.EventsRecorded == eventsBefore, cancelled);

            // 3. Turn-based combat on the flyer's turn.
            var combat = new JObject();
            panel["combat"] = combat;
            EnableTurnBased();
            // Close enough for the game to start combat (run 20261207T225640Z: at 10 m it never started), behind the flyer, which
            // later walks away from it; the flyer is 3 m up, beyond the kobold's vertical reach.
            Vector3 away = flyer.View.transform.forward;
            away.y = 0f;
            away.Normalize();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, flyer.Position - away * 4f);
            if (enemy == null)
            {
                Check("ui panel combat setup: native turn-based combat on the flyer's turn, at 3.0 m", false, combat);
                yield break;
            }

            enemy.IsBrainActive = false; // a still enemy: the flyer's turns are what is observed
            RaiseHitPoints(enemy);
            RaiseHitPoints(flyer);
            StartCombat(enemy, flyer);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            yield return FlyerTurn(flyer, null, t => turn = t);
            combat["flyerTurn"] = turn != null;
            Check("ui panel combat setup: native turn-based combat on the flyer's turn, at 3.0 m", TurnBasedReady() && turn?.Unit == flyer && product.OwnedAltitude(flyer) == 3f, combat);
            if (turn?.Unit != flyer) yield break;
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);

            // A walk uses most of the turn's movement (a forced two-point path on the measured ground), so a climb can exceed
            // what is left.
            // Walks of up to 4 m (at most four) until less than 5 m of movement is left (run 20261207T230303Z: one 6 m order
            // walked 4.8 m and left 7.4 m, enough for any climb).
            Vector3 start = flyer.Position;
            combat["remainingBeforeWalk"] = turn.GetRemainingTime();
            var walks = new JArray();
            combat["walks"] = walks;
            for (int leg = 0; leg < 4 && turn.GetRemainingTime() * flyer.CurrentSpeedMps >= 5f; leg++)
            {
                Vector3 from = flyer.Position;
                float metres = Math.Min(4f, turn.GetRemainingTime() * flyer.CurrentSpeedMps - 3f);
                Vector3 destination = ObstacleAnalyzer.GetNearestNode(from + away * metres).clampedPosition;
                var walk = new UnitMoveTo(destination, 0.3f) { ForcedPath = new ForcedPath(new List<Vector3> { from, destination }) };
                flyer.Commands.Run(walk);
                for (float w = 0f; w < 10f && !walk.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                yield return Seconds(0.5f);
                walks.Add(new JObject { ["ordered"] = metres, ["walked"] = new Vector2(flyer.Position.x - from.x, flyer.Position.z - from.z).magnitude, ["remainingAfter"] = turn.GetRemainingTime() });
            }

            float speed = flyer.CurrentSpeedMps;
            float remaining = turn.GetRemainingTime();
            combat["walked"] = new Vector2(flyer.Position.x - start.x, flyer.Position.z - start.z).magnitude;
            combat["remainingAfterWalk"] = remaining;
            combat["speed"] = speed;
            float metresLeft = remaining * speed;
            int raises = Math.Min(6, (int)Math.Floor(metresLeft) + 1);
            combat["raises"] = raises;

            for (int i = 0; i < raises; i++) yield return ClickPanel(flyer, "higher", combat, "raise" + (i + 1));
            if (!LastClickReceived()) yield break;
            float[] refusedQuote = product.PanelQuote();
            JObject refusedPlan = PanelState(flyer);
            combat["refusedPlan"] = refusedPlan;
            yield return Shot("04-climb-refused");
            float remainingBeforeConfirm = turn.GetRemainingTime();
            yield return ClickPanel(flyer, "confirm", combat, "refusedConfirm");
            if (!LastClickReceived()) yield break;
            yield return Seconds(0.5f);
            JObject afterRefused = PanelState(flyer);
            combat["afterRefusedConfirm"] = afterRefused;
            string[] refusedActions = (string[])panelClicks.Last()["newActions"].ToObject(typeof(string[]));
            Check("ui panel combat: a planned climb beyond the movement left is shown refused with the reason, and Confirm refuses it, spending nothing",
                metresLeft < 6f && refusedQuote != null && refusedQuote[6] == 0f && refusedQuote[5] == 1f && LinesContain(refusedPlan, "Refused: not enough movement left")
                && refusedActions.Any(a => a.Contains("cannot change altitude: not enough movement left")) && product.OwnedAltitude(flyer) == 3f
                && turn.GetRemainingTime() == remainingBeforeConfirm && product.PanelPlannedAltitude == refusedQuote[0], afterRefused);

            // Recovery: lower the plan until it is affordable, then confirm.
            for (int i = 0; i < 6 && (product.PanelQuote() == null || product.PanelQuote()[6] == 0f); i++) yield return ClickPanel(flyer, "lower", combat, "lower" + (i + 1));
            float[] recovered = product.PanelQuote();
            JObject recoveredPlan = PanelState(flyer);
            combat["recoveredPlan"] = recoveredPlan;
            yield return Shot("05-climb-recovered");
            float before = turn.GetRemainingTime();
            float liveSpeed = flyer.CurrentSpeedMps;
            float heightBefore = F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]) ?? float.NaN;
            // The cost line as the rule gives it from the game itself (Codex round 3: not from the product's own quote): a
            // metre of movement per metre of the planned height change, and the live turn's movement left.
            float plannedChange = recovered == null ? float.NaN : recovered[0] - 3f;
            string expectedCost = recovered == null ? null : "Costs " + FeetText(plannedChange) + " of movement; " + FeetText(before * liveSpeed) + " left this turn.";
            recoveredPlan["expectedCostLine"] = expectedCost;
            recoveredPlan["liveSpeed"] = liveSpeed;
            yield return ClickPanel(flyer, "confirm", combat, "recoveredConfirm");
            if (!LastClickReceived()) yield break;
            yield return Seconds(0.5f);
            float after = turn.GetRemainingTime();
            JObject afterRecovered = PanelState(flyer);
            afterRecovered["spentSeconds"] = before - after;
            afterRecovered["quotedSeconds"] = recovered == null ? (float?)null : recovered[2];
            afterRecovered["flyer"] = NativeProbe.Unit(flyer, product);
            float measuredChange = (F(afterRecovered["flyer"]["entityAboveSurface"]) ?? float.NaN) - heightBefore;
            float expectedSeconds = measuredChange / liveSpeed;
            afterRecovered["measuredHeightChange"] = measuredChange;
            afterRecovered["expectedSeconds"] = expectedSeconds;
            combat["afterRecoveredConfirm"] = afterRecovered;
            // Three independent agreements: the measured climb is the planned one; the debit and the quote each equal the
            // measured climb at the live speed; the displayed line is the rule's.
            Check("ui panel combat: Lower recovered an affordable climb, and Confirm spent exactly the quoted movement",
                recovered != null && recovered[6] == 1f && recovered[5] == 1f && recovered[0] > 3f && Math.Abs(measuredChange - plannedChange) <= 0.05f
                && Near(before - after, plannedChange / liveSpeed, 0.01f) && Near(recovered[2], plannedChange / liveSpeed, 0.01f) && Near(before - after, expectedSeconds, 0.05f)
                && LinesExactly(recoveredPlan, expectedCost) && product.OwnedAltitude(flyer) == recovered[0] && Raised(afterRecovered["flyer"], recovered[0])
                && product.PanelPlannedAltitude == null, afterRecovered);

            // 4. Landing on the flyer's next turn, with its cost shown first.
            JObject landShownThisTurn = PanelState(flyer);
            combat["landingThisTurn"] = landShownThisTurn;
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(flyer, turn, t => next = t);
            if (next?.Unit != flyer)
            {
                Check("ui panel combat: Land, with its cost shown, landed the flyer and spent exactly the quoted movement", false, combat);
                yield break;
            }

            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);
            yield return HeldLandHeightChange(flyer, next, combat);
            yield return Seconds(1f);
            float? altitudeBeforeLanding = product.OwnedAltitude(flyer);
            JObject landShown = PanelState(flyer);
            combat["landingShown"] = landShown;
            yield return Shot("06-landing-shown");
            float landBefore = next.GetRemainingTime();
            float landSpeed = flyer.CurrentSpeedMps;
            // The positive control: a fresh press and release on Land with nothing changed, as the same UGUI events.
            yield return ClickPanel(flyer, "land", combat, "land", uguiEvents: true);
            if (!LastClickReceived()) yield break;
            yield return Seconds(1f);
            float landAfter = next.GetRemainingTime();
            JObject landed = PanelState(flyer);
            landed["spentSeconds"] = landBefore - landAfter;
            landed["expectedSeconds"] = altitudeBeforeLanding.HasValue && landSpeed > 0f ? altitudeBeforeLanding.Value / landSpeed : (float?)null;
            landed["flyer"] = NativeProbe.Unit(flyer, product);
            combat["afterLanding"] = landed;
            yield return Shot("07-landed");
            string expectedLand = altitudeBeforeLanding.HasValue ? "Landing: Costs " + FeetText(altitudeBeforeLanding.Value) + " of movement; " + FeetText(landBefore * landSpeed) + " left this turn." : null;
            landShown["expectedLandingLine"] = expectedLand;
            Check("ui panel combat: Land, with its cost shown, landed the flyer and spent exactly the quoted movement",
                altitudeBeforeLanding.HasValue && LinesExactly(landShown, expectedLand) && product.OwnedAltitude(flyer) == null
                && ScenarioChecks.Grounded(F(landed["flyer"]["flyHeight"]), F(landed["flyer"]["entityAboveSurface"]))
                && F(landed["flyer"]["entityViewDelta"]).HasValue && F(landed["flyer"]["entityViewDelta"]).Value <= 0.05f
                && Near(landBefore - landAfter, altitudeBeforeLanding.Value / landSpeed, 0.01f), landed);
            Check("ui panel: after landing the panel shows the grounded flyer again", product.PanelVisible && product.PanelUnitId == flyer.UniqueId && LinesContain(landed, ": can fly."), landed);

            // Every click: posted to the game's window, received by its own button, never a move order.
            panel["clicks"] = new JArray(panelClicks);
            Check("ui panel: every panel action reached its own button (mouse messages to the game window when its pointer reached the button, otherwise the button's own handler with no press posted)",
                panelClicks.Count >= 10 && panelClicks.All(c => (bool)c["received"]), new JObject
                {
                    ["clicks"] = panelClicks.Count,
                    ["mouseMessageClicks"] = panelClicks.Count(c => (string)c["kind"] == "mouse-messages"),
                    ["buttonHandlerClicks"] = panelClicks.Count(c => ((string)c["kind"]).StartsWith("button-handler", StringComparison.Ordinal)),
                });
            // Click-through is shown only by mouse-message clicks, and only against a control: a mouse-message click on open
            // ground that the counter sees dispatch a move (Codex round 3). Without the foreground neither is possible, and
            // the record says so: the check below then covers only that no panel action itself dispatched a move.
            var clickThrough = new JObject
            {
                ["mouseMessageClicks"] = panelClicks.Count(c => (string)c["kind"] == "mouse-messages"),
                ["moveOrders"] = panelClicks.Sum(c => (int)c["moveOrders"]),
                ["largestMove"] = panelClicks.Max(c => (float)c["moved"]),
            };
            yield return GroundControlClick(flyer, clickThrough);
            clickThrough["mouseClickThroughTested"] = (int)clickThrough["mouseMessageClicks"] > 0 && clickThrough["control"]?["passed"]?.Type == JTokenType.Boolean && (bool)clickThrough["control"]["passed"];
            Check("ui panel: no panel action dispatched a move order or moved the flyer (mouse click-through is tested only when mouseClickThroughTested is true)",
                panelClicks.Count >= 10 && panelClicks.All(c => (int)c["moveOrders"] == 0 && (float)c["moved"] < 0.05f), clickThrough);
        }

        /// <summary>
        /// The click-through control: with the foreground, a mouse-message click on open ground beside the flyer (out of the
        /// panel), which must dispatch a move order the counter sees. Without the foreground nothing is posted.
        /// </summary>
        private IEnumerator GroundControlClick(UnitEntityData flyer, JObject into)
        {
            var control = new JObject();
            into["control"] = control;
            if (!NativeKeyboard.EnsureForeground())
            {
                control["status"] = "not_run: the game window did not hold the foreground";
                yield break;
            }

            Camera camera = Camera.main;
            Vector3 ground = ObstacleAnalyzer.GetNearestNode(flyer.Position + flyer.View.transform.right * 3f).clampedPosition;
            Vector3 screen = camera == null ? Vector3.zero : camera.WorldToScreenPoint(ground);
            control["target"] = new JArray(screen.x, screen.y);
            if (camera == null || screen.z <= 0f || screen.x < 400f || screen.x > Screen.width - 10f || screen.y < 260f || screen.y > Screen.height - 10f)
            {
                control["status"] = "not_run: no open ground on screen away from the panel and the action bar";
                yield break;
            }

            int before = MoveOrderCounter.Count;
            int movesBefore = MoveOrderCounter.Moves.Count;
            var click = new NativeMouse.Click();
            yield return NativeMouse.LeftClick(new Rect(screen.x - 4f, screen.y - 4f, 8f, 8f), click);
            for (int frame = 0; frame < 20; frame++) yield return null;
            control["status"] = click.Status;
            control["moveOrders"] = MoveOrderCounter.Count - before;
            // Attributable to this click: a move order for the flyer to the clicked ground (within 1.5 m).
            List<KeyValuePair<string, Vector3>> moves = MoveOrderCounter.Moves.Skip(movesBefore).ToList();
            control["flyerMovesToTarget"] = moves.Count(m => m.Key == flyer.UniqueId && new Vector2(m.Value.x - ground.x, m.Value.z - ground.z).magnitude <= 1.5f);
            control["passed"] = click.Status == "pass" && (int)control["flyerMovesToTarget"] > 0;
            flyer.Commands.InterruptAll();
        }

        /// <summary>Ends other units' turns until the flyer acts (at most six), after <paramref name="previous"/>.</summary>
        private static IEnumerator FlyerTurn(UnitEntityData flyer, TurnController previous, Action<TurnController> found)
        {
            TurnController turn = previous;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                TurnController next = null;
                yield return NextActingTurn(turn, 20f, t => next = t);
                if (next == null) break;
                turn = next;
                if (turn.Unit == flyer)
                {
                    found(turn);
                    yield break;
                }

                yield return EndTurn(turn);
            }
        }

        private bool LastClickReceived()
        {
            JObject last = panelClicks.LastOrDefault();
            bool received = last != null && (bool)last["received"];
            if (!received) Check("ui panel: every panel action reached its own button (mouse messages to the game window when its pointer reached the button, otherwise the button's own handler with no press posted)", false, last);
            return received;
        }

        private static bool LinesContain(JObject state, string fragment) =>
            state?["lines"] is JArray lines && lines.Any(l => ((string)l).Contains(fragment));

        private static bool LinesExactly(JObject state, string line) =>
            line != null && state?["lines"] is JArray lines && lines.Any(l => (string)l == line);

        private static string FeetText(float metres) => (metres / 0.3048f).ToString("0.#") + " ft";

        /// <summary>The probe shows the unit raised to <paramref name="altitude"/>: carrier, entity above its surface, and the view with it.</summary>
        private static bool Raised(JToken probe, float altitude) =>
            // The carrier holds Flight's marked value (the requested altitude with its lowest bit flipped), so it is compared
            // within a millimetre.
            probe != null && F(probe["flyHeight"]).HasValue && Math.Abs(F(probe["flyHeight"]).Value - altitude) <= 0.001f && F(probe["entityAboveSurface"]).HasValue && Math.Abs(F(probe["entityAboveSurface"]).Value - altitude) <= 0.05f
            && F(probe["entityViewDelta"]).HasValue && F(probe["entityViewDelta"]).Value <= 0.05f;

        /// <summary>The panel as the player sees it now, with the flyer's flight and turn state.</summary>
        private JObject PanelState(UnitEntityData flyer)
        {
            TurnController turn = Game.Instance.TurnBasedCombatController?.CurrentTurn;
            float[] quote = product.PanelQuote();
            return new JObject
            {
                ["visible"] = product.PanelVisible,
                ["showsFlyer"] = product.PanelUnitId == flyer.UniqueId,
                ["lines"] = new JArray(product.PanelLines),
                ["planned"] = product.PanelPlannedAltitude,
                ["quote"] = quote == null ? null : new JArray(quote),
                ["ownedAltitude"] = product.OwnedAltitude(flyer),
                ["remainingSeconds"] = turn?.Unit == flyer ? turn.GetRemainingTime() : (float?)null,
                ["message"] = product.PlayerMessage,
            };
        }

        /// <summary>
        /// One click on a panel button. While the game holds the foreground it is a left click as mouse messages to the
        /// game's window, calibrated against Unity's own pointer position (<see cref="NativeMouse"/>). Without the
        /// foreground no mouse event is posted; the button's own click handler is invoked instead and the click is recorded
        /// as such (the rule the key scenarios follow). Either way it is counted only when the panel recorded exactly that
        /// button, and every move order the game ran meanwhile, for any unit, is counted at its dispatch.
        /// </summary>
        private IEnumerator ClickPanel(UnitEntityData flyer, string button, JObject into, string label, bool uguiEvents = false)
        {
            var record = new JObject { ["label"] = label, ["button"] = button, ["received"] = false, ["status"] = "not_run", ["kind"] = "none", ["moveOrders"] = 0, ["moved"] = 0f };
            into[label] = record;
            panelClicks.Add(record);
            float[] rect = product.PanelButtonRect(button);
            record["rect"] = rect == null ? null : new JArray(rect);
            int[] client = NativeMouse.ClientSize();
            record["client"] = client == null ? null : new JArray(client);
            record["screen"] = Screen.width + "x" + Screen.height;
            if (rect == null) yield break;

            int actionsBefore = product.PanelActions.Length;
            Vector3 position = flyer.Position;
            EnsureMoveOrderCounter();
            int ordersBefore = MoveOrderCounter.Count;
            bool foreground = !uguiEvents && NativeKeyboard.EnsureForeground();
            record["foreground"] = foreground;
            if (uguiEvents)
            {
                record["kind"] = UguiKind;
                PointerEventData press = UguiDown(button);
                record["pointerDown"] = press != null;
                for (int frame = 0; frame < 3; frame++) yield return null;
                record["status"] = press != null && UguiRelease(button, press) ? "pass" : "fail";
            }
            else if (foreground)
            {
                record["kind"] = "mouse-messages";
                var click = new NativeMouse.Click();
                yield return NativeMouse.LeftClick(Rect.MinMaxRect(rect[0], rect[1], rect[2], rect[3]), click);
                record["status"] = click.Status;
                record["window"] = click.Window;
                record["process"] = click.Process;
                record["gameProcess"] = NativeKeyboard.GameProcess;
                record["point"] = new JArray(click.X, click.Y);
                record["moves"] = click.MovesPosted;
                record["pointerAfterMoves"] = new JArray(click.PointerAfterMoves.Select(p => new JArray(p.x, p.y)));
                record["calibrated"] = click.Calibrated;
                record["foregroundAtClick"] = click.ForegroundAtClick;
                record["foregroundAtPress"] = click.ForegroundAtPress;
                record["foregroundAtRelease"] = click.ForegroundAtRelease;
                if (!click.Pressed)
                {
                    // No press was posted, so nothing reached the game and the button's own handler stands in, labelled by
                    // the cause (Codex round 10): the pointer never reached the button (run 20261208T033831Z: Unity's
                    // pointer stayed at the screen centre whatever moves were posted), the game lost the foreground before
                    // the press, or a message could not be posted. The mouse attempt is kept above.
                    string cause = click.PreflightFailure != null ? click.PreflightFailure + ", so no mouse move was attempted"
                        : !click.Calibrated && click.MovesPosted == 4 ? "mouse moves posted but Unity's pointer did not reach the button"
                        : click.Calibrated && click.ForegroundAtPress != true ? "the pointer reached the button but the game lost the foreground before the press"
                        : click.Calibrated ? "the press could not be posted"
                        : "a mouse move could not be posted";
                    record["kind"] = "button-handler (" + cause + "; no press posted)";
                    record["status"] = product.PanelPress(button) ? "pass" : "fail";
                }
            }
            else
            {
                // No mouse event is posted without the foreground; the button's own handler stands in, recorded as such.
                record["kind"] = "button-handler (window not in the foreground; no mouse event posted)";
                record["status"] = product.PanelPress(button) ? "pass" : "fail";
            }

            for (int frame = 0; frame < 10; frame++) yield return null;
            string[] actions = product.PanelActions;
            string[] fresh = actions.Length >= actionsBefore ? actions.Skip(actionsBefore).ToArray() : actions;
            record["newActions"] = new JArray(fresh);
            record["received"] = (string)record["status"] == "pass" && fresh.Length == 1 && (fresh[0] == button || fresh[0].StartsWith(button + ":", StringComparison.Ordinal))
                && ((string)record["kind"] != "mouse-messages" || (int)record["process"] == NativeKeyboard.GameProcess);
            record["moveOrders"] = MoveOrderCounter.Count - ordersBefore;
            record["moved"] = new Vector2(flyer.Position.x - position.x, flyer.Position.z - position.z).magnitude;
            record["after"] = PanelState(flyer);
        }

        private const string UguiKind = "ugui-events (pointer down, up and click sent to the button through the game's event system; no mouse input)";

        private static GameObject PanelButtonObject(string button) => GameObject.Find("KingmakerFlight.Panel/Background/Button." + button);

        /// <summary>
        /// The pointer-down a left mouse press sends to a panel button, through the game's event system (no mouse input);
        /// returns the press's event data, or null when the button is not shown or nothing handled the event.
        /// </summary>
        private static PointerEventData UguiDown(string button)
        {
            GameObject target = PanelButtonObject(button);
            if (target == null || !target.activeInHierarchy || EventSystem.current == null) return null;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, eligibleForClick = true };
            data.pointerPressRaycast = new RaycastResult { gameObject = target };
            if (!ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler)) return null;
            data.pointerPress = target;
            data.rawPointerPress = target;
            return data;
        }

        /// <summary>
        /// The release of <paramref name="press"/> as the event system sends it over the button: pointer up, then the click,
        /// in one frame. Returns whether the click was handled (false when the button is no longer shown).
        /// </summary>
        private static bool UguiRelease(string button, PointerEventData press)
        {
            GameObject target = PanelButtonObject(button);
            if (target == null) return false;
            ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
            return target.activeInHierarchy && ExecuteEvents.Execute(target, press, ExecuteEvents.pointerClickHandler);
        }

        /// <summary>The newest panel action, or null.</summary>
        private string LastAction() => product.PanelActions.LastOrDefault();

        /// <summary>
        /// Out of combat, with the flyer at 3 m: the ally is given Wings and lifted to 3 m; Land is pressed on the flyer's
        /// panel, the ally is selected (the panel then shows it, its Land at the same height and price), and the press is
        /// released. Neither flyer may land; the click must be refused as a changed selection. The ally then lands and loses
        /// the Wings again, and the flyer is selected.
        /// </summary>
        private IEnumerator HeldLandSelectionChange(UnitEntityData flyer, UnitEntityData ally, JObject into)
        {
            var record = new JObject();
            into["heldLandSelectionChange"] = record;
            const string name = "ui panel: a Land press held while the selection changed to another flyer landed neither flyer";
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            bool allyHadWings = ally != null && ally.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility);
            record["allyHadWings"] = allyHadWings;
            Feature granted = ally == null || feature == null || allyHadWings ? null : ally.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility allyWings = granted == null ? null : ally.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            bool restored = false;
            void Restore()
            {
                if (ally == null || restored) return;
                restored = true;
                if (product.OwnedAltitude(ally).HasValue) product.Land(ally);
                if (allyWings != null && ally.Descriptor.ActivatableAbilities.Enumerable.Contains(allyWings)) allyWings.IsOn = false;
                if (granted != null) ally.Descriptor.Progression.Features.RemoveFact(granted);
            }

            if (granted != null) scenarioCleanups.Add(new KeyValuePair<string, Action>("removeAllyWingsFeature", Restore));
            if (allyWings == null)
            {
                record["status"] = "the ally could not be given Wings";
                Check(name, false, record);
                yield break;
            }

            allyWings.IsOn = true;
            yield return Seconds(1f);
            record["allyTakeoff"] = product.TryTakeOff(ally, 3f);
            yield return Seconds(1f);
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            yield return Seconds(1f);
            JObject pressedOn = PanelState(flyer);
            record["pressedOn"] = pressedOn;
            record["allyAltitudeBefore"] = product.OwnedAltitude(ally);
            int actionsBefore = product.PanelActions.Length;
            PointerEventData press = UguiDown("land");
            record["pointerDown"] = press != null;
            Game.Instance.UI.SelectionManager.SelectUnit(ally.View, true, true, false);
            for (int frame = 0; frame < 30; frame++) yield return null;
            JObject beforeRelease = PanelState(ally);
            record["beforeRelease"] = beforeRelease;
            bool clicked = press != null && UguiRelease("land", press);
            record["clickHandled"] = clicked;
            yield return Seconds(1f);
            string[] fresh = product.PanelActions.Skip(actionsBefore).ToArray();
            record["newActions"] = new JArray(fresh);
            record["flyerAltitudeAfter"] = product.OwnedAltitude(flyer);
            record["allyAltitudeAfter"] = product.OwnedAltitude(ally);
            record["message"] = product.PlayerMessage;
            record["kind"] = UguiKind;
            Check(name,
                press != null && clicked && (bool)pressedOn["showsFlyer"] && LinesContain(pressedOn, "[land] Land")
                && product.OwnedAltitude(ally) == 3f && (string)beforeRelease["lines"]?.FirstOrDefault() == "Flight: " + ally.CharacterName
                && fresh.Length == 1 && fresh[0].StartsWith("land: Flight: the selection changed while the button was held; nothing was done.", StringComparison.Ordinal)
                && product.OwnedAltitude(flyer) == 3f && product.OwnedAltitude(ally) == 3f, record);

            Restore();
            yield return Seconds(1f);
            record["allyRestored"] = !product.OwnedAltitude(ally).HasValue && product.ActiveFlightSource(ally) == null;
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);
        }

        /// <summary>
        /// On the flyer's turn: Land is pressed at the flyer's height, the flyer climbs one step by the ascend key's
        /// command (charged as that climb) and the panel refreshes, and the press is released. The flyer must not land, and
        /// only the climb may be billed; the click must be refused as a changed height.
        /// </summary>
        private IEnumerator HeldLandHeightChange(UnitEntityData flyer, TurnController turn, JObject into)
        {
            var record = new JObject();
            into["heldLandHeightChange"] = record;
            float? pressedAltitude = product.OwnedAltitude(flyer);
            JObject pressedOn = PanelState(flyer);
            record["pressedOn"] = pressedOn;
            float before = turn.GetRemainingTime();
            float speed = flyer.CurrentSpeedMps;
            int actionsBefore = product.PanelActions.Length;
            PointerEventData press = UguiDown("land");
            record["pointerDown"] = press != null;
            record["ascend"] = product.Command(flyer, "ascend");
            for (int frame = 0; frame < 30; frame++) yield return null;
            float? raised = product.OwnedAltitude(flyer);
            JObject beforeRelease = PanelState(flyer);
            record["beforeRelease"] = beforeRelease;
            bool clicked = press != null && UguiRelease("land", press);
            record["clickHandled"] = clicked;
            yield return Seconds(1f);
            float after = turn.GetRemainingTime();
            string[] fresh = product.PanelActions.Skip(actionsBefore).ToArray();
            record["newActions"] = new JArray(fresh);
            record["altitudes"] = new JArray(pressedAltitude, raised, product.OwnedAltitude(flyer));
            record["spentSeconds"] = before - after;
            record["climbSeconds"] = raised.HasValue && pressedAltitude.HasValue && speed > 0f ? (raised.Value - pressedAltitude.Value) / speed : (float?)null;
            record["message"] = product.PlayerMessage;
            record["kind"] = UguiKind;
            Check("ui panel combat: a Land press held while the height changed landed nothing and billed no landing",
                press != null && clicked && pressedAltitude.HasValue && raised.HasValue && raised.Value > pressedAltitude.Value
                && fresh.Length == 1 && fresh[0].StartsWith("land: Flight: the character's height changed while the button was held; nothing was done.", StringComparison.Ordinal)
                && product.OwnedAltitude(flyer) == raised && Near(before - after, (raised.Value - pressedAltitude.Value) / speed, 0.01f), record);
        }

        private bool moveOrderCounterInstalled;

        /// <summary>Counts every move order the game runs (UnitCommands.Run with a move command, for any unit), at dispatch.</summary>
        private void EnsureMoveOrderCounter()
        {
            if (moveOrderCounterInstalled) return;
            moveOrderCounterInstalled = true;
            // A postfix: Run binds the command's executor itself (Codex round 5), so it is read after Run.
            var postfix = new HarmonyMethod(typeof(MoveOrderCounter).GetMethod(nameof(MoveOrderCounter.Postfix), BindingFlags.Static | BindingFlags.NonPublic));
            foreach (MethodInfo run in typeof(UnitCommands).GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(m => m.Name == nameof(UnitCommands.Run)))
                harmony.Patch(run, null, postfix);
        }

        internal static class MoveOrderCounter
        {
            public static int Count { get; private set; }

            /// <summary>Move orders dispatched: the executor's unique id and the destination (UnitMoveTo only).</summary>
            public static readonly List<KeyValuePair<string, Vector3>> Moves = new List<KeyValuePair<string, Vector3>>();

            // A command whose type is a move (UnitMoveTo, UnitMoveContiniously and the like); the one-argument overload may
            // call the three-argument one, so one order can count twice: only a count of zero is relied on.
            internal static void Postfix(UnitCommand cmd)
            {
                if (cmd == null || !cmd.GetType().Name.Contains("Move")) return;
                Count++;
                if (cmd is UnitMoveTo move && move.Executor != null) Moves.Add(new KeyValuePair<string, Vector3>(move.Executor.UniqueId, move.Target));
            }
        }
    }
}
