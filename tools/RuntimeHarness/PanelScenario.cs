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
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S04-1 native scenario ("s04-ui-panel", run as "s04-ui-panel-open" in the qualified open area): the flight panel
    /// operated with the mouse. Every panel action is a left click posted as window messages to the game's own window at
    /// the button's position (<see cref="NativeMouse"/>), and is counted only when the product's panel recorded that same
    /// button. The test flyer (the fixture's human, given the vanilla Red Wings in the isolated copy) is selected; the
    /// panel must stay hidden until it has Wings, then appear and say it can fly. Out of combat: Take off plans a free
    /// takeoff to 3 m, Confirm takes off, a planned climb to 5 m is cancelled with nothing changed. In native turn-based
    /// combat, on the flyer's turn after a walk has used most of its movement: a climb beyond the movement left is shown
    /// refused with its reason, Confirm refuses it and spends nothing, Lower recovers an affordable climb and Confirm spends
    /// exactly the quoted movement; on its next turn Land, with its cost shown, lands it for exactly the quoted movement.
    /// No click on the panel may issue a move order or move the flyer.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private readonly List<JObject> panelClicks = new List<JObject>();

        private IEnumerator UiPanel(UnitEntityData flyer, UnitEntityData ally)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var panel = new JObject();
            stages.Add(new JObject { ["label"] = "ui-panel", ["panel"] = panel });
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
            Check("ui panel: Take off planned a takeoff to 3.0 m, free out of combat, and changed nothing",
                product.PanelPlannedAltitude == 3f && product.OwnedAltitude(flyer) == null && LinesContain(planned, "Take off to 3.0 m?") && LinesContain(planned, "Free out of combat."), planned);

            yield return ClickPanel(flyer, "confirm", outOfCombat, "takeoffConfirm");
            if (!LastClickReceived()) yield break;
            yield return Seconds(1f);
            JObject tookOff = PanelState(flyer);
            outOfCombat["afterTakeoff"] = tookOff;
            Check("ui panel: Confirm took off to the planned 3.0 m", product.OwnedAltitude(flyer) == 3f && product.PanelPlannedAltitude == null && LinesContain(tookOff, "Flying at 3.0 m"), tookOff);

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
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, flyer.Position + flyer.View.transform.forward * 10f);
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
            Vector3 start = flyer.Position;
            Vector3 destination = ObstacleAnalyzer.GetNearestNode(start - flyer.View.transform.forward * 6f).clampedPosition;
            var walk = new UnitMoveTo(destination, 0.3f) { ForcedPath = new ForcedPath(new List<Vector3> { start, destination }) };
            combat["remainingBeforeWalk"] = turn.GetRemainingTime();
            flyer.Commands.Run(walk);
            for (float w = 0f; w < 10f && !walk.IsFinished; w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.5f);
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
            yield return ClickPanel(flyer, "confirm", combat, "recoveredConfirm");
            if (!LastClickReceived()) yield break;
            yield return Seconds(0.5f);
            float after = turn.GetRemainingTime();
            JObject afterRecovered = PanelState(flyer);
            afterRecovered["spentSeconds"] = before - after;
            afterRecovered["quotedSeconds"] = recovered == null ? (float?)null : recovered[2];
            combat["afterRecoveredConfirm"] = afterRecovered;
            Check("ui panel combat: Lower recovered an affordable climb, and Confirm spent exactly the quoted movement",
                recovered != null && recovered[6] == 1f && recovered[0] > 3f && product.OwnedAltitude(flyer) == recovered[0] && Near(before - after, recovered[2], 0.01f)
                && LinesContain(recoveredPlan, "Costs ") && product.PanelPlannedAltitude == null, afterRecovered);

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
            float? altitudeBeforeLanding = product.OwnedAltitude(flyer);
            JObject landShown = PanelState(flyer);
            combat["landingShown"] = landShown;
            yield return Shot("06-landing-shown");
            float landBefore = next.GetRemainingTime();
            float landSpeed = flyer.CurrentSpeedMps;
            yield return ClickPanel(flyer, "land", combat, "land");
            if (!LastClickReceived()) yield break;
            yield return Seconds(1f);
            float landAfter = next.GetRemainingTime();
            JObject landed = PanelState(flyer);
            landed["spentSeconds"] = landBefore - landAfter;
            landed["expectedSeconds"] = altitudeBeforeLanding.HasValue && landSpeed > 0f ? altitudeBeforeLanding.Value / landSpeed : (float?)null;
            combat["afterLanding"] = landed;
            yield return Shot("07-landed");
            string landLine = ((JArray)landShown["lines"]).Select(t => (string)t).FirstOrDefault(l => l.StartsWith("Landing: ", StringComparison.Ordinal));
            Check("ui panel combat: Land, with its cost shown, landed the flyer and spent exactly the quoted movement",
                altitudeBeforeLanding.HasValue && landLine != null && landLine.StartsWith("Landing: Costs " + (altitudeBeforeLanding.Value / 0.3048f).ToString("0.#") + " ft", StringComparison.Ordinal)
                && product.OwnedAltitude(flyer) == null && Near(landBefore - landAfter, altitudeBeforeLanding.Value / landSpeed, 0.01f), landed);
            Check("ui panel: after landing the panel shows the grounded flyer again", product.PanelVisible && product.PanelUnitId == flyer.UniqueId && LinesContain(landed, ": can fly."), landed);

            // Every click: posted to the game's window, received by its own button, never a move order.
            panel["clicks"] = new JArray(panelClicks);
            Check("ui panel: every click was a mouse message posted to the game window and received by its own button",
                panelClicks.Count >= 10 && panelClicks.All(c => (string)c["status"] == "pass" && (bool)c["received"]), new JObject { ["clicks"] = panelClicks.Count, ["foregroundAtEveryClick"] = panelClicks.All(c => c["foreground"]?.Type == JTokenType.Boolean && (bool)c["foreground"]) });
            Check("ui panel: no click on the panel issued a move order or moved the flyer",
                panelClicks.Count >= 10 && panelClicks.All(c => !(bool)c["moveOrderSeen"] && (float)c["moved"] < 0.05f), new JObject { ["clicks"] = panelClicks.Count, ["largestMove"] = panelClicks.Max(c => (float)c["moved"]) });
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
            if (!received) Check("ui panel: every click was a mouse message posted to the game window and received by its own button", false, last);
            return received;
        }

        private static bool LinesContain(JObject state, string fragment) =>
            state?["lines"] is JArray lines && lines.Any(l => ((string)l).Contains(fragment));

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
        /// One left click on a panel button, as mouse messages to the game's window at the button's centre; recorded with
        /// whether the panel received exactly that button and whether anything ordered the flyer to move meanwhile.
        /// </summary>
        private IEnumerator ClickPanel(UnitEntityData flyer, string button, JObject into, string label)
        {
            var record = new JObject { ["label"] = label, ["button"] = button, ["received"] = false, ["status"] = "not_run", ["moveOrderSeen"] = false, ["moved"] = 0f };
            into[label] = record;
            panelClicks.Add(record);
            float[] rect = product.PanelButtonRect(button);
            int[] client = NativeMouse.ClientSize();
            record["rect"] = rect == null ? null : new JArray(rect);
            record["client"] = client == null ? null : new JArray(client);
            record["screen"] = Screen.width + "x" + Screen.height;
            if (rect == null || client == null || Screen.width <= 0 || Screen.height <= 0) yield break;

            // Unity's screen origin is the bottom left; the window's client area is the same pixels, origin top left.
            float centreX = (rect[0] + rect[2]) / 2f, centreY = (rect[1] + rect[3]) / 2f;
            int x = (int)Math.Round(centreX * client[0] / Screen.width);
            int y = (int)Math.Round((Screen.height - centreY) * client[1] / Screen.height);
            int actionsBefore = product.PanelActions.Length;
            Vector3 position = flyer.Position;
            bool moveSeen = false;
            NativeKeyboard.EnsureForeground();
            var click = new NativeMouse.Click();
            IEnumerator run = NativeMouse.LeftClick(x, y, click);
            while (run.MoveNext())
            {
                moveSeen |= flyer.Commands.Raw.Any(c => c is UnitMoveTo);
                yield return run.Current;
            }

            for (int frame = 0; frame < 10; frame++)
            {
                moveSeen |= flyer.Commands.Raw.Any(c => c is UnitMoveTo);
                yield return null;
            }

            string[] actions = product.PanelActions;
            string[] fresh = actions.Length >= actionsBefore ? actions.Skip(actionsBefore).ToArray() : actions;
            record["status"] = click.Status;
            record["events"] = click.EventsPosted;
            record["window"] = click.Window;
            record["process"] = click.Process;
            record["gameProcess"] = NativeKeyboard.GameProcess;
            record["point"] = new JArray(click.X, click.Y);
            record["foreground"] = click.ForegroundAtClick;
            record["newActions"] = new JArray(fresh);
            record["received"] = click.Status == "pass" && click.Process == NativeKeyboard.GameProcess && fresh.Length == 1
                && (fresh[0] == button || fresh[0].StartsWith(button + ":", StringComparison.Ordinal));
            record["moveOrderSeen"] = moveSeen;
            record["moved"] = new Vector2(flyer.Position.x - position.x, flyer.Position.z - position.z).magnitude;
            record["after"] = PanelState(flyer);
        }
    }
}
