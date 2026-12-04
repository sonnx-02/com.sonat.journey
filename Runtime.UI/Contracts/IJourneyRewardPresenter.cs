using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The one place journey rewards are shown and credited. A claim only grants pending rewards under
    /// <see cref="JourneyService.GrantSource"/>; this service turns them into balance. The package registers
    /// <see cref="JourneyRewardPresenter"/> (the <see cref="IJourneyRewardsPopup"/>, then settle); a game replaces it
    /// with <c>[Service(typeof(IJourneyRewardPresenter), 10)]</c>.
    /// </summary>
    public interface IJourneyRewardPresenter : IService
    {
        /// <summary>Shows the rewards and credits them; completes once they have been shown.</summary>
        UniTask PresentAsync(JourneyRewardRequest request, CancellationToken ct);

        /// <summary>Credits every pending grant under <see cref="JourneyService.GrantSource"/> without showing them.</summary>
        void SettleRewards();
    }
}
