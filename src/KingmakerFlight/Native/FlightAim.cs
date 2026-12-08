using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerFlight.Core;
using Pathfinding;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Choosing a destination and a height with the mouse (Sprint 05). With an airborne party flyer selected, holding Shift
    /// pins the ground point under the pointer; vertical pointer motion then sets the target height in whole metres
    /// (<see cref="AimGesture"/>); a left click while Shift is held commits one order; releasing Shift or pressing Escape
    /// discards it for free. The preview draws the unit's own native ground route (its movement agent's path) in green, a
    /// ring at the ground point, a vertical line up to the elevated endpoint and a label with the height and the order's cost
    /// or refusal (<see cref="AimPlan"/>); a refused plan is red. While aiming, the game's pointer controller is not ticked,
    /// so neither the confirm click nor any other click issues a ground order. The order is executed as the preview says:
    /// a climb first then the move along that same route (a native move order on the forced route), or the move then the
    /// descent, or the height change alone above the flyer's ground point. Every height change is FlightApi.ExecuteTo, the
    /// panel's command path, and the move is native, so in turn-based combat each leg is charged by its own rule; the whole
    /// order is refused before either leg unless the movement left covers both. An interrupted move skips the descent.
    /// </summary>
    internal static class FlightAim
    {
        private static readonly CarrierHookLifecycle lifecycle = new CarrierHookLifecycle();
        private static readonly MethodInfo tickPrefix = typeof(FlightAim).GetMethod(nameof(PointerTickPrefix), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo pointerTick;

        public static bool Ready => lifecycle.Ready;

        public static string Status => lifecycle.Status;

        internal static void Install(string harmonyId)
        {
            if (!lifecycle.CanInstall) return;
            pointerTick = typeof(PointerController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (pointerTick == null)
            {
                lifecycle.Unavailable("not installed: PointerController.Tick was not found (nothing patched)");
                return;
            }

            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                harmony.Patch(pointerTick, new HarmonyMethod(tickPrefix), null, null);
                Patches info = harmony.GetPatchInfo(pointerTick);
                bool listed = info != null && info.Prefixes.Any(p => p.owner == harmony.Id);
                lifecycle.Installed(listed, "prefix installed on PointerController.Tick (held while aiming)" + (listed ? "" : " (not listed)"));
            }
            catch (Exception exception)
            {
                lifecycle.InstallFailed("installation failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        internal static bool Remove() =>
            lifecycle.TryRemove(() => harmony.Unpatch(pointerTick, HarmonyPatchType.Prefix, harmony.Id), () =>
            {
                if (harmony == null || pointerTick == null) return false;
                Patches info = harmony.GetPatchInfo(pointerTick);
                return info != null && info.Prefixes.Any(p => p.owner == harmony.Id);
            });

        // While aiming (and until the confirm click's button comes up) the game's pointer does not tick: no ground order,
        // no unit click, no hover change. Never throws.
        private static bool PointerTickPrefix()
        {
            try
            {
                return !Capturing;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>Whether Flight holds the pointer: an aim in progress, or a confirm click whose button is still down.</summary>
        internal static bool Capturing => aim != null || holdUntilRelease;

        /// <summary>One frame's input for the gesture: the game's input, or what a native test injected for this frame.</summary>
        internal struct AimInput
        {
            public bool ModifierHeld;
            public Vector2 Pointer;
            public bool ConfirmPressed;
            public bool ConfirmHeld;
            public bool CancelPressed;
            public bool OverUi;

            /// <summary>The world point under the pointer: the game's own pointer position (what a click would use).</summary>
            public Vector3? Ground;
        }

        private static AimInput? injected;
        private static bool lastModifier;

        /// <summary>Frames read from injected input (native tests) and from the game's input.</summary>
        public static int InjectedFrames { get; private set; }

        public static int GameFrames { get; private set; }

        /// <summary>A native test's input for the next frame (consumed once; labelled as injected input).</summary>
        internal static void Inject(AimInput input) => injected = input;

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
            return new AimInput
            {
                ModifierHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Pointer = Input.mousePosition,
                ConfirmPressed = Input.GetMouseButtonDown(0),
                ConfirmHeld = Input.GetMouseButton(0),
                CancelPressed = Input.GetKeyDown(KeyCode.Escape),
                OverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(),
                Ground = Game.Instance?.ClickEventsController?.WorldPosition,
            };
        }

        internal sealed class AimState
        {
            public UnitEntityData Unit;
            public Vector3 Ground;
            public float StartHeight;
            public float StartPointerY;
            public float Target;
            public bool VerticalOnly;
            public List<Vector3> Route;
            public float RouteMetres;
            public string RouteProblem = "finding the route...";
            public Vector3 RouteFrom;
            public Path Pending;
            public object Turn;
            public CombatMode Mode;
            public AimQuote Quote;
        }

        private static AimState aim;
        private static bool holdUntilRelease;

        /// <summary>The order the last commit carried out or refused (diagnostics and native tests): "unit|sequence|outcome".</summary>
        public static string LastOrder { get; private set; }

        /// <summary>Orders committed (accepted) and refused at the click since load.</summary>
        public static int OrdersCommitted { get; private set; }

        public static int OrdersRefused { get; private set; }

        /// <summary>The current preview, or null: target height, route length, the label and the quote's figures.</summary>
        internal static AimState Current => aim;

        public static string PreviewLabel => aim == null ? null : AimPlan.Label(aim.Quote);

        public static float? PreviewTarget => aim?.Target;

        public static float? PreviewRouteMetres => aim == null || aim.RouteProblem != null ? (float?)null : aim.RouteMetres;

        public static Vector3? PreviewGround => aim?.Ground;

        public static string PreviewSequence => aim?.Quote.Sequence.ToString();

        public static float? PreviewCostMetres => aim?.Quote.CostMetres;

        public static bool PreviewAllowed => aim != null && aim.Quote.Allowed;

        /// <summary>The flyer the gesture would aim for: the first selected party character Flight holds airborne.</summary>
        private static UnitEntityData Flyer()
        {
            List<UnitEntityData> selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null && FlightInput.PartyControllable(u)).ToList();
            return selected?.FirstOrDefault(u => FlightApi.IsHeldAirborne(u));
        }

        /// <summary>Per frame (mouse mode only): starts, updates, commits or discards the aim.</summary>
        internal static void Poll()
        {
            TickPendingDescent();
            AimInput input = Read();
            bool modifierDown = input.ModifierHeld && !lastModifier;
            lastModifier = input.ModifierHeld;
            if (holdUntilRelease && !input.ConfirmHeld && !input.ConfirmPressed) holdUntilRelease = false;
            if (!FlightApi.Active || GamepadFlightInput.Available)
            {
                Clear(null);
                return;
            }

            if (aim == null)
            {
                if (!modifierDown || input.OverUi) return;
                if (Game.Instance?.ClickEventsController != null && Game.Instance.ClickEventsController.Mode != PointerMode.Default) return; // ability targeting
                UnitEntityData flyer = Flyer();
                if (flyer == null) return;
                Vector3? ground = input.Ground;
                if (!ground.HasValue || ground.Value == Vector3.zero) return;
                Start(flyer, ground.Value, input.Pointer.y);
            }

            if (aim == null) return;
            string gone = Invalidated();
            if (gone != null) { Clear(gone); return; }
            if (!input.ModifierHeld) { Clear(null); return; }
            if (input.CancelPressed) { Clear("flight order cancelled"); return; }

            float from = FlightApi.OwnedAltitude(aim.Unit) ?? aim.StartHeight;
            aim.Target = AimGesture.TargetHeight(aim.StartHeight, input.Pointer.y - aim.StartPointerY, Main.Limits);
            if (!aim.VerticalOnly && (aim.Unit.Position - aim.RouteFrom).To2D().magnitude > 0.25f) RequestRoute(); // the flyer moved: the route is redone
            aim.Quote = Quote(from);
            Draw();
            if (input.ConfirmPressed)
            {
                holdUntilRelease = true;
                Commit();
            }
        }

        private static void Start(UnitEntityData flyer, Vector3 ground, float pointerY)
        {
            Vector3 snapped = ObstacleAnalyzer.GetNearestNode(ground).clampedPosition;
            float height = FlightApi.OwnedAltitude(flyer) ?? Main.TakeoffAltitude;
            aim = new AimState
            {
                Unit = flyer,
                Ground = snapped,
                StartHeight = height,
                StartPointerY = pointerY,
                Target = height,
                Turn = new TurnBudget().TurnIdentity(flyer.UniqueId),
                Mode = FlightInput.CurrentCombatMode(),
            };
            aim.VerticalOnly = (snapped - flyer.Position).To2D().magnitude <= AimPlan.VerticalOnlyRadius;
            if (aim.VerticalOnly)
            {
                aim.Ground = flyer.Position;
                aim.Route = new List<Vector3>();
                aim.RouteMetres = 0f;
                aim.RouteProblem = null;
            }
            else
            {
                RequestRoute();
            }
        }

        private static void RequestRoute()
        {
            AimState state = aim;
            state.RouteFrom = state.Unit.Position;
            state.Route = null;
            state.RouteProblem = "finding the route...";
            UnitMovementAgent agent = state.Unit.View?.AgentASP;
            if (agent == null)
            {
                state.RouteProblem = "the character has no movement agent";
                return;
            }

            Vector3 destination = state.Ground;
            state.Pending = agent.FindPath(destination, path =>
            {
                if (!ReferenceEquals(aim, state) || !ReferenceEquals(state.Pending, path)) return;
                state.Pending = null;
                if (path == null || path.error || path.vectorPath == null || path.vectorPath.Count == 0)
                {
                    state.RouteProblem = "no route to that point";
                    return;
                }

                List<Vector3> points = path.vectorPath.ToList();
                if ((points[points.Count - 1] - destination).To2D().magnitude > 0.6f)
                {
                    state.RouteProblem = "no route to that point";
                    return;
                }

                state.Route = points;
                state.RouteMetres = Length(points);
                state.RouteProblem = null;
            }, null, false, 0);
        }

        private static float Length(List<Vector3> points)
        {
            float metres = 0f;
            for (int i = 1; i < points.Count; i++) metres += (points[i] - points[i - 1]).To2D().magnitude;
            return metres;
        }

        private static AimQuote Quote(float from)
        {
            AimState state = aim;
            var budget = new TurnBudget();
            string id = state.Unit.UniqueId;
            bool ownTurn = budget.IsActing(id);
            float remaining = Math.Max(0f, budget.RemainingSeconds(id)) * budget.SpeedMetresPerSecond(id);
            CombatMode mode = FlightInput.CurrentCombatMode();
            string other = !FlightApi.IsHeldAirborne(state.Unit) ? "the character is not airborne"
                : FlightSourceRegistry.ActiveSource(state.Unit) == null ? FlightController.SourceEndedDuring
                : mode == CombatMode.RealTime ? "flight orders are not available in real-time combat"
                : null;
            return AimPlan.Quote(from, state.Target, state.RouteMetres, state.RouteProblem, mode, ownTurn, remaining, other);
        }

        /// <summary>Why the aim no longer applies (the preview is cleared), or null.</summary>
        private static string Invalidated()
        {
            AimState state = aim;
            if (state.Unit == null || state.Unit.Destroyed) return "flight order cancelled: the character is gone";
            if (!FlightApi.IsHeldAirborne(state.Unit)) return "flight order cancelled: the character is not airborne";
            if (!ReferenceEquals(Flyer(), state.Unit)) return "flight order cancelled: the selection changed";
            if (FlightInput.CurrentCombatMode() != state.Mode) return "flight order cancelled: the combat mode changed";
            if (!ReferenceEquals(new TurnBudget().TurnIdentity(state.Unit.UniqueId), state.Turn)) return "flight order cancelled: the turn changed";
            if (FlightSourceRegistry.ActiveSource(state.Unit) == null) return "flight order cancelled: " + FlightController.SourceEndedDuring;
            return null;
        }

        private sealed class PendingDescent
        {
            public UnitEntityData Unit;
            public UnitMoveTo Move;
            public Vector3 Destination;
            public float Target;
        }

        private static PendingDescent descent;

        private static void Commit()
        {
            AimState state = aim;
            UnitEntityData unit = state.Unit;
            float? from = FlightApi.OwnedAltitude(unit);
            // Revalidated at the click: the bound unit, the route from where it is now, the height, the source, the turn and
            // the movement left (Invalidated ran this frame; the quote is recomputed now).
            AimQuote quote = from.HasValue ? Quote(from.Value) : AimPlan.Quote(0f, state.Target, 0f, null, FlightInput.CurrentCombatMode(), false, 0f, "the character is not airborne");
            state.Quote = quote;
            if (!quote.Allowed)
            {
                OrdersRefused++;
                string refused = unit.CharacterName + ": cannot fly there: " + quote.Refusal + ".";
                LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + refused;
                FlightInput.ShowMessage(refused);
                Draw();
                return; // the preview stays, so a valid plan can follow at once
            }

            List<Vector3> route = state.Route == null ? null : new List<Vector3>(state.Route);
            Vector3 destination = state.Ground;
            float target = state.Target;
            Clear(null);
            string outcome;
            switch (quote.Sequence)
            {
                case AimSequence.VerticalOnly:
                    outcome = FlightInput.Describe(FlightApi.ExecuteTo(unit, target, from));
                    break;
                case AimSequence.ClimbThenMove:
                {
                    ControlResult climb = FlightApi.ExecuteTo(unit, target, from);
                    outcome = FlightInput.Describe(climb);
                    if (climb.Accepted) outcome = Move(unit, route, destination) + " " + outcome;
                    break;
                }

                case AimSequence.MoveThenDescend:
                {
                    UnitMoveTo move = MoveCommand(unit, route, destination);
                    descent = new PendingDescent { Unit = unit, Move = move, Destination = destination, Target = target };
                    outcome = "moving, then descending to " + target.ToString("0.0") + " m.";
                    break;
                }

                default:
                    outcome = Move(unit, route, destination);
                    break;
            }

            OrdersCommitted++;
            LastOrder = unit.CharacterName + "|" + quote.Sequence + "|" + outcome;
            FlightInput.ShowMessage(unit.CharacterName + ": " + outcome);
        }

        private static string Move(UnitEntityData unit, List<Vector3> route, Vector3 destination)
        {
            MoveCommand(unit, route, destination);
            return "moving.";
        }

        // The native move order on the previewed route: the game moves the unit along it at its carrier height and, in
        // turn-based combat, charges the distance walked.
        private static UnitMoveTo MoveCommand(UnitEntityData unit, List<Vector3> route, Vector3 destination)
        {
            var move = new UnitMoveTo(destination, 0.3f);
            if (route != null && route.Count >= 2) move.ForcedPath = new ForcedPath(route);
            unit.Commands.Run(move);
            return move;
        }

        // The descent after a move: made when the move arrived; an interrupted move (stopped away from its destination) skips
        // it, and the movement actually walked is what the game charged.
        private static void TickPendingDescent()
        {
            PendingDescent pending = descent;
            if (pending == null) return;
            if (pending.Unit == null || pending.Unit.Destroyed || !FlightApi.IsHeldAirborne(pending.Unit))
            {
                descent = null;
                return;
            }

            if (pending.Move != null && !pending.Move.IsFinished) return;
            descent = null;
            float? now = FlightApi.OwnedAltitude(pending.Unit);
            if ((pending.Unit.Position - pending.Destination).To2D().magnitude > 0.6f)
            {
                string text = pending.Unit.CharacterName + ": the move was interrupted; the descent was not made.";
                LastOrder = pending.Unit.CharacterName + "|MoveThenDescend|" + text;
                FlightInput.ShowMessage(text);
                return;
            }

            ControlResult result = FlightApi.ExecuteTo(pending.Unit, pending.Target, now);
            LastOrder = pending.Unit.CharacterName + "|MoveThenDescend|" + FlightInput.Describe(result);
            FlightInput.ShowMessage(pending.Unit.CharacterName + ": " + FlightInput.Describe(result));
        }

        /// <summary>Whether a descent waits for its move to finish.</summary>
        public static bool DescentPending => descent != null;

        /// <summary>Discards the aim and its preview (free); a reason is shown when there is one.</summary>
        internal static void Clear(string reason)
        {
            if (aim == null) return;
            aim = null;
            HidePreview();
            if (reason != null) FlightInput.ShowMessage(reason + ".");
        }

        /// <summary>Flight disabled or unloading: the aim, its preview and any descent are dropped.</summary>
        internal static void Reset()
        {
            Clear(null);
            descent = null;
            holdUntilRelease = false;
            injected = null;
            DestroyPreview();
        }

        // --- preview ---------------------------------------------------------------------------------------------------

        private static readonly Color Legal = new Color(0.25f, 1f, 0.35f, 0.95f);
        private static readonly Color Refused = new Color(1f, 0.3f, 0.25f, 0.95f);
        private static GameObject previewRoot;
        private static LineRenderer routeLine, verticalLine, ringLine, endLine;

        private static LineRenderer NewLine(string name, float width)
        {
            var child = new GameObject(name);
            child.transform.SetParent(previewRoot.transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/Internal-Colored");
            if (shader != null) line.material = new Material(shader);
            line.startWidth = width;
            line.endWidth = width;
            line.useWorldSpace = true;
            line.positionCount = 0;
            return line;
        }

        private static void EnsurePreview()
        {
            if (previewRoot != null) return;
            previewRoot = new GameObject("KingmakerFlight.AimPreview");
            UnityEngine.Object.DontDestroyOnLoad(previewRoot);
            routeLine = NewLine("Route", 0.08f);
            verticalLine = NewLine("Vertical", 0.06f);
            ringLine = NewLine("GroundRing", 0.06f);
            ringLine.loop = true;
            endLine = NewLine("Endpoint", 0.06f);
        }

        private static void Draw()
        {
            AimState state = aim;
            if (state == null) return;
            EnsurePreview();
            previewRoot.SetActive(true);
            Color color = state.Quote.Allowed ? Legal : Refused;
            foreach (LineRenderer line in new[] { routeLine, verticalLine, ringLine, endLine })
            {
                line.startColor = color;
                line.endColor = color;
            }

            Vector3 ground = state.Ground;
            List<Vector3> route = state.Route ?? new List<Vector3>();
            routeLine.positionCount = route.Count;
            for (int i = 0; i < route.Count; i++) routeLine.SetPosition(i, route[i] + Vector3.up * 0.05f);
            Vector3 top = ground + Vector3.up * state.Target;
            verticalLine.positionCount = 2;
            verticalLine.SetPosition(0, ground + Vector3.up * 0.05f);
            verticalLine.SetPosition(1, top);
            const int segments = 24;
            ringLine.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                ringLine.SetPosition(i, ground + new Vector3(Mathf.Cos(angle) * 0.45f, 0.05f, Mathf.Sin(angle) * 0.45f));
            }

            endLine.positionCount = 4;
            endLine.SetPosition(0, top + new Vector3(-0.35f, 0f, 0f));
            endLine.SetPosition(1, top + new Vector3(0.35f, 0f, 0f));
            endLine.SetPosition(2, top + new Vector3(0f, 0f, 0.35f));
            endLine.SetPosition(3, top + new Vector3(0f, 0f, -0.35f));
        }

        private static void HidePreview()
        {
            if (previewRoot != null) previewRoot.SetActive(false);
        }

        private static void DestroyPreview()
        {
            if (previewRoot != null) UnityEngine.Object.Destroy(previewRoot);
            previewRoot = null;
        }

        private static GUIStyle labelStyle, hintStyle;

        /// <summary>The endpoint label and the one-line hint (IMGUI).</summary>
        internal static void DrawGui()
        {
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = false };
                hintStyle.normal.textColor = Color.white;
                labelStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            }

            AimState state = aim;
            if (state == null)
            {
                if (!GamepadFlightInput.Available && Flyer() != null)
                {
                    var hint = new GUIContent("Flight: hold Shift to aim a move and a height");
                    Vector2 size = hintStyle.CalcSize(hint);
                    GUI.Box(new Rect((Screen.width - size.x) / 2f - 8f, Screen.height - 218f, size.x + 16f, size.y + 6f), hint, hintStyle);
                }

                return;
            }

            var line = new GUIContent(AimGesture.Hint);
            Vector2 lineSize = hintStyle.CalcSize(line);
            GUI.Box(new Rect((Screen.width - lineSize.x) / 2f - 8f, Screen.height - 218f, lineSize.x + 16f, lineSize.y + 6f), line, hintStyle);
            Camera camera = Camera.main;
            if (camera == null) return;
            Vector3 screen = camera.WorldToScreenPoint(state.Ground + Vector3.up * (state.Target + 0.4f));
            if (screen.z <= 0f) return;
            labelStyle.normal.textColor = state.Quote.Allowed ? Legal : Refused;
            var label = new GUIContent(AimPlan.Label(state.Quote));
            Vector2 labelSize = labelStyle.CalcSize(label);
            GUI.Box(new Rect(screen.x - labelSize.x / 2f - 6f, Screen.height - screen.y - labelSize.y - 6f, labelSize.x + 12f, labelSize.y + 6f), label, labelStyle);
        }
    }
}
