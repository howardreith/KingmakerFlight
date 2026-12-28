using System;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (Codex R6/R7, R1-F6): every frame of a whole exploration trial, from before its order is launched until it is
    /// stopped: the movement actually debited (Flight's own debit total, and every increase of the flyer's own move-action
    /// cooldown, where the game itself charges movement), how many frames were in combat or had a turn under way, and the
    /// settlements Flight recorded meanwhile. A frame counts only when every reading succeeded; failed reads are counted apart.
    /// </summary>
    internal sealed class ChargeSampler : MonoBehaviour
    {
        private static int frames, combatFrames, turnFrames, readErrors, settlementsBefore;
        private static float flightSpentBefore, gameDebit, lastMoveAction;
        private static string settlementBefore;
        private static UnitEntityData unit;
        private static Func<int> settlements;
        private static Func<string> lastSettlement;
        private static Func<float> flightSpent;
        private static GameObject host;

        public static void Begin(UnitEntityData flyer, Func<int> settlementCount, Func<string> settlementLine, Func<float> flightSpentSeconds)
        {
            Stop();
            unit = flyer;
            settlements = settlementCount;
            lastSettlement = settlementLine;
            flightSpent = flightSpentSeconds;
            frames = combatFrames = turnFrames = readErrors = 0;
            gameDebit = 0f;
            settlementsBefore = settlements();
            settlementBefore = lastSettlement();
            flightSpentBefore = flightSpent();
            lastMoveAction = flyer.CombatState.Cooldown.MoveAction;
            host = new GameObject("FlightHarnessChargeSampler");
            host.AddComponent<ChargeSampler>();
        }

        public static JObject Stop()
        {
            if (host == null) return null;
            Destroy(host);
            host = null;
            string line = lastSettlement();
            return new JObject
            {
                ["frames"] = frames, ["readErrors"] = readErrors, ["combatFrames"] = combatFrames, ["turnFrames"] = turnFrames,
                ["flightDebitSeconds"] = flightSpent() - flightSpentBefore, ["gameDebitSeconds"] = gameDebit,
                ["settlements"] = settlements() - settlementsBefore, ["lastSettlement"] = line == settlementBefore ? null : line,
            };
        }

        private void LateUpdate()
        {
            try
            {
                bool combat = Game.Instance.Player.IsInCombat;
                bool turn = Game.Instance.TurnBasedCombatController?.CurrentTurn != null;
                float moveAction = unit.CombatState.Cooldown.MoveAction;
                if (moveAction > lastMoveAction) gameDebit += moveAction - lastMoveAction;
                lastMoveAction = moveAction;
                frames++;
                if (combat) combatFrames++;
                if (turn) turnFrames++;
            }
            catch (Exception) { readErrors++; }
        }
    }
}
