using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// How a flight source prices height with the maneuverability pilot off (Sprint 13): metres of movement per metre of
    /// climb and per metre of descent, on top of the horizontal route. Wings keep 0.1.2's prices, one metre per metre
    /// each way. The Fly spell ascends at half speed and descends at double speed: two metres per metre of climb, half a
    /// metre per metre of descent. With the pilot on, every source climbs as max(H, V) + V; the descent share applies there
    /// too (max(H, V × share)). A takeoff to the minimum height is priced on its own and never multiplied.
    /// </summary>
    public struct FlightRates
    {
        public FlightRates(float ascent, float descent)
        {
            Ascent = ascent;
            Descent = descent;
        }

        /// <summary>Movement per metre of climb with the pilot off (zero, the default, means 1).</summary>
        public float Ascent { get; }

        /// <summary>Movement per metre of descent, pilot on or off (zero, the default, means 1).</summary>
        public float Descent { get; }

        public float AscentFactor => Ascent > 0f ? Ascent : 1f;

        public float DescentShare => Descent > 0f ? Descent : 1f;

        /// <summary>The Wings' rates (0.1.2): one metre per metre each way.</summary>
        public static readonly FlightRates Wings = new FlightRates(1f, 1f);

        /// <summary>The Fly spell's rates: half-speed ascent (2 per metre), double-speed descent (half a metre per metre).</summary>
        public static readonly FlightRates FlySpell = new FlightRates(2f, 0.5f);

        /// <summary>
        /// The pilot-off cost of an airborne order: H + ascent × V up, or H + descent × V down. Fly: 4 m ahead and 2 m up
        /// costs 8 m; 4 m straight down costs 2 m; 4 m ahead and 2 m down costs 5 m.
        /// </summary>
        public float Ordinary(float routeMetres, float fromHeight, float toHeight)
        {
            float rise = toHeight - fromHeight;
            return Math.Max(0f, routeMetres) + (rise > 0f ? rise * AscentFactor : -rise * DescentShare);
        }

        /// <summary>The cost of a change of height alone (no route), pilot off.</summary>
        public float Height(float fromHeight, float toHeight) => Ordinary(0f, fromHeight, toHeight);

        public override string ToString() => "climb ×" + AscentFactor.ToString("0.##") + ", descent ×" + DescentShare.ToString("0.##");
    }
}
