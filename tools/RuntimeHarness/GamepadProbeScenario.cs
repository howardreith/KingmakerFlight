using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S04-2 preflight probe ("s04-gamepad-probe"): what the game's gamepad input offers in this installation, recorded
    /// without changing the product. It records the controller mode, Rewired's state (joysticks, custom controller
    /// definitions, the input actions and the player's maps), then switches the isolated copy to the game's gamepad mode,
    /// records every gamepad input layer and its bindings (action, event type, group) and screenshots the console UI, and
    /// switches back. Rewired is read by reflection (the harness takes no Rewired reference).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private Kingmaker.Game.ControllerModeType? controllerModeBefore;

        private IEnumerator GamepadProbe(UnitEntityData flyer)
        {
            var probe = new JObject();
            stages.Add(new JObject { ["label"] = "gamepad-probe", ["probe"] = probe });
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            yield return Seconds(1f);
            controllerModeBefore = Game.Instance.ControllerMode;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreControllerMode", () =>
            {
                if (controllerModeBefore.HasValue && Game.Instance.ControllerMode != controllerModeBefore.Value) Game.Instance.ControllerMode = controllerModeBefore.Value;
            }));
            probe["before"] = InputState();
            probe["rewired"] = RewiredState();
            yield return Shot("01-mouse-mode");

            Game.Instance.ControllerMode = Kingmaker.Game.ControllerModeType.Gamepad;
            yield return Seconds(3f);
            probe["gamepadMode"] = InputState();
            yield return Shot("02-gamepad-mode");
            yield return Seconds(2f);
            probe["gamepadModeLater"] = InputState();
            yield return Shot("03-gamepad-mode-later");

            Game.Instance.ControllerMode = controllerModeBefore.Value;
            yield return Seconds(2f);
            probe["restored"] = InputState();
            Check("gamepad probe: the input state, Rewired and the gamepad layers were recorded, and the controller mode was restored",
                probe["rewired"]?["error"] == null && Game.Instance.ControllerMode == controllerModeBefore.Value, new JObject
                {
                    ["modeBefore"] = controllerModeBefore.ToString(),
                    ["gamepadModeTook"] = (string)probe["gamepadMode"]["controllerMode"],
                    ["layersInGamepadMode"] = probe["gamepadMode"]["layers"] is JArray layers ? layers.Count : 0,
                });
        }

        private static JObject InputState()
        {
            var state = new JObject
            {
                ["controllerMode"] = Game.Instance.ControllerMode.ToString(),
                ["isControllerGamepad"] = Game.Instance.IsControllerGamepad,
                ["gameMode"] = Game.Instance.CurrentMode.ToString(),
                ["gamePadHasInstance"] = GamePad.HasInstance,
            };
            if (!GamePad.HasInstance) return state;
            try
            {
                GamePad pad = GamePad.Instance;
                state["consoleType"] = pad.Type.ToString();
                state["cursorEnabled"] = pad.CursorEnabled;
                state["inputLayerCanReceive"] = InputLayer.CanReceiveInput();
                state["currentLayer"] = pad.CurrentInputLayer?.ContextName;
                var layers = new JArray();
                if (pad.BaseLayer != null) layers.Add(Layer(pad.BaseLayer, "base"));
                foreach (InputLayer layer in pad.Layers ?? new List<InputLayer>()) layers.Add(Layer(layer, "pushed"));
                state["layers"] = layers;
            }
            catch (Exception exception)
            {
                state["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return state;
        }

        private static JObject Layer(InputLayer layer, string kind)
        {
            var binds = new JArray();
            FieldInfo field = typeof(InputLayer).GetField("m_Binds", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(layer) is IEnumerable list)
            {
                // Read by reflection: the bind's event type and enabled flag are Rewired and UniRx types the harness does not
                // reference.
                foreach (object bind in list)
                {
                    Type t = bind.GetType();
                    object F(string name) => t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(bind);
                    int action = F("ActionId") is int id ? id : -1;
                    object enabled = F("Enabled");
                    object enabledValue = enabled?.GetType().GetProperty("Value")?.GetValue(enabled, null);
                    var handler = F("ActionHandler") as Delegate;
                    binds.Add(new JObject
                    {
                        ["action"] = action,
                        ["actionName"] = Enum.IsDefined(typeof(Kingmaker.Blueprints.Console.RewiredActionType), action) ? ((Kingmaker.Blueprints.Console.RewiredActionType)action).ToString() : null,
                        ["event"] = F("EventType")?.ToString(),
                        ["group"] = F("Group") as string,
                        ["bound"] = F("Bound") is bool bound && bound,
                        ["enabled"] = enabledValue?.ToString(),
                        ["handler"] = handler?.Method == null ? null : handler.Method.DeclaringType?.FullName + "." + handler.Method.Name,
                    });
                }
            }

            return new JObject { ["kind"] = kind, ["context"] = layer.ContextName, ["binds"] = binds };
        }

        /// <summary>Rewired's state, read by reflection: readiness, joysticks, custom controller definitions, actions, the player's maps.</summary>
        private static JObject RewiredState()
        {
            var state = new JObject();
            try
            {
                Type reInput = Type.GetType("Rewired.ReInput, Rewired_Core", true);
                object Get(object target, Type type, string name) => type.GetProperty(name, BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance)?.GetValue(target, null);
                state["isReady"] = (bool)Get(null, reInput, "isReady");
                object controllers = Get(null, reInput, "controllers");
                Type controllerHelper = controllers.GetType();
                state["joystickCount"] = (int)Get(controllers, controllerHelper, "joystickCount");
                state["customControllerCount"] = (int)Get(controllers, controllerHelper, "customControllerCount");
                object mapping = Get(null, reInput, "mapping");
                Type mappingHelper = mapping.GetType();
                var definitions = new JArray();
                if (Get(mapping, mappingHelper, "CustomControllers") is IEnumerable custom)
                {
                    foreach (object definition in custom)
                    {
                        Type t = definition.GetType();
                        definitions.Add(new JObject { ["id"] = Get(definition, t, "id")?.ToString(), ["name"] = Get(definition, t, "name")?.ToString(), ["buttons"] = Get(definition, t, "buttonCount")?.ToString(), ["axes"] = Get(definition, t, "axisCount")?.ToString() });
                    }
                }

                state["customControllerDefinitions"] = definitions;
                var actions = new JArray();
                if (Get(mapping, mappingHelper, "Actions") is IEnumerable all)
                {
                    foreach (object action in all)
                    {
                        Type t = action.GetType();
                        actions.Add(new JObject { ["id"] = Get(action, t, "id")?.ToString(), ["name"] = Get(action, t, "name")?.ToString(), ["type"] = Get(action, t, "type")?.ToString() });
                    }
                }

                state["actions"] = actions;
                object players = Get(null, reInput, "players");
                if (Get(players, players.GetType(), "Players") is IEnumerable list)
                {
                    var ps = new JArray();
                    foreach (object player in list)
                    {
                        Type t = player.GetType();
                        object pc = Get(player, t, "controllers");
                        object maps = pc == null ? null : Get(pc, pc.GetType(), "maps");
                        var mapList = new JArray();
                        MethodInfo getAll = maps?.GetType().GetMethods().FirstOrDefault(m => m.Name == "GetAllMaps" && m.GetParameters().Length == 0);
                        if (getAll?.Invoke(maps, null) is IEnumerable allMaps)
                        {
                            foreach (object map in allMaps)
                            {
                                Type mt = map.GetType();
                                mapList.Add(new JObject { ["controllerType"] = Get(map, mt, "controllerType")?.ToString(), ["category"] = Get(map, mt, "categoryId")?.ToString(), ["layout"] = Get(map, mt, "layoutId")?.ToString(), ["enabled"] = Get(map, mt, "enabled")?.ToString(), ["elements"] = Get(map, mt, "elementMapCount")?.ToString() });
                            }
                        }

                        ps.Add(new JObject { ["id"] = Get(player, t, "id")?.ToString(), ["name"] = Get(player, t, "name")?.ToString(), ["joysticks"] = pc == null ? null : Get(pc, pc.GetType(), "joystickCount")?.ToString(), ["maps"] = mapList });
                    }

                    state["players"] = ps;
                }
            }
            catch (Exception exception)
            {
                state["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return state;
        }
    }
}
