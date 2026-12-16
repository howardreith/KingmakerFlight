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
        private IEnumerator InterruptedDestination(UnitEntityData a, ActivatableAbility wings,
            TurnController turn, Vector3 home, Vector3 direction)
        {
            StartDestinationInput();
            PadMoves.Watch(a, harmony);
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
            var mark = product.AimGround;
            float cost = product.AimCostMetres ?? -1f;
            long generation = product.DestinationGeneration;
            var before = new JObject { ["label"] = product.AimLabel, ["quote"] = cost, ["budget"] = budget };
            bool shown = mark != null && product.AimAllowed && product.AimPreviewDrawn && Near(cost, 8f, 0.05f)
                && Near(product.AimTarget ?? -1f, 2.5f) && Near(budget, 12f);
            bool wasPaused = Game.Instance.IsPaused;
            try
            {
                Game.Instance.IsPaused = true;
                yield return Frames(16);
                bool held = Game.Instance.IsPaused && product.DestinationGeneration == generation
                    && product.AimAllowed && SameDestination(mark, product.AimGround) && Near(product.AimTarget ?? -1f, 2.5f)
                    && Near(product.AimCostMetres ?? -1f, cost) && Near(Balance(turn), budget);
                before["paused"] = Game.Instance.IsPaused;
                before["retained"] = held;
                before["after"] = Balance(turn);
                Check("destination pause: same explicit preview without cost", shown && held && ReferenceEquals(turn, CurrentTurn)
                    && moves == PadMoves.Count && product.AimOrdersCommitted == orders && product.PilotCheckCounts[0] == rolls, before);
            }
            finally { Game.Instance.IsPaused = wasPaused; }

            yield return Frames(6);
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
                ["height"] = product.OwnedAltitude(a), ["before"] = Balance(turn), ["budget"] = budget };
            long cursor = product.EventsRecorded;
            float removedAt = Time.realtimeSinceStartup;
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
            data["writesToRelease"] = writes - firstWrite;
            yield return Seconds(3f);
            data["lateWrites"] = product.TrajectoryWrites - writes;
            data["settled"] = product.Settlements - firstSettlement;
            data["left"] = Balance(turn);
            data["last"] = product.AimLastOrder;
            data["orders"] = product.AimOrdersCommitted - orders;
            data["moves"] = PadMoves.Count - moves;
            Check("destination loss: own Wings removed in motion, grounded, no late climb", removed && delay <= 5f
                && (string)data["release"] != null && (bool)data["landed"] && LandedUnit(a)
                && product.TrajectoryWrites == writes && !product.AimDescentPending && !product.AimCommitPending
                && ReferenceEquals(CurrentTurn, turn) && product.AimOrdersCommitted == orders + 1
                && PadMoves.Count == moves + 1 && product.PilotCheckCounts[0] == rolls, data);
        }
    }
}
