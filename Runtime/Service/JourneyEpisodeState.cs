namespace Sonat.Journey
{
    public enum JourneyEpisodeState
    {
        /// <summary>Its first level is still ahead.</summary>
        Locked,

        /// <summary>The player is playing its levels.</summary>
        Current,

        /// <summary>Every level beaten, reward not claimed yet.</summary>
        Claimable,

        /// <summary>Every level beaten and the reward claimed (or finished before the feature existed).</summary>
        Claimed
    }

    /// <summary>Levels beaten in an episode out of its level count.</summary>
    public readonly struct JourneyEpisodeProgress
    {
        public JourneyEpisodeProgress(int beaten, int total)
        {
            Beaten = beaten;
            Total = total;
        }

        public int Beaten { get; }
        public int Total { get; }
        public float Ratio => Total > 0 ? (float)Beaten / Total : 0f;

        public override string ToString() => $"{Beaten}/{Total}";
    }
}
