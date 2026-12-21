using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class RouteWindowTests
    {
        public static void OneStationaryPreviewSurvivesHeightOnlyEdits()
        {
            var route = new RouteWindow(0f);
            for (int i = 1; i <= 120; i++)
            {
                float now = i / 60f;
                route.Motion(now);
                Assert.True(!route.PreviewDue(now, true, true), "moving cursor");
            }
            Assert.True(!route.PreviewDue(2.149f, true, true), "before stillness");
            Assert.True(!route.PreviewDue(2.2f, true, false), "exploration");
            Assert.True(!route.PreviewDue(2.2f, false, true), "straight up");
            Assert.True(route.PreviewDue(2.2f, true, true), "show combat price");
            int preview = route.Begin();
            route.Motion(3.2f);
            Assert.True(route.Accepts(preview, true, true), "pure height edit retains path");
            Assert.True(!route.PreviewDue(11f, true, true), "no repeat even on busy agent");
            route.StartMoved(11f);
            Assert.True(!route.Accepts(preview, true, true), "stale origin");
            for (int i = 12; i < 20; i++) route.StartMoved(i);
            Assert.True(!route.PreviewDue(19.1f, true, true), "still moving");
            Assert.True(route.PreviewDue(19.16f, true, true), "fresh stable start");
        }

        public static void OnlyLatestClickCanAnswerOnceEvenInReverseOrder()
        {
            var route = new RouteWindow(1f);
            int a = route.Begin(), b = route.Begin(), c = route.Begin();
            Assert.True(route.Accepts(c, true, true), "quick click bypasses dwell");
            Assert.True(!route.Accepts(b, true, true) && !route.Accepts(a, true, true), "late B then A");
            Assert.True(!route.Accepts(c, true, false), "already delivered or timed out");
            Assert.True(!route.Accepts(c, false, true), "Stop, selection, turn or slot changed");
            var next = new RouteWindow(2f);
            int replacement = next.Begin();
            Assert.True(a == replacement && !route.Accepts(a, false, true), "generation numbers are local");
            Assert.True(next.Accepts(replacement, true, true), "fresh command");
        }
    }
}
