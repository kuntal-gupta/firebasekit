using System;
using System.Collections.Generic;

namespace FirebaseKit
{
    /// <summary>
    /// Calls made before Firebase is ready, run in order once it is. Holds at most <see cref="Capacity"/>
    /// calls; past that the oldest are dropped, so a game that never starts Firebase cannot grow it forever.
    /// </summary>
    internal sealed class PendingCalls
    {
        internal const int DefaultCapacity = 200;

        private readonly Queue<Action> _calls = new Queue<Action>();

        public PendingCalls(int capacity = DefaultCapacity)
        {
            Capacity = Math.Max(1, capacity);
        }

        public int Capacity { get; }
        public int Count => _calls.Count;

        /// <summary>How many calls were dropped because the queue was full.</summary>
        public int Dropped { get; private set; }

        public void Add(Action call)
        {
            if (call == null) return;
            if (_calls.Count >= Capacity)
            {
                _calls.Dequeue();
                Dropped++;
            }
            _calls.Enqueue(call);
        }

        /// <summary>Runs every queued call in order. A call that throws is reported and the rest still run.</summary>
        public void RunAll(Action<Exception> onError = null)
        {
            while (_calls.Count > 0)
            {
                var call = _calls.Dequeue();
                try { call(); }
                catch (Exception exception) { onError?.Invoke(exception); }
            }
        }

        public void Clear()
        {
            _calls.Clear();
            Dropped = 0;
        }
    }
}
