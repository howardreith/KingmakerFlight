using System.Reflection;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// A product member that is a field on one build and a property on another (the comparison builds keep fields; the
    /// round-10 extraction made some of AimState's properties). The member is chosen by which kind exists, so a field whose value
    /// is null reads as null (Codex round 11, R11-F2: a null-coalescing fallback looked for a property that a field-based build
    /// does not have).
    /// </summary>
    internal static class MemberRead
    {
        public static object Value(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name);
            return field != null ? field.GetValue(target) : target.GetType().GetProperty(name).GetValue(target, null);
        }
    }
}
