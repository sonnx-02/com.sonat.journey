namespace Sonat.Journey.UI
{
    /// <summary>One episode card on the map. A locked card hides the episode (its name shows as "???").</summary>
    public interface IJourneyEpisodeCard
    {
        void Bind(IJourneyService journey, JourneyEpisode episode, JourneyEpisodeState state);
    }
}
