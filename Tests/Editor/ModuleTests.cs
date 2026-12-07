using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using FirebaseKit.Editor;

namespace FirebaseKit.Tests
{
    public class ModuleTests
    {
        [Test]
        public void SettingsDefaults()
        {
            var s = ScriptableObject.CreateInstance<FirebaseKitSettings>();
            Assert.IsTrue(s.initializeOnStart);
            Assert.IsTrue(s.analytics.collectionEnabled);
            Assert.IsFalse(s.analytics.logAdRevenue);
            Assert.IsTrue(s.crashlytics.collectionEnabled);
            Assert.AreEqual(BreadcrumbLevel.Error, s.crashlytics.breadcrumbs);
            Assert.IsFalse(s.messaging.enabled);
            Object.DestroyImmediate(s);
        }

        [Test]
        public void AdRevenueParametersMatchGoogle()
        {
            var p = AdRevenueBridge.BuildParameters("AdMob", "AdMob Network", "rewarded", null, null, 0.0012);
            var d = new Dictionary<string, object>();
            foreach (var pair in p) d[pair.Key] = pair.Value;
            Assert.AreEqual("AdMob", d["ad_platform"]);
            Assert.AreEqual("AdMob Network", d["ad_source"]);
            Assert.AreEqual("rewarded", d["ad_format"]);
            Assert.IsFalse(d.ContainsKey("ad_unit_name"));
            Assert.AreEqual("USD", d["currency"]);
            Assert.AreEqual(0.0012, d["value"]);
            Assert.IsNull(AnalyticsRules.CheckEventName(AdRevenueBridge.EventName));
        }

        [TestCase(BreadcrumbLevel.None, LogType.Error, false)]
        [TestCase(BreadcrumbLevel.Error, LogType.Error, true)]
        [TestCase(BreadcrumbLevel.Error, LogType.Assert, true)]
        [TestCase(BreadcrumbLevel.Error, LogType.Warning, false)]
        [TestCase(BreadcrumbLevel.Warning, LogType.Warning, true)]
        [TestCase(BreadcrumbLevel.Warning, LogType.Log, false)]
        [TestCase(BreadcrumbLevel.All, LogType.Log, true)]
        [TestCase(BreadcrumbLevel.All, LogType.Exception, false)]
        public void BreadcrumbLevels(BreadcrumbLevel level, LogType type, bool expected) =>
            Assert.AreEqual(expected, CrashlyticsKit.ShouldRecord(level, type, "message"));

        [Test]
        public void BreadcrumbsSkipKitMessagesAndAreCut()
        {
            Assert.IsFalse(CrashlyticsKit.ShouldRecord(BreadcrumbLevel.All, LogType.Error, "[FirebaseKit] something"));
            Assert.AreEqual(CrashlyticsKit.MaxBreadcrumbLength, CrashlyticsKit.FormatBreadcrumb(LogType.Log, new string('x', 2000)).Length);
        }

        [Test]
        public void CustomKeyText()
        {
            Assert.AreEqual("1.5", CrashlyticsKit.ToText(1.5f));
            Assert.AreEqual("true", CrashlyticsKit.ToText(true));
            Assert.AreEqual("null", CrashlyticsKit.ToText(null));
        }

        [TestCase("all", true)]
        [TestCase("news-EN_1.x~%", true)]
        [TestCase("", false)]
        [TestCase("with space", false)]
        [TestCase("a/b", false)]
        public void TopicNames(string topic, bool valid) => Assert.AreEqual(valid, MessagingKit.IsValidTopic(topic));

        [Test]
        public void EarlyMessagesWaitForAListener()
        {
            var received = new List<PushMessage>();
            System.Action<PushMessage> listener = received.Add;
            var message = new PushMessage("Hi", "Body", new Dictionary<string, string> { { "reward", "50" } }, true, "id", "/topics/all");
            MessagingKit.Receive(message);
            Assert.AreEqual(1, MessagingKit.EarlyCount);

            MessagingKit.OnMessageReceived += listener;
            Assert.AreEqual(0, MessagingKit.EarlyCount);
            Assert.AreEqual(1, received.Count);
            Assert.AreEqual("50", received[0].GetData("reward"));
            Assert.AreEqual("x", received[0].GetData("missing", "x"));

            MessagingKit.Receive(message);
            Assert.AreEqual(2, received.Count);
            MessagingKit.OnMessageReceived -= listener;
        }

        [Test]
        public void WithDefinesAddsOnce()
        {
            Assert.AreEqual("A;B;FIREBASE_APP_ENABLED",
                FirebaseKitModules.WithDefines("A; B;", new[] { "FIREBASE_APP_ENABLED", "A" }));
            Assert.AreEqual("X", FirebaseKitModules.WithDefines(null, new[] { "X", "X" }));
        }

        [Test]
        public void ConfigCheck()
        {
            const string file = FirebaseConfigCheck.AndroidFile;
            Assert.IsFalse(FirebaseConfigCheck.Evaluate(file, new string[0]).Ok);

            var ok = FirebaseConfigCheck.Evaluate(file, new[] { "Assets/google-services.json", "Assets/StreamingAssets/google-services-desktop.json" });
            Assert.IsTrue(ok.Ok);
            Assert.AreEqual("Assets/google-services.json", ok.Path);

            var copyOnly = FirebaseConfigCheck.Evaluate(file, new[] { "Assets/google-services (2).json" });
            Assert.IsNull(copyOnly.Path);
            StringAssert.Contains("Rename", copyOnly.Problems[0]);

            var both = FirebaseConfigCheck.Evaluate(file, new[] { "Assets/google-services.json", "Assets/google-services (2).json" });
            Assert.AreEqual("Assets/google-services.json", both.Path);
            Assert.AreEqual(1, both.Problems.Count);

            Assert.IsNull(FirebaseConfigCheck.Evaluate(file, new[] { "Assets/a/google-services.json", "Assets/b/google-services.json" }).Path);
        }
    }
}
