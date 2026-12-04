using R3;

namespace Sonat.Journey.EditorTests
{
    internal sealed class FakeLevelProvider : IJourneyLevelProvider
    {
        public readonly ReactiveProperty<int> Level;

        public FakeLevelProvider(int beaten = 0) => Level = new ReactiveProperty<int>(beaten);

        public ReadOnlyReactiveProperty<int> CurrentLevel => Level;

        public void Init() { }
        public void Dispose() => Level.Dispose();
    }
}
