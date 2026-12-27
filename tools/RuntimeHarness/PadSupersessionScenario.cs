using System;
using System.Collections;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using Pathfinding;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PadSupersession(UnitEntityData a, TurnController turn)
        {
            InstallPadEdges(a);
            SetRemainingMetres(a, turn, 12f);
            string setup = product.TrySetAltitude(a, 5f);
            yield return Seconds(0.6f);
            PadAxes.Left = Vector2.right * 0.7f;
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            string hint = PadLines();
            bool protectedOpen = product.GamepadModeOpen && !product.AimActive && !ProbeAxis(0, PadAxes.Left);
            PadAxes.Left = Vector2.zero;
            yield return Frames(6);
            Check("pad neutral: deflected opener", setup == null && ReachedStep(a, 5f) && protectedOpen && !product.AimActive
                && hint.Contains("release") && !hint.Contains("B close"), new JObject { ["hint"] = hint, ["protected"] = protectedOpen,
                    ["setup"] = setup, ["height"] = product.OwnedAltitude(a) });
            if (setup != null || !ReachedStep(a, 5f)) yield break;
            yield return WaitingLanding(a, turn, "refused", 4f);
            yield return WaitingLanding(a, turn, "no Y", 4f);
            yield return RefuseMoving(a, turn);
            yield return WaitingLanding(a, turn, "land", 8f);
        }

        // Hold the actual completed path across the Y poll. Replay the original
        // request delegate so the normal request number and identity guards run.
        private IEnumerator WaitingLanding(UnitEntityData a, TurnController turn, string name, float allowance)
        {
            bool press = name != "no Y", land = name == "land";
            Focus(a);
            SetRemainingMetres(a, turn, allowance);
            yield return Seconds(0.5f);
            int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            int lands = PadEdges.Lands, markers = product.AimOrderMarkersShown;
            Vector3 start = a.Position;
            yield return AimWithStick(a, 2.65f);
            float[] target = product.AimGround;
            float quote = product.AimCostMetres ?? -1f, budget = Balance(turn);
            bool shown = product.AimAllowed && product.AimPreviewDrawn && product.AimTarget == 5f && ReachedStep(a, 5f)
                && quote > 2.4f && quote < 4f;
            var data = new JObject { ["display"] = product.AimLabel, ["quote"] = quote, ["budget"] = budget,
                ["shown"] = shown, ["landing"] = PadEdges.LandingLine(product) };
            int requests = product.AimRouteRequests;
            float began = Time.realtimeSinceStartup;
            Path path = null;
            Delegate callback = null;
            RouteReplay.Callback = null;
            RouteAnswer.Capture = answer =>
            {
                if (path != null || answer == null || answer.error || answer.CompleteState != PathCompleteState.Complete
                    || answer.vectorPath == null || answer.vectorPath.Count < 2) return;
                path = answer;
                path.Claim(data);
                callback = RouteReplay.Callback;
            };
            bool pending, retired;
            float elapsed;
            try
            {
                RouteAnswer.Withheld = true;
                yield return VirtualPad.Press(PadOk);
                while (path == null && Time.realtimeSinceStartup - began < 0.85f) yield return null;
                pending = product.AimCommitPending && path != null && callback != null && product.AimRouteRequests == requests + 1
                    && product.AimOrdersCommitted == orders && moves == PadMoves.Count;
                data["waiting"] = pending;
                data["points"] = path?.vectorPath.Count;
                if (press) yield return VirtualPad.Press(PadLand);
                retired = !product.AimActive && !product.AimCommitPending;
                data["retired"] = retired;
                data["message"] = product.PlayerMessage;
                elapsed = Time.realtimeSinceStartup - began;
                data["seconds"] = elapsed;
                RouteAnswer.Withheld = false;
                if (callback != null && path != null) callback.DynamicInvoke(path);
            }
            finally
            {
                RouteAnswer.Capture = null;
                RouteAnswer.Withheld = false;
                path?.Release(data);
            }
            yield return Seconds(2.8f);
            yield return HeightSettled(a, 6f);
            float travel = (a.Position - start).To2D().magnitude, paid = budget - Balance(turn);
            data["requests"] = product.AimRouteRequests - requests;
            data["orders"] = product.AimOrdersCommitted - orders;
            data["moves"] = PadMoves.Count - moves;
            data["markers"] = product.AimOrderMarkersShown - markers;
            data["lands"] = PadEdges.Lands - lands;
            data["rolls"] = product.PilotCheckCounts[0] - rolls;
            data["height"] = product.OwnedAltitude(a);
            data["distance"] = travel;
            data["spent"] = paid;
            data["left"] = Balance(turn);
            string message = (string)data["message"] ?? "";
            // land: retired before its walk, the landing paid; a refused Land (6ac3fbd2) keeps the glide, so it is judged as flown.
            bool superseded = retired && (int)data["markers"] == 0 && travel < 0.01f && product.AimOrdersCommitted == orders
                && moves == PadMoves.Count && Math.Abs(paid - (land ? 5f : 0f)) < 0.002f && (land ? LandedState(a)
                    : ReachedStep(a, 5f) && message.Contains("not enough") && message.Contains("cancel"));
            bool flew = !retired && product.AimOrdersCommitted == orders + 1 && PadMoves.Count == moves + 1
                && travel > 2.4f && PadDistance(a, target) < 0.15f && Math.Abs(quote - paid) < 0.15f && ReachedStep(a, 5f);
            Check("pad waiting: " + name, shown && pending && elapsed < 1.5f && (int)data["requests"] == 1
                && !product.AimCommitPending && Math.Abs(budget - allowance) < 0.002f && ReferenceEquals(turn, CurrentTurn)
                && PadEdges.Lands - lands == (land ? 1 : 0) && rolls == product.PilotCheckCounts[0]
                && (land ? superseded : press ? flew && message.Contains("not enough") : flew), data);
        }

        private IEnumerator RefuseMoving(UnitEntityData a, TurnController turn)
        {
            Focus(a);
            // Enough for the shown course climbing 1 m at twice the rise (74875ce3), not for a landing from above 5 m on the way.
            SetRemainingMetres(a, turn, 5.6f);
            yield return Seconds(0.5f);
            Vector3 start = a.Position;
            int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            int settled = product.Settlements, lands = PadEdges.Lands, writes = PadEdges.Writes;
            yield return AimWithStick(a, 2.7f);
            yield return VirtualPad.Press(PadUp);
            yield return Frames(6);
            float[] goal = product.AimGround;
            float budget = Balance(turn), quote = product.AimCostMetres ?? -1f;
            bool shown = product.AimAllowed && product.AimTarget == 6f && ReachedStep(a, 5f);
            yield return VirtualPad.Press(PadOk);
            for (int i = 0; i < 160 && (a.Position - start).To2D().magnitude < 0.7f; i++) yield return null;
            float atY = -1f;
            int written = -1;
            PadEdges.Sample = () => { atY = product.OwnedAltitude(a) ?? -1f; written = PadEdges.Writes; };
            yield return VirtualPad.Press(PadLand);
            string reason = product.PlayerMessage;
            yield return Seconds(2.6f);
            yield return HeightSettled(a, 6f);
            float distance = (a.Position - start).To2D().magnitude, spend = budget - Balance(turn);
            float expected = distance + 2f * (atY - 5f);
            // 6ac3fbd2 (0.1.5): a refused Land keeps the legal glide, so the order goes on to its shown height and point at its quote
            // (s17-s4b: refused at 5.22 and 5.25 m, ended at 6.0 m, charged the quote).
            Check("pad moving refusal: a refused Land keeps the legal glide; the order finishes at its shown height and point, at its quote", shown && written > writes
                && atY > 5f && atY < 6f && ReachedStep(a, 6f) && (reason ?? "").Contains("not enough")
                && PadEdges.Lands == lands && product.AimOrdersCommitted == orders + 1 && PadMoves.Count == moves + 1
                && rolls == product.PilotCheckCounts[0] && product.Settlements == settled + 1 && ReferenceEquals(turn, CurrentTurn)
                && PadDistance(a, goal) < 0.15f && Math.Abs(spend - quote) < 0.15f,
                new JObject { ["budget"] = budget, ["quote"] = quote, ["heightAtY"] = atY, ["end"] = product.OwnedAltitude(a),
                    ["message"] = reason, ["laterWrites"] = PadEdges.Writes - written, ["walk"] = distance, ["spent"] = spend,
                    ["expected"] = expected, ["left"] = Balance(turn), ["settlements"] = product.Settlements - settled,
                    ["account"] = product.LastSettlement, ["lands"] = PadEdges.Lands - lands });
            SetRemainingMetres(a, turn, 12f);
            product.TrySetAltitude(a, 5f);
            yield return Seconds(0.6f);
        }
    }
}
