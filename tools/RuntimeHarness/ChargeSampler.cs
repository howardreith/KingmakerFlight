using System;
using Kingmaker;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (Codex R6, R1-F6): every frame of a whole exploration trial, from before its order is launched until it is
    /// stopped: how many frames were in combat, how many had a turn under way (the only state in which movement is charged),
    /// and the settlements Flight recorded meanwhile, so a zero charge is observed for the whole trial, not inferred from two
    /// samples.
    /// </summary>
    internal sealed class ChargeSampler : MonoBehaviour
    {
        private static int frames, combatFrames, turnFrames, settlementsBefore;
        private static string settlementBefore;
        private static Func<int> settlements;
        private static Func<string> lastSettlement;
        private static GameObject host;

        public static void Begin(Func<int> settlementCount, Func<string> settlementLine)
        {
            Stop();
            settlements = settlementCount;
            lastSettlement = settlementLine;
            frames = combatFrames = turnFrames = 0;
            settlementsBefore = settlements();
            settlementBefore = lastSettlement();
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
                ["frames"] = frames, ["combatFrames"] = combatFrames, ["turnFrames"] = turnFrames,
                ["settlements"] = settlements() - settlementsBefore, ["lastSettlement"] = line == settlementBefore ? null : line,
            };
        }

        private void LateUpdate()
        {
            try
            {
                frames++;
                if (Game.Instance.Player.IsInCombat) combatFrames++;
                if (Game.Instance.TurnBasedCombatController?.CurrentTurn != null) turnFrames++;
            }
            catch (Exception) { }
        }
    }
}
