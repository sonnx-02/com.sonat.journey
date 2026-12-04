using System.Collections.Generic;
using Sonat.Core.Persistence;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey.EditorTests
{
    internal static class JourneyTestFactory
    {
        public const string CoinKey = "coin";
        public const string LivesKey = "unlimited_lives";

        /// <summary>An episode <c>id</c> of <paramref name="levels"/> levels, rewarding <paramref name="coins"/> coins.</summary>
        public static EpisodeData Episode(string id, int levels = 20, long coins = 100)
            => new EpisodeData
            {
                id = id,
                title = "journey.episode." + id,
                levelCount = levels,
                thumbnail = "Journey/Thumbs/" + id,
                background = "Journey/Backgrounds/" + id,
                rewards = new List<ResourceAmount> { new ResourceAmount(CoinKey, coins) }
            };

        public static JourneyEntry NewJourney(string id, params EpisodeData[] episodes)
            => new JourneyEntry { id = id, title = "journey." + id, episodes = new List<EpisodeData>(episodes) };

        public static JourneyData Data(params JourneyEntry[] journeys)
        {
            var data = ScriptableObject.CreateInstance<JourneyData>();
            data.journeys = new List<JourneyEntry>(journeys);
            return data;
        }

        /// <summary>Two journeys: a (e1, e2, e3: levels 1-60) and b (e4, e5: levels 61-100), 20 levels each.</summary>
        public static JourneyData TwoJourneys()
            => Data(NewJourney("a", Episode("e1"), Episode("e2"), Episode("e3")),
                NewJourney("b", Episode("e4"), Episode("e5")));

        public static IInventoryService Inventory(IStorageService storage)
            => new InventoryService(storage, new FakeTimeService { Seconds = 1704067200 }, new FakeTimeScheduler(),
                new ResourceConfig(new[] { new ResourceData { Key = CoinKey } }));

        public static JourneyService Create(JourneyData data, FakeLevelProvider levels, InMemoryStorageBackend backend,
            out IInventoryService inventory)
        {
            var storage = new StorageService(backend);
            inventory = Inventory(storage);
            var journey = new JourneyService(data, storage, inventory, levels);
            journey.Init();
            return journey;
        }

        public static JourneyService Create(JourneyData data, FakeLevelProvider levels)
            => Create(data, levels, new InMemoryStorageBackend(), out _);
    }
}
