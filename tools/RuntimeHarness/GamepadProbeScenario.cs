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

        private IEnumerator GamepadProbe(UnitEntityData flyer, UnitEntityData ally)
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

            // Run 20261208T034015Z: a runtime switch loads no gamepad layer (no base layer, none pushed). The console UI is
            // tried by loading an area in gamepad mode: the qualified open area through the game's own transition.
            yield return EnterOpenArea(flyer, ally, false);
            yield return Seconds(3f);
            probe["afterAreaLoadInGamepadMode"] = InputState();
            probe["openAreaEntered"] = openSpot.HasValue;
            yield return Shot("04-gamepad-mode-after-area-load");

            // Does a pushed layer displace the base layer's bindings, as Flight's mode relies on? An empty layer is pushed,
            // the stack recorded, and popped.
            var pushTest = new JObject();
            probe["pushedLayer"] = pushTest;
            if (GamePad.HasInstance)
            {
                var probeLayer = new InputLayer { ContextName = "KingmakerFlightProbe" };
                IDisposable handle = null;
                try { handle = GamePad.Instance.PushLayer(probeLayer); }
                catch (Exception exception) { pushTest["pushError"] = exception.GetType().Name + ": " + exception.Message; }
                yield return Seconds(1f);
                pushTest["whilePushed"] = InputState();
                try { pushTest["popped"] = GamePad.Instance.Layers.Contains(probeLayer) ? GamePad.Instance.PopLayer(probeLayer) : (bool?)null; }
                catch (Exception exception) { pushTest["popError"] = exception.GetType().Name + ": " + exception.Message; handle?.Dispose(); }
                yield return Seconds(1f);
                pushTest["afterPop"] = InputState();
            }

            Game.Instance.ControllerMode = controllerModeBefore.Value;
            yield return Seconds(2f);
            probe["restored"] = InputState();
            Check("gamepad probe: the input state, Rewired and the gamepad layers were recorded, and the controller mode was restored",
                probe["rewired"]?["error"] == null && Game.Instance.ControllerMode == controllerModeBefore.Value, new JObject
                {
                    ["modeBefore"] = controllerModeBefore.ToString(),
                    ["gamepadModeTook"] = (string)probe["gamepadMode"]["controllerMode"],
                    ["layersInGamepadMode"] = probe["gamepadMode"]["layers"] is JArray layers ? layers.Count : 0,
                    ["layersAfterAreaLoadInGamepadMode"] = probe["afterAreaLoadInGamepadMode"]?["layers"] is JArray loaded ? loaded.Count : 0,
                    ["openAreaEntered"] = probe["openAreaEntered"],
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

            object binded = typeof(InputLayer).GetField("LayerBinded", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(layer);
            object bindedValue = binded?.GetType().GetProperty("Value")?.GetValue(binded, null);
            return new JObject { ["kind"] = kind, ["context"] = layer.ContextName, ["layerBinded"] = bindedValue?.ToString(), ["binds"] = binds };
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

                // A virtual gamepad (Rewired custom controller): created from each definition, assigned to the game's
                // player, its maps read, then removed and destroyed. Nothing is pressed.
                var attempts = new JArray();
                MethodInfo create = controllerHelper.GetMethod("CreateCustomController", new[] { typeof(int) });
                MethodInfo destroy = controllerHelper.GetMethods().FirstOrDefault(m => m.Name == "DestroyCustomController");
                object gamePlayer = GamePad.HasInstance ? typeof(GamePad).GetProperty("Player").GetValue(GamePad.Instance, null) : null;
                foreach (JObject definition in definitions)
                {
                    var attempt = new JObject { ["definition"] = definition["id"] };
                    attempts.Add(attempt);
                    object virtualPad = null;
                    object pc = null;
                    try
                    {
                        virtualPad = create?.Invoke(controllers, new object[] { int.Parse((string)definition["id"]) });
                        attempt["created"] = virtualPad != null;
                        if (virtualPad == null || gamePlayer == null) continue;
                        pc = Get(gamePlayer, gamePlayer.GetType(), "controllers");
                        MethodInfo add = pc.GetType().GetMethods().First(m => m.Name == "AddController" && !m.IsGenericMethod && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType.Name == "Controller");
                        add.Invoke(pc, new[] { virtualPad, (object)false });
                        attempt["assigned"] = true;
                        object maps = Get(pc, pc.GetType(), "maps");
                        object id = Get(virtualPad, virtualPad.GetType(), "id");
                        Type controllerType = Type.GetType("Rewired.ControllerType, Rewired_Core", true);
                        MethodInfo getMaps = maps.GetType().GetMethods().FirstOrDefault(m => m.Name == "GetMaps" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == controllerType);
                        var mapList = new JArray();
                        if (getMaps?.Invoke(maps, new[] { Enum.Parse(controllerType, "Custom"), id }) is IEnumerable customMaps)
                            foreach (object map in customMaps)
                                mapList.Add(new JObject { ["category"] = Get(map, map.GetType(), "categoryId")?.ToString(), ["enabled"] = Get(map, map.GetType(), "enabled")?.ToString(), ["elements"] = Get(map, map.GetType(), "elementMapCount")?.ToString() });
                        attempt["maps"] = mapList;
                    }
                    catch (Exception exception)
                    {
                        attempt["error"] = (exception.InnerException ?? exception).GetType().Name + ": " + (exception.InnerException ?? exception).Message;
                    }
                    finally
                    {
                        try
                        {
                            if (virtualPad != null && pc != null) pc.GetType().GetMethods().First(m => m.Name == "RemoveController" && !m.IsGenericMethod && m.GetParameters().Length == 1).Invoke(pc, new[] { virtualPad });
                            if (virtualPad != null) attempt["destroyed"] = destroy?.Invoke(controllers, new[] { virtualPad })?.ToString();
                        }
                        catch (Exception exception)
                        {
                            attempt["cleanupError"] = (exception.InnerException ?? exception).Message;
                        }
                    }
                }

                state["virtualControllerAttempts"] = attempts;
            }
            catch (Exception exception)
            {
                state["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return state;
        }
    }
}
