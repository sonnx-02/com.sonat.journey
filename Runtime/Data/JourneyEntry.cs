using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Sonat.Journey
{
    /// <summary>A journey: a named chain of episodes. Finishing its last episode opens the next journey.</summary>
    [Serializable]
    public class JourneyEntry
    {
        /// <summary>Stable id; the "new journey" popup is remembered by id.</summary>
        [JsonProperty("id")] public string id;

        /// <summary>Localization key of the journey name; shown as is when the key is missing.</summary>
        [JsonProperty("title")] public string title;

        [JsonProperty("episodes")] public List<EpisodeData> episodes = new List<EpisodeData>();
    }
}
