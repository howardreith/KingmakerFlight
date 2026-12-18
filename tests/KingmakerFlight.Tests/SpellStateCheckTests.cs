using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 13 R1-F5/F6: the missing-mod verdicts reject substitutions, dead shortcuts, other changes and unclean refusals.</summary>
    public static class SpellStateCheckTests
    {
        private const string Fly = "5c121d81ab314118ae6ef78c45a4fd1a", Other = "4c3d08935262b6544ae97599b3a9556d", FlyBuff = "eae06c421c3247f0ac74878c44dd27ef",
            Toggle = "3a8d34905eae4a74892aed1a5f0d1b6e", OtherToggle = "9a8d34905eae4a74892aed1a5f0d1b6f";

        private static SpellStateCheck.Member Wizard(string known = Fly, string bar = "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|usable\",\"3|MechanicActionBarSlotActivableAbility|" + Toggle + "|bound|usable", string state = "{\"level\":5,\"hp\":30}", params string[] effects) =>
            new SpellStateCheck.Member { Name = "Wizard", Books = "[{\"known\":[[],[],[],[\"" + known + "\"]]}]", Bar = "[\"" + bar + "\"]", State = state, FlyEffects = effects };

        private static Dictionary<string, SpellStateCheck.Member> Party(SpellStateCheck.Member wizard) =>
            new Dictionary<string, SpellStateCheck.Member> { { "w", wizard } };

        public static void TheSamePartyMatchesAndEveryKindOfChangeIsCaught()
        {
            string effect = FlyBuff + "|w|5|299.1|active|unsuppressed";
            Assert.Null(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|298.9|active|unsuppressed"))), "the same party, its spell a moment older");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(known: Other))) != null, "an equal-count substitution of the known spell");
            const string toggle = "\",\"3|MechanicActionBarSlotActivableAbility|";
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|unusable" + toggle + Toggle + "|bound|usable"))) != null, "a shortcut that lost its slot");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "1|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|usable" + toggle + Toggle + "|bound|usable"))) != null, "a shortcut moved");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|usable" + toggle + OtherToggle + "|bound|usable"))) != null,
                "a same-type action substitution (another toggle in the same slot)");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|misbound|usable" + toggle + Toggle + "|bound|usable"))) != null,
                "a shortcut bound to another character's spellbook");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(bar: "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|usable" + toggle + Toggle + "|bound|unusable"))) != null,
                "an invalid non-spell shortcut");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|299.1|active|suppressed"))) != null, "a suppressed effect");
            // R1-F5: the same two Fly entries in the spellbook, but the shortcut lost access to the available prepared copy.
            string prepared = "0|MechanicActionBarSlotMemorizedSpell|" + Fly + "|bound|usable|slot 3:0:available|uses 1|engine available";
            var saved = Party(Wizard(bar: prepared));
            Assert.Null(SpellStateCheck.Difference(saved, Party(Wizard(bar: prepared))), "the same prepared shortcut");
            Assert.True(SpellStateCheck.Difference(saved, Party(Wizard(bar: prepared.Replace("slot 3:0:available", "slot 3:1:spent")))) != null, "the shortcut moved to the spent copy");
            Assert.True(SpellStateCheck.Difference(saved, Party(Wizard(bar: prepared.Replace("uses 1|engine available", "uses 0|engine unavailable:no uses")))) != null,
                "the shortcut no longer reaches the available use (the engine counts none)");
            Assert.True(SpellStateCheck.Difference(saved, Party(Wizard(bar: prepared.Replace("slot 3:0:available", "slot 3:-1:available").Replace("|usable|", "|unusable|")))) != null,
                "the shortcut holds a stale copy no longer in the spellbook");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|299.1|inactive|unsuppressed"))) != null, "an inactive effect");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|299.1"))) != null, "an effect record without its state");
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), Party(Wizard(state: "{\"level\":5,\"hp\":29}"))) != null, "unrelated state changed");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard())) != null, "the effect lost");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|6|299.1|active|unsuppressed"))) != null, "another caster level");
            Assert.True(SpellStateCheck.Difference(Party(Wizard(effects: effect)), Party(Wizard(effects: FlyBuff + "|w|5|330|active|unsuppressed"))) != null, "time added");
            var two = Party(Wizard());
            two["x"] = Wizard();
            Assert.True(SpellStateCheck.Difference(Party(Wizard()), two) != null, "a party member more");
            Assert.True(SpellStateCheck.Difference(new Dictionary<string, SpellStateCheck.Member>(), Party(Wizard())) != null, "no record");
            Assert.True(SpellStateCheck.Difference(Party(new SpellStateCheck.Member { Name = "W" }), Party(new SpellStateCheck.Member { Name = "W" })) != null, "an incomplete record");
        }

        public static void AWarningAboutTheLoadCountsAsMuchAsAnError()
        {
            Assert.Null(SpellStateCheck.LoadProblem(new string[0]), "nothing logged");
            Assert.Null(SpellStateCheck.LoadProblem(new[] { "Warning|Shader unsupported on this platform | ", "Error|Audio device reset | " }), "unrelated lines");
            // The engine lines recorded while the fast-start fixture loads (20261218T042505Z): rendering and asset noise.
            Assert.Null(SpellStateCheck.LoadProblem(new[] {
                @"Error|The AssetBundle 'StreamingAssets\Bundles\common_assets' can't be loaded because another AssetBundle with the same files is already loaded. | ",
                "Warning|Offline Achievement System: Initialized | ",
                "Error|FogOfWarStaticMaskHolder bounds is not completely placed inside in LocationMaskRenderer bounds [JamandisMansionThroneroom_Static] | ",
                "Warning|Mesh used in Particle System Shape Module is not valid, possibly due to missing read/write flag | ",
                "Warning|The loaded level has a different lightmaps mode than the current one. Current: Directional. Loaded: Non-Directional. Will use: Directional. | " }), "the engine lines of an ordinary load");
            Assert.True(SpellStateCheck.LoadProblem(new[] { "Warning|Could not resolve " + Fly + " | " }) != null, "a warning naming only a 32-digit GUID");
            Assert.True(SpellStateCheck.LoadProblem(new[] { "Warning|Failed to find blueprint " + Fly + " | " }) != null, "a warning-only missing reference");
            Assert.True(SpellStateCheck.LoadProblem(new[] { "Warning|Unknown guid " + FlyBuff + " in save | " }) != null, "a warning naming a GUID");
            Assert.True(SpellStateCheck.LoadProblem(new[] { "Exception|LoadGameException: Player.PostLoad | " }) != null, "the game's load failure");
            Assert.True(SpellStateCheck.LoadProblem(new[] { "Error|JsonSerializationException | " }) != null, "a deserialization error");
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
