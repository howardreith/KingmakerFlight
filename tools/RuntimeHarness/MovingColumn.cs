using System.Collections;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Inspect the actual classification even when a busy refusal hides the sequence.
        private JObject ColumnState(UnitEntityData unit, Vector3 hit)
        {
            var type = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true);
            object state = type.GetField("aim", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            Vector3 origin = GroundOf(unit), snapped = Node(hit);
            var row = PreviewSample("moving", "mouse", 0, hit);
            row["origin"] = new JArray(origin.x, origin.y, origin.z);
            row["snapped"] = new JArray(snapped.x, snapped.y, snapped.z);
            row["distance"] = (snapped - origin).To2D().magnitude;
            // Read as a field or a property (round 10's extraction, since withdrawn, made it a property).
            row["vertical"] = state == null ? null : (bool?)(state.GetType().GetField("VerticalOnly")?.GetValue(state)
                ?? state.GetType().GetProperty("VerticalOnly").GetValue(state, null));
            row["sequence"] = product.AimSequenceName;
            row["path"] = product.AimPreviewRoute == null ? null : new JArray(product.AimPreviewRoute);
            return row;
        }

        private IEnumerator ColumnStart(UnitEntityData a, TurnController turn, Vector3 home)
        {
            if (turn != null)
            {
                yield return CombatPosition(a, turn, home, GlideStart);
                yield break;
            }

            // Exploration fixture setup only between completed orders.
            if ((GroundOf(a) - home).To2D().magnitude > 0.01f)
            {
                a.Position = new Vector3(home.x, a.Position.y, home.z);
                yield return Seconds(0.4f);
            }
            if (product.OwnedAltitude(a) != GlideStart)
            {
                product.TrySetAltitude(a, GlideStart);
                yield return Seconds(1f);
            }
            yield return Frames(6);
        }

        private IEnumerator MovingColumn(UnitEntityData a, TurnController turn, Vector3 home, Vector3 dir)
        {
            bool combat = turn != null;
            if (!combat) PadMoves.Watch(a, harmony);
            var discarded = product.Assembly.GetType("KingmakerFlight.Native.FlightAim", true)
                .GetField("routeCallbacksDiscarded", BindingFlags.NonPublic | BindingFlags.Static);
            var sample = new DestinationSample { Ui = true };
            AimInjector.Destination = sample;
            foreach (bool wheel in new[] { false, true })
            foreach (bool inside in new[] { false, true })
            {
                yield return ColumnStart(a, turn, home);
                Focus(a);
                Vector3 end = Node(home + dir * 4f);
                int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
                RouteReplay.Callback = null;
                sample.Ground = end;
                sample.X += 50f;
                sample.Ui = false;
                yield return Seconds(0.7f);
                bool level = product.AimAllowed && product.AimSequenceName == "MoveOnly" && ReachedStep(a, GlideStart);
                float outboundBudget = Balance(turn);
                sample.Mouse = true;
                for (float t = 0f; t < 4f && (a.Position - home).To2D().magnitude < 0.45f; t += Time.unscaledDeltaTime)
                    yield return null;

                // Save the previous route's actual completion delegate. Its
                // duplicate reply must not replace the settled passive hover.
                var obsolete = RouteReplay.Callback;
                bool quiet = !product.AimActive && !product.AimPreviewDrawn;
                Vector3 hit = Node(inside ? end + Vector3.Cross(Vector3.up, dir).normalized * 0.48f
                    : GroundOf(a) + dir * 0.25f);
                sample.Ground = hit;
                sample.X += 60f;
                yield return Frames(2);
                JObject moving = ColumnState(a, hit);
                yield return Seconds(3f);
                JObject passive = ColumnState(a, hit);
                float before = Balance(turn);
                Vector3 afterTravel = GroundOf(a), expected = inside ? afterTravel : Node(hit);
                float metres = (expected - afterTravel).To2D().magnitude;
                bool AtPin() => SameDestination(product.AimGround, new[] { expected.x, expected.y, expected.z });
                bool initial = level && quiet && (bool?)moving["vertical"] == !inside
                    && (string)moving["marker"] == "refused" && ((string)moving["label"] ?? "").Contains("previous flight order")
                    && (a.Position - end).To2D().magnitude < 0.15f && ReachedStep(a, GlideStart)
                    && (inside ? Near((float)passive["distance"], 0.48f, 0.02f) && (float)passive["distance"] <= 0.5f : metres > 2f)
                    && (!combat || Near(outboundBudget - before, 4f, 0.15f))
                    && PadMoves.Count == moves + 1 && product.AimOrdersCommitted == orders + 1;

                int beforeReplay = (int)discarded.GetValue(null);
                obsolete?.DynamicInvoke(new Pathfinding.ForcedPath(new System.Collections.Generic.List<Vector3> { home, end }));
                bool ignored = (int)discarded.GetValue(null) == beforeReplay + 1;
                float moved = turn?.TimeMoved ?? 0f;
                int searches = product.AimRouteRequests;
                yield return Frames(12);
                bool stable = ignored && product.DestinationGeneration == (long)passive["generation"]
                    && product.AimRouteRequests == searches && !product.DestinationExplicit
                    && sample.Ground.Value.Equals(hit) && Near(Balance(turn), before)
                    && (afterTravel - GroundOf(a)).To2D().magnitude < 0.001f && ReachedStep(a, GlideStart)
                    && product.AimOrdersCommitted == orders + 1 && PadMoves.Count == moves + 1
                    && product.PilotCheckCounts[0] == rolls && !product.AimCommitPending;
                bool visible = product.AimPreviewDrawn && AtPin() && Near(product.AimTarget, GlideStart)
                    && (bool?)passive["vertical"] == inside && (string)passive["marker"] == product.AimDrawnState
                    && product.AimDrawnState == (inside ? "neutral" : "allowed") && product.AimAllowed == !inside
                    && product.AimSequenceName == (inside ? "VerticalOnly" : "MoveOnly")
                    && Near(product.AimCostMetres ?? -1f, combat ? metres : 0f, 0.01f);

                if (wheel)
                {
                    sample.Ctrl = true;
                    sample.Wheel = 1;
                    yield return Frames(2);
                    sample.Ctrl = false;
                    yield return Seconds(0.75f);
                }
                JObject shown = ColumnState(a, hit);
                shown["balance"] = Balance(turn);
                float target = GlideStart + (wheel ? 1f : 0f);
                float price = combat ? metres + (wheel ? 1f : 0f) : 0f;
                bool ready = product.DestinationExplicit == wheel && product.AimPreviewDrawn && AtPin()
                    && (bool?)shown["vertical"] == inside && Near(product.AimTarget, target)
                    && Near(product.AimCostMetres ?? -1f, price, 0.01f) && Near(Balance(turn), before)
                    && (!wheel || (product.AimAllowed && product.AimSequenceName == (inside ? "VerticalOnly" : "Diagonal")))
                    && (long)shown["generation"] > (long)moving["generation"]
                    && product.AimOrdersCommitted == orders + 1 && PadMoves.Count == moves + 1
                    && product.PilotCheckCounts[0] == rolls && (!wheel || !visible || product.AimRouteRequests == searches);
                // Even on a bad preview, issue the actual confirming sample to
                // observe what the player gets. No wheel or key in click trials.
                int clicks = sample.ClicksSent;
                if (wheel) sample.Enter = true;
                else sample.Mouse = true;
                yield return Seconds(3f);
                bool sent = wheel ? !sample.Enter && !sample.UiAcceptedSubmit : sample.ClicksSent == clicks + 1;
                float spent = before - Balance(turn);
                float native = combat ? (turn.TimeMoved - moved) * a.CurrentSpeedMps : 0f;
                var data = new JObject { ["moving"] = moving, ["passive"] = passive, ["shown"] = shown,
                    ["initial"] = initial, ["quiet"] = quiet, ["obsoleteDiscarded"] = ignored, ["stable"] = stable, ["inspectionSpend"] = before - (float)shown["balance"],
                    ["visible"] = visible, ["ready"] = ready, ["sent"] = sent, ["outboundBudget"] = outboundBudget,
                    ["orders"] = product.AimOrdersCommitted - orders - 1, ["walks"] = PadMoves.Count - moves - 1,
                    ["budget"] = before, ["remaining"] = Balance(turn), ["spent"] = spent, ["walkDebit"] = native,
                    ["expected"] = price, ["rolls"] = product.PilotCheckCounts[0] - rolls,
                    ["miss"] = (a.Position - expected).To2D().magnitude, ["actual"] = product.OwnedAltitude(a),
                    ["last"] = product.AimLastOrder, ["confirmationSearches"] = product.AimRouteRequests - searches };
                sample.Ui = true;
                yield return Frames(5);
                bool sameAsFresh = true;
                if (inside && !wheel)
                {
                    sample.X += 25f;
                    sample.Ui = false;
                    yield return Frames(8);
                    data["fresh"] = ColumnState(a, hit);
                    sameAsFresh = AtPin() && product.AimDrawnState == "neutral" && product.AimLabel == (string)passive["label"]
                        && product.DestinationGeneration != (long)passive["generation"] && Near(Balance(turn), before);
                    sample.Ui = true;
                }
                data["sameAsFresh"] = sameAsFresh;
                Check((wheel ? "first wheel after travel: " : "ordinary click after travel: ")
                    + (combat ? "turn " : "exploration ") + (inside ? "enter radius" : "leave radius"),
                    initial && stable && (visible || wheel) && ready && sent && sameAsFresh
                    && (int)data["orders"] == (inside && !wheel ? 0 : 1) && (int)data["walks"] == (inside ? 0 : 1)
                    && (inside ? (float)data["miss"] < 0.001f : (float)data["miss"] < 0.15f && (int)data["confirmationSearches"] > 0)
                    && Near(spent, price, inside || !combat ? 0.002f : 0.15f)
                    && (wheel || Near(spent, native)) && ReachedStep(a, target)
                    && !product.AimDescentPending && !product.AimCommitPending && product.PilotCheckCounts[0] == rolls
                    && (combat ? ReferenceEquals(CurrentTurn, turn) : !Kingmaker.Game.Instance.Player.IsInCombat), data);
                sample.Escape = true;
                yield return Frames(6);
                if (product.AimCommitPending || product.AimDescentPending || a.View.MovementAgent.IsReallyMoving) yield break;
            }
            if (!combat) yield return ColumnStart(a, null, home);
        }
    }
}
