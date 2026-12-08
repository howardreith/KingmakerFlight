using System;
using System.Collections;
using System.Reflection;
using Kingmaker.Assets.Console.GamepadInput;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Invokes one of the game's own gamepad bindings directly: the handler a layer bound for an action and event type,
    /// called with an empty event (no gamepad input of any kind). A harness exercise of the game's own controls, recorded
    /// with the tier name below; used where the game's console UI waits for a button its event-driven layers alone
    /// receive (run 20261208T050233Z: the "Get Ready for Battle" window holds turn-based combat until A is pressed).
    /// Read by reflection (the bindings' Rewired types are not referenced).
    /// </summary>
    internal static class GameBinds
    {
        public const string Tier = "game-binding-invoked-by-harness";

        /// <summary>
        /// Invokes the bound, enabled handler of <paramref name="layer"/> for <paramref name="actionId"/> and
        /// <paramref name="eventType"/> (a Rewired InputActionEventType name). Returns a record of what was found and done.
        /// </summary>
        public static JObject Invoke(InputLayer layer, int actionId, string eventType)
        {
            var record = new JObject { ["tier"] = Tier, ["layer"] = layer?.ContextName, ["action"] = actionId, ["event"] = eventType, ["invoked"] = false };
            if (layer == null) return record;
            FieldInfo field = typeof(InputLayer).GetField("m_Binds", BindingFlags.Instance | BindingFlags.NonPublic);
            if (!(field?.GetValue(layer) is IEnumerable binds)) return record;
            foreach (object bind in binds)
            {
                Type t = bind.GetType();
                object Field(string name) => t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(bind);
                if (!(Field("ActionId") is int id) || id != actionId) continue;
                if (Field("EventType")?.ToString() != eventType) continue;
                if (!(Field("Bound") is bool bound) || !bound) continue;
                if (!(Field("ActionHandler") is Delegate handler)) continue;
                ParameterInfo[] parameters = handler.Method.GetParameters();
                if (parameters.Length != 1) continue;
                try
                {
                    object empty = Activator.CreateInstance(parameters[0].ParameterType);
                    handler.DynamicInvoke(empty);
                    record["invoked"] = true;
                }
                catch (Exception exception)
                {
                    Exception inner = exception.InnerException ?? exception;
                    record["error"] = inner.GetType().Name + ": " + inner.Message;
                }

                return record;
            }

            record["error"] = "no bound handler for that action and event";
            return record;
        }
    }
}
