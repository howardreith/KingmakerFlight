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

            // Establish clear support first, then put a slab between the
            // verified floor and the character. No invented movement debit.
            AimInjector.Destination = new DestinationSample { Ui = true };
            yield return CombatPosition(a, turn, home, 4.5f);
            var initial = a.Position;
            bool high = ReachedStep(a, 4.5f);
            Vector3 origin = initial - Vector3.up * 4f;
            bool floor = Physics.Raycast(origin, Vector3.down, out RaycastHit support, 1f, NativeProbe.GroundMask);
            float available = Balance(turn);
            int dice = product.PilotCheckCounts[0];
            obstruction.transform.position = home + Vector3.up * 2.5f;
            obstruction.SetActive(true);
            yield return Frames(3);
            string refusal = product.Command(a, "land");
            yield return Frames(4);
            float after = Balance(turn);
            // An ordinary top-down probe now hits the deliberately inserted
            // slab. Re-measure the original support from below the slab.
            bool retained = Physics.Raycast(origin, Vector3.down, out RaycastHit contact, 1f, NativeProbe.GroundMask);
            float feet = a.Position.y, view = a.View.transform.position.y;
            float? owned = product.OwnedAltitude(a);
            float carrier = a.FlyHeight;
            bool held = high && floor && retained && contact.collider == support.collider
                && Near(contact.point.y, support.point.y) && Near(feet - contact.point.y, 4.5f, 0.05f)
                && Near(view, feet, 0.01f) && Near(carrier, 4.5f) && Near(owned ?? -1f, 4.5f)
                && (a.Position - initial).magnitude <= 0.05f;
            obstruction.SetActive(false);
            yield return Frames(5);
            string retry = product.Command(a, "land");
            yield return Seconds(0.5f);
            float leftAfter = Balance(turn);
            Check("floor turn: obstructed landing", held && refusal.Contains("clearance")
                && Near(available, 12f) && Near(after, available) && Near(leftAfter, available - 4.5f)
                && ReferenceEquals(turn, CurrentTurn) && dice == product.PilotCheckCounts[0]
                && !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f) && (a.Position - support.point).magnitude <= 0.05f
                && (a.View.transform.position - support.point).magnitude <= 0.05f,
                new JObject { ["held"] = held, ["high"] = high, ["floor"] = support.point.y,
                    ["contact"] = contact.point.y, ["feet"] = feet, ["view"] = view, ["carrier"] = carrier,
                    ["owned"] = owned, ["landed"] = a.Position.y, ["refusal"] = refusal, ["retry"] = retry, ["before"] = available,
                    ["afterAttempt"] = after, ["afterRetry"] = leftAfter, ["rolls"] = product.PilotCheckCounts[0] - dice });
            SetRemainingMetres(a, turn, 12f);
            if (!product.OwnedAltitude(a).HasValue) product.TryTakeOff(a, 0.5f);
            yield return Frames(5);
            UnityEngine.Object.Destroy(obstruction);
        }
    }
}
