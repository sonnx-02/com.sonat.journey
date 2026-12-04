using System;
using System.Collections.Generic;
using Sonat.User.Inventory;

namespace Sonat.Journey.UI
{
    /// <summary>Bind model of <see cref="IJourneyEpisodeUnlockedPopup"/>: the episode just reached.</summary>
    public sealed class JourneyEpisodeAnnouncement
    {
        public JourneyEpisodeAnnouncement(IJourneyService journey, JourneyEpisode episode)
        {
            Journey = journey;
            Episode = episode ?? throw new ArgumentNullException(nameof(episode));
        }

        public IJourneyService Journey { get; }
        public JourneyEpisode Episode { get; }
    }

    /// <summary>Bind model of <see cref="IJourneyNewJourneyPopup"/>: the journey just reached.</summary>
    public sealed class JourneyNewJourneyAnnouncement
    {
        public JourneyNewJourneyAnnouncement(IJourneyService journey, JourneyInfo info)
        {
            Journey = journey;
            Info = info ?? throw new ArgumentNullException(nameof(info));
        }

        public IJourneyService Journey { get; }
        public JourneyInfo Info { get; }
        public JourneyEpisode FirstEpisode => Journey?.GetEpisode(Info.FirstEpisode);

        /// <summary>Set by the view when the player chose to explore ("Slide to Explore"): the caller opens the map.</summary>
        public bool Explore { get; set; }
    }

    /// <summary>Why there are journey rewards to show.</summary>
    public enum JourneyRewardReason
    {
        /// <summary>An episode was just claimed: <see cref="JourneyRewardRequest.Rewards"/> is what it granted.</summary>
        Claim,

        /// <summary>
        /// Rewards granted earlier and never credited (the app quit while they showed); the inventory's pending grants
        /// under <see cref="JourneyService.GrantSource"/> are the rewards.
        /// </summary>
        Owed
    }

    /// <summary>What an <see cref="IJourneyRewardPresenter"/> is asked to show; also the reward popup's bind model.</summary>
    public sealed class JourneyRewardRequest
    {
        public JourneyRewardRequest(JourneyRewardReason reason, IReadOnlyList<ResourceAmount> rewards,
            JourneyEpisode episode = null)
        {
            Reason = reason;
            Rewards = rewards ?? Array.Empty<ResourceAmount>();
            Episode = episode;
        }

        public JourneyRewardReason Reason { get; }
        public IReadOnlyList<ResourceAmount> Rewards { get; }

        /// <summary>The claimed episode; null for <see cref="JourneyRewardReason.Owed"/>.</summary>
        public JourneyEpisode Episode { get; }
    }
}
