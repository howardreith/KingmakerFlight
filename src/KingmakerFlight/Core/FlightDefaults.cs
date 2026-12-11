namespace KingmakerFlight.Core
{
    /// <summary>
    /// The configuration the product ships with, in one place and without game types so the offline tests can pin it.
    /// The bounds are prototype bounds (metres above the reference surface), not a rules decision.
    /// </summary>
    public static class FlightDefaults
    {
        public static readonly AltitudeLimits Limits = new AltitudeLimits(0.5f, 9f);

        /// <summary>
        /// The ordinary takeoff height is the minimum supported airborne height itself, never a separate number (charter
        /// 1.2: "Activating flight initially raises the character only to the minimum supported airborne height"). The
        /// Wings icon, PageUp, the panel's Take off and the gamepad all take off to it; only an explicit altitude given to
        /// FlightApi.TryTakeOff (a developer override) takes off anywhere else.
        /// </summary>
        public static float TakeoffAltitude => Limits.Minimum;

        /// <summary>PageUp and PageDown, and the panel's Higher and Lower, change the altitude by this much.</summary>
        public const float Step = 1f;
    }
}
