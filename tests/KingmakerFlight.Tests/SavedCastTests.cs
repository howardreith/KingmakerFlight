using System;
using System.IO;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 13 stage D round 4 (Codex R1-F1): a flight on a spell is saved with its cast (the ability, the caster, the recipient
    /// and the cast's effective level) and resumes only on an effect whose own context has exactly those.
    /// </summary>
    public static class SavedCastTests
    {
        private static readonly AltitudeLimits Limits = new AltitudeLimits(.5f, 9f);

        private static FlightSnapshot Row(string unit, string reference, string source = "red") => new FlightSnapshot
        {
            Unit = unit, Area = "area", Part = "part", Scene = "map/support", Surface = "floor",
            Source = source, Reference = reference, EndTicks = 635000000000000000,
            X = 20.25f, Y = 1.408f, Z = 10.75f, Height = 2.5f, Radius = .5f
        };

        private static FlightSnapshot SpellRow(string unit, string reference, string caster, int level)
        {
            FlightSnapshot r = Row(unit, reference, "fly");
            r.SpellAbility = "ability";
            r.SpellCaster = caster;
            r.SpellRecipient = unit;
            r.SpellCasterLevel = level;
            return r;
        }

        private static FlyCastFacts Loaded(string recipient, string caster, int level) => new FlyCastFacts
        {
            Recognized = true, CasterLevel = level, CasterResolved = true, Active = true, Suppressed = false,
            Remaining = TimeSpan.FromSeconds(290), Admitted = true, Ability = "ability", Caster = caster, Recipient = recipient,
        };

        private sealed class Body : IFlightBody
        {
            public Body(string id) { Id = id; }
            public string Id { get; }
            public bool Exists => true;
            public bool CanPlace => true;
            public bool NativeWriterActive => false;
            public float Carrier;
            public int Writes;
            public float NativeHeight => Carrier;
            public void WriteCarrier(float metres) { Carrier = metres; Writes++; }
            public void Place() { }
        }

        public static void AWingsOnlySaveKeepsTheFirstVersionsBytes()
        {
            byte[] data = FlightSnapshot.Encode(new[] { Row("A", "1") }, "header", "player", "party");
            Assert.Equal(1, BitConverter.ToInt32(data, 0), "version 1 when no row carries a cast");
            var back = FlightSnapshot.Decode(data, "header", "player", "party", Limits);
            Assert.True(back.Count == 1 && !back[0].HasCast, "the Wings row reads back without a cast");
        }

        public static void ASpellRowRoundTripsItsCastBesideAWingsRow()
        {
            byte[] data = FlightSnapshot.Encode(new[] { SpellRow("A", "1", "W", 5), Row("B", "2") }, "header", "player", "party");
            Assert.Equal(2, BitConverter.ToInt32(data, 0), "version 2 when a row carries a cast");
            var back = FlightSnapshot.Decode(data, "header", "player", "party", Limits);
            Assert.True(back[0].HasCast && back[0].SpellAbility == "ability" && back[0].SpellCaster == "W" && back[0].SpellRecipient == "A"
                && back[0].SpellCasterLevel == 5, "the spell row's cast");
            Assert.True(!back[1].HasCast, "the Wings row has none");
        }

        public static void AnIncompleteCastIsNeitherWrittenNorRead()
        {
            FlightSnapshot bad = SpellRow("A", "1", "W", 0);
            bool refused = false;
            try { FlightSnapshot.Encode(new[] { bad }, "header", "player", "party"); }
            catch (InvalidDataException) { refused = true; }
            Assert.True(refused, "a cast without a positive level is not written");
            bad = SpellRow("A", "1", "", 5);
            refused = false;
            try { FlightSnapshot.Encode(new[] { bad }, "header", "player", "party"); }
            catch (InvalidDataException) { refused = true; }
            Assert.True(refused, "a cast without its caster is not written");
        }

        public static void TheSavedCastResumesOnlyOnTheSameCast()
        {
            // A self cast (the Wizard flies on its own Fly) and an ally cast (the Wizard's Fly on a companion) both resume.
            FlightSnapshot self = SpellRow("W", "1", "W", 5);
            Assert.Null(FlySpellRules.SavedCastRefusal(self, Loaded("W", "W", 5)), "a self cast");
            FlightSnapshot ally = SpellRow("A", "1", "W", 5);
            Assert.Null(FlySpellRules.SavedCastRefusal(ally, Loaded("A", "W", 5)), "an ally cast");
            Assert.Null(FlySpellRules.ResumeRefusal(ally, Loaded("A", "W", 5), false), "and the whole resume decision");

            // Another caster that resolves in the game, and a changed positive level on the same bound row, are not the saved cast.
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(ally, Loaded("A", "S", 5)), "another resolving caster");
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(ally, Loaded("A", "W", 7)), "a changed positive level");
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(ally, Loaded("B", "W", 5)), "another recipient");
            FlyCastFacts other = Loaded("A", "W", 5); other.Ability = "another ability";
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(ally, other), "another ability");

            // A spell row without its cast is refused; the cast's own validity still comes first, the load last.
            Assert.Equal(FlySpellRules.SavedCastMissing, FlySpellRules.SavedCastRefusal(Row("A", "1", "fly"), Loaded("A", "W", 5)), "no saved cast");
            FlyCastFacts unresolved = Loaded("A", "W", 5); unresolved.CasterResolved = false;
            Assert.Equal(FlySpellRules.CasterUnresolved, FlySpellRules.ResumeRefusal(ally, unresolved, false), "an unresolved caster first");
            Assert.Equal(FlySpellRules.LoadRefusal(true), FlySpellRules.ResumeRefusal(ally, Loaded("A", "W", 5), true), "then the load");
        }

        public static void ARefusedSpellRowWritesNothingAndTheWingsRowStillResumes()
        {
            // The native resume decides each row on its own and refuses before the controller is asked (no altitude write): here the
            // spell row's level changed, so it is never resumed; the Wings row, decided on its own, takes off at its saved height.
            var controller = new FlightController(Limits);
            var spellBody = new Body("A");
            var wingsBody = new Body("B");
            FlightSnapshot spell = SpellRow("A", "1", "W", 5), wings = Row("B", "2");
            string refusal = FlySpellRules.ResumeRefusal(spell, Loaded("A", "W", 6), false);
            Assert.Equal(FlySpellRules.SavedCastChanged, refusal, "the spell row is refused");
            Assert.True(spellBody.Writes == 0 && !controller.IsAirborne("A"), "nothing written for the refused row");
            FlightSnapshot current = Row("B", "2");
            Assert.Null(wings.Resume(controller, wingsBody, "red#1", current, 1, true), "the Wings row resumes");
            Assert.True(controller.IsAirborne("B") && Math.Abs(wingsBody.Carrier - 2.5f) < 1f, "at its saved height");
        }
    }
}
