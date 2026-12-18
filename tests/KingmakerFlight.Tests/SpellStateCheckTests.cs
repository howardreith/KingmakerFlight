using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 13 R1-F5/F6: the missing-mod verdicts reject substitutions, dead shortcuts, other changes and unclean refusals.</summary>
    public static class SpellStateCheckTests
    {
        private const string Fly = "5c121d81ab314118ae6ef78c45a4fd1a", Other = "4c3d08935262b6544ae97599b3a9556d", FlyBuff = "eae06c421c3247f0ac74878c44dd27ef";

        private static SpellStateCheck.Member Wizard(string known = Fly, string bar = "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|usable", string state = "{\"level\":5,\"hp\":30}", params string[] effects) =>
            new SpellStateCheck.Member { Name = "Wizard", Books = "[{\"known\":[[],[],[],[\"" + known + "\"]]}]", Bar = "[\"" + bar + "\"]", State = state, FlyEffects = effects };

        private static Dictionary<string, SpellStateCheck.Member> Party(SpellStateCheck.Member wizard) =>
            new Dictionary<string, SpellStateCheck.Member> { { "w", wizard } };

        public static void TheSamePartyMatchesAndEveryKindOfChangeIsCaught()
        {
            string effect = FlyBuff + "|w|5|299.1";
            Assert.Null(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|298.9"))), "the same party, its spell a moment older");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(known: Other))) != null, "an equal-count substitution of the known spell");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|unusable"))) != null, "a shortcut that lost its slot");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "1|MechanicActionBarSlotMemorizedSpell|" + Fly + "|usable"))) != null, "a shortcut moved");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(state: "{\"level\":5,\"hp\":29}"))) != null, "unrelated state changed");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard())) != null, "the effect lost");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|6|299.1"))) != null, "another caster level");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|330"))) != null, "time added");
            var two = Party(Wizard());
            two["x"] = Wizard();
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), two) != null, "a party member more");
            Assert.True(SpellStateCheck.Difference(new Dictionary<string, SpellStateCheck.Member>(), Party(Wizard())) != null, "no record");
            Assert.True(SpellStateCheck.Difference(Party(new SpellStateCheck.Member { Name = "W" }), Party(new SpellStateCheck.Member { Name = "W" })) != null, "an incomplete record");
        }

        private static SpellStateCheck.RefusalFacts Clean() => new SpellStateCheck.RefusalFacts
        {
            ArchiveUnchanged = true, FlightReferences = 10, Unresolved = new[] { FlyBuff, Fly }, Expected = new[] { Fly, FlyBuff }, LoadGameException = true,
        };

        public static void OnlyTheCleanExpectedRefusalQualifies()
        {
            Assert.Null(SpellStateCheck.RefusalProblem(Clean()), "the clean refusal");
            SpellStateCheck.RefusalFacts f = Clean();
            f.ArchiveUnchanged = false;
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "an archive mutation");
            f = Clean();
            f.Unresolved = new[] { Fly, FlyBuff, Other };
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "another missing blueprint (another cause)");
            f = Clean();
            f.Unresolved = new[] { Fly };
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "one of Flight's GUIDs resolves");
            f = Clean();
            f.LoadGameException = false;
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "no load failure observed (a stall or an unrelated exception)");
            f = Clean();
            f.FlightReferences = 0;
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "no Flight reference in the archive");
            f = Clean();
            f.Writes = 1;
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "a write");
            f = Clean();
            f.Loaded = true;
            Assert.True(SpellStateCheck.RefusalProblem(f) != null, "control reached");
        }
    }
}
