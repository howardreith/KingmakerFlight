using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The engine's turn-based turn lifecycle, observed (Sprint 07: what marks a new acting turn, and what is only a
    /// prediction or a reconstruction). Three read-only hooks, each never throwing:
    /// <list type="bullet">
    /// <item>CombatController.StartTurn(unit), prefix and postfix: the game has begun a turn for the unit and made a new
    /// TurnController for it (one per turn). This is a new acting turn.</item>
    /// <item>CombatController.set_CurrentTurn, postfix: every assignment of the current turn, recorded with the object's
    /// identity, so a replacement that did not come from StartTurn (the object changing under a scenario, seen in
    /// Sprint 06) can be told apart from a new turn.</item>
    /// <item>TurnController.End(), prefix: the turn is ending (manual end, automatic end when the unit has nothing left,
    /// or the engine's forced end all arrive here); its unit and status are read before End changes them.</item>
    /// </list>
    /// Each TurnController gets a serial on first sight (by object identity). The events are kept in a bounded ring for
    /// diagnostics and native tests; consumers subscribe to <see cref="TurnStarted"/> and <see cref="TurnEnding"/>.
    /// The click prediction (UnitCommands.Temporary) builds no TurnController and is not seen here.
    /// </summary>
    internal static class TurnLifecycle
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo startPrefix = typeof(TurnLifecycle).GetMethod(nameof(StartTurnPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo startPostfix = typeof(TurnLifecycle).GetMethod(nameof(StartTurnPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo assignPostfix = typeof(TurnLifecycle).GetMethod(nameof(AssignPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo endPrefix = typeof(TurnLifecycle).GetMethod(nameof(EndPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo startTurn, assignTurn, endTurn;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        /// <summary>A new acting turn: the unit and its new TurnController (after CombatController.StartTurn).</summary>
        public static event Action<UnitEntityData, TurnController> TurnStarted;

        /// <summary>A turn is ending: the unit and its TurnController, before TurnController.End runs.</summary>
        public static event Action<UnitEntityData, TurnController> TurnEnding;

        /// <summary>
        /// A turn was taken away without TurnController.End (the current turn cleared or replaced without its end, as delaying
        /// initiative does): the unit and its TurnController. Consumers treat it as the turn's close.
        /// </summary>
        public static event Action<UnitEntityData, TurnController> TurnCleared;

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            startTurn = typeof(CombatController).GetMethod("StartTurn", any, null, new[] { typeof(UnitEntityData) }, null);
            assignTurn = typeof(CombatController).GetProperty("CurrentTurn", any)?.GetSetMethod(true);
            endTurn = typeof(TurnController).GetMethod("End", any, null, Type.EmptyTypes, null);
            if (startTurn == null || assignTurn == null || endTurn == null)
            {
                lifecycle.Unavailable("not installed: CombatController.StartTurn, CombatController.set_CurrentTurn or TurnController.End was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(startTurn, new HarmonyMethod(startPrefix), new HarmonyMethod(startPostfix), null);
                harmony.Patch(assignTurn, null, new HarmonyMethod(assignPostfix), null);
                harmony.Patch(endTurn, new HarmonyMethod(endPrefix), null, null);
                bool listed = Owned(startTurn, true) && Owned(startTurn, false) && Owned(assignTurn, false) && Owned(endTurn, true);
                lifecycle.Installed(listed, "postfixes on CombatController.StartTurn and set_CurrentTurn, prefix on TurnController.End" + (listed ? "" : " (not all listed)"));
            }
            catch (Exception exception)
            {
                UnpatchEach();
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() => lifecycle.TryRemove(UnpatchEach, () => Owned(startTurn, true) || Owned(startTurn, false) || Owned(assignTurn, false) || Owned(endTurn, true));

        private static void UnpatchEach()
        {
            if (harmony == null) return;
            foreach (KeyValuePair<MethodInfo, HarmonyPatchType> patch in new[]
            {
                new KeyValuePair<MethodInfo, HarmonyPatchType>(startTurn, HarmonyPatchType.Prefix),
                new KeyValuePair<MethodInfo, HarmonyPatchType>(startTurn, HarmonyPatchType.Postfix),
                new KeyValuePair<MethodInfo, HarmonyPatchType>(assignTurn, HarmonyPatchType.Postfix),
                new KeyValuePair<MethodInfo, HarmonyPatchType>(endTurn, HarmonyPatchType.Prefix),
            })
            {
                if (patch.Key == null) continue;
                try { harmony.Unpatch(patch.Key, patch.Value, harmony.Id); }
                catch (Exception exception) { Main.Log("Turn lifecycle: a patch could not be removed: " + exception.Message); }
            }
        }

        private static bool Owned(MethodInfo method, bool prefix)
        {
            if (harmony == null || method == null) return false;
            Patches info = harmony.GetPatchInfo(method);
            if (info == null) return false;
            return (prefix ? info.Prefixes : info.Postfixes).Any(p => p.owner == harmony.Id);
        }

        // --- identities and the record ------------------------------------------------------------------------------------

        private sealed class Serial
        {
            public long Value;
        }

        private static readonly ConditionalWeakTable<TurnController, Serial> serials = new ConditionalWeakTable<TurnController, Serial>();
        private static long nextSerial;

        /// <summary>The serial of a TurnController object (assigned on first sight; 0 for none).</summary>
        public static long SerialOf(TurnController turn)
        {
            if (turn == null) return 0;
            return serials.GetValue(turn, t => new Serial { Value = ++nextSerial }).Value;
        }

        /// <summary>One observed lifecycle event (diagnostics).</summary>
        public struct Entry
        {
            public string Kind;
            public string UnitId;
            public string UnitName;
            public long TurnSerial;
            public string Status;
            public int Frame;
            public int Round;
            public bool FromStartTurn;

            public override string ToString() =>
                Frame + " " + Kind + " " + (UnitName ?? "-") + " turn#" + TurnSerial + " " + Status + " round " + Round + (Kind == "assigned" ? (FromStartTurn ? " (StartTurn)" : " (not from StartTurn)") : "");
        }

        private static readonly List<Entry> entries = new List<Entry>();
        private const int Capacity = 256;

        /// <summary>The latest lifecycle events, oldest first.</summary>
        public static Entry[] Entries => entries.ToArray();

        /// <summary>Counts since load: turns started, current-turn assignments not made by StartTurn, turns ended.</summary>
        public static int TurnsStarted { get; private set; }

        public static int AssignmentsOutsideStartTurn { get; private set; }

        /// <summary>Current-turn assignments made inside StartTurn (the hook is alive), and turns closed without End.</summary>
        public static int AssignmentsInStartTurn { get; private set; }

        public static int TurnsCleared { get; private set; }

        /// <summary>Assignments of no current turn (the engine does this after every End).</summary>
        public static int ClearsOfCurrentTurn { get; private set; }

        public static int TurnsEnded { get; private set; }

        // The turn last announced as started, and whether it has been closed (ended or cleared).
        private static TurnController open;

        // Every turn object the game started through StartTurn (a turn object assigned any other way is a replacement).
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TurnController, object> startedTurns =
            new System.Runtime.CompilerServices.ConditionalWeakTable<TurnController, object>();

        /// <summary>
        /// Whether the game started this turn object through CombatController.StartTurn (a new turn). False for a turn
        /// object that replaced the current one outside StartTurn: it continues the same unit's turn (owner review of S07).
        /// </summary>
        public static bool WasStarted(TurnController turn) => turn != null && startedTurns.TryGetValue(turn, out object _);

        /// <summary>
        /// Whether the game is inside CombatController.StartTurn now: a turn object seen then is a new turn being started
        /// (not yet marked), never a replacement of the turn before it.
        /// </summary>
        public static bool InsideStartTurn => inStartTurn;

        private static void Record(string kind, TurnController turn, bool fromStartTurn)
        {
            UnitEntityData unit = turn?.Unit;
            entries.Add(new Entry
            {
                Kind = kind,
                UnitId = unit?.UniqueId,
                UnitName = unit?.CharacterName,
                TurnSerial = SerialOf(turn),
                Status = turn?.Status.ToString(),
                Frame = Time.frameCount,
                Round = Game.Instance?.TurnBasedCombatController?.RoundNumber ?? -1,
                FromStartTurn = fromStartTurn,
            });
            if (entries.Count > Capacity) entries.RemoveAt(0);
        }

        // StartTurn assigns CurrentTurn inside itself: the flag tells an assignment made by StartTurn from any other. It is
        // set, not counted, so a StartTurn that throws (its postfix never running) cannot leave it unbalanced past the next
        // StartTurn; End and the next StartTurn reset it. The turn current before the call tells a real start (a new turn
        // object for this unit) from an early return (the unit left combat: nothing new, nothing announced).
        private static bool inStartTurn;

        private static void StartTurnPrefix(CombatController __instance, ref TurnController __state)
        {
            inStartTurn = true;
            __state = __instance?.CurrentTurn;
        }

        private static void StartTurnPostfix(CombatController __instance, UnitEntityData unit, TurnController __state)
        {
            inStartTurn = false;
            try
            {
                TurnController turn = __instance?.CurrentTurn;
                if (turn == null || ReferenceEquals(turn, __state) || !ReferenceEquals(turn.Unit, unit))
                {
                    Record("start-skipped", turn, true);
                    return;
                }

                CloseOpen(turn);
                TurnsStarted++;
                open = turn;
                startedTurns.Remove(turn);
                startedTurns.Add(turn, null);
                Record("started", turn, true);
                if (turn.Unit != null) TurnStarted?.Invoke(turn.Unit, turn);
            }
            catch (Exception exception)
            {
                Main.Log("Turn lifecycle (start) failed: " + exception.Message);
            }
        }

        private static void AssignPostfix(CombatController __instance)
        {
            try
            {
                TurnController turn = __instance?.CurrentTurn;
                bool fromStartTurn = inStartTurn;
                // The engine clears the current turn (null) after every End: that is not a replacement. A turn object
                // assigned outside StartTurn is.
                if (fromStartTurn) AssignmentsInStartTurn++;
                else if (turn != null) AssignmentsOutsideStartTurn++;
                else ClearsOfCurrentTurn++;
                Record(turn == null ? "cleared" : "assigned", turn, fromStartTurn);
                // The open turn taken away without its End (cleared, or replaced outside StartTurn): its close.
                if (!fromStartTurn && open != null && !ReferenceEquals(turn, open)) CloseOpen(turn);
            }
            catch (Exception)
            {
            }
        }

        // Closes the open turn without End (announced as cleared), unless it is the given (new current) turn.
        private static void CloseOpen(TurnController current)
        {
            TurnController closing = open;
            if (closing == null || ReferenceEquals(closing, current)) return;
            open = null;
            TurnsCleared++;
            Record("closed-without-end", closing, false);
            try
            {
                if (closing.Unit != null) TurnCleared?.Invoke(closing.Unit, closing);
            }
            catch (Exception exception)
            {
                Main.Log("Turn lifecycle (clear) failed: " + exception.Message);
            }
        }

        private static void EndPrefix(TurnController __instance)
        {
            inStartTurn = false;
            try
            {
                if (ReferenceEquals(open, __instance)) open = null;
                TurnsEnded++;
                Record("ending", __instance, false);
                if (__instance?.Unit != null) TurnEnding?.Invoke(__instance.Unit, __instance);
            }
            catch (Exception exception)
            {
                Main.Log("Turn lifecycle (end) failed: " + exception.Message);
            }
        }

        /// <summary>Clears the record (not the subscriptions) when Flight is disabled or the area unloads.</summary>
        internal static void ResetRecord()
        {
            entries.Clear();
            open = null;
            inStartTurn = false;
        }
    }
}
