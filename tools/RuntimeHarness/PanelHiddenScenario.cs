using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-D native scenario ("s06-panel-hidden", run as "s06-panel-hidden-open"): ordinary mouse-and-keyboard play has no
    /// flight panel. With the diagnostic option at its default (off), A (Red Draconic Wings) is flown through the normal
    /// controls only: the Wings icon takes it off, a Shift aim (injected gesture reads, as in "s05-aim") moves and raises
    /// it, a refused aim is reported through Flight's message, and the Wings icon lands it. At every stage (grounded,
    /// hovering, aiming, moving, landed) the panel is not shown, none of its objects exists in the scene, and nothing of
    /// Flight's is under the pointer where the panel used to be; each stage has a still. The cost and refusal feedback
    /// comes from the icon's hint, the aerial preview's label and Flight's messages. Then the diagnostic option is switched
    /// on and off again while A is airborne with a plan pending: the panel appears and disappears, the plan is dropped
    /// with it, and the flight (its serial, height and recorded events) does not change.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PanelHidden(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "panel-hidden", ["panelHidden"] = record });
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            EnsureMoveOrderCounter();
            bool diagnosticBefore = product.DiagnosticPanel;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDiagnosticPanel", () => product.DiagnosticPanel = diagnosticBefore));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landPanelHiddenParticipants", () => LandIfHeld(a, b)));
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            var setup = new JObject
            {
                ["foreground"] = foreground, ["diagnosticDefault"] = diagnosticBefore, ["gamepadAvailable"] = product.GamepadAvailable,
                ["source"] = product.ActiveFlightSource(a), ["slot"] = EnsureWingsSlot(a, wings), ["wingsActionReady"] = product.WingsActionReady, ["aimReady"] = product.AimReady,
            };
            record["setup"] = setup;
            yield return Seconds(1f);
            ActionBarSlot slot = WingsSlot(a, wings);
            setup["slotFound"] = slot != null;
            Check("panel hidden setup: mouse-and-keyboard mode, the diagnostic option off by default, A selected with recognized Wings and its Wings icon on the bar",
                !diagnosticBefore && !product.GamepadAvailable && product.ActiveFlightSource(a) != null && slot != null && product.WingsActionReady && product.AimReady, setup);
            if (slot == null) yield break;

            // 1. Grounded, Wings on, selected: where Sprint 04 showed the panel offering Take off.
            var grounded = new JObject { ["panel"] = NoPanel(), ["hint"] = Hover(slot)["hint"] };
            record["grounded"] = grounded;
            yield return Shot("p01-grounded-no-panel");
            // The hint as a drawn frame showed it (review of S06-D: the hint's text alone does not show it was drawn).
            grounded["drawnHint"] = DrawnHint();
            Unhover(slot);

            // 2. Take off by the Wings icon; hovering.
            yield return ClickSlot(a, slot, record, "takeoffClick");
            yield return Seconds(1.5f);
            float? hoverHeight = product.OwnedAltitude(a);
            var hovering = new JObject { ["panel"] = NoPanel(), ["ownedAltitude"] = hoverHeight, ["readout"] = new JArray(product.ReadoutLines()), ["hint"] = Hover(slot)["hint"] };
            record["hovering"] = hovering;
            yield return Shot("p02-hovering-no-panel");
            hovering["drawnHint"] = DrawnHint();
            Unhover(slot);
            Check("panel hidden: grounded with Wings and hovering after the Wings icon's takeoff, no panel is shown, none of its objects exists and nothing of Flight's is under the pointer where it used to be; the icon's hint carries the order and its cost",
                Absent(grounded["panel"]) && Absent(hovering["panel"]) && hoverHeight.HasValue && LastToolbarClickReached()
                && ((string)grounded["hint"] ?? "").Contains("Click to take off to") && ((string)grounded["hint"] ?? "").Contains("Free out of combat")
                && (bool)grounded["drawnHint"]["drawnJustNow"] && ((string)grounded["drawnHint"]["text"] ?? "").Contains("Click to take off to")
                && ((string)hovering["hint"] ?? "").Contains("Click to land from") && (bool)hovering["drawnHint"]["drawnJustNow"]
                && ((string)hovering["drawnHint"]["text"] ?? "").Contains("Click to land from") && hovering["readout"].Any(l => ((string)l).Contains("flying at")), record);
            if (!hoverHeight.HasValue) yield break;

            // 3. Aiming: a point 4 m ahead, two steps up.
            StartInjector();
            Vector3 forward = a.View.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            Vector3 point = ObstacleAnalyzer.GetNearestNode(GroundOf(a) + forward * 4f).clampedPosition;
            var aiming = new JObject();
            record["aiming"] = aiming;
            yield return AimTo(a, point, 53f, aiming);
            aiming["panel"] = NoPanel();
            aiming["label"] = LabelOnScreen();
            yield return Shot("p03-aiming-no-panel");
            float target = (float?)aiming["preview"]["target"] ?? -1f;

            // 4. Moving: sampled all the way.
            yield return CommitAim(a, point, 53f, aiming);
            int samples = 0, withPanel = 0;
            bool shot = false;
            for (float w = 0f; w < 15f && !((a.Position - point).To2D().magnitude <= 0.6f && !a.View.MovementAgent.IsReallyMoving); w += 0.1f)
            {
                samples++;
                if (!Absent(NoPanel())) withPanel++;
                if (!shot && (a.Position - point).To2D().magnitude < 2.5f)
                {
                    shot = true;
                    yield return Shot("p04-moving-no-panel");
                }

                yield return Seconds(0.1f);
            }

            yield return Seconds(1f);
            aiming["movingSamples"] = samples;
            aiming["movingSamplesWithPanel"] = withPanel;
            aiming["arrived"] = Arrival(a, point, target);
            aiming["panelAfterArrival"] = NoPanel();
            Check("panel hidden: while aiming (the preview's label carries the height and the cost) and while the committed order moved A to the point and height, no panel was shown or built",
                (bool)aiming["preview"]["active"] && ((string)aiming["preview"]["label"] ?? "").Contains("free out of combat") && (bool)aiming["label"]["whollyOnScreen"] && Absent(aiming["panel"])
                && samples >= 5 && withPanel == 0 && (bool)aiming["arrived"]["atPoint"] && (bool)aiming["arrived"]["atHeight"] && Absent(aiming["panelAfterArrival"]), aiming);

            // 5. A refusal reaches the player without the panel: a height change to the height A already holds.
            var refused = new JObject();
            record["refused"] = refused;
            yield return AimTo(a, a.Position, 0f, refused);
            refused["label"] = LabelOnScreen();
            yield return CommitAim(a, a.Position, 0f, refused);
            yield return Seconds(0.5f);
            refused["message"] = product.PlayerMessage;
            refused["readout"] = new JArray(product.ReadoutLines());
            refused["panel"] = NoPanel();
            Check("panel hidden: a refused order is shown refused in the preview's label and reported through Flight's message, with no panel",
                !(bool)refused["preview"]["allowed"] && ((string)refused["preview"]["label"] ?? "").Contains("refused") && (bool)refused["label"]["whollyOnScreen"] && (int)refused["commit"]["refused"] == 1
                && ((string)refused["message"] ?? "").Contains("cannot fly there") && refused["readout"].Any(l => ((string)l).Contains("cannot fly there")) && Absent(refused["panel"]), refused);

            // 6. The diagnostic option, on and off, with a plan pending: the panel comes and goes; the flight does not change.
            var diagnostic = new JObject();
            record["diagnostic"] = diagnostic;
            long serial = product.FlightSerialOf(a);
            float? height = product.OwnedAltitude(a);
            long events = product.EventsRecorded;
            int orders = MoveOrderCounter.Count;
            product.DiagnosticPanel = true;
            yield return Seconds(0.5f);
            diagnostic["optionSavedOn"] = SaveOption();
            diagnostic["shown"] = PanelState(a);
            yield return ClickPanel(a, "higher", diagnostic, "higher", true);
            yield return Seconds(0.3f);
            diagnostic["planned"] = PanelState(a);
            yield return Shot("p05-diagnostic-panel-on");
            // Switched off with the plan pending: hidden in the same call, before any frame (review of S06-D: a click
            // arriving before the next refresh could still act).
            product.DiagnosticPanel = false;
            diagnostic["hiddenInTheSameCall"] = new JObject { ["visible"] = product.PanelVisible, ["planned"] = product.PanelPlannedAltitude, ["pressAccepted"] = product.PanelPress("confirm") };
            yield return Seconds(0.5f);
            diagnostic["optionSavedOff"] = SaveOption();
            diagnostic["hidden"] = PanelState(a);
            diagnostic["hiddenObjects"] = NoPanel(true);
            yield return Shot("p06-diagnostic-panel-off");
            diagnostic["serialSame"] = product.FlightSerialOf(a) == serial;
            diagnostic["heightSame"] = product.OwnedAltitude(a) == height;
            diagnostic["eventsDuring"] = product.EventsRecorded - events;
            diagnostic["moveOrdersDuring"] = MoveOrderCounter.Count - orders;
            Check("panel hidden: the diagnostic option shows the panel for A with its buttons working (Higher planned a climb) and hides it again with the plan dropped; neither changes the flight (same flight, same height, no event, no move order)",
                (bool)diagnostic["shown"]["visible"] && (bool)diagnostic["shown"]["showsFlyer"] && (bool)diagnostic["higher"]["received"] && (float?)diagnostic["planned"]["planned"] == height + 1f
                && !(bool)diagnostic["hiddenInTheSameCall"]["visible"] && diagnostic["hiddenInTheSameCall"]["planned"].Type == JTokenType.Null && !(bool)diagnostic["hiddenInTheSameCall"]["pressAccepted"]
                && !(bool)diagnostic["hidden"]["visible"] && diagnostic["hidden"]["planned"].Type == JTokenType.Null && (bool)diagnostic["hiddenObjects"]["nothingInteractive"]
                && (bool)diagnostic["serialSame"] && (bool)diagnostic["heightSame"] && (long)diagnostic["eventsDuring"] == 0 && (int)diagnostic["moveOrdersDuring"] == 0, diagnostic);

            // The option is the mod manager's: its drawing and saving callbacks are registered with the loader, and saving
            // writes the option's value (review of S06-D: the scenario set the option through the API alone).
            Check("panel hidden: the option is registered with the mod manager (its window and save callbacks) and saving wrote its value, on and then off, to the mod's settings file in the isolated copy",
                (bool?)diagnostic["optionSavedOn"]["onGuiRegistered"] == true && (bool?)diagnostic["optionSavedOn"]["onSaveGuiRegistered"] == true
                && (bool?)diagnostic["optionSavedOn"]["fileSaysOn"] == true && (bool?)diagnostic["optionSavedOff"]["fileSaysOff"] == true, diagnostic);

            // 7. Selection away and back, then the landing by the Wings icon.
            var landing = new JObject();
            record["landing"] = landing;
            Select(b);
            yield return Seconds(0.7f);
            landing["otherSelected"] = NoPanel(true);
            Select(a);
            yield return Seconds(0.7f);
            slot = WingsSlot(a, wings);
            landing["reselected"] = NoPanel(true);
            if (slot != null) yield return ClickSlot(a, slot, landing, "landClick");
            yield return Seconds(1.5f);
            landing["landed"] = LandedUnit(a);
            landing["panel"] = NoPanel(true);
            landing["capturing"] = product.AimCapturing;
            landing["aimActive"] = product.AimActive;
            yield return Shot("p07-landed-no-panel");
            Check("panel hidden: after a selection change and the Wings icon's landing A is on the ground with no panel shown, nothing of it interactive, no plan, no aim and the game's pointer free",
                (bool)landing["otherSelected"]["nothingInteractive"] && (bool)landing["reselected"]["nothingInteractive"] && LandedUnit(a) && (bool)landing["panel"]["nothingInteractive"]
                && !(bool)landing["capturing"] && !(bool)landing["aimActive"] && product.PanelPlannedAltitude == null, landing);
        }

        /// <summary>
        /// What exists of the panel now: shown, built at all, its scene object, and whether anything of Flight's is under
        /// the pointer at the middle of where the panel was drawn. <paramref name="mayBeBuilt"/>: after the diagnostic option
        /// was used the hidden panel object may exist; it must then be inactive and take no pointer.
        /// </summary>
        private JObject NoPanel(bool mayBeBuilt = false)
        {
            var json = new JObject { ["visible"] = product.PanelVisible, ["built"] = product.PanelBuilt, ["planned"] = product.PanelPlannedAltitude, ["raycastPerformed"] = EventSystem.current != null };
            json["activeObject"] = GameObject.Find("KingmakerFlight.Panel") != null; // Find returns active objects only
            var hits = new List<RaycastResult>();
            var names = new JArray();
            if (EventSystem.current != null)
            {
                // The panel's middle at the mouse position: 12 + 180 px from the left, 290 + 200 px from the top, at 1920x1080.
                float scale = Screen.height / 1080f;
                var data = new PointerEventData(EventSystem.current) { position = new Vector2(192f * scale, Screen.height - 490f * scale) };
                EventSystem.current.RaycastAll(data, hits);
                foreach (RaycastResult hit in hits) names.Add(hit.gameObject.transform.root.name + "/" + hit.gameObject.name);
            }

            json["underPointerWherePanelWas"] = names;
            bool flightUnderPointer = names.Any(n => ((string)n).StartsWith("KingmakerFlight", StringComparison.Ordinal));
            // Without the game's event system no raycast was made: that is no evidence, so it does not count as clear.
            json["nothingInteractive"] = EventSystem.current != null && !product.PanelVisible && !(bool)json["activeObject"] && !flightUnderPointer && product.PanelPlannedAltitude == null;
            json["absent"] = (bool)json["nothingInteractive"] && (mayBeBuilt || !product.PanelBuilt);
            return json;
        }

        /// <summary>The Wings hint as the last drawn frame showed it, and whether that frame is this one or the one before.</summary>
        private JObject DrawnHint() => new JObject
        {
            ["text"] = product.WingsLastDrawnHint, ["frame"] = product.WingsLastDrawnFrame, ["now"] = Time.frameCount,
            ["drawnJustNow"] = Time.frameCount - product.WingsLastDrawnFrame <= 2,
        };

        /// <summary>
        /// Asks the mod manager to save Flight's options through the callback Flight registered, and reads the settings file
        /// it wrote beside the mod in the isolated copy (the copy's Mods folder is emptied at restoration).
        /// </summary>
        private JObject SaveOption()
        {
            var json = new JObject();
            try
            {
                UnityModManagerNet.UnityModManager.ModEntry mod = UnityModManagerNet.UnityModManager.FindMod("KingmakerFlight");
                json["found"] = mod != null;
                if (mod == null) return json;
                json["onGuiRegistered"] = mod.OnGUI != null;
                json["onSaveGuiRegistered"] = mod.OnSaveGUI != null;
                mod.OnSaveGUI?.Invoke(mod);
                string path = System.IO.Path.Combine(mod.Path, "Settings.xml");
                json["file"] = System.IO.File.Exists(path);
                string text = System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "";
                json["fileSaysOn"] = text.Contains("<DiagnosticPanel>true</DiagnosticPanel>");
                json["fileSaysOff"] = text.Contains("<DiagnosticPanel>false</DiagnosticPanel>");
            }
            catch (Exception exception)
            {
                json["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return json;
        }

        private static bool Absent(JToken panel) => panel != null && (bool?)panel["absent"] == true && (bool?)panel["built"] == false;
    }
}
