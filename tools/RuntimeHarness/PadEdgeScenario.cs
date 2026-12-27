using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Console;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.TurnBasedMode;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private const int PadLand = (int)RewiredActionType.Func02;

        // Observe the panel transaction separately from walk and glide settlement.
        // The only substituted hit is a miss. Every valid point still comes from the stick.
        private static class PadEdges
        {
            public static bool Miss;
            public static Action Sample, Watch;

            public static void Poll()
            {
                Watch?.Invoke();
                if (Sample == null || !VirtualPad.InjectedThisFrame) return;
                Action read = Sample;
                Sample = null;
                read();
            }
            public static int Misses, Writes, Lands;
            public static float Height, PricePaid, Before;
            public static string Line;
            // Every settlement line recorded since the trial began (R13-F1: the landing's record replaces the glide's as the last).
            public static readonly System.Collections.Generic.List<string> Settled = new System.Collections.Generic.List<string>();
            public static void Settlement(string line) => Settled.Add(line);
            public static UnitEntityData Flyer;
            public static ProductAccess Access;

            public static Vector3? InvalidHit, LastHit;

            // Only the disconnected triangle and a miss are supplied. Reachable
            // targets use the controller cursor and the native hit dispatcher.
            public static int HitFrame;
            public static void Observed(Vector3? __result)
            {
                LastHit = __result;
                HitFrame = Time.frameCount;
            }

            public static bool Hit(ref Vector3? __result)
            {
                if (InvalidHit.HasValue) { __result = InvalidHit; return false; }
                if (!Miss) return true;
                Misses++;
                return false;
            }

            public static void Wrote(string __result)
            {
                if (__result == null) Writes++;
            }

            public static void Landing()
            {
                Lands++;
                Height = Access.OwnedAltitude(Flyer) ?? -1f;
                Line = LandingLine(Access);
                Before = Balance(CurrentTurn);
            }

            public static void Landed() => PricePaid = Before - Balance(CurrentTurn);

            public static string LandingLine(ProductAccess access) => (string)access.Assembly.GetType("KingmakerFlight.Native.FlightPanel")
                .GetProperty("PadLanding", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null, null);
        }

        private static float Balance(TurnController turn) => turn == null ? -1f : turn.GetRemainingTime() * turn.Unit.CurrentSpeedMps;

        private void InstallPadEdges(UnitEntityData a)
        {
            PadEdges.Flyer = a;
            PadEdges.Access = product;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
            var aimType = product.Assembly.GetType("KingmakerFlight.Native.FlightAim");
            var poll = aimType.GetMethod("Poll", flags);
            var hit = aimType.GetMethod("MovementGroundAt", flags);
            var land = product.Assembly.GetType("KingmakerFlight.Native.FlightPanel").GetMethod("Land", flags);
            var write = product.ApiType.GetMethod("FollowTrajectory", flags);
            var settle = product.ApiType.GetMethod("RecordContinuousSettlement", flags);
            HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(PadEdges).GetMethod(name));
            harmony.Patch(poll, Hook(nameof(PadEdges.Poll)), null);
            harmony.Patch(hit, Hook(nameof(PadEdges.Hit)), Hook(nameof(PadEdges.Observed)));
            harmony.Patch(write, null, Hook(nameof(PadEdges.Wrote)));
            harmony.Patch(land, Hook(nameof(PadEdges.Landing)), Hook(nameof(PadEdges.Landed)));
            harmony.Patch(settle, Hook(nameof(PadEdges.Settlement)), null);
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("padEdges", () =>
            {
                PadEdges.Miss = false;
                PadEdges.InvalidHit = null;
                RouteAnswer.AtAnswer = PadEdges.Watch = PadEdges.Sample = null;
                foreach (var method in new[] { hit, land, write, poll, settle }) harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            }));
        }

        private string PadLines() => string.Join(" | ", product.ReadoutLines() ?? new string[0]);

        private IEnumerator PadEdgeExploration(UnitEntityData a)
        {
            InstallPadEdges(a);
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            Vector3 start = a.Position;
            var cross = new JArray();
            foreach (string kind in new[] { "edit", "retain", "stop" })
            {
                yield return AimWithStick(a, 2.4f);
                if (kind != "edit") yield return VirtualPad.Press(PadUp);
                int hits = PadEdges.Misses;
                if (kind == "edit")
                {
                    PadEdges.Sample = () => { PadEdges.Miss = true; PadAxes.Left = Vector2.right * 0.7f; };
                    yield return VirtualPad.Press(PadUp);
                }
                else
                {
                    PadEdges.Miss = true;
                    PadAxes.Left = Vector2.right * 0.7f;
                    yield return Frames(3);
                }
                PadAxes.Left = Vector2.zero;
                yield return Frames(3);
                bool off = !product.AimActive && PadEdges.Misses > hits;
                string hint = PadLines();
                yield return VirtualPad.Press(PadOk);
                if (kind == "stop") Game.Instance.UI.SelectionManager.Stop();
                yield return Frames(5);
                PadEdges.Miss = false;
                yield return AimWithStick(a, 2.4f);
                float expected = kind == "stop" ? 0.5f : 1.5f;
                bool pass = off && product.AimAllowed && product.AimTarget == expected && hint.Contains("B cancel")
                    && !hint.Contains("A fly") && PadLines().Contains("A fly");
                cross.Add(new JObject { ["case"] = kind, ["miss"] = off, ["cross"] = hint, ["floor"] = PadLines(),
                    ["target"] = product.AimTarget, ["expected"] = expected, ["ok"] = pass });
                yield return VirtualPad.Press(PadBack);
                yield return Frames(5);
            }
            Check("pad cross: miss, edit, retain and genuine Stop", cross.All(x => (bool)x["ok"]) && product.AimOrdersCommitted == orders
                && moves == PadMoves.Count && rolls == product.PilotCheckCounts[0] && ReachedStep(a, 0.5f), new JObject { ["cases"] = cross });

            // Stationary cancel and close, then repeat with the same deflection throughout both presses.
            yield return VirtualPad.Press(PadUp);
            yield return VirtualPad.Press(PadBack);
            bool stationary = !product.AimActive && product.GamepadModeOpen;
            yield return VirtualPad.Press(PadBack);
            stationary &= !product.GamepadModeOpen && !product.GamepadLayerHeld;
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            PadAxes.Left = Vector2.right * 0.70f;
            yield return Frames(15);
            bool aiming = product.AimActive;
            yield return VirtualPad.Press(PadBack);
            bool cancelled = !product.AimActive && product.GamepadModeOpen;
            yield return VirtualPad.Press(PadBack);
            yield return Frames(4);
            string closing = PadLines();
            bool protectedStick = product.GamepadLayerHeld && !product.AimActive && !ProbeAxis(0, PadAxes.Left);
            PadAxes.Left = Vector2.zero;
            yield return Frames(6);
            bool closed = !product.GamepadModeOpen && !product.GamepadLayerHeld;
            float drift = (a.Position - start).To2D().magnitude;
            bool quiet = drift < 0.01f && orders == product.AimOrdersCommitted && moves == PadMoves.Count;
            if (!closed) yield return VirtualPad.Press(PadBack); // cleanup only, never credited
            int count = PadMoves.Count;
            for (int i = 0; i < 8; i++) { ProbeAxis(0, Vector2.right * 0.8f); yield return null; }
            ProbeAxis(0, Vector2.zero);
            yield return Frames(6);
            Check("pad close: two presses, no drift and deliberate walk after release", stationary && aiming && cancelled
                && protectedStick && closed && quiet && closing.Contains("release") && PadMoves.Count > count,
                new JObject { ["stationary"] = stationary, ["aiming"] = aiming, ["cancelled"] = cancelled,
                    ["hint"] = closing, ["protected"] = protectedStick, ["closed"] = closed, ["drift"] = drift,
                    ["quiet"] = quiet, ["deliberateWalks"] = PadMoves.Count - count });
        }

        private IEnumerator PadMovingLanding(UnitEntityData a, TurnController turn, bool rising)
        {
            SetRemainingMetres(a, turn, 12f);
            if (!product.GamepadModeOpen) yield return VirtualPad.Hold(PadOpen, 0.75f);
            if (!product.OwnedAltitude(a).HasValue)
            {
                yield return VirtualPad.Press(PadUp);
                yield return Frames(5);
                yield return VirtualPad.Press(PadOk);
                yield return Seconds(0.8f);
            }
            if (!rising)
            {
                SetRemainingMetres(a, turn, 12f);
                // Establish enough height for a descending flight.
                yield return VirtualPad.Press(PadUp);
                yield return VirtualPad.Press(PadUp);
                yield return Frames(5);
                yield return VirtualPad.Press(PadOk);
                yield return Seconds(0.8f);
                // The climb charges its earned share as it moves (795bbbbd); the trial's balance is set once it has ended (s17-s4b).
                yield return HeightSettled(a, 6f);
            }
            Focus(a);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.6f);
            float moved = turn.TimeMoved, speed = a.CurrentSpeedMps;
            float from = product.OwnedAltitude(a) ?? -1f;
            Vector3 start = a.Position;
            int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            int settled = product.Settlements, lands = PadEdges.Lands, writes = PadEdges.Writes;
            PadEdges.Settled.Clear();
            yield return AimWithStick(a, 5.5f);
            yield return VirtualPad.Press(rising ? PadUp : PadDown);
            yield return VirtualPad.Press(rising ? PadUp : PadDown);
            yield return Frames(6);
            float distance = PadDistance(a, product.AimGround), initial = Balance(turn);
            var data = new JObject { ["start"] = from, ["distance"] = distance, ["quote"] = product.AimCostMetres,
                ["budget"] = initial, ["target"] = product.AimTarget, ["label"] = product.AimLabel };
            // A bent path can be longer than the chord to the interruption.
            // Sample the actual horizontal path independently of the turn debit.
            Vector3 previous = start;
            float travelled = 0f;
            PadEdges.Watch = () =>
            {
                travelled += (a.Position - previous).To2D().magnitude;
                previous = a.Position;
            };
            yield return VirtualPad.Press(PadOk);
            for (int i = 0; i < 200 && (a.Position - start).To2D().magnitude < distance * 0.38f; i++) yield return null;
            float shown = -1f;
            int atPress = -1, walksAtPress = -1;
            PadEdges.Sample = () =>
            {
                shown = product.OwnedAltitude(a) ?? -1f;
                atPress = PadEdges.Writes;
                walksAtPress = PadMoves.Count;
                data["line"] = PadEdges.LandingLine(product);
                data["yBudget"] = Balance(turn);
                data["distanceAtY"] = (a.Position - start).To2D().magnitude;
                data["priorHeight"] = from;
            };
            yield return VirtualPad.Press(PadLand);
            Vector3 end = a.Position;
            data["action"] = product.PanelActions.LastOrDefault();
            yield return Seconds(1.2f);
            // The landing moves on game time since 0.1.5 (795bbbbd): it is read once the height has settled.
            yield return HeightSettled(a, 6f);
            bool landed = LandedState(a);
            float travel = (a.Position - start).To2D().magnitude;
            PadEdges.Watch = null;
            data["sampledWalk"] = travelled;
            // The walk, the height earned before Y (a climb at twice the rise, 74875ce3; a descent at 1) and the landing.
            float spend = initial - Balance(turn), expected = travelled + (shown > from ? 2f : 1f) * Math.Abs(shown - from) + shown;
            data["shown"] = shown;
            data["atPanel"] = PadEdges.Height;
            data["chargedLanding"] = PadEdges.PricePaid;
            float delayed = PadEdges.Before - PadEdges.PricePaid - Balance(turn);
            float native = (turn.TimeMoved - moved) * speed;
            data["nativeWalk"] = native;
            data["afterPanel"] = delayed;
            // Native walk ticks and credited path progress need not coincide.
            // The settlement includes any progress debit in addition to height.
            string account = product.LastSettlement ?? "";
            float extra = Field(account, "charged=") + Field(account, "arrivalWalk=");
            data["earnedHeight"] = Math.Abs(shown - from);
            data["extraPaid"] = extra;
            data["reconciled"] = native + extra + Field(account, "bends=") + PadEdges.PricePaid;
            data["beforePanel"] = PadEdges.Before;
            data["panelLine"] = PadEdges.Line;
            data["landed"] = landed;
            data["landingCalls"] = PadEdges.Lands - lands;
            data["writesBefore"] = atPress - writes;
            data["writesSince"] = PadEdges.Writes - atPress;
            data["travel"] = travel;
            data["spent"] = spend;
            data["expected"] = expected;
            data["balance"] = Balance(turn);
            data["laterMotion"] = (a.Position - end).To2D().magnitude;
            data["settlements"] = product.Settlements - settled;
            data["account"] = product.LastSettlement;
            data["settlementLines"] = new JArray(PadEdges.Settled.Cast<object>().ToArray());
            var ledger = MovingLandLedger.Judge(PadEdges.Settled, native, shown, spend);
            data["ledgerProblems"] = new JArray(ledger.Cast<object>().ToArray());
            data["commands"] = PadMoves.Count - moves;
            data["commandsAtY"] = walksAtPress - moves;
            data["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
            Check("pad moving land: " + (rising ? "ascent" : "descent"), (bool)data["sameTurn"] && initial > 11.99f
                && distance > 4f && travel > 1f && travel < distance - 0.5f && atPress > writes && PadEdges.Writes == atPress
                && (rising ? shown > from + 0.1f : shown < from - 0.1f) && Math.Abs(shown - PadEdges.Height) < 0.001f
                && (string)data["line"] == PadEdges.Line && ledger.Count == 0
                && landed && LandedState(a) && PadEdges.Lands == lands + 1 && product.Settlements == settled + 2
                && product.AimOrdersCommitted == orders + 1 && product.PilotCheckCounts[0] == rolls && walksAtPress > moves && PadMoves.Count == walksAtPress
                && !a.View.MovementAgent.IsReallyMoving && (float)data["laterMotion"] < 0.01f && Math.Abs(expected - spend) < 0.15f, data);
            // Restore a failed trial to the same initial state for the next observation.
            if (!LandedState(a))
            {
                Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(0.6f);
                SetRemainingMetres(a, turn, 6f);
                yield return VirtualPad.Press(PadLand);
                yield return Seconds(0.5f);
            }
        }

        private IEnumerator PadLandingCases(UnitEntityData a, TurnController turn)
        {
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            SetRemainingMetres(a, turn, 0.1f);
            yield return Frames(5);
            int lands = PadEdges.Lands;
            string refusal = PadEdges.LandingLine(product);
            int reads = VirtualPad.ReadsAnswered.TryGetValue(PadLand, out int before) ? before : 0;
            yield return VirtualPad.Press(PadLand);
            Check("pad short land: refusal retained height and budget", ReachedStep(a, 0.5f) && PadEdges.Lands == lands
                && VirtualPad.ReadsAnswered[PadLand] > reads && (product.PlayerMessage ?? "").Contains("not enough")
                && Math.Abs(Balance(turn) - 0.1f) < 0.002f && ReferenceEquals(turn, CurrentTurn) && refusal.Contains("refused"),
                new JObject { ["line"] = refusal, ["balance"] = Balance(turn), ["height"] = product.OwnedAltitude(a) });
            yield return PadMovingLanding(a, turn, true);
            yield return PadMovingLanding(a, turn, false);
            if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
            yield return Frames(5);
        }

        private IEnumerator PadStepCases(UnitEntityData a, TurnController turn)
        {
            InstallPadEdges(a);
            var log = new JArray();
            bool ok = true;
            foreach (string phase in new[] { "selected", "pending", "taken" })
            {
                if (log.Count > 0)
                {
                    TurnController previous = turn;
                    yield return EndTurn(turn);
                    turn = null;
                    yield return FlyerTurn(a, previous, t => turn = t);
                }
                if (turn == null || !ReferenceEquals(turn, CurrentTurn)) { ok = false; break; }
                Select(a);
                Focus(a);
                yield return Seconds(0.6f);
                SetRemainingMetres(a, turn, 12f);
                float ordinary = Balance(turn);
                bool original = turn.ModifyMovementLimitValue;
                if (phase != "pending") turn.ModifyMovementLimit(true);
                yield return Frames(4);
                float travel = 0f;
                if (phase == "taken" && turn.EnabledFiveFootStep)
                {
                    // Only the setup step is a harness-issued walk. No Flight order is inferred from it.
                    Vector3 start = a.Position;
                    a.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(GroundOf(a) + AwayFromCamera(a) * 1.2f), 0.3f));
                    yield return Seconds(2f);
                    travel = (a.Position - start).To2D().magnitude;
                    turn.ModifyMovementLimit(original);
                    yield return Frames(5);
                }
                yield return VirtualPad.Hold(PadOpen, 0.75f);
                foreach (bool combined in new[] { false, true })
                {
                    if (phase == "pending") turn.ModifyMovementLimit(false);
                    yield return Frames(6);
                    Focus(a);
                    yield return Frames(5);
                    yield return AimWithStick(a, 2.65f);
                    if (combined) yield return VirtualPad.Press(PadUp);
                    yield return Frames(5);
                    Vector3 from = a.Position;
                    int moves = PadMoves.Count, rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted;
                    float? height = product.OwnedAltitude(a);
                    float balance = Balance(turn);
                    bool wasAllowed = product.AimAllowed;
                    var row = new JObject { ["phase"] = phase, ["combined"] = combined, ["ordinary"] = ordinary,
                        ["turn"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(turn), ["stepTravel"] = travel,
                        ["enabled"] = turn.EnabledFiveFootStep, ["stepMetres"] = turn.MetersMovedByFiveFootStep,
                        ["stepTime"] = turn.TimeMovedByFiveFootStep, ["label"] = product.AimLabel, ["hint"] = PadLines(),
                        ["quote"] = product.AimCostMetres, ["allowed"] = wasAllowed, ["balance"] = balance, ["height"] = height,
                        ["target"] = product.AimTarget, ["distance"] = PadDistance(a, product.AimGround) };
                    bool changed = false;
                    if (phase == "pending") RouteAnswer.AtAnswer = () =>
                    {
                        if (!product.AimCommitPending) return;
                        turn.ModifyMovementLimit(true);
                        changed = turn.EnabledFiveFootStep;
                    };
                    int reads = VirtualPad.ReadsAnswered.TryGetValue(PadOk, out int prior) ? prior : 0;
                    PadEdges.Sample = () =>
                    {
                        row["aBudget"] = Balance(turn);
                        row["aSameTurn"] = ReferenceEquals(CurrentTurn, turn);
                        row["aStep"] = turn.EnabledFiveFootStep;
                        row["aStepMetres"] = turn.MetersMovedByFiveFootStep;
                        row["aStepTime"] = turn.TimeMovedByFiveFootStep;
                    };
                    yield return VirtualPad.Press(PadOk);
                    yield return Seconds(0.8f);
                    RouteAnswer.AtAnswer = null;
                    string label = product.AimLabel ?? "";
                    row["aReads"] = VirtualPad.ReadsAnswered[PadOk] - reads;
                    row["waitingSwitch"] = changed;
                    row["after"] = label;
                    row["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
                    row["moves"] = PadMoves.Count - moves;
                    row["orders"] = product.AimOrdersCommitted - orders;
                    row["rolls"] = product.PilotCheckCounts[0] - rolls;
                    row["travel"] = (a.Position - from).To2D().magnitude;
                    row["spent"] = balance - Balance(turn);
                    row["endHeight"] = product.OwnedAltitude(a);
                    row["stepAfter"] = turn.MetersMovedByFiveFootStep;
                    bool expected = phase == "taken" ? travel > 0.5f && (float)row["stepMetres"] > 0.001f && label.Contains("after a five-foot step")
                        : (phase == "pending" ? changed && wasAllowed : (bool)row["enabled"]) && label.Contains("five-foot step mode");
                    bool pass = expected && (bool?)row["aSameTurn"] == true && Math.Abs((float)row["aBudget"] - 12f) < 0.002f
                        && Math.Abs((float)row["aStepMetres"] - turn.MetersMovedByFiveFootStep) < 0.001f && (int)row["aReads"] > 0 && (bool)row["sameTurn"] && !product.AimAllowed
                        && (phase == "pending" || !wasAllowed && !((string)row["hint"]).Contains("A fly"))
                        && Math.Abs(ordinary - 12f) < 0.002f && (float)row["distance"] > 2f && height.HasValue
                        && product.AimTarget == height + (combined ? 1f : 0f)
                        && PadMoves.Count == moves && product.PilotCheckCounts[0] == rolls && product.AimOrdersCommitted == orders
                        && product.OwnedAltitude(a) == height && (float)row["travel"] < 0.01f && Math.Abs((float)row["spent"]) < 0.002f;
                    row["pass"] = pass;
                    log.Add(row);
                    ok &= pass;
                    if (product.AimActive) yield return VirtualPad.Press(PadBack);
                    if (moves != PadMoves.Count) Game.Instance.UI.SelectionManager.Stop();
                    yield return Frames(6);
                }
                turn.ModifyMovementLimit(original);
                if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                yield return Frames(5);
            }
            Check("pad step: selected, pending and taken block both routes", ok && log.Count == 6,
                new JObject { ["cases"] = log });
        }

        private IEnumerator PadBend(UnitEntityData a, TurnController turn)
        {
            Focus(a);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.5f);
            float[] heading = product.TravelHeadingOf(a);
            int rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted, moves = PadMoves.Count;
            float fee = product.BendChargedMetres, budget = Balance(turn);
            PadAxes.Left = Vector2.right * 0.7f;
            for (int i = 0; i < 100; i++)
            {
                yield return null;
                if (PadDistance(a, product.AimGround) > 3f) break;
            }
            PadAxes.Left = Vector2.zero;
            yield return Seconds(0.65f);
            float[] parts = product.AimPilotParts;
            float[] ground = product.AimGround;
            float path = RouteLength(product.AimPreviewRoute);
            float price = product.AimCostMetres ?? -1f;
            var row = new JObject { ["heading"] = heading == null ? null : new JArray(heading),
                ["parts"] = parts == null ? null : new JArray(parts), ["path"] = path, ["quote"] = price,
                ["budget"] = budget, ["label"] = product.AimLabel, ["previewRolls"] = product.PilotCheckCounts[0] - rolls };
            bool allowed = product.AimAllowed && product.AimPreviewDrawn && heading != null && parts != null
                && Math.Abs(parts[3] - 1.524f) < 0.002f && parts[5] == 15f && parts[6] == 1f && Math.Abs(parts[7] - 90f) < 8f
                && Math.Abs(price - path - 1.524f) < 0.01f && Math.Abs(Balance(turn) - budget) < 0.002f && product.PilotCheckCounts[0] == rolls;
            allowed &= Forecast(row, budget, price, false);
            evidence.Shot("pilot-bend");
            if (allowed) yield return VirtualPad.Press(PadOk);
            else if (product.AimActive) yield return VirtualPad.Press(PadBack);
            yield return Seconds(3f);
            float charged = product.BendChargedMetres - fee;
            row["fee"] = charged;
            row["spent"] = budget - Balance(turn);
            row["left"] = Balance(turn);
            row["walkVariance"] = budget - Balance(turn) - charged - path;
            row["error"] = PadDistance(a, ground);
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["moves"] = PadMoves.Count - moves;
            Check("pad bend: one flown turn and one fee", allowed && ReferenceEquals(turn, CurrentTurn)
                && product.AimOrdersCommitted == orders + 1 && (int)row["rolls"] == 1 && (int)row["moves"] == 1
                && Math.Abs(charged - 1.524f) < 0.002f && Math.Abs((float)row["walkVariance"]) < 0.15f
                && (float)row["error"] >= 0f && (float)row["error"] < 0.15f && ReachedStep(a, 2.5f), row);
        }
    }
}
