using R3;

namespace Sonat.Journey
{
    public interface IJourneyProgress
    {
        /// <summary>Enabled, unlocked (<see cref="JourneyData.unlockLevel"/>) and with at least one episode.</summary>
        bool IsAvailable { get; }

        ReadOnlyReactiveProperty<bool> Available { get; }

        /// <summary>Levels beaten, from <see cref="IJourneyLevelProvider"/>.</summary>
        int LevelsBeaten { get; }

        /// <summary>The episodes laid out on the level path, rebuilt when the data changes.</summary>
        JourneyMap Map { get; }

        int EpisodeCount { get; }
        JourneyEpisode GetEpisode(int index);
        JourneyEpisodeState GetEpisodeState(int index);

        /// <summary>The episode holding the next level, or the last one once every episode is finished; -1 = none.</summary>
        ReadOnlyReactiveProperty<int> CurrentEpisodeIndex { get; }

        JourneyEpisode CurrentEpisode { get; }
        JourneyInfo CurrentJourney { get; }

        /// <summary>Every level of every episode is beaten: <see cref="CurrentEpisode"/> stays on the last one.</summary>
        bool IsBeyondLastEpisode { get; }

        /// <summary>Levels beaten in the current episode, out of its level count (e.g. 7 / 20).</summary>
        JourneyEpisodeProgress EpisodeProgress { get; }

        /// <summary>The last level of an episode was beaten (not on a data change, nor for what came before install).</summary>
        Observable<JourneyEpisode> OnEpisodeCompleted { get; }

        /// <summary>The data was replaced (LiveOps): episodes may have moved.</summary>
        Observable<Unit> OnDataChanged { get; }

        /// <summary>Anything a view shows may have changed: progress, claims, seen popups or data.</summary>
        Observable<Unit> OnChanged { get; }

        /// <summary>Reads the level and data again.</summary>
        void Refresh();
    }
}
