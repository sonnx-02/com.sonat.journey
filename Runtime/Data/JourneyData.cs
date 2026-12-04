using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sonat.Core.Services;
using UnityEngine;

namespace Sonat.Journey
{
    /// <summary>
    /// The journeys and their episodes. A game ships its own as <c>Resources/JourneyData</c>; LiveOps patches it under
    /// the key <c>journey</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Sonat/Journey/Journey Data", fileName = ResourceKey)]
    public class JourneyData : ServiceConfigAsset<IJourneyService>
    {
        /// <summary>A game's own data: <c>Resources/JourneyData</c>. Overrides the package default.</summary>
        public const string ResourceKey = "JourneyData";

        /// <summary>Data shipped with the package, used when the game has none.</summary>
        public const string DefaultResourcePath = "Sonat.Journey/DefaultJourneyData";

        public const string DefaultId = "journey";
        public const string JourneysModeKey = "journeysMode";
        public const string AppendMode = "append";
        public const string OverrideMode = "override";

        private const string LogPrefix = "[Sonat.Journey]";

        /// <summary>Fixed: a patch can never change it.</summary>
        [JsonProperty("id")] public string id = DefaultId;

        [JsonProperty("enabled")] public bool enabled = true;

        /// <summary>Levels the player must have beaten before the journey shows; 0 = from the start.</summary>
        [JsonProperty("unlockLevel")] public int unlockLevel;

        [JsonProperty("journeys")] public List<JourneyEntry> journeys = new List<JourneyEntry>();

        private static readonly JsonSerializer PatchSerializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace
        });

        [NonSerialized] private string m_BuiltInJson;

        /// <summary>
        /// Resets to the built-in data, then applies <paramref name="patch"/> (null = built-in only). Fields the patch
        /// names replace the built-in ones. <c>"journeysMode": "append"</c> adds the patch journeys after the built-in
        /// ones instead of replacing them; a patch journey whose id is already built in adds its new episodes to that
        /// journey. A patch that fails to parse leaves the built-in data and rethrows.
        /// </summary>
        public void ApplyPatch(JToken patch)
        {
            m_BuiltInJson ??= JsonUtility.ToJson(this);
            JsonUtility.FromJsonOverwrite(m_BuiltInJson, this);
            if (patch == null || patch.Type == JTokenType.Null) return;

            string lockedId = id;
            var builtInJourneys = journeys;
            try
            {
                using (var reader = patch.CreateReader()) PatchSerializer.Populate(reader, this);

                if (IsAppend(patch) && !ReferenceEquals(journeys, builtInJourneys))
                    journeys = Append(builtInJourneys, journeys);
            }
            catch (JsonException)
            {
                JsonUtility.FromJsonOverwrite(m_BuiltInJson, this);
                throw;
            }
            finally
            {
                id = lockedId;
            }
        }

        private static List<JourneyEntry> Append(List<JourneyEntry> builtIn, List<JourneyEntry> added)
        {
            var merged = new List<JourneyEntry>(builtIn ?? new List<JourneyEntry>());
            if (added == null) return merged;

            foreach (var journey in added)
            {
                if (journey == null) continue;

                var existing = string.IsNullOrEmpty(journey.id) ? null : merged.Find(j => j != null && j.id == journey.id);
                if (existing == null)
                {
                    merged.Add(journey);
                    continue;
                }

                // A resolved JSON Patch carries the built-in journeys too: their episodes are already there.
                existing.episodes ??= new List<EpisodeData>();
                foreach (var episode in journey.episodes ?? new List<EpisodeData>())
                {
                    if (episode == null) continue;
                    if (!string.IsNullOrEmpty(episode.id) && existing.episodes.Exists(e => e != null && e.id == episode.id))
                        continue;
                    existing.episodes.Add(episode);
                }
            }

            return merged;
        }

        private static bool IsAppend(JToken patch)
        {
            var mode = (patch as JObject)?[JourneysModeKey]?.ToString();
            if (string.IsNullOrEmpty(mode) || string.Equals(mode, OverrideMode, StringComparison.OrdinalIgnoreCase))
                return false;
            if (string.Equals(mode, AppendMode, StringComparison.OrdinalIgnoreCase))
                return true;

            Debug.LogWarning($"{LogPrefix} Unknown {JourneysModeKey} '{mode}'; journeys are overridden.");
            return false;
        }

        public static JourneyData Load()
        {
            var data = Resources.Load<JourneyData>(ResourceKey);
            if (data == null) data = Resources.Load<JourneyData>(DefaultResourcePath);
            if (data != null) return Instantiate(data);

            Debug.LogWarning($"{LogPrefix} Neither Resources/{ResourceKey} nor the package default was found; " +
                             "using an empty config.");
            return CreateInstance<JourneyData>();
        }
    }
}
