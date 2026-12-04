#if SONAT_JOURNEY_LIVEOPS_RESOLVE
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sonat.Core.Persistence;
using Sonat.Journey.EditorTests;
using Sonat.LiveOps.Defaults;
using Sonat.LiveOps.Model;
using UnityEngine;
using UnityEngine.TestTools;
using static Sonat.Journey.EditorTests.JourneyTestFactory;

namespace Sonat.Journey.LiveOps.EditorTests
{
    /// <summary>com.sonat.liveops 2.0.0 overrides: a <c>journey</c> patch is applied over the build's Default row.</summary>
    public class LiveOpsJourneyOverridesTests
    {
        private LiveOpsJourneyService m_Journey;

        [SetUp]
        public void SetUp()
        {
            m_Journey = new LiveOpsJourneyService(TwoJourneys(), new StorageService(new InMemoryStorageBackend()), null,
                new FakeLevelProvider());
            m_Journey.Init();
        }

        [TearDown]
        public void TearDown() => m_Journey.Dispose();

        private static LiveOpsAsset Patch(string ops, string baseline = null) => new()
        {
            Key = LiveOpsJourneyService.LiveOpsAssetKey,
            Type = "static_data",
            Version = "2",
            Payload = JArray.Parse(ops),
            IsPatch = true,
            BaselineAppVersion = baseline ?? Application.version,
        };

        [Test]
        public void TheDefaultRow_IsTheDataAsAuthored()
        {
            var row = ScriptableObjectJson.ToToken(TwoJourneys());

            Assert.AreEqual("journey", (string)row["id"]);
            Assert.AreEqual(2, ((JArray)row["journeys"]).Count);
            Assert.AreEqual("e1", (string)row["journeys"][0]["episodes"][0]["id"]);
            Assert.AreEqual(100, (long)row["journeys"][0]["episodes"][0]["rewards"][0]["amount"]);
        }

        [Test]
        public void APatchIsAppliedOverTheDefaultRow()
        {
            m_Journey.Apply(Patch("[{\"op\":\"replace\",\"path\":\"/unlockLevel\",\"value\":12}]"));

            Assert.AreEqual(12, m_Journey.Data.unlockLevel);
            Assert.AreEqual(5, m_Journey.EpisodeCount);
        }

        [Test]
        public void APatchCanAddAnEpisodeWithoutABuild()
        {
            m_Journey.Apply(Patch(
                "[{\"op\":\"add\",\"path\":\"/journeys/1/episodes/-\",\"value\":{\"id\":\"e6\",\"levelCount\":20}}]"));

            Assert.AreEqual(6, m_Journey.EpisodeCount);
            Assert.AreEqual("e6", m_Journey.Map.Episodes.Last().Id);
            Assert.AreEqual(120, m_Journey.Map.TotalLevels);
        }

        [Test]
        public void APatchThatDoesNotApply_KeepsTheBuiltInData()
        {
            LogAssert.Expect(LogType.Error, new Regex("not applied"));

            m_Journey.Apply(Patch("[{\"op\":\"replace\",\"path\":\"/unlockLevel\",\"value\":12}]", "0.0.1-other"));

            Assert.AreEqual(0, m_Journey.Data.unlockLevel);
            Assert.AreEqual(5, m_Journey.EpisodeCount);
        }
    }
}
#endif
