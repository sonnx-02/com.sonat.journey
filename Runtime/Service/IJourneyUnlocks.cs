namespace Sonat.Journey
{
    /// <summary>
    /// What the game has not announced yet. Each is announced once: the game calls the matching Mark…Seen when its popup
    /// closes. Nothing is pending on a new install or for episodes finished before the feature existed.
    /// </summary>
    public interface IJourneyUnlocks
    {
        /// <summary>The current episode, reached but not announced ("Episode Unlocked!"); null otherwise.</summary>
        JourneyEpisode PendingUnlock { get; }

        /// <summary>The current journey, reached but not announced ("New Journey unlocked!"); null otherwise.</summary>
        JourneyInfo PendingNewJourney { get; }

        void MarkUnlockSeen(string episodeId);

        void MarkJourneySeen(string journeyId);
    }
}
