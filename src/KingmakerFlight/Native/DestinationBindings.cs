using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Harmony12;
using Kingmaker.UI;
using Kingmaker.View;
using UnityEngine.EventSystems;

namespace KingmakerFlight.Native
{
    /// <summary>Scoped input boundaries used only by the experimental destination scheme.</summary>
    internal static class DestinationBindings
    {
        private static readonly List<MethodInfo> installed = new List<MethodInfo>();
        private static HarmonyInstance harmony;
        internal static bool Ready { get; private set; }

        internal static void Install(string id)
        {
            if (Ready) return;
            try
            {
                harmony = HarmonyInstance.Create(id);
                Hook(typeof(KeyboardAccess.Binding), "InputMatched", nameof(BindingPrefix));
                Hook(typeof(StandaloneInputModule), "SendSubmitEventToSelectedObject", nameof(SubmitPrefix));
                Hook(typeof(CameraZoom), "UpdateInputFromMouse", nameof(ZoomPrefix));
                Ready = true;
            }
            catch (Exception ex)
            {
                Remove();
                Main.Log("Experimental destination input unavailable: " + ex.Message);
            }
        }

        private static void Hook(Type type, string name, string prefix)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo method = type.GetMethod(name, all, null, Type.EmptyTypes, null);
            if (method == null) throw new MissingMethodException(type.Name, name);
            installed.Add(method);
            harmony.Patch(method, new HarmonyMethod(typeof(DestinationBindings).GetMethod(prefix, BindingFlags.NonPublic | BindingFlags.Static)), null, null);
            if (harmony.GetPatchInfo(method)?.Prefixes.Any(p => p.owner == harmony.Id) != true)
                throw new InvalidOperationException("Input hook missing at " + type.Name + "." + name);
        }

        internal static bool Remove()
        {
            Ready = false;
            foreach (MethodInfo method in installed.ToArray())
            {
                try
                {
                    harmony.Unpatch(method, HarmonyPatchType.Prefix, harmony.Id);
                    if (harmony.GetPatchInfo(method)?.Prefixes?.Any(p => p.owner == harmony.Id) != true)
                        installed.Remove(method);
                }
                catch (Exception ex) { Main.Log("Destination input removal: " + ex.Message); }
            }
            return installed.Count == 0;
        }

        private static bool BindingPrefix(KeyboardAccess.Binding __instance) => !FlightAim.OwnsDestinationKey(__instance.Key);

        private static bool SubmitPrefix() => !FlightAim.OwnsDestinationSubmit();

        private static bool ZoomPrefix() => !FlightAim.OwnsDestinationWheel();
    }
}
