# Analytics

> Tiếng Việt: [analytics.md](analytics.md)

Only with `com.sonat.analytics` (define `SONAT_ANALYTICS`). `IAnalyticsService` is looked up on use; without one a
single warning is logged and nothing is sent. `level` comes from the game's ambient context providers, as in the
other packages.

| Event | When | Parameters |
|---|---|---|
| `journey_episode_complete` | an episode's last level was just beaten (not for the first-run baseline, not on a data change) | `journey_id`, `episode_id`, `episode_index` |
| `journey_reward_claim` | `TryClaim` / `ClaimAll` succeeded (one event per episode) | as above + `rewards` (`resource:amount` pairs joined by a vertical bar) |
| `journey_new_unlocked` | a journey's last episode was beaten, so the next journey opened | the new journey and its first episode |
