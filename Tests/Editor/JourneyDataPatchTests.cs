using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Sonat.Journey.EditorTests.JourneyTestFactory;

namespace Sonat.Journey.EditorTests
{
    public class JourneyDataPatchTests
    {
        private JourneyData m_Data;

        [SetUp]
        public void SetUp() => m_Data = TwoJourneys();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Data);

        private static string[] EpisodeIds(JourneyData data)
            => data.journeys.SelectMany(j => j.episodes).Select(e => e.id).ToArray();

        [Test]
        public void FieldsThePatchNames_ReplaceTheBuiltInOnes()
        {
            m_Data.ApplyPatch(JToken.Parse(@"{ ""unlockLevel"": 12, ""enabled"": false }"));

            Assert.AreEqual(12, m_Data.unlockLevel);
            Assert.IsFalse(m_Data.enabled);
            Assert.AreEqual(2, m_Data.journeys.Count);
        }

        [Test]
        public void Journeys_AreOverriddenByDefault()
        {
            m_Data.ApplyPatch(JToken.Parse(
                @"{ ""journeys"": [ { ""id"": ""c"", ""episodes"": [ { ""id"": ""x"", ""levelCount"": 5,
                    ""rewards"": [ { ""resource"": ""unlimited_lives"", ""amount"": 3600 } ] } ] } ] }"));

            Assert.AreEqual(1, m_Data.journeys.Count);
            Assert.AreEqual("c", m_Data.journeys[0].id);
            var reward = m_Data.journeys[0].episodes[0].rewards[0];
            Assert.AreEqual((LivesKey, 3600L), (reward.ResourceKey, reward.Amount));
        }

        [Test]
        public void AppendMode_AddsJourneysAfterTheBuiltInOnes()
        {
            m_Data.ApplyPatch(JToken.Parse(
                @"{ ""journeysMode"": ""append"", ""journeys"": [ { ""id"": ""c"", ""episodes"": [ { ""id"": ""e6"", ""levelCount"": 20 } ] } ] }"));

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, m_Data.journeys.Select(j => j.id).ToArray());
        }

        [Test]
        public void AppendMode_AddsNewEpisodesToABuiltInJourney()
        {
            // As a resolved JSON Patch sends it: the built-in journey in full, plus one more episode.
            m_Data.ApplyPatch(JToken.Parse(
                @"{ ""journeysMode"": ""APPEND"", ""journeys"": [ { ""id"": ""b"", ""episodes"": [
                    { ""id"": ""e4"", ""levelCount"": 20 }, { ""id"": ""e5"", ""levelCount"": 20 }, { ""id"": ""e6"", ""levelCount"": 20 } ] } ] }"));

            CollectionAssert.AreEqual(new[] { "e1", "e2", "e3", "e4", "e5", "e6" }, EpisodeIds(m_Data));
        }

        [Test]
        public void AnUnknownMode_WarnsAndOverrides()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Unknown journeysMode 'merge'"));

            m_Data.ApplyPatch(JToken.Parse(
                @"{ ""journeysMode"": ""merge"", ""journeys"": [ { ""id"": ""c"", ""episodes"": [ { ""id"": ""x"", ""levelCount"": 5 } ] } ] }"));

            Assert.AreEqual(1, m_Data.journeys.Count);
        }

        [Test]
        public void EveryPatch_StartsFromTheBuiltInData()
        {
            m_Data.ApplyPatch(JToken.Parse(@"{ ""unlockLevel"": 12, ""journeys"": [] }"));
            m_Data.ApplyPatch(JToken.Parse(@"{ ""enabled"": false }"));

            Assert.AreEqual(0, m_Data.unlockLevel);
            Assert.AreEqual(5, EpisodeIds(m_Data).Length);

            m_Data.ApplyPatch(null);
            Assert.IsTrue(m_Data.enabled);
        }

        [Test]
        public void TheIdCannotBePatched()
        {
            m_Data.ApplyPatch(JToken.Parse(@"{ ""id"": ""other"" }"));

            Assert.AreEqual(JourneyData.DefaultId, m_Data.id);
        }

        [Test]
        public void ABrokenPatch_KeepsTheBuiltInData()
        {
            var journey = Create(m_Data, new FakeLevelProvider(25));
            LogAssert.Expect(LogType.Error, new Regex("Data patch rejected, keeping built-in data"));

            journey.ApplyDataPatch(JToken.Parse(@"{ ""unlockLevel"": 3, ""journeys"": ""nope"" }"));

            Assert.AreEqual(0, m_Data.unlockLevel);
            Assert.AreEqual(5, journey.EpisodeCount);
            Assert.AreEqual("e2", journey.CurrentEpisode.Id);
            journey.Dispose();
        }

        [Test]
        public void ThePackageDefault_LoadsAndIsPlayable()
        {
            var data = Resources.Load<JourneyData>(JourneyData.DefaultResourcePath);

            Assert.IsNotNull(data, "Runtime/Resources/Sonat.Journey/DefaultJourneyData is missing");
            Assert.AreEqual(JourneyData.DefaultId, data.id);
            var map = new JourneyMap(data.journeys, Assert.Fail);
            Assert.Greater(map.Count, 0);
        }
    }
}
