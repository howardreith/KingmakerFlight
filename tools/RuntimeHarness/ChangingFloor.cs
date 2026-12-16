using System.Collections;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // A new overhead surface appears after an allowed preview, or
        // after dispatch. Real Unity collision, no product result override.
        private IEnumerator ChangingFloor(UnitEntityData a, TurnController turn, Vector3 home, Vector3 direction)
        {
            var obstruction = new GameObject("Flight lab temporary roof");
            obstruction.SetActive(false);
            var roof = obstruction.AddComponent<BoxCollider>();
            roof.size = new Vector3(1f, 0.15f, 1f);
            obstruction.transform.position = home + direction * 4f + Vector3.up * 3.2f;
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, System.Action>("removeRoof", () =>
            {
                if (obstruction != null) UnityEngine.Object.Destroy(obstruction);
            }));

            foreach (string kind in new[] { "fresh", "travel", "stop" })
            {
                var input = new DestinationSample { Ui = true };
                AimInjector.Destination = input;
                yield return CombatPosition(a, turn, home, 0.5f);
                int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], moves = PadMoves.Count;
                int settlements = product.Settlements, writes = product.TrajectoryWrites;
                float budget = Balance(turn);
                input.Ground = Node(home + direction * 6f);
                input.Ui = false;
                input.X += 70f;
                yield return Seconds(0.7f);
                input.Ctrl = true;
                input.Wheel = 2;
                yield return Frames(4);
                input.Ctrl = false;
                yield return Seconds(0.4f);
                float quote = product.AimCostMetres ?? -1f;
                bool shown = product.AimAllowed && product.AimPreviewDrawn && product.AimSequenceName == "Diagonal"
                    && Near(budget, 12f) && Near(quote, 8f, 0.05f) && Near(product.AimTarget ?? -1f, 2.5f)
                    && Near(Balance(turn), budget) && rolls == product.PilotCheckCounts[0];
                bool fresh = kind == "fresh";
                if (fresh) obstruction.SetActive(true);
                input.Mouse = true;
                float deadline = Time.realtimeSinceStartup + 6f;
                if (!fresh && shown)
                    while (Time.realtimeSinceStartup < deadline && (a.Position - home).To2D().magnitude < 2f)
                        yield return null;
                Vector3 at = a.Position;
                float height = product.OwnedAltitude(a) ?? -1f;
                float timeAtTrigger = turn.TimeMoved;
                float left = Balance(turn);
                int first = product.TrajectoryWrites;
                bool trigger = fresh || (height > 0.7f && height < 1.8f && first > writes && product.AimDescentPending);
                if (kind == "travel") obstruction.SetActive(true);
                if (kind == "stop") Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(0.9f);
                string message = product.AimLastOrder;
                bool marked = !fresh || product.AimDrawnRefused || (message ?? "").Contains("floor");
                input.Escape = true;
                yield return Frames(5);
                input.Ui = true;
                obstruction.SetActive(false);
                yield return Seconds(1.5f);
                float distance = (a.Position - home).To2D().magnitude;
                float gained = (product.OwnedAltitude(a) ?? -1f) - 0.5f;
                float paid = budget - Balance(turn);
                float lateWalk = (turn.TimeMoved - timeAtTrigger) * a.CurrentSpeedMps;
                float lateTravel = (a.Position - at).To2D().magnitude;
                var data = new JObject
                {
                    ["shown"] = shown, ["quote"] = quote, ["budget"] = budget, ["balanceAtTrigger"] = left,
                    ["heightAtTrigger"] = height, ["trigger"] = trigger, ["distance"] = distance, ["gain"] = gained,
                    ["paid"] = paid, ["left"] = Balance(turn), ["lateTravel"] = lateTravel, ["lateWalkDebit"] = lateWalk,
                    ["lateWrites"] = product.TrajectoryWrites - first, ["orders"] = product.AimOrdersCommitted - orders,
                    ["settlements"] = product.Settlements - settlements, ["moves"] = PadMoves.Count - moves,
                    ["rolls"] = product.PilotCheckCounts[0] - rolls, ["message"] = message, ["marked"] = marked,
                    ["released"] = !product.AimCapturing && !product.AimCommitPending && !product.AimDescentPending
                };
                int expected = fresh ? 0 : 1;
                Check("floor turn: " + kind, shown && trigger && marked && input.ClicksSent == 1
                    && ReferenceEquals(turn, CurrentTurn) && (bool)data["released"]
                    && (int)data["orders"] == expected && (int)data["moves"] == expected
                    && (int)data["rolls"] == 0 && (int)data["settlements"] == expected && (int)data["lateWrites"] == 0
                    // Only explicit Stop has the existing native last tick.
                    // Require the actual tick, displacement and debit to agree.
                    && lateTravel < (kind == "stop" ? 0.15f : 0.002f)
                    && Near(lateTravel, lateWalk) && Near(lateWalk, left - Balance(turn)) && Near(gained + 0.5f, height)
                    && (fresh ? Near(paid, 0f) && distance < 0.002f && Near(gained, 0f)
                        : distance >= 1.99f && distance < 3f && Near(paid, distance + gained)), data);
            }

            UnityEngine.Object.Destroy(obstruction);
        }
    }
}
