using System;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (Codex R5, R1-F5): every frame from just before an aimed click until it is stopped, the flyer's greatest
    /// distance from where it stood when sampling began and the move orders the game dispatched for it (MoveOrderCounter, by
    /// executor), so a short fallback move that starts and finishes inside the click's own frames is seen.
    /// </summary>
    internal sealed class StillSampler : MonoBehaviour
    {
        private static UnitEntityData unit;
        private static Vector3 start;
        private static float drift;
        private static int frames;
        private static int movesBefore;
        private static GameObject host;

        public static void Begin(UnitEntityData flyer)
        {
            Stop();
            unit = flyer;
            start = flyer.Position;
            drift = 0f;
            frames = 0;
            movesBefore = PanelMoves();
            host = new GameObject("FlightHarnessStillSampler");
            host.AddComponent<StillSampler>();
        }

        public static JObject Stop()
        {
            if (host != null) Destroy(host);
            host = null;
            if (unit == null) return null;
            var moves = ElevationScenario.MoveOrderCounter.Moves.Skip(movesBefore).Where(m => m.Key == unit.UniqueId).ToList();
            var result = new JObject
            {
                ["frames"] = frames, ["drift"] = Math.Max(drift, (unit.Position - start).magnitude), ["moveOrders"] = moves.Count,
                ["moves"] = new JArray(moves.Select(m => (object)(m.Value.x.ToString("0.000") + "," + m.Value.z.ToString("0.000"))).ToArray()),
            };
            unit = null;
            return result;
        }

        private static int PanelMoves() => ElevationScenario.MoveOrderCounter.Moves.Count;

        private void LateUpdate()
        {
            try
            {
                if (unit == null) return;
                frames++;
                drift = Math.Max(drift, (unit.Position - start).magnitude);
            }
            catch (Exception) { }
        }
    }
}
