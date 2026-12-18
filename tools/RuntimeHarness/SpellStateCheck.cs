using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage A's missing-mod verdicts, with no game types (linked into the offline tests): whether a loaded party is
    /// the one a producer saved, and whether a refused load is the clean, expected refusal.
    /// </summary>
    internal static class SpellStateCheck
    {
        /// <summary>One party member as recorded: its parts in a canonical text form (the harness's JSON, unindented).</summary>
        internal sealed class Member
        {
            public string Name;
            public string Books;
            public string Bar;
            public string State;
            public string[] FlyEffects = new string[0];
        }

        /// <summary>
        /// Null when every party member is the one saved: the same spellbooks (each spell known by its GUID per level, each
        /// prepared slot's spell and availability, the spontaneous uses), the same action bar entries (index, slot type,
        /// spell GUID, and whether the slot is usable from its spellbook), the same Fly effects (spell, caster, caster level;
        /// no more time left than when saved and at most 30 s less), and the same unrelated state (level, hit points, the
        /// six ability scores, features, abilities, toggles, equipment, ground). Otherwise the first difference.
        /// </summary>
        internal static string Difference(IDictionary<string, Member> saved, IDictionary<string, Member> now)
        {
            if (saved == null || now == null || saved.Count == 0) return "no record";
            if (!saved.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(now.Keys.OrderBy(k => k, StringComparer.Ordinal))) return "the party differs";
            foreach (KeyValuePair<string, Member> pair in saved)
            {
                Member x = pair.Value, y = now[pair.Key];
                string who = x.Name;
                if (x.Books == null || x.Bar == null || x.State == null) return who + ": incomplete record";
                if (x.Books != y.Books) return who + ": spellbooks differ: " + y.Books;
                if (x.Bar != y.Bar) return who + ": action bar differs: " + y.Bar;
                if (x.State != y.State) return who + ": state differs: " + y.State;
                string[] e0 = x.FlyEffects ?? new string[0], e1 = y.FlyEffects ?? new string[0];
                if (e0.Length != e1.Length) return who + ": Fly effects differ (" + e1.Length + " now, " + e0.Length + " saved)";
                for (int i = 0; i < e0.Length; i++)
                {
                    string[] p = e0[i].Split('|'), q = e1[i].Split('|');
                    if (p.Length != 4 || q.Length != 4) return who + ": malformed Fly effect";
                    double left0 = double.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture), left1 = double.Parse(q[3], System.Globalization.CultureInfo.InvariantCulture);
                    if (p[0] != q[0] || p[1] != q[1] || p[2] != q[2] || left1 > left0 + 0.5 || left1 < left0 - 30) return who + ": Fly effect differs: " + e1[i] + " vs " + e0[i];
                }
            }

            return null;
        }

        /// <summary>What a refused load is judged on.</summary>
        internal struct RefusalFacts
        {
            /// <summary>The input archive after the attempt is byte-identical to before it (or differs by the load counter only).</summary>
            public bool ArchiveUnchanged;

            /// <summary>References in the archive to Flight's own Fly GUIDs.</summary>
            public int FlightReferences;

            /// <summary>Every 32-digit GUID in the archive's party and player data that resolved to no blueprint in this process.</summary>
            public string[] Unresolved;

            /// <summary>Flight's own Fly GUIDs (the only ones expected to be unresolved with Flight absent).</summary>
            public string[] Expected;

            /// <summary>The game's own load failure (its LoadGameException) was observed.</summary>
            public bool LoadGameException;

            /// <summary>The game reached control (a loaded party) anyway.</summary>
            public bool Loaded;

            /// <summary>Saves requested, prepared or refused during the attempt.</summary>
            public int Writes;
        }

        /// <summary>
        /// Null when a refused load is the expected clean refusal: the input untouched, nothing written, no control reached,
        /// the game's own load failure observed, and exactly Flight's own Fly GUIDs (referenced by the archive) unresolved,
        /// so no other missing blueprint can explain it. Otherwise why it does not qualify. The cause is the observation, not
        /// an inference: the failing deserialization itself is not visible.
        /// </summary>
        internal static string RefusalProblem(RefusalFacts f)
        {
            if (!f.ArchiveUnchanged) return "the input archive changed";
            if (f.Writes != 0) return "a save operation was requested";
            if (f.Loaded) return "the game reached control";
            if (!f.LoadGameException) return "no load failure of the game's was observed";
            if (f.FlightReferences <= 0) return "the archive holds no reference to Flight's Fly";
            string[] unresolved = (f.Unresolved ?? new string[0]).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(g => g, StringComparer.OrdinalIgnoreCase).ToArray();
            string[] expected = (f.Expected ?? new string[0]).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(g => g, StringComparer.OrdinalIgnoreCase).ToArray();
            if (!unresolved.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase))
                return "the unresolved GUIDs are not exactly Flight's: " + string.Join(", ", unresolved);
            return null;
        }
    }
}
