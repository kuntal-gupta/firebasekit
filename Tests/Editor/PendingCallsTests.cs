using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace FirebaseKit.Tests
{
    public class PendingCallsTests
    {
        [Test]
        public void RunsCallsInOrder()
        {
            var calls = new PendingCalls();
            var order = new List<int>();
            calls.Add(() => order.Add(1));
            calls.Add(() => order.Add(2));
            calls.RunAll();
            CollectionAssert.AreEqual(new[] { 1, 2 }, order);
            Assert.AreEqual(0, calls.Count);
        }

        [Test]
        public void DropsOldestWhenFull()
        {
            var calls = new PendingCalls(2);
            var order = new List<int>();
            for (var i = 1; i <= 3; i++) { var n = i; calls.Add(() => order.Add(n)); }
            Assert.AreEqual(1, calls.Dropped);
            calls.RunAll();
            CollectionAssert.AreEqual(new[] { 2, 3 }, order);
        }

        [Test]
        public void ThrowingCallDoesNotStopTheRest()
        {
            var calls = new PendingCalls();
            var ran = false;
            var errors = 0;
            calls.Add(() => throw new InvalidOperationException());
            calls.Add(() => ran = true);
            calls.RunAll(_ => errors++);
            Assert.IsTrue(ran);
            Assert.AreEqual(1, errors);
        }

        [Test]
        public void IgnoresNullAndClearResetsDropped()
        {
            var calls = new PendingCalls(1);
            calls.Add(null);
            Assert.AreEqual(0, calls.Count);
            calls.Add(() => { });
            calls.Add(() => { });
            calls.Clear();
            Assert.AreEqual(0, calls.Count);
            Assert.AreEqual(0, calls.Dropped);
        }
    }
}
