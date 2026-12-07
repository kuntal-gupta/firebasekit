using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FirebaseKit.Tests
{
    public class FirebaseManagerTests
    {
        [SetUp]
        public void SetUp()
        {
            FirebaseManager.ResetForTests();
            FirebaseManager.SkipModulesForTests = true;
        }

        [TearDown]
        public void TearDown() => FirebaseManager.ResetForTests();

        [Test]
        public void QueuesCallsUntilReady()
        {
            var ran = 0;
            FirebaseManager.WhenReady(() => ran++);
            FirebaseManager.WhenReady(() => ran++);
            Assert.AreEqual(0, ran);
            Assert.AreEqual(2, FirebaseManager.PendingCount);

            FirebaseManager.SetStatusForTests(FirebaseStatus.Ready);
            Assert.AreEqual(2, ran);
            Assert.AreEqual(0, FirebaseManager.PendingCount);
        }

        [Test]
        public void RunsAtOnceWhenReady()
        {
            FirebaseManager.SetStatusForTests(FirebaseStatus.Ready);
            var ran = false;
            FirebaseManager.WhenReady(() => ran = true);
            Assert.IsTrue(ran);
        }

        [Test]
        public void RaisesOnReady()
        {
            var raised = false;
            FirebaseManager.OnReady += () => raised = true;
            FirebaseManager.SetStatusForTests(FirebaseStatus.Ready);
            Assert.IsTrue(raised);
            Assert.IsTrue(FirebaseManager.IsReady);
        }

        [Test]
        public void FailureDropsQueuedCalls()
        {
            var ran = false;
            string reason = null;
            FirebaseManager.OnInitFailed += r => reason = r;
            FirebaseManager.WhenReady(() => ran = true);

            LogAssert.Expect(LogType.Error, "[FirebaseKit] test failure");
            LogAssert.Expect(LogType.Warning, "[FirebaseKit] 1 call(s) made before Firebase started were dropped.");
            FirebaseManager.SetStatusForTests(FirebaseStatus.Failed);

            Assert.IsFalse(ran);
            Assert.AreEqual("test failure", reason);
            Assert.AreEqual(0, FirebaseManager.PendingCount);

            FirebaseManager.WhenReady(() => ran = true);
            Assert.IsFalse(ran);
            Assert.AreEqual(0, FirebaseManager.PendingCount);
        }

        [Test]
        public void SdkMissingDropsCalls()
        {
            FirebaseManager.SetStatusForTests(FirebaseStatus.SdkMissing);
            var ran = false;
            FirebaseManager.WhenReady(() => ran = true);
            Assert.IsFalse(ran);
            Assert.AreEqual(0, FirebaseManager.PendingCount);
        }

        [Test]
        public void ThrowingQueuedCallDoesNotStopOthers()
        {
            var ran = false;
            FirebaseManager.WhenReady(() => throw new System.InvalidOperationException("boom"));
            FirebaseManager.WhenReady(() => ran = true);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: boom");
            FirebaseManager.SetStatusForTests(FirebaseStatus.Ready);
            Assert.IsTrue(ran);
        }
    }
}
