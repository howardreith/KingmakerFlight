using System.Collections.Generic;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R23): the keyboard and mouse as Unity reports them, or, in a native test, a
    /// labelled raw sample in their place. The sample stands in for the devices only: every Flight decision downstream of
    /// them (the frame's input, the destination input, the pointer-mode gate, the teleport height gesture) runs exactly as
    /// for a player. The game's own reads of the devices are not replaced.
    /// </summary>
    internal static class RawInput
    {
        internal sealed class Sample
        {
            public Vector2 Pointer;
            public readonly HashSet<KeyCode> Held = new HashSet<KeyCode>();
            public readonly HashSet<KeyCode> Down = new HashSet<KeyCode>();
            public readonly bool[] Button = new bool[3];
            public readonly bool[] ButtonDown = new bool[3];
            public bool Focused = true;

            /// <summary>The frame the sample was given for, and the frame its presses (Down, ButtonDown) were first read on: a
            /// press counts on that one frame (the test's coroutine may give it after Flight's tick of the same frame).</summary>
            public int Frame;
            public int PressFrame = -1;
        }

        private static Sample lab;

        /// <summary>Frames a test's raw sample was read on since load.</summary>
        internal static int LabFrames { get; private set; }

        internal static bool LabActive => lab != null;

        /// <summary>A test's raw sample for this frame onward (held keys and the pointer persist until the next or Clear).</summary>
        internal static void Set(Sample sample)
        {
            sample.Frame = Time.frameCount;
            lab = sample;
        }

        internal static void Clear() => lab = null;

        private static Sample Lab
        {
            get
            {
                if (lab != null) LabFrames++;
                return lab;
            }
        }

        internal static bool GetKey(KeyCode key) => Lab is Sample s ? s.Held.Contains(key) : Input.GetKey(key);

        internal static bool GetKeyDown(KeyCode key) => Lab is Sample s ? Pressing(s) && s.Down.Contains(key) : Input.GetKeyDown(key);

        internal static bool GetMouseButton(int button) => Lab is Sample s ? button >= 0 && button < 3 && s.Button[button] : Input.GetMouseButton(button);

        internal static bool GetMouseButtonDown(int button) =>
            Lab is Sample s ? button >= 0 && button < 3 && Pressing(s) && s.ButtonDown[button] : Input.GetMouseButtonDown(button);

        private static bool Pressing(Sample s)
        {
            if (s.PressFrame < 0) s.PressFrame = Time.frameCount;
            return s.PressFrame == Time.frameCount;
        }

        internal static Vector3 MousePosition => Lab is Sample s ? new Vector3(s.Pointer.x, s.Pointer.y, 0f) : Input.mousePosition;

        internal static bool Focused => Lab is Sample s ? s.Focused : Application.isFocused;
    }
}
