using System;
using System.Collections.Generic;
using Sonat.Core.ServerTime;

namespace Sonat.Journey.EditorTests
{
    internal sealed class FakeTimeScheduler : ITimeScheduler
    {
        private readonly List<Scheduled> m_Scheduled = new List<Scheduled>();

        public event Action<long> OnSecondTick { add { } remove { } }

        public long LastScheduledMilliseconds => m_Scheduled.Count == 0 ? 0 : m_Scheduled[m_Scheduled.Count - 1].At;

        public IDisposable ScheduleAt(long utcMilliseconds, Action<long> callback)
        {
            var scheduled = new Scheduled(utcMilliseconds, callback, m_Scheduled);
            m_Scheduled.Add(scheduled);
            return scheduled;
        }

        public void FireDue(long nowMilliseconds)
        {
            foreach (var scheduled in m_Scheduled.ToArray())
            {
                if (scheduled.At > nowMilliseconds) continue;
                scheduled.Dispose();
                scheduled.Callback(nowMilliseconds);
            }
        }

        public void Init() { }
        public void Dispose() { }

        private sealed class Scheduled : IDisposable
        {
            private readonly List<Scheduled> m_Owner;

            public Scheduled(long at, Action<long> callback, List<Scheduled> owner)
            {
                At = at;
                Callback = callback;
                m_Owner = owner;
            }

            public long At { get; }
            public Action<long> Callback { get; }

            public void Dispose() => m_Owner.Remove(this);
        }
    }
}
