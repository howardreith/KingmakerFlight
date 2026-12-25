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

        // Hover a screen point for a while, then press and release there, as a player clicks.
        private IEnumerator PlayerClickAt(Vector2 at, float hover, JObject row)
        {
            DestinationSample input = PlayerPointer();
            input.Ctrl = false;
            input.Ui = false;
            ScriptPoint(input, at, false);
            yield return Seconds(hover);
            row["hovered"] = PointerSees(at);
            ScriptPoint(input, at, true);
            yield return Frames(3);
            ScriptPoint(input, at, false);
            yield return Frames(3);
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
