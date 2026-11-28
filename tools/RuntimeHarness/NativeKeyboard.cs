using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// OS key events confined to the game: each press posts WM_KEYDOWN and WM_KEYUP to the game's own window handle (see
    /// <see cref="KeyPress"/>), so the events travel through the game's message queue and can never reach another
    /// application, whatever holds the focus. The window is brought forward first when Windows allows it (using only the
    /// game's own window); receipt is judged by the game's reaction. Adapted from the owner's KingmakerSkipCinematic
    /// harness (MIT).
    /// </summary>
    internal static class NativeKeyboard
    {
        private const uint WmKeyDown = 0x0100;
        private const uint WmKeyUp = 0x0101;

        [DllImport("user32.dll", SetLastError = true)] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint code, uint mapType);
        [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);
        [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr window);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

        public const byte Space = 0x20;

        public static int GameProcess => Process.GetCurrentProcess().Id;

        public static IntPtr GameWindow => Process.GetCurrentProcess().MainWindowHandle;

        public static int WindowProcess(IntPtr window)
        {
            GetWindowThreadProcessId(window, out uint processId);
            return (int)processId;
        }

        public static bool IsGameForeground() => WindowProcess(GetForegroundWindow()) == GameProcess;

        /// <summary>
        /// Brings the game window forward. Windows refuses SetForegroundWindow from a background process, so the call is
        /// made with this thread's input attached to the current foreground thread (no input is sent to any other window).
        /// </summary>
        public static bool EnsureForeground()
        {
            if (IsGameForeground()) return true;
            IntPtr window = GameWindow;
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

        /// <summary>One press of a key, posted to the game's window as a down/up pair.</summary>
        public static KeyPress Press(byte virtualKey) => new KeyPress(() => GameWindow, WindowProcess, GameProcess, window =>
        {
            long scan = MapVirtualKey(virtualKey, 0);
            var down = new IntPtr(1L | (scan << 16));
            var up = new IntPtr(1L | (scan << 16) | (1L << 30) | (1L << 31));
            return PostMessage(window, WmKeyDown, new IntPtr(virtualKey), down) && PostMessage(window, WmKeyUp, new IntPtr(virtualKey), up);
        });
    }
}
