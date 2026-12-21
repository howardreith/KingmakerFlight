using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace KingmakerFlight.Tests
{
    /// <summary>Minimal dependency-free runner: every public static void method of a class ending in "Tests" is a test.</summary>
    public static class TestRunner
    {
        public static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--sample-pr42")
            {
                ReviewComparison.Measure(Console.Out);
                return 0;
            }
            if (args.Length == 1 && args[0] == "--sample-vertical")
            {
                VerticalMotionTests.PrintSamples(Console.Out);
                return 0;
            }
            List<MethodInfo> tests = typeof(TestRunner).Assembly.GetTypes()
                .Where(t => t.Name.EndsWith("Tests", StringComparison.Ordinal))
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 0)
                .OrderBy(m => m.DeclaringType.Name + "." + m.Name, StringComparer.Ordinal)
                .ToList();
            int failed = 0;
            foreach (MethodInfo test in tests)
            {
                string name = test.DeclaringType.Name + "." + test.Name;
                try
                {
                    test.Invoke(null, null);
                    Console.WriteLine("PASS " + name);
                }
                catch (TargetInvocationException exception)
                {
                    failed++;
                    Console.WriteLine("FAIL " + name + ": " + exception.InnerException.Message);
                }
            }

            Console.WriteLine("RESULT total=" + tests.Count + " passed=" + (tests.Count - failed) + " failed=" + failed);
            return failed == 0 && tests.Count > 0 ? 0 : 1;
        }
    }

    public static class Assert
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception(message + ": expected <" + expected + "> but was <" + actual + ">");
        }

        public static void Near(float expected, float actual, string message)
        {
            if (Math.Abs(expected - actual) > 0.0001f) throw new Exception(message + ": expected " + expected + " but was " + actual);
        }

        public static void Null(object value, string message)
        {
            if (value != null) throw new Exception(message + ": was <" + value + ">");
        }

        public static void Contains(string expectedFragment, string actual, string message)
        {
            if (actual == null || actual.IndexOf(expectedFragment, StringComparison.Ordinal) < 0) throw new Exception(message + ": <" + actual + "> lacks <" + expectedFragment + ">");
        }
    }
}
