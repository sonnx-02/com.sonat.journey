using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Sonat.User.Inventory;

namespace Sonat.Journey
{
    /// <summary>One episode: a run of consecutive levels with its own art and reward.</summary>
    [Serializable]
    public class EpisodeData
    {
        /// <summary>Stable id. Claims and seen popups are stored by id, so data can reorder or resize episodes.</summary>
        [JsonProperty("id")] public string id;

        /// <summary>Localization key of the episode name; shown as is when the key is missing.</summary>
        [JsonProperty("title")] public string title;

        /// <summary>Levels in the episode. Ranges are cumulative across every journey, in order.</summary>
        [JsonProperty("levelCount")] public int levelCount = 20;

        /// <summary>Addressables address of the card picture.</summary>
        [JsonProperty("thumbnail")] public string thumbnail;

        /// <summary>Addressables address of the Home background while this episode is the current one.</summary>
        [JsonProperty("background")] public string background;

        /// <summary>Granted once, when the episode's last level is beaten.</summary>
        [JsonProperty("rewards")] public List<ResourceAmount> rewards = new List<ResourceAmount>();
    }
}
