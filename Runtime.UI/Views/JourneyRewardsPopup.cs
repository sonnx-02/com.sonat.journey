using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// "Journey Rewards": the rewards in the inventory's resource cells (<see cref="m_CellVariant"/> picks the cell
    /// prefab, <c>IResourceAmountView@{variant}</c>), "Tap to claim". The presenter credits them once it closes.
    /// </summary>
    public class JourneyRewardsPopup : JourneyTapToClosePopup<JourneyRewardRequest>, IJourneyRewardsPopup
    {
        [SerializeField] private ResourceAmountGridView m_Rewards;
        [SerializeField] private string m_CellVariant;

        protected override string TitleText => JourneyText.Get(JourneyText.RewardsKey, "Journey Rewards");
        protected override string HintText => JourneyText.Get(JourneyText.TapToClaimKey, "Tap to claim");

        public override async UniTask Bind(JourneyRewardRequest target, CancellationToken ct = default)
        {
            await base.Bind(target, ct);
            if (m_Rewards != null && target != null)
                await m_Rewards.Bind(target.Rewards, this, string.IsNullOrEmpty(m_CellVariant) ? null : m_CellVariant, ct);
        }
    }
}
