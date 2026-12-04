using System;
using Sonat.Core.ServerTime;

namespace Sonat.Journey.EditorTests
{
    internal sealed class FakeTimeService : ITimeService
    {
        public long Seconds;

        public long UtcNowMilliseconds => Seconds * 1000L;
        public bool IsTimeTrusted => true;
        public event Action<long> OnTimeRecalibrated { add { } remove { } }

        public void Init() { }
        public void Dispose() { }
    }
}
