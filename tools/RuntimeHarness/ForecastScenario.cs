using System;
using System.Collections;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Independent of the product formatter. The turn supplies the opening
        // allowance, and the calling case checks the price against geometry.
        private bool Forecast(JObject detail, float budget, float quote, bool vertical)
        {
            string Feet(float metres) => (metres / 0.3048f).ToString("0.#") + " ft";
            string shown = product.AimLabel ?? "";
            float after = budget - quote;
            string expected = (vertical ? "Left " : "Est. left ") + Feet(Math.Max(0f, after));
            detail["label"] = shown;
            detail["forecastMetres"] = after;
            detail["expectedText"] = expected;
            return quote > 0f && after >= -0.001f && shown.Contains("Cost " + Feet(quote)) && shown.Contains(expected);
        }

        private IEnumerator PadHeldFailure(UnitEntityData a, TurnController turn)
        {
            // The successful turn is finished. A new vertical order uses a
            // separate allowance but the same turn and maneuver history.
            SetRemainingMetres(a, turn, 12f);
            int moves = PadMoves.Count, rolls = product.PilotCheckCounts[0], settlements = product.Settlements;
            float budget = Balance(turn);
            float? height = product.OwnedAltitude(a);
            yield return VirtualPad.Press(PadUp);
            yield return Frames(8);
            string label = product.AimLabel ?? "";
            var data = new JObject { ["budget"] = budget, ["from"] = height, ["target"] = product.AimTarget };
            bool displayed = product.AimAllowed && label.Contains("DC ") && label.Contains("%") && label.Contains("failure")
                && product.PilotCheckCounts[0] == rolls && Forecast(data, budget, product.AimCostMetres ?? -1f, true);
            evidence.Shot("pilot-risk");
            ForcedDice.Always = 1;
            try { yield return VirtualPad.Hold(PadOk, 0.65f); }
            finally { ForcedDice.Always = 20; }
            yield return Frames(8);
            data["rolls"] = product.PilotCheckCounts[0] - rolls;
            data["balance"] = Balance(turn);
            data["message"] = product.PlayerMessage;
            data["to"] = product.OwnedAltitude(a);
            Check("pad held failure: one failed check and no retry", displayed && product.PilotCheckCounts[0] == rolls + 1
                && ReferenceEquals(turn, CurrentTurn) && product.OwnedAltitude(a) == height && moves == PadMoves.Count
                && settlements == product.Settlements && Math.Abs(budget - Balance(turn)) < 0.002f
                && (product.PlayerMessage ?? "").IndexOf("fail", StringComparison.OrdinalIgnoreCase) >= 0, data);
            if (product.AimActive) yield return VirtualPad.Press(PadBack);
        }

// Withhold the real route, change the available movement after the
        // click, then deliver the exact answer before timeout. No reapproval
        // or rebudgeting until the refusal has been measured.
        private IEnumerator DelayedRefusal(UnitEntityData a, TurnController turn, DestinationSample sample, Vector3 floor)
        {
            sample.Ui = false;
            sample.Ground = floor;
            sample.X += 25f;
            yield return Seconds(0.8f);
            int commits = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
            bool allowed = product.AimAllowed && product.AimPreviewDrawn && product.AimCostMetres > 0.2f;
            long generation = product.DestinationGeneration;
            var detail = new JObject { ["label"] = product.AimLabel, ["budget"] = Balance(turn) };
            Pathfinding.Path path = null;
            Delegate callback = null;
            RouteReplay.Callback = null;
            RouteAnswer.Capture = reply =>
            {
                if (path != null || reply == null || reply.error || reply.CompleteState != Pathfinding.PathCompleteState.Complete) return;
                path = reply;
                path.Claim(detail);
                callback = RouteReplay.Callback;
            };
            bool waiting;
            float began = UnityEngine.Time.realtimeSinceStartup;
            try
            {
                RouteAnswer.Withheld = true;
                sample.Mouse = true;
                for (int i = 0; i < 24 && path == null; i++) yield return null;
                waiting = callback != null && path != null && product.AimCommitPending && product.DestinationGeneration == generation;
                if (waiting)
                {
                    SetRemainingMetres(a, turn, 0.1f);
                    detail["changedBudget"] = Balance(turn);
                    RouteAnswer.Withheld = false;
                    callback.DynamicInvoke(path);
                }
                detail["delay"] = UnityEngine.Time.realtimeSinceStartup - began;
            }
            finally
            {
                RouteAnswer.Withheld = false;
                RouteAnswer.Capture = null;
                path?.Release(detail);
            }
            yield return Frames(8);
            detail["refused"] = product.PlayerMessage;
            detail["after"] = Balance(turn);
            detail["waiting"] = waiting;
            bool refused = waiting && !product.AimCommitPending && product.AimOrdersCommitted == commits && PadMoves.Count == moves
                && product.PilotCheckCounts[0] == rolls && Math.Abs(Balance(turn) - 0.1f) < 0.002f
                && ((string)detail["refused"] ?? "").Contains("not enough");
            Check("destination delayed refusal: changed allowance before the route returned", allowed && refused
                && (float)detail["delay"] < 1.5f && ReferenceEquals(turn, CurrentTurn), detail);
            if (product.AimCommitPending) { sample.Escape = true; yield return Frames(5); }
            SetRemainingMetres(a, turn, 12f);
            sample.Ui = true;
            yield return Frames(5);
        }
    }
}
