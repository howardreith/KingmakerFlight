namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 23 (Codex R2-F2): when one pending fall may deal its damage. Only positive, event-bound contact authorises it: the
    /// release of the same flight (its serial) must start for the failed check's landing, and that release must complete with
    /// Flight's own restore and placement (the controller's "released" event whose detail is exactly the reason, which it raises
    /// only after the carrier is restored and the unit placed). Anything else ends the fall with no damage: a release for another
    /// reason, a yielded, foreign or failed release, a later flight, the character gone, airborne again before the damage, or no
    /// confirmed landing within the time allowed. Codex R3 (R2-F2): a release that reports itself pending (a failed or unsafe
    /// placement, a missing floor, an unreadable state) ends the damage authority at once: the controller still completes its
    /// harmless restore, but no later success revives the fall. Between contact and the damage, any further release or flight
    /// event of the character (a new flight, another release) ends it too.
    /// </summary>
    public sealed class FallSettlement
    {
        /// <summary>The release reason of the failed check's landing (FlightController.ReleaseReason.FlyCheckFailed).</summary>
        public const string LandingReason = "FlyCheckFailed";

        public FallSettlement(long serial, double since)
        {
            Serial = serial;
            Since = since;
        }

        public long Serial { get; }
        public double Since { get; }

        /// <summary>The flight's release started for the landing.</summary>
        public bool Armed { get; private set; }

        /// <summary>The landing completed with Flight's restore and placement.</summary>
        public bool Contact { get; private set; }

        /// <summary>The damage was authorised (once).</summary>
        public bool Settled { get; private set; }

        /// <summary>Why the fall ended with no damage; null while it may still settle or once settled.</summary>
        public string Cancelled { get; private set; }

        public bool Live => Cancelled == null && !Settled;

        private void Cancel(string why)
        {
            if (Live) Cancelled = why;
        }

        /// <summary>A release of the unit is starting (FlightController.ReleaseStarting): its flight's serial and reason.</summary>
        public void ReleaseStarting(long serial, string reason)
        {
            if (!Live) return;
            if (Contact) { Cancel("another release before the damage"); return; }
            if (serial != Serial) Cancel("a release of another flight");
            else if (Armed) return;
            else if (reason != LandingReason) Cancel("released for " + reason + " before the landing");
            else Armed = true;
        }

        /// <summary>A controller event for the unit (FlightController.Changed) and the serial it holds now (-1 when none).</summary>
        public void Event(string kind, string detail, long heldSerial)
        {
            if (!Live) return;
            if (Contact)
            {
                Cancel("a further flight event before the damage (" + kind + ")");
                return;
            }
            if (kind == "release-pending")
            {
                Cancel("support not verified: " + detail);
                return;
            }
            if (kind == "released")
            {
                if (Armed && detail == LandingReason) Contact = true;
                else Cancel(Armed ? "the landing did not complete with Flight's restore (" + detail + ")" : "released before the landing (" + detail + ")");
                return;
            }
            if (heldSerial >= 0 && heldSerial != Serial) Cancel("a later flight");
        }

        /// <summary>
        /// Each unpaused frame: true exactly once, when the damage may be dealt (contact confirmed, the character present and not
        /// airborne). Without contact within <paramref name="within"/> seconds of the fall's start, the fall ends with no damage.
        /// </summary>
        public bool Settle(double now, bool exists, bool held, double within)
        {
            if (!Live) return false;
            if (!exists) { Cancel("the character is gone"); return false; }
            if (Contact)
            {
                if (held) { Cancel("airborne again before the damage"); return false; }
                Settled = true;
                return true;
            }
            if (now - Since > within) Cancel("no confirmed landing within " + within.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " s");
            return false;
        }
    }
}
