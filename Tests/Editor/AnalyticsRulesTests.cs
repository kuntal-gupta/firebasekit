using System.Collections.Generic;
using NUnit.Framework;

namespace FirebaseKit.Tests
{
    public class AnalyticsRulesTests
    {
        [TestCase("level_start")]
        [TestCase("Boss2_beaten")]
        [TestCase("a")]
        public void AcceptsValidEventNames(string name) => Assert.IsNull(AnalyticsRules.CheckEventName(name));

        [TestCase(null)]
        [TestCase("")]
        [TestCase("2fast")]
        [TestCase("_start")]
        [TestCase("level start")]
        [TestCase("level-start")]
        [TestCase("firebase_custom")]
        [TestCase("google_x")]
        [TestCase("ga_x")]
        [TestCase("first_open")]
        [TestCase("session_start")]
        [TestCase("abcdefghijabcdefghijabcdefghijabcdefghijX")] // 41 characters
        public void RejectsInvalidEventNames(string name) => Assert.IsNotNull(AnalyticsRules.CheckEventName(name));

        [Test]
        public void UserPropertyNamesAreLimitedTo24()
        {
            Assert.IsNull(AnalyticsRules.CheckUserPropertyName("abcdefghijabcdefghijabcd"));
            Assert.IsNotNull(AnalyticsRules.CheckUserPropertyName("abcdefghijabcdefghijabcde"));
        }

        [Test]
        public void ConvertsValueTypes()
        {
            AssertKind(5, AnalyticsRules.ValueKind.Long);
            AssertKind(5L, AnalyticsRules.ValueKind.Long);
            AssertKind(true, AnalyticsRules.ValueKind.Long);
            AssertKind(1.5f, AnalyticsRules.ValueKind.Double);
            AssertKind(1.5d, AnalyticsRules.ValueKind.Double);
            AssertKind(1.5m, AnalyticsRules.ValueKind.Double);
            AssertKind("x", AnalyticsRules.ValueKind.String);
            AssertKind(Mode.Hard, AnalyticsRules.ValueKind.String);

            AnalyticsRules.TryConvert(true, out var b, out _);
            Assert.AreEqual(1L, b.Long);
            AnalyticsRules.TryConvert(Mode.Hard, out var e, out _);
            Assert.AreEqual("Hard", e.String);
            Assert.IsFalse(AnalyticsRules.TryConvert(null, out _, out _));
        }

        [Test]
        public void CutsLongStrings()
        {
            AnalyticsRules.TryConvert(new string('x', 150), out var value, out var truncated);
            Assert.IsTrue(truncated);
            Assert.AreEqual(AnalyticsRules.MaxParameterValueLength, value.String.Length);
        }

        [Test]
        public void PrepareParametersSkipsBadOnesAndReports()
        {
            var problems = new List<string>();
            var input = new List<KeyValuePair<string, object>>
            {
                new KeyValuePair<string, object>("score", 10),
                new KeyValuePair<string, object>("bad name", 1),
                new KeyValuePair<string, object>("empty", null),
                new KeyValuePair<string, object>("score", 20),
            };
            var result = AnalyticsRules.PrepareParameters(input, problems);
            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(10L, result[0].Value.Long);
            Assert.AreEqual(3, problems.Count);
        }

        [Test]
        public void KeepsAtMost25Parameters()
        {
            var problems = new List<string>();
            var input = new List<KeyValuePair<string, object>>();
            for (var i = 0; i < 30; i++) input.Add(new KeyValuePair<string, object>("p" + i, i));
            var result = AnalyticsRules.PrepareParameters(input, problems);
            Assert.AreEqual(AnalyticsRules.MaxParametersPerEvent, result.Count);
            Assert.AreEqual(5, problems.Count);
        }

        [Test]
        public void DescribeListsParameters()
        {
            var problems = new List<string>();
            var prepared = AnalyticsRules.PrepareParameters(new Dictionary<string, object> { { "level", 3 }, { "mode", "hard" } }, problems);
            Assert.AreEqual("level_end (level=3, mode=\"hard\")", AnalyticsKit.Describe("level_end", prepared));
        }

        private enum Mode { Easy, Hard }

        private static void AssertKind(object value, AnalyticsRules.ValueKind kind)
        {
            Assert.IsTrue(AnalyticsRules.TryConvert(value, out var converted, out _));
            Assert.AreEqual(kind, converted.Kind, $"for {value}");
        }
    }
}
