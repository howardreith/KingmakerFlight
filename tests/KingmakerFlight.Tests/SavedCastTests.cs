using System;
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
            FlightSnapshot r = Row(unit, reference, SpellSources.FlightFly.BuffGuid);
            r.SpellAbility = SpellSources.FlightFly.AbilityGuid;
            r.SpellCaster = caster;
            r.SpellRecipient = unit;
            r.SpellCasterLevel = level;
            return r;
        }

        private static FlyCastFacts Loaded(string recipient, string caster, int level) => new FlyCastFacts
        {
            Recognized = true, CasterLevel = level, CasterResolved = true, Active = true, Suppressed = false,
            Remaining = TimeSpan.FromSeconds(290), Admitted = true, Ability = SpellSources.FlightFly.AbilityGuid, Caster = caster, Recipient = recipient,
        };

        internal sealed class Body : IFlightBody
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

        public static void SpellCastEvidenceDoesNotChangeTheSaveFormat()
        {
            var graph = SpellRow("A", "1", "W", 5);
            var plain = Row("A", "1", graph.Source);
            byte[] data = FlightSnapshot.Encode(new[] { graph, Row("B", "2") }, "header", "player", "party");
            byte[] expected = FlightSnapshot.Encode(new[] { plain, Row("B", "2") }, "header", "player", "party");
            Assert.Equal(1, BitConverter.ToInt32(data, 0), "spell rows use the original format");
            Assert.Equal(Convert.ToBase64String(expected), Convert.ToBase64String(data), "no duplicate cast data");
            var back = FlightSnapshot.Decode(data, "header", "player", "party", Limits);
            Assert.True(!back[0].HasCast && !back[1].HasCast, "the native party graph must supply the original cast");
        }

        public static void OnlyTheOriginalResolvedCastCanWriteAltitude()
        {
            var valid = Loaded("A", "W", 5);
            var suppressed = valid; suppressed.Suppressed = true;
            var expired = valid; expired.Remaining = TimeSpan.Zero;
            var invalid = valid; invalid.CasterResolved = false;
            foreach (var cast in new FlyCastFacts?[] { null, Loaded("A", "S", 5), Loaded("A", "W", 6),
                Loaded("B", "W", 5), suppressed, expired, invalid, valid })
            {
                var body = new Body("A");
                var controller = new FlightController(Limits);
                var row = SpellRow("A", "1", "W", 5);
                var current = Row("A", "1", row.Source);
                bool overloaded = cast.HasValue && cast.Value.Equals(valid);
                string refusal = row.Resume(controller, body, "fly#3", current, 1, true, cast, overloaded);
                Assert.True(refusal != null && body.Writes == 0, "refused before a write");
                Assert.True(row.Resume(controller, body, "fly#4", current, 1, true, valid) != null && body.Writes == 0, "no substitution on retry");
            }
            foreach (string caster in new[] { "W", "A" })
            {
                var body = new Body("A");
                var row = SpellRow("A", "1", caster, 5);
                Assert.Null(row.Resume(new FlightController(Limits), body, "fly#3", Row("A", "1", row.Source),
                    1, true, Loaded("A", caster, 5), false), "self or ally, load legal");
                Assert.Equal(1, body.Writes, "one takeoff");
            }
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
            string refusal = spell.Resume(controller, spellBody, "fly#3", Row("A", "1", spell.Source), 1, true, Loaded("A", "W", 6));
            Assert.Equal(FlySpellRules.SavedCastChanged, refusal, "the spell row is refused");
            Assert.True(spellBody.Writes == 0 && !controller.IsAirborne("A"), "nothing written for the refused row");
            FlightSnapshot current = Row("B", "2");
            Assert.Null(wings.Resume(controller, wingsBody, "red#1", current, 1, true), "the Wings row resumes");
            Assert.True(controller.IsAirborne("B") && Math.Abs(wingsBody.Carrier - 2.5f) < 1f, "at its saved height");
        }
    }
}
