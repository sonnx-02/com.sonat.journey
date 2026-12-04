using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using R3;
using Sonat.Core.Persistence;
using Sonat.Core.Services;
using Sonat.User.Inventory;
using UnityEngine;

namespace Sonat.Journey
{
    /// <summary>
    /// The journey, offline: episodes laid end to end on the level path, each finished when its last level is beaten.
    /// Progress is the player's level (<see cref="IJourneyLevelProvider"/>); this service only stores claims and the
    /// popups already shown. A game customises it by subclassing and registering
    /// <c>[Service(typeof(IJourneyService), 20)]</c> (<see cref="ServiceAttribute"/> is not inherited).
    /// </summary>
    [Service(typeof(IJourneyService), autoStart: true)]
    public partial class JourneyService : IJourneyService, IJourneyDataPatchable
    {
        public const string GrantSource = "journey";
        public const string StorePrefix = "sonat.journey";
        public const string StateKey = "state";

        private const string LogPrefix = "[Sonat.Journey]";

        private readonly IStorageService m_Storage;
        private readonly IInventoryService m_Inventory;
        private IJourneyLevelProvider m_LevelProvider;

        private readonly ReactiveProperty<bool> m_Available = new ReactiveProperty<bool>(false);
        private readonly ReactiveProperty<bool> m_Claimable = new ReactiveProperty<bool>(false);
        private readonly ReactiveProperty<int> m_CurrentIndex = new ReactiveProperty<int>(-1);
        private readonly Subject<JourneyEpisode> m_OnEpisodeCompleted = new Subject<JourneyEpisode>();
        private readonly Subject<int> m_OnEpisodeClaimed = new Subject<int>();
        private readonly Subject<Unit> m_OnDataChanged = new Subject<Unit>();
        private readonly Subject<Unit> m_OnChanged = new Subject<Unit>();

        private IKeyValueStore m_Store;
        private JourneyState m_State = new JourneyState();
        private JourneyMap m_Map = JourneyMap.Empty;
        private IDisposable m_LevelSubscription;
        private int m_Level;
        private bool m_HasLevel;
        private bool m_Initializing;
        private bool m_Disposed;

        /// <remarks>The level provider is looked up in <see cref="Init"/> rather than injected here: it is a game
        /// service, and the container logs an error for every constructor service it cannot find.</remarks>
        public JourneyService(IStorageService storage, IInventoryService inventory = null)
            : this(JourneyData.Load(), storage, inventory)
        {
        }

        protected internal JourneyService(JourneyData data, IStorageService storage, IInventoryService inventory = null,
            IJourneyLevelProvider levelProvider = null)
        {
            Data = data != null ? data : ScriptableObject.CreateInstance<JourneyData>();
            m_Storage = storage ?? throw new ArgumentNullException(nameof(storage));
            m_Inventory = inventory;
            m_LevelProvider = levelProvider;
            RebuildMap();
        }

        public JourneyData Data { get; }

        public bool IsAvailable => m_Available.Value;
        public ReadOnlyReactiveProperty<bool> Available => m_Available;
        public int LevelsBeaten => m_Level;
        public JourneyMap Map => m_Map;
        public int EpisodeCount => m_Map.Count;
        public JourneyEpisode GetEpisode(int index) => m_Map.Get(index);

        public ReadOnlyReactiveProperty<int> CurrentEpisodeIndex => m_CurrentIndex;
        public JourneyEpisode CurrentEpisode => m_Map.Get(m_CurrentIndex.Value);
        public JourneyInfo CurrentJourney => CurrentEpisode?.Journey;

        public bool IsBeyondLastEpisode => m_HasLevel && m_Map.Count > 0 && m_Level >= m_Map.TotalLevels;

        public JourneyEpisodeProgress EpisodeProgress
        {
            get
            {
                var episode = CurrentEpisode;
                if (episode == null) return new JourneyEpisodeProgress(0, 0);
                int beaten = Math.Max(0, Math.Min(episode.LevelCount, m_Level - (episode.FirstLevel - 1)));
                return new JourneyEpisodeProgress(beaten, episode.LevelCount);
            }
        }

        public ReadOnlyReactiveProperty<bool> Claimable => m_Claimable;
        public bool HasClaimable => m_Claimable.Value;
        public JourneyEpisode FirstClaimable => IsAvailable ? m_Map.Get(FindClaimable(0)) : null;

        public JourneyEpisode PendingUnlock
        {
            get
            {
                if (!IsAvailable || IsBeyondLastEpisode) return null;
                var episode = CurrentEpisode;
                return episode != null && !m_State.seenUnlockEpisodes.Contains(episode.Id) ? episode : null;
            }
        }

        public JourneyInfo PendingNewJourney
        {
            get
            {
                if (!IsAvailable) return null;
                var journey = CurrentJourney;
                return journey != null && !m_State.seenJourneys.Contains(journey.Id) ? journey : null;
            }
        }

        public Observable<JourneyEpisode> OnEpisodeCompleted => m_OnEpisodeCompleted;
        public Observable<int> OnEpisodeClaimed => m_OnEpisodeClaimed;
        public Observable<Unit> OnDataChanged => m_OnDataChanged;
        public Observable<Unit> OnChanged => m_OnChanged;

        /// <summary>The state as stored; read-only use (tests, debug views).</summary>
        public JourneyState State => m_State;

        /// <summary>
        /// False while the data is still being assembled (a remote source not in yet). Nothing is decided or written
        /// until it is true: the first-run baseline would otherwise be taken against data about to change. A subclass
        /// returning false calls <see cref="Refresh"/> once it turns true.
        /// </summary>
        protected virtual bool IsDataReady => true;

        public virtual void Init()
        {
            if (m_LevelProvider == null) ServiceLocator.TryGet(out m_LevelProvider);
            m_Store = m_Storage.GetStore(StorePrefix);
            m_State = LoadState();

            m_Initializing = true;
            ApplyStartupData();
            BindLevel();
            m_Initializing = false;
            Refresh();
        }

        /// <summary>
        /// Applies the data the subclass already holds (a cached manifest) before the first <see cref="Refresh"/>, so the
        /// first-run baseline is taken against it. Refresh is held while this runs.
        /// </summary>
        protected virtual void ApplyStartupData()
        {
        }

        public virtual void Dispose()
        {
            m_Disposed = true;
            m_LevelSubscription?.Dispose();
            m_Available.Dispose();
            m_Claimable.Dispose();
            m_CurrentIndex.Dispose();
            m_OnEpisodeCompleted.Dispose();
            m_OnEpisodeClaimed.Dispose();
            m_OnDataChanged.Dispose();
            m_OnChanged.Dispose();
        }

        public void Refresh()
        {
            if (m_Disposed || m_Store == null || m_Initializing || !IsDataReady) return;

            if (m_HasLevel && !m_State.initialized && m_Map.Count > 0) TakeBaseline();

            m_Available.Value = Data.enabled && m_HasLevel && m_Level >= Data.unlockLevel && m_Map.Count > 0;
            m_CurrentIndex.Value = m_HasLevel ? m_Map.CurrentIndex(m_Level) : -1;
            m_Claimable.Value = IsAvailable && FindClaimable(0) >= 0;
            m_OnChanged.OnNext(Unit.Default);
        }

        public JourneyEpisodeState GetEpisodeState(int index)
        {
            var episode = m_Map.Get(index);
            if (episode == null || !m_HasLevel) return JourneyEpisodeState.Locked;

            if (episode.LastLevel <= m_Level)
                return m_State.claimedEpisodes.Contains(episode.Id) ? JourneyEpisodeState.Claimed : JourneyEpisodeState.Claimable;

            return episode.FirstLevel <= m_Level + 1 ? JourneyEpisodeState.Current : JourneyEpisodeState.Locked;
        }

        public bool TryClaim(int index, out IReadOnlyList<ResourceAmount> rewards)
        {
            rewards = Array.Empty<ResourceAmount>();
            if (!IsAvailable || GetEpisodeState(index) != JourneyEpisodeState.Claimable) return false;

            var episode = m_Map[index];
            var granted = CopyRewards(episode.Data);
            m_State.claimedEpisodes.Add(episode.Id);
            SaveState();
            Grant(granted);

            rewards = granted;
            TrackRewardClaim(episode, granted);
            m_OnEpisodeClaimed.OnNext(index);
            Refresh();
            return true;
        }

        public bool ClaimAll(out IReadOnlyList<ResourceAmount> rewards)
        {
            rewards = Array.Empty<ResourceAmount>();
            if (!IsAvailable) return false;

            var claimed = new List<JourneyEpisode>();
            var totals = new Dictionary<string, long>();
            var order = new List<string>();
            for (int i = FindClaimable(0); i >= 0; i = FindClaimable(i + 1))
            {
                var episode = m_Map[i];
                foreach (var reward in CopyRewards(episode.Data))
                {
                    if (!totals.ContainsKey(reward.ResourceKey)) order.Add(reward.ResourceKey);
                    totals.TryGetValue(reward.ResourceKey, out long total);
                    totals[reward.ResourceKey] = total + reward.Amount;
                }

                m_State.claimedEpisodes.Add(episode.Id);
                claimed.Add(episode);
            }

            if (claimed.Count == 0) return false;

            var aggregated = order.ConvertAll(key => new ResourceAmount(key, totals[key]));
            SaveState();
            Grant(aggregated);

            rewards = aggregated;
            foreach (var episode in claimed)
            {
                TrackRewardClaim(episode, CopyRewards(episode.Data));
                m_OnEpisodeClaimed.OnNext(episode.Index);
            }

            Refresh();
            return true;
        }

        public void MarkUnlockSeen(string episodeId)
        {
            if (AddUnique(m_State.seenUnlockEpisodes, episodeId)) SaveAndRefresh();
        }

        public void MarkJourneySeen(string journeyId)
        {
            if (AddUnique(m_State.seenJourneys, journeyId)) SaveAndRefresh();
        }

        public void ApplyDataPatch(JToken patch)
        {
            try
            {
                Data.ApplyPatch(patch);
            }
            catch (JsonException exception)
            {
                Debug.LogError($"{LogPrefix} Data patch rejected, keeping built-in data: {exception.Message}");
            }

            RebuildMap();
            Refresh();
            m_OnDataChanged.OnNext(Unit.Default);
        }

        /// <summary>
        /// Forgets claims and seen popups, then takes the first-run baseline again at the current level. For cheats and
        /// tests: a real player never loses a claim.
        /// </summary>
        public void ResetState()
        {
            m_State = new JourneyState();
            SaveAndRefresh();
        }

        private void BindLevel()
        {
            m_LevelSubscription?.Dispose();
            m_LevelSubscription = null;

            if (m_LevelProvider == null)
            {
                m_HasLevel = false;
                Debug.LogError($"{LogPrefix} No {nameof(IJourneyLevelProvider)} is registered, so the journey stays " +
                               $"unavailable. Register a service for {nameof(IJourneyLevelProvider)} that reports the " +
                               "levels the player has beaten.");
                return;
            }

            m_LevelSubscription = m_LevelProvider.CurrentLevel.Subscribe(OnLevel);
        }

        private void OnLevel(int level)
        {
            level = Math.Max(0, level);
            bool known = m_HasLevel;
            int previous = m_Level;
            m_Level = level;
            m_HasLevel = true;
            if (m_Initializing) return;

            bool baselined = m_State.initialized;
            Refresh();
            if (known && baselined && level > previous) ReportProgress(previous, level);
        }

        /// <summary>Episodes whose last level was just beaten, and journeys just entered.</summary>
        private void ReportProgress(int previous, int level)
        {
            if (!IsAvailable) return;

            for (int i = 0; i < m_Map.Count; i++)
            {
                var episode = m_Map[i];
                if (episode.LastLevel <= previous) continue;
                if (episode.LastLevel > level) break;

                TrackEpisodeComplete(episode);
                m_OnEpisodeCompleted.OnNext(episode);

                var next = m_Map.Get(i + 1);
                if (next != null && next.IsFirstOfJourney) TrackNewJourney(next);
            }
        }

        /// <summary>
        /// First run with data: whatever the player finished before the feature existed is claimed and seen without a
        /// reward, and the episode and journey they are in count as announced.
        /// </summary>
        private void TakeBaseline()
        {
            int completed = m_Map.CompletedCount(m_Level);
            for (int i = 0; i < completed; i++)
            {
                AddUnique(m_State.claimedEpisodes, m_Map[i].Id);
                AddUnique(m_State.seenUnlockEpisodes, m_Map[i].Id);
            }

            var current = m_Map.Get(m_Map.CurrentIndex(m_Level));
            if (current != null)
            {
                AddUnique(m_State.seenUnlockEpisodes, current.Id);
                for (int j = 0; j <= current.Journey.Index; j++) AddUnique(m_State.seenJourneys, m_Map.Journeys[j].Id);
            }

            m_State.initialized = true;
            SaveState();
            Debug.Log($"{LogPrefix} First run at {m_Level} levels beaten: {completed} episode(s) marked claimed without " +
                      $"a reward, current episode {current?.ToString() ?? "none"}.");
        }

        private int FindClaimable(int from)
        {
            for (int i = Math.Max(0, from); i < m_Map.Count; i++)
            {
                if (GetEpisodeState(i) == JourneyEpisodeState.Claimable) return i;
            }

            return -1;
        }

        private void RebuildMap() => m_Map = new JourneyMap(Data.journeys, warning => Debug.LogWarning($"{LogPrefix} {warning}"));

        private JourneyState LoadState()
        {
            var state = m_Store.Get<JourneyState>(StateKey) ?? new JourneyState();
            state.claimedEpisodes ??= new List<string>();
            state.seenUnlockEpisodes ??= new List<string>();
            state.seenJourneys ??= new List<string>();
            return state;
        }

        private void SaveState()
        {
            m_State.version = JourneyState.CurrentVersion;
            m_Store.Set(StateKey, m_State);
            m_Store.Flush();
        }

        private void SaveAndRefresh()
        {
            if (m_Store == null) return;
            SaveState();
            Refresh();
        }

        private static bool AddUnique(List<string> list, string id)
        {
            if (string.IsNullOrEmpty(id) || list.Contains(id)) return false;
            list.Add(id);
            return true;
        }

        private void Grant(IReadOnlyList<ResourceAmount> rewards)
        {
            if (rewards.Count == 0) return;

            if (m_Inventory == null)
            {
                Debug.LogError($"{LogPrefix} No {nameof(IInventoryService)} registered; rewards were not granted.");
                return;
            }

            m_Inventory.Grant(rewards, GrantSource);
        }

        /// <summary>Copies the grantable rewards: a key the inventory does not know would be refused and lost.</summary>
        private List<ResourceAmount> CopyRewards(EpisodeData episode)
        {
            var copies = new List<ResourceAmount>();
            if (episode.rewards == null) return copies;

            foreach (var reward in episode.rewards)
            {
                if (reward == null || string.IsNullOrEmpty(reward.ResourceKey) || reward.Amount <= 0) continue;
                if (m_Inventory != null && !m_Inventory.TryGet(reward.ResourceKey, out _))
                {
                    Debug.LogWarning($"{LogPrefix} Reward '{reward.ResourceKey}' of episode '{episode.id}' is not a " +
                                     "registered resource; skipped.");
                    continue;
                }

                copies.Add(new ResourceAmount(reward.ResourceKey, reward.Amount));
            }

            return copies;
        }

        partial void TrackEpisodeComplete(JourneyEpisode episode);
        partial void TrackRewardClaim(JourneyEpisode episode, IReadOnlyList<ResourceAmount> rewards);
        partial void TrackNewJourney(JourneyEpisode firstEpisode);
    }
}
