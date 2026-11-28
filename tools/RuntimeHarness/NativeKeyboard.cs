using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Real operating-system key events, sent only while this game process owns the foreground window, so a test can
    /// never type into another application. Adapted from the owner's KingmakerSkipCinematic harness (MIT).
    /// </summary>
    internal static class NativeKeyboard
    {
        private const uint KeyUp = 0x0002;

        [DllImport("user32.dll")] private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint code, uint mapType);

        public static bool IsGameForeground()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint processId);
            return processId == (uint)Process.GetCurrentProcess().Id;
        }

        public static bool EnsureForeground()
        {
            if (IsGameForeground()) return true;
            IntPtr window = Process.GetCurrentProcess().MainWindowHandle;
            if (window != IntPtr.Zero) SetForegroundWindow(window);
            return IsGameForeground();
        }

        public static bool Send(byte virtualKey, bool down)
        {
            if (!IsGameForeground()) return false;
            keybd_event(virtualKey, (byte)MapVirtualKey(virtualKey, 0), down ? 0u : KeyUp, UIntPtr.Zero);
            return true;
        }

        public const byte Space = 0x20;
    }
}
