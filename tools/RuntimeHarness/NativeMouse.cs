using System;
using System.Collections;
using System.Runtime.InteropServices;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// OS mouse events confined to the game, as <see cref="NativeKeyboard"/> does for keys: a left click at a point of the
    /// game's client area posts WM_MOUSEMOVE, WM_LBUTTONDOWN and WM_LBUTTONUP to the game's own window handle (never
    /// SendInput, never another window). Receipt is judged by the game's reaction.
    /// </summary>
    internal static class NativeMouse
    {
        private const uint WmMouseMove = 0x0200;
        private const uint WmLButtonDown = 0x0201;
        private const uint WmLButtonUp = 0x0202;
        private const int MkLButton = 0x0001;

        [DllImport("user32.dll", SetLastError = true)] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out ClientRect rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct ClientRect
        {
            public int Left, Top, Right, Bottom;
        }

        /// <summary>The game window's client size in pixels, or null when there is no window.</summary>
        public static int[] ClientSize()
        {
            IntPtr window = NativeKeyboard.GameWindow;
            if (window == IntPtr.Zero || !GetClientRect(window, out ClientRect rect)) return null;
            return new[] { rect.Right - rect.Left, rect.Bottom - rect.Top };
        }

        /// <summary>The outcome of one click: the window and process it was posted to, and how many of the three events were queued.</summary>
        public sealed class Click
        {
            public long Window;
            public int Process;
            public int X;
            public int Y;
            public int EventsPosted;
            public bool? ForegroundAtClick;

            public string Status => EventsPosted == 0 ? "not_run" : EventsPosted == 3 ? "pass" : "fail";
        }

        /// <summary>
        /// Clicks at a client-area point (origin top left): the move, the press and the release are posted to the game's
        /// window, a few frames apart so the game sees the pointer arrive, go down and come up as separate frames, and only
        /// while that window belongs to the game process.
        /// </summary>
        public static IEnumerator LeftClick(int x, int y, Click click)
        {
            click.X = x;
            click.Y = y;
            click.ForegroundAtClick = NativeKeyboard.IsGameForeground();
            var point = new IntPtr((y << 16) | (x & 0xFFFF));
            uint[] messages = { WmMouseMove, WmLButtonDown, WmLButtonUp };
            int[] buttons = { 0, MkLButton, 0 };
            for (int i = 0; i < messages.Length; i++)
            {
                IntPtr window = NativeKeyboard.GameWindow;
                if (window == IntPtr.Zero || NativeKeyboard.WindowProcess(window) != NativeKeyboard.GameProcess) yield break;
                click.Window = window.ToInt64();
                click.Process = NativeKeyboard.WindowProcess(window);
                if (!PostMessage(window, messages[i], new IntPtr(buttons[i]), point)) yield break;
                click.EventsPosted = i + 1;
                for (int frame = 0; frame < 3; frame++) yield return null;
            }
        }
    }
}
