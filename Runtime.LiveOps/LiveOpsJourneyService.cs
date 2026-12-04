using Newtonsoft.Json.Linq;
using Sonat.Core.Persistence;
using Sonat.Core.Services;
using Sonat.LiveOps;
using Sonat.LiveOps.Model;
#if SONAT_JOURNEY_LIVEOPS_RESOLVE
using Sonat.LiveOps.Defaults;
#endif
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey.LiveOps
{
    /// <summary>
    /// A journey whose data is patched from the LiveOps manifest asset <see cref="LiveOpsAssetKey"/>. Registers as
    /// <see cref="IJourneyService"/> at order 10, over <see cref="JourneyService"/>, and only compiles with
    /// <c>com.sonat.liveops</c> installed. A game customising the journey subclasses this one at a higher order.
    /// </summary>
    [Service(typeof(IJourneyService), 10, true)]
    public class LiveOpsJourneyService : JourneyService, ILiveOpsFeature
    {
        public const string LiveOpsAssetKey = "journey";

        private const string LogPrefix = "[Sonat.Journey.LiveOps]";

#if SONAT_JOURNEY_LIVEOPS_RESOLVE
        // The Default row as uploaded, taken before any patch changes Data.
        private readonly JToken m_DefaultPayload;
#endif

        public LiveOpsJourneyService(IStorageService storage, IInventoryService inventory = null)
            : base(storage, inventory)
        {
#if SONAT_JOURNEY_LIVEOPS_RESOLVE
            m_DefaultPayload = ScriptableObjectJson.ToToken(Data);
#endif
        }

        protected internal LiveOpsJourneyService(JourneyData data, IStorageService storage,
            IInventoryService inventory = null, IJourneyLevelProvider levelProvider = null)
            : base(data, storage, inventory, levelProvider)
        {
#if SONAT_JOURNEY_LIVEOPS_RESOLVE
            m_DefaultPayload = ScriptableObjectJson.ToToken(Data);
#endif
        }

        public string LiveOpsKey => LiveOpsAssetKey;

        public LiveOpsAsset Asset { get; private set; }

        /// <summary>The cached manifest, before the first Refresh: the first-run baseline is taken against it, never
        /// against the built-in data alone.</summary>
        protected override void ApplyStartupData() => TryApplyCachedManifest();

        public virtual void Apply(LiveOpsAsset asset)
        {
            if (asset == null)
            {
                Debug.LogWarning($"{LogPrefix} Received a null asset; skipped.");
                return;
            }

            // LiveOpsAsset compares by value: a re-fetched manifest with the same payload must not rebuild the map.
            if (asset.Equals(Asset)) return;
            Asset = asset;

            ReapplyData();
        }

        /// <summary>Applies the current LiveOps payload again, through <see cref="ComposePatch"/>. Call it after a game's
        /// own overrides change.</summary>
        protected void ReapplyData() => ApplyDataPatch(ComposePatch(ResolvePayload(Asset)));

        /// <summary>
        /// The asset's data. With <c>com.sonat.liveops</c> 2.0.0+ an overrides patch is applied over the build's Default
        /// row (<see cref="JourneyData"/> as uploaded); a patch that does not apply gives null (built-in data, LiveOps
        /// logs why).
        /// </summary>
        protected virtual JToken ResolvePayload(LiveOpsAsset asset)
        {
#if SONAT_JOURNEY_LIVEOPS_RESOLVE
            if (asset == null || !asset.IsPatch) return asset?.Payload;
            var resolved = LiveOpsPayload.Resolve(asset, m_DefaultPayload);
            return ReferenceEquals(resolved, m_DefaultPayload) ? null : resolved;
#else
            return asset?.Payload;
#endif
        }

        /// <summary>
        /// The patch applied for <paramref name="liveOpsPayload"/> (null when the manifest has none). Every patch starts
        /// from the built-in data, so a second <see cref="JourneyService.ApplyDataPatch"/> from another source would
        /// discard this one: a game layers its own overrides (remote config) here instead.
        /// </summary>
        protected virtual JToken ComposePatch(JToken liveOpsPayload) => liveOpsPayload;

        protected virtual void TryApplyCachedManifest()
        {
            var asset = FindCachedAsset();
            if (asset != null) Apply(asset);
        }

        /// <summary>The asset applied at <see cref="JourneyService.Init"/>: the cached manifest's by default. A game adds
        /// a fallback source here; a manifest synced later still replaces it through <see cref="Apply"/>.</summary>
        protected virtual LiveOpsAsset FindCachedAsset()
            => ServiceLocator.TryGet<ILiveOpsService>(out var liveOps) ? liveOps.Manifest?.FindAsset(LiveOpsKey) : null;
    }
}
