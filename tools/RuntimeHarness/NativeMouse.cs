using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// OS mouse events confined to the game, as <see cref="NativeKeyboard"/> does for keys: a left click at a point of the
    /// game's client area posts WM_MOUSEMOVE, WM_LBUTTONDOWN and WM_LBUTTONUP to the game's own window handle (never
    /// SendInput, never another window). The client area and Unity's screen need not have the same size (the player may
    /// render at another resolution, scaled or letterboxed), so the pointer is calibrated first: a move is posted, Unity's
    /// own pointer position is read back, and the move is corrected until the pointer is inside the target. Only then is
    /// the button pressed and released. Receipt is judged by the game's reaction.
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

        /// <summary>The outcome of one click.</summary>
        public sealed class Click
        {
            public long Window;
            public int Process;
            public int X;
            public int Y;

            /// <summary>Messages queued: moves (calibration included), then the press and the release.</summary>
            public int MovesPosted;
            public bool Pressed;
            public bool Released;
            public bool? ForegroundAtClick;

            /// <summary>The game held the foreground as the press, and as the release, were posted.</summary>
            public bool? ForegroundAtPress;
            public bool? ForegroundAtRelease;

            /// <summary>Unity's pointer position after each posted move (screen pixels, origin bottom left).</summary>
            public readonly System.Collections.Generic.List<Vector2> PointerAfterMoves = new System.Collections.Generic.List<Vector2>();

            /// <summary>Unity's pointer was inside the target before the press.</summary>
            public bool Calibrated;

            /// <summary>Why nothing was attempted (no client rectangle, no Unity screen size), or null.</summary>
            public string PreflightFailure;

            /// <summary>not_run (nothing posted), pass (calibrated, pressed and released) or fail (anything partial).</summary>
            public string Status => MovesPosted == 0 ? "not_run" : Calibrated && Pressed && Released && ForegroundAtPress == true && ForegroundAtRelease == true ? "pass" : "fail";
        }

        /// <summary>
        /// Clicks inside <paramref name="target"/> (Unity screen pixels, origin bottom left). The first move goes to the
        /// target's centre scaled to the client area; each later move corrects by the difference between where Unity put
        /// the pointer and the centre (at most four moves). The press and release are posted only once the pointer is
        /// inside the target, a few frames apart, and only while the window belongs to the game process.
        /// </summary>
        public static IEnumerator LeftClick(Rect target, Click click)
        {
            click.ForegroundAtClick = NativeKeyboard.IsGameForeground();
            int[] client = ClientSize();
            if (client == null || Screen.width <= 0 || Screen.height <= 0)
            {
                click.PreflightFailure = client == null ? "the game window's client rectangle was unavailable" : "Unity's screen size was unavailable";
                yield break;
            }
            float scaleX = client[0] / (float)Screen.width, scaleY = client[1] / (float)Screen.height;
            Vector2 centre = target.center;
            float x = centre.x * scaleX, y = (Screen.height - centre.y) * scaleY;
            for (int move = 0; move < 4 && !click.Calibrated; move++)
            {
                click.X = (int)Math.Round(x);
                click.Y = (int)Math.Round(y);
                if (!Post(click, WmMouseMove, 0)) yield break;
                click.MovesPosted++;
                for (int frame = 0; frame < 3; frame++) yield return null;
                Vector2 pointer = Input.mousePosition;
                click.PointerAfterMoves.Add(pointer);
                if (target.Contains(pointer))
                {
                    click.Calibrated = true;
                    break;
                }

                // Unity's y grows upward and the client's downward. Kept inside the client area: a pointer that does not
                // follow the posted moves must not drive the correction outside the window.
                x = Mathf.Clamp(x + (centre.x - pointer.x) * scaleX, 0f, client[0] - 1);
                y = Mathf.Clamp(y - (centre.y - pointer.y) * scaleY, 0f, client[1] - 1);
            }

            if (!click.Calibrated) yield break;
            // The foreground is checked at each dispatch (Codex round 3): focus lost during calibration posts no press, and
            // focus lost after the press makes the click a partial one.
            click.ForegroundAtPress = NativeKeyboard.IsGameForeground();
            if (click.ForegroundAtPress != true || !Post(click, WmLButtonDown, MkLButton)) yield break;
            click.Pressed = true;
            for (int frame = 0; frame < 3; frame++) yield return null;
            click.ForegroundAtRelease = NativeKeyboard.IsGameForeground();
            if (!Post(click, WmLButtonUp, 0)) yield break;
            click.Released = true;
            for (int frame = 0; frame < 3; frame++) yield return null;
        }

        /// <summary>
        /// One pointer move to a point of Unity's screen (pixels, origin bottom left), posted to the game's own window as a
        /// WM_MOUSEMOVE scaled to its client area (no button, never SendInput, never another window). Unity's pointer then
        /// reads it on a later frame; the caller compares. False when nothing was posted.
        /// </summary>
        public static bool Move(float unityX, float unityY, Click record)
        {
            int[] client = ClientSize();
            if (client == null || Screen.width <= 0 || Screen.height <= 0) return false;
            record.X = (int)Math.Round(Mathf.Clamp(unityX * client[0] / (float)Screen.width, 0f, client[0] - 1));
            record.Y = (int)Math.Round(Mathf.Clamp((Screen.height - unityY) * client[1] / (float)Screen.height, 0f, client[1] - 1));
            if (!Post(record, WmMouseMove, 0)) return false;
            record.MovesPosted++;
            return true;
        }

        private static bool Post(Click click, uint message, int buttons)
        {
            IntPtr window = NativeKeyboard.GameWindow;
            if (window == IntPtr.Zero || NativeKeyboard.WindowProcess(window) != NativeKeyboard.GameProcess) return false;
            click.Window = window.ToInt64();
            click.Process = NativeKeyboard.WindowProcess(window);
            var point = new IntPtr((click.Y << 16) | (click.X & 0xFFFF));
            return PostMessage(window, message, new IntPtr(buttons), point);
        }
    }
}
