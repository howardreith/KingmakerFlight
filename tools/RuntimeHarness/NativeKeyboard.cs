using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Real operating-system key events. Each press is one SendInput call carrying key-down and key-up together, made only
    /// while this game process owns the foreground window (see <see cref="KeyPress"/>), so a test never types into another
    /// application and never leaves a key down. Adapted from the owner's KingmakerSkipCinematic harness (MIT).
    /// </summary>
    internal static class NativeKeyboard
    {
        private const uint InputKeyboard = 1;
        private const uint KeyEventKeyUp = 0x0002;

        [StructLayout(LayoutKind.Sequential)]
        private struct Input
        {
            public uint Type;
            public InputUnion Data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MouseInput Mouse;
            [FieldOffset(0)] public KeyboardInput Keyboard;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public int Dx;
            public int Dy;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public IntPtr ExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KeyboardInput
        {
            public ushort VirtualKey;
            public ushort ScanCode;
            public uint Flags;
            public uint Time;
            public IntPtr ExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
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

        public static int ForegroundProcess()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out uint processId);
            return (int)processId;
        }

        public static bool IsGameForeground() => ForegroundProcess() == GameProcess;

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

        /// <summary>One press of a key: down and up injected together by a single SendInput call, game foreground only.</summary>
        public static KeyPress Press(byte virtualKey) => new KeyPress(ForegroundProcess, GameProcess, () =>
        {
            ushort scan = (ushort)MapVirtualKey(virtualKey, 0);
            var inputs = new[]
            {
                new Input { Type = InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = virtualKey, ScanCode = scan } } },
                new Input { Type = InputKeyboard, Data = new InputUnion { Keyboard = new KeyboardInput { VirtualKey = virtualKey, ScanCode = scan, Flags = KeyEventKeyUp } } },
            };
            return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
        });
    }
}
