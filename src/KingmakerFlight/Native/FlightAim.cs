using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerFlight.Core;
using Pathfinding;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The game resolves clicks and selection drags. A completed click can request a route, while the
    /// existing course continues until a replacement passes clearance, price and risk checks.
    /// <para>
    /// The order stays the player's current instruction only until something else is asked of the character: the game's
    /// own Stop or Hold, any interruption of its commands, or any command Flight did not issue (prefixes on UnitCommands'
    /// Run, AddToQueue, InterruptAll and InterruptMove note it). From then on nothing more of the order is dispatched: no
    /// delayed move, no retry, no next segment and no height change on arrival. The gesture, the preview, a click waiting
    /// for its route and every later leg need ordinary play (FlightInput.InOrdinaryPlay, as the keys and the panel do).
    /// </para>
    /// </summary>
    internal static partial class FlightAim
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo tickPrefix = typeof(FlightAim).GetMethod(nameof(PointerTickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo runPrefix = typeof(FlightAim).GetMethod(nameof(CommandRunPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo interruptPrefix = typeof(FlightAim).GetMethod(nameof(CommandInterruptPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        // Sprint 21 (C3): the predicated InterruptAll(Func<UnitCommand, bool>) has its own prefix, which sees the predicate.
        private static readonly MethodInfo interruptPredicatePrefix = typeof(FlightAim).GetMethod(nameof(CommandInterruptPredicatePrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo interruptPredicatePostfix = typeof(FlightAim).GetMethod(nameof(CommandInterruptPredicatePostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static MethodInfo playerStop, controlLock;
        private static readonly MethodInfo groundClickPostfix = typeof(FlightAim).GetMethod(nameof(GroundClickPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo edgeScrollPostfix = typeof(FlightAim).GetMethod(nameof(EdgeScrollPostfix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo pointerTick, groundClick, groundDrag;

        // The camera's reading of the pointer at the screen's edge (CameraRig.GetCameraScrollShiftByMouse). The gesture
        // sets the height by pushing the pointer against the screen's top or bottom edge, which is also where the game's
        // screen-edge scrolling (on by default) moves the camera: unchecked, raising a target at the edge scrolled the
        // view away from the point being aimed at. While an aim is being shaped the pointer is Flight's, so that reading
        // is zero then (a postfix; the camera's keys are already ignored by the game while Ctrl is held). Optional: if
        // the method is not there, the aim works as before and the status says so.
        private static MethodInfo edgeScroll;

        // The game's ways of asking something else of a unit: a command run or queued, and an interruption (Stop is
        // SelectionManagerBase.Stop, which interrupts all; Hold interrupts the move).
        private static List<MethodInfo> commandRuns = new List<MethodInfo>();
        private static List<MethodInfo> commandInterrupts = new List<MethodInfo>();

        private static IEnumerable<KeyValuePair<MethodInfo, MethodInfo>> Hooks()
        {
            if (pointerTick != null) yield return new KeyValuePair<MethodInfo, MethodInfo>(pointerTick, tickPrefix);
            if (groundClick != null) yield return new KeyValuePair<MethodInfo, MethodInfo>(groundClick,
                typeof(FlightAim).GetMethod(nameof(GroundClickPrefix), BindingFlags.NonPublic | BindingFlags.Static));
            if (groundDrag != null) yield return new KeyValuePair<MethodInfo, MethodInfo>(groundDrag,
                typeof(FlightAim).GetMethod(nameof(GroundDragPrefix), BindingFlags.NonPublic | BindingFlags.Static));
            foreach (MethodInfo run in commandRuns) yield return new KeyValuePair<MethodInfo, MethodInfo>(run, runPrefix);
            foreach (MethodInfo interrupt in commandInterrupts)
                yield return new KeyValuePair<MethodInfo, MethodInfo>(interrupt, Predicated(interrupt) ? interruptPredicatePrefix : interruptPrefix);
        }

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        // Legacy diagnostics. No input mode suppresses an entire pointer tick.
        public static int PointerTicksHeld => 0;
        public static bool PointerHeldOnFrame(int frame) => false;

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            pointerTick = typeof(PointerController).GetMethod("Tick", any, null, Type.EmptyTypes, null);
            groundClick = typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("OnClick", any, null,
                new[] { typeof(GameObject), typeof(Vector3), typeof(int), typeof(bool), typeof(bool) }, null);
            groundDrag = typeof(Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler).GetMethod("OnClick", any, null,
                new[] { typeof(GameObject), typeof(Vector3), typeof(Vector3) }, null);
            MethodInfo[] commands = typeof(UnitCommands).GetMethods(any | BindingFlags.DeclaredOnly);
            commandRuns = commands.Where(m => (m.Name == "Run" || m.Name == "AddToQueue" || m.Name == "AddToQueueFirst") && m.GetParameters().Length >= 1
                && m.GetParameters()[0].ParameterType == typeof(UnitCommand) && m.GetParameters()[0].Name == "cmd").ToList();
            commandInterrupts = commands.Where(m => m.Name == "InterruptAll" || m.Name == "InterruptMove").ToList();
            if (pointerTick == null || groundClick == null || !commandRuns.Any(m => m.Name == "Run") || !commandInterrupts.Any(m => m.Name == "InterruptAll"))
            {
                lifecycle.Unavailable("not installed: PointerController.Tick, or UnitCommands' Run or InterruptAll, was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                foreach (KeyValuePair<MethodInfo, MethodInfo> hook in Hooks())
                    harmony.Patch(hook.Key, new HarmonyMethod(hook.Value),
                        hook.Key == groundClick ? new HarmonyMethod(groundClickPostfix)
                        : commandInterrupts.Contains(hook.Key) && Predicated(hook.Key) ? new HarmonyMethod(interruptPredicatePostfix) : null, null);
                // S21 (C3): the player's Stop marks its own predicated interruption as a Stop.
                try
                {
                    playerStop = typeof(SelectionManagerBase).GetMethod("Stop", any, null, Type.EmptyTypes, null);
                    if (playerStop != null) harmony.Patch(playerStop, new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(PlayerStopPrefix), BindingFlags.NonPublic | BindingFlags.Static)),
                        new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(PlayerStopPostfix), BindingFlags.NonPublic | BindingFlags.Static)), null);
                    Main.Log("Flight aim: the player's Stop " + (playerStop != null ? "observed" : "not observed: SelectionManagerBase.Stop was not found"));
                    controlLock = typeof(Kingmaker.AreaLogic.Cutscenes.Commands.CommandLockControls).GetMethod("OnRun", any);
                    if (controlLock != null) harmony.Patch(controlLock, new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(ControlLockPrefix), BindingFlags.NonPublic | BindingFlags.Static)),
                        new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(ControlLockPostfix), BindingFlags.NonPublic | BindingFlags.Static)), null);
                    Main.Log("Flight aim: cutscene control locks " + (controlLock != null ? "observed" : "not observed: CommandLockControls.OnRun was not found"));
                }
                catch (Exception exception)
                {
                    Main.Log("Flight aim: the player's Stop or control locks could not be observed: " + exception.Message);
                }
                // Codex R3-F1: the empty-interruption rule applies only with both observers verified installed.
                interruptObserversReady = playerStop != null && controlLock != null && Owned(playerStop) && OwnedPostfix(playerStop)
                    && Owned(controlLock) && OwnedPostfix(controlLock) && commandInterrupts.Where(Predicated).All(OwnedPostfix);
                Main.Log("Flight aim: empty interruptions " + (interruptObserversReady ? "told apart" : "handled as interruptions (an observer is missing)"));
                // Optional, and on its own: a failure here leaves the aim as it was before this hook existed.
                try
                {
                    edgeScroll = typeof(CameraRig).GetMethod("GetCameraScrollShiftByMouse", any, null, Type.EmptyTypes, null);
                    if (edgeScroll != null && edgeScroll.ReturnType != typeof(Vector2)) edgeScroll = null;
                    if (edgeScroll != null) harmony.Patch(edgeScroll, null, new HarmonyMethod(edgeScrollPostfix), null);
                }
                catch (Exception exception)
                {
                    Main.Log("Flight aim: the camera's screen-edge reading could not be patched: " + exception.Message);
                    try { if (edgeScroll != null) harmony.Unpatch(edgeScroll, HarmonyPatchType.Postfix, harmony.Id); }
                    catch (Exception) { }
                    edgeScroll = null;
                }

                // Optional too: an exit gathers its flyers low before it starts (owner item 3).
                try
                {
                    exitCanStart = typeof(Kingmaker.UnitLogic.Commands.AreaTransitionGroupCommand).GetProperty("CanStart", any)?.GetGetMethod(true);
                    if (exitCanStart != null) harmony.Patch(exitCanStart, null, new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(ExitGatherPostfix), BindingFlags.NonPublic | BindingFlags.Static)), null);
                    // Pro review R17: where the gather attached, or that it did not.
                    Main.Log("Flight aim: exit gather " + (exitCanStart != null ? "attached to " + exitCanStart.DeclaringType?.FullName + "." + exitCanStart.Name : "not attached: AreaTransitionGroupCommand.CanStart was not found"));
                }
                catch (Exception exception)
                {
                    Main.Log("Flight aim: the exit gather could not be patched: " + exception.Message);
                    try { if (exitCanStart != null) harmony.Unpatch(exitCanStart, HarmonyPatchType.Postfix, harmony.Id); }
                    catch (Exception) { }
                    exitCanStart = null;
                }

                // Optional too: the game's point teleports mark the units they move (Pro review R14/R15).
                try
                {
                    teleportDeliver = typeof(Kingmaker.UnitLogic.Abilities.Components.AbilityCustomDimensionDoor).GetMethod("Deliver", any);
                    if (teleportDeliver != null) harmony.Patch(teleportDeliver, new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(TeleportPrefix), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    Main.Log("Flight aim: point teleports " + (teleportDeliver != null ? "observed on " + teleportDeliver.DeclaringType?.FullName + "." + teleportDeliver.Name : "not observed: AbilityCustomDimensionDoor.Deliver was not found"));
                }
                catch (Exception exception)
                {
                    Main.Log("Flight aim: the point teleport observer could not be patched: " + exception.Message);
                    try { if (teleportDeliver != null) harmony.Unpatch(teleportDeliver, HarmonyPatchType.Prefix, harmony.Id); }
                    catch (Exception) { }
                    teleportDeliver = null;
                }

                // Optional too: a click on a teleport whose arrival height was pinned casts at the pinned floor point (R23).
                try
                {
                    teleportClick = typeof(Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler).GetMethod("OnClick", any);
                    if (teleportClick != null) harmony.Patch(teleportClick, new HarmonyMethod(typeof(FlightAim).GetMethod(nameof(TeleportClickPrefix), BindingFlags.NonPublic | BindingFlags.Static)), null, null);
                    Main.Log("Flight aim: pinned teleport clicks " + (teleportClick != null ? "routed on " + teleportClick.DeclaringType?.FullName + "." + teleportClick.Name : "not routed: ClickWithSelectedAbilityHandler.OnClick was not found"));
                }
                catch (Exception exception)
                {
                    Main.Log("Flight aim: the pinned teleport click could not be patched: " + exception.Message);
                    try { if (teleportClick != null) harmony.Unpatch(teleportClick, HarmonyPatchType.Prefix, harmony.Id); }
                    catch (Exception) { }
                    teleportClick = null;
                }

                bool listed = Hooks().All(h => Owned(h.Key)) && OwnedPostfix(groundClick) && (edgeScroll == null || OwnedPostfix(edgeScroll))
                    && (exitCanStart == null || OwnedPostfix(exitCanStart)) && (teleportDeliver == null || Owned(teleportDeliver)) && (teleportClick == null || Owned(teleportClick));
                lifecycle.Installed(listed, "prefixes installed on PointerController.Tick and completed ground clicks and on UnitCommands' " + commandRuns.Count + " run and "
                    + commandInterrupts.Count + " interrupt methods (an order ends when something else is asked of the character); "
                    + (edgeScroll != null ? "the camera's screen-edge scrolling stands aside while an aim is shaped" : "the camera's screen-edge reading was not found (the camera may scroll while aiming at the screen's edge)")
                    + (listed ? "" : " (not all listed)"));
            }
            catch (Exception exception)
            {
                // A failure part-way leaves no patch of Flight's behind.
                UnpatchEach();
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        // Each removal is attempted on its own; removal is confirmed only when none of Flight's patches remains.
        internal static bool Remove() => lifecycle.TryRemove(UnpatchEach, () => Hooks().Any(h => Owned(h.Key)) || (groundClick != null && OwnedPostfix(groundClick)) || (edgeScroll != null && OwnedPostfix(edgeScroll))
            || (exitCanStart != null && OwnedPostfix(exitCanStart)) || (teleportDeliver != null && Owned(teleportDeliver)) || (teleportClick != null && Owned(teleportClick))
            || commandInterrupts.Any(m => Predicated(m) && OwnedPostfix(m)) || (playerStop != null && (Owned(playerStop) || OwnedPostfix(playerStop)))
            || (controlLock != null && (Owned(controlLock) || OwnedPostfix(controlLock))));

        private static MethodInfo teleportDeliver, teleportClick;

        private static void TeleportPrefix(Kingmaker.UnitLogic.Abilities.AbilityExecutionContext context)
        {
            try { PointTeleports.Delivering(context); }
            catch (Exception exception) { Main.Log("Flight aim: a point teleport was not observed: " + exception.Message); }
        }

        private static void UnpatchEach()
        {
            if (harmony == null) return;
            try { if (groundClick != null) harmony.Unpatch(groundClick, HarmonyPatchType.Postfix, harmony.Id); }
            catch (Exception exception) { Main.Log("Flight aim: click observer removal failed: " + exception.Message); }
            foreach (KeyValuePair<MethodInfo, MethodInfo> hook in Hooks().ToList())
            {
                try { harmony.Unpatch(hook.Key, HarmonyPatchType.Prefix, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: a patch could not be removed: " + exception.Message); }
                if (!commandInterrupts.Contains(hook.Key) || !Predicated(hook.Key)) continue;
                try { harmony.Unpatch(hook.Key, HarmonyPatchType.Postfix, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the interruption observer could not be removed: " + exception.Message); }
            }
            interruptObserversReady = false;
            if (playerStop != null)
            {
                try { harmony.Unpatch(playerStop, HarmonyPatchType.All, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the player's Stop observer could not be removed: " + exception.Message); }
            }
            if (controlLock != null)
            {
                try { harmony.Unpatch(controlLock, HarmonyPatchType.All, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the control lock observer could not be removed: " + exception.Message); }
            }

            if (exitCanStart != null)
            {
                try { harmony.Unpatch(exitCanStart, HarmonyPatchType.Postfix, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the exit gather patch could not be removed: " + exception.Message); }
            }
            if (teleportDeliver != null)
            {
                try { harmony.Unpatch(teleportDeliver, HarmonyPatchType.Prefix, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the point teleport observer could not be removed: " + exception.Message); }
            }
            if (teleportClick != null)
            {
                try { harmony.Unpatch(teleportClick, HarmonyPatchType.Prefix, harmony.Id); }
                catch (Exception exception) { Main.Log("Flight aim: the pinned teleport click could not be removed: " + exception.Message); }
            }
            if (edgeScroll == null) return;
            try { harmony.Unpatch(edgeScroll, HarmonyPatchType.Postfix, harmony.Id); }
            catch (Exception exception) { Main.Log("Flight aim: the camera patch could not be removed: " + exception.Message); }
        }

        private static MethodInfo exitCanStart;

        // Exits the party is gathering at, and the game time each first found everyone gathered (null: still gathering).
        private static readonly Dictionary<object, TimeSpan?> exitWaits = new Dictionary<object, TimeSpan?>();

        /// <summary>Descents and landings an exit started, exits held for them, and gather checks seen (tests).</summary>
        public static int ExitDescents { get; private set; }

        public static int ExitLandings { get; private set; }

        public static int ExitsHeld { get; private set; }

        public static int ExitChecks { get; private set; }

        // Sprint 16 (owner item 3), Pro review R17: the game asks its exit command whether it can start on every tick of the
        // gather. From the first ask, each participating flyer above the minimum hover descends to it (out of combat,
        // free), or lands when it may not descend, so it converges low; once everyone is gathered the exit waits for
        // descents still under way, for at most ExitGather.MaxWaitSeconds of game time (a pause adds none). Walking members,
        // the game's slots, locks and the single transition are the game's own.
        private static void ExitGatherPostfix(Kingmaker.UnitLogic.Commands.AreaTransitionGroupCommand __instance, ref bool __result)
        {
            if (__instance == null || !FlightApi.Active) return;
            try
            {
                ExitChecks++;
                TimeSpan now = Game.Instance.TimeController.GameTime;
                if (exitWaits.Count > 16) exitWaits.Clear();
                exitWaits.TryGetValue(__instance, out TimeSpan? since);
                int descending = 0;
                foreach (UnitEntityData unit in __instance.Units)
                {
                    float? height = unit == null ? null : FlightApi.OwnedAltitude(unit);
                    if (!ExitGather.ShouldDescend(height, Main.Limits.Minimum)) continue;
                    if (VerticalFor(unit) == null && !FlightApi.LandingPending(unit))
                    {
                        // The unit's walk to the exit (the game's UnitAreaTransition) goes on while it descends: issued
                        // without the guard, the descent interrupted that walk (Pro review R27).
                        ControlResult down;
                        keepingWalk++;
                        // S20 (B3): the descent follows the walk to the exit (s20-6: the sideways rule ended it every tick); Codex
                        // R1-F2: that unit's own transition walk of this exit, while it lasts.
                        followedExitWalk = unit.Commands.Raw.FirstOrDefault(c => c is Kingmaker.UnitLogic.Commands.UnitAreaTransition t && !t.IsFinished
                            && ReferenceEquals(t.GroupCommand, __instance));
                        try
                        {
                            down = OwnExecuteTo(unit, Main.Limits.Minimum, height);
                            if (down.Accepted) ExitDescents++;
                            else
                            {
                                // No room to hover lower here (or any other refusal): land instead (owner item 9's landing).
                                down = OwnExecuteTo(unit, null, height);
                                if (down.Accepted) ExitLandings++;
                            }
                        }
                        finally
                        {
                            keepingWalk--;
                            followedExitWalk = null;
                        }
                        if (!down.Accepted) continue;
                    }
                    descending++;
                }
                if (__result && !since.HasValue) since = now;
                exitWaits[__instance] = since;
                double waited = since.HasValue ? (now - since.Value).TotalSeconds : 0.0;
                if (!ExitGather.Hold(__result, descending, waited)) return;
                if (waited == 0.0) ExitsHeld++;
                __result = false;
            }
            catch (Exception exception) { Main.Log("Flight aim: exit gather failed: " + exception.Message); }
        }

        private static bool OwnedPostfix(MethodInfo method)
        {
            if (harmony == null || method == null) return false;
            Patches info = harmony.GetPatchInfo(method);
            return info != null && info.Postfixes.Any(p => p.owner == harmony.Id);
        }

        /// <summary>Frames on which the camera's screen-edge reading was set aside for an aim being shaped (diagnostics).</summary>
        public static int EdgeScrollsHeld { get; private set; }

        // The camera's reading of the pointer at the screen's edge: none while an aim is being shaped. Never throws.
        private static void EdgeScrollPostfix(ref Vector2 __result)
        {
            try
            {
                AimState state = aim;
                if (state?.Destination?.Pinned != true || state.CommitRequested || !FlightInput.InOrdinaryPlay()) return;
                if (__result != Vector2.zero) EdgeScrollsHeld++;
                __result = Vector2.zero;
            }
            catch (Exception)
            {
            }
        }

        private static bool Owned(MethodInfo method)
        {
            if (harmony == null || method == null) return false;
            Patches info = harmony.GetPatchInfo(method);
            return info != null && info.Prefixes.Any(p => p.owner == harmony.Id);
        }

        // --- whose order it is --------------------------------------------------------------------------------------------

        // Above zero while Flight itself runs a command (its own moves are not "something else").
        private static int issuing;

        /// <summary>Orders ended because something else was asked of the character, and the last one: "what|by".</summary>
        public static int OrdersSuperseded { get; private set; }

        public static string LastSuperseded { get; private set; }

        /// <summary>
        /// The latest command runs and interruptions on airborne flyers, with who asked (diagnostics and the lab): what ends a
        /// game command under a flyer is otherwise invisible.
        /// </summary>
        internal static readonly List<string> CommandEvents = new List<string>();

        private static void NoteCommandEvent(UnitCommands commands, UnitCommand cmd, string what)
        {
            try
            {
                if (commands == null || FlightApi.Controller == null) return;
                UnitEntityData unit = null;
                foreach (FlightRecord record in FlightApi.Controller.Owned)
                    if (record.Body is UnitFlightBody body && body.Unit != null && ReferenceEquals(body.Unit.Commands, commands)) { unit = body.Unit; break; }
                // R33: a character whose planned course is still under way (its walk is the game's, on the ground) too.
                if (unit == null)
                    foreach (StagedRun run in stagedRuns.Values)
                        if (run.Unit != null && ReferenceEquals(run.Unit.Commands, commands)) { unit = run.Unit; break; }
                if (unit == null) return;
                CommandEvents.Add(Time.frameCount + " " + unit.CharacterName + " " + what + " " + (cmd?.GetType().Name ?? "") + " from " + Caller());
                if (CommandEvents.Count > 24) CommandEvents.RemoveAt(0);
            }
            catch (Exception) { }
        }

        // Sprint 18 (R1-F1): each command list's epoch, counting every run or interruption that is not Flight's own issuing.
        // Keyed by the list itself, so the game's click prediction (a temporary list) never counts. A key offer or a shown
        // panel risk is bound to it: a genuine new command, native walk or Stop given since lapses the offer.
        private sealed class EpochBox
        {
            public long Value;
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnitCommands, EpochBox> commandEpochs =
            new System.Runtime.CompilerServices.ConditionalWeakTable<UnitCommands, EpochBox>();

        internal static long CommandEpochOf(UnitEntityData unit) =>
            unit?.Commands != null && commandEpochs.TryGetValue(unit.Commands, out EpochBox box) ? box.Value : 0;

        private static void BumpCommandEpoch(UnitCommands commands)
        {
            if (commands == null || issuing > 0) return;
            try { commandEpochs.GetOrCreateValue(commands).Value++; }
            catch (Exception) { }
        }

        // Codex R2 (R1-F1): a Flight order that replaces the unit's course (a new order, a formation slot, a height change)
        // counts too, though Flight issues its commands itself: an offer made before it lapses even once that order has
        // finished. Flight's own continuation of a running order never comes here.
        private static void NoteReplacement(UnitEntityData unit)
        {
            if (unit?.Commands == null) return;
            try { commandEpochs.GetOrCreateValue(unit.Commands).Value++; }
            catch (Exception) { }
        }

        // A command run or queued for a unit. Never throws; the game's call always goes ahead.
        private static bool CommandRunPrefix(UnitCommands __instance, UnitCommand cmd)
        {
            BumpCommandEpoch(__instance);
            NoteCommandEvent(__instance, cmd, "run");
            try { WatchApproach(__instance, cmd); }
            catch (Exception) { }
            try { NoteTeleportCast(__instance, cmd); }
            catch (Exception) { }
            // Under the pilot the game's own move order for the acting airborne flyer is refused before it starts (its
            // route would be neither priced nor checked); nothing else is ever held back (owner review of S07).
            // While the Fly spell's descent runs, the player's own move orders for that character are refused, with the
            // descent's reason before any other (stage C, Codex R1-F2).
            if (FlyDescent.RefuseNativeMove(__instance, cmd, issuing > 0)) return false;
            if (FlightPilot.RefuseNativeMove(__instance, cmd, issuing > 0)) return false;
            try { NoteForeign(__instance, cmd, "replaced by a newer order"); }
            catch (Exception) { }
            return true;
        }

        // R31 (owner item 4): an airborne flyer's own attack or ability that has to approach its target can end at the edge of
        // reach without ever starting, its action spent and nothing cast (s17-i/j: 16 of 20 open-sky clicks; a grounded caster
        // the same, so it is the game's behaviour). The game says nothing; Flight tells the flyer's player why nothing happened.
        private sealed class WatchedApproach
        {
            public UnitEntityData Unit;
            public UnitCommand Command;
            public string What;
        }

        private static readonly List<WatchedApproach> approaches = new List<WatchedApproach>();

        /// <summary>Approaches that ended without their action, told to the player, since load (the lab).</summary>
        internal static int ApproachesEndedUnused { get; private set; }

        private static void WatchApproach(UnitCommands commands, UnitCommand cmd)
        {
            // Whether it must approach is known only once the game sets it up, so every such command is watched; one that starts
            // (in reach, or after its approach) is let go.
            if (cmd == null || cmd.AiAction != null || cmd.IsStarted) return;
            if (!(cmd is UnitUseAbility) && !(cmd is UnitAttack)) return;
            // The command's executor is bound inside Run, after this prefix (s17-m: the watch never started): the character is
            // the airborne flyer whose own command list this is.
            UnitEntityData unit = null;
            foreach (FlightRecord record in FlightApi.Controller.Owned)
                if (record.Body is UnitFlightBody body && body.Unit != null && ReferenceEquals(body.Unit.Commands, commands)) { unit = body.Unit; break; }
            if (unit == null || !FlightApi.IsHeldAirborne(unit) || !unit.IsDirectlyControllable) return;
            if (approaches.Count > 8) approaches.RemoveAt(0);
            string what = cmd is UnitUseAbility use ? use.Spell?.Blueprint?.Name ?? "the ability" : "the attack";
            approaches.Add(new WatchedApproach { Unit = unit, Command = cmd, What = what });
        }

        private static void TickApproaches()
        {
            for (int i = approaches.Count - 1; i >= 0; i--)
            {
                WatchedApproach w = approaches[i];
                if (w.Command.IsStarted || w.Unit == null || w.Unit.Destroyed) { approaches.RemoveAt(i); continue; }
                if (!w.Command.IsFinished) continue;
                approaches.RemoveAt(i);
                if (w.Command.Result == UnitCommand.ResultType.Interrupt) continue; // the player's own Stop or a newer order
                ApproachesEndedUnused++;
                // Codex R1-F8: the reason is read from the approach's end (range to the command's approach radius, sight, the
                // standard action and, in turn-based combat, the move action's travel left).
                UnitEntityData target = w.Command.TargetUnit;
                float travel = target == null ? 0f : new Vector2(target.Position.x - w.Unit.Position.x, target.Position.z - w.Unit.Position.z).magnitude
                    - w.Command.ApproachRadius;
                bool inRange = target != null && travel <= .05f;
                bool inSight = target == null || w.Unit.HasLOS(target);
                // Codex R3 (R1-F8): in turn-based combat a re-order is offered only when the move action's travel left covers the
                // travel to the approach radius (the same measure the spent guard uses); in real time there is no budget.
                bool affordable = !TurnBased.Controllers.CombatController.IsInTurnBasedCombat()
                    || ApproachBudget.Refusal(Math.Max(0f, travel), Math.Max(0f, 3f - w.Unit.CombatState.Cooldown.MoveAction) * w.Unit.CurrentSpeedMps, true, true) == null;
                FlightInput.ShowMessage(ApproachOutcome.Message(w.Unit.CharacterName, w.What, inRange, inSight, w.Unit.HasStandardAction(), affordable));
            }
        }

        private static bool Predicated(MethodInfo interrupt)
        {
            ParameterInfo[] parameters = interrupt.GetParameters();
            return parameters.Length == 1 && parameters[0].ParameterType == typeof(Func<UnitCommand, bool>);
        }

        /// <summary>Predicated interruptions that matched none of the character's commands and would not stop a player's unstarted move (the lab).</summary>
        public static int EmptyInterruptsIgnored { get; private set; }
        public static string LastEmptyInterrupt { get; private set; }

        /// <summary>Interruptions Flight handled as interruptions, per character (the lab: fresh evidence of an event).</summary>
        private static readonly Dictionary<string, int> interruptsByUnit = new Dictionary<string, int>(StringComparer.Ordinal);
        public static int InterruptsSeen(string unitId) => unitId != null && interruptsByUnit.TryGetValue(unitId, out int n) ? n : 0;
        private static readonly Dictionary<string, int> emptyByUnit = new Dictionary<string, int>(StringComparer.Ordinal);
        public static int EmptyInterruptsFor(string unitId) => unitId != null && emptyByUnit.TryGetValue(unitId, out int n) ? n : 0;

        // Codex R1-F1 (S21): the character whose pending Flight work (a height order, a leg, a planned course) is on this command
        // list, or null: only then is a predicated interruption judged at all.
        private static UnitEntityData FlightWorkOn(UnitCommands commands)
        {
            foreach (var order in vertical.Values) if (IsOwnList(order.Unit, commands)) return order.Unit;
            foreach (var leg in legs.Values) if (IsOwnList(leg.Unit, commands)) return leg.Unit;
            foreach (var run in stagedRuns.Values) if (IsOwnList(run.Unit, commands)) return run.Unit;
            return null;
        }

        // Codex R3-F2 (S21): whether this list carries any pending Flight work the ordinary interruption handling would end or
        // invalidate: a height order, leg or course; a click awaiting its route or a preview; the order marker; the pad aim; a
        // formation slot; a tracked native walk; a Wings takeoff not yet submitted; and (FINAL R1-F3) a climb confirmation
        // waiting for its key press or shown on the panel, whose offer the command epoch binds.
        private static bool FlightWorkOnList(UnitCommands commands)
        {
            if (commands == null) return false;
            if (FlightWorkOn(commands) != null || WingsActionBar.PendingOn(commands)) return true;
            AimState waiting = aim;
            if (waiting != null && IsOwnList(waiting.Unit, commands)) return true;
            OrderMarker marker = orderMarker;
            if (marker != null && IsOwnList(marker.Unit, commands)) return true;
            if (OffFloor && IsOwnList(padUnit, commands)) return true;
            NativeWalk walk = walks.Tracked;
            if (walk != null && ReferenceEquals(walk.Commands, commands)) return true;
            foreach (var slot in slots.Values) if (IsOwnList(slot.Unit, commands)) return true;
            return FlightPilot.ConfirmationWaiting(u => IsOwnList(u, commands)) || FlightPanel.HoldsOrderPress(u => IsOwnList(u, commands));
        }

        // Sprint 21 (C3): a predicated interruption (the game's Stop, an inactive brain's tick, a cutscene's lock, polymorph) ends
        // Flight's order as any interruption does, unless it matched none of the character's commands and its predicate would not
        // stop a player's unstarted move: an inactive brain's tick (cmd => cmd.AiAction != null) with no AI command on the
        // character is not a Stop (Core.InterruptRule).
        // Codex R2 (R1-F1, R2-F1): no predicate of the game's is run by Flight. The prefix records the list's unfinished commands;
        // after the game's own InterruptAll(pred) the postfix counts those it removed or finished. An interruption that removed one,
        // or came from the player's Stop (SelectionManagerBase.Stop, marked by its own hook), is handled as every interruption is
        // (the ordinary handling, with its own filters for unrelated, disabled and prediction lists, for any pending Flight work:
        // a height order, a leg, a course, a click awaiting its route, a Wings launch). One that removed nothing and was no Stop
        // (an inactive brain's tick with no AI command, cmd => cmd.AiAction != null) touches no Flight work at all.
        private static void CommandInterruptPredicatePrefix(UnitCommands __instance, ref List<UnitCommand> __state)
        {
            __state = null;
            try
            {
                // Codex R3: only while Flight is active, its observers installed, and this list carries Flight work; every other
                // list takes the ordinary handling in the postfix, unobserved.
                if (__instance == null || !FlightApi.Active || !interruptObserversReady || !FlightWorkOnList(__instance)) return;
                __state = new List<UnitCommand>();
                foreach (UnitCommand c in __instance.Raw) if (c != null && !c.IsFinished) __state.Add(c);
                foreach (UnitCommand c in __instance.Queue) if (c != null && !c.IsFinished) __state.Add(c);
            }
            catch (Exception) { __state = null; }
        }

        private static void CommandInterruptPredicatePostfix(UnitCommands __instance, List<UnitCommand> __state)
        {
            bool handle = true;
            try
            {
                if (__instance != null && __state != null)
                {
                    int removed = __state.Count(c => c.IsFinished || (!__instance.Raw.Contains(c) && !__instance.Queue.Contains(c)));
                    handle = InterruptRule.EndsFlightOrder(true, removed, playerStops > 0 || ControlLoss());
                    if (!handle)
                    {
                        EmptyInterruptsIgnored++;
                        UnitEntityData unit = FlightWorkOn(__instance);
                        if (unit != null) emptyByUnit[unit.UniqueId] = EmptyInterruptsFor(unit.UniqueId) + 1;
                        LastEmptyInterrupt = Time.frameCount + " " + (unit?.UniqueId ?? "-") + " removed 0";
                    }
                }
            }
            catch (Exception) { handle = true; }
            if (handle) CommandInterruptPrefix(__instance);
        }

        // The player's Stop (SelectionManagerBase.Stop) is under way: its predicated interruption is a Stop even when the list holds
        // nothing unstarted to remove (a Flight order has no command of its own).
        private static int playerStops;
        private static void PlayerStopPrefix() => playerStops++;
        private static void PlayerStopPostfix() => playerStops = Math.Max(0, playerStops - 1);

        // Codex R3-F1: a cutscene's control lock (CommandLockControls.OnRun, c => !c.Cutscene) is under way: genuine control
        // loss, an interruption even on an empty list.
        // FINAL R1-F4: OnRun only sets the game's cutscene lock and schedules the party's interruption (Game.ScheduleAction),
        // which runs on a later tick, after OnRun has returned. It is told apart by the game's own cutscene lock, held from
        // OnRun until the lock is lifted, and for the next two frames by the hook itself.
        private static int controlLocks;
        private static int lockDueUntilFrame = -1;
        private static void ControlLockPrefix() => controlLocks++;
        private static void ControlLockPostfix()
        {
            controlLocks = Math.Max(0, controlLocks - 1);
            lockDueUntilFrame = Time.frameCount + 2;
        }

        // Genuine control loss: a lock running or just run, or the game's cutscene lock held.
        private static bool ControlLoss()
        {
            if (controlLocks > 0 || Time.frameCount <= lockDueUntilFrame) return true;
            try { return Game.Instance != null && Game.Instance.CutsceneLock; }
            catch (Exception) { return true; }
        }

        // Both observers installed; without either, every predicated interruption is handled as before Sprint 21 (the safe side).
        private static bool interruptObserversReady;

        // An interruption of a unit's commands (the game's Stop and Hold among them).
        private static void CommandInterruptPrefix(UnitCommands __instance)
        {
            try
            {
                UnitEntityData unit = __instance == null ? null : FlightWorkOn(__instance);
                if (unit != null) interruptsByUnit[unit.UniqueId] = InterruptsSeen(unit.UniqueId) + 1;
            }
            catch (Exception) { }
            BumpCommandEpoch(__instance);
            NoteCommandEvent(__instance, null, "interrupt");
            try { NoteForeign(__instance, null, "stopped"); }
            catch (Exception) { }
        }

        // The command list each character with an order really has, as Flight's own frame last saw it. In turn-based
        // combat the game predicts what a click would do whenever the acting character is idle and its prediction is
        // stale (the pointer moved, a portrait was highlighted): it puts a temporary command list in the character's
        // place, simulates the click on it, interrupts it and puts the real one back (TurnController.UpdateActionPredictions,
        // UnitCommands.Temporary). Nothing was asked of the character by that. Compared with the character's current list,
        // those calls looked like the player's Stop: between two segments of a route, or before the height change on
        // arrival, the order was dropped as "stopped" with the move made and the climb not (run 20261210T164909Z, order 2).
        // An order therefore belongs to the list the character had in Flight's own frame, which is never inside that
        // prediction; calls on any other list are not about the order.
        private static readonly Dictionary<string, UnitCommands> ownCommands = new Dictionary<string, UnitCommands>(StringComparer.Ordinal);

        /// <summary>Calls on a command list that was not the character's own (the game's click prediction), since load.</summary>
        public static int ForeignListCalls { get; private set; }

        private static void RememberCommands(UnitEntityData unit)
        {
            if (unit != null) ownCommands[unit.UniqueId] = unit.Commands;
        }

        // Once per frame, from Flight's own update: every character with a click waiting, an order running or a
        // confirmation shown.
        private static void RefreshOwnCommands()
        {
            ownCommands.Clear();
            if (aim != null) RememberCommands(aim.Unit);
            if (OffFloor) RememberCommands(padUnit);
            foreach (PendingLeg pending in legs.Values) RememberCommands(pending.Unit);
            foreach (var slot in slots.Values) RememberCommands(slot.Unit);
            foreach (var order in vertical.Values) RememberCommands(order.Unit);
            foreach (StagedRun run in stagedRuns.Values) RememberCommands(run.Unit);
            if (orderMarker != null) RememberCommands(orderMarker.Unit);
        }

        // The frame's call being judged was on a list that stands in a character's place without being its own.
        private static bool foreignListSeen;

        private static bool IsOwnList(UnitEntityData unit, UnitCommands commands)
        {
            if (unit == null) return false;
            if (!ownCommands.TryGetValue(unit.UniqueId, out UnitCommands own)) return ReferenceEquals(unit.Commands, commands);
            if (ReferenceEquals(own, commands)) return true;
            // The character's place holds this list now, but it is not the one its order belongs to: the prediction's.
            if (ReferenceEquals(unit.Commands, commands)) foreignListSeen = true;
            return false;
        }

        private static void NoteForeign(UnitCommands commands, UnitCommand command, string what)
        {
            foreignListSeen = false;
            try { NoteForeignCall(commands, command, what); }
            finally
            {
                // Counted once for the call, however many of the character's order, click and marker were compared.
                if (foreignListSeen) ForeignListCalls++;
                foreignListSeen = false;
            }
        }

        private static void NoteForeignCall(UnitCommands commands, UnitCommand command, string what)
        {
            if (issuing > 0 || commands == null) return;
            if (command != null && issued.Any(m => ReferenceEquals(m, command))) return;
            walks.Command(commands, command);
            WingsActionBar.Supersede(commands);
            if (slots.Count != 0)
                foreach (var pair in slots.ToArray())
                    if (IsOwnList(pair.Value.Unit, commands)) slots.Remove(pair.Key);
            // A click still waiting for its route is an order too: it is not carried out after this. A height change under way
            // ends on any command but the party AI's own decision (R36: in real time the AI gives a climbing flyer, idle to it,
            // an attack of its own; that is not the player's newer order).
            if (vertical.Count != 0 && HeightChangeEnds.EndsByCommand(command?.AiAction != null))
                foreach (var pair in vertical.ToArray())
                    if (IsOwnList(pair.Value.Unit, commands)) StopVertical(pair.Key, false);
            // S17-1: a planned course's landing and walk end on the player's Stop or newer order too (a landing below the
            // minimum hover cannot be stopped, and a walk stopped as it began was ordered again). Not on the party AI's own
            // decision (the lifecycle matrix's gap 1, the R36 class: a course landing in real time leaves the character idle
            // to the AI, which would otherwise end the course before its walk).
            if (stagedRuns.Count != 0 && HeightChangeEnds.EndsByCommand(command?.AiAction != null))
                foreach (StagedRun run in stagedRuns.Values)
                    if (run.Stopped == null && IsOwnList(run.Unit, commands)) run.Stopped = what;
            AimState waiting = aim;
            bool click = waiting != null && waiting.CommitRequested && waiting.Superseded == null && IsOwnList(waiting.Unit, commands);
            OrderMarker marker = orderMarker;
            bool confirmed = marker != null && IsOwnList(marker.Unit, commands);
            bool explicitPreview = (waiting?.Pad == true || waiting?.Destination?.NeedsDecision == true) && !waiting.CommitRequested && IsOwnList(waiting.Unit, commands);
            bool cross = OffFloor && IsOwnList(padUnit, commands);
            if (!click && !explicitPreview && !cross && legs.Count == 0 && !confirmed) return;
            if (cross || (explicitPreview && waiting.Pad)) EndPadAim();
            // R2-F9 (the R36 class, as height changes and courses): the party AI's own decision on an idle flyer is not the
            // player's newer order, so it does not recover the destination input. Before, a real-time AI command during a Ctrl
            // edit cleared the aim and, the Ctrl still held, the edit waited for its release (the pace example's lost climb).
            else if (explicitPreview && HeightChangeEnds.EndsByCommand(command?.AiAction != null))
                RecoverDestination(Peek(), why: "another command on the flyer: " + (command?.GetType().Name ?? what));
            else if (explicitPreview) AiCommandsKeptPreview++;
            // The confirmation of that character's order ends with it, here and not a frame later, also when the order
            // was a height change already complete (nothing else of it is left to end).
            if (confirmed) ClearOrderMarker(AimPreview.MarkerStopped(what));
            if (click)
            {
                waiting.Superseded = what;
                OrdersSuperseded++;
                LastSuperseded = what + "|" + (command?.GetType().Name ?? "interrupt") + " from " + Caller();
            }

            foreach (PendingLeg pending in legs.Values)
            {
                if (pending.Cancelled != null || !IsOwnList(pending.Unit, commands)) continue;
                // Already there (Pro review R10): the order's own move finished within the arrival radius of its last point
                // before this command came. In real time the party AI picks up an idle flyer within frames of its arrival,
                // before Flight's next frame closes the order; that is an arrival followed by the game's own action (as for a
                // walker), not a replaced order.
                if (command != null && ReachedEnd(pending))
                {
                    pending.ReachedBeforeOther = true;
                    continue;
                }
                if (pending.Charge != null && pending.Travel != null)
                {
                    ObserveInterrupt(pending);
                    // A replacement's steps must never be sampled as the old order's walk,
                    // including when the interrupt came while paused or outside our turn.
                    pending.WalkClosedAtInterrupt = true;
                    pending.Travel.EndHeightControl();
                }
                pending.Cancelled = what;
                OrdersSuperseded++;
                LastSuperseded = what + "|" + (command?.GetType().Name ?? "interrupt") + " from " + Caller();
            }
        }

        // The leg's own move is over and the unit stands within the arrival radius of the order's last point.
        private static bool ReachedEnd(PendingLeg pending)
        {
            if (pending?.Unit == null || pending.Move == null || !pending.Move.IsFinished) return false;
            if (pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count - 1) return false;
            return (pending.Unit.Position - pending.Destination).To2D().magnitude <= pending.ArrivalRadius;
        }

        // Stop can precede the next Flight poll, even during an ordinary climb. Close the walk account before the
        // interrupt, while its own move, turn and latest engine step can still be identified.
        private static void ObserveInterrupt(PendingLeg pending)
        {
            UnitEntityData unit = pending.Unit;
            if (unit == null || unit.Destroyed || pending.Move == null || !ReferenceEquals(CurrentTurn(), pending.Turn)
                || !FlightInput.InOrdinaryPlay() || GamePaused() || pending.BlockedAt.HasValue || !CanMove(pending)
                || !FlightApi.IsHeldAirborne(unit) || FlightApi.FlightSerialOf(unit) != pending.FlightSerial) return;

            bool moving = unit.View?.MovementAgent?.IsReallyMoving == true || pending.Move.IsRunning || pending.WasAgentMoving;
            bool walked = ObserveGlideWalk(pending, moving);
            pending.WalkClosedAtInterrupt = true;
            if (!walked || !moving || !unit.HasMotionThisTick || unit.LastMoveTime != Game.Instance.TimeController.GameTime) return;
            int piece = pending.Segmented ? pending.SegmentIndex : pending.Travel.PointCount - 1;
            Vector3 from = unit.PreviousPosition, at = unit.Position;
            bool stoppedAtLeg = pending.Segmented && unit.View?.MovementAgent?.IsReallyMoving == false;
            pending.Travel.ObserveInterruptedStep(piece, from.x, from.z, at.x, at.z, stoppedAtLeg,
                StepAllowanceMetres(pending, true), StepAllowanceMetres(pending));
        }

        // The game code that asked (diagnostics; computed only when an order of Flight's is ended by it).
        private static string Caller()
        {
            try
            {
                var names = new List<string>();
                foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace(3, false).GetFrames() ?? new System.Diagnostics.StackFrame[0])
                {
                    MethodBase method = frame.GetMethod();
                    Type type = method?.DeclaringType;
                    if (type == null || type == typeof(FlightAim) || type == typeof(UnitCommands) || (type.Namespace ?? "").StartsWith("Harmony")) continue;
                    names.Add(type.Name + "." + method.Name);
                    if (names.Count == 3) break;
                }

                return names.Count == 0 ? "unknown" : string.Join(" < ", names.ToArray());
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        internal static bool Capturing => false;

        /// <summary>One frame's input for the gesture: the game's input, or what a native test injected for this frame.</summary>
        internal struct AimInput
        {
            public bool ModifierHeld;
            public Vector2 Pointer;
            public bool ConfirmPressed;
            public bool ConfirmHeld;
            public bool CancelPressed;
            public bool OverUi;
            public bool EnterDown, EnterHeld, EscapeHeld, PageHeld, Shift, OtherClick, Focused;
            public int PageSteps, PageDirection, WheelSteps;

            /// <summary>The world point under the pointer: the game's own pointer position (what a click would use).</summary>
            public Vector3? Ground;

            /// <summary>
            /// The press's eligibility as read when the pad admitted it, and the aim it was read for (Codex round 9, R9-F1):
            /// carried to the confirmation so the clock is not read again.
            /// </summary>
            public PressSnapshot? Press;
            public AimState PressAim;
        }

        private static AimInput? injected;
        private static bool lastModifier;


        // A click of this Ctrl press was confirmed as a flight order. The press stays Flight's until Ctrl comes up: a
        // second click made while Ctrl is still down (a double click, a click after moving the mouse on) is not handed
        // to the game, where it was an ordinary ground order under the pointer that could replace the flight order
        // just given (third owner review of Sprint 06). It starts no new aim either: that needs a new press of Ctrl.
        private static bool heldAfterConfirm;

        /// <summary>Whether a confirmed click's Ctrl press is still held as Flight's (diagnostics for native tests).</summary>
        public static bool HeldAfterConfirm => heldAfterConfirm;

        /// <summary>Frames read from injected input (native tests) and from the game's input.</summary>
        public static int InjectedFrames { get; private set; }

        public static int GameFrames { get; private set; }

        /// <summary>A native test's input for the next frame (consumed once; labelled as injected input).</summary>
        internal static void Inject(AimInput input)
        {
            injected = input;
            lastInjected = input;
            lastInjectedFrame = Time.frameCount;
        }

        // The latest injected input and its frame: while a native test supplies input every frame, the pointer's tick
        // reads that input too, whether it runs before or after Flight's own poll has consumed the frame's injection
        // (after it, the tick used to fall back to the real keyboard, and an injected Ctrl was not held for it).
        private static AimInput lastInjected;
        private static int lastInjectedFrame = -10;

        private static AimInput GameInput()
        {
            var input = new AimInput
            {
                // Ctrl (the owner's change in the Sprint 06 review: Shift, the first choice, is the game's five-foot step in
                // turn-based combat and its add-to-selection key).
                ModifierHeld = RawInput.GetKey(KeyCode.LeftControl) || RawInput.GetKey(KeyCode.RightControl),
                Pointer = RawInput.MousePosition,
                ConfirmPressed = RawInput.GetMouseButtonDown(0),
                ConfirmHeld = RawInput.GetMouseButton(0),
                CancelPressed = RawInput.GetKeyDown(KeyCode.Escape),
                // The interface: a UGUI element under the pointer, an IMGUI control in use, or the mod manager's window open.
                OverUi = (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) || GUIUtility.hotControl != 0 || ModManagerWindowOpen(),
                Ground = Game.Instance?.ClickEventsController?.WorldPosition,
            };
            ReadDestinationInput(ref input);
            return input;
        }

        private static bool ModManagerWindowOpen()
        {
            try { return UnityModManagerNet.UnityModManager.UI.Instance != null && UnityModManagerNet.UnityModManager.UI.Instance.Opened; }
            catch (Exception) { return false; }
        }

        // This frame's input without consuming an injection (the pointer's tick may read it before Flight's poll).
        private static AimInput Peek() => injected ?? (Time.frameCount - lastInjectedFrame <= 1 ? lastInjected : GameInput());

        private static AimInput Read()
        {
            if (injected.HasValue)
            {
                AimInput value = injected.Value;
                injected = null;
                InjectedFrames++;
                return value;
            }

            GameFrames++;
            return GameInput();
        }

        private static bool GamepadMode() => GamepadFlightInput.Available || (Game.Instance != null && Game.Instance.IsControllerGamepad);

        private static bool PointerModeDefault() => Game.Instance?.ClickEventsController == null || Game.Instance.ClickEventsController.Mode == PointerMode.Default;

        internal sealed class AimState
        {
            // Codex round 10 (R2-F7): the confirmation's state and both devices' handling of it are Core's (AimConfirmation);
            // the names below are views of it.
            public readonly AimConfirmation<List<Vector3>, Vector3> C = new AimConfirmation<List<Vector3>, Vector3>(r => new List<Vector3>(r),
                new RouteWindow(Time.unscaledTime));
            public bool Pad;
            public DestinationPlan Destination;
            public long DestinationGeneration;
            public Vector3 DestinationPoint;
            // Ground follows the flyer for a vertical hover. Keep the actual
            // floor hit so a moving flyer can leave that column again.
            public Vector3 SnappedPoint;
            public UnitEntityData Unit;
            public Vector3 Ground;

            /// <summary>The navmesh node the pinned point was snapped to (the destination's own node).</summary>
            public GraphNode GroundNode;
            public float StartHeight;

            /// <summary>The gesture's accumulated vertical motion (pixels; AimGesture.Advance) and the pointer's last height.</summary>
            public float Offset;
            public RouteWindow Search => C.Search;
            public Vector2 Pointer;

            /// <summary>Where the pointer was when this level preview started; it keeps its floor point near there (DestinationPlan.KeepsDrawnPoint).</summary>
            public Vector2 AnchorPointer;
            public bool Anchored;

            /// <summary>The headroom over the support point it was read for (FlightAim.HeadroomOf).</summary>
            public Headroom Headroom;
            public Vector3 HeadroomAt;
            public bool HeadroomRead;

            /// <summary>A planned course's stages, the part of the route each covers and each stage's own quote (FlightAim.Staged).</summary>
            public CoursePlan Course;
            public List<List<Vector3>> CoursePieces;
            public List<AimQuote> CourseQuotes;

            /// <summary>The course decision for a route, height and request (FlightAim.Course).</summary>
            public CoursePlan PassagePlan;
            public List<Vector3> PassageRoute;
            public Vector3 PassageStart;
            public float PassageFrom, PassageTarget;
            public int Refreshes;
            public object DrawnOwner { get => C.DrawnOwner; set => C.DrawnOwner = value; }
            public object ApprovedOwner { get => C.ApprovedOwner; set => C.ApprovedOwner = value; }
            public float DrawnMovement { get => C.DrawnMovement; set => C.DrawnMovement = value; }
            public float ApprovedMovement { get => C.ApprovedMovement; set => C.ApprovedMovement = value; }
            // R2-F7: the confirmation's state lives in a Core ConfirmationWindow; these names stay for the formation's use.
            public ConfirmationWindow Window => C.Window;
            public bool ResumeSearch { get => Window.ResumeSearch; set => Window.ResumeSearch = value; }
            public float Target;
            public bool VerticalOnly { get => C.VerticalOnly; set => C.VerticalOnly = value; }
            public List<Vector3> Route { get => C.Route; set => C.Route = value; }
            public float RouteMetres;
            public string RouteProblem { get => C.RouteProblem; set => C.RouteProblem = value; }
            public Vector3 RouteFrom;
            public Path Pending;
            public int RouteRequest => Search.Generation;

            /// <summary>How often this search was asked again after another search on the agent took its place (AimRoute.OnUnanswered).</summary>
            public int RouteAskedAgain;

            /// <summary>The request whose unanswered path has been passed through the agent's own smoothing (once).</summary>
            public int SmoothedRequest = -1;

            /// <summary>The frame of the last request, and for how many frames in a row the agent did not take it (AimRoute.MaxNotTaken).</summary>
            public int RequestedFrame;
            public int RouteNotTaken;
            public bool Waiting { get => C.Waiting; set => C.Waiting = value; }
            public bool CommitRequested { get => C.CommitRequested; set => C.CommitRequested = value; }

            /// <summary>Set when something else was asked of the character while the click waited for its route.</summary>
            public string Superseded { get => C.Superseded; set => C.Superseded = value; }

            /// <summary>What the click approved: the order is dispatched as this, or not at all (AimApproval).</summary>
            public AimApproval? Approval { get => C.Approval; set => C.Approval = value; }

            /// <summary>A height command was given to the character since the click (it cancels the click).</summary>
            public bool HeightInstructed { get => C.HeightInstructed; set => C.HeightInstructed = value; }

            /// <summary>Ctrl has been up since the click: a Ctrl that is down when the order is confirmed is another press.</summary>
            public bool CtrlReleasedSinceClick { get => C.CtrlReleasedSinceClick; set => C.CtrlReleasedSinceClick = value; }

            /// <summary>When the click's route check was answered (real time), to hold it to the click's deadline.</summary>
            public float RouteAnsweredAt { get => Window.AnsweredAt; set => Window.AnsweredAt = value; }
            public Vector3 ShownFrom { get => C.ShownFrom; set => C.ShownFrom = value; }

            /// <summary>
            /// The route as the pathfinder itself gave it (beginning at its own snapped start), last found and as shown.
            /// The accepted route begins at the flyer; whether the click's fresh search is still the shown route is
            /// judged on the pathfinder's own two routes, exactly as before the route began at the flyer (SameRoute).
            /// Two searches from one spot can snap their start differently along the way (seen up to 0.26 m apart, run
            /// 20261210T213243Z), which that comparison has always allowed for.
            /// </summary>
            public List<Vector3> FoundRoute { get => C.FoundRoute; set => C.FoundRoute = value; }
            public List<Vector3> ShownFoundRoute { get => C.ShownFoundRoute; set => C.ShownFoundRoute = value; }
            public float CommitDeadline { get => Window.Deadline; set => Window.Deadline = value; }
            public int PendingCompleteFrame = -1;
            public List<Vector3> ShownRoute { get => C.ShownRoute; set => C.ShownRoute = value; }
            public string Selection;
            public object Turn;
            public CombatMode Mode;
            public AimQuote Quote { get => C.Quote; set => C.Quote = value; }

            /// <summary>The quote has been drawn at least once (a click approves what was on screen: AimApproval).</summary>
            public bool QuoteShown { get => C.QuoteShown; set => C.QuoteShown = value; }


            /// <summary>The route as last drawn (with where it was found from, and the pathfinder's own route): what a click approves.</summary>
            public List<Vector3> DrawnRoute { get => C.DrawnRoute; set => C.DrawnRoute = value; }
            public List<Vector3> DrawnFoundRoute { get => C.DrawnFoundRoute; set => C.DrawnFoundRoute = value; }
            public Vector3 DrawnFrom { get => C.DrawnFrom; set => C.DrawnFrom = value; }

            /// <summary>
            /// The last allowed offer drawn: what a confirmation made while the route is being found again approves (Pro
            /// review R46). Whether it still stands is read from what the preview last rendered (<see cref="Offer"/>), not from
            /// the route data now (the second freeze's review, finding 1).
            /// </summary>
            public HeldOffer Offer => C.Offer;
            public AimQuote AllowedQuote { get => C.AllowedQuote; set => C.AllowedQuote = value; }
            public List<Vector3> AllowedRoute { get => C.AllowedRoute; set => C.AllowedRoute = value; }
            public List<Vector3> AllowedFoundRoute { get => C.AllowedFoundRoute; set => C.AllowedFoundRoute = value; }
            public Vector3 AllowedFrom { get => C.AllowedFrom; set => C.AllowedFrom = value; }
            public object AllowedOwner { get => C.AllowedOwner; set => C.AllowedOwner = value; }
            public float AllowedMovement { get => C.AllowedMovement; set => C.AllowedMovement = value; }
        }

        private static AimState aim;

        /// <summary>The order the last commit carried out or refused (diagnostics and native tests): "unit|sequence|outcome".</summary>
        public static string LastOrder { get; private set; }

        /// <summary>Orders committed (accepted) and refused at the click since load.</summary>
        public static int OrdersCommitted { get; private set; }

        public static int OrdersRefused { get; private set; }

        /// <summary>The route the last committed move was ordered along (world points), for native comparison with the preview.</summary>
        public static Vector3[] LastCommittedRoute { get; private set; }

        /// <summary>The forced path actually submitted with the last move (its first point is the unit's position).</summary>
        public static Vector3[] LastSubmittedPath { get; private set; }

        internal static AimState Current => aim;

        public static string PreviewLabel => aim == null ? null : LabelText(aim);

        private static bool QuietPreview(AimState state) => state.RouteProblem == AimRoute.Pending
            || state.RouteProblem == AimRoute.AgentBusy || (!state.Pad && (GroupSelected || state.Quote.Refusal == AimPlan.NothingToDo));

        private static AimShown PreviewColour(AimState state) => QuietPreview(state) ? AimShown.Neutral : AimPlan.Shown(state.Quote);

        // The label: the order's quote and, under the pilot, what the end of the turn would need after it.
        private static string LabelText(AimState state)
        {
            // A target held at the headroom cap says so quietly instead of turning red (owner item 10).
            string room = state.Destination != null ? HeadroomOf(state.Unit, state.Ground).Label(state.Target) : null;
            if (QuietPreview(state) || (!state.Pad && state.Mode == CombatMode.OutOfCombat && (state.Quote.Allowed || state.Quote.Unsettled)))
                return room ?? (state.Destination?.Explicit == true ? state.Target.ToString("0.00") + " m" : "");
            if (room != null) return room + "\n" + LabelBody(state);
            return LabelBody(state);
        }

        private static string LabelBody(AimState state)
        {
            if (state.Pad && state.Quote.Refusal == AimPlan.NothingToDo)
                return state.Target.ToString("0.0") + " m · current height · D-pad up/down to adjust";
            string projection = AimPlan.ProjectionText(state.Quote);
            return AimPlan.Label(state.Quote, state.Destination != null) + (state.Quote.Passage == null ? "" : "\n" + state.Quote.Passage)
                + (projection == null ? "" : "\n" + projection);
        }

        /// <summary>The widest the endpoint label is drawn (pixels); longer text wraps within it and the screen.</summary>
        internal const float LabelMaxWidth = 560f;

        public static float? PreviewTarget => aim?.Target;

        public static float? PreviewRouteMetres => aim == null || aim.RouteProblem != null ? (float?)null : aim.RouteMetres;

        public static Vector3? PreviewGround => aim?.Ground;

        public static Vector3[] PreviewRoute => aim?.Route?.ToArray();

        public static string PreviewSequence => aim?.Quote.Sequence.ToString();

        public static float? PreviewCostMetres => aim?.Quote.CostMetres;

        /// <summary>The maneuverability pilot's cost of the previewed order, or null (no aim, or the pilot does not apply).</summary>
        public static ManeuverCost PreviewPilot => aim?.Quote.Pilot;

        public static bool PreviewAllowed => aim != null && aim.Quote.Allowed;

        /// <summary>The flyer the gesture would aim for: the first selected party character Flight holds airborne.</summary>
        private static UnitEntityData Flyer()
        {
            List<UnitEntityData> selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null && FlightInput.PartyControllable(u)).ToList();
            return selected?.FirstOrDefault(u => FlightApi.IsHeldAirborne(u));
        }

        private static string SelectionKey() =>
            string.Join(",", (Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null).Select(u => u.UniqueId) ?? Enumerable.Empty<string>()).ToArray());

        private static object CurrentTurn() => Game.Instance?.TurnBasedCombatController?.CurrentTurn;

        /// <summary>Tick movement once, then adapt one input device into the shared approval path.</summary>
        internal static void Poll(bool pageHandled)
        {
            AdvanceRuleClock();
            walks.Refresh(w => w.Current);
            issued.RemoveAll(m => m == null || m.IsFinished);
            RefreshOwnCommands();
            // Y acts on the last displayed altitude. Sample before the glide can
            // write a new height, account for this frame's walk, then land once.
            bool padFrame = GamepadFlightInput.DestinationFrame == Time.frameCount && GamepadFlightInput.DestinationLayer;
            UnitEntityData landing = null;
            bool landPressed = padFrame && ReadPadLanding(out landing);
            // A displayed price can change when the current tick settles a bend or the
            // native walk. Hold only the approved flyer while observing that progress.
            object press = landing == null ? null : HoldGlide(landing, "controller landing");
            try { TickPendingLegs(); }
            finally { ReleaseGlide(landing, press); }
            try { TickStaged(); }
            catch (Exception exception) { Main.Log("Flight aim: a landing walk failed: " + exception.Message); }
            try { TickApproaches(); }
            catch (Exception) { }
            try { TickNativePassages(); }
            catch (Exception exception) { Main.Log("Flight aim: a held passage failed: " + exception.Message); }
            try { TickTeleportAim(); }
            catch (Exception exception) { Main.Log("Flight aim: the teleport aim failed: " + exception.Message); }
            TickFormation();
            TickOrderMarker();
            if (landPressed)
            {
                if (landing != null && GamepadFlightInput.DestinationLayer && PadContextMatches(landing))
                {
                    FlightQuote live = FlightApi.Quote(landing, null);
                    if (FlightPanel.PadLandingMatches(landing, live))
                    {
                        // BeginVertical is the only place that may retire a valid course.
                        EndPadAim();
                        GamepadFlightInput.Handle(PadButton.Land, "gamepad");
                    }
                    else RefusePadLanding(live);
                }
                return;
            }
            AimInput input = Read();
            if (pageHandled) input.PageSteps = 0;
            ReadOwnedEdges(ref input);
            if (padFrame)
            {
                if (!PreparePad(ref input)) return;
            }
            else
            {
                EndPadAim();
                PollMouse(input);
                return;
            }
            if (aim == null) return;
            string gone = Invalidated();
            if (gone != null) { Clear(gone); return; }
            // Codex round 10 (R2-F7): the pad's confirmation (a pending press's cancellation, wait and decision; otherwise the
            // preview and a press on what the frame began with) is AimConfirmation.PadFrame; AimWorld is its game side.
            aim.C.PadFrame(input.ConfirmPressed, input.OverUi, input.CancelPressed,
                input.Press.HasValue && ReferenceEquals(input.PressAim, aim) ? input.Press : null, new AimWorld(aim, input));
        }

        /// <summary>
        /// The lab (Codex round 6, R2-F3): the cost of the current preview's routed sweep, ten times over, with the caps' fine
        /// stations as built and without them (the 0.2 m comb before R44), side by side on the same route at the same height and
        /// strictness: "fine stations=..|besideStep=..|ms=..|refused=.. ; comb ...". Nothing is ordered or changed; the sweep's
        /// own diagnostics are left as the last call set them.
        /// </summary>
        public static string LabRouteCost(UnitEntityData unit)
        {
            AimState state = aim;
            if (state == null || state.Unit != unit || state.Route == null || state.VerticalOnly) return null;
            var body = FloorGuard.Body(unit);
            if (body == null) return null;
            float from = FlightApi.OwnedAltitude(unit) ?? state.StartHeight;
            string Measure(bool fine)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                string why = null;
                for (int i = 0; i < 10; i++) why = FloorProbe.Route(body, from, state.Target, state.Route, strictness: HeadroomSampling.QuoteStrictness, fine: fine);
                watch.Stop();
                string sweep = (fine ? "fine" : "comb") + " stations=" + FloorProbe.LastSweepStations + "|besideStep=" + FloorProbe.LastSweepFine
                    + "|ms=" + (watch.Elapsed.TotalMilliseconds / 10.0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "|refused=" + (why ?? "none");
                // Round 7: the whole quote (the sweep, the planner's caps, the course planning and its stage quotes), ten times,
                // with the fine stations or the comb everywhere.
                FloorProbe.LabCombOnly = !fine;
                try
                {
                    var quoteWatch = System.Diagnostics.Stopwatch.StartNew();
                    AimQuote last = default(AimQuote);
                    // Each quote plans afresh (the cached passage plan would hide the planning's own cost).
                    for (int i = 0; i < 10; i++) { state.PassageRoute = null; last = Quote(from); }
                    quoteWatch.Stop();
                    // The planner's cap workload under the same policy (Codex round 9): its samples along the route.
                    int caps = FloorProbe.CapsAlong(body, state.Route).Count;
                    return sweep + "|caps=" + caps + "|quoteMs=" + (quoteWatch.Elapsed.TotalMilliseconds / 10.0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                        + "|quoteAllowed=" + last.Allowed + "|course=" + (last.Passage != null);
                }
                finally { FloorProbe.LabCombOnly = false; }
            }
            string result = "route=" + state.RouteMetres.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "m ; " + Measure(true) + " ; " + Measure(false);
            // The preview's own quote, as it was before the measurement (the comb's quote must not stand).
            state.PassageRoute = null;
            state.Quote = Quote(from);
            return result;
        }

        /// <summary>The last committed order's terms: "cost=..|dc=..|frame=.." (R2-F7; the lab).</summary>
        public static string LastCommitted { get; private set; }

        /// <summary>The last frame an allowed offer was rendered, and the target it was rendered for (R2-F7; the lab).</summary>
        public static int LastAllowedFrame { get; private set; } = -1;

        public static float LastAllowedTarget { get; private set; }

        /// <summary>
        /// When the current run of allowed renderings began, for which target, and its real time (Codex round 8, R2-F7: the
        /// first allowed rendering of an edited request, latched; a new target or any frame not rendering an allowed offer
        /// starts it again).
        /// </summary>
        public static int AllowedSinceFrame { get; private set; } = -1;

        public static float AllowedSinceTarget { get; private set; }

        public static float AllowedSinceTime { get; private set; }

        /// <summary>Party AI commands on a flyer that left its explicit preview in place (R2-F9; the lab).</summary>
        public static int AiCommandsKeptPreview { get; private set; }

        /// <summary>Clicks held for a route search with the price last shown (R46; the lab).</summary>
        public static int ClicksHeldForSearch { get; private set; }

        // R46: a confirmation made while the searching cue is the last thing rendered, within AimApproval.HeldClickWindow of an
        // allowed offer on screen, approves that offer and is held for its search; the order is then decided as any click is.
        // Side-effect free, so the pad's button gate and the mouse's click ask the same question (the second freeze's review,
        // finding 1). The moving owner must still be the one the offer was drawn for.
        // Codex round 9 (R9-F1): the press's one reading of the clock; each adapter carries it through its processing.
        private static PressSnapshot PressAt(AimState state, bool shownAllowed) =>
            state.C.PressAt(shownAllowed, MovingOwner(state), Time.realtimeSinceStartup);

        private static void NoteHeld(AimState state, float allowedAt)
        {
            ClicksHeldForSearch++;
            AimTraceNote(state, "click held for the route search (the price shown " + (Time.realtimeSinceStartup - allowedAt).ToString("0.00") + " s before)");
        }

        private static bool VerificationExpired(AimState state) => state.Window.Expired(Time.realtimeSinceStartup);

        // Mouse and pad both confirm the last rendered offer. An expired click
        // cannot borrow a fresh search or become another offer after a stall.
        // Codex rounds 9 and 10 (R2-F7): the confirmation's game side, for AimConfirmation and ConfirmationSequence.
        private sealed class AimWorld : IAimWorld<List<Vector3>>
        {
            private readonly AimState state;
            private readonly AimInput input;

            public AimWorld(AimState state, AimInput input)
            {
                this.state = state;
                this.input = input;
            }

            public float Now => Time.realtimeSinceStartup;
            public bool Paused => GamePaused();
            public bool Waiting => state.Waiting;
            public bool HasRoute => state.Route != null;
            public void RequestRoute() => RequestNewRoute();
            public void ServeSearch() => ServeRouteSearch(state);
            public bool RefreshMovingStart() => FlightAim.RefreshMovingStart(state);
            public void TimedOut() => TimeOut(state);

            public bool Ended => !ReferenceEquals(aim, state);
            public object MovingOwner => FlightAim.MovingOwner(state);
            public float? Height => FlightApi.OwnedAltitude(state.Unit);
            public bool Continuing => FlightAim.Continuing(state);
            public bool HasDestination => state.Destination != null;
            public bool ExplicitDestination => state.Destination?.Explicit == true;
            public bool VerticalMoved => (state.Unit.Position - state.ShownFrom).To2D().magnitude > .05f;
            public bool CanAct => Replaceable(state.Unit) && FlightInput.InOrdinaryPlay();
            public bool PointerModeDefault => FlightAim.PointerModeDefault();
            public bool SameApprovedPath() => FlightAim.SameApprovedPath(state);
            public int Count(List<Vector3> route) => route.Count;
            public List<Vector3> Copy(List<Vector3> route) => new List<Vector3>(route);
            public AimQuote Requote() => Quote(FlightApi.OwnedAltitude(state.Unit) ?? state.StartHeight);

            // Revalidated at the decision: the route from where the flyer is now, the height, the source, the turn and the
            // movement left (the quote is recomputed now).
            public AimQuote DecisionQuote()
            {
                float? from = FlightApi.OwnedAltitude(state.Unit);
                return from.HasValue ? Quote(from.Value) : AimPlan.Quote(0f, state.Target, 0f, null, FlightInput.CurrentCombatMode(), false, 0f, "the character is not airborne");
            }

            public void FollowFlyer() => FlightAim.FollowFlyer(state);
            public void Draw() => FlightAim.Draw();
            public void PreviewWhenStill() => PreviewRouteWhenStill(state);
            public void RememberCommands() => FlightAim.RememberCommands(state.Unit);
            public void NoteHeld(float allowedAt) => FlightAim.NoteHeld(state, allowedAt);
            public void Trace(string note) => AimTraceNote(state, note);
            public void Show(string message) => FlightInput.ShowMessage(message);
            public void Clear(string reason) => FlightAim.Clear(reason);
            public void CancelSuperseded() => CancelSupersededApproval();

            public void CancelBy(string why)
            {
                NoteHandoff(state.Unit, "cancelled: " + why);
                LastOrder = state.Unit.CharacterName + "|" + state.Quote.Sequence + "|flight order cancelled: " + why + ".";
                FlightAim.Clear("flight order cancelled: " + why);
            }

            public void SettleEndedOwner() => FlightAim.SettleEndedOwner(state);
            public bool TurnBased => state.Mode == CombatMode.TurnBased;
            public bool Pad => state.Pad;

            public void RefuseRoute(string why)
            {
                OrdersRefused++;
                string refusedText = state.Unit.CharacterName + ": cannot fly there: " + why + ".";
                LastOrder = state.Unit.CharacterName + "|" + state.Quote.Sequence + "|" + refusedText;
                FlightInput.ShowMessage(refusedText);
            }

            // The terms offered again (the review that follows is AimConfirmation.OfferReview's).
            public void OfferTerms() => state.Destination.OfferTerms();

            public void ReleaseUnlessHeld() => FlightAim.ReleaseUnlessHeld(input);

            public void TargetAtHandoff()
            {
                if (state.Destination != null)
                    state.Target = WithinHeadroom(state, state.Destination.AtHandoff(FlightApi.OwnedAltitude(state.Unit) ?? state.StartHeight));
            }

            public void FollowOverFlyer()
            {
                if (state.Destination?.OverFlyer == true)
                    state.Ground = state.Unit.Position - Vector3.up * (FlightApi.OwnedAltitude(state.Unit) ?? state.StartHeight);
            }

            public void ResetRefreshes() => state.Refreshes = 0;
            public void Cancel(AimQuote quote, string problem) => CancelOrder(state, quote, problem);
            public void Refuse(AimQuote quote, string problem) => RefuseOrder(state, quote, problem);
            public bool Roll(AimQuote quote) => RollOrder(state, quote);
            public void Dispatch(AimQuote quote) => DispatchOrder(state, quote, FlightApi.OwnedAltitude(state.Unit), input.Pointer);
        }

        private static void TimeOut(AimState state)
        {
            NoteHandoff(state.Unit, "expired");
            state.C.TimeOut(Time.unscaledTime);
            state.Pending = null;
            state.Quote = Quote(FlightApi.OwnedAltitude(state.Unit) ?? state.StartHeight);
            OrdersRefused++;
            string reason = state.Unit.CharacterName + ": the route check timed out. Confirm again to fly.";
            LastOrder = state.Unit.CharacterName + "|" + state.Quote.Sequence + "|" + reason;
            FlightInput.ShowMessage(reason);
            Draw();
        }

        // The agent's callback gets first chance. Only retry searches the
        // agent did not take or replaced with another search.
        private static void ServeRouteSearch(AimState state = null)
        {
            state = state ?? aim;
            if (state.Waiting && state.Pending == null)
            {
                // The agent did not take the request (AimRoute.MaxNotTaken): it is repeated from the next frame on.
                if (Time.frameCount > state.RequestedFrame)
                {
                    if (state.CommitRequested && AimRoute.RepeatNotTaken(state.RouteNotTaken))
                    {
                        state.RouteNotTaken++;
                        RoutesAskedAgain++;
                        LastRouteDelivery = "not taken by the character's agent (busy with a search of its own); asked again (" + state.RouteNotTaken + ")";
                        RequestRoute(state);
                    }
                    else
                    {
                        state.Waiting = false;
                        state.RouteProblem = AimRoute.AgentBusy;
                        LastRouteDelivery = "not taken by the character's agent for " + state.RouteNotTaken + " frames; given up";
                    }
                }
            }
            else if (state.Waiting)
            {
                // Unanswered: another search has taken this one's place on the agent (seen at once, whatever state the
                // pathfinder has left the path object in), or it failed, or it has stood finished for five frames.
                Path pending = state.Pending;
                bool done = pending.CompleteState != PathCompleteState.NotCalculated;
                if (done && state.PendingCompleteFrame < 0) state.PendingCompleteFrame = Time.frameCount;
                if (SupersededOnAgent(state.Unit, pending) || (done && (pending.error || Time.frameCount - state.PendingCompleteFrame >= 5))) AcceptUnanswered(state, pending);
            }
        }

        private static void PreviewRouteWhenStill(AimState state)
        {
            if (state.VerticalOnly) return;
            float now = Time.unscaledTime;
            if (state.Waiting) ServeRouteSearch(state);
            bool moving = MovingOwner(state) != null;
            if ((state.Unit.Position - state.RouteFrom).To2D().magnitude > .1f)
            {
                if (moving && (state.Waiting || Reconnect(state))) return;
                state.Search.StartMoved(now, moving);
                state.RouteFrom = state.Unit.Position;
                state.Route = state.FoundRoute = null;
                state.Waiting = state.QuoteShown = false;
                state.Pending = null;
                state.RouteProblem = AimRoute.Pending;
            }

            if (!state.Waiting && state.Search.PreviewDue(now, true, state.Pad || state.Mode == CombatMode.TurnBased))
            {
                if (state.Pad && !state.Unit.Commands.Empty && !legs.ContainsKey(state.Unit.UniqueId)) return;
                RequestNewRoute();
            }
        }

        private static void ReleaseUnlessHeld(AimInput input)
        {
            if (aim != null && aim.Destination == null && (!input.ModifierHeld || aim.CtrlReleasedSinceClick)) Clear(null);
        }

        private static void Start(UnitEntityData flyer, Vector3 ground, DestinationPlan destination, bool ownColumn = false)
        {
            aim = BuildAim(flyer, ground, destination, ownColumn);
            lastShown = null;
            lastShownReason = null;
        }

        private static AimState BuildAim(UnitEntityData flyer, Vector3 ground, DestinationPlan destination, bool ownColumn)
        {
            // The pointer's point is snapped to one navmesh node, once: that node is the destination's own, and the region
            // check judges it and no other.
            NNInfo nearest = ownColumn ? default(NNInfo) : ObstacleAnalyzer.GetNearestNode(ground);
            Vector3 snapped = ownColumn ? ground : nearest.clampedPosition;
            // The flyer's own ground point: its position less its carrier height (a planar navmesh keeps a raised query's Y).
            Vector3 anchor = flyer.Position - Vector3.up * (FlightApi.OwnedAltitude(flyer) ?? 0f);
            float height = FlightApi.OwnedAltitude(flyer) ?? Main.TakeoffAltitude;
            // A click beside a flyer that is still travelling (Sprint 16 continuation, R9) is a short level order to that point,
            // as a walker stops where it is clicked; only a flyer at rest reads its own column as straight up or down.
            bool travelling = !ownColumn && (legs.ContainsKey(flyer.UniqueId) || (flyer.Commands.Move != null && !flyer.Commands.Move.IsFinished));
            bool vertical = ownColumn || (!travelling && DestinationPlan.InOwnColumn((snapped - anchor).To2D().magnitude, snapped.y - anchor.y)
                && SameRegion(flyer, nearest.node) && FloorProbe.Low(snapped, anchor.y, out var support)
                && Mathf.Abs(support.point.y - snapped.y) <= FloorSafety.Rise);
            Vector3 endpoint = vertical ? anchor : snapped;

            var state = new AimState
            {
                Unit = flyer,
                Ground = endpoint,
                GroundNode = ownColumn ? null : nearest.node,
                DestinationPoint = ground,
                SnappedPoint = snapped,
                Destination = destination,
                DestinationGeneration = destination == null ? 0 : ++nextDestinationGeneration,
                StartHeight = height,
                RouteFrom = flyer.Position,
                Target = height,
                Selection = SelectionKey(),
                Turn = CurrentTurn(),
                Mode = FlightInput.CurrentCombatMode(),
            };
            if (destination != null) RememberCommands(flyer);
            state.VerticalOnly = vertical;
            AimTraceNote(state, "aim started at " + (snapped - anchor).To2D().magnitude.ToString("0.00") + " m" + (state.VerticalOnly ? " (straight up or down)" : "") + " from " + height.ToString("0.0") + " m");
            if (state.VerticalOnly)
            {
                state.Route = new List<Vector3>();
                state.RouteMetres = 0f;
                state.RouteProblem = null;
                state.RouteFrom = flyer.Position;
            }
            return state;
        }

        private static void RequestRoute(AimState state = null)
        {
            state = state ?? aim;
            if (state.CommitRequested && !state.VerticalOnly && VerificationExpired(state)) return;
            state.Window.Asked();
            state.RouteFrom = state.Unit.Position;
            int request = state.Search.Begin();
            state.Waiting = false;
            state.Pending = null;
            state.Route = state.FoundRoute = null;
            state.RequestedFrame = Time.frameCount;
            if (state.Pad && !state.Unit.Commands.Empty && !legs.ContainsKey(state.Unit.UniqueId))
            {
                state.RouteProblem = AimRoute.AgentBusy;
                return;
            }
            state.RouteProblem = AimRoute.Pending;
            UnitMovementAgent agent = state.Unit.View?.AgentASP;
            if (agent == null)
            {
                state.RouteProblem = "the character has no movement agent";
                AimTraceNote(state, "route not asked: the character has no movement agent");
                return;
            }


            Vector3 destination = state.Ground;
            AimTraceNote(state, state.CommitRequested ? "execution route asked" : "preview route asked");
            if (!state.CommitRequested) PreviewRequests++;
            RouteRequests++;
            state.Waiting = true;
            state.PendingCompleteFrame = -1;
            Path started = agent.FindPath(destination, path =>
            {
                routeCallbacks++;
                if (!state.Search.Accepts(request, SearchOwned(state), state.Waiting)) { routeCallbacksDiscarded++; return; }
                RoutesAnswered++;
                LastRouteDelivery = "answered";

                Accept(state, path);
            }, null, false, 0);
            if (state.Search.Accepts(request, SearchOwned(state), state.Waiting)) state.Pending = started;
            state.RequestedFrame = Time.frameCount;
        }

        // A search the gesture itself asks for (a new aim, the click's check, a flyer that moved): it starts with its
        // full allowance of repeats, whatever an earlier search of this aim used up.
        private static void RequestNewRoute()
        {
            aim.RouteAskedAgain = 0;
            aim.RouteNotTaken = 0;
            RequestRoute();
        }

        // Whether the agent's pathfinder is now serving another search than this one.
        private static bool SupersededOnAgent(UnitEntityData unit, Path path)
        {
            try
            {
                Seeker seeker = SeekerOf(unit);
                return seeker != null && path != null && !ReferenceEquals(seeker.GetCurrentPath(), path);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static readonly FieldInfo agentSeeker = typeof(UnitMovementAgent).GetField("m_Seeker", BindingFlags.Instance | BindingFlags.NonPublic);

        // The pathfinder component that serves the character's movement agent (one search at a time).
        private static Seeker SeekerOf(UnitEntityData unit)
        {
            UnitMovementAgent agent = unit?.View?.AgentASP;
            if (agent == null) return null;
            return agentSeeker?.GetValue(agent) as Seeker ?? agent.GetComponent<Seeker>();
        }

        /// <summary>Route searches asked of the game since load, first or repeated (diagnostics: none may follow a cancelled click).</summary>
        public static int PreviewRequests { get; private set; }
        public static int RouteRequests { get; private set; }

        /// <summary>Route searches answered by the agent's callback, taken as they stood, and asked again, since load; and the last one's story.</summary>
        public static int RoutesAnswered { get; private set; }

        public static int RoutesTakenAsTheyStood { get; private set; }

        public static int RoutesAskedAgain { get; private set; }

        public static string LastRouteDelivery { get; private set; }

        // A search that finished without the agent's callback (AimRoute.OnUnanswered). If the agent's pathfinder has gone
        // on to another search (the game's click prediction, or anything else that asks the same agent), this one was
        // cancelled or handed back unsmoothed, and is asked again. Otherwise, or once it has been asked often enough,
        // it is taken as it stands: passed once through the agent's own smoothing, which the callback's path has
        // always had, and judged as any other.
        private static void AcceptUnanswered(AimState state, Path path)
        {
            if (!state.Waiting || path == null) return;
            Seeker seeker = null;
            try { seeker = SeekerOf(state.Unit); }
            catch (Exception) { seeker = null; }
            bool superseded = SupersededOnAgent(state.Unit, path);

            if (state.CommitRequested && SearchOwned(state) && AimRoute.OnUnanswered(superseded, state.RouteAskedAgain) == AimRoute.Unanswered.AskAgain)
            {
                state.RouteAskedAgain++;
                RoutesAskedAgain++;
                LastRouteDelivery = (path.error ? "cancelled" : "left unanswered") + " by another search on the character's agent; asked again (" + state.RouteAskedAgain + ")";
                RequestRoute(state);
                return;
            }

            // Only a path that is still the agent's own current one is read further: one that was taken over may have been
            // handed back to the pathfinder's pool.
            if (superseded)
            {
                // Not an answer about the destination: the agent was busy with other searches (Sprint 08, measured: a
                // search taken over five times in a row was shown as a red "no route"). The route is unknown, drawn with
                // the neutral cue, and asked again while the aim is shaped (Poll).
                LastRouteDelivery = "taken over by another search on the character's agent " + (state.RouteAskedAgain + 1) + " times; unknown, to be asked again";
                state.Waiting = false;
                state.Pending = null;
                state.RouteProblem = AimRoute.AgentBusy;
                LastTerminalCheck = "taken over on the agent";
                AimTraceNote(state, "route #" + state.RouteRequest + " taken over on the agent: unknown");
                return;
            }

            // (A path within one navmesh triangle has a single point until the agent's modifiers give it its two ends.)
            if (!path.error && seeker != null && path.path != null && path.vectorPath != null && path.vectorPath.Count >= 1 && state.SmoothedRequest != state.RouteRequest)
            {
                state.SmoothedRequest = state.RouteRequest;
                float before = Length(path.vectorPath);
                try
                {
                    seeker.PostProcess(path);
                    RoutesTakenAsTheyStood++;
                    LastRouteDelivery = "unanswered; taken as it stood through the agent's own smoothing (" + before.ToString("0.000") + " m before, "
                        + (path.vectorPath == null ? "none" : Length(path.vectorPath).ToString("0.000") + " m") + " after)";
                }
                catch (Exception exception)
                {
                    LastRouteDelivery = "unanswered; the agent's smoothing failed (" + exception.GetType().Name + "); taken as it stood";
                }
            }
            else if (path.error)
            {
                LastRouteDelivery = "unanswered and failed";
            }

            Accept(state, path);
        }

        // A finished search for the current request: only a complete path that ends at the pinned point is a route;
        // anything else is "no route". Reached from the agent's callback or, when the callback does not come (in
        // turn-based combat the search completes without calling back: run 20261209T010514Z), from the frame's poll.
        private static void Accept(AimState state, Path path)
        {
            if (!state.C.Answering(Time.realtimeSinceStartup)) return;
            state.Pending = null;
            bool complete = path != null && !path.error && path.CompleteState == PathCompleteState.Complete && path.vectorPath != null && path.vectorPath.Count >= 2;
            // Reachable at all: the pinned point's own navmesh node is in the flyer's graph and connected region (the game's
            // flood-filled regions). The search's own answer is not enough: in turn-based combat it drew a straight route to
            // a triangle cut off from all its neighbours (runs 20261209T141653Z and 142357Z).
            if (!complete || !SameRegion(state.Unit, state.GroundNode))
            {
                LastTerminalCheck = complete ? "region differs" : "search not complete";
                state.RouteProblem = AimRoute.NoRoute;
                AimTraceNote(state, "route answered #" + state.RouteRequest + ": no route (" + LastTerminalCheck + ")");
                return;
            }

            // The path must end on the destination's own node (AimRoute): the search's end node, or failing that the last
            // point lying on that node's own surface. No point of the route is looked up again: the pathfinder's points are
            // kept, and the last is the pinned point.
            // The search's end node, as the path gives it: its end node, or the last node of its node list. In turn-based
            // combat the game's path (ABPathWithClearance) named another node every time while its last point lay on the
            // destination node (run 20261209T191829Z), so both are asked, and the surface test stands behind them.
            GraphNode endNode = (path as ABPath)?.endNode;
            GraphNode lastListed = path.path != null && path.path.Count > 0 ? path.path[path.path.Count - 1] : null;
            GraphNode terminal = ReferenceEquals(endNode, state.GroundNode) || lastListed == null ? endNode ?? lastListed
                : ReferenceEquals(lastListed, state.GroundNode) ? lastListed : endNode ?? lastListed;
            Vector3 last = path.vectorPath[path.vectorPath.Count - 1];
            float onNode = float.MaxValue;
            try
            {
                if (state.GroundNode is MeshNode mesh) onNode = (mesh.ClosestPointOnNode(last) - last).magnitude;
            }
            catch (Exception)
            {
                onNode = float.MaxValue;
            }

            LastTerminalCheck = path.GetType().Name + " end node " + (terminal == null ? "unknown" : ReferenceEquals(terminal, state.GroundNode) ? "is the destination's" : "is another node")
                + " (listed last: " + (lastListed == null ? "none" : ReferenceEquals(lastListed, state.GroundNode) ? "the destination's" : "another") + ")"
                + ", last point " + (onNode == float.MaxValue ? "unmeasured" : onNode.ToString("0.000") + " m") + " from the destination node";
            var points = new List<RoutePoint>(path.vectorPath.Count);
            foreach (Vector3 point in path.vectorPath) points.Add(new RoutePoint(point.x, point.y, point.z));
            // The route begins at the flyer's own ground point (where the search was asked from), not at the pathfinder's
            // snapped start: it is the length that is walked.
            string problem = AimRoute.Accept(true, points, terminal, state.GroundNode, onNode, new RoutePoint(state.Ground.x, state.Ground.y, state.Ground.z),
                new RoutePoint(state.RouteFrom.x, state.RouteFrom.y, state.RouteFrom.z), out List<RoutePoint> accepted);
            if (problem != null)
            {
                state.RouteProblem = problem;
                AimTraceNote(state, "route answered #" + state.RouteRequest + ": " + problem);
                return;
            }

            // The route as it is drawn, quoted, compared at the click and submitted.
            state.RouteAskedAgain = 0;
            state.RouteNotTaken = 0;
            state.Route = accepted.Select(point => new Vector3(point.X, point.Y, point.Z)).ToList();
            state.FoundRoute = new List<Vector3>(state.Route);
            state.FoundRoute[0] = path.vectorPath[0];
            state.RouteMetres = Length(state.Route);
            state.RouteProblem = null;
            AimTraceNote(state, "route answered #" + state.RouteRequest + ": " + state.RouteMetres.ToString("0.00") + " m, " + state.Route.Count + " points");
        }

        /// <summary>How the last finished search was judged against the destination's own node (diagnostics).</summary>
        public static string LastTerminalCheck { get; private set; }

        // Whether the destination's own navmesh node (the one its point was snapped to) and the node under the unit are in
        // one graph and one connected region. No other node stands in for the destination's: one looked up under or over
        // it could be a connected floor of another level or graph while the destination itself is cut off.
        private static bool SameRegion(UnitEntityData unit, GraphNode destination)
        {
            try
            {
                if (destination == null || destination.Destroyed) return false;
                Vector3 ground = unit.Position - Vector3.up * (FlightApi.OwnedAltitude(unit) ?? 0f);
                GraphNode from = ObstacleAnalyzer.GetNearestNode(ground).node;
                return from != null && from.GraphIndex == destination.GraphIndex && from.Area == destination.Area;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The same route for the order's purpose: the same end (0.3 m), a length within 0.25 m, no point of either more than
        // 0.25 m from the other's course (a search's smoothing may differ: run 20261209T015530Z; a door or blocker does not),
        // and walked in step: every 0.25 m along, the two are within 0.4 m of each other, so the same pieces are taken in
        // the same order.
        private static bool SameRoute(List<Vector3> a, List<Vector3> b)
        {
            if (a == null || b == null || a.Count < 2 || b.Count < 2) return false;
            if ((a[a.Count - 1] - b[b.Count - 1]).To2D().magnitude > 0.3f) return false;
            float lengthA = Length(a), lengthB = Length(b);
            if (Math.Abs(lengthA - lengthB) > 0.25f) return false;
            if (MaxOffset(a, b) > 0.25f || MaxOffset(b, a) > 0.25f) return false;
            for (float along = 0f; along <= Math.Min(lengthA, lengthB); along += 0.25f)
            {
                if ((PointAlong(a, along) - PointAlong(b, along)).To2D().magnitude > 0.4f) return false;
            }

            return true;
        }

        // The point a given distance along a polyline (horizontal distance; clamped to its ends).
        private static Vector3 PointAlong(List<Vector3> line, float distance)
        {
            for (int i = 1; i < line.Count; i++)
            {
                float piece = (line[i] - line[i - 1]).To2D().magnitude;
                if (distance <= piece) return piece < 1e-4f ? line[i] : Vector3.Lerp(line[i - 1], line[i], distance / piece);
                distance -= piece;
            }

            return line[line.Count - 1];
        }

        // Whether the straight connector from a point to a waypoint stays within 0.3 m of the route (sampled every 0.25 m).
        private static bool ConnectorOnRoute(Vector3 from, Vector3 to, List<Vector3> route)
        {
            float length = (to - from).To2D().magnitude;
            int samples = Math.Max(2, (int)Math.Ceiling(length / 0.25f) + 1);
            var points = new List<Vector3>();
            for (int i = 0; i < samples; i++) points.Add(Vector3.Lerp(from, to, i / (float)(samples - 1)));
            return MaxOffset(points, route) <= 0.3f;
        }

        private static float MaxOffset(List<Vector3> points, List<Vector3> line)
        {
            float worst = 0f;
            foreach (Vector3 p in points)
            {
                float best = float.MaxValue;
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    Vector2 a = line[i].To2D(), b = line[i + 1].To2D(), q = p.To2D();
                    Vector2 ab = b - a;
                    float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                    best = Math.Min(best, (a + ab * t - q).magnitude);
                }

                worst = Math.Max(worst, best);
            }

            return worst;
        }

        private static float Length(List<Vector3> points) => AimRoute.Length(Points(points));

        private static List<RoutePoint> Points(List<Vector3> points)
        {
            var list = new List<RoutePoint>(points.Count);
            foreach (Vector3 point in points) list.Add(new RoutePoint(point.x, point.y, point.z));
            return list;
        }

        // The aim's route begins where the flyer is now (AimRoute.StartAt), and is that long. The route is walked from the
        // flyer's position at dispatch, so a route kept from a few centimetres away was quoted that much short or long
        // (owner review of Sprint 06: 9 cm on one straight piece is more than the 5 cm its settlement allows).
        private static void FollowFlyer(AimState state)
        {
            if (state.VerticalOnly || state.Route == null || state.Route.Count < 2) return;
            List<RoutePoint> points = Points(state.Route);
            Vector3 at = state.Unit.Position;
            AimRoute.StartAt(points, new RoutePoint(at.x, at.y, at.z));
            state.Route[0] = new Vector3(points[0].X, at.y - (FlightApi.OwnedAltitude(state.Unit) ?? 0f), points[0].Z);
            state.RouteMetres = AimRoute.Length(points);
        }

        // --- a height command from anywhere else ----------------------------------------------------------------------

        // Above zero while the aim itself issues a height change (its own legs are not a newer instruction).
        private static int ownHeightCommands;

        private static ControlResult OwnExecuteTo(UnitEntityData unit, float? target, float? plannedFrom)
        {
            ownHeightCommands++;
            // The order's own legs: its one Fly check was rolled at the click (or it needed none), never again here.
            FlightPilot.SettledDepth++;
            try { return FlightApi.ExecuteTo(unit, target, plannedFrom); }
            finally
            {
                FlightPilot.SettledDepth--;
                ownHeightCommands--;
            }
        }

        private static void CancelSupersededApproval()
        {
            string name = aim.Unit.CharacterName;
            LastOrder = name + "|" + aim.Quote.Sequence + "|flight order cancelled: " + AimApproval.HeightInstructed + ".";
            Clear(null);
            FlightInput.AppendToFresh(AimApproval.PendingCancelled, name + ": pending flight order cancelled: " + AimApproval.HeightInstructed + ".");
        }

        /// <summary>Orders whose click or whose height change on arrival was ended by a newer height command, since load.</summary>
        public static int HeightSupersessions { get; private set; }

        /// <summary>
        /// A height command was given to the character by a key, the panel, the Wings icon or the API (not by an aimed
        /// order's own leg), whether it was carried out or refused. It is the newer instruction about height (and its
        /// own message, what it cost or why it was refused, is never replaced by what it ends here):
        /// a click waiting for its route is cancelled; an aim still being shaped starts again from the new height (its
        /// target was counted from the old one); the height change a running order would make on arrival is not made
        /// (the move goes on), and its confirmation marker, which stands at the old target height, is removed.
        /// </summary>
        internal static void HeightInstructed(UnitEntityData unit)
        {
            if (unit == null || ownHeightCommands > 0) return;
            slots.Remove(unit.UniqueId);
            AimState state = aim;
            if (state != null && ReferenceEquals(state.Unit, unit))
            {
                if (state.CommitRequested)
                {
                    if (!state.HeightInstructed) HeightSupersessions++;
                    state.HeightInstructed = true;
                }
                else
                {
                    // An aim still being shaped counts its target from the height it started at: from the new height it
                    // starts again (a refused command changed nothing, and the gesture goes on as it was).
                    float height = FlightApi.OwnedAltitude(unit) ?? state.StartHeight;
                    if (Math.Abs(height - state.StartHeight) > 0.001f)
                    {
                        state.StartHeight = height;
                        state.Offset = 0f;
                        state.Target = height;
                    }

                    state.Approval = null;
                }
            }

            if (legs.TryGetValue(unit.UniqueId, out PendingLeg pending) && !pending.HeightInstructed)
            {
                pending.HeightInstructed = true;
                bool changeToCome = pending.Glide != null;
                if (changeToCome) HeightSupersessions++;
                // A combined order's height stops following the flight where it is: the newer command is the instruction
                // about height, and the move goes on as level travel (Sprint 08).
                if (pending.Glide != null)
                {
                    GlidesSuperseded++;
                    pending.Travel.EndHeightControl();
                }
            }

            if (orderMarker != null && ReferenceEquals(orderMarker.Unit, unit)) ClearOrderMarker("a newer height command");
        }

        /// <summary>The turn's movement left and the unit's speed as the latest quote read them (see <see cref="Quote"/>).</summary>
        private static float quotedRemainingSeconds, quotedSpeed;

        // The speed the clearance trail and the passage lead use (R6-F1): the turn's, or the flight speed outside an acting turn.
        private static float clearanceSpeed;

        /// <summary>Quotes worked out since load and the time they took (R44's cost report; the lab).</summary>
        public static int QuoteCount { get; private set; }

        public static long QuoteTicks { get; private set; }

        private static AimQuote Quote(float from, AimState state = null)
        {
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            try { return QuoteUntimed(from, state); }
            finally
            {
                QuoteCount++;
                QuoteTicks += System.Diagnostics.Stopwatch.GetTimestamp() - started;
            }
        }

        private static AimQuote QuoteUntimed(float from, AimState state)
        {
            state = state ?? aim;
            var budget = new TurnBudget();
            string id = state.Unit.UniqueId;
            bool ownTurn = budget.IsActing(id);
            // One reading of the turn serves the quote and, at the click, the approval the order is settled against.
            quotedRemainingSeconds = budget.RemainingSeconds(id);
            quotedSpeed = budget.SpeedMetresPerSecond(id);
            clearanceSpeed = PassagePlanner.ClearanceSpeed(quotedSpeed, FlightApi.FlightSpeedOf(state.Unit));
            float remaining = Math.Max(0f, quotedRemainingSeconds * quotedSpeed - InterruptionDue(state.Unit));
            CombatMode mode = FlightInput.CurrentCombatMode();
            // While the Fly spell's descent runs, no aimed order is admitted, whatever other source is active (stage C,
            // Codex R1-F2): the descent's reason first.
            string other = FlyDescent.Descending(state.Unit) ? MagicalDescent.Refusal
                : !FlightApi.IsHeldAirborne(state.Unit) ? "the character is not airborne"
                : FlightSourceRegistry.ActiveSource(state.Unit) == null ? FlightController.SourceEndedDuring
                : !Replaceable(state.Unit) ? AimPlan.Busy
                : state.VerticalOnly && (state.Unit.Position - state.Ground).To2D().magnitude > AimPlan.VerticalOnlyRadius ? "the character has moved off that point; aim again"
                : !state.VerticalOnly && state.Route != null && (state.Unit.Position - state.RouteFrom).To2D().magnitude > 0.1f ? "the character has moved since the route was found; aim again"
                : null;
            ManeuverCost pilot = PilotCost(state, from, mode, ownTurn);
            // The same admission check runs for the preview, a fresh approval and
            // the returned route immediately before any roll or first dispatch.
            if (other == null && PilotRules.CheckStep(pilot != null, state.Destination != null, state.VerticalOnly))
                other = FlightPilot.StepRefusal(state.Unit);
            float target = state.Target;
            if (other == null && (state.VerticalOnly || state.Route != null))
            {
                var body = FloorGuard.Body(state.Unit);
                other = body == null ? FloorSafety.Missing
                    : FloorProbe.Route(body, from, state.Target, state.VerticalOnly ? null : state.Route, strictness: HeadroomSampling.QuoteStrictness,
                        trail: state.VerticalOnly ? 0f : HeadroomSampling.QuoteTrail(clearanceSpeed));
                // A straight order that a low passage refuses is planned through it in stages under this one quote (owner
                // item 9; Pro review R4/R5): a descent before the passage (in place when it is too near), the passage flown
                // low, a climb back after it; or, too low to hover, a landing before it (or here) and a walk through.
                if (body != null && other != null && !state.VerticalOnly && FloorSafety.HeightBound(other))
                {
                    float refusedAt = FloorProbe.LastRefusalAlong;
                    CoursePlan course = Course(state, body, from);
                    AimQuote? staged = course.Refusal == null && !course.Unchanged ? Staged(state, body, from, course, mode, ownTurn, remaining) : null;
                    string attempts = LastPassageNote;
                    // A climb back the sweep refused at the caps themselves is planned again 5 cm under them (R20, the owner's
                    // order: the requested height first, then the margin, then no climb).
                    if (!staged.HasValue && course.Refusal == null && course.ClimbsBack)
                    {
                        CoursePlan margin = CoursePlanner.Plan(from, state.Target, Main.Limits.Minimum, FloorProbe.CapsAlong(body, state.Route), state.RouteMetres,
                            CoursePlanner.ClimbMargin, PassagePlanner.LeadFor(clearanceSpeed));
                        if (margin.Refusal == null && !margin.Unchanged && margin.ClimbsBack)
                        {
                            staged = Staged(state, body, from, margin, mode, ownTurn, remaining);
                            attempts += " | climb back 5 cm under the caps: " + LastPassageNote;
                        }
                    }
                    // A refused climb back is left out: the order then ends at its passage height.
                    if (!staged.HasValue && course.Refusal == null && course.ClimbsBack)
                    {
                        staged = Staged(state, body, from, CoursePlanner.WithoutClimb(course), mode, ownTurn, remaining);
                        attempts += " | without the climb back: " + LastPassageNote;
                    }
                    // The sweep found the passage a little lower than the samples (it checks between them): planned again 5 cm
                    // under every sample, with and without its climb back (Pro review R20), before any landing.
                    if (!staged.HasValue && course.Refusal == null && !course.Lands)
                    {
                        CoursePlan lower = CoursePlanner.Plan(from, state.Target, Main.Limits.Minimum,
                            CoursePlanner.Lowered(FloorProbe.CapsAlong(body, state.Route), CoursePlanner.ClimbMargin), state.RouteMetres, PassagePlanner.LeadFor(clearanceSpeed));
                        if (lower.Refusal == null && !lower.Unchanged && !lower.Lands)
                        {
                            staged = Staged(state, body, from, lower, mode, ownTurn, remaining);
                            attempts += " | 5 cm lower: " + LastPassageNote;
                            if (!staged.HasValue && lower.ClimbsBack)
                            {
                                staged = Staged(state, body, from, CoursePlanner.WithoutClimb(lower), mode, ownTurn, remaining);
                                attempts += " | 5 cm lower without the climb back: " + LastPassageNote;
                            }
                        }
                    }
                    // The sweep refused even the planned course (a jamb or lintel the samples missed): land before the place
                    // it refused, or here, and walk.
                    if (!staged.HasValue)
                    {
                        staged = Staged(state, body, from, CoursePlanner.LandAndWalk(from, Main.Limits.Minimum, refusedAt - 0.4f, state.RouteMetres),
                            mode, ownTurn, remaining);
                        attempts += " | land and walk: " + LastPassageNote;
                    }
                    LastPassageNote = attempts;
                    if (staged.HasValue)
                    {
                        AimQuote planned = staged.Value;
                        planned.Terms = FlightApi.OrderTerms(state.Unit);
                        return planned;
                    }
                }
            }
            if (pilot != null && target != state.Target) pilot = PilotCost(state, from, mode, ownTurn, target);
            AimQuote quote = AimPlan.Quote(from, target, state.RouteMetres, state.RouteProblem, mode, ownTurn, remaining, other, pilot,
                pilot?.CheckDc != null ? FlightPilot.CheckContext(state.Unit) : null, FlightApi.RatesOf(state.Unit));
            // The turn's end the order leads to, part of what the click approves (owner review of candidate 2).
            if (pilot != null && mode == CombatMode.TurnBased) FlightPilot.ProjectInto(state.Unit, ref quote);
            quote.Terms = FlightApi.OrderTerms(state.Unit);
            return quote;
        }

        // A planned course as one quote (Pro review R4/R5/R7): each stage checked as it will be carried out (a flight's sweep
        // along its own part from its own start, a descent in place, the landing's floor) and priced as it will be charged
        // (flights as flights, the pilot judging each flown part; the landing at the source's descent share; the walk at its
        // length). Null when a stage cannot be carried out at all; a quote with a refusal when it can but is not allowed.
        private static AimQuote? Staged(AimState state, UnitFlightBody body, float from, CoursePlan course, CombatMode mode, bool ownTurn, float remaining)
        {
            state.Course = null;
            state.CoursePieces = null;
            state.CourseQuotes = null;
            if (state.Route == null || state.Route.Count < 2 || course == null || course.Refusal != null || course.Stages.Count == 0) return null;
            FlightRates rates = FlightApi.RatesOf(state.Unit);
            var pieces = new List<List<Vector3>>();
            var quotes = new List<AimQuote>();
            bool charged = mode == CombatMode.TurnBased;
            float cost = 0f;
            AimQuote? judged = null;
            string refusal = null;
            var notes = new List<string>();
            foreach (CourseStage stage in course.Stages)
            {
                List<Vector3> piece = null;
                AimQuote q = default(AimQuote);
                switch (stage.Step)
                {
                    case CourseStep.DescendInPlace:
                    {
                        string down = FloorProbe.Route(body, stage.FromHeight, stage.ToHeight, strictness: HeadroomSampling.QuoteStrictness);
                        notes.Add("descend here to " + stage.ToHeight.ToString("0.00") + (down == null ? "" : " (refused: " + down + ")"));
                        if (down != null) { LastPassageNote = string.Join("; ", notes.ToArray()); return null; }
                        ManeuverCost vertical = PilotCost(state, stage.FromHeight, mode, ownTurn, stage.ToHeight, null, 0f);
                        q = AimPlan.Quote(stage.FromHeight, stage.ToHeight, 0f, null, mode, ownTurn, remaining, null, vertical, null, rates);
                        break;
                    }
                    case CourseStep.Fly:
                    {
                        piece = Slice(state.Route, stage.FromAlong, stage.ToAlong);
                        float metres = AimRoute.Length(Points(piece));
                        var travel = new Trajectory(Points(piece), stage.FromHeight, stage.ToHeight, stage.ReachBy);
                        string flight = FloorProbe.Route(body, stage.FromHeight, stage.ToHeight, piece, planned: travel,
                            origin: stage.FromAlong > 0.01f ? piece[0] : (Vector3?)null, strictness: HeadroomSampling.QuoteStrictness,
                            trail: HeadroomSampling.QuoteTrail(clearanceSpeed));
                        notes.Add("fly " + metres.ToString("0.00") + " m " + stage.FromHeight.ToString("0.00") + "->" + stage.ToHeight.ToString("0.00")
                            + (flight == null ? "" : " (refused: " + flight + ")"));
                        if (flight != null) { LastPassageNote = string.Join("; ", notes.ToArray()); return null; }
                        ManeuverCost pilot = PilotCost(state, stage.FromHeight, mode, ownTurn, stage.ToHeight, piece, metres);
                        q = AimPlan.Quote(stage.FromHeight, stage.ToHeight, metres, state.RouteProblem, mode, ownTurn, remaining, null, pilot,
                            pilot?.CheckDc != null ? FlightPilot.CheckContext(state.Unit) : null, rates);
                        if (stage.ReachBy < metres - 1e-3f) q.ReachByMetres = stage.ReachBy;
                        // The order's one roll is the hardest maneuver among its flown parts.
                        if (q.Pilot?.CheckDc != null && (judged?.Pilot?.CheckDc == null || q.Pilot.CheckDc > judged.Value.Pilot.CheckDc)) judged = q;
                        break;
                    }
                    case CourseStep.Land:
                    {
                        // The landing's floor is checked here, before anything is approved (Pro review R7).
                        Vector3 spot = stage.FromAlong > 0.01f ? PointAt(state.Route, stage.FromAlong) : state.Unit.Position - Vector3.up * from;
                        bool floor = FloorProbe.Low(spot + Vector3.up * 0.5f, spot.y, out RaycastHit ground)
                            && Mathf.Abs(ground.point.y - spot.y) <= FloorSafety.Rise
                            && (ObstacleAnalyzer.GetNearestNode(spot).clampedPosition - spot).To2D().magnitude < 0.3f;
                        notes.Add("land at " + stage.FromAlong.ToString("0.00") + " m" + (floor ? "" : " (no floor to land on)"));
                        if (!floor) { LastPassageNote = string.Join("; ", notes.ToArray()); return null; }
                        q.CostMetres = charged ? stage.FromHeight * rates.DescentShare : 0f;
                        break;
                    }
                    default:
                    {
                        piece = Slice(state.Route, stage.FromAlong, stage.ToAlong);
                        float metres = AimRoute.Length(Points(piece));
                        notes.Add("walk " + metres.ToString("0.00") + " m");
                        q.RouteMetres = metres;
                        q.CostMetres = charged ? metres : 0f;
                        break;
                    }
                }
                if (refusal == null && q.Refusal != null) refusal = q.Refusal;
                if (stage.Step == CourseStep.DescendInPlace || stage.Step == CourseStep.Fly) cost += q.Charged ? q.CostMetres : 0f;
                else cost += q.CostMetres;
                pieces.Add(piece);
                quotes.Add(q);
            }
            LastPassageNote = "course: " + string.Join("; ", notes.ToArray());

            AimQuote quote = AimPlan.Quote(from, Math.Max(Main.Limits.Minimum, course.EndHeight), state.RouteMetres, state.RouteProblem, mode, ownTurn, remaining,
                null, null, null, rates);
            quote.ToHeight = course.EndHeight;
            quote.Sequence = course.Stages.Exists(s => s.Step == CourseStep.Fly && Math.Abs(s.ToHeight - s.FromHeight) > 1e-3f) ? AimSequence.Diagonal : AimSequence.MoveOnly;
            quote.Charged = charged;
            quote.CostMetres = charged ? cost : 0f;
            quote.RemainingMetres = charged ? remaining : 0f;
            quote.Pilot = judged?.Pilot;
            quote.PilotModifier = judged?.PilotModifier;
            quote.Refusal = refusal;
            if (quote.Refusal == null && charged && cost > remaining + AimApproval.CostRounding)
                quote.Refusal = "not enough movement left for the course through the passage: " + FlightPanelText.Feet(cost) + " needed, " + FlightPanelText.Feet(remaining) + " left";
            quote.LandsToWalk = course.Lands;
            quote.Staged = true;
            quote.Passage = CoursePlanner.Notice(state.Unit.CharacterName, course);
            state.Course = course;
            state.CoursePieces = pieces;
            state.CourseQuotes = quotes;
            return quote;
        }

        // The part of a route between two distances along it (metres, horizontally), its ends interpolated.
        private static List<Vector3> Slice(List<Vector3> route, float fromAlong, float toAlong)
        {
            var piece = new List<Vector3> { PointAt(route, fromAlong) };
            float along = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                along += (route[i] - route[i - 1]).To2D().magnitude;
                if (along > fromAlong + 1e-3f && along < toAlong - 1e-3f) piece.Add(route[i]);
            }
            piece.Add(PointAt(route, toAlong));
            return piece;
        }

        private static Vector3 PointAt(List<Vector3> route, float alongMetres)
        {
            float along = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                float step = (route[i] - route[i - 1]).To2D().magnitude;
                if (along + step >= alongMetres) return Vector3.Lerp(route[i - 1], route[i], step > 1e-4f ? (alongMetres - along) / step : 1f);
                along += step;
            }
            return route[route.Count - 1];
        }

        /// <summary>The last passage decision, and what became of it, as text (diagnostics and the lab).</summary>
        internal static string LastPassage { get; private set; }

        internal static string LastPassageNote { get; private set; }

        // One course decision per route, height and request (sampling the route's headroom is a sweep of its own).
        private static CoursePlan Course(AimState state, UnitFlightBody body, float from)
        {
            if (state.PassageRoute != null && ReferenceEquals(state.PassageRoute, state.Route) && Math.Abs(state.PassageFrom - from) < .005f
                && Math.Abs(state.PassageTarget - state.Target) < .001f && (state.Route[0] - state.PassageStart).sqrMagnitude < .0025f) return state.PassagePlan;
            List<HeadroomSample> caps = FloorProbe.CapsAlong(body, state.Route);
            state.PassagePlan = CoursePlanner.Plan(from, state.Target, Main.Limits.Minimum, caps, state.RouteMetres, PassagePlanner.LeadFor(clearanceSpeed));
            CoursePlan p = state.PassagePlan;
            LastPassage = "from " + from.ToString("0.00") + " to " + state.Target.ToString("0.00") + " over " + state.RouteMetres.ToString("0.00") + " m: "
                + (p.Unchanged ? "unchanged" : p.ToString()) + "; lowest " + p.LowestCap.ToString("0.00") + " at " + p.LowestAt.ToString("0.00") + " m; "
                + caps.Count + " samples";
            state.PassageRoute = state.Route;
            state.PassageStart = state.Route[0];
            state.PassageFrom = from;
            state.PassageTarget = state.Target;
            return state.PassagePlan;
        }

        /// <summary>
        /// The maneuverability pilot's cost of the aimed order (Sprint 07), or null when it does not apply: the pilot off,
        /// not the flyer's own turn-based turn, or a source without a qualified or profiled maneuverability profile. Bends
        /// are measured on the accepted route, from the heading the flyer arrived with this turn.
        /// </summary>
        private static ManeuverCost PilotCost(AimState state, float from, CombatMode mode, bool ownTurn) => PilotCost(state, from, mode, ownTurn, state.Target);

        private static ManeuverCost PilotCost(AimState state, float from, CombatMode mode, bool ownTurn, float target) =>
            PilotCost(state, from, mode, ownTurn, target, state.Route, state.RouteMetres);

        private static ManeuverCost PilotCost(AimState state, float from, CombatMode mode, bool ownTurn, float target, List<Vector3> route, float routeMetres)
        {
            // Turn-based: the flyer's own turn. Real time (Pro review R11/R12): every order; one that replaces a moving order is
            // judged from that order's heading where the flyer is (R24), an idle hovering flyer's from none.
            // Sprint 18, A: the one eligibility rule the direct climbs use too.
            if (!FlightApi.PilotEnabled) return null;
            ManeuverProfile profile = FlightApi.ProfileOf(state.Unit);
            if (!ManeuverEligibility.ChecksApply(FlightApi.PilotEnabled, profile != null && profile.PilotApplies, mode, ownTurn)) return null;
            TurnTravel travel = mode == CombatMode.TurnBased ? FlightTravel.Current(state.Unit) : null;
            bool heading = travel != null && travel.HasHeading;
            float? inX = heading ? travel.HeadingX : (float?)null, inZ = heading ? travel.HeadingZ : (float?)null;
            if (mode == CombatMode.RealTime && legs.TryGetValue(state.Unit.UniqueId, out PendingLeg moving) && moving.Route != null
                && PilotRules.HeadingAt(Points(moving.Route), state.Unit.Position.x, state.Unit.Position.z, out float mx, out float mz))
            {
                inX = mx;
                inZ = mz;
            }
            BendPlan plan = state.VerticalOnly || route == null || state.RouteProblem != null
                ? new BendPlan(null, null, 0f)
                : PilotRules.Plan(Points(route), inX, inZ, travel?.Prior, travel?.MetresSincePrior ?? 0f);
            return ManeuverCost.Of(state.VerticalOnly ? 0f : routeMetres, from, target, plan, profile.Rates.DescentShare);
        }

        /// <summary>Why the aim no longer applies (the preview is cleared), or null.</summary>
        private static string Invalidated()
        {
            AimState state = aim;
            if (!FlightInput.InOrdinaryPlay()) return "flight order cancelled: the game left ordinary play";
            if (state.Unit == null || state.Unit.Destroyed) return "flight order cancelled: the character is gone";
            if (!FlightApi.IsHeldAirborne(state.Unit)) return "flight order cancelled: the character is not airborne";
            if (SelectionKey() != state.Selection || !ReferenceEquals((state.Pad ? DestinationFlyer() : MouseFlyer()), state.Unit)) return "flight order cancelled: the selection changed";
            if (FlightInput.CurrentCombatMode() != state.Mode) return "flight order cancelled: the combat mode changed";
            if (!ReferenceEquals(CurrentTurn(), state.Turn)) return "flight order cancelled: the turn changed";
            // During the Fly spell's descent the aim is not cancelled for the lost source it follows from: it stays, and its
            // quote refuses it with the descent's reason, before any other (stage C, Codex R1-F2).
            if (!FlyDescent.Descending(state.Unit) && FlightSourceRegistry.ActiveSource(state.Unit) == null) return "flight order cancelled: " + FlightController.SourceEndedDuring;
            return null;
        }

        // An order still being carried out: its native move (segment by segment) and what follows it, the height change on
        // arrival, or the height following the flight itself (Diagonal). Bound to the flight and the turn it was ordered on.
        private sealed class PendingLeg
        {
            public UnitEntityData Unit;
            public FormationSlot Slot;
            public UnitMoveTo Move;
            public WalkTrace Exploration;

            /// <summary>A combined order's height along its route (Sprint 08), or null: none, or a newer height command ended it.</summary>
            public Trajectory Glide => Travel?.ControlsHeight == true ? Travel : null;

            public Trajectory Travel;
            public Trajectory TrackedTravel => Charge != null ? Travel : Glide;

            /// <summary>A combined order's extra charged as it is earned in turn-based combat (Sprint 08), or null.</summary>
            public ProgressCharge Charge;

            /// <summary>The order's turn's movement time when last read (the walk's own ticks are its increases).</summary>
            public float? GlideTimeMoved;

            /// <summary>The turn's movement left (seconds) and the speed when the order was approved: what the turn was actually charged.</summary>
            public float GlideRemainingAtApproval, GlideSpeedAtApproval;

            /// <summary>The turn's movement left at the last walk observation (seconds), and Flight's own charges since (metres).</summary>
            public float? GlideRemainingLast;
            public float GlideOwnSpentSince;

            /// <summary>The order arrived and its final charge was made (nothing more is owed at its end).</summary>
            public bool GlideArrived;

            /// <summary>The leg ended by arriving at its point (not stopped, replaced or released).</summary>
            public bool Arrived;

            /// <summary>Its move had finished at its last point when another command was run for the unit (an arrival).</summary>
            public bool ReachedBeforeOther;

            /// <summary>How close to its last point the move must end to have arrived (the move's own approach radius; wider
            /// before a planned landing). Sprint 22 (Codex R1-F6): 0.15 m until then, which abandoned moves the game ended at
            /// 0.15-0.26 m on crowded slots.</summary>
            public float ArrivalRadius = Trajectory.NativeArrivalMetres;

            /// <summary>Codex R2-F1 (S22): the radius this tick's end is judged by: the move's own approach radius only when the game
            /// itself finished the move without failing it; the 0.15 m radius for the still-frame fallback and a failed move.</summary>
            public float AcceptRadius = Trajectory.ArrivalRadiusMetres;

            /// <summary>The speed a real-time leg is held to (its route paced to its price), while it lasts; null when unpaced.</summary>
            public float? PacedSpeed;
            public float? PriorSpeedOverride;

            /// <summary>A stage of a planned course: its arrival says nothing (the course speaks at its end).</summary>
            public bool Quiet;

            public bool GlideSettled;
            public bool WalkClosedAtInterrupt;

            /// <summary>
            /// The height is held where it is while a press on the Wings action lasts: progress is still recorded, but no
            /// height is written or charged on any path (each frame, a piece's end, the arrival); the release continues from
            /// the height held (<see cref="Trajectory.Rebase"/>).
            /// </summary>
            public bool GlideHeld;

            /// <summary>The action whose press holds the height ("the Wings action", "the Fly command"), named on arrival.</summary>
            public string GlideHolder;

            /// <summary>Where the flyer stood when it was first seen unable to move (a block), or null: shifts during the block are excluded.</summary>
            public Vector3? BlockedAt;

            /// <summary>Where the flyer stood on the last frame it was seen unable to move: the first resumed step counts from there.</summary>
            public Vector3 LastBlockedAt;
            public float? ReleaseStepMetres;
            public int NativeStepWrites;

            /// <summary>Whether its movement agent was moving at the last frame the order was followed (a block's entry step is its own only then).</summary>
            public bool WasAgentMoving;

            /// <summary>The largest difference between the trajectory's altitude and the owned altitude seen, and the arrival's correction.</summary>
            public float GlideWorstError;
            public float? GlideFinalCorrection;
            public List<Vector3> Route;
            public Vector3 Destination;
            public float Target;
            public long FlightSerial;
            public object Turn;
            public int StillFrames;
            public Vector3 WatchFrom;
            public float WatchUntil;
            public bool Started;
            public int Reruns;
            public bool Segmented;
            public int SegmentIndex = 1;
            public CombatMode Mode;
            public int ModeWaits;
            public string Sequence = "MoveOnly";

            /// <summary>Why the order is no longer the player's current instruction ("stopped", "replaced by a newer order"), or null.</summary>
            public string Cancelled;

            /// <summary>A height command was given to the character since the order (its height following then ends).</summary>
            public bool HeightInstructed;

            /// <summary>
            /// The maneuverability pilot's cost the order was approved at (Sprint 07), or null: its bends are charged as
            /// each is reached (<see cref="ChargeBends"/>), each once.
            /// </summary>
            public ManeuverCost Pilot;

            /// <summary>How many of <see cref="Pilot"/>'s bends have been charged.</summary>
            public int BendsCharged;

            /// <summary>How many of <see cref="Pilot"/>'s reached turns have been recorded in the bend history.</summary>
            public int TurnsReached;

            /// <summary>Where the order's move began (its start charges wait until the flyer has left it).</summary>
            public Vector3 StartFrom;

            /// <summary>The charges at the route's start were made (the flyer started moving).</summary>
            public bool StartCharged;

            /// <summary>The order's turn's movement time when the order was given (its own movement is the growth since).</summary>
            public float StartTimeMoved;
        }

        // Evidence that the order's own move began (owner review of candidate 2): still this flight, still the turn the order
        // was given in, and the engine's own movement time for that turn has grown since (a displacement alone, a knockback
        // or another turn's movement, is not the order starting).
        private static bool OwnMovementSinceStart(PendingLeg pending)
        {
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            return turn != null && ReferenceEquals(turn, pending.Turn) && turn.Unit == pending.Unit && FlightApi.FlightSerialOf(pending.Unit) == pending.FlightSerial
                && turn.TimeMoved > pending.StartTimeMoved + 0.01f;
        }

        /// <summary>Whether the command is the move of one of Flight's own orders, or any move Flight issued and has not seen finish.</summary>
        internal static bool IsOwnMove(UnitCommand command) => command != null && (legs.Values.Any(l => ReferenceEquals(l.Move, command)) || (command is UnitMoveTo move && issued.Contains(move)));

        /// <summary>Aimed orders not carried out because their Fly check failed or could not be made, since load.</summary>
        public static int PilotOrdersFailed { get; private set; }

        /// <summary>Turn charges made for bends since load, and the metres charged (diagnostics for native tests).</summary>
        public static int BendCharges { get; private set; }

        public static float BendChargedMetres { get; private set; }

        /// <summary>
        /// Charges the pilot's bends at route points up to <paramref name="reachedVertex"/> not charged yet (5 ft, or 10 ft
        /// for a reversal), from the turn's movement. Returns why the order cannot go on (not enough movement left for a
        /// bend: the order ends where the flyer stands), or null.
        /// </summary>
        private static string ChargeBends(PendingLeg pending, int reachedVertex)
        {
            if (pending.Pilot == null) return null;
            var budget = new TurnBudget();
            string id = pending.Unit.UniqueId;
            while (pending.BendsCharged < pending.Pilot.Bends.Count && pending.Pilot.Bends[pending.BendsCharged].Vertex <= reachedVertex)
            {
                RouteBend bend = pending.Pilot.Bends[pending.BendsCharged];
                if (!budget.IsActing(id)) return "the turn ended before the turn at " + FlightPanelText.Feet(bend.AlongMetres);
                float speed = budget.SpeedMetresPerSecond(id);
                float left = Math.Max(0f, budget.RemainingSeconds(id)) * speed;
                if (!(speed > 0f) || left + AimApproval.CostRounding < bend.FeeMetres)
                    return "not enough movement left for the turn (" + FlightPanelText.Feet(bend.FeeMetres) + " needed, " + FlightPanelText.Feet(left) + " left)";
                budget.Spend(id, bend.FeeMetres / speed);
                pending.GlideOwnSpentSince += bend.FeeMetres;
                // Flight's own charge, not the walk's: it is no walk tick (TimeMoved does not grow), so a continuous order's
                // extra is never reduced by it (ProgressCharge).
                pending.BendsCharged++;
                BendCharges++;
                BendChargedMetres += bend.FeeMetres;
                Main.Log("Pilot: " + pending.Unit.CharacterName + " turned " + bend.Degrees.ToString("0") + " degrees (" + bend.Kind + ") and spent " + FlightPanelText.Feet(bend.FeeMetres) + ".");
            }

            // The turns now made: the bend history follows them (the next order continues the bend within 5 ft of here).
            while (pending.TurnsReached < pending.Pilot.Reached.Count && pending.Pilot.Reached[pending.TurnsReached].Vertex <= reachedVertex)
            {
                FlightTravel.TurnReached(pending.Unit, pending.Pilot.Reached[pending.TurnsReached]);
                pending.TurnsReached++;
            }

            return null;
        }

        /// <summary>The route search's state (diagnostics): request number, waiting, the pending path's pipeline state and error.</summary>
        public static string RouteState
        {
            get
            {
                AimState state = aim;
                if (state == null) return null;
                Path p = state.Pending;
                return "request=" + state.RouteRequest + " waiting=" + state.Waiting + " problem=" + (state.RouteProblem ?? "none")
                    + (p == null ? " pending=none" : " pending=" + p.CompleteState + " error=" + p.error + " log=" + (p.errorLog ?? ""))
                    + " callbacks=" + routeCallbacks + " discarded=" + routeCallbacksDiscarded + " | " + (LastTerminalCheck ?? "no search judged");
            }
        }

        private static int routeCallbacks, routeCallbacksDiscarded;

        private static UnitMoveTo lastMove;
        private static UnitEntityData lastMoveUnit;
        private static Vector3 lastMoveStart;

        /// <summary>The last move Flight ordered (diagnostics): finished, result, the unit moving, distance moved and left.</summary>
        public static string LastMoveState
        {
            get
            {
                if (lastMove == null || lastMoveUnit == null) return null;
                bool moving = lastMoveUnit.View?.MovementAgent != null && lastMoveUnit.View.MovementAgent.IsReallyMoving;
                return "finished=" + lastMove.IsFinished + " result=" + lastMove.Result + " started=" + lastMove.IsStarted + " canStart=" + lastMove.CanStart
                    + " running=" + lastMove.IsRunning + " equip=" + lastMove.NeedEquipWeapons + " hands=" + lastMove.DontWaitForHands
                    + " byPlayer=" + lastMove.CreatedByPlayer + " moving=" + moving
                    + " moved=" + (lastMoveUnit.Position - lastMoveStart).To2D().magnitude.ToString("0.00")
                    + " left=" + (lastMoveUnit.Position - lastMove.Target).To2D().magnitude.ToString("0.00")
                    + " current=" + (lastMoveUnit.Commands.Raw.FirstOrDefault(c => c != null)?.GetType().Name ?? "none");
            }
        }

        /// <summary>The pending leg's last observed state (diagnostics).</summary>
        public static string LegState { get; private set; }

        // The later legs still to be made, by unit: one flyer's order never blocks another's.
        private static readonly Dictionary<string, PendingLeg> legs = new Dictionary<string, PendingLeg>(StringComparer.Ordinal);

        /// <summary>Sprint 22 (the lab): the formation slot the unit's order holds (its ground point), or null without one.</summary>
        internal static Vector3? LegSlotOf(UnitEntityData unit) =>
            unit != null && legs.TryGetValue(unit.UniqueId, out PendingLeg leg) && leg.Slot != null ? leg.Slot.Ground : (Vector3?)null;

        /// <summary>Whether the given move command is Flight's own leg command for the unit (its pending order's native move).</summary>
        internal static bool IsOwnLegMove(UnitEntityData unit, UnitMoveTo move) =>
            unit != null && move != null && legs.TryGetValue(unit.UniqueId, out PendingLeg leg) && ReferenceEquals(leg.Move, move);

        /// <summary>Two-point segments ordered since load (turn-based routes are walked in them).</summary>
        public static int SegmentsIssued { get; private set; }

        private static void CancelOrder(AimState state, AimQuote quote, string changed)
        {
            UnitEntityData unit = state.Unit;
            HeightSupersessions++;
            LastOrder = unit.CharacterName + "|" + quote.Sequence + "|flight order cancelled: " + changed + ".";
            Clear("flight order cancelled: " + changed);
        }

        private static void RefuseOrder(AimState state, AimQuote quote, string changed)
        {
            UnitEntityData unit = state.Unit;
            // The review is settled before this effect (AimConfirmation's refusal, round 12).
            OrdersRefused++;
            string reason = changed ?? (!quote.Allowed ? quote.Refusal : !Replaceable(unit) ? AimPlan.Busy : "the game left ordinary play");
            string refused = unit.CharacterName + ": cannot fly there: " + reason + ".";
            // A refusal that this turn's failed maneuver causes is explained once in the combat log, never rolled again.
            if (changed == null && !quote.Allowed && quote.Refusal != null && quote.Refusal.StartsWith("a failed ", StringComparison.Ordinal))
                FlightCombatLog.ExplainOnce(unit, CurrentTurn(), quote.Refusal);
            LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + refused;
            FlightInput.ShowMessage(refused);
            Draw(); // the preview stays, so a valid plan can follow at once
        }

        // The order's one Fly check, at its commitment, against its highest DC: on a failure the order is not carried out
        // (the flyer stays as it was, nothing is charged) and its maneuvers cannot be tried again this turn.
        private static bool RollOrder(AimState state, AimQuote quote)
        {
            UnitEntityData unit = state.Unit;
            // Rolled with the revalidated quote's own modifier: the decision the click approved (owner review of S07).
            FlyCheckResult? check = FlightPilot.RollOrder(unit, quote.Pilot, quote.PilotModifier, "flight order", out string cannot);
            if (check == null || !check.Value.Success)
            {
                Clear(null);
                OrdersRefused++;
                PilotOrdersFailed++;
                string failed = unit.CharacterName + ": " + (check == null ? "cannot fly there: " + cannot + "." : FlightPilot.LastCheck.Substring(unit.CharacterName.Length + 2));
                LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + failed;
                if (check == null) FlightInput.ShowMessage(failed);
                // A rolled failure is a decision consumed: the press of Ctrl it was made under stays Flight's until it
                // is released, so a second click under it neither reaches the game nor starts a new aim.
                if (check != null) heldAfterConfirm = lastModifier && !state.CtrlReleasedSinceClick && PointerModeDefault();
                return false;
            }
            return true;
        }

        private static void DispatchOrder(AimState state, AimQuote quote, float? from, Vector2 pointer)
        {
            UnitEntityData unit = state.Unit;
            List<Vector3> route = state.Route == null ? null : new List<Vector3>(state.Route);
            Vector3 destination = state.Ground;
            // A passage lowers the order to the height its quote was approved at (owner item 9).
            float target = quote.Passage != null ? quote.ToHeight : state.Target;
            // A new order replaces a course under way (Pro review R26): recorded as the course's end.
            if (stagedRuns.TryGetValue(unit.UniqueId, out StagedRun replaced))
            {
                stagedRuns.Remove(unit.UniqueId);
                CoursesDropped++;
                if (replaced.Plan.Lands) LandWalksDropped++;
                LandWalkStage = "dropped: a newer order replaced the rest of the course";
            }
            if (quote.Sequence != AimSequence.VerticalOnly) RetireCourse(unit);
            quotedRemainingSeconds = new TurnBudget().RemainingSeconds(unit.UniqueId);
            Clear(null);
            // The bend history is not touched by accepting an order (owner review of S07): it changes as the flyer reaches
            // each turn of the route (ChargeBends), and the distance since the last turn grows with the flight itself, so an
            // order stopped before its first turn leaves the earlier bend to be continued.
            string outcome;
            if (quote.Staged && state.Course != null)
            {
                // A planned course: its stages run one after another under this approval (see TickStaged).
                var run = new StagedRun
                {
                    Unit = unit, Plan = state.Course, Pieces = state.CoursePieces, Quotes = state.CourseQuotes, Turn = CurrentTurn(),
                    Mode = FlightInput.CurrentCombatMode(), Flight = FlightApi.FlightSerialOf(unit),
                };
                string refused = NextStage(run);
                if (refused != null)
                {
                    OrdersRefused++;
                    LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + refused;
                    FlightInput.ShowMessage(unit.CharacterName + ": " + refused + ".");
                    return;
                }
                stagedRuns[unit.UniqueId] = run;
                target = quote.ToHeight;
                outcome = "following the planned course.";
            }
            else switch (quote.Sequence)
            {
                case AimSequence.VerticalOnly:
                    ControlResult rise = OwnExecuteTo(unit, target, from);
                    outcome = FlightInput.Describe(rise);
                    if (!rise.Accepted)
                    {
                        OrdersRefused++;
                        LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + outcome;
                        FlightInput.ShowMessage(unit.CharacterName + ": " + outcome);
                        return;
                    }
                    break;
                default:
                    LaunchCourse(unit, route, destination, target, from.Value, quote, null);
                    outcome = quote.Sequence == AimSequence.Diagonal
                        ? (target > from.Value ? "climbing" : "descending") + " to " + target.ToString("0.00") + " m on the way." : "moving.";
                    break;
            }

            OrdersCommitted++;
            // The lab (Codex round 4, R2-F7): the committed order's own terms, read here and not from the preview (which the
            // commit clears), with the frame.
            // Codex R2 (R1-F9): with the unit, the commit's serial, the speed the order was approved at (the quote's turn speed,
            // which its charge uses) and the move it launched, so the lab binds Q4 to this order and no live reading.
            LastCommitted = "cost=" + quote.CostMetres.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)
                + "|dc=" + (quote.Pilot?.CheckDc?.ToString() ?? "none") + "|frame=" + Time.frameCount
                + "|unit=" + unit.UniqueId + "|serial=" + OrdersCommitted
                + "|speed=" + quotedSpeed.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)
                + "|move=" + CommandId(legs.TryGetValue(unit.UniqueId, out PendingLeg launched) ? launched.Move : unit.Commands.Move);
            NoteHandoff(unit, "commit " + LastCommitted);
            if (quote.Passage != null)
            {
                FlightCombatLog.Write(quote.Passage);
                outcome += " " + quote.Passage;
            }
            if (state.Destination != null && !state.Pad)
            {
                // Keep the confirmation alone until the player actually aims again.
                waitForIntent = waitAfterOrder = true;
                waitTurn = CurrentTurn();
                recoveryPointer = pointer;
            }
            // The click was Flight's and was acted on: the press of Ctrl it was made with, if it has been down ever since,
            // is Flight's until it is released. A click confirmed after Ctrl came up holds nothing, and neither does a
            // Ctrl pressed anew while the route was checked (that press was never admitted as a gesture).
            heldAfterConfirm = lastModifier && !state.CtrlReleasedSinceClick && PointerModeDefault();
            LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + outcome;
            FlightInput.ShowMessage(unit.CharacterName + ": " + FlightPilot.WithCheck(unit, outcome));
            // The confirmation: the order's destination stays marked at its aerial endpoint (never only on the ground)
            // while the order is carried out. An order that went no further than a refused first leg confirms nothing.
            if (legs.ContainsKey(unit.UniqueId) || vertical.ContainsKey(unit.UniqueId) || stagedRuns.ContainsKey(unit.UniqueId))
                ShowOrderMarker(unit, destination, target, true);
        }

        private static void LaunchCourse(UnitEntityData unit, List<Vector3> route, Vector3 destination, float target, float from,
            AimQuote quote, FormationSlot slot)
        {
            var flight = NewLeg(unit, route, destination, target);
            flight.Slot = slot;
            flight.Pilot = quote.Pilot;
            flight.WatchFrom = unit.Position;
            flight.WatchUntil = Time.realtimeSinceStartup + 0.3f;
            flight.Sequence = quote.Sequence.ToString();
            // In real-time combat the route is one native move: between pieces the party AI would take the idle flyer for an
            // attack of its own and replace the order (owner item 7).
            flight.Segmented = route != null && route.Count >= 2
                && (FlightInput.CurrentCombatMode() != CombatMode.RealTime || route.Count == 2 || quote.Sequence == AimSequence.Diagonal);
            if (quote.Sequence == AimSequence.Diagonal)
            {
                if (quote.Charged)
                {
                    flight.Charge = new ProgressCharge(quote.CostMetres - (quote.Pilot?.TurnFeeMetres ?? 0f), quote.RouteMetres, quotedSpeed);
                    flight.GlideTimeMoved = Game.Instance?.TurnBasedCombatController?.CurrentTurn?.TimeMoved;
                    flight.GlideRemainingLast = Game.Instance?.TurnBasedCombatController?.CurrentTurn?.GetRemainingTime();
                    flight.GlideRemainingAtApproval = quotedRemainingSeconds;
                    flight.GlideSpeedAtApproval = quotedSpeed;
                }
                flight.Travel = new Trajectory(Points(route ?? new List<Vector3> { unit.Position, destination }), from, target,
                    quote.ReachByMetres ?? float.PositiveInfinity);
                flight.Glide.Observe(1, unit.Position.x, unit.Position.z, false);
            }
            LastCommittedRoute = route?.ToArray();
            if (legs.TryGetValue(unit.UniqueId, out PendingLeg previous)) ReleasePace(previous);
            legs[unit.UniqueId] = flight;
            // Real time pays the order's height and turns in game time (Pro review R11): its route is flown at the fraction
            // of the flyer's speed that makes it take its turn-based price's time.
            float? pace = FlightInput.CurrentCombatMode() == CombatMode.RealTime ? RealTimePace.Fraction(quote.RouteMetres, quote.PriceMetres) : null;
            var agent = unit.View?.AgentASP;
            if (pace.HasValue && agent != null)
            {
                // Paced even where the agent already carries a speed override (in real-time combat it can): the lower of the
                // two, the earlier given back when the leg ends (probe 20261224T030309Z: no order was ever paced).
                flight.PriorSpeedOverride = agent.MaxSpeedOverride;
                flight.PacedSpeed = Math.Min(agent.MaxSpeedOverride ?? unit.CurrentSpeedMps, unit.CurrentSpeedMps * pace.Value);
                agent.MaxSpeedOverride = flight.PacedSpeed;
                RealTimePaced++;
                LastPace = quote.RouteMetres.ToString("0.00") + " m priced " + quote.PriceMetres.ToString("0.00") + " m: " + pace.Value.ToString("0.000") + " of the speed"
                    + (flight.PriorSpeedOverride.HasValue ? " (an override of " + flight.PriorSpeedOverride.Value.ToString("0.00") + " m/s was set)" : "");
                Main.Log("Flight aim: real-time pace " + LastPace);
            }
            flight.Move = IssueMove(flight);
        }

        private static PendingLeg NewLeg(UnitEntityData unit, List<Vector3> route, Vector3 destination, float target)
        {
            RememberCommands(unit); // the order belongs to the command list the character has now (see ownCommands)
            return new PendingLeg
            {
                Unit = unit, Route = route, Destination = destination, Target = target,
                FlightSerial = FlightApi.FlightSerialOf(unit), Turn = CurrentTurn(), Mode = FlightInput.CurrentCombatMode(),
                StartFrom = unit.Position,
                // Out of combat and in real-time combat there is no turn clock: the walk is traced (owner item 7).
                Exploration = FlightInput.CurrentCombatMode() != CombatMode.TurnBased
                    ? new WalkTrace(unit.Position.x, unit.Position.z) : null,
                StartTimeMoved = (Game.Instance?.TurnBasedCombatController?.CurrentTurn)?.TimeMoved ?? 0f,
            };
        }

        // The route is walked as two-point forced segments, from the unit to each next waypoint in turn. In turn-based
        // combat it is the only shape a move has been seen to start in (the harness's walks), while Flight's multi-point
        // orders stayed queued (runs 20261209T013856Z-022323Z). Out of combat routes are walked the same way, so one mechanism
        // carries every order and each piece of it is tracked (flown both ways around a natural gap in the navmesh in run
        // 20261209T140241Z). Each segment is charged natively in turn-based combat; together they are the route.
        private static UnitMoveTo SegmentCommand(PendingLeg leg, Vector3 waypoint)
        {
            var unit = leg.Unit;
            var move = new UnitMoveTo(waypoint, Trajectory.NativeArrivalMetres)
            {
                ShowTargetMarker = false, CreatedByPlayer = true,
                ForcedPath = new ForcedPath(new List<Vector3> { unit.Position, waypoint })
            };
            leg.Slot?.Apply(move, leg.SegmentIndex == 1, leg.SegmentIndex == leg.Route.Count - 1);
            LastSubmittedPath = new[] { unit.Position, waypoint };
            SegmentsIssued++;
            RunOwn(unit, move);
            return move;
        }

        // Every move Flight ordered that has not finished (cancelled at disable or unload).
        private static readonly List<UnitMoveTo> issued = new List<UnitMoveTo>();

        // Runs one of Flight's own moves: known as Flight's before the game sees it, so it never counts as "something else".
        private static void RunOwn(UnitEntityData unit, UnitMoveTo move)
        {
            issued.Add(move);
            lastMove = move;
            lastMoveUnit = unit;
            lastMoveStart = unit.Position;
            issuing++;
            try { unit.Commands.Run(move); }
            finally { issuing--; }
        }

        /// <summary>Orders the leg's current move: its next segment in turn-based combat, else the whole forced route.</summary>
        private static UnitMoveTo IssueMove(PendingLeg pending)
        {
            if (pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count)
                return SegmentCommand(pending, pending.Route[pending.SegmentIndex]);
            return MoveCommand(pending.Unit, pending.Route, pending.Destination);
        }

        // The native move order on the previewed route: the game moves the unit along it at its carrier height and, in
        // turn-based combat, charges the distance walked.
        private static UnitMoveTo MoveCommand(UnitEntityData unit, List<Vector3> route, Vector3 destination)
        {
            // The player's order, as each piece of a segmented route is: the party AI never takes it for an idle character.
            var move = new UnitMoveTo(destination, Trajectory.NativeArrivalMetres) { ShowTargetMarker = false, CreatedByPlayer = true };
            if (route != null && route.Count >= 2)
            {
                // The forced path starts where the unit is (its airborne position over the route's first point) and runs
                // through the route's points on the navmesh, as the game's own two-point turn-based walks do.
                var forced = new List<Vector3> { unit.Position };
                for (int i = 1; i < route.Count; i++) forced.Add(route[i]);
                move.ForcedPath = new ForcedPath(forced);
                LastSubmittedPath = forced.ToArray();
            }

            LastCommittedRoute = route?.ToArray();
            RunOwn(unit, move);
            return move;
        }

        private static void TickPendingLegs()
        {
            if (legs.Count == 0) return;
            foreach (KeyValuePair<string, PendingLeg> entry in legs.ToList())
            {
                bool keep;
                try
                {
                    keep = TickLeg(entry.Value);
                }
                catch (Exception exception)
                {
                    keep = false; // a leg that fails is dropped: nothing more of its order is dispatched
                    Main.Log("Flight aim: a pending leg failed: " + exception.Message);
                }

                if (keep) continue;
                Abandon(entry.Value);
                if (legs.TryGetValue(entry.Key, out PendingLeg current) && ReferenceEquals(current, entry.Value)) legs.Remove(entry.Key);
            }
        }

        /// <summary>Rechecks of a running move's remaining route that refused since load, and the last one (R44; the lab).</summary>
        public static int RecheckRefusals { get; private set; }

        public static string LastRecheckRefusal { get; private set; }

        internal static string CheckRemaining(UnitFlightBody body, List<Vector3> path, int first)
        {
            float current = body.NativeHeight;
            bool ownLeg = legs.TryGetValue(body.Id, out PendingLeg leg) && leg.Travel != null
                && ReferenceEquals(leg.Unit, body.Unit) && FlightApi.Controller.Find(body.Id)?.Serial == leg.FlightSerial;
            string why = ownLeg
                ? FloorProbe.Route(body, current, current, path, first, leg.Travel, leg.Segmented ? leg.SegmentIndex : leg.Travel.PointCount - 1, leg.GlideHeld)
                : FloorProbe.Route(body, current, current, path, first);
            if (why != null)
            {
                RecheckRefusals++;
                LastRecheckRefusal = (ownLeg ? "Flight's leg" : "a native move") + " at " + current.ToString("0.000") + " m: " + FloorProbe.LastRefusal
                    + " (" + FloorProbe.LastSweepStations + " stations, " + FloorProbe.LastSweepFine + " beside a step)";
            }
            return why;
        }

        internal static void FloorStop(UnitEntityData unit, string why)
        {
            if (legs.TryGetValue(unit.UniqueId, out PendingLeg pending))
            {
                legs.Remove(unit.UniqueId);
                Abandon(pending);
                Report(unit, pending.Sequence, why + ". " + Rest(pending) + ".");
            }
            else
            {
                unit.Commands.InterruptMove();
                // Sprint 19: the party AI's re-issued ability meets the same stop every few frames in real time; the notice is
                // shown once per display time (Core RepeatNotice), the stop applies every time.
                string text = unit.CharacterName + ": " + why + ".";
                lastFloorStops.TryGetValue(unit.UniqueId, out KeyValuePair<string, float> last);
                // Codex R2-F3: only while that same notice is still the one showing; after another message replaced it, a new
                // order meeting the same stop is told again.
                if (FlightInput.CurrentMessage != text || RepeatNotice.Show(last.Key, last.Value, text, Time.realtimeSinceStartup, FloorStopNoticeSeconds))
                {
                    FlightInput.ShowMessage(text);
                    lastFloorStops[unit.UniqueId] = new KeyValuePair<string, float>(text, Time.realtimeSinceStartup);
                }
                else FloorStopNoticesRepeated++;
            }

            if (orderMarker?.Unit == unit) ClearOrderMarker(why);
        }

        // The last floor stop notice shown for each character and when (real seconds).
        private static readonly Dictionary<string, KeyValuePair<string, float>> lastFloorStops = new Dictionary<string, KeyValuePair<string, float>>(StringComparer.Ordinal);

        // The display time of a notice (FlightInput's message time).
        private const float FloorStopNoticeSeconds = 4f;

        /// <summary>Floor stop notices not repeated because the same one was showing for the same character (the lab).</summary>
        internal static int FloorStopNoticesRepeated { get; private set; }

        // An order that is over supervises nothing, so nothing of it may still be running: its own native move, if not
        // finished, is stopped with it. This holds however the order ended (something else asked of the character, the
        // game leaving ordinary play, a changed flight or turn, a failure, or its ordinary completion with a move the
        // game never reported finished): the move never goes on, or resumes, after Flight has said the order ended.
        /// <summary>Real-time orders paced to their price since load, and the latest pace (the lab).</summary>
        public static int RealTimePaced { get; private set; }

        public static string LastPace { get; private set; }

        // The leg's pace is the agent's only while the leg lasts (and only if nothing else set its own since).
        private static void ReleasePace(PendingLeg pending)
        {
            if (pending?.PacedSpeed == null) return;
            var agent = pending.Unit?.View?.AgentASP;
            if (agent != null && agent.MaxSpeedOverride.HasValue && Math.Abs(agent.MaxSpeedOverride.Value - pending.PacedSpeed.Value) < 1e-4f)
                agent.MaxSpeedOverride = pending.PriorSpeedOverride;
            pending.PacedSpeed = null;
        }

        /// <summary>How the latest legs ended (the lab; R38): frame, character, arrived, metres from the move's target, the move's state, why cancelled, and the caller.</summary>
        internal static readonly List<string> LegEnds = new List<string>();

        // The leg's end with Flight's own frames named too (Caller skips them; R38 needs which of Flight's paths ended a leg).
        private static string OwnCaller()
        {
            try
            {
                var names = new List<string>();
                foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace(3, false).GetFrames() ?? new System.Diagnostics.StackFrame[0])
                {
                    MethodBase method = frame.GetMethod();
                    Type type = method?.DeclaringType;
                    if (type == null || (type.Namespace ?? "").StartsWith("Harmony")) continue;
                    names.Add(type.Name + "." + method.Name);
                    if (names.Count == 5) break;
                }
                return string.Join(" < ", names.ToArray());
            }
            catch (Exception) { return "?"; }
        }

        private static void NoteLegEnd(PendingLeg pending)
        {
            try
            {
                UnitEntityData unit = pending?.Unit;
                if (unit == null) return;
                UnitMoveTo move = pending.Move;
                string left = move == null ? "no move" : (unit.Position - move.Target).To2D().magnitude.ToString("0.00") + " m from the move's target";
                string state = move == null ? "" : move.IsFinished ? "finished " + move.Result : move.IsStarted ? "running" : "not started";
                LegEnds.Add(Time.frameCount + " " + unit.CharacterName + (pending.Arrived ? " arrived" : " not arrived") + ", " + left + ", " + state
                    + (pending.Cancelled != null ? ", cancelled: " + pending.Cancelled : "") + ", from " + OwnCaller());
                if (LegEnds.Count > 24) LegEnds.RemoveAt(0);
            }
            catch (Exception) { }
        }

        private static void Abandon(PendingLeg pending)
        {
            NoteLegEnd(pending);
            ReleasePace(pending);
            SettleGlide(pending);
            try
            {
                if (pending?.Move != null && !pending.Move.IsFinished &&
                    (pending.Cancelled == null || ReferenceEquals(pending.Unit?.Commands?.Move, pending.Move)))
                {
                    pending.Move.Interrupt(false);
                    MovesStoppedWithTheirOrder++;
                }
            }
            catch (Exception exception)
            {
                Main.Log("Flight aim could not stop its move: " + exception.Message);
            }
        }

        /// <summary>Native moves of Flight's that were still unfinished when their order ended, and were stopped with it.</summary>
        public static int MovesStoppedWithTheirOrder { get; private set; }

        // What of the order is left undone when it ends early.
        private static string Rest(PendingLeg pending) =>
            pending.Sequence == "Diagonal" ? "the rest of the flight was not made (the height reached stands)"
            : "the rest of the move was not made";

        /// <summary>One frame of a later leg: false when the order is over (carried out, ended early or abandoned).</summary>
        private static bool TickLeg(PendingLeg pending)
        {
            // The order is the player's current instruction only until something else is asked of the character (the game's
            // Stop or Hold, any interruption, any command Flight did not issue): then nothing more of it is dispatched, at
            // any stage (the delayed move, a retry, the next segment, the height change on arrival), and its own move, if
            // still running (a queued command does not stop it), is stopped as the leg is dropped (Abandon).
            if (pending.Cancelled != null)
            {
                Report(pending.Unit, pending.Sequence, "the order was " + pending.Cancelled + "; " + Rest(pending) + ".");
                return false;
            }

            // Nothing is dispatched outside ordinary play (dialogue, a full-screen window, the menu, a cutscene): the order
            // ends with what was already done.
            if (!FlightInput.InOrdinaryPlay())
            {
                Report(pending.Unit, pending.Sequence, "the game left ordinary play; " + Rest(pending) + ".");
                return false;
            }

            bool sameFlight = pending.Unit != null && !pending.Unit.Destroyed && FlightApi.IsHeldAirborne(pending.Unit)
                && FlightApi.FlightSerialOf(pending.Unit) == pending.FlightSerial && ReferenceEquals(CurrentTurn(), pending.Turn);
            // An order given out of combat ends when combat begins, before any turn is assigned (independent review: the
            // turns compared equal, both none, and the free flight went on under combat). A real-time order ends when the
            // game switches to turn-based combat (owner item 7); combat ending lets it finish.
            if (pending.Mode == CombatMode.OutOfCombat && FlightInput.CurrentCombatMode() != CombatMode.OutOfCombat)
            {
                Report(pending.Unit, pending.Sequence, "combat began; " + Rest(pending) + ".");
                return false;
            }
            if (pending.Mode == CombatMode.RealTime && FlightInput.CurrentCombatMode() == CombatMode.TurnBased)
            {
                Report(pending.Unit, pending.Sequence, "turn-based combat began; " + Rest(pending) + ".");
                return false;
            }

            if (!sameFlight)
            {
                Report(pending.Unit, pending.Sequence, "the flight or turn changed. " + Rest(pending) + ".");
                return false;
            }
            // A level route can pay for a turn and issue another leg too. Freeze its start
            // watchdog and the arrival path along with diagonal height and progress.
            if (GamePaused())
            {
                pending.StillFrames = 0;
                pending.WatchUntil = Time.realtimeSinceStartup + 0.3f;
                if (pending.TrackedTravel != null) NoteGlideState(pending);
                return true;
            }

            // A combined order's height follows the flight's own progress, every frame it is carried out (Sprint 08).
            string glideEnded = FollowGlide(pending, sameFlight);
            if (glideEnded != null)
            {
                if (pending.Move != null && !pending.Move.IsFinished) pending.Move.Interrupt(false);
                Report(pending.Unit, pending.Sequence, glideEnded + "; " + Rest(pending) + ".");
                return false;
            }

            if (!CanMove(pending)) return true;

            // The charges at the route's start (a turn against the incoming heading, an earlier bend settled) are made once
            // the flyer has actually started moving: a move that stays queued, is rejected or is cancelled before it begins
            // costs nothing (follow-up review). Not enough movement left for them ends the order where the flyer stands.
            if (pending.Pilot != null && !pending.StartCharged && pending.Unit != null && OwnMovementSinceStart(pending)
                && ((pending.Unit.Position - pending.StartFrom).To2D().magnitude >= 0.05f || pending.SegmentIndex > 1))
            {
                pending.StartCharged = true;
                int reachedBefore = pending.TurnsReached;
                string startRefusal = ChargeBends(pending, 0);
                // The turn at the start was made where the move began: the distance since it includes what was flown before
                // this frame noticed the move.
                if (startRefusal == null && pending.TurnsReached > reachedBefore && !pending.Pilot.Reached[pending.TurnsReached - 1].KeepsDistance)
                    FlightTravel.SinceTurnAlready(pending.Unit, (pending.Unit.Position - pending.StartFrom).To2D().magnitude);
                if (startRefusal != null)
                {
                    if (pending.Move != null && !pending.Move.IsFinished) pending.Move.Interrupt(false);
                    Report(pending.Unit, pending.Sequence, startRefusal + "; the order ended after the movement already made.");
                    return false;
                }
            }

            // In turn-based combat a move Flight ordered can stay queued without starting (runs 20261209T013856Z-021400Z),
            // while the same order run again over it starts (the harness's control walk): with no motion after 0.3 s it is
            // ordered again, without interrupting, at most twice.
            if (ReviewingWalk(pending.Unit))
            {
                pending.StillFrames = 0;
                pending.WatchUntil = Time.realtimeSinceStartup + .3f;
                return true;
            }
            if (sameFlight && pending.Move != null && !pending.Move.IsFinished && FlightInput.CurrentCombatMode() == CombatMode.TurnBased)
            {
                bool movedYet = (pending.Unit.Position - pending.WatchFrom).To2D().magnitude > 0.05f
                    || (pending.Unit.View?.MovementAgent != null && pending.Unit.View.MovementAgent.IsReallyMoving);
                if (movedYet) pending.Started = true;
                bool onlyOurs = pending.Unit.Commands.Raw.Where(c => c != null && !c.IsFinished).All(c => ReferenceEquals(c, pending.Move));
                // A paused game uses up no retry (review round 2): the watch starts again once it resumes.
                if (!pending.Started && pending.Reruns < 2 && Time.realtimeSinceStartup >= pending.WatchUntil && onlyOurs)
                {
                    // Ordered again, it is ordered from where the flyer stands. That may not be farther from the piece's
                    // end than where it was first ordered from (the approved length): a flyer moved away before its
                    // move began would walk, and be charged, more than was approved.
                    Vector3 pieceEnd = pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count ? pending.Route[pending.SegmentIndex] : pending.Destination;
                    if ((pieceEnd - pending.Unit.Position).To2D().magnitude > (pieceEnd - pending.WatchFrom).To2D().magnitude + AimApproval.CostRounding)
                    {
                        Report(pending.Unit, pending.Sequence, "the character was moved before its move began; "
                            + (pending.SegmentIndex <= 1 ? "the order was not carried out" : Rest(pending)) + ".");
                        return false;
                    }

                    pending.Reruns++;
                    pending.Move = IssueMove(pending);
                    pending.WatchUntil = Time.realtimeSinceStartup + 0.3f;
                    pending.StillFrames = 0;
                    return true;
                }

                if (!pending.Started && Time.realtimeSinceStartup < pending.WatchUntil + 0.3f) return true;
            }

            // The move is over when the game finishes the command, or when the unit has stood still for 10 frames after the
            // order (runs 20261209T000728Z and 002230Z: an airborne forced-path move that arrived within millimetres never
            // reported itself finished).
            UnitCommand.ResultType moveResult = pending.Move?.Result ?? UnitCommand.ResultType.Fail;
            Vector3 segmentEnd = pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count ? pending.Route[pending.SegmentIndex] : pending.Destination;
            float off = pending.Unit == null ? float.MaxValue : (pending.Unit.Position - segmentEnd).To2D().magnitude;
            bool moving = pending.Unit?.View?.MovementAgent != null && pending.Unit.View.MovementAgent.IsReallyMoving;
            // A paused game ages no order (independent review: an order given while paused expired after ten frames).
            pending.StillFrames = moving ? 0 : pending.StillFrames + 1;
            bool finished = pending.Move == null || pending.Move.IsFinished;
            // Codex R2-F1: the wider radius only for a move the game itself finished and did not fail (an Interrupt-coded arrival
            // qualifies: the game ends an airborne forced-path move that arrived that way); the still-frame fallback keeps 0.15 m.
            pending.AcceptRadius = pending.Move != null && pending.Move.IsFinished && moveResult != UnitCommand.ResultType.Fail
                ? Trajectory.NativeArrivalMetres : Trajectory.ArrivalRadiusMetres;
            LegState = "move finished=" + finished + " result=" + moveResult + " moving=" + moving + " still=" + pending.StillFrames + " off=" + off.ToString("0.000")
                + " segment=" + pending.SegmentIndex + "/" + ((pending.Route?.Count ?? 1) - 1);
            if (sameFlight && !finished && pending.StillFrames < 10) return true;
            // A segment that arrived (within the move's own approach radius, nothing else run since: Sprint 22, R1-F6) is followed by
            // the next one; the connector check below keeps a stop short of a corner from cutting across it.
            bool segmentReplaced = pending.Unit != null && pending.Unit.Commands.Raw.Any(c => c != null && !ReferenceEquals(c, pending.Move) && !c.IsFinished);
            if (sameFlight && pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count - 1 && off <= pending.AcceptRadius && !segmentReplaced)
            {
                // The next segment is ordered only in the mode the order was given in (the game can read as out of it just
                // after a move), and only if the straight connector from where the unit stands to the next waypoint stays on
                // the approved route (within 0.3 m), so a stop short of a corner never cuts across it.
                if (FlightInput.CurrentCombatMode() != pending.Mode)
                {
                    if (pending.ModeWaits++ < 60) return true;
                    Report(pending.Unit, pending.Sequence, "the turn-based mode did not return; the order ended after the movement already made.");
                    return false;
                }

                if (!ConnectorOnRoute(pending.Unit.Position, pending.Route[pending.SegmentIndex + 1], pending.Route))
                {
                    Report(pending.Unit, pending.Sequence, "the next leg would leave the approved route; the order ended after the movement already made.");
                    return false;
                }

                // The flyer has reached this route point: a bend there is charged now, and the order ends where the flyer
                // stands if the movement left does not cover it.
                // A route point reached without the order's own movement (a held move within reach of its first point) charges
                // nothing: the order ends there (follow-up review).
                if (pending.Pilot != null && !pending.StartCharged && !OwnMovementSinceStart(pending))
                {
                    Report(pending.Unit, pending.Sequence, "the move did not start; the order ended with nothing charged.");
                    return false;
                }

                if (pending.Pilot != null) pending.StartCharged = true;
                string bendRefusal = ChargeBends(pending, pending.SegmentIndex);
                if (bendRefusal != null)
                {
                    Report(pending.Unit, pending.Sequence, bendRefusal + "; the order ended after the movement already made.");
                    return false;
                }

                // The piece is flown: the trajectory's progress takes the move's last frame (its own movement: it arrived with
                // nothing else run). It is not brought to the corner beyond what was flown (independent review: that moved
                // the height while the flyer stood still); the next piece's own movement catches it up.
                // A last step that is not a plausible step of its own movement (a displacement) is recorded, not credited; while
                // a Wings press holds the height, nothing is written here (review of S08-B on DESKTOP: this path once wrote
                // past the hold).
                if (pending.TrackedTravel != null)
                {
                    Vector3 end = pending.Unit.Position;
                    ObserveLastStep(pending, pending.SegmentIndex, end);
                    // Codex R1-F6 (round 2): the corner credit by the same radius the end was accepted by (credit only widens the
                    // bounded final correction; no progress or walk is added).
                    pending.Travel.CornerReached(pending.SegmentIndex, pending.AcceptRadius, end.x, end.z);
                    // The height at a corner is charged like any other frame's (review round 2: it was written unpaid).
                    if (pending.Charge != null) ObserveGlideWalk(pending, true);
                    string glideRefusal = pending.GlideHeld || !pending.Travel.ControlsHeight ? null : ChargeAndWrite(pending, pending.Glide.Altitude);
                    if (glideRefusal != null)
                    {
                        Report(pending.Unit, pending.Sequence, glideRefusal + "; " + Rest(pending) + ".");
                        return false;
                    }
                }

                pending.ModeWaits = 0;
                pending.SegmentIndex++;
                pending.Started = false;
                pending.Reruns = 0;
                pending.StillFrames = 0;
                pending.WatchFrom = pending.Unit.Position;
                pending.WatchUntil = Time.realtimeSinceStartup + 0.3f;
                pending.Move = IssueMove(pending);
                return true;
            }

            // Arrived: the move ended within 0.15 m of its point (arrived moves ended 0.004-0.05 m away) with no other
            // command run for the unit. The result code cannot tell (runs 20261209T002854Z and 003049Z: the game ends an
            // airborne forced-path move that arrived 4 cm from its point with Interrupt). A stop or a newer order is not an
            // arrival wherever it happens: those ended the order above (Cancelled), before this point.
            bool replaced = !pending.ReachedBeforeOther && pending.Unit != null && pending.Unit.Commands.Raw.Any(c => c != null && !ReferenceEquals(c, pending.Move) && !c.IsFinished);
            // A planned landing's wider approach keeps its own radius; otherwise the end is judged by AcceptRadius (R2-F1).
            float finalRadius = pending.ArrivalRadius > Trajectory.NativeArrivalMetres ? pending.ArrivalRadius : Math.Min(pending.ArrivalRadius, pending.AcceptRadius);
            bool arrived = pending.Move != null && off <= finalRadius && !replaced;
            if (!arrived || !sameFlight)
            {
                if (pending.Move != null && !pending.Move.IsFinished) pending.Move.Interrupt(false); // no stale move stays queued
                Report(pending.Unit, pending.Sequence, "the move was interrupted; " + Rest(pending) + " (move " + moveResult + ", " + off.ToString("0.00") + " m from the point).");
                return false;
            }

            // Arrived at the route's end: the next order this turn starts from the route's last heading (of the simplified
            // course the bends were measured on). The bend history was kept up to date turn by turn on the way.
            if (pending.Route != null && pending.Route.Count >= 2)
            {
                bool hasHeading = PilotRules.FinalHeading(Points(pending.Route), out float hx, out float hz);
                FlightTravel.Arrived(pending.Unit, hx, hz, hasHeading);
            }

            // Just after a turn-based move ends the game can read as out of its turn-based mode for a moment (run
            // 20261209T042129Z: the climb was refused "needs the game's turn-based mode" with the turn still running): the
            // height change waits up to 60 frames for the mode the order was given in, on the same turn.
            if (pending.Mode == CombatMode.TurnBased && FlightInput.CurrentCombatMode() != CombatMode.TurnBased)
            {
                if (pending.ModeWaits++ < 60) return true;
                Report(pending.Unit, pending.Sequence, "the turn-based mode did not return; the height change was not made (the movement already made stands).");
                return false;
            }

            if (pending.Sequence == "Diagonal") return ArriveGlide(pending, off);

            // Level travel: arrived (a height key pressed on the way keeps its own message; the order's last word goes under it).
            pending.Arrived = true;
            if (pending.Quiet) return false;
            if (pending.HeightInstructed)
            {
                LastOrder = (pending.Unit?.CharacterName ?? "") + "|" + pending.Sequence + "|arrived.";
                FlightInput.AppendMessage((pending.Unit?.CharacterName ?? "Flight") + ": arrived.");
            }
            else
            {
                Report(pending.Unit, pending.Sequence, "arrived.");
            }

            return false;
        }

        /// <summary>
        /// Holds the height of the unit's combined order where it is, for a landing press on its own source, so that its
        /// release can match the press; returns that order (the press's binding), or null when there is none to hold.
        /// <paramref name="holder"/> names the pressed action, which the arrival reports if it comes while held.
        /// </summary>
        internal static object HoldGlide(UnitEntityData unit, string holder)
        {
            if (unit == null) return null;
            if (vertical.TryGetValue(unit.UniqueId, out var rise) && rise.Motion.Hold()) return rise;
            if (!legs.TryGetValue(unit.UniqueId, out PendingLeg pending) || pending.Glide == null || pending.GlideHeld) return null;
            SetGlideHold(unit, true);
            pending.GlideHolder = holder;
            return pending;
        }

        /// <summary>
        /// Releases the hold a press took on <paramref name="held"/>: only on that same order, still the unit's current one
        /// (Pro's W1 of Sprint 13: a stale release never rebases a newer order). A press abandoned without a click lets the
        /// flight go on (Sprint 08 review round 3).
        /// </summary>
        internal static void ReleaseGlide(UnitEntityData unit, object held)
        {
            if (unit == null || held == null) return;
            if (held is RiseOrDescent rise)
            {
                if (rise.Unit == unit) rise.Motion.Resume();
                return;
            }
            if (!legs.TryGetValue(unit.UniqueId, out PendingLeg pending) || !ReferenceEquals(pending, held)) return;
            SetGlideHold(unit, false);
        }

        private static void SetGlideHold(UnitEntityData unit, bool hold)
        {
            if (unit == null || !legs.TryGetValue(unit.UniqueId, out PendingLeg pending) || pending.Glide == null) return;
            // Released: the rest of the change is made over the rest of the route from the height actually held, never as a
            // jump to the height the distance flown meanwhile would have earned (review of S08-B on DESKTOP). The movement
            // already flown under the hold, up to this moment, is counted first, so the resumed climb starts where the flyer is
            // (review: the frame's unobserved travel was credited as climb after the release).
            if (pending.GlideHeld && !hold)
            {
                // Also while paused: observing credits the held travel and writes nothing (review of S08-B on DESKTOP: a release
                // during a pause used stale progress). A block's entry already counted its step.
                if (!pending.BlockedAt.HasValue)
                    ObserveLastStep(pending, pending.Segmented ? pending.SegmentIndex : Math.Max(1, pending.Glide.PointCount - 1), pending.Unit.Position);
                float heldAt = FlightApi.OwnedAltitude(unit) ?? pending.Glide.Altitude;
                // Under the pilot the resumed climb keeps the maneuver the order was approved as (owner amendment of
                // 2026-12-14, F2); without the pilot there is no maneuver check to keep.
                float? limit = pending.Pilot == null ? null
                    : PilotRules.ResumedClimbLimit(true, pending.Pilot.Climb, pending.Glide.TargetAltitude > heldAt);
                pending.Glide.Rebase(heldAt, limit);
            }

            pending.GlideHeld = hold;
            if (!hold) pending.GlideHolder = null;
        }

        /// <summary>Combined orders whose height following was ended by a newer height command, since load.</summary>
        public static int GlidesSuperseded { get; private set; }

        /// <summary>The last combined order's trajectory state (diagnostics): progress, fraction, altitudes, worst error, correction.</summary>
        public static string GlideState { get; private set; }

        // One frame of a combined order's height (Sprint 08): the progress the flyer's own move made since the last frame,
        // then the altitude for it. Only the order's own move, running and unfinished, on the same flight and turn, makes
        // progress; anything else (a pause, a queued or blocked command, a displacement) only records where the flyer is.
        // Returns why the order ends (the altitude could not be written), or null.
        private static string FollowGlide(PendingLeg pending, bool sameFlight)
        {
            Trajectory glide = pending.TrackedTravel;
            if (pending.Unit == null || glide == null) return null;

            // The order's own move is still running for it: not finished, and nothing else asked of the character (a newer
            // command, Stop or an interruption cancels the order through the command hooks before this frame's progress).
            // Native run 20261213T054303Z: the move's IsStarted and an otherwise empty command list did not hold while it
            // flew, and no progress was ever counted.
            // While the game is paused nothing moves: nothing is credited or written until it resumes (review of S08-B on
            // DESKTOP: the movement of the frame before the pause was written on the first paused frame).
            if (GamePaused())
            {
                NoteGlideState(pending);
                return null;
            }

            bool running = sameFlight && pending.Cancelled == null && pending.Move != null;
            bool agentMoving = pending.Unit.View?.MovementAgent != null && pending.Unit.View.MovementAgent.IsReallyMoving;
            // Independent review: a displacement while the move is held (a knockback) is not the flyer's own movement, so
            // its movement agent must be moving; and a move that finished between two polls keeps its last position for the
            // arrival or the piece's end, which count that last movement as its own. The engine must also let it move (review
            // of S08-B on DESKTOP: the agent still reports moving while the unit cannot move).
            bool canMove = CanMove(pending);
            bool own = running && canMove && !pending.Move.IsFinished && agentMoving;
            // Also held: a move that stopped, still unfinished, at its piece's end (the game reports some arrivals late;
            // review round 3), so the arrival counts its last movement.
            bool hold = running && canMove && (pending.Move.IsFinished || (!agentMoving && NearPieceEnd(pending)));
            // A finished move's last walk ticks are left for the arrival to take (review round 3: taking the baseline here
            // without crediting lost them).
            if (pending.Charge != null && !(running && pending.Move.IsFinished))
            {
                // In turn-based combat the walk's ticks are the order's only while its own move runs (another action's
                // movement is never absorbed), and the flyer's own movement is also the engine's: a moving frame whose
                // movement time has not grown yet is held and counted once it has.
                // Credited only while the order's own move is actually moving the flyer (review round 2: a queued move is not
                // walking, and another action's movement time must not count); the last ticks after it stops are taken at
                // the arrival or the order's end.
                // (Native run 20261213T092145Z: requiring the agent to be moving lost the walk's first ticks as it set off, and
                // the extra was charged against too short a walk; the move's own running state counts as well.)
                bool engineMoved = ObserveGlideWalk(pending, running && (agentMoving || pending.Move.IsRunning));
                if (own && !engineMoved)
                {
                    own = false;
                    hold = true;
                }
            }

            Vector3 at = pending.Unit.Position;
            int piece = pending.Segmented ? pending.SegmentIndex : Math.Max(1, glide.PointCount - 1);
            if (!canMove)
            {
                // Blocked: nothing is written while the unit cannot move. On the first blocked frame the step the move made
                // before the block took effect counts once, as its own, when its agent was moving on the frame before (a move
                // that finished just then included; a shove of a standing flyer is not); the position then is kept. Each
                // blocked frame's position is noted: on the release the net shift during the block is a displacement, and the
                // first resumed step counts from where the block left the flyer (review of S08-B on DESKTOP).
                if (!pending.BlockedAt.HasValue)
                {
                    // At the boundary only this frame's own travel can be the move's (a shove in the same frame is not).
                    if (running && pending.WasAgentMoving && glide.PlausibleStep(at.x, at.z, StepAllowanceMetres(pending, true))) glide.Observe(piece, at.x, at.z, true);
                    else glide.Displaced(at.x, at.z);
                    pending.BlockedAt = at;
                }

                pending.LastBlockedAt = at;
                pending.WasAgentMoving = false;
                NoteGlideState(pending);
                return null;
            }

            // The first frame after a block is a boundary too: a shift made after the last blocked poll and before this one
            // passes for the resumed command's step only within this frame's own travel (review of S08-B on DESKTOP).
            bool boundary = pending.BlockedAt.HasValue;
            if (boundary)
            {
                Vector3 blockedAt = pending.BlockedAt.Value, left = pending.LastBlockedAt;
                pending.BlockedAt = null;
                if ((left - blockedAt).To2D().magnitude > 0.001f) glide.Displaced(left.x, left.z);
            }

            // A position that is not one plausible step from where the flyer was at the last frame is a displacement (review of
            // S08-B on DESKTOP: a blocked flyer moved into its piece's end had the anchor held there, and its next movement was
            // credited the whole jump): it is recorded, never credited, and the anchor is dropped there.
            float allowance = StepAllowanceMetres(pending, boundary);
            if (boundary) pending.ReleaseStepMetres = allowance;
            if (!glide.PlausibleStep(at.x, at.z, allowance)) glide.Displaced(at.x, at.z);
            else glide.Observe(piece, at.x, at.z, own, hold);
            pending.WasAgentMoving = agentMoving;
            // A held Wings press writes no height (the progress is still recorded; the release re-bases the trajectory).
            if (pending.GlideHeld || !glide.ControlsHeight)
            {
                NoteGlideState(pending);
                return null;
            }

            // A new obstacle can appear after movement has advanced but
            // before this frame's height poll. Keep the earned walk above,
            // and leave the last written climb intact on refusal.
            if (own)
            {
                UnitFlightBody body = FloorGuard.Body(pending.Unit);
                string why = body == null ? FloorSafety.Missing : FloorGuard.Recheck(body, pending.Unit.View.AgentASP);
                if (why != null)
                {
                    // Interrupting the command alone leaves one native
                    // movement tick queued. We still own this moving leg.
                    pending.Unit.View.AgentASP?.Stop();
                    return why;
                }
            }

            return ChargeAndWrite(pending, glide.Altitude);
        }

        // The order's own walk tick in this frame (the growth of the engine's movement time for the order's turn), observed
        // for the charge. True when there was one.
        private static bool ObserveGlideWalk(PendingLeg pending, bool credit)
        {
            ProgressCharge charge = pending.Charge;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (charge == null || turn == null || !ReferenceEquals(turn, pending.Turn) || turn.Unit != pending.Unit) return false;
            float moved = turn.TimeMoved, remaining = turn.GetRemainingTime();
            float speed = new TurnBudget().SpeedMetresPerSecond(pending.Unit.UniqueId);
            bool grew = pending.GlideTimeMoved.HasValue && moved > pending.GlideTimeMoved.Value + 1e-6f;
            if (grew && credit && speed > 0f)
            {
                // The walk's own tick, never more than what the turn actually lost meanwhile apart from Flight's own charges
                // (native run 20261213T092145Z: at an exhausted budget the engine's movement time counted on while the turn
                // could lose no more; and an unrelated debit in the same frame is never taken for the walk).
                float tick = (moved - pending.GlideTimeMoved.Value) * speed;
                float drain = pending.GlideRemainingLast.HasValue ? (pending.GlideRemainingLast.Value - remaining) * speed - pending.GlideOwnSpentSince : tick;
                charge.ObserveWalk(Math.Max(0f, Math.Min(tick, drain)) / speed, speed);
            }

            pending.GlideTimeMoved = moved;
            pending.GlideRemainingLast = remaining;
            pending.GlideOwnSpentSince = 0f;
            return grew && credit;
        }

        // A continuous order in turn-based combat has ended (arrived, stopped, replaced, released): its account is published
        // once (FlightApi.LastSettlement): what the walk was charged, what Flight charged of the extra and for bends, the
        // progress reached, the residual (an overrun the extra could not absorb) and whether the speed changed.
        private static void SettleGlide(PendingLeg pending)
        {
            ProgressCharge charge = pending?.Charge;
            if (charge == null || pending.GlideSettled) return;
            pending.GlideSettled = true;
            // The walk's last tick since the last poll is still the order's (it ended in between: a Stop, a release).
            if (!pending.WalkClosedAtInterrupt) ObserveGlideWalk(pending, true);
            Trajectory flown = pending.Travel;
            float p = flown.ConfirmedFraction, v = flown.WrittenChangeFraction;
            // An order that ended before its end still owes the extra kept back for the progress it made (no free part of
            // a climb), on its own turn and as far as the movement left covers it.
            // (Also at full progress before the arrival settled, and after a height key: review round 3.)
            if (pending.Unit != null && !pending.GlideArrived && ReferenceEquals(CurrentTurn(), pending.Turn))
            {
                var budget = new TurnBudget();
                string id = pending.Unit.UniqueId;
                float speed = budget.SpeedMetresPerSecond(id);
                charge.NoteSpeed(speed);
                float owed = charge.DueOnInterruption(flown, out float extra);
                float left = Math.Max(0f, budget.RemainingSeconds(id)) * speed;
                if (owed > 0f && speed > 0f && budget.IsActing(id))
                {
                    float paid = Math.Min(owed, left);
                    budget.Spend(id, paid / speed);
                    float extraPaid = Math.Min(paid, extra);
                    charge.Charged(extraPaid);
                    charge.ChargedArrivalWalk(paid - extraPaid);
                    pending.GlideOwnSpentSince += paid;
                    GlideChargedMetres += paid;
                }
            }

            System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
            float residual = charge.ResidualAt(p, v, SpentWalkMetres(pending, charge));
            string outcome = charge.SpeedChanged ? "the speed changed: the extra was charged in proportion to the progress"
                : residual > 0.0005f ? "residual: the walk ran over by more than the extra could absorb"
                : "reconciled";
            FlightApi.RecordContinuousSettlement("walked=" + charge.WalkedMetres.ToString("0.0000", plain) + " route=" + charge.RouteMetres.ToString("0.0000", plain)
                + " base=" + charge.BaseMetres.ToString("0.0000", plain) + " extra=" + charge.ExtraMetres.ToString("0.0000", plain) + " charged=" + charge.ChargedMetres.ToString("0.0000", plain)
                + " arrivalWalk=" + charge.ArrivalWalkMetres.ToString("0.0000", plain)
                + " bends=" + BendFeesCharged(pending).ToString("0.0000", plain) + " p=" + p.ToString("0.0000", plain) + " v=" + v.ToString("0.0000", plain) + " residual=" + residual.ToString("0.0000", plain)
                + " outcome=" + outcome);
        }

        // What the turn was actually charged for the order's walk: its drop in movement since the approval, at the approval's
        // speed, less Flight's own extra and bend charges. Null when it cannot be read (another turn, no approval reading).
        private static float? SpentWalkMetres(PendingLeg pending, ProgressCharge charge)
        {
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (turn == null || !ReferenceEquals(turn, pending.Turn) || turn.Unit != pending.Unit || !(pending.GlideSpeedAtApproval > 0f)) return null;
            return (pending.GlideRemainingAtApproval - turn.GetRemainingTime()) * pending.GlideSpeedAtApproval - charge.ChargedMetres - charge.ArrivalWalkMetres - BendFeesCharged(pending);
        }

        private static float BendFeesCharged(PendingLeg pending)
        {
            float fees = 0f;
            for (int i = 0; pending.Pilot != null && i < pending.BendsCharged && i < pending.Pilot.Bends.Count; i++) fees += pending.Pilot.Bends[i].FeeMetres;
            return fees;
        }

        /// <summary>Extra charged by combined orders as it was earned since load (metres), and the last order's account (diagnostics).</summary>
        public static float GlideChargedMetres { get; private set; }

        public static string GlideChargeState { get; private set; }

        /// <summary>The last combined order's residual: what its walk ran over beyond what its extra could absorb (metres).</summary>
        public static float? LastGlideResidual { get; private set; }

        // The extra the progress has earned (ProgressCharge) and the altitude for it: the walk for the route flown and the
        // extra for the height written (owner amendment of 2026-12-14, F1). In this order (independent review):
        // whether the movement left covers what was earned (otherwise the order ends, nothing written or spent), then the
        // altitude written (refused: nothing is spent for height not received), then the debit, of what was actually spent.
        // The debit is taken only on the order's own turn, never on a replacement turn of the same character.
        private static string ChargeAndWrite(PendingLeg pending, float altitude, float? confirmedArrivalMetres = null)
        {
            ProgressCharge charge = pending.Charge;
            float fraction = pending.Glide.Fraction, change = pending.Glide.ChangeFractionAt(altitude);
            float due = 0f, extraDue = 0f, speed = 0f, left = 0f;
            var budget = new TurnBudget();
            string id = pending.Unit.UniqueId;
            if (charge != null)
            {
                speed = budget.SpeedMetresPerSecond(id);
                charge.NoteSpeed(speed);
                float flown = confirmedArrivalMetres.HasValue && charge.RouteMetres > 0f ? confirmedArrivalMetres.Value / charge.RouteMetres : fraction;
                extraDue = charge.DueAt(flown, change, confirmedArrivalMetres.HasValue);
                due = extraDue;
                if (confirmedArrivalMetres.HasValue) due += charge.WalkDueOnArrival(confirmedArrivalMetres.Value, change, extraDue);
                if (due > 0f)
                {
                    if (!budget.IsActing(id) || !ReferenceEquals(CurrentTurn(), pending.Turn)) return "the turn ended during the flight";
                    left = Math.Max(0f, budget.RemainingSeconds(id)) * speed;
                    if (!(speed > 0f) || left + AimApproval.CostRounding < due)
                        return "not enough movement left for the flight (" + FlightPanelText.Feet(due) + " needed, " + FlightPanelText.Feet(left) + " left)";
                }
            }

            string refused = WriteGlide(pending, altitude);
            if (refused != null || charge == null) return refused;
            if (due > 0f)
            {
                float paid = Math.Min(due, left);
                budget.Spend(id, paid / speed);
                float extraPaid = Math.Min(paid, extraDue);
                charge.Charged(extraPaid);
                charge.ChargedArrivalWalk(paid - extraPaid);
                pending.GlideOwnSpentSince += paid;
                GlideChargedMetres += paid;
            }

            System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
            GlideChargeState = "base=" + charge.BaseMetres.ToString("0.0000", plain) + " route=" + charge.RouteMetres.ToString("0.0000", plain) + " extra=" + charge.ExtraMetres.ToString("0.0000", plain)
                + " walked=" + charge.WalkedMetres.ToString("0.0000", plain) + " charged=" + charge.ChargedMetres.ToString("0.0000", plain) + " p=" + fraction.ToString("0.0000", plain)
                + " v=" + change.ToString("0.0000", plain) + " residual=" + charge.ResidualAt(fraction, change).ToString("0.0000", plain) + " speedChanged=" + charge.SpeedChanged;
            return null;
        }

        private static bool GamePaused() => Game.Instance != null && Game.Instance.IsPaused;

        // The rule deadlines' clock (Pro review R21): the game's delta time summed frame by frame, nothing while paused. Not the
        // game's own clock, which stands still during a turn-based turn (CombatController.TickTime) while each frame still
        // passes game delta time, as a move or a landing does: a deadline on it never ran in turn-based combat.
        private static double ruleClock;
        private static int ruleClockFrame = -1;

        private static void AdvanceRuleClock()
        {
            if (ruleClockFrame == Time.frameCount) return;
            ruleClockFrame = Time.frameCount;
            if (!GamePaused()) ruleClock += Math.Max(0f, Game.Instance?.TimeController?.GameDeltaTime ?? 0f);
        }

        /// <summary>Seconds of game time passed in play (paused frames add none, turn-based frames add their delta time).</summary>
        internal static double GameSeconds() => ruleClock;

        // Update can run before Kingmaker's movement tick. On a steep approach one genuine last step can otherwise
        // remain unwritten until arrival, where the 25 cm correction limit must still apply to the whole correction.
        // Follow that step in its movement frame, using the engine's recorded start, end and tick time.
        internal static void FollowSteepMovement()
        {
            if (legs.Count == 0 || GamePaused() || !FlightInput.InOrdinaryPlay() || FlightInput.CurrentCombatMode() == CombatMode.TurnBased) return;
            foreach (PendingLeg pending in legs.Values.ToList())
            {
                UnitEntityData unit = pending.Unit;
                Trajectory glide = pending.Glide;
                if (pending.Mode == CombatMode.TurnBased || glide == null || !glide.NeedsMovementTick || pending.GlideHeld || pending.BlockedAt.HasValue
                    || pending.Cancelled != null || pending.Move == null || unit == null || unit.Destroyed || !CanMove(pending)
                    || unit.LastMoveTime != Game.Instance.TimeController.GameTime || !unit.HasMotionThisTick
                    || FlightApi.FlightSerialOf(unit) != pending.FlightSerial || !FlightApi.IsHeldAirborne(unit)) continue;
                // Use one cadence over this entire course. Starting the extra sample only as an ordinary flight entered
                // its last 20 cm combined two steps on one displayed frame after a Wings release (20261214T220344Z).
                int piece = pending.Segmented ? pending.SegmentIndex : glide.PointCount - 1;
                if (piece < 1 || (!pending.WasAgentMoving && (pending.Move.IsFinished || unit.View?.MovementAgent?.IsReallyMoving != true))) continue;
                // A hold, displacement or earlier unwritten height must still go through the ordinary progress guards.
                float? owned = FlightApi.OwnedAltitude(unit);
                if (!owned.HasValue || Math.Abs(owned.Value - glide.Altitude) > Trajectory.WriteStepMetres) continue;
                Vector3 from = unit.PreviousPosition, at = unit.Position;
                if (!glide.ObserveNativeStep(piece, from.x, from.z, at.x, at.z, StepAllowanceMetres(pending, true))) continue;
                string refusal = WriteGlide(pending, glide.Altitude);
                if (refusal == null) pending.NativeStepWrites++;
                else pending.Cancelled = refusal;
            }
        }

        // The diagnostics state of the order's trajectory (GlideState), refreshed on every frame it is followed, also those
        // that write nothing (paused, blocked, held).
        private static void NoteGlideState(PendingLeg pending)
        {
            Trajectory glide = pending.Glide;
            float? owned = FlightApi.OwnedAltitude(pending.Unit);
            if (glide == null || !owned.HasValue) return;
            var c = System.Globalization.CultureInfo.InvariantCulture;
            GlideState = "s=" + glide.ProgressMetres.ToString("0.000", c) + " H=" + glide.HorizontalMetres.ToString("0.000", c) + " p=" + glide.Fraction.ToString("0.000", c)
                + " altitude=" + glide.Altitude.ToString("0.000", c) + " owned=" + owned.Value.ToString("0.000", c) + " worst=" + pending.GlideWorstError.ToString("0.000", c)
                + " correction=" + (pending.GlideFinalCorrection.HasValue ? pending.GlideFinalCorrection.Value.ToString("0.000", c) : "none")
                + (pending.ReleaseStepMetres.HasValue ? " releaseStep=" + pending.ReleaseStepMetres.Value.ToString("0.00000", c) : "")
                + " nativeStepWrites=" + pending.NativeStepWrites;
        }

        /// <summary>Slack (metres) added to a frame's plausible movement: rounding, the engine's own small corrections.</summary>
        public const float StepSlackMetres = 0.05f;

        // A piece's or the route's last step: its own movement when the unit can move and it is one plausible step from where
        // the flyer was at the last observation (the anchor held near the end is then counted), otherwise a displacement.
        private static void ObserveLastStep(PendingLeg pending, int piece, Vector3 at)
        {
            Trajectory travel = pending.Travel;
            if (!CanMove(pending) || !travel.PlausibleStep(at.x, at.z, StepAllowanceMetres(pending))) travel.Displaced(at.x, at.z);
            else travel.Observe(piece, at.x, at.z, true);
        }

        // Whether the engine lets the flyer move (a CantMove condition, a hold, paralysis and the like make it false).
        private static bool CanMove(PendingLeg pending)
        {
            try { return pending.Unit.Descriptor.State.CanMove; }
            catch (Exception) { return false; }
        }

        // The longest plausible step of the flyer's own movement since the last observation: its speed for this frame and one
        // more (an observation can come a frame late), plus the slack; at a block's boundary only this frame's travel and 1 cm.
        private static float StepAllowanceMetres(PendingLeg pending, bool boundary = false)
        {
            float speed = 0f;
            try { speed = Math.Max(0f, pending.Unit.CurrentSpeedMps); }
            catch (Exception) { speed = 0f; }
            // The native move ticks with Kingmaker's delta. At this poll its last completed step can belong to the
            // previous render frame. A shorter incoming Unity frame rejected that genuine step in 20261214T211016Z.
            float moveSeconds = Math.Max(0f, Game.Instance?.TimeController?.DeltaTime ?? 0f);
            return boundary ? speed * moveSeconds + 0.01f : speed * (Math.Max(0f, Time.deltaTime) + 1f / 30f) + StepSlackMetres;
        }

        // Whether the flyer stands within the arrival radius (and 5 cm) of the end of the piece it is flying.
        private static bool NearPieceEnd(PendingLeg pending)
        {
            Vector3 end = pending.Segmented && pending.Route != null && pending.SegmentIndex < pending.Route.Count ? pending.Route[pending.SegmentIndex] : pending.Destination;
            return (pending.Unit.Position - end).To2D().magnitude <= Trajectory.ArrivalRadiusMetres + 0.05f;
        }

        // Writes the trajectory's altitude when it differs from the owned one by a millimetre or more.
        private static string WriteGlide(PendingLeg pending, float altitude)
        {
            float? owned = FlightApi.OwnedAltitude(pending.Unit);
            if (!owned.HasValue) return "the character is no longer airborne";
            Trajectory glide = pending.Glide;
            if (glide != null) pending.GlideWorstError = Math.Max(pending.GlideWorstError, Math.Abs(owned.Value - glide.Altitude));
            NoteGlideState(pending);

            if (Math.Abs(altitude - owned.Value) < Trajectory.WriteStepMetres) altitude = owned.Value;
            else
            {
                string refusal = FlightApi.FollowTrajectory(pending.Unit, altitude);
                if (refusal != null) return "the height could not follow the flight (" + refusal + ")";
            }

            if (pending.Charge != null) glide.RecordWrittenAltitude(altitude);
            return null;
        }

        // The combined order has arrived at its point (within the arrival radius, nothing else run): the last piece is
        // complete, and the height still to make is made only within the bound the progress left allows (a short steep
        // route that stopped short is not snapped up or down). Otherwise the order ends at the height reached.
        private static bool ArriveGlide(PendingLeg pending, float off)
        {
            Trajectory glide = pending.Glide;
            if (glide == null && pending.TrackedTravel != null)
            {
                // The newer height command owns the altitude and its message. Close the final
                // genuine movement step before settling the old order on that same interval.
                ObserveLastStep(pending, pending.Segmented ? pending.SegmentIndex : Math.Max(1, pending.Travel.PointCount - 1), pending.Unit.Position);
            }
            if (glide != null && pending.GlideHeld)
            {
                // Arrived while a landing press holds the height: nothing is credited or made up (review of S08-B on DESKTOP:
                // the arrival once wrote the whole remaining climb past the hold). The order ends at the height held; the
                // press's own click then decides. The message names the action actually pressed (the Wings action or the Fly
                // command; native W1 cell of Sprint 13 named the Wings for a Fly command press).
                ObserveLastStep(pending, pending.Segmented ? pending.SegmentIndex : Math.Max(1, glide.PointCount - 1), pending.Unit.Position);
                // The walk's last ticks are the order's; no extra is charged for height not made.
                if (pending.Charge != null) ObserveGlideWalk(pending, true);
                Report(pending.Unit, pending.Sequence, "arrived while a press on " + (pending.GlideHolder ?? "a flight action") + " held the height; the height reached stands ("
                    + (FlightApi.OwnedAltitude(pending.Unit) ?? 0f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m).");
                return false;
            }

            if (glide != null)
            {
                // The move's last frame is its own movement (it arrived with nothing else run) when it is one plausible step
                // from where the flyer was at the last observation; a displacement into the arrival is recorded, not credited.
                int lastPiece = pending.Segmented ? pending.SegmentIndex : Math.Max(1, glide.PointCount - 1);
                Vector3 stood = pending.Unit.Position;
                ObserveLastStep(pending, lastPiece, stood);
                // The arrival completes the physical shortfall to the route's end and any corner shortfall still owed (review round
                // 3: several short corners); whatever a displacement carried the flyer is the gap between its position and its
                // confirmed progress and is never completed (review of S08-B on DESKTOP).
                float unconfirmed = glide.PhysicalShortfall(lastPiece, stood.x, stood.z);
                float completed = glide.ArrivalCompletion(lastPiece, stood.x, stood.z);
                float completionAltitude = glide.AltitudeAt(completed);
                // The change actually made, from the altitude the flyer holds: at most 25 cm, and no more than the order's own
                // slope over the arrival radius, any corner shortfall (native run 20261213T101701Z) and one step whose height
                // is earned but not written yet (review of S08-B on DESKTOP: the trajectory's own gap and the flyer's were
                // bounded apart, and a 40 cm write passed).
                float held = FlightApi.OwnedAltitude(pending.Unit) ?? glide.Altitude;
                // Sprint 22 (R1-F6): within the move's own approach radius, the correction still bounded to 25 cm of height.
                float? correction = unconfirmed <= pending.AcceptRadius + 0.001f
                    ? glide.ArrivalCorrection(held, pending.AcceptRadius + glide.CornerCredit + StepAllowanceMetres(pending), completionAltitude) : null;
                if (!correction.HasValue)
                {
                    // The height the progress earned is still made (review round 2: it was dropped with the correction) and
                    // charged like any frame's (review round 3), but never more than the largest arrival correction away from
                    // the height the flyer holds.
                    if (pending.Charge != null) ObserveGlideWalk(pending, true);
                    if (Math.Abs(glide.Altitude - held) <= Trajectory.MaxFinalCorrectionMetres) ChargeAndWrite(pending, glide.Altitude);
                    Report(pending.Unit, pending.Sequence, "the flight ended " + unconfirmed.ToString("0.00") + " m short of its course's end; the height reached stands ("
                        + (FlightApi.OwnedAltitude(pending.Unit) ?? 0f).ToString("0.0") + " m).");
                    return false;
                }

                pending.GlideFinalCorrection = correction.Value;
                float confirmedTravel = glide.ConfirmedMetres;
                glide.CompleteRoute(completed);
                // The last of the extra the completed course has earned, with the correction: not enough movement for it ends
                // the order at the height reached, nothing written or spent. The extra is charged for the height actually
                // written (after a displacement or a released press, the height the credited course earns).
                if (pending.Charge != null) ObserveGlideWalk(pending, true);
                string refusal = ChargeAndWrite(pending, completionAltitude, confirmedTravel);
                if (refusal != null)
                {
                    Report(pending.Unit, pending.Sequence, refusal + "; the height reached stands (" + (FlightApi.OwnedAltitude(pending.Unit) ?? 0f).ToString("0.0") + " m).");
                    return false;
                }

                pending.GlideArrived = true;
                if (pending.Charge != null) LastGlideResidual = pending.Charge.ResidualAt(glide.ConfirmedFraction, glide.WrittenChangeFraction, SpentWalkMetres(pending, pending.Charge));

                WriteGlide(pending, completionAltitude); // the diagnostics as they stand after the correction
                LastGlideFinalCorrection = correction.Value;
                LastGlideWorstError = pending.GlideWorstError;
                // At its point but not at the ordered height (a press released too late to make the rest within the climb the
                // order was approved as, or progress a displacement carried and was not credited): it says so (owner
                // amendment of 2026-12-14, F2).
                float reached = FlightApi.OwnedAltitude(pending.Unit) ?? completionAltitude;
                if (Math.Abs(reached - glide.TargetAltitude) > ShortOfOrderedHeightMetres)
                {
                    pending.Arrived = true;
                    System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
                    Report(pending.Unit, pending.Sequence, "arrived at its point at " + reached.ToString("0.0", plain) + " m, " + (reached < glide.TargetAltitude ? "below" : "above")
                        + " the " + glide.TargetAltitude.ToString("0.0", plain) + " m ordered; the height reached stands.");
                    return false;
                }
            }

            pending.Arrived = true;
            if (pending.Quiet) return false;
            if (pending.HeightInstructed)
            {
                LastOrder = (pending.Unit?.CharacterName ?? "") + "|" + pending.Sequence + "|arrived.";
                FlightInput.AppendMessage((pending.Unit?.CharacterName ?? "Flight") + ": arrived.");
            }
            else
            {
                Report(pending.Unit, pending.Sequence, "arrived at " + (FlightApi.OwnedAltitude(pending.Unit) ?? 0f).ToString("0.0") + " m.");
            }

            return false;
        }

        /// <summary>How far from the ordered height an arrival is reported as not at it (metres).</summary>
        internal const float ShortOfOrderedHeightMetres = 0.05f;

        /// <summary>The last combined order's final height correction and its worst trajectory error (metres; diagnostics).</summary>
        public static float? LastGlideFinalCorrection { get; private set; }

        public static float? LastGlideWorstError { get; private set; }

        private static void Report(UnitEntityData unit, string sequence, string text)
        {
            LastOrder = (unit?.CharacterName ?? "") + "|" + sequence + "|" + text;
            FlightInput.ShowMessage((unit?.CharacterName ?? "Flight") + ": " + text);
        }

        /// <summary>
        /// A unit's flight is being released, for whatever reason (a landing, real-time combat starting or the combat mode
        /// changing, a lost source, another writer, the area unloading): its flight order ends here, in the same call, not
        /// on a later frame. Its pending leg is dropped with its unfinished native move stopped, and an aim for that unit
        /// (its preview, a click waiting for its route) is cleared.
        /// </summary>
        internal static void EndFor(string unitId, string why)
        {
            if (unitId == null) return;
            walks.Clear(w => w.Unit.UniqueId == unitId);
            slots.Remove(unitId);
            EndSlotMarker(unitId);
            if (vertical.TryGetValue(unitId, out var v) && !v.Motion.Writing && !v.Motion.TouchingDown) StopVertical(unitId, true);
            if (legs.TryGetValue(unitId, out PendingLeg pending))
            {
                legs.Remove(unitId);
                Abandon(pending);
                OrdersEndedByRelease++;
                Report(pending.Unit, pending.Sequence, "the flight ended (" + (why ?? "released") + "); " + Rest(pending) + ".");
            }

            if (aim != null && aim.Unit != null && aim.Unit.UniqueId == unitId) Clear("flight order cancelled: the flight ended");
            if (orderMarker != null && orderMarker.Unit != null && orderMarker.Unit.UniqueId == unitId && !stagedRuns.ContainsKey(unitId)) ClearOrderMarker("the flight ended");
        }

        /// <summary>Orders ended because their unit's flight was released.</summary>
        public static int OrdersEndedByRelease { get; private set; }

        /// <summary>Pending legs, and Flight's native moves not yet finished (diagnostics).</summary>
        public static int LegCount => legs.Count + vertical.Count;

        public static int UnfinishedMoves => issued.Count(m => m != null && !m.IsFinished);

        /// <summary>Whether a later leg (the move after a climb, or the descent after a move) is still to be made.</summary>
        public static bool DescentPending => LegCount > 0;

        /// <summary>Whether a click is waiting for its route to be found again (the order is decided when it returns).</summary>
        public static bool CommitPending => slots.Count > 0 || (aim != null && aim.CommitRequested);

        /// <summary>The gesture's accumulated vertical motion in pixels (diagnostics).</summary>
        public static float? PreviewOffset => aim?.Offset;

        /// <summary>Discards the aim and its preview (free); a reason is shown when there is one.</summary>
        internal static void Clear(string reason)
        {
            if (aim == null) return;
            aim = null;
            HidePreview();
            if (reason != null) FlightInput.ShowMessage(reason + ".");
        }

        /// <summary>Flight disabled or unloading: the aim, its preview and any later leg are dropped.</summary>
        // An order that lands before a passage and walks on (owner item 9): flying, then landing, then walking its ground route
        // piece by piece (as Flight's own moves, which the game charges in turn-based combat). Anything else asked of the
        // character, another turn or mode, or the flight ending otherwise drops it.
        // A planned course being carried out: its stages, the one under way and what it started.
        private sealed class StagedRun
        {
            public UnitEntityData Unit;
            public CoursePlan Plan;
            public List<List<Vector3>> Pieces;
            public List<AimQuote> Quotes;
            public object Turn;
            public CombatMode Mode;
            public long Flight;
            public int Stage = -1;
            public PendingLeg Leg;
            public UnitMoveTo Move;
            // Game seconds (Pro review R21: a pause stops these clocks).
            public double Since;
            public int ModeWaits;
            public double LandedAt = -1.0;
            public int WalkRetries;
            public Vector3 WalkFrom;
            // The player's Stop or a newer order on the character's own list since the course began (NoteForeignCall).
            public string Stopped;

            public CourseStage Current => Plan.Stages[Stage];
        }

        // Another live command on the character: not one of Flight's own (finished or interrupted moves wait to be removed).
        // Another command than the course's own: the party AI's own decisions excepted (the lifecycle matrix's gap 1; the
        // course's next order replaces them as any player's order would).
        private static bool OtherCommand(UnitEntityData unit) =>
            unit.Commands.Raw.Any(c => c != null && !c.IsFinished && c.AiAction == null && !(c is UnitMoveTo move && issued.Contains(move)));

        private static readonly Dictionary<string, StagedRun> stagedRuns = new Dictionary<string, StagedRun>(StringComparer.Ordinal);

        /// <summary>Planned courses that landed to walk, completed and dropped since load, and the stage of the latest (tests).</summary>
        public static int LandWalksCompleted { get; private set; }

        public static int LandWalksDropped { get; private set; }

        public static string LandWalkStage { get; private set; }

        /// <summary>How the latest course walk's move ended and how far from its point (the lab).</summary>
        public static string LastWalkResult { get; private set; }

        /// <summary>The stage the latest running course is on ("flying", "landing", "walking", "descending"), or null (the lab).</summary>
        public static string CourseStepNow => stagedRuns.Count == 0 ? null : CourseRules.Name(stagedRuns.Values.Last().Current.Step);

        /// <summary>Planned courses (any) completed and dropped since load.</summary>
        public static int CoursesCompleted { get; private set; }

        public static int CoursesDropped { get; private set; }

        private static void TickStaged()
        {
            if (stagedRuns.Count == 0) return;
            foreach (StagedRun run in stagedRuns.Values.ToList())
            {
                string ended = StepStaged(run);
                if (ended == null) continue;
                stagedRuns.Remove(run.Unit.UniqueId);
                LandWalkStage = ended == "done" ? "done" : "dropped: " + ended;
                if (ended == "done")
                {
                    CoursesCompleted++;
                    if (run.Plan.Lands) LandWalksCompleted++;
                    FlightInput.ShowMessage(run.Unit.CharacterName + ": " + (run.Plan.Lands ? "walked through the passage and arrived." : "arrived."));
                }
                else
                {
                    // S17-1: what the course itself started does not run on after it (a walk left going on a mode change).
                    UnitMoveTo walk = run.Move;
                    if (walk != null && !walk.IsFinished && ReferenceEquals(run.Unit?.Commands.Move, walk))
                    {
                        try { walk.Interrupt(false); }
                        catch (Exception exception) { Main.Log("Flight aim could not stop a dropped course's walk: " + exception.Message); }
                    }
                    CoursesDropped++;
                    if (run.Plan.Lands) LandWalksDropped++;
                    FlightInput.ShowMessage(run.Unit.CharacterName + ": " + ended + ".");
                    if (orderMarker?.Unit == run.Unit) ClearOrderMarker(ended);
                }
            }
        }

        // One frame of a planned course: null while it goes on, "done", or why it ended (the rules: CourseRules.Judge).
        private static string StepStaged(StagedRun run)
        {
            UnitEntityData unit = run.Unit;
            if (unit == null || unit.Destroyed) return "the character is gone";
            // Just after a turn-based move the game can read as out of its mode for a moment (see TickLeg): wait it out.
            if (FlightInput.CurrentCombatMode() != run.Mode)
                return ++run.ModeWaits > 60 ? "the combat mode changed before the course was finished" : null;
            run.ModeWaits = 0;
            if (GamePaused()) return null;
            CourseStep step = run.Current.Step;
            string id = unit.UniqueId;
            var seen = new StageObservation
            {
                TurnChanged = !ReferenceEquals(CurrentTurn(), run.Turn),
                FlightEnded = FlightApi.FlightSerialOf(unit) != run.Flight || !FlightApi.IsHeldAirborne(unit),
                Seconds = (float)(GameSeconds() - run.Since),
            };
            switch (step)
            {
                case CourseStep.DescendInPlace:
                    seen.Running = vertical.ContainsKey(id);
                    seen.Completed = !seen.Running && Mathf.Abs((FlightApi.OwnedAltitude(unit) ?? -1f) - run.Current.ToHeight) <= 0.03f;
                    seen.Replaced = legs.ContainsKey(id) || OtherCommand(unit);
                    break;
                case CourseStep.Fly:
                    seen.Running = legs.TryGetValue(id, out PendingLeg leg) && ReferenceEquals(leg, run.Leg);
                    // Only an arrival completes a flight: a leg stopped near its point is a stop (Pro review R7).
                    seen.Completed = !seen.Running && run.Leg != null && run.Leg.Arrived;
                    seen.Replaced = !seen.Running && (legs.ContainsKey(id) || OtherCommand(unit));
                    break;
                case CourseStep.Land:
                    seen.FlightEnded = false;
                    seen.Running = FlightApi.IsHeldAirborne(unit) || FlightApi.LandingPending(unit);
                    // A finished landing settles a moment before the walk is ordered (CourseRules.LandingSettleSeconds).
                    if (!seen.Running)
                    {
                        if (run.LandedAt < 0.0) run.LandedAt = GameSeconds();
                        seen.Running = GameSeconds() - run.LandedAt < CourseRules.LandingSettleSeconds;
                    }
                    seen.Completed = !seen.Running;
                    seen.Replaced = legs.ContainsKey(id) || OtherCommand(unit) || run.Stopped != null;
                    break;
                default:
                    seen.FlightEnded = false;
                    bool ours = run.Move != null && (ReferenceEquals(unit.Commands.Move, run.Move) || unit.Commands.Queue.Contains(run.Move));
                    seen.Running = run.Move != null && !run.Move.IsFinished && ours;
                    seen.Replaced = (run.Move != null && !run.Move.IsFinished && !ours) || run.Stopped != null
                        || unit.Descriptor.State.IsDead || !unit.Descriptor.State.CanMove;
                    seen.Completed = run.Move != null && run.Move.IsFinished && !OtherCommand(unit);
                    seen.MoveSucceeded = seen.Completed && run.Move.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success;
                    seen.MoveInterrupted = seen.Completed && run.Move.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Interrupt;
                    seen.InterruptedByGame = seen.MoveInterrupted && run.Stopped == null;
                    if (seen.Completed) LastWalkResult = run.Move.Result + " " + (unit.Position - WalkGoal(run.Pieces[run.Stage])).To2D().magnitude.ToString("0.00") + " m";
                    List<Vector3> piece = run.Pieces[run.Stage];
                    seen.OffMetres = (unit.Position - WalkGoal(piece)).To2D().magnitude;
                    // The game dropped the walk before it moved (nothing else asked of the character): ordered again.
                    if (!seen.Replaced && seen.Completed && seen.OffMetres > CourseRules.WalkArrivalMetres && run.WalkRetries < CourseRules.WalkRetries
                        && (unit.Position - run.WalkFrom).To2D().magnitude < 0.1f)
                    {
                        run.WalkRetries++;
                        run.Move = WalkMove(unit, piece);
                        return null;
                    }
                    break;
            }
            string judged = CourseRules.Judge(step, seen);
            // The player's own Stop is named as one (CourseRules reads it as any newer order).
            if (run.Stopped == "stopped" && judged != null && judged != "next" && (step == CourseStep.Land || step == CourseStep.Walk))
                judged = "the course was stopped";
            // A flight stage that ended without arriving: its leg's own last word says why (a floor stop, a mode change).
            if (step == CourseStep.Fly && judged != null && judged != "next" && !seen.Replaced && !seen.TurnChanged && LastOrder != null)
            {
                string[] parts = LastOrder.Split(new[] { '|' }, 3);
                if (parts.Length == 3 && !string.IsNullOrEmpty(parts[2])) judged += " (" + parts[2].TrimEnd('.') + ")";
            }
            if (judged != "next") return judged;
            if (run.Stage + 1 >= run.Plan.Stages.Count) return "done";
            return NextStage(run);
        }

        // --- the game's own moves through low passages (Pro review R2/R3) ---------------------------------------------------

        // A native move held while the flyer descends or lands for a low passage on its remaining path.
        private sealed class HeldPassage
        {
            public UnitEntityData Unit;
            public bool Landing;
            public GameDeadline Deadline;
            // The move held (S17-1): a newer move is not this one, whatever it is.
            public Kingmaker.UnitLogic.Commands.Base.UnitCommand Move;
        }

        private static readonly Dictionary<string, HeldPassage> heldPassages = new Dictionary<string, HeldPassage>(StringComparer.Ordinal);

        /// <summary>Native moves adapted to a low passage since load (descents, landings), and the latest decision (the lab).</summary>
        public static int NativePassageDescents { get; private set; }

        public static int NativePassageLandings { get; private set; }

        public static string LastNativePassage { get; private set; }

        /// <summary>
        /// The native moves held for a passage now, one per flyer: "name landing|descent move Type#id" (the lab, Codex round 3
        /// R2-F10: a Stop is witnessed on a live landing hold of an identified move, not a counter read earlier).
        /// </summary>
        public static string HeldPassagesNow => string.Join("; ", heldPassages.Values.Select(h => (h.Unit?.CharacterName ?? "?")
            + (h.Landing ? " landing" : " descent") + " move " + CommandId(h.Move)).ToArray());

        /// <summary>A command's type and identity (the lab): the same object reads the same, another one differently.</summary>
        public static string CommandId(Kingmaker.UnitLogic.Commands.Base.UnitCommand command) =>
            command == null ? "none" : command.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);

        /// <summary>
        /// The floor guard refused the rest of one of the game's own moves at the flyer's height: an approach to attack or
        /// cast, a default-controls click, a party member following. Instead of stopping it there (0.1.5), the move is held
        /// while the flyer descends in place to the height the remaining path allows, or, where even the minimum hover does
        /// not fit, lands, and then goes on: low, or walking (Pro review R2/R3). The descent or landing is Flight's own
        /// height order, charged and reported like a height key; the move itself stays the game's. Null while the move is
        /// held for it; otherwise why the move stops.
        /// </summary>
        internal static string NativePassage(UnitFlightBody body, List<Vector3> path, int first, string refusal)
        {
            UnitEntityData unit = body?.Unit;
            if (unit == null || path == null || legs.ContainsKey(body.Id) || stagedRuns.ContainsKey(body.Id) || !FloorSafety.HeightBound(refusal)) return refusal;
            // Only the player's moves are adapted (R22): a scripted or AI move keeps the plain refusal it had before.
            if (!PlayersMove(unit)) return refusal;
            float? height = FlightApi.OwnedAltitude(unit);
            if (!height.HasValue) return refusal;
            if (heldPassages.TryGetValue(body.Id, out HeldPassage held) && held.Move != null && !ReferenceEquals(held.Move, unit.Commands.Move))
            {
                // S17-1: a newer move than the one held is judged as a move of its own.
                heldPassages.Remove(body.Id);
                held = null;
            }
            if (held != null)
            {
                if (vertical.ContainsKey(body.Id) || FlightApi.LandingPending(unit))
                    return held.Deadline.Passed(GameSeconds()) ? "the descent for the low passage did not finish" : null;
                // Landed for it and still refused: the plain refusal. Otherwise re-planned from the height now (R26): a second,
                // lower passage on the same move lowers the flyer again; low enough by the samples and still refused (a jamb or
                // lintel at any hover), it lands and walks.
                if (held.Landing) return refusal;
            }
            var route = new List<Vector3> { unit.Position - Vector3.up * height.Value };
            for (int i = Math.Max(0, first); i < path.Count; i++) route.Add(path[i]);
            float metres = AimRoute.Length(Points(route));
            CoursePlan plan = CoursePlanner.Plan(height.Value, height.Value, Main.Limits.Minimum, FloorProbe.CapsAlong(body, route), metres,
                PassagePlanner.LeadFor(PassagePlanner.ClearanceSpeed(new TurnBudget().SpeedMetresPerSecond(unit.UniqueId), FlightApi.FlightSpeedOf(unit))));
            CourseStage firstStage = plan.Stages.Count > 0 ? plan.Stages[0] : default(CourseStage);
            float? low = plan.Refusal != null || plan.Lands || plan.Unchanged ? (float?)null : firstStage.ToHeight;
            LastNativePassage = unit.CharacterName + " " + height.Value.ToString("0.00") + " m over " + metres.ToString("0.00") + " m: " + plan + " (" + refusal + ")";
            return HoldFor(unit, body.Id, height.Value, low.HasValue && low.Value < height.Value - 0.005f ? low : null);
        }

        // The move under way is the player's: an approach to attack or cast from a click (the game marks no command of its
        // for an AI action), a click's or a formation's move. A bare move nobody clicked (a script's) or an AI action is not.
        private static bool PlayersMove(UnitEntityData unit)
        {
            foreach (var command in unit.Commands.Raw)
            {
                if (command == null || command.IsFinished || !command.IsMoveUnit) continue;
                return command.AiAction == null && (!(command is UnitMoveTo move) || move.CreatedByPlayer);
            }
            return false;
        }

        // Starts the descent to `low` (or, null, the landing) the held move waits for: null when it started.
        private static string HoldFor(UnitEntityData unit, string id, float height, float? low)
        {
            ControlResult down;
            keepingWalk++;
            try { down = OwnExecuteTo(unit, low, height); }
            finally { keepingWalk--; }
            if (!down.Accepted) return (low.HasValue ? "cannot descend for the low passage: " : "cannot land for the low passage: ") + down.Refusal;
            heldPassages[id] = new HeldPassage { Unit = unit, Landing = !low.HasValue, Deadline = new GameDeadline(GameSeconds(), RuleDeadlines.NativePassageHoldSeconds), Move = unit.Commands.Move };
            if (low.HasValue) NativePassageDescents++;
            else NativePassageLandings++;
            // S20 (B2), Codex R1-F1: one log line once the descent or landing settles, with the movement actually charged and any
            // stop short (the pending result's receipt is empty); an order already settled is told now from its result.
            string name = unit.CharacterName;
            if (!BindSettled(unit, motion => FlightCombatLog.Write(PassageNotice.Line(name, low,
                    motion.Quote.Charged ? motion.SpentSeconds * motion.Quote.SpeedMetresPerSecond : 0f, motion.Reason, motion.Height))))
                FlightCombatLog.Write(PassageNotice.Line(name, low, down.Receipt.SpentMetres, "arrived", FlightApi.OwnedAltitude(unit) ?? 0f));
            FlightInput.ShowMessage(unit.CharacterName + ": " + FlightInput.Describe(down) + " (low passage ahead)");
            return null;
        }

        // The walk of a planned course: along the approved route's own points (a navmesh path) from where the landing
        // ended (Pro review R7). Given as the move's forced path: in turn-based combat a move without one follows the
        // game's path display's stored path, which leads wherever the pointer last was (the walk ended at once, run
        // 20261223T193612Z).
        private static UnitMoveTo WalkMove(UnitEntityData unit, List<Vector3> piece)
        {
            Vector3 goal = WalkGoal(piece);
            var points = new List<Vector3> { unit.Position };
            for (int i = 1; i < piece.Count - 1; i++) points.Add(piece[i]);
            points.Add(goal);
            var move = new UnitMoveTo(goal, 0.3f)
            {
                ShowTargetMarker = false, CreatedByPlayer = true, ForcedPath = new ForcedPath(points),
            };
            RunOwn(unit, move);
            return move;
        }

        // Where a course's walk ends: the walkable point nearest the route's end, as the game moves a walker's click onto its
        // navmesh (Pro review R26: a clicked point beside furniture left the walk 0.6 m short of a point it could not reach).
        private static Vector3 WalkGoal(List<Vector3> piece)
        {
            Vector3 end = piece[piece.Count - 1];
            var node = ObstacleAnalyzer.GetNearestNode(end);
            return node.node != null && node.node.Walkable ? node.clampedPosition : end;
        }

        // A held passage is forgotten once its move is over and its descent or landing is done.
        private static void TickNativePassages()
        {
            if (heldPassages.Count == 0) return;
            foreach (KeyValuePair<string, HeldPassage> entry in heldPassages.ToList())
            {
                UnitEntityData unit = entry.Value.Unit;
                bool moving = unit != null && !unit.Destroyed && unit.Commands.Move != null && !unit.Commands.Move.IsFinished
                    && (entry.Value.Move == null || ReferenceEquals(entry.Value.Move, unit.Commands.Move));
                if (!moving && !vertical.ContainsKey(entry.Key) && !(unit != null && FlightApi.LandingPending(unit))) heldPassages.Remove(entry.Key);
            }
        }

        // Starts the course's next stage: null when it started, or why it could not.
        private static string NextStage(StagedRun run)
        {
            run.Stage++;
            run.Since = GameSeconds();
            run.Leg = null;
            run.Move = null;
            UnitEntityData unit = run.Unit;
            CourseStage stage = run.Current;
            LandWalkStage = CourseRules.Name(stage.Step);
            float? height = FlightApi.OwnedAltitude(unit);
            switch (stage.Step)
            {
                case CourseStep.DescendInPlace:
                {
                    ControlResult down = OwnExecuteTo(unit, stage.ToHeight, height);
                    return down.Accepted ? null : "could not descend before the passage: " + down.Refusal;
                }
                case CourseStep.Fly:
                {
                    List<Vector3> piece = run.Pieces[run.Stage];
                    LaunchCourse(unit, piece, piece[piece.Count - 1], stage.ToHeight, height ?? stage.FromHeight, run.Quotes[run.Stage], null);
                    if (!legs.TryGetValue(unit.UniqueId, out PendingLeg leg)) return "the flight of the course could not start";
                    leg.Quiet = true;
                    if (run.Stage + 1 < run.Plan.Stages.Count && run.Plan.Stages[run.Stage + 1].Step == CourseStep.Land)
                        leg.ArrivalRadius = CourseRules.LandingApproachMetres;
                    run.Leg = leg;
                    return null;
                }
                case CourseStep.Land:
                {
                    ControlResult down = OwnExecuteTo(unit, null, height);
                    return down.Accepted ? null : "could not land before the passage: " + down.Refusal;
                }
                default:
                {
                    run.WalkFrom = unit.Position;
                    run.Move = WalkMove(unit, run.Pieces[run.Stage]);
                    return null;
                }
            }
        }

        internal static void Reset()
        {
            Clear(null);
            stagedRuns.Clear();
            heldPassages.Clear();
            EndTeleportAim();
            RawInput.Clear();
            PointTeleports.Reset();
            FlightCombatLog.Reset();
            exitWaits.Clear();
            walks.Clear();
            ownCommands.Clear();
            approaches.Clear();
            slots.Clear();
            // A continuous order's account is published, not discarded, when Flight is disabled or unloaded mid-order, and
            // a real-time order's pace is given back to the agent (Pro review R24).
            foreach (PendingLeg pending in legs.Values.ToList())
            {
                try { ReleasePace(pending); SettleGlide(pending); }
                catch (Exception exception) { Main.Log("Flight aim could not settle an order at reset: " + exception.Message); }
            }

            // Flight's own outstanding moves are cancelled (none may run on after Flight has let the flyer go).
            foreach (UnitMoveTo move in issued.ToList())
            {
                if (move == null || move.IsFinished) continue;
                try { move.Interrupt(false); }
                catch (Exception exception) { Main.Log("Flight aim could not cancel its move: " + exception.Message); }
            }

            issued.Clear();

            legs.Clear();
            foreach (string id in vertical.Keys.ToArray()) StopVertical(id, true);
            EndPadAim();
            ResetDestinationInput();
            heldAfterConfirm = false;
            // A Ctrl still down after this starts nothing: only a new press does.
            lastModifier = true;
            injected = null;
            lastInjectedFrame = -10;
            ClearOrderMarker("Flight was reset");
            DestroyPreview();
        }

        // --- preview ---------------------------------------------------------------------------------------------------

        private static readonly Color Legal = new Color(0.25f, 1f, 0.35f, 0.95f);
        private static readonly Color Refused = new Color(1f, 0.3f, 0.25f, 0.95f);

        // The quiet cue for an aim nothing has decided yet (its route still being found, or no change asked): neither the
        // legal green nor the refusal's red, so a routine refresh never flashes either colour (Sprint 08).
        private static readonly Color Neutral = new Color(0.86f, 0.9f, 0.92f, 0.6f);
        private static readonly Color HeightGuide = new Color(0.28f, 1f, 0.39f, 0.95f);

        private static Color ColourOf(AimShown shown) => shown == AimShown.Allowed ? Legal : shown == AimShown.Neutral ? Neutral : Refused;

        private static AimShown? lastShown;
        private static string lastShownReason;
        private static readonly Color Confirmed = new Color(0.55f, 1f, 0.6f, 0.95f);
        private static GameObject previewRoot;
        private static LineRenderer routeLine;
        private static DestinationMarker previewMarker, confirmationMarker;
        private static readonly List<Material> previewMaterials = new List<Material>();

        private static LineRenderer NewLine(string name, float width, bool loop = false)
        {
            var child = new GameObject(name);
            child.transform.SetParent(previewRoot.transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/Internal-Colored");
            if (shader != null)
            {
                line.material = new Material(shader);
                previewMaterials.Add(line.material);
            }

            line.startWidth = width;
            line.endWidth = width;
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = 0;
            return line;
        }

        /// <summary>
        /// An aerial endpoint ring with a thin vertical guide and a faint footprint.
        /// Both the preview and the confirmation use the same three lines.
        /// </summary>
        private sealed class DestinationMarker
        {
            private const int Segments = 24;
            private readonly GameObject holder;
            private readonly LineRenderer footprint, vertical, ring;

            public DestinationMarker(string name)
            {
                holder = new GameObject(name);
                holder.transform.SetParent(previewRoot.transform, false);
                footprint = Line("Footprint", 0.016f, true);
                vertical = Line("Vertical", 0.018f, false);
                ring = Line("EndpointRing", 0.046f, true);
                holder.SetActive(false);
            }

            private LineRenderer Line(string name, float width, bool loop)
            {
                LineRenderer line = NewLine(name, width, loop);
                line.transform.SetParent(holder.transform, false);
                return line;
            }

            public bool Shown => holder != null && holder.activeSelf;

            /// <summary>
            /// What is on screen now, read from the line renderers themselves (not from what was asked of them): how many
            /// points each draws (0 when it, or the marker, is not active or enabled), the footprint ring's and the endpoint
            /// ring's centres, and the vertical cue's two ends. Order: footprint, vertical, ring, two reserved zeros.
            /// </summary>
            public float[] Live()
            {
                var live = new List<float>();
                foreach (LineRenderer line in new[] { footprint, vertical, ring }) live.Add(Points(line));
                live.Add(0);
                live.Add(0);
                foreach (Vector3 point in new[] { Centre(footprint), Centre(ring), End(vertical, 0), End(vertical, 1) })
                {
                    live.Add(point.x);
                    live.Add(point.y);
                    live.Add(point.z);
                }

                return live.ToArray();
            }

            public float[] Guide()
            {
                if (Points(vertical) != 2) return null;
                Color a = vertical.startColor, b = vertical.endColor;
                return new[] { a.r, a.g, a.b, a.a, b.r, b.g, b.b, b.a, vertical.startWidth, vertical.endWidth };
            }

            private static int Points(LineRenderer line) => line != null && line.enabled && line.gameObject.activeInHierarchy ? line.positionCount : 0;

            private static Vector3 Centre(LineRenderer line)
            {
                int count = Points(line);
                if (count == 0) return Vector3.zero;
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < count; i++) sum += line.GetPosition(i);
                return sum / count;
            }

            private static Vector3 End(LineRenderer line, int index) => Points(line) > index ? line.GetPosition(index) : Vector3.zero;

            /// <summary>The footprint's centre and the aerial endpoint as last drawn.</summary>
            public Vector3 Footprint { get; private set; }

            public Vector3 Endpoint { get; private set; }

            public Color Colour { get; private set; }

            public void Show(Vector3 ground, float height, Color colour)
            {
                Footprint = ground;
                Endpoint = ground + Vector3.up * height;
                Colour = colour;
                Paint(footprint, colour, AimPreview.FootprintOpacity);
                // Height remains readable while the neutral ring awaits a route, including party slots.
                Paint(vertical, colour == Refused ? Refused : HeightGuide, AimPreview.VerticalOpacity);
                Paint(ring, colour, 1f);
                Circle(footprint, ground + Vector3.up * 0.05f, 0.45f);
                vertical.positionCount = 2;
                vertical.SetPosition(0, ground + Vector3.up * 0.05f);
                vertical.SetPosition(1, Endpoint);
                Circle(ring, Endpoint, 0.4f);
                if (!holder.activeSelf) holder.SetActive(true);
            }

            public void Hide()
            {
                if (holder != null && holder.activeSelf) holder.SetActive(false);
            }

            /// <summary>Records where an order's endpoint is without drawing the lines (the game's indicator is drawn instead).</summary>
            public void Mark(Vector3 ground, float height, Color colour)
            {
                Footprint = ground;
                Endpoint = ground + Vector3.up * height;
                Colour = colour;
                Hide();
            }

            private static void Paint(LineRenderer line, Color colour, float opacity)
            {
                var c = new Color(colour.r, colour.g, colour.b, colour.a * opacity);
                line.startColor = c;
                line.endColor = c;
            }

            private static void Circle(LineRenderer line, Vector3 centre, float radius)
            {
                line.positionCount = Segments;
                for (int i = 0; i < Segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / Segments;
                    line.SetPosition(i, centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
                }
            }

        }

        private static void EnsurePreview()
        {
            if (previewRoot != null) return;
            previewRoot = new GameObject("KingmakerFlight.AimPreview");
            UnityEngine.Object.DontDestroyOnLoad(previewRoot);
            routeLine = NewLine("Route", 0.08f);
            previewMarker = new DestinationMarker("Preview");
            confirmationMarker = new DestinationMarker("Confirmation");
        }

        private static void Draw()
        {
            AimState state = aim;
            if (state == null) return;
            EnsurePreview();
            AimShown shown = PreviewColour(state);
            Color color = ColourOf(shown);
            if (shown != lastShown || state.Quote.Refusal != lastShownReason)
            {
                AimTraceNote(state, "drawn " + shown.ToString().ToLowerInvariant() + (state.Quote.Refusal == null ? "" : ": " + state.Quote.Refusal));
                lastShown = shown;
                lastShownReason = state.Quote.Refusal;
            }

            // The rendered offer, the cue the held-click rule reads and the last allowed offer (Codex round 10: AimConfirmation).
            object drawnOwner = MovingOwner(state);
            state.C.Render(state.Unit.Position, drawnOwner, MovementSample(drawnOwner), Time.realtimeSinceStartup);
            if (state.DrawnRoute == null) AllowedSinceFrame = -1;
            else if (AllowedSinceFrame < 0 || Math.Abs(AllowedSinceTarget - state.Target) > .001f)
            {
                AllowedSinceFrame = Time.frameCount;
                AllowedSinceTarget = state.Target;
                AllowedSinceTime = Time.realtimeSinceStartup;
            }
            if (state.DrawnRoute != null)
            {
                LastAllowedFrame = Time.frameCount;
                LastAllowedTarget = state.Target;
            }
            AimPresentation show = AimPreview.For(state.Mode);
            // The route line only where the presentation asks for it (turn-based combat). Out of combat the route is still
            // found, compared and flown (state.Route); it is just not drawn.
            List<Vector3> route = show.Route ? state.Route : null;
            int count = route?.Count ?? 0;
            routeLine.startColor = color;
            routeLine.endColor = color;
            routeLine.positionCount = count;
            for (int i = 0; i < count; i++) routeLine.SetPosition(i, route[i] + Vector3.up * 0.05f);
            if (GroupSelected && !state.Pad)
            {
                previewMarker.Hide();
                DrawFormation(state);
            }
            else
            {
                HideFormation();
                previewMarker.Show(state.Ground, state.Target, color);
            }
        }

        private static void HidePreview()
        {
            HideFormation();
            if (routeLine != null) routeLine.positionCount = 0;
            previewMarker?.Hide();
        }

        private static void DestroyPreview()
        {
            teleportClover?.Destroy();
            teleportClover = null;
            // The teleport guide's lines go with the preview root (S17-1: kept, a disable and enable drew on destroyed lines).
            teleportGuide = null;
            formationPreview.Clear();
            spareMarkers.Clear();
            slotMarkers.Clear();
            foreach (OrderClover clover in slotClovers.Values) clover?.Destroy();
            slotClovers.Clear();
            foreach (Material material in previewMaterials)
            {
                if (material != null) UnityEngine.Object.Destroy(material);
            }

            previewMaterials.Clear();
            orderClover?.Destroy();
            orderClover = null;
            if (previewRoot != null) UnityEngine.Object.Destroy(previewRoot);
            previewRoot = null;
            routeLine = null;
            previewMarker = null;
            confirmationMarker = null;
        }

        // --- the committed order's confirmation marker ---------------------------------------------------------------------

        private sealed class OrderMarker
        {
            public UnitEntityData Unit;
            public Vector3 Ground;
            public float Height;
            public bool Pad;
            public bool HadLaterLeg;
            public float ShownAt;
            public string Selection;
            public CombatMode Mode;
            public long FlightSerial;
        }

        private static OrderMarker orderMarker;

        private static void ShowOrderMarker(UnitEntityData unit, Vector3 ground, float height, bool hasLaterLeg)
        {
            RememberCommands(unit);
            orderMarker = new OrderMarker
            {
                Pad = GamepadMode(), Unit = unit, Ground = ground, Height = height, HadLaterLeg = hasLaterLeg, ShownAt = Time.realtimeSinceStartup,
                Selection = SelectionKey(), Mode = FlightInput.CurrentCombatMode(), FlightSerial = FlightApi.FlightSerialOf(unit),
            };
            EnsurePreview();
            // Kingmaker's own four-part indicator at the aerial endpoint (owner item 1); the line marker only where the
            // game's pointer cannot be read.
            orderClover = orderClover ?? OrderClover.Build(previewRoot.transform);
            if (orderClover != null)
            {
                confirmationMarker.Mark(ground, height, Confirmed);
                orderClover.Show(ground + Vector3.up * height);
            }
            else confirmationMarker.Show(ground, height, Confirmed);
            OrderMarkersShown++;
        }

        private static OrderClover orderClover;

        /// <summary>Whether the individual order's clover is shown now (Codex R4, R1-F8; the lab).</summary>
        internal static bool OrderCloverShown => orderClover?.Shown == true;

        private static bool OrderMarkerShown => confirmationMarker != null && (confirmationMarker.Shown || orderClover?.Shown == true);

        // Per frame: the confirmation stays only while its order is being carried out in the situation it was given in
        // (AimPreview.MarkerEnds); anything else removes it in this same frame.
        private static void TickOrderMarker()
        {
            OrderMarker marker = orderMarker;
            if (marker == null) return;
            bool sameFlight = marker.Unit != null && !marker.Unit.Destroyed && FlightApi.IsHeldAirborne(marker.Unit) && FlightApi.FlightSerialOf(marker.Unit) == marker.FlightSerial;
            // A planned course keeps its marker through its landing and walk (its flight ends on purpose there).
            bool staged = marker.Unit != null && stagedRuns.ContainsKey(marker.Unit.UniqueId);
            string ends = AimPreview.MarkerEnds(marker.HadLaterLeg, staged || (sameFlight && (legs.ContainsKey(marker.Unit.UniqueId) || vertical.ContainsKey(marker.Unit.UniqueId))), Time.realtimeSinceStartup - marker.ShownAt,
                SelectionKey() == marker.Selection, FlightInput.CurrentCombatMode() == marker.Mode, FlightInput.InOrdinaryPlay(), sameFlight || staged, marker.Pad == GamepadMode());
            if (ends != null) ClearOrderMarker(ends);
            else orderClover?.Tick(Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Contains(marker.Unit) == true);
        }

        private static void ClearOrderMarker(string why)
        {
            if (orderMarker == null) return;
            orderMarker = null;
            LastOrderMarkerEnd = why;
            confirmationMarker?.Hide();
            orderClover?.Hide();
        }

        /// <summary>Confirmation markers shown since load, and why the last one was removed (diagnostics).</summary>
        public static int OrderMarkersShown { get; private set; }

        public static string LastOrderMarkerEnd { get; private set; }

        /// <summary>The committed order's confirmation marker as drawn now: its aerial endpoint and its footprint, or null.</summary>
        public static Vector3? OrderMarkerEndpoint => orderMarker != null && OrderMarkerShown ? confirmationMarker.Endpoint : (Vector3?)null;

        public static Vector3? OrderMarkerFootprint => orderMarker != null && OrderMarkerShown ? confirmationMarker.Footprint : (Vector3?)null;

        /// <summary>
        /// Sprint 16: the game's indicator as drawn for the committed order: pieces drawn, shown (1/0), its position and its
        /// alpha; null when none was built.
        /// </summary>
        public static string[] OrderCloverDescribe => orderClover?.Describe();

        public static float[] OrderCloverLive => orderClover == null ? null
            : new[] { orderClover.Pieces, orderClover.Shown ? 1f : 0f, orderClover.Position.x, orderClover.Position.y, orderClover.Position.z, orderClover.Alpha };

        /// <summary>The preview as drawn now: how many points of the route line are drawn (0 out of combat), the footprint's centre, the aerial endpoint and whether it is drawn as refused.</summary>
        public static int PreviewRouteLinePoints => PreviewDrawn && routeLine != null ? routeLine.positionCount : 0;

        public static Vector3? PreviewFootprint => PreviewDrawn ? previewMarker.Footprint : (Vector3?)null;

        public static Vector3? PreviewEndpoint => PreviewDrawn ? previewMarker.Endpoint : (Vector3?)null;

        public static bool PreviewDrawnRefused => PreviewDrawn && previewMarker.Colour == Refused;

        /// <summary>What the preview is drawn as now: "allowed", "neutral" or "refused" (null when it is not drawn).</summary>
        public static string PreviewDrawnState
        {
            get
            {
                // From what the line renderers draw now (the endpoint ring's points), not only from the colour asked for.
                float[] live = PreviewDrawn ? previewMarker.Live() : null;
                if (live == null || live.Length < 3 || live[2] <= 0f) return null;
                return previewMarker.Colour == Legal ? "allowed" : previewMarker.Colour == Neutral ? "neutral" : "refused";
            }
        }

        // The aim's recent story, one line per event (Sprint 08 diagnostics): the frame, the actor, the target height, the
        // route request it concerns, and what happened (a search asked or answered, the drawn state and its reason, a click).
        private static readonly Queue<string> trace = new Queue<string>();

        /// <summary>The aim's recent trace lines, oldest first (at most 200).</summary>
        public static string[] Trace => trace.ToArray();

        private static void AimTraceNote(AimState state, string what)
        {
            string line = "f" + Time.frameCount + " " + (state?.Unit?.CharacterName ?? "-") + " target=" + (state == null ? "-" : state.Target.ToString("0.0"))
                + " route#" + (state?.RouteRequest ?? 0) + " " + what;
            trace.Enqueue(line);
            while (trace.Count > 200) trace.Dequeue();
            NoteHandoff(state?.Unit, "aim " + what);
        }

        /// <summary>Whether any of the preview's or the confirmation's objects exist (none after a reset).</summary>
        public static bool PreviewObjectsExist => previewRoot != null;

        /// <summary>
        /// The preview's and the confirmation's marker as the line renderers draw them now (DestinationMarker.Live),
        /// whatever the aim's own state says; null when the marker does not exist. And the route line's points as drawn.
        /// </summary>
        public static float[] PreviewLive => previewMarker?.Live();
        public static float[] PreviewGuide => PreviewDrawn ? previewMarker.Guide() : null;

        public static float[] OrderMarkerLive => confirmationMarker?.Live();

        public static Vector3[] RouteLineLive
        {
            get
            {
                if (routeLine == null || !routeLine.enabled || !routeLine.gameObject.activeInHierarchy) return new Vector3[0];
                var points = new Vector3[routeLine.positionCount];
                for (int i = 0; i < points.Length; i++) points[i] = routeLine.GetPosition(i);
                return points;
            }
        }

        /// <summary>Whether the preview is drawn now (its lines active), for native tests.</summary>
        public static bool PreviewDrawn => previewRoot != null && previewMarker != null && previewMarker.Shown && aim != null;

        private static GUIStyle labelStyle;

        /// <summary>
        /// Whether the gesture aims, or would aim, for this character: the readout names the gesture in that character's
        /// line. The hints are the readout's (FlightInput.Draw), in the screen's upper left; nothing of Flight's is
        /// drawn over the game's bar.
        /// </summary>
        internal static bool AimsFor(UnitEntityData unit) =>
            unit != null && Ready && FlightApi.Active && !GamepadMode() && ReferenceEquals(aim != null ? aim.Unit : DestinationMode ? DestinationFlyer() : Flyer(), unit);

        /// <summary>Whether an aim is being shaped or its click is waiting (the readout then shows how to finish or cancel it).</summary>
        internal static bool Aiming => aim != null;

        /// <summary>Whether a click is waiting for its route (releasing Ctrl no longer cancels it; Escape does).</summary>
        internal static bool AwaitingRoute => aim != null && aim.CommitRequested;

        /// <summary>The endpoint label (IMGUI).</summary>
        internal static void DrawGui()
        {
            DrawPadCursor();
            if (labelStyle == null) labelStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            if (!FlightInput.InOrdinaryPlay()) return;
            AimState state = aim;
            if (state == null) return;
            Camera camera = Camera.main;
            if (camera == null) return;
            Vector3 screen = camera.WorldToScreenPoint(state.Ground + Vector3.up * (state.Target + 0.4f));
            labelStyle.normal.textColor = ColourOf(PreviewColour(state));
            string text = LabelText(state);
            if (string.IsNullOrEmpty(text)) return;
            var label = new GUIContent(text);
            // Wrapped within a fixed width and the screen (the pilot's breakdown and projection are long).
            labelStyle.wordWrap = false;
            Vector2 natural = labelStyle.CalcSize(label);
            float left = state.Pad ? Screen.height * FlightInput.GamepadReadoutLeft : 4f;
            float width = Mathf.Min(natural.x + 12f, Mathf.Min(LabelMaxWidth, Screen.width - left - 4f));
            labelStyle.wordWrap = true;
            float height = labelStyle.CalcHeight(label, width - 12f) + 6f;
            // At the elevated endpoint; kept wholly on screen when the endpoint projects beyond the view (a high target
            // near the top, a point near a side), and under the top edge's middle when it is behind the camera.
            float x = screen.z > 0f ? screen.x - width / 2f : (Screen.width - width) / 2f;
            float y = screen.z > 0f ? Screen.height - screen.y - height : 40f;
            // The endpoint can project behind the initiative portraits or
            // action bar. Move only the caption. Never move the world target.
            float[] readout = FlightInput.LastDrawnFrame == Time.frameCount ? FlightInput.LastDrawnRect : null;
            AimPreview.PlaceLabel(Screen.width, Screen.height, state.Mode == CombatMode.TurnBased, state.Pad,
                left, width, height, readout, ref x, ref y);
            var rect = new Rect(x, y, width, height);
            GUI.Box(rect, label, labelStyle);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                LastLabelRect = new[] { rect.x, rect.y, rect.width, rect.height };
                LastLabelFrame = Time.frameCount;
            }
        }

        /// <summary>Where the label was last drawn (x, y, width, height in screen pixels from the top left) and on which frame.</summary>
        public static float[] LastLabelRect { get; private set; }

        public static int LastLabelFrame { get; private set; } = -1;
    }
}
