using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    // Run the same executable twice, in separate directories beside the reviewed or current product.
    // Reflection is limited to members whose signatures changed during this correction pass.
    internal static class ReviewComparison
    {
        private static string Fingerprint(Type type)
        {
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(type.Assembly.Location))
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        private sealed class Sample
        {
            public readonly FakeBody Body = new FakeBody("valerie");
            public readonly FakeBudget Budget = new FakeBudget();
            public readonly FlightControls Controls;
            public readonly VerticalMotion Motion;
            public readonly ControlContext Context;
            public readonly float Speed;

            public Sample(float? from, float? to, float balance = 18f, float speed = 3f)
            {
                var controller = new FlightController(FlightDefaults.Limits);
                Controls = new FlightControls(controller, .5f, 1f);
                if (from.HasValue) Assert.Null(controller.TryTakeOff(Body, from.Value, "source"), "initial flight");
                Budget.Speed = Speed = speed;
                Budget.Remaining = balance / speed;
                Context = new ControlContext { InCombat = true, TurnBased = true, PartyControllable = true, Budget = Budget,
                    Source = "source", SourceRequired = true, AscentFactor = 2f, DescentFactor = 1f, TakeoffClimbFactor = 2f };
                var quote = Controls.Quote(Body, to, Context);
                var ctor = typeof(VerticalMotion).GetConstructors().Single();
                var args = new object[] { controller, Body, quote, Context.Source, Budget, speed };
                if (ctor.GetParameters().Length == 7)
                {
                    Array.Resize(ref args, 7);
                    args[6] = new Func<string, float>(token => token == Context.Source ? speed : 0f);
                }
                Motion = (VerticalMotion)ctor.Invoke(args);
            }

            public void Step(float delta, bool land = false)
            {
                var tick = typeof(VerticalMotion).GetMethod("Tick");
                tick.Invoke(Motion, tick.GetParameters().Length == 1 ? new object[] { delta } : new object[] { delta, land });
            }

            public void Complete()
            {
                for (int i = 0; !Motion.Finished && i < 600; i++) Step(1f / 60f);
                Assert.True(Motion.Finished, "motion did not finish");
            }
        }

        public static void Measure(TextWriter output)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            output.WriteLine("runner\t" + Fingerprint(typeof(ReviewComparison)));
            output.WriteLine("product\t" + Fingerprint(typeof(VerticalMotion)));
            var window = new RouteWindow(0f);
            var moved = typeof(RouteWindow).GetMethod("StartMoved");
            for (int i = 1; i <= 4; i++)
                moved.Invoke(window, moved.GetParameters().Length == 1 ? new object[] { i * .05f } : new object[] { i * .05f, true });
            output.WriteLine("F1 preview at 200ms\t" + window.PreviewDue(.2f, true, true));
            var approval = AimApproval.Of(AimPlan.Quote(1.37f, 1.37f, 4f, null, CombatMode.TurnBased, true, 14f));
            var redirect = typeof(AimApproval).GetMethod("RedirectRefusal");
            foreach (var change in new[] { "climb", "nearer", "dearer", "foreign" })
            {
                float h = change == "climb" || change == "foreign" ? 1.42f : 1.37f;
                float length = change == "nearer" ? 3.85f : change == "dearer" ? 4.1f : 4f;
                var now = AimPlan.Quote(h, h, length, null, CombatMode.TurnBased, true, 13.85f);
                string reason = redirect == null ? approval.Refusal(now, h, false, true)
                    : (string)redirect.Invoke(approval, new object[] { now, h, false, change != "foreign", true });
                output.WriteLine("F1 " + change + " approved\t" + (reason == null));
            }

            var launch = new Sample(null, .5f, speed: 6f);
            launch.Budget.Speed = 3f; // The grounded generic speed differs from the chosen source.
            launch.Step(.1f);
            output.WriteLine("F3 height at 100ms (m)\t" + launch.Body.NativeHeight.ToString("F6"));
            launch.Budget.Speed = 6f;
            launch.Complete();
            output.WriteLine("F3 final (m)\t" + launch.Body.NativeHeight.ToString("F6"));
            output.WriteLine("F3 billed (s)\t" + launch.Motion.SpentSeconds.ToString("F6"));

            foreach (float start in new[] { 1f, 3f })
            {
                var pad = new Sample(start, 4f - start);
                pad.Step(pad.Motion.Duration / 2f);
                FlightQuote Shown() => pad.Controls.Quote(pad.Body, null, pad.Context);
                var rendered = Shown();
                pad.Step(1f / 60f, true);
                output.WriteLine("F4 " + (start == 1f ? "up" : "down") + " price holds\t" + PadDestinationInput.SameLanding(rendered, Shown()));
            }

            foreach (bool otherSpend in new[] { true, false })
            {
                var low = new Sample(.5f, null, otherSpend ? .5f : 4f);
                low.Step(low.Motion.Duration / 2f);
                if (otherSpend) low.Budget.Spend(low.Body.Id, .05f / low.Speed);
                else low.Budget.Speed = 6f;
                low.Complete();
                Assert.True(low.Body.Grounded, "touchdown");
                output.WriteLine("F5 " + (otherSpend ? "competing spend" : "speed change") + " paid (m)\t"
                    + (low.Motion.SpentSeconds * low.Speed).ToString("F6"));
            }
        }
    }
}
