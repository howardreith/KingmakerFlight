using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// One OS key press confined to the game: key-down and key-up are posted as window messages to the game's own window
    /// handle (never to whatever holds the focus), and only after the handle is confirmed to belong to the game process,
    /// so no event can reach another application whatever the focus does. The recipient window and process are
    /// recorded; receipt is established separately by the game's observed reaction. Pure logic, also covered offline.
    /// </summary>
    internal sealed class KeyPress
    {
        private readonly Func<IntPtr> gameWindow;
        private readonly Func<IntPtr, int> windowProcess;
        private readonly int gameProcess;
        private readonly Func<IntPtr, int> postEvents;
        private readonly Func<bool> gameForeground;

        /// <param name="gameWindow">The game's main window handle (zero when it has none).</param>
        /// <param name="windowProcess">The process owning a window handle.</param>
        /// <param name="gameProcess">The game's process id.</param>
        /// <param name="postEvents">Posts key-down, then (only if that was queued) key-up to that window; returns how many
        /// of the two events were queued (0, 1 or 2).</param>
        /// <param name="gameForeground">Whether the game held the foreground (observed at the press; optional).</param>
        public KeyPress(Func<IntPtr> gameWindow, Func<IntPtr, int> windowProcess, int gameProcess, Func<IntPtr, int> postEvents, Func<bool> gameForeground = null)
        {
            this.gameWindow = gameWindow;
            this.windowProcess = windowProcess;
            this.gameProcess = gameProcess;
            this.postEvents = postEvents;
            this.gameForeground = gameForeground;
        }

        /// <summary>Events queued to the game's window by this press: 0 (nothing dispatched), 1 (partial) or 2.</summary>
        public int EventsPosted { get; private set; }

        /// <summary>Some but not all events were dispatched: a failed press, never a skipped one.</summary>
        public bool Partial => EventsPosted == 1;

        /// <summary>Whether the game held the foreground when the press was dispatched (null when not observed).</summary>
        public bool? ForegroundAtPress { get; private set; }

        /// <summary>The press's outcome: not_run (zero events dispatched), pass (both queued) or fail (partial).</summary>
        public string Status => EventsPosted == 0 ? "not_run" : EventsPosted == 2 ? "pass" : "fail";

        /// <summary>The window the pair was posted to, or null when nothing was sent.</summary>
        public IntPtr? RecipientWindow { get; private set; }

        /// <summary>The process owning the recipient window.</summary>
        public int? RecipientProcess { get; private set; }

        public bool Sent { get; private set; }

        /// <summary>Posts the pair to the game's window if that window belongs to the game; returns whether it was sent.</summary>
        public bool Press()
        {
            if (Sent || EventsPosted > 0) return false;
            IntPtr window = gameWindow();
            if (window == IntPtr.Zero) return false;
            int owner = windowProcess(window);
            if (owner != gameProcess) return false;
            ForegroundAtPress = gameForeground?.Invoke();
            EventsPosted = Math.Max(0, Math.Min(2, postEvents(window)));
            if (EventsPosted > 0)
            {
                RecipientWindow = window;
                RecipientProcess = owner;
            }

            Sent = EventsPosted == 2;
            return Sent;
        }
    }

    /// <summary>
    /// The window-message input verdict over a two-press sequence (press, then press back). Pure logic, covered offline.
    /// </summary>
    internal static class WindowInputVerdict
    {
        /// <summary>
        /// "not_run" only when zero events were dispatched by either press (no game window, or no press made); "pass" only
        /// when both presses were completely dispatched to a window of the game process while the game held the foreground
        /// (observed true at each press) and the pause state was observed toggled after the first press and back to its
        /// starting value after the second; anything else that dispatched an event is "fail" (partial, misdirected,
        /// without the foreground, unobserved, not toggled or not returned).
        /// </summary>
        /// <param name="afterFirst">Pause observed after the first press (null when not observed yet).</param>
        /// <param name="afterSecond">Pause observed after the second press (null when not observed yet).</param>
        public static string Classify(KeyPress first, KeyPress second, int gameProcess, bool pausedBefore, bool? afterFirst, bool? afterSecond)
        {
            int dispatched = (first?.EventsPosted ?? 0) + (second?.EventsPosted ?? 0);
            if (dispatched == 0) return "not_run";
            bool pressesOk = first != null && second != null && first.Sent && second.Sent
                && first.RecipientProcess == gameProcess && second.RecipientProcess == gameProcess
                && first.ForegroundAtPress == true && second.ForegroundAtPress == true;
            bool toggledAndBack = afterFirst.HasValue && afterSecond.HasValue && afterFirst.Value != pausedBefore && afterSecond.Value == pausedBefore;
            return pressesOk && toggledAndBack ? "pass" : "fail";
        }
    }
    /// <summary>
    /// The S01-B control-key evidence rule, one rule for each of the four presses (PageUp, PageUp, PageDown, End). Pure
    /// logic, covered offline.
    /// </summary>
    internal static class ControlKeyVerdict
    {
        /// <summary>The control keys of the sequence, in order.</summary>
        public static readonly string[] Sequence = { "PageUp", "PageUp", "PageDown", "End" };

        /// <summary>
        /// One press: "not_run" when no event was dispatched (no press, no game window, or the press was withheld);
        /// "pass" only when the complete key-down/key-up pair was queued to the game's window owned by the game process,
        /// the game held the foreground when the press was dispatched (observed true), the product handled exactly one
        /// key, and the expected state was measured afterwards; anything else that dispatched an event is "fail" (a
        /// partial pair, another window or process, no foreground or none observed, not handled or handled twice, or the
        /// expected state missing), even when the unit reached the expected state anyway.
        /// </summary>
        public static string ClassifyPress(KeyPress press, IntPtr gameWindow, int gameProcess, int? keysHandled, bool expectedStateReached)
        {
            if (press == null || press.EventsPosted == 0) return "not_run";
            bool pass = press.Sent && press.EventsPosted == 2 && gameWindow != IntPtr.Zero && press.RecipientWindow == gameWindow
                && press.RecipientProcess == gameProcess && press.ForegroundAtPress == true && keysHandled == 1 && expectedStateReached;
            return pass ? "pass" : "fail";
        }

        /// <summary>
        /// The aggregate over the sequence, decided after the last press (End): "not_run" only when no press dispatched
        /// any event; "pass" only when all four presses were classified, in order, and each passed; anything else is "fail"
        /// (including a sequence that stopped early after some event was dispatched).
        /// </summary>
        public static string ClassifySequence(IList<string> keys, IList<string> pressStatuses)
        {
            if (pressStatuses == null || pressStatuses.All(s => s == "not_run")) return "not_run";
            bool complete = keys != null && keys.Count == Sequence.Length && pressStatuses.Count == Sequence.Length && keys.SequenceEqual(Sequence);
            return complete && pressStatuses.All(s => s == "pass") ? "pass" : "fail";
        }
    }

    /// <summary>
    /// The controls scenario's route decision for each command, shared with the offline tests: after a key press (or
    /// when no key may be sent any more) it decides whether the command must run once through the product's control
    /// path called directly ("api"), records the route actually taken, and keeps the window-message aggregate separate
    /// from API coverage. A key that passed needs nothing more. A press with known zero dispatch (withheld for lack of
    /// the foreground, or nothing posted) delivered nothing, so its command runs through the API. A press that dispatched
    /// any event runs the API only when the product handled no key and the expected state was not reached, so a partly
    /// delivered key the game acted on is never executed twice. After any press that did not pass, no further key is
    /// sent and the remaining commands run through the API.
    /// </summary>
    internal sealed class ControlSequence
    {
        public readonly List<string> Keys = new List<string>();
        public readonly List<string> Statuses = new List<string>();
        public readonly List<string> Routes = new List<string>();
        public readonly List<string> ApiCommands = new List<string>();
        private readonly bool foregroundAtSetup;

        public ControlSequence(bool foregroundAtSetup)
        {
            this.foregroundAtSetup = foregroundAtSetup;
            KeysUsable = foregroundAtSetup;
        }

        /// <summary>Whether the next command may still be sent as a key.</summary>
        public bool KeysUsable { get; private set; }

        /// <summary>After a press that did not pass: known zero dispatch, or dispatched but neither handled nor effective.</summary>
        public static bool ApiNeeded(int eventsPosted, int? keysHandled, bool expectedStateReached) =>
            eventsPosted == 0 || (keysHandled == 0 && !expectedStateReached);

        /// <summary>
        /// Records one command. attempted: a key press was made for it (status, eventsPosted, keysHandled and
        /// expectedStateReached describe that press); otherwise keys were no longer usable. Returns whether the command
        /// must now run once through the API.
        /// </summary>
        public bool Record(string key, string command, bool attempted, string status, int eventsPosted, int? keysHandled, bool expectedStateReached)
        {
            bool api;
            string route;
            if (!attempted)
            {
                api = true;
                route = "api";
            }
            else
            {
                status = status ?? "not_run";
                Keys.Add(key);
                Statuses.Add(status);
                if (status == "pass")
                {
                    api = false;
                    route = "window-message";
                }
                else
                {
                    KeysUsable = false;
                    api = ApiNeeded(eventsPosted, keysHandled, expectedStateReached);
                    string keyRoute = eventsPosted == 0 ? "window-message withheld (no event dispatched)" : "window-message (" + status + ", " + eventsPosted + " event(s) dispatched)";
                    route = api ? keyRoute + ", then api" : keyRoute;
                }
            }

            if (api) ApiCommands.Add(command);
            Routes.Add(route);
            return api;
        }

        /// <summary>The window-message aggregate (ControlKeyVerdict.ClassifySequence), decided after End.</summary>
        public string Aggregate() => ControlKeyVerdict.ClassifySequence(Keys, Statuses);

        /// <summary>Why the window-message result is not_run, naming only the commands the API actually ran.</summary>
        public string NotRunReason() =>
            (foregroundAtSetup
                ? "no key event was dispatched (the game did not hold the foreground at the first press)"
                : "Windows did not give the game window the foreground; no key was sent")
            + "; the API-driven control path ran " + (ApiCommands.Count == 0 ? "no command" : string.Join(", ", ApiCommands));
    }
}
