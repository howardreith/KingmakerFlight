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
            var row = PreviewSample("moving", "wheel", 0, hit);
            row["origin"] = new JArray(origin.x, origin.y, origin.z);
            row["snapped"] = new JArray(snapped.x, snapped.y, snapped.z);
            row["distance"] = (snapped - origin).To2D().magnitude;
            row["vertical"] = (bool?)state?.GetType().GetField("VerticalOnly").GetValue(state);
            row["sequence"] = product.AimSequenceName;
            row["path"] = product.AimPreviewRoute == null ? null : new JArray(product.AimPreviewRoute);
            return row;
        }

        private IEnumerator MovingColumn(UnitEntityData a, TurnController turn, Vector3 home, Vector3 dir)
        {
            PadMoves.Watch(a, harmony);
            foreach (bool finishInside in new[] { false, true })
            {
                var sample = new DestinationSample { Ui = true };
                AimInjector.Destination = sample;
                yield return CombatPosition(a, turn, home, GlideStart);
                Focus(a);
                Vector3 end = Node(home + dir * 4f);
                int orders = product.AimOrdersCommitted, moves = PadMoves.Count, rolls = product.PilotCheckCounts[0];
                sample.Ground = end;
                sample.X += 50f;
                sample.Ui = false;
                yield return Seconds(0.7f);
                bool level = product.AimAllowed && product.AimSequenceName == "MoveOnly";
                sample.Mouse = true;
                for (float t = 0f; t < 4f && (a.Position - home).To2D().magnitude < 0.45f; t += Time.unscaledDeltaTime)
                    yield return null;

                Vector3 hit = Node(finishInside ? end + Vector3.Cross(Vector3.up, dir).normalized * 0.48f
                    : GroundOf(a) + dir * 0.25f);
                sample.Ground = hit;
                sample.X += 60f;
                yield return Frames(2);
                JObject moving = ColumnState(a, hit);
                yield return Seconds(3f);
                JObject passive = ColumnState(a, hit);
                float before = Balance(turn);
                bool initial = level && (bool?)moving["vertical"] == !finishInside
                    && (long)moving["generation"] == (long)passive["generation"]
                    && (a.Position - end).To2D().magnitude < 0.15f && ReachedStep(a, GlideStart)
                    && ((float)passive["distance"] <= 0.5f) == finishInside
                    && PadMoves.Count == moves + 1 && product.AimOrdersCommitted == orders + 1;
                sample.Ctrl = true;
                sample.Wheel = 1;
                yield return Frames(2);
                sample.Ctrl = false;
                yield return Seconds(0.75f);
                JObject edited = ColumnState(a, hit);
                Vector3 expected = finishInside ? GroundOf(a) : Node(hit);
                float[] pin = product.AimGround;
                bool ready = product.DestinationExplicit && product.AimPreviewDrawn && product.AimAllowed
                    && (bool?)edited["vertical"] == finishInside && (long)edited["generation"] > (long)passive["generation"]
                    && pin != null && (new Vector3(pin[0], pin[1], pin[2]) - expected).To2D().magnitude < 0.01f
                    && Near(product.AimTarget, GlideStart + 1f) && Near(Balance(turn), before)
                    && product.AimOrdersCommitted == orders + 1 && PadMoves.Count == moves + 1;
                sample.Enter = true;
                yield return Seconds(3f);
                sample.Ui = true;
                var data = new JObject { ["moving"] = moving, ["passive"] = passive, ["edited"] = edited,
                    ["initial"] = initial, ["ready"] = ready, ["orders"] = product.AimOrdersCommitted - orders - 1,
                    ["walks"] = PadMoves.Count - moves - 1, ["budget"] = before, ["remaining"] = Balance(turn),
                    ["miss"] = (a.Position - expected).To2D().magnitude, ["actual"] = product.OwnedAltitude(a),
                    ["last"] = product.AimLastOrder };
                Check("first wheel after travel: " + (finishInside ? "enter radius" : "leave radius"),
                    initial && ready && (int)data["orders"] == 1 && (int)data["walks"] == (finishInside ? 0 : 1)
                    && (float)data["miss"] < 0.15f && ReachedStep(a, GlideStart + 1f) && !product.AimDescentPending
                    && !product.AimCommitPending && ReferenceEquals(CurrentTurn, turn) && product.PilotCheckCounts[0] == rolls, data);
                sample.Escape = true;
                yield return Frames(6);
                if (product.AimCommitPending || product.AimDescentPending) yield break;
            }
        }
    }
}
