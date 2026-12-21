using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FlySelectionTests
    {
        public static void EquivalentChoiceIsLocalToOneBookAndOneVerifiedPair()
        {
            var own = new object();
            var provider = new object();
            var wizard = new HashSet<object> { own };
            var second = new HashSet<object>();
            bool Blocked(object choice, HashSet<object> book, bool active = true,
                FlySpellRegistration status = FlySpellRegistration.RegisteredUnlisted)
                => FlySpellRules.DuplicateChoice(active, status, own, provider, choice, book.Contains);

            Assert.True(Blocked(provider, wizard), "legacy book");
            Assert.True(!Blocked(provider, second), "different book of the same unit");
            Assert.True(!Blocked(new object(), wizard) && !Blocked(own, wizard), "other identities untouched");
            Assert.True(!Blocked(provider, wizard, false), "disabled");
            Assert.True(!Blocked(provider, wizard, true, FlySpellRegistration.Withheld), "unverified graph");
            Assert.True(!FlySpellRules.DuplicateChoice(true, FlySpellRegistration.RegisteredUnlisted, own, null, provider, wizard.Contains),
                "missing verified identity");
            wizard.Add(provider);
            Assert.True(Blocked(provider, wizard) && wizard.SetEquals(new[] { own, provider }), "both known remain intact");
            second.Add(provider);
            Assert.True(!Blocked(provider, second), "provider-only book uses normal rules");
        }
    }
}
