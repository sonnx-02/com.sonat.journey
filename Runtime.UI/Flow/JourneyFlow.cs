using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Sonat.Core.Services;
using Sonat.UI;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey.UI
{
    /// <summary>
    /// The journey announcements in the order the design plays them: rewards of finished episodes, then the new journey,
    /// then the episode just reached. Each piece is a separate call so a game can place them in its own Home flow phases.
    /// A popup that cannot be opened (no view registered) leaves its announcement pending.
    /// </summary>
    public static class JourneyFlow
    {
        private const string LogPrefix = "[Sonat.Journey.UI]";

        /// <summary>A finished episode to claim, or rewards granted earlier and never credited.</summary>
        public static bool HasRewards(IJourneyService journey, IInventoryService inventory = null)
            => journey != null && (journey.HasClaimable || HasOwed(inventory));

        public static bool HasOwed(IInventoryService inventory)
            => inventory != null && inventory.HasPendingFrom(JourneyService.GrantSource);

        /// <summary>Rewards to show, or a journey or an episode the player has not been shown yet.</summary>
        public static bool HasAnnouncements(IJourneyService journey, IInventoryService inventory = null)
            => journey != null && journey.IsAvailable &&
               (HasRewards(journey, inventory) || journey.PendingNewJourney != null || journey.PendingUnlock != null);

        /// <summary>
        /// The design's return to home after an episode: opens the map, plays over it the rewards, "New Journey" and
        /// "Episode Unlocked", then completes once the player has closed the map. Without a map view the popups still
        /// play. False when there was nothing to announce.
        /// </summary>
        public static async UniTask<bool> AnnounceOverMapAsync(IJourneyService journey, IJourneyRewardPresenter presenter,
            IInventoryService inventory = null, CancellationToken ct = default)
        {
            if (!HasAnnouncements(journey, inventory) || !ServiceLocator.TryGet<IUIService>(out var ui)) return false;

            // Without a map view the popups still play over home.
            var map = await JourneyWindows.TryOpenAsync<IJourneyMapPopup, IJourneyService>(ui, journey, UIOpenBy.Auto, ct);

            await ClaimAndPresentAsync(journey, presenter, inventory, ct);
            await ShowNewJourneyAsync(journey, ct);
            await ShowEpisodeUnlockedAsync(journey, ct);

            if (map != null)
                await JourneyWindows.WaitClosedAsync(ui, map, ct);
            return true;
        }

        /// <summary>
        /// Shows what was owed from before, then claims every finished episode one by one, showing each one's rewards
        /// through the presenter. False when there was nothing.
        /// </summary>
        public static async UniTask<bool> ClaimAndPresentAsync(IJourneyService journey, IJourneyRewardPresenter presenter,
            IInventoryService inventory = null, CancellationToken ct = default)
        {
            if (journey == null || presenter == null) return false;

            bool shown = false;
            if (HasOwed(inventory))
            {
                await presenter.PresentAsync(new JourneyRewardRequest(JourneyRewardReason.Owed, Owed(inventory)), ct);
                shown = true;
            }

            for (var episode = journey.FirstClaimable; episode != null; episode = journey.FirstClaimable)
            {
                if (!journey.TryClaim(episode.Index, out var rewards)) break;
                await presenter.PresentAsync(new JourneyRewardRequest(JourneyRewardReason.Claim, rewards, episode), ct);
                shown = true;
            }

            return shown;
        }

        /// <summary>Shows "New Journey unlocked!" for <see cref="IJourneyUnlocks.PendingNewJourney"/>. <c>shown</c> is
        /// false when there was none or no view; <c>explore</c> is whether the player slid to explore.</summary>
        public static async UniTask<(bool shown, bool explore)> ShowNewJourneyAsync(IJourneyService journey,
            CancellationToken ct = default)
        {
            var info = journey?.PendingNewJourney;
            if (info == null || !ServiceLocator.TryGet<IUIService>(out var ui)) return (false, false);

            var model = new JourneyNewJourneyAnnouncement(journey, info);
            var popup = await JourneyWindows.TryOpenAsync<IJourneyNewJourneyPopup, JourneyNewJourneyAnnouncement>(ui,
                model, UIOpenBy.Auto, ct);
            if (popup == null)
            {
                Debug.LogWarning($"{LogPrefix} Journey {info.Id} stays pending.");
                return (false, false);
            }

            await JourneyWindows.WaitClosedAsync(ui, popup, ct);
            journey.MarkJourneySeen(info.Id);
            return (true, model.Explore);
        }

        /// <summary>Shows "Episode Unlocked!" for <see cref="IJourneyUnlocks.PendingUnlock"/>. True when shown.</summary>
        public static async UniTask<bool> ShowEpisodeUnlockedAsync(IJourneyService journey, CancellationToken ct = default)
        {
            var episode = journey?.PendingUnlock;
            if (episode == null || !ServiceLocator.TryGet<IUIService>(out var ui)) return false;

            var popup = await JourneyWindows.TryOpenAsync<IJourneyEpisodeUnlockedPopup, JourneyEpisodeAnnouncement>(ui,
                new JourneyEpisodeAnnouncement(journey, episode), UIOpenBy.Auto, ct);
            if (popup == null)
            {
                Debug.LogWarning($"{LogPrefix} Episode {episode.Id} stays pending.");
                return false;
            }

            await JourneyWindows.WaitClosedAsync(ui, popup, ct);
            journey.MarkUnlockSeen(episode.Id);
            return true;
        }

        /// <summary>Opens the map; completes once it has closed (or at once when it cannot be opened).</summary>
        public static async UniTask OpenMapAsync(IJourneyService journey, UIOpenBy openBy = UIOpenBy.User,
            CancellationToken ct = default)
        {
            if (journey == null || !ServiceLocator.TryGet<IUIService>(out var ui)) return;

            var popup = await JourneyWindows.TryOpenAsync<IJourneyMapPopup, IJourneyService>(ui, journey, openBy, ct);
            await JourneyWindows.WaitClosedAsync(ui, popup, ct);
        }

        private static IReadOnlyList<ResourceAmount> Owed(IInventoryService inventory)
        {
            var owed = new List<ResourceAmount>();
            foreach (var grant in inventory.PendingFrom(JourneyService.GrantSource))
                if (grant != null && grant.Amount > 0)
                    owed.Add(new ResourceAmount(grant.ResourceKey, grant.Amount));
            return owed;
        }
    }
}
