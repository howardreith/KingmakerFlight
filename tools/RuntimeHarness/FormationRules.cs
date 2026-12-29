using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 22 (D3): the formation cell's outbound verdict per member, without game types, so each counterexample can be driven
    /// offline. Until Sprint 22 the verdict required the member's single dispatch before the pause to go straight to its slot.
    /// That holds on the camp's open ground, but a flyer's order is issued by Flight segment by segment along its route: at Nettles
    /// Crossing (s22-1, 20261229T220609Z) the first segment of the Wings flyer's route ended at (-5.000, 15.000), 5.19 m from its
    /// slot, while the order held that very slot and every member reached its slot after the redirect within 0.5 m. A flyer is
    /// therefore judged by the slot Flight's own order holds at the pause (and its dispatches being Flight's own route), a walker
    /// by its one native move.
    /// </summary>
    public static class FormationRules
    {
        /// <param name="flyer">The member flies on Flight's order (else it walks on the game's own move).</param>
        /// <param name="dispatches">The member's own move dispatches between the order and the pause.</param>
        /// <param name="staleDispatches">Of those, the ones issued before this order (a previous order's command).</param>
        /// <param name="allFlightRoute">Every one of a flyer's dispatches came from Flight's own route issuance.</param>
        /// <param name="orderSlotMiss">A flyer: the distance from the slot its order holds at the pause to its expected slot (NaN: no order).</param>
        /// <param name="moveMiss">A walker: the distance from its one move's target to its expected slot.</param>
        /// <param name="movedByPause">How far the member moved from the order to the pause.</param>
        /// <param name="headingDegrees">The angle between the member's first outgoing step and the way to its slot.</param>
        /// <returns>Null when the member's outbound is its own order to its own slot; otherwise why not.</returns>
        public static string OutboundMiss(bool flyer, int dispatches, int staleDispatches, bool allFlightRoute, float orderSlotMiss, float moveMiss,
            float movedByPause, float headingDegrees)
        {
            if (dispatches < 1) return "stationary: no dispatch of its own before the pause";
            if (staleDispatches > 0) return "a stale command from a previous order";
            if (!(movedByPause > .2f)) return "stopped early or never moved before the pause";
            if (flyer)
            {
                if (!allFlightRoute) return "a flyer's dispatch not from Flight's own route";
                if (!(orderSlotMiss < .5f)) return "wrong slot: Flight's order holds another slot (" + orderSlotMiss.ToString("0.00") + " m)";
            }
            else if (dispatches != 1 || !(moveMiss < .5f)) return "wrong slot: the walker's move goes elsewhere";
            if (!(headingDegrees <= 120f)) return "wrong outgoing heading (" + headingDegrees.ToString("0") + " degrees)";
            return null;
        }
    }
}
