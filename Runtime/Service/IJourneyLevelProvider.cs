using R3;
using Sonat.Core.Services;

namespace Sonat.Journey
{
    /// <summary>
    /// Game-implemented source of the player's progress: the number of levels beaten (0 on a new install). The journey
    /// derives every episode state from it. Without one the journey stays unavailable and logs an error.
    /// </summary>
    public interface IJourneyLevelProvider : IService
    {
        ReadOnlyReactiveProperty<int> CurrentLevel { get; }
    }
}
