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
        internal static bool InjectedThisFrame => Time.frameCount == pressedFrame;

        // A second button pressed in the same frame (two buttons in one poll), or -1.
        private static int pressedAlso = -1;

        /// <summary>A held action: reported held (GetButton) until <see cref="heldUntil"/>, down (GetButtonDown) on its first frame.</summary>
        private static int heldAction = -1;
        private static int heldFirstFrame = -1;
        private static float heldUntil = -1f;

        /// <summary>
        /// Called once inside the product's own read that first answers an injected press or held press (then cleared): the lab
        /// observes the game at the very poll that sees the input (Codex R2, R1-F6). The frame it ran in is kept.
        /// </summary>
        public static Action OnFirstRead;

        public static int FirstReadFrame = -1;

        private static void FirstRead()
        {
            Action observe = OnFirstRead;
            OnFirstRead = null;
            if (observe == null) return;
            FirstReadFrame = Time.frameCount;
            try { observe(); }
            catch (Exception) { }
        }

        /// <summary>Reads answered by an injected press, by action id (diagnostics).</summary>
        public static readonly Dictionary<int, int> ReadsAnswered = new Dictionary<int, int>();

        /// <summary>Patches the player's button reads once; returns an error, or null.</summary>
        public static string Install(HarmonyInstance harmony)
        {
            if (installed) return null;
            try
            {
                Type player = Type.GetType("Rewired.Player, Rewired_Core", true);
                foreach (KeyValuePair<string, string> pair in new[] { new KeyValuePair<string, string>("GetButtonDown", nameof(DownPrefix)), new KeyValuePair<string, string>("GetButton", nameof(HeldPrefix)) })
                {
                    MethodInfo read = player.GetMethod(pair.Key, BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int) }, null);
                    if (read == null) return "Rewired.Player." + pair.Key + "(int) not found";
                    harmony.Patch(read, new HarmonyMethod(typeof(VirtualPad).GetMethod(pair.Value, BindingFlags.Static | BindingFlags.NonPublic)), null);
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
        /// <summary>Presses two buttons in the same next frame (one poll sees both), then waits two more frames.</summary>
        public static IEnumerator PressTogether(int first, int second)
        {
            pressedAction = first;
            pressedAlso = second;
            pressedFrame = Time.frameCount + 1;
            for (int frame = 0; frame < 3; frame++) yield return null;
            pressedAction = -1;
            pressedAlso = -1;
            pressedFrame = -1;
        }

        public static void NextPoll(int actionId)
        {
            pressedAction = actionId;
            pressedFrame = Time.frameCount + 1;
        }

        public static void ThisPoll(int actionId)
        {
            pressedAction = actionId;
            pressedFrame = Time.frameCount;
        }

        public static IEnumerator Press(int actionId)
        {
            pressedAction = actionId;
            pressedFrame = Time.frameCount + 1;
            for (int frame = 0; frame < 3; frame++) yield return null;
            pressedAction = -1;
            pressedFrame = -1;
        }

        /// <summary>
        /// Holds <paramref name="actionId"/> for <paramref name="seconds"/> (unscaled): down in the next frame, held until the
        /// time is up, then released; waits a few frames more for the reader to act.
        /// </summary>
        public static IEnumerator Hold(int actionId, float seconds)
        {
            heldAction = actionId;
            heldFirstFrame = Time.frameCount + 1;
            heldUntil = Time.unscaledTime + seconds;
            while (Time.unscaledTime < heldUntil) yield return null;
            heldAction = -1;
            heldFirstFrame = -1;
            for (int frame = 0; frame < 3; frame++) yield return null;
        }

        /// <summary>Begins holding <paramref name="actionId"/> (down in the next frame) until <see cref="EndHold"/>.</summary>
        public static void BeginHold(int actionId)
        {
            heldAction = actionId;
            heldFirstFrame = Time.frameCount + 1;
            heldUntil = float.MaxValue;
        }

        /// <summary>Releases the action <see cref="BeginHold"/> held.</summary>
        public static void EndHold()
        {
            heldAction = -1;
            heldFirstFrame = -1;
            heldUntil = -1f;
        }

        // The parameter is named as Rewired names it, so Harmony binds it. GetButtonDown is patched with DownPrefix.
        private static bool HeldPrefix(int actionId, ref bool __result)
        {
            if (actionId == heldAction && Time.frameCount >= heldFirstFrame && Time.unscaledTime < heldUntil)
            {
                Count(actionId);
                __result = true;
                return false;
            }

            return ButtonPrefix(actionId, ref __result);
        }

        private static bool DownPrefix(int actionId, ref bool __result)
        {
            if (actionId == heldAction && Time.frameCount == heldFirstFrame)
            {
                Count(actionId);
                FirstRead();
                __result = true;
                return false;
            }

            return ButtonPrefix(actionId, ref __result);
        }

        private static void Count(int actionId) => ReadsAnswered[actionId] = ReadsAnswered.TryGetValue(actionId, out int count) ? count + 1 : 1;

        private static bool ButtonPrefix(int actionId, ref bool __result)
        {
            if ((actionId != pressedAction && actionId != pressedAlso) || Time.frameCount != pressedFrame) return true;
            ReadsAnswered[actionId] = ReadsAnswered.TryGetValue(actionId, out int count) ? count + 1 : 1;
            FirstRead();
            __result = true;
            return false;
        }
    }
}
