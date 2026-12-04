using Sonat.Core.Services;

namespace Sonat.Journey
{
    public interface IJourneyService : IService, IJourneyProgress, IJourneyRewards, IJourneyUnlocks
    {
        /// <summary>The data in use: the build's, patched by LiveOps.</summary>
        JourneyData Data { get; }
    }
}
