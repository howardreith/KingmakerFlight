using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Real operating-system key events. A key-down is sent only while this game process owns the foreground window, so
    /// a test never types into another application; the matching key-up always follows (see <see cref="KeyPress"/>). Adapted from the owner's KingmakerSkipCinematic harness (MIT).
    /// </summary>
    internal static class NativeKeyboard
    {
        private const uint KeyUp = 0x0002;

        [DllImport("user32.dll")] private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);
        [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

        public static bool IsGameForeground()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint processId);
            return processId == (uint)Process.GetCurrentProcess().Id;
        }

        /// <summary>
        /// Brings the game window forward. Windows refuses SetForegroundWindow from a background process, so the call is
        /// made with this thread's input attached to the current foreground thread (no input is sent to any other window).
        /// </summary>
        public static bool EnsureForeground()
        {
            if (IsGameForeground()) return true;
            IntPtr window = Process.GetCurrentProcess().MainWindowHandle;
            if (window == IntPtr.Zero) return false;
            uint foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out uint _);
            uint thisThread = GetCurrentThreadId();
            bool attached = foregroundThread != 0 && foregroundThread != thisThread && AttachThreadInput(thisThread, foregroundThread, true);
            try
            {
                ShowWindow(window, 9); // SW_RESTORE
                BringWindowToTop(window);
                SetForegroundWindow(window);
                if (!IsGameForeground())
                {
                    // Only this game's own window is touched: minimizing and restoring it lets Windows activate it.
                    ShowWindow(window, 6); // SW_MINIMIZE
                    ShowWindow(window, 9); // SW_RESTORE
                    SetForegroundWindow(window);
                }
            }
            finally
            {
                if (attached) AttachThreadInput(thisThread, foregroundThread, false);
            }

            return IsGameForeground();
        }

        /// <summary>A balanced press of one key: down only while the game holds the foreground, up always after a down.</summary>
        public static KeyPress Press(byte virtualKey) => new KeyPress(IsGameForeground, down =>
        {
            keybd_event(virtualKey, (byte)MapVirtualKey(virtualKey, 0), down ? 0u : KeyUp, UIntPtr.Zero);
            return true;
        });

        public const byte Space = 0x20;
    }
}
