using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The carrier hook's lifecycle and the loader's unload sequence (removal is part of unload success).</summary>
    public static class CarrierHookLifecycleTests
    {
        private const string Flight = "KingmakerFlight";

        public static void AFailedRemovalRefusesTheUnloadAndARetrySucceedsOnlyOnceFlightsPrefixIsAbsent()
        {
            var prefixes = new List<string> { "another-mod", Flight };
            var hook = new CarrierHookLifecycle();
            hook.Installed(true, "prefix installed");
            int failures = 1;
            Action unpatch = () =>
            {
                if (failures-- > 0) throw new InvalidOperationException("patch table locked");
                prefixes.Remove(Flight);
            };
            Func<bool> present = () => prefixes.Contains(Flight);
            int shutdowns = 0;
            Func<bool> unload = () => UnloadSequence.Run(() => { shutdowns++; return true; }, null, () => hook.TryRemove(unpatch, present));

            Assert.True(!unload(), "the first unload is refused while the removal is not confirmed");
            Assert.True(!hook.Ready, "new flight is unavailable after the failed removal");
            Assert.Equal(HookPresence.RemovalUncertain, hook.Presence, "an uncertain removal, distinct from an absent hook");
            Assert.Contains("removal not confirmed", hook.Status, "status");
            Assert.Contains("patch table locked", hook.Status, "the removal error is kept");
            Assert.True(present(), "Flight's prefix is still on the setter");
            Assert.True(!hook.CanInstall, "no second installation over a prefix that may remain");

            Assert.True(unload(), "the retried unload succeeds once the prefix is confirmed absent");
            Assert.True(!present(), "no prefix of Flight's is left");
            Assert.True(prefixes.Contains("another-mod"), "another owner's prefix is untouched");
            Assert.Equal(HookPresence.Absent, hook.Presence, "absent after the confirmed removal");
            Assert.Contains("confirmed absent", hook.Status, "status");
            Assert.True(!hook.Ready, "flight stays unavailable after the unload");
            Assert.Equal(2, shutdowns, "each attempt ran the (idempotent) release and shutdown first");
        }

        public static void AnUnloadWithAPendingReleaseKeepsTheHookInPlace()
        {
            var hook = new CarrierHookLifecycle();
            hook.Installed(true, "prefix installed");
            int removals = 0, shutDownCallbacks = 0;
            bool done = UnloadSequence.Run(() => false, () => shutDownCallbacks++, () => { removals++; return hook.TryRemove(() => { }, () => false); });
            Assert.True(!done, "refused while a release is pending");
            Assert.Equal(0, removals, "the hook is not removed while releases still need attribution");
            Assert.Equal(0, shutDownCallbacks, "no shutdown step ran");
            Assert.True(hook.Ready, "still attributing writes while the release finishes");
        }

        public static void RemovalIsConfirmedNotAssumed()
        {
            var silent = new CarrierHookLifecycle();
            silent.Installed(true, "prefix installed");
            Assert.True(!silent.TryRemove(() => { }, () => true), "an unpatch that returned but left the prefix is not a removal");
            Assert.Contains("still present", silent.Status, "status");

            var unreadable = new CarrierHookLifecycle();
            unreadable.Installed(true, "prefix installed");
            Assert.True(!unreadable.TryRemove(() => { }, () => { throw new InvalidOperationException("no patch info"); }), "unreadable presence is not a removal");
            Assert.Contains("presence unreadable", unreadable.Status, "status");
            Assert.Equal(HookPresence.RemovalUncertain, unreadable.Presence, "uncertain");

            var never = new CarrierHookLifecycle();
            int unpatches = 0;
            Assert.True(never.TryRemove(() => unpatches++, () => true), "a hook never installed needs no removal");
            Assert.Equal(0, unpatches, "nothing to unpatch");
            Assert.Contains("never installed", never.Status, "an absent hook is reported as such");

            var failedInstall = new CarrierHookLifecycle();
            failedInstall.InstallFailed("installation failed: boom");
            Assert.True(!failedInstall.Ready && !failedInstall.CanInstall, "a failed installation leaves flight unavailable and the presence unknown");
            Assert.True(failedInstall.TryRemove(() => unpatches++, () => false), "confirmed absent without an unpatch");
            Assert.Equal(0, unpatches, "no unpatch when the prefix never went on");
        }
    }
}
