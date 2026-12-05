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
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, System.Text.StringBuilder name, int capacity);

        private delegate bool EnumWindowsProc(IntPtr window, IntPtr lParam);

        public const byte Space = 0x20;
        public const byte PageUp = 0x21;
        public const byte PageDown = 0x22;
        public const byte End = 0x23;

        public static int GameProcess => Process.GetCurrentProcess().Id;

        /// <summary>
        /// The game's own visible Unity player window (class UnityWndClass, owned by this process), found by enumerating
        /// top-level windows; Mono's Process.MainWindowHandle is zero inside the player. Zero when there is none.
        /// </summary>
        public static IntPtr GameWindow
        {
            get
            {
                int self = GameProcess;
                IntPtr found = IntPtr.Zero;
                var name = new System.Text.StringBuilder(64);
                EnumWindows((window, _) =>
                {
                    if (WindowProcess(window) != self || !IsWindowVisible(window)) return true;
                    name.Length = 0;
                    GetClassName(window, name, name.Capacity);
                    if (name.ToString() != "UnityWndClass") return true;
                    found = window;
                    return false;
                }, IntPtr.Zero);
                return found;
            }
        }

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

        /// <summary>
        /// One press of a key, posted to the game's window as a down/up pair. Navigation-cluster keys (PageUp, PageDown,
        /// End) carry the extended-key flag, as the keyboard driver reports them, so they are not read as numpad keys.
        /// </summary>
        public static KeyPress Press(byte virtualKey) => new KeyPress(() => GameWindow, WindowProcess, GameProcess, window =>
        {
            long scan = MapVirtualKey(virtualKey, 0);
            long extended = virtualKey >= PageUp && virtualKey <= 0x2E ? 1L << 24 : 0L;
            var down = new IntPtr(1L | (scan << 16) | extended);
            var up = new IntPtr(1L | (scan << 16) | extended | (1L << 30) | (1L << 31));
            if (!PostMessage(window, WmKeyDown, new IntPtr(virtualKey), down)) return 0;
            return PostMessage(window, WmKeyUp, new IntPtr(virtualKey), up) ? 2 : 1;
        }, IsGameForeground);
    }
}
