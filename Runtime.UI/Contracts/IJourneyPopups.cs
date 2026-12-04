using Sonat.UI;

namespace Sonat.Journey.UI
{
    /// <summary>"Episode Unlocked!": the episode just reached; closes on tap ("Tap to continue").</summary>
    public interface IJourneyEpisodeUnlockedPopup : IUIPopup<JourneyEpisodeAnnouncement>
    {
    }

    /// <summary>"Journey Rewards": a finished episode's rewards; closes on tap ("Tap to claim"). The presenter credits
    /// them once it has closed.</summary>
    public interface IJourneyRewardsPopup : IUIPopup<JourneyRewardRequest>
    {
    }

    /// <summary>"New Journey unlocked!": the journey just reached; closes when the player slides to explore, which sets
    /// <see cref="JourneyNewJourneyAnnouncement.Explore"/>.</summary>
    public interface IJourneyNewJourneyPopup : IUIPopup<JourneyNewJourneyAnnouncement>
    {
    }
}
