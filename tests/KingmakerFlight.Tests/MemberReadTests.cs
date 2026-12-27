using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The harness's reader of a member that is a field on one build and a property on another (<see cref="MemberRead"/>).</summary>
    public static class MemberReadTests
    {
        private sealed class FieldBuild
        {
            public object DrawnOwner;
            public bool VerticalOnly = true;
        }

        private sealed class PropertyBuild
        {
            public object DrawnOwner { get; set; }
            public bool VerticalOnly { get; set; } = true;
        }

        public static void ANullFieldOrPropertyReadsAsNullWithoutThrowing()
        {
            Assert.True(MemberRead.Value(new FieldBuild(), "DrawnOwner") == null, "a field-based build with no moving owner");
            Assert.True(MemberRead.Value(new PropertyBuild(), "DrawnOwner") == null, "a property-based build with no moving owner");
            var owner = new object();
            Assert.True(ReferenceEquals(MemberRead.Value(new FieldBuild { DrawnOwner = owner }, "DrawnOwner"), owner), "a field's value");
            Assert.True(ReferenceEquals(MemberRead.Value(new PropertyBuild { DrawnOwner = owner }, "DrawnOwner"), owner), "a property's value");
            Assert.True((bool)MemberRead.Value(new FieldBuild(), "VerticalOnly") && (bool)MemberRead.Value(new PropertyBuild(), "VerticalOnly"), "either kind of flag");
        }
    }
}
