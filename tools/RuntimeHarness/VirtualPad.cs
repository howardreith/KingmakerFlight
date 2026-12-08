using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Harmony12;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Injected gamepad action reads, for the S04-2 native scenarios when no physical gamepad is connected. A press makes
    /// the game's Rewired player report one action as pressed for one frame: <c>Player.GetButtonDown(int)</c> and
    /// <c>Player.GetButton(int)</c> return true for that action id in that frame, and every other read is Rewired's own.
    /// This reaches code that polls the player (Flight's gamepad mode does), not the game's own gamepad layers, which
    /// listen for Rewired's input events and so never see an injected read. Every press is recorded with that tier name;
    /// it is neither a physical press nor a Rewired virtual controller. Rewired is patched by reflection (the harness
    /// takes no Rewired reference).
    /// </summary>
    internal static class VirtualPad
    {
        public const string Tier = "injected-rewired-action-read";

        private static bool installed;
        private static int pressedAction = -1;
        private static int pressedFrame = -1;

        /// <summary>Reads answered by an injected press, by action id (diagnostics).</summary>
        public static readonly Dictionary<int, int> ReadsAnswered = new Dictionary<int, int>();

        /// <summary>Patches the player's button reads once; returns an error, or null.</summary>
        public static string Install(HarmonyInstance harmony)
        {
            if (installed) return null;
            try
            {
                Type player = Type.GetType("Rewired.Player, Rewired_Core", true);
                var prefix = new HarmonyMethod(typeof(VirtualPad).GetMethod(nameof(ButtonPrefix), BindingFlags.Static | BindingFlags.NonPublic));
                foreach (string name in new[] { "GetButtonDown", "GetButton" })
                {
                    MethodInfo read = player.GetMethod(name, BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                    if (read == null) return "Rewired.Player." + name + "(int) not found";
                    harmony.Patch(read, prefix, null);
                }

                installed = true;
                return null;
            }
            catch (Exception exception)
            {
                return exception.GetType().Name + ": " + exception.Message;
            }
        }

        /// <summary>
        /// Presses <paramref name="actionId"/> in the next frame only, then waits two more frames for the reader to act.
        /// </summary>
        public static IEnumerator Press(int actionId)
        {
            pressedAction = actionId;
            pressedFrame = Time.frameCount + 1;
            for (int frame = 0; frame < 3; frame++) yield return null;
            pressedAction = -1;
            pressedFrame = -1;
        }

        // The parameter is named as Rewired names it, so Harmony binds it.
        private static bool ButtonPrefix(int actionId, ref bool __result)
        {
            if (actionId != pressedAction || Time.frameCount != pressedFrame) return true;
            ReadsAnswered[actionId] = ReadsAnswered.TryGetValue(actionId, out int count) ? count + 1 : 1;
            __result = true;
            return false;
        }
    }
}
