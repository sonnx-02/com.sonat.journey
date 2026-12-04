namespace Sonat.Journey.UI
{
    /// <summary>
    /// Texts the views show. Titles in the data are localization keys: with com.sonat.localization they are translated,
    /// a missing key shows as is. A game can replace <see cref="Translator"/>. Fallbacks are the design's English.
    /// </summary>
    public static class JourneyText
    {
        public const string TitleKey = "journey.title";
        public const string EpisodeUnlockedKey = "journey.episode_unlocked";
        public const string RewardsKey = "journey.rewards";
        public const string TapToContinueKey = "journey.tap_continue";
        public const string TapToClaimKey = "journey.tap_claim";
        public const string NewJourneyKey = "journey.new_unlocked";
        public const string SlideToExploreKey = "journey.slide_explore";
        public const string LevelRangeKey = "journey.level_range";
        public const string LockedTitleKey = "journey.locked_title";

        /// <summary>Placeholders of <see cref="LevelRangeKey"/>: the episode's first and last level.</summary>
        public const string FromPlaceholder = "{[from]}";
        public const string ToPlaceholder = "{[to]}";

        /// <summary>(key, fallback) to text. Default: com.sonat.localization when installed, else the fallback.</summary>
        public static System.Func<string, string, string> Translator = DefaultTranslate;

        public static string Get(string key, string fallback) =>
            string.IsNullOrEmpty(key) ? fallback ?? string.Empty : Translator(key, fallback ?? key);

        /// <summary>A data title (a key): translated, or the key itself when there is no entry.</summary>
        public static string Title(string key) => Get(key, key);

        /// <summary>"Level 1–20".</summary>
        public static string LevelRange(JourneyEpisode episode) =>
            episode == null ? string.Empty
                : Get(LevelRangeKey, "Level {[from]}–{[to]}")
                    .Replace(FromPlaceholder, episode.FirstLevel.ToString())
                    .Replace(ToPlaceholder, episode.LastLevel.ToString());

        private static string DefaultTranslate(string key, string fallback)
        {
#if SONAT_LOCALIZATION
            return Sonat.Localization.SonatLocalization.TranslateOr(key, fallback);
#else
            return fallback;
#endif
        }
    }
}
