#if SONAT_ANALYTICS
using System.Collections.Generic;
using Sonat.Analytics;
using Sonat.Core.Services;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey
{
    public partial class JourneyService
    {
        private IAnalyticsService m_Analytics;
        private bool m_WarnedNoAnalytics;

        /// <summary>
        /// Resolved on first use, never injected: analytics observes the journey and must not become a construction
        /// dependency. Null, after one warning, when nothing is registered.
        /// </summary>
        protected virtual IAnalyticsService Analytics
        {
            get
            {
                if (m_Analytics != null || ServiceLocator.TryGet(out m_Analytics)) return m_Analytics;

                if (!m_WarnedNoAnalytics)
                {
                    m_WarnedNoAnalytics = true;
                    Debug.LogWarning($"{LogPrefix} No IAnalyticsService is registered, so journey events are not reported.");
                }

                return null;
            }
        }

        partial void TrackEpisodeComplete(JourneyEpisode episode)
            => Analytics?.LogEvent(Fill(new JourneyEpisodeCompleteEvent(), episode));

        partial void TrackRewardClaim(JourneyEpisode episode, IReadOnlyList<ResourceAmount> rewards)
        {
            var parts = new List<string>();
            foreach (var reward in rewards) parts.Add($"{reward.ResourceKey}:{reward.Amount}");
            var evt = Fill(new JourneyRewardClaimEvent(), episode);
            evt.Rewards = string.Join("|", parts);
            Analytics?.LogEvent(evt);
        }

        partial void TrackNewJourney(JourneyEpisode firstEpisode)
            => Analytics?.LogEvent(Fill(new JourneyNewUnlockedEvent(), firstEpisode));

        private static T Fill<T>(T evt, JourneyEpisode episode) where T : JourneyEpisodeEvent
        {
            evt.JourneyId = episode.Journey.Id;
            evt.EpisodeId = episode.Id;
            evt.EpisodeIndex = episode.Index;
            return evt;
        }
    }
}
#endif
