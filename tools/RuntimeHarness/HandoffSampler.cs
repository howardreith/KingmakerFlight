using System;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (Codex R1-F11): every frame of a reversal's handoff, from just before the first click (the review that holds
    /// the outbound; Codex R2) to the first movement after the decision and on. Each row: [frame, phase, metres along the
    /// outbound heading from where the sampling began (+ outward), distance from home, metres charged since the sampling
    /// began, turn movement seconds since the sampling began,
    /// the moving command ("outbound", "new#id" or "none"), the agent moving, the product's confirmation pending, the
    /// product's review holding the moving order]. The phase is the scenario's: "review" from the first click, "held" from
    /// the confirming click until its delayed answer has been delivered, then "decided"; the last two columns are the
    /// product's own state, so an expiry is seen in the frame it happens. The first click's own route search is pending
    /// without a hold (the outbound goes on meanwhile); the hold begins with the review.
    /// </summary>
    internal sealed class HandoffSampler : MonoBehaviour
    {
        public static JArray Rows;
        public static string Phase = "held";
        public static Func<bool> Pending;
        public static Func<bool> Holding;
        private static UnitEntityData unit;
        private static TurnController turn;
        private static UnitCommand outbound;
        private static Vector3 start, home, outward;
        private static float balance, moved, speed;
        private static int limit;
        private static GameObject host;

        public static void Begin(UnitEntityData flyer, TurnController acting, UnitCommand old, Vector3 homePoint, Vector3 far, float balanceSeconds, float movedSeconds, float speedMps, int maxRows = 160)
        {
            Stop();
            unit = flyer;
            turn = acting;
            outbound = old;
            home = homePoint;
            start = flyer.Position;
            outward = far - homePoint;
            outward.y = 0f;
            outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector3.forward;
            balance = balanceSeconds;
            moved = movedSeconds;
            speed = speedMps;
            limit = maxRows;
            Phase = "held";
            Rows = new JArray();
            host = new GameObject("FlightHarnessHandoffSampler");
            host.AddComponent<HandoffSampler>();
        }

        public static JArray Stop()
        {
            if (host != null) Destroy(host);
            host = null;
            return Rows;
        }

        private void LateUpdate()
        {
            try
            {
                if (unit == null || Rows == null || Rows.Count >= limit) return;
                UnitCommand move = unit.Commands.Move;
                Vector3 off = unit.Position - start;
                Rows.Add(new JArray(Time.frameCount, Phase, Math.Round(Vector3.Dot(new Vector3(off.x, 0f, off.z), outward), 4),
                    Math.Round((unit.Position - home).To2D().magnitude, 4), Math.Round((balance - turn.GetRemainingTime()) * speed, 4),
                    Math.Round(turn.TimeMoved - moved, 4),
                    move == null ? "none" : ReferenceEquals(move, outbound) ? "outbound" : "new#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(move),
                    unit.View?.AgentASP?.IsReallyMoving == true, Pending != null && Pending(), Holding != null && Holding()));
            }
            catch (Exception) { }
        }
    }
}
