using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>One living, targetable ally from the game's line-of-sight query, relative to the chosen origin.</summary>
    public struct MassCandidate
    {
        public readonly string Id;
        public readonly float X, Y, Z;

        public MassCandidate(string id, float x, float y, float z)
        {
            Id = id;
            X = x;
            Y = y;
            Z = z;
        }

        internal float Square => X * X + Y * Y + Z * Z;

        internal bool Near(MassCandidate other)
        {
            float x = X - other.X, y = Y - other.Y, z = Z - other.Z;
            return x * x + y * y + z * z <= MassFly.Spacing * MassFly.Spacing;
        }
    }

    public static class MassFly
    {
        public const float Spacing = 9.144f;

        // A single, materialized choice for this cast. Provider selection remains native.
        // The game's own range test includes body radius and discounts height. It can
        // supply candidates but cannot enforce the spell's maximum pairwise distance.
        public static string[] Select(int casterLevel, IEnumerable<MassCandidate> candidates)
        {
            if (casterLevel <= 0 || candidates == null) return Array.Empty<string>();
            var selected = new List<MassCandidate>();
            foreach (var member in candidates.Where(c => !string.IsNullOrEmpty(c.Id))
                .GroupBy(c => c.Id, StringComparer.Ordinal).Where(group => group.Count() == 1)
                .Select(group => group.Single()).Where(c => c.Square <= Spacing * Spacing)
                .OrderBy(c => c.Square).ThenBy(c => c.Id, StringComparer.Ordinal))
            {
                if (!selected.All(member.Near)) continue;
                selected.Add(member);
                if (selected.Count == casterLevel) break;
            }

            return selected.Select(c => c.Id).ToArray();
        }

        public static TimeSpan Duration(int casterLevel) => TimeSpan.FromMinutes(10d * Math.Max(0, casterLevel));

        public static string GraphProblem(FlyGraphFacts f, bool closeRange, bool oneAllySelector, bool correctRadius, bool provider)
        {
            if (!closeRange || !f.TargetsPoint || !oneAllySelector || !correctRadius)
                return "expected a close-range point with one 30-foot ally selector";
            return FlyGraph.EffectProblem(f, 7, "TenMinutes", provider);
        }
    }
}
