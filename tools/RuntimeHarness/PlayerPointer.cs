using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Continuation 2 (Pro review R47): a player's pointer for cells the lab drove with its own sample only. The game's own
    /// <c>PointerController.Tick</c> reads the scripted mouse position and button (<see cref="PointerWitness"/>), so the
    /// game's hover, its pointer world position, its turn-based path display, selection and click dispatch run as they do for
    /// a mouse; Flight's input sample is set to the same point. Each use records what the game's pointer saw.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private DestinationSample playerInput;

        // The game's pointer and Flight's sample, scripted together for the rest of the scenario.
        private DestinationSample PlayerPointer()
        {
            // A cell that already injects Flight's sample keeps its own: the game's pointer is scripted on it.
            if (AimInjector.Destination != null && !ReferenceEquals(AimInjector.Destination, playerInput))
            {
                ListenForPointerTicks();
                return AimInjector.Destination;
            }
            if (playerInput == null)
            {
                ListenForPointerTicks();
                StartInjector();
                playerInput = new DestinationSample();
                scenarioCleanups.Add(new KeyValuePair<string, Action>("player pointer", () =>
                {
                    PointerWitness.End();
                    if (ReferenceEquals(AimInjector.Destination, playerInput)) AimInjector.Destination = null;
                    playerInput = null;
                }));
            }
            AimInjector.Destination = playerInput;
            return playerInput;
        }

        // The screen point of a unit's body (its collider's centre, else a metre above its feet), and whether it is on screen.
        private static bool UnitOnScreen(UnitEntityData unit, out Vector2 at)
        {
            Collider body = unit.View != null ? unit.View.GetComponentInChildren<Collider>() : null;
            Vector3 world = body != null ? body.bounds.center : unit.Position + Vector3.up;
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(world);
            at = screen;
            return screen.z > 0f && Game.GetCamera().pixelRect.Contains(at);
        }

        // s17-h8 (20261225T122949Z, 123208Z): the screen point of the flyer's body was over another party member, so a player's
        // select picked him. A screen point on the unit's body where the game's own hit test finds the unit itself: the body's
        // centre, then points up, down and to either side of it (each try recorded).
        private static bool UnitUnderPointer(UnitEntityData unit, out Vector2 at, JArray tries)
        {
            at = Vector2.zero;
            if (unit?.View == null) return false;
            Collider body = unit.View.GetComponentInChildren<Collider>();
            Vector3 centre = body != null ? body.bounds.center : unit.Position + Vector3.up;
            float h = body != null ? Mathf.Max(.2f, body.bounds.extents.y * .6f) : .5f, w = body != null ? Mathf.Max(.1f, body.bounds.extents.x * .5f) : .2f;
            Camera camera = Game.GetCamera();
            Vector3 side = camera.transform.right;
            foreach (Vector3 world in new[] { centre, centre + Vector3.up * h, centre - Vector3.up * h, centre + side * w, centre - side * w, centre + Vector3.up * h + side * w, centre + Vector3.up * h - side * w })
            {
                Vector3 screen = camera.WorldToScreenPoint(world);
                if (!(screen.z > 0f && camera.pixelRect.Contains(screen))) { tries?.Add("off screen"); continue; }
                Game.Instance.ClickEventsController.SelectClickObject(screen, out GameObject hit, out Vector3 point, out var handler);
                var seen = hit != null ? hit.GetComponentInParent<Kingmaker.View.UnitEntityView>() : null;
                tries?.Add((hit != null ? hit.name : "none") + (seen != null ? " (" + seen.EntityData?.CharacterName + ")" : ""));
                if (seen != null && seen == unit.View) { at = screen; return true; }
            }
            return false;
        }

        // What the game's pointer sees at a screen point: the object and handler its own hit test finds, and its world position.
        private static JObject PointerSees(Vector2 at)
        {
            Game.Instance.ClickEventsController.SelectClickObject(at, out GameObject hit, out Vector3 point, out var handler);
            Vector3? world = Game.Instance.ClickEventsController.WorldPosition;
            return new JObject
            {
                ["object"] = hit != null ? hit.name : null,
                ["handler"] = handler?.GetType().Name,
                ["hit"] = new JArray(point.x, point.y, point.z),
                ["pointerWorld"] = world.HasValue ? new JArray(world.Value.x, world.Value.y, world.Value.z) : null,
            };
        }

        // Hover a screen point for a while, then press and release there, as a player clicks. The optional observer is called on
        // the frame after the press ("press") and the frame after the release ("release").
        private IEnumerator PlayerClickAt(Vector2 at, float hover, JObject row, Action<string> observe = null)
        {
            DestinationSample input = PlayerPointer();
            input.Ctrl = false;
            input.Ui = false;
            ScriptPoint(input, at, false);
            yield return Seconds(hover);
            row["hovered"] = PointerSees(at);
            ScriptPoint(input, at, true);
            yield return null;
            observe?.Invoke("press");
            yield return Frames(2);
            ScriptPoint(input, at, false);
            yield return null;
            observe?.Invoke("release");
            yield return Frames(2);
            EndScript(input);
        }

        // The game's own pointer at a screen point, button up, for cells that drive Flight with the lab's raw sample (the
        // teleport aim reads the game's pointer world position, which before R47 followed the real mouse and not the cell).
        private void GamePointerAt(float x, float y)
        {
            ListenForPointerTicks();
            PointerWitness.Playing = true;
            PointerWitness.Position = new Vector2(x, y);
            PointerWitness.Held = false;
        }

        // Hover a screen point without clicking (the game's pointer and Flight's sample stay there until EndScript).
        private IEnumerator PlayerHover(Vector2 at, float hover, JObject row, string key = "hovered")
        {
            DestinationSample input = PlayerPointer();
            ScriptPoint(input, at, false);
            yield return Seconds(hover);
            row[key] = PointerSees(at);
        }
    }
}
