using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // The turn-based controller rejected the pause request in
        // 032004Z. Observe the real pause in ordinary exploration.
        private IEnumerator PauseDestination(UnitEntityData a)
        {
            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            yield return Frames(6);
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0];
            Vector3 position = a.Position;
            float? height = product.OwnedAltitude(a);
            input.Ui = false;
            input.X += 30f;
            input.Ground = Node(GroundOf(a) + AwayFromCamera(a) * 3f);
            yield return Seconds(0.7f);
            input.Ctrl = true;
            input.Wheel = 1;
            yield return Frames(4);
            input.Ctrl = false;
            yield return Frames(6);
            var mark = product.AimGround;
            float? target = product.AimTarget;
            long generation = product.DestinationGeneration;
            bool shown = mark != null && product.AimAllowed && product.AimPreviewDrawn && height.HasValue
                && product.DestinationExplicit && target == height + 1f;
            var data = new JObject { ["label"] = product.AimLabel, ["height"] = height, ["target"] = target };
            bool wasPaused = Game.Instance.IsPaused;
            bool retained = true;
            try
            {
                Game.Instance.IsPaused = true;
                for (int i = 0; i < 24; i++)
                {
                    yield return null;
                    retained &= Game.Instance.IsPaused && product.DestinationGeneration == generation
                        && product.AimAllowed && product.DestinationExplicit && SameDestination(mark, product.AimGround)
                        && product.AimTarget == target && product.AimCostMetres == 0f && product.OwnedAltitude(a) == height;
                }
                data["paused"] = Game.Instance.IsPaused;
                data["retained"] = retained;
            }
            finally { Game.Instance.IsPaused = wasPaused; }

            yield return Frames(5);
            Check("destination pause: same explicit preview without cost", shown && retained && !wasPaused
                && product.DestinationGeneration == generation && SameDestination(mark, product.AimGround)
                && product.AimTarget == target && product.AimOrdersCommitted == orders && product.PilotCheckCounts[0] == rolls
                && (position - a.Position).magnitude < 0.01f && product.OwnedAltitude(a) == height, data);
            input.Escape = true;
            yield return Frames(4);
            input.Ui = true;
        }

        private IEnumerator InterruptedDestination(UnitEntityData a, ActivatableAbility wings,
            TurnController turn, Vector3 home, Vector3 direction)
        {
            PadMoves.Watch(a, harmony);
            if (request.Scenario == "s10-floor-turn-open")
            {
                // Observe the native prohibition. This scenario never requests a save.
                bool combat = Game.Instance.Player.IsInCombat;
                bool allowed = Game.Instance.SaveManager.IsSaveAllowed();
                Check("combat: native saves unavailable", combat && !allowed,
                    new JObject { ["combat"] = combat, ["allowed"] = allowed, ["requested"] = false });
                yield return ChangingFloor(a, turn, home, direction);
            }
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            yield return CombatPosition(a, turn, home, 0.5f);
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], moves = PadMoves.Count;
            float budget = Balance(turn);
            input.Ground = Node(home + direction * 6f);
            input.Ui = false;
            input.X += 30f;
            yield return Seconds(0.7f);
            input.Ctrl = true;
            for (int i = 0; i < 2; ++i)
            {
                input.Wheel = 1;
                yield return Frames(3);
            }

            input.Ctrl = false;
            yield return Frames(6);
            float quote = product.AimCostMetres ?? -1f;
            bool displayed = Near(budget, 12f) && Near(quote, 8f, 0.05f) && Near(product.AimTarget ?? -1f, 2.5f)
                && product.AimAllowed && product.AimPreviewDrawn && Near(Balance(turn), budget);
            int firstWrite = product.TrajectoryWrites, firstSettlement = product.Settlements;
            input.Mouse = true;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && (a.Position - home).To2D().magnitude < 2f)
                yield return null;
            float distance = (a.Position - home).To2D().magnitude;
            var bound = product.BoundSourceBuff(a) as Buff;
            bool active = bound != null && ReferenceEquals(bound.Owner?.Unit, a)
                && product.ActiveSourceBuffs(a).Any(s => ReferenceEquals(s, bound));
            bool triggered = wings != null && active && ReferenceEquals(CurrentTurn, turn) && ReferenceEquals(turn, input.TurnOnClick)
                && product.AimDescentPending && product.TrajectoryWrites > firstWrite && distance >= 2f && distance < 3f;
            var data = new JObject { ["active"] = active, ["trigger"] = triggered, ["distance"] = distance,
                ["height"] = product.OwnedAltitude(a), ["before"] = Balance(turn), ["budget"] = budget, ["quote"] = quote };
            long cursor = product.EventsRecorded;
            float removedAt = Time.realtimeSinceStartup;
            float timeOnLoss = turn.TimeMoved, speedOnLoss = a.CurrentSpeedMps;
            int writesOnLoss = product.TrajectoryWrites;
            Vector3 atLoss = a.Position;
            if (triggered)
            {
                bound.Remove();
                wings.IsOn = false;
            }

            input.Ui = true;
            bool removed = triggered && !product.ActiveSourceBuffs(a).Any(s => ReferenceEquals(s, bound));
            while (removed && Time.realtimeSinceStartup - removedAt < 5f
                && (SourceLostReleaseSince(a, cursor) == null || !LandedUnit(a))) yield return null;
            int writes = product.TrajectoryWrites;
            float delay = Time.realtimeSinceStartup - removedAt;
            data["release"] = SourceLostReleaseSince(a, cursor);
            data["seconds"] = delay;
            data["landed"] = LandedUnit(a);
            data["releaseDistance"] = (a.Position - home).To2D().magnitude;
            data["releaseLeft"] = Balance(turn);
            data["writesToRelease"] = writes - firstWrite;
            yield return Seconds(3f);
            data["lateWrites"] = product.TrajectoryWrites - writes;
            data["settled"] = product.Settlements - firstSettlement;
            data["left"] = Balance(turn);
            data["last"] = product.AimLastOrder;
            data["orders"] = product.AimOrdersCommitted - orders;
            data["moves"] = PadMoves.Count - moves;
            if (request.Scenario == "s10-floor-turn-open")
            {
                float finalDistance = (a.Position - home).To2D().magnitude;
                float extra = (a.Position - atLoss).To2D().magnitude;
                float native = (turn.TimeMoved - timeOnLoss) * speedOnLoss;
                float spent = budget - Balance(turn);
                float earned = finalDistance + ((float?)data["height"] ?? -1f) - 0.5f;
                data["finalDistance"] = finalDistance;
                data["extraTravel"] = extra;
                data["extraWalkDebit"] = native;
                data["speed"] = speedOnLoss;
                data["extraSpent"] = (float)data["before"] - Balance(turn);
                data["paid"] = spent;
                data["earned"] = earned;
                data["writesAfterLoss"] = product.TrajectoryWrites - writesOnLoss;
                data["inputClear"] = !product.AimCapturing && !product.AimActive && !product.AimCommitPending;
                Check("floor loss balance: delivered climb plus all actual travel, one settlement", triggered && removed
                    && ReferenceEquals(CurrentTurn, turn) && Near(a.CurrentSpeedMps, speedOnLoss) && Near(spent, earned)
                    && Near(extra, native) && Near(native, (float)data["extraSpent"])
                    && Near(finalDistance, distance + extra) && (int)data["settled"] == 1 && extra < 0.15f
                    && (int)data["writesAfterLoss"] == 0 && (bool)data["inputClear"], data);
            }

            Check("destination loss: own Wings removed in motion, grounded, no late climb", displayed && removed && delay <= 5f
                && (string)data["release"] != null && (bool)data["landed"] && LandedUnit(a)
                && product.TrajectoryWrites == writes && !product.AimDescentPending && !product.AimCommitPending
                && ReferenceEquals(CurrentTurn, turn) && product.AimOrdersCommitted == orders + 1
                && PadMoves.Count == moves + 1 && product.PilotCheckCounts[0] == rolls, data);
        }
    }
}
