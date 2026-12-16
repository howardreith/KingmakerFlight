using System;
using System.Collections;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PadFeeCases(UnitEntityData a, TurnController turn)
        {
            InstallPadEdges(a);
            SetRemainingMetres(a, turn, 12f);
            string setup = product.TrySetAltitude(a, 4.5f);
            yield return VirtualPad.Hold(PadOpen, 0.75f);
            SetRemainingMetres(a, turn, 12f); // separate approach after the setup climb
            int before = PadMoves.Count;
            yield return AimWithStick(a, 4f);
            float[] target = product.AimGround;
            string approach = product.AimLabel;
            if (product.AimAllowed) yield return VirtualPad.Press(PadOk);
            yield return Seconds(3f);
            bool established = setup == null && ReachedStep(a, 4.5f) && PadMoves.Count == before + 1
                && PadDistance(a, target) < 0.15f && product.TravelHeadingOf(a) != null && ReferenceEquals(turn, CurrentTurn);
            Check("pad incoming: level approach", established, new JObject { ["setup"] = setup, ["approach"] = approach, ["message"] = product.PlayerMessage,
                ["height"] = product.OwnedAltitude(a), ["moves"] = PadMoves.Count - before, ["error"] = PadDistance(a, target) });
            if (!established) yield break;
            yield return FeeLanding(a, turn, false);
            if (ReachedStep(a, 4.5f)) yield return FeeLanding(a, turn, true);
        }

        private IEnumerator FeeLanding(UnitEntityData a, TurnController turn, bool generous)
        {
            Focus(a);
            float allowance = generous ? 10f : 5f;
            SetRemainingMetres(a, turn, allowance);
            yield return Seconds(0.6f);
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], moves = PadMoves.Count, lands = PadEdges.Lands;
            float fee = product.BendChargedMetres;
            Vector3 start = a.Position;
            PadAxes.Left = (generous ? Vector2.down : Vector2.right) * 0.52f;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (PadDistance(a, product.AimGround) >= 2.75f) break;
            }
            PadAxes.Left = Vector2.zero;
            yield return Seconds(0.65f);
            float[] parts = product.AimPilotParts, ground = product.AimGround;
            float path = RouteLength(product.AimPreviewRoute), quote = product.AimCostMetres ?? -1f;
            float moved = turn.TimeMoved, speed = a.CurrentSpeedMps, atY = -1f;
            var row = new JObject { ["display"] = product.AimLabel, ["budget"] = Balance(turn), ["quote"] = quote,
                ["price"] = parts == null ? null : new JArray(parts), ["path"] = path };
            bool allowed = product.AimAllowed && product.AimPreviewDrawn && parts != null && Math.Abs(parts[7] - 90f) < 8f
                && Math.Abs(quote - path - 1.524f) < 0.01f && Math.Abs(Balance(turn) - allowance) < 0.002f && rolls == product.PilotCheckCounts[0];
            // Arm before approval, sample before the product poll and never
            // substitute movement, a fee, a route answer or a budget at Y.
            int answered = VirtualPad.ReadsAnswered.TryGetValue(PadLand, out int prior) ? prior : 0;
            PadEdges.Watch = () =>
            {
                float distance = (a.Position - start).To2D().magnitude;
                if (distance < 0.05f || turn.TimeMoved <= moved + 0.01f) return;
                PadEdges.Watch = null;
                atY = Balance(turn);
                row["atY"] = atY;
                row["landing"] = PadEdges.LandingLine(product);
                row["alreadyPaid"] = product.BendChargedMetres - fee;
                row["distanceAtY"] = distance;
                VirtualPad.ThisPoll(PadLand);
            };
            if (allowed) yield return VirtualPad.Press(PadOk);
            for (int i = 0; i < 150 && atY < 0; i++) yield return null;
            PadEdges.Watch = null;
            yield return Frames(2);
            row["message"] = product.PlayerMessage;
            yield return Seconds(2.7f);
            float paid = product.BendChargedMetres - fee, walk = (turn.TimeMoved - moved) * speed;
            float spent = allowance - Balance(turn), landing = PadEdges.Lands == lands ? 0f : PadEdges.PricePaid;
            float error = PadDistance(a, ground);
            row["walk"] = walk;
            row["fee"] = paid;
            row["chargedLanding"] = landing;
            row["landingCalls"] = PadEdges.Lands - lands;
            row["spent"] = spent;
            row["left"] = Balance(turn);
            row["error"] = error;
            row["moves"] = PadMoves.Count - moves;
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["height"] = product.OwnedAltitude(a);
            row["yReads"] = VirtualPad.ReadsAnswered.TryGetValue(PadLand, out int reads) ? reads - answered : 0;
            Check("pad earned fee: " + (generous ? "land" : "continue level"), allowed && (int)row["yReads"] > 0
                && atY >= 4.5f && (atY - 1.524f >= 4.5f) == generous && (float)row["alreadyPaid"] == 0f
                && ReferenceEquals(turn, CurrentTurn) && PadMoves.Count == moves + 1 && product.AimOrdersCommitted == orders + 1
                && product.PilotCheckCounts[0] == rolls + 1 && Math.Abs(paid - 1.524f) < 0.002f
                && Balance(turn) >= 0 && Math.Abs(spent - walk - paid - landing) < 0.002f
                && (generous ? LandedState(a) && PadEdges.Lands == lands + 1 && Math.Abs(landing - 4.5f) < 0.002f && error > 1f
                    : ReachedStep(a, 4.5f) && PadEdges.Lands == lands && error < 0.15f
                    && ((string)row["message"] ?? "").Contains("not enough")), row);
        }
    }
}
