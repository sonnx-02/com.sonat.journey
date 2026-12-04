using System.Collections.Generic;
using NUnit.Framework;
using static Sonat.Journey.EditorTests.JourneyTestFactory;

namespace Sonat.Journey.EditorTests
{
    public class JourneyMapTests
    {
        private static JourneyMap Map(JourneyData data, List<string> warnings = null)
            => new JourneyMap(data.journeys, w => warnings?.Add(w));

        [Test]
        public void RangesAreCumulativeAcrossJourneys()
        {
            var map = Map(TwoJourneys());

            Assert.AreEqual(5, map.Count);
            Assert.AreEqual(2, map.JourneyCount);
            Assert.AreEqual(100, map.TotalLevels);
            Assert.AreEqual((1, 20), (map[0].FirstLevel, map[0].LastLevel));
            Assert.AreEqual((41, 60), (map[2].FirstLevel, map[2].LastLevel));
            Assert.AreEqual((61, 80), (map[3].FirstLevel, map[3].LastLevel));
            Assert.AreEqual((61, 100), (map.Journeys[1].FirstLevel, map.Journeys[1].LastLevel));
            Assert.AreEqual(3, map.Journeys[1].FirstEpisode);
            Assert.AreEqual(4, map.Journeys[1].LastEpisode);
        }

        [Test]
        public void EpisodesKnowTheirJourneyAndPlaceInIt()
        {
            var map = Map(TwoJourneys());

            Assert.AreEqual("b", map[3].Journey.Id);
            Assert.IsTrue(map[3].IsFirstOfJourney);
            Assert.AreEqual(1, map[4].IndexInJourney);
            Assert.IsFalse(map[4].IsFirstOfJourney);
        }

        [TestCase(1, 0)]
        [TestCase(20, 0)]
        [TestCase(21, 1)]
        [TestCase(60, 2)]
        [TestCase(61, 3)]
        [TestCase(100, 4)]
        [TestCase(0, -1)]
        [TestCase(101, -1)]
        public void IndexOfLevel(int level, int expected) => Assert.AreEqual(expected, Map(TwoJourneys()).IndexOfLevel(level));

        [TestCase(0, 0)]
        [TestCase(19, 0)]
        [TestCase(20, 1)]
        [TestCase(99, 4)]
        [TestCase(100, 4)]
        [TestCase(500, 4)]
        [TestCase(-3, 0)]
        public void CurrentIndex_IsTheEpisodeOfTheNextLevel_OrTheLastOne(int beaten, int expected)
            => Assert.AreEqual(expected, Map(TwoJourneys()).CurrentIndex(beaten));

        [TestCase(0, 0)]
        [TestCase(19, 0)]
        [TestCase(20, 1)]
        [TestCase(59, 2)]
        [TestCase(100, 5)]
        public void CompletedCount(int beaten, int expected) => Assert.AreEqual(expected, Map(TwoJourneys()).CompletedCount(beaten));

        [Test]
        public void IndexOfId()
        {
            var map = Map(TwoJourneys());

            Assert.AreEqual(3, map.IndexOf("e4"));
            Assert.AreEqual(-1, map.IndexOf("nope"));
            Assert.AreEqual(1, map.IndexOfJourney("b"));
        }

        [Test]
        public void EntriesThatCannotBePlaced_AreSkipped_AndTheRestStaysContiguous()
        {
            var noId = Episode(null);
            var empty = Episode("empty", levels: 0);
            var data = Data(
                NewJourney("a", Episode("e1"), null, noId, Episode("e1"), empty, Episode("e2", levels: 10)),
                NewJourney("a", Episode("dup_journey")),
                NewJourney(null, Episode("no_journey_id")),
                NewJourney("nothing", Episode("e2")),
                NewJourney("b", Episode("e3", levels: 5)));
            var warnings = new List<string>();

            var map = Map(data, warnings);

            CollectionAssert.AreEqual(new[] { "e1", "e2", "e3" }, new[] { map[0].Id, map[1].Id, map[2].Id });
            Assert.AreEqual((21, 30), (map[1].FirstLevel, map[1].LastLevel));
            Assert.AreEqual((31, 35), (map[2].FirstLevel, map[2].LastLevel));
            Assert.AreEqual(2, map.JourneyCount);
            Assert.AreEqual(1, map.Journeys[1].Index);
            Assert.AreEqual(8, warnings.Count, string.Join("\n", warnings));
        }

        [Test]
        public void EmptyData_HasNoCurrentEpisode()
        {
            var map = Map(Data());

            Assert.AreEqual(0, map.Count);
            Assert.AreEqual(-1, map.CurrentIndex(10));
            Assert.AreEqual(-1, map.IndexOfLevel(1));
            Assert.IsNull(map.Get(0));
        }
    }
}
