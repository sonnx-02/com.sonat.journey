using System;
using System.Collections.Generic;

namespace Sonat.Journey
{
    /// <summary>An episode placed on the level path: its data and the levels it covers (1-based, inclusive).</summary>
    public sealed class JourneyEpisode
    {
        internal JourneyEpisode(int index, JourneyInfo journey, int indexInJourney, EpisodeData data, int firstLevel)
        {
            Index = index;
            Journey = journey;
            IndexInJourney = indexInJourney;
            Data = data;
            FirstLevel = firstLevel;
            LastLevel = firstLevel + data.levelCount - 1;
        }

        /// <summary>Position among every episode of every journey.</summary>
        public int Index { get; }

        public JourneyInfo Journey { get; }
        public int IndexInJourney { get; }
        public EpisodeData Data { get; }
        public int FirstLevel { get; }
        public int LastLevel { get; }

        public string Id => Data.id;
        public string Title => Data.title;
        public int LevelCount => LastLevel - FirstLevel + 1;
        public bool IsFirstOfJourney => IndexInJourney == 0;
        public IReadOnlyList<Sonat.User.Inventory.ResourceAmount> Rewards => Data.rewards;

        public override string ToString() => $"{Journey.Id}/{Id} ({FirstLevel}-{LastLevel})";
    }

    /// <summary>A journey placed on the level path: its data and the episodes kept from it.</summary>
    public sealed class JourneyInfo
    {
        internal JourneyInfo(int index, JourneyEntry data, int firstEpisode)
        {
            Index = index;
            Data = data;
            FirstEpisode = firstEpisode;
        }

        public int Index { get; }
        public JourneyEntry Data { get; }

        /// <summary>Index (in <see cref="JourneyMap"/>) of the journey's first episode.</summary>
        public int FirstEpisode { get; }

        public int EpisodeCount { get; internal set; }
        public int FirstLevel { get; internal set; }
        public int LastLevel { get; internal set; }

        public string Id => Data.id;
        public string Title => Data.title;
        public int LastEpisode => FirstEpisode + EpisodeCount - 1;
    }

    /// <summary>
    /// The episodes of every journey laid end to end on the level path. Pure: built from data, then queried by level.
    /// Entries that cannot be placed (no id, a duplicate id, no levels) are left out with a warning.
    /// </summary>
    public sealed class JourneyMap
    {
        private readonly List<JourneyInfo> m_Journeys = new List<JourneyInfo>();
        private readonly List<JourneyEpisode> m_Episodes = new List<JourneyEpisode>();
        private readonly Dictionary<string, int> m_EpisodeIndex = new Dictionary<string, int>();

        public static readonly JourneyMap Empty = new JourneyMap(null, null);

        public JourneyMap(IReadOnlyList<JourneyEntry> journeys, Action<string> warning = null)
        {
            if (journeys == null) return;

            var journeyIds = new HashSet<string>();
            int nextLevel = 1;
            for (int j = 0; j < journeys.Count; j++)
            {
                var entry = journeys[j];
                if (entry == null)
                {
                    warning?.Invoke($"Journey {j} is null; skipped.");
                    continue;
                }

                if (string.IsNullOrEmpty(entry.id) || !journeyIds.Add(entry.id))
                {
                    warning?.Invoke(string.IsNullOrEmpty(entry.id)
                        ? $"Journey {j} has no id; skipped."
                        : $"Journey id '{entry.id}' is used twice; the second one is skipped.");
                    continue;
                }

                var journey = new JourneyInfo(m_Journeys.Count, entry, m_Episodes.Count) { FirstLevel = nextLevel };
                var episodes = entry.episodes;
                for (int e = 0; episodes != null && e < episodes.Count; e++)
                {
                    var data = episodes[e];
                    string problem = Validate(data);
                    if (problem != null)
                    {
                        warning?.Invoke($"Journey '{entry.id}' episode {e}: {problem}; skipped.");
                        continue;
                    }

                    var episode = new JourneyEpisode(m_Episodes.Count, journey, journey.EpisodeCount, data, nextLevel);
                    m_EpisodeIndex.Add(data.id, episode.Index);
                    m_Episodes.Add(episode);
                    journey.EpisodeCount++;
                    nextLevel = episode.LastLevel + 1;
                }

                if (journey.EpisodeCount == 0)
                {
                    warning?.Invoke($"Journey '{entry.id}' has no playable episode; skipped.");
                    continue;
                }

                journey.LastLevel = nextLevel - 1;
                m_Journeys.Add(journey);
            }

            TotalLevels = nextLevel - 1;
        }

        private string Validate(EpisodeData data)
        {
            if (data == null) return "null";
            if (string.IsNullOrEmpty(data.id)) return "no id";
            if (m_EpisodeIndex.ContainsKey(data.id)) return $"id '{data.id}' is used twice";
            if (data.levelCount <= 0) return $"'{data.id}' has levelCount {data.levelCount}";
            return null;
        }

        public int Count => m_Episodes.Count;
        public int JourneyCount => m_Journeys.Count;
        public int TotalLevels { get; }
        public IReadOnlyList<JourneyEpisode> Episodes => m_Episodes;
        public IReadOnlyList<JourneyInfo> Journeys => m_Journeys;

        public JourneyEpisode this[int index] => m_Episodes[index];

        public JourneyEpisode Get(int index) => index >= 0 && index < m_Episodes.Count ? m_Episodes[index] : null;

        public JourneyInfo GetJourney(int index) => index >= 0 && index < m_Journeys.Count ? m_Journeys[index] : null;

        public int IndexOf(string episodeId)
            => episodeId != null && m_EpisodeIndex.TryGetValue(episodeId, out int index) ? index : -1;

        public int IndexOfJourney(string journeyId) => m_Journeys.FindIndex(j => j.Id == journeyId);

        /// <summary>The episode holding <paramref name="level"/> (1-based), or -1 outside the path.</summary>
        public int IndexOfLevel(int level)
        {
            if (level < 1 || level > TotalLevels) return -1;

            int low = 0, high = m_Episodes.Count - 1;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (m_Episodes[mid].LastLevel < level) low = mid + 1;
                else high = mid;
            }

            return low;
        }

        /// <summary>
        /// The episode the player is in with <paramref name="beaten"/> levels beaten: the one holding the next level, or
        /// the last one once the path is finished. -1 when there is no episode.
        /// </summary>
        public int CurrentIndex(int beaten)
        {
            if (m_Episodes.Count == 0) return -1;
            int next = Math.Max(1, beaten + 1);
            return next > TotalLevels ? m_Episodes.Count - 1 : IndexOfLevel(next);
        }

        /// <summary>Episodes whose last level is beaten.</summary>
        public int CompletedCount(int beaten)
        {
            int count = 0;
            while (count < m_Episodes.Count && m_Episodes[count].LastLevel <= beaten) count++;
            return count;
        }
    }
}
