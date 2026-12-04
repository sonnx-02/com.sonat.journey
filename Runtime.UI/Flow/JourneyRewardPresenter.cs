using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;
using Sonat.UI;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The package presenter: opens <see cref="IJourneyRewardsPopup"/>, waits for it to close, then credits the pending
    /// grants under <see cref="JourneyService.GrantSource"/>. Without a popup registered it credits them at once, so a
    /// claim is never lost.
    /// </summary>
    [Service(typeof(IJourneyRewardPresenter))]
    public class JourneyRewardPresenter : IJourneyRewardPresenter
    {
        private const string LogPrefix = "[Sonat.Journey.UI]";

        public void Init() { }

        public void Dispose() { }

        public virtual async UniTask PresentAsync(JourneyRewardRequest request, CancellationToken ct)
        {
            if (request == null) return;
            if (!ServiceLocator.TryGet<IUIService>(out var ui))
            {
                SettleRewards();
                return;
            }

            try
            {
                var popup = await JourneyWindows.TryOpenAsync<IJourneyRewardsPopup, JourneyRewardRequest>(ui, request,
                    UIOpenBy.Auto, ct);
                if (popup == null)
                    Debug.LogWarning($"{LogPrefix} Rewards credited without showing them.");
                else
                    await JourneyWindows.WaitClosedAsync(ui, popup, ct);
            }
            finally
            {
                SettleRewards();
            }
        }

        public virtual void SettleRewards()
        {
            if (ServiceLocator.TryGet<IInventoryService>(out var inventory))
                inventory.SettleAllFrom(JourneyService.GrantSource);
        }
    }
}
