using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// The carrier setter hook's lifecycle, without game or Harmony types (the native layer supplies the patch operations).
    /// Flight is available only while the hook is <see cref="Ready"/>. Removal is confirmed, not assumed: unload succeeds
    /// only once Flight's own prefix is verifiably absent from the setter; a removal that threw, or whose result cannot be
    /// read, leaves the state <see cref="HookPresence.RemovalUncertain"/>, keeps new flight unavailable and refuses the
    /// unload so the loader can retry it.
    /// </summary>
    public sealed class CarrierHookLifecycle
    {
        public CarrierHookLifecycle()
        {
            Presence = HookPresence.Absent;
            Status = "absent (never installed)";
        }

        public HookPresence Presence { get; private set; }

        /// <summary>Installed with every compiled call reaching it (the native layer confirmed inlining disabled).</summary>
        public bool Ready { get; private set; }

        public string Status { get; private set; }

        /// <summary>Whether an installation may be attempted: only while no prefix of Flight's is (or may be) on the setter.</summary>
        public bool CanInstall => Presence == HookPresence.Absent;

        public void Installed(bool ready, string status)
        {
            Presence = HookPresence.Installed;
            Ready = ready;
            Status = status;
        }

        /// <summary>Nothing was patched (for example the setter was not found): absent, and flight unavailable.</summary>
        public void Unavailable(string status)
        {
            Ready = false;
            Status = status;
        }

        /// <summary>An installation that threw: whether the prefix went on is unknown until removal checks it.</summary>
        public void InstallFailed(string status)
        {
            Presence = HookPresence.RemovalUncertain;
            Ready = false;
            Status = status;
        }

        /// <summary>
        /// Removes Flight's prefix and confirms it is gone. New flight is unavailable from the first attempt on, whatever
        /// the outcome. True only when <paramref name="ownPrefixPresent"/> reports Flight's prefix absent (before or after
        /// <paramref name="unpatch"/>); false, with the reason in <see cref="Status"/>, when the removal threw and the
        /// prefix remains, or when presence cannot be read.
        /// </summary>
        public bool TryRemove(Action unpatch, Func<bool> ownPrefixPresent)
        {
            Ready = false;
            if (Presence == HookPresence.Absent) return true;
            string probeError;
            bool? present = Probe(ownPrefixPresent, out probeError);
            string removalError = null;
            if (present != false)
            {
                try
                {
                    unpatch();
                }
                catch (Exception exception)
                {
                    removalError = exception.GetType().Name + ": " + exception.Message;
                }

                present = Probe(ownPrefixPresent, out probeError);
            }

            if (present == false)
            {
                Presence = HookPresence.Absent;
                Status = "removed (Flight's prefix confirmed absent)";
                return true;
            }

            Presence = HookPresence.RemovalUncertain;
            string reason = present == null ? "presence unreadable: " + probeError : "Flight's prefix is still present";
            Status = "removal not confirmed (" + reason + (removalError == null ? "" : "; removal failed: " + removalError) + "); unload refused until it is";
            return false;
        }

        private static bool? Probe(Func<bool> ownPrefixPresent, out string error)
        {
            error = null;
            try
            {
                return ownPrefixPresent();
            }
            catch (Exception exception)
            {
                error = exception.GetType().Name + ": " + exception.Message;
                return null;
            }
        }
    }

    public enum HookPresence
    {
        /// <summary>No prefix of Flight's is on the setter (never installed, or removal confirmed).</summary>
        Absent,

        /// <summary>Flight's prefix is on the setter.</summary>
        Installed,

        /// <summary>Flight's prefix may still be on the setter (an installation or removal that did not confirm).</summary>
        RemovalUncertain,
    }

    /// <summary>
    /// The loader's unload of Flight: refused (false, retryable) while any release is still pending (the hook stays, so
    /// writes keep being attributed while releases finish), and after every release completed, refused until the hook's
    /// removal is confirmed. <paramref name="onShutDown"/> runs once the releases completed, before the hook is removed.
    /// </summary>
    public static class UnloadSequence
    {
        public static bool Run(Func<bool> releaseAndShutDown, Action onShutDown, Func<bool> removeHook)
        {
            if (!releaseAndShutDown()) return false;
            onShutDown?.Invoke();
            return removeHook();
        }
    }
}
