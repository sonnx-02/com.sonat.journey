#if SONAT_ANALYTICS
using System.Collections.Generic;
using Sonat.Analytics;

namespace Sonat.Journey
{
    public static class JourneyAnalyticsParams
    {
        public const string JourneyId = "journey_id";
        public const string EpisodeId = "episode_id";
        public const string EpisodeIndex = "episode_index";
        public const string Rewards = "rewards";
    }

    /// <summary>Parameters every journey event carries; <c>level</c> comes from the ambient context providers.</summary>
    public abstract class JourneyEpisodeEvent : AnalyticsEvent
    {
        public string JourneyId;
        public string EpisodeId;
        public int EpisodeIndex;

        protected override void BuildParameters(List<AnalyticsParameter> parameters)
        {
            parameters.Add(AnalyticsParameter.String(JourneyAnalyticsParams.JourneyId, JourneyId ?? string.Empty));
            parameters.Add(AnalyticsParameter.String(JourneyAnalyticsParams.EpisodeId, EpisodeId ?? string.Empty));
            parameters.Add(AnalyticsParameter.Long(JourneyAnalyticsParams.EpisodeIndex, EpisodeIndex));
        }
    }

    /// <summary><c>journey_episode_complete</c>: the episode's last level was beaten.</summary>
    public class JourneyEpisodeCompleteEvent : JourneyEpisodeEvent
    {
        public const string EventName = "journey_episode_complete";
        public override string Name => EventName;
    }

    /// <summary><c>journey_reward_claim</c>: the episode's reward was claimed (granted as pending).</summary>
    public class JourneyRewardClaimEvent : JourneyEpisodeEvent
    {
        public const string EventName = "journey_reward_claim";
        public override string Name => EventName;

        /// <summary><c>resource:amount</c> pairs joined by <c>|</c>.</summary>
        public string Rewards;

        protected override void BuildParameters(List<AnalyticsParameter> parameters)
        {
            base.BuildParameters(parameters);
            parameters.Add(AnalyticsParameter.String(JourneyAnalyticsParams.Rewards, Rewards ?? string.Empty));
        }
    }

    /// <summary><c>journey_new_unlocked</c>: the last episode of a journey was beaten, so the next journey opened.
    /// Carries the new journey and its first episode.</summary>
    public class JourneyNewUnlockedEvent : JourneyEpisodeEvent
    {
        public const string EventName = "journey_new_unlocked";
        public override string Name => EventName;
    }
}
#endif
