using System.Collections.Generic;
using R3;
using Sonat.User.Inventory;

namespace Sonat.Journey
{
    /// <summary>
    /// Claims grant pending rewards under <see cref="JourneyService.GrantSource"/> (nothing is credited yet); the game's
    /// reward UI settles them.
    /// </summary>
    public interface IJourneyRewards
    {
        /// <summary>A finished episode's reward is waiting (only while the journey is available).</summary>
        ReadOnlyReactiveProperty<bool> Claimable { get; }

        bool HasClaimable { get; }

        /// <summary>The first claimable episode, or null.</summary>
        JourneyEpisode FirstClaimable { get; }

        bool TryClaim(int index, out IReadOnlyList<ResourceAmount> rewards);

        bool ClaimAll(out IReadOnlyList<ResourceAmount> rewards);

        Observable<int> OnEpisodeClaimed { get; }
    }
}
