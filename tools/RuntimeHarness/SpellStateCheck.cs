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
        // The pinned Call of the Wild stack grants these eight facts to
        // every fixture member. Measured independently from a new provider
        // party and from a standalone party first loaded with the provider.
        // Build the expected state from the saved one. Never filter the actual
        // state or touch a character to make the comparison pass.
        internal static string[] WithProviderGrants(string group, IEnumerable<string> original)
        {
            string[] additions;
            switch (group)
            {
                case "features":
                    additions = new[] { "291391f0e1f94c908b7e6afd42f51786", "4f46e00716d142e2aa3e2d3ada1c4dc7",
                        "832d1e823bac492593272326244766e9", "b11206110fde4d8db12148284e4e8ede", "b885901f47a94a0286f59ba38696afc7" };
                    break;
                case "abilities":
                    additions = new[] { "5b21f6f7f14347948a2b77e3ae7e1fc4", "ab00871bf2914b3ba492fdb2f1af8875" };
                    break;
                case "toggles": additions = new[] { "99ac2e97296b4cb8a616f2509ff84abc" }; break;
                default: throw new ArgumentException("Unexpected grant group", nameof(group));
            }

            string[] saved = original.ToArray();
            if (saved.Any(s => string.IsNullOrEmpty(s) || additions.Contains(s.Split('|')[0])))
                throw new InvalidOperationException("Expected an unmodified standalone grant list");
            return saved.Concat(additions).OrderBy(g => g, StringComparer.Ordinal).ToArray();
        }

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
                    if (p.Length != 6 || q.Length != 6) return who + ": malformed Fly effect";
                    double left0 = double.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture), left1 = double.Parse(q[3], System.Globalization.CultureInfo.InvariantCulture);
                    if (p[0] != q[0] || p[1] != q[1] || p[2] != q[2] || p[4] != q[4] || p[5] != q[5] || left1 > left0 + 0.5 || left1 < left0 - 30)
                        return who + ": Fly effect differs: " + e1[i] + " vs " + e0[i];
                }
            }

            return null;
        }

        // What in a logged line bears on a load: a blueprint or GUID resolution (a word, or a 32-digit GUID), (de)serialization,
        // or the game's load failure. Engine lines about assets and rendering (a mesh "missing read/write flag", asset
        // bundles, fog of war, lightmaps) do not, and are only recorded.
        private static readonly string[] LoadKeywords = { "blueprint", "serializ", "LoadGameException", "PostLoad", "guid", "failed to load save" };
        private static readonly System.Text.RegularExpressions.Regex Guid32 = new System.Text.RegularExpressions.Regex("(?<![0-9a-fA-F])[0-9a-fA-F]{32}(?![0-9a-fA-F])");

        /// <summary>
        /// Null when no logged warning, error, assert or exception ("Type|message | stack") bears on the load; otherwise the
        /// first that does. A warning about a missing reference counts as much as an error.
        /// </summary>
        internal static string LoadProblem(IEnumerable<string> lines)
        {
            foreach (string line in lines ?? new string[0])
            {
                if (string.IsNullOrEmpty(line)) continue;
                if (LoadKeywords.Any(k => line.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) || Guid32.IsMatch(line)) return line.Length > 200 ? line.Substring(0, 200) : line;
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
