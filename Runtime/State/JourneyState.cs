using System;
using System.Collections.Generic;

namespace Sonat.Journey
{
    /// <summary>
    /// Only what no other system owns. Progress itself is the player's level, never copied here; claims and seen popups
    /// are keyed by id, so data that reorders or resizes episodes keeps them.
    /// </summary>
    [Serializable]
    public sealed class JourneyState
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>
        /// Set on the first run with data: episodes the player had already finished then are marked claimed and seen
        /// without a reward, so a player updating into the feature gets no backlog of popups.
        /// </summary>
        public bool initialized;

        public List<string> claimedEpisodes = new List<string>();
        public List<string> seenUnlockEpisodes = new List<string>();
        public List<string> seenJourneys = new List<string>();
    }
}
