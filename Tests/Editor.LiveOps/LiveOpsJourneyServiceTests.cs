using Newtonsoft.Json.Linq;
using NUnit.Framework;
using R3;
using Sonat.Core.Persistence;
using Sonat.Journey.EditorTests;
using Sonat.LiveOps;
using Sonat.LiveOps.Model;
using static Sonat.Journey.EditorTests.JourneyTestFactory;

namespace Sonat.Journey.LiveOps.EditorTests
{
    public class LiveOpsJourneyServiceTests
    {
        private sealed class OverriddenJourney : LiveOpsJourneyService
        {
            private JObject m_Overrides = new JObject();

            public OverriddenJourney(JourneyData data)
                : base(data, new StorageService(new InMemoryStorageBackend()), null, new FakeLevelProvider())
            {
            }

            public void SetOverrides(JObject overrides)
            {
                m_Overrides = overrides;
                ReapplyData();
            }

            protected override JToken ComposePatch(JToken liveOpsPayload)
            {
                var patch = liveOpsPayload is JObject payload ? (JObject)payload.DeepClone() : new JObject();
                patch.Merge(m_Overrides);
                return patch;
            }
        }

        private sealed class CachedManifestJourney : LiveOpsJourneyService
        {
            private readonly LiveOpsAsset m_Cached;

            public CachedManifestJourney(JourneyData data, FakeLevelProvider levels, LiveOpsAsset cached)
                : base(data, new StorageService(new InMemoryStorageBackend()), null, levels)
            {
                m_Cached = cached;
            }

            protected override LiveOpsAsset FindCachedAsset() => m_Cached;
        }

        private LiveOpsJourneyService m_Journey;
        private int m_DataChanges;

        [SetUp]
        public void SetUp()
        {
            m_Journey = new LiveOpsJourneyService(TwoJourneys(), new StorageService(new InMemoryStorageBackend()), null,
                new FakeLevelProvider());
            m_Journey.Init();
            m_DataChanges = 0;
            m_Journey.OnDataChanged.Subscribe(_ => m_DataChanges++);
        }

        [TearDown]
        public void TearDown() => m_Journey.Dispose();

        private static LiveOpsAsset Asset(string payload)
            => new LiveOpsAsset { Key = LiveOpsJourneyService.LiveOpsAssetKey, Payload = JToken.Parse(payload) };

        [Test]
        public void IsALiveOpsFeature_KeyedJourney()
        {
            Assert.IsInstanceOf<ILiveOpsFeature>(m_Journey);
            Assert.AreEqual("journey", m_Journey.LiveOpsKey);
        }

        [Test]
        public void Apply_PatchesItsOwnData()
        {
            var asset = Asset(@"{ ""unlockLevel"": 12, ""journeys"": [ { ""id"": ""c"", ""episodes"": [ { ""id"": ""x"", ""levelCount"": 5 } ] } ] }");

            m_Journey.Apply(asset);

            Assert.AreSame(asset, m_Journey.Asset);
            Assert.AreEqual(12, m_Journey.Data.unlockLevel);
            Assert.AreEqual(1, m_Journey.EpisodeCount);
            Assert.AreEqual(1, m_DataChanges);
        }

        [Test]
        public void Apply_EqualAssetFromANewManifest_PatchesOnce()
        {
            m_Journey.Apply(Asset(@"{ ""unlockLevel"": 12 }"));
            m_Journey.Apply(Asset(@"{ ""unlockLevel"": 12 }"));

            Assert.AreEqual(1, m_DataChanges);
        }

        [Test]
        public void Apply_Null_IsIgnored()
        {
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, "[Sonat.Journey.LiveOps] Received a null asset; skipped.");

            m_Journey.Apply(null);

            Assert.AreEqual(0, m_DataChanges);
        }

        [Test]
        public void ComposePatch_LayersAGameOverride()
        {
            var journey = new OverriddenJourney(TwoJourneys());
            journey.Init();
            journey.Apply(Asset(@"{ ""unlockLevel"": 12 }"));

            journey.SetOverrides(JObject.Parse(@"{ ""enabled"": false }"));

            Assert.AreEqual(12, journey.Data.unlockLevel);
            Assert.IsFalse(journey.Data.enabled);
            journey.Dispose();
        }

        [Test]
        public void TheCachedManifest_IsAppliedBeforeTheFirstRunBaseline()
        {
            // Built in, 45 levels beaten would finish e1 and e2; the cached data makes e1 50 levels long.
            var cached = Asset(@"{ ""journeys"": [ { ""id"": ""a"", ""episodes"": [ { ""id"": ""e1"", ""levelCount"": 50 }, { ""id"": ""e2"", ""levelCount"": 20 } ] } ] }");
            var journey = new CachedManifestJourney(TwoJourneys(), new FakeLevelProvider(45), cached);

            journey.Init();

            Assert.AreEqual("e1", journey.CurrentEpisode.Id);
            Assert.AreEqual(JourneyEpisodeState.Current, journey.GetEpisodeState(0));
            Assert.IsFalse(journey.State.claimedEpisodes.Contains("e1"));
            journey.Dispose();
        }
    }
}
