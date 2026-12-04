# Sonat Journey

> Tiếng Việt: [index.md](index.md)

Journey splits the level path into **episodes** (a landmark, a Home background and a reward each), grouped in
**journeys**. Progress is the player's level, never copied.

## Concepts

| | |
|---|---|
| **Journey** | A long leg (e.g. "Forest Retreat") made of episodes. Finishing its last episode opens the next journey. |
| **Episode** | A run of consecutive levels (e.g. "Cozy Beginnings", Level 1–20) with a thumbnail, a background and a reward. |
| **Level range** | Cumulative across every journey in order: episode N starts right after episode N−1. |

Episode states (`JourneyEpisodeState`), with `beaten` = levels beaten:

| State | When |
|---|---|
| `Locked` | its first level is still ahead |
| `Current` | the player is playing its levels |
| `Claimable` | its last level is beaten (`LastLevel ≤ beaten`), reward not claimed |
| `Claimed` | reward claimed (or finished before the feature existed) |

## Wiring it into a game

1. **Level**: register an `IJourneyLevelProvider` service returning the levels beaten (0 on a new install). Without
   one the journey is unavailable and logs an error.
2. **Data**: create `Resources/JourneyData` (**Create > Sonat > Journey > Journey Data**). See [data.en.md](data.en.md).
3. **Home flow** (read `ServiceLocator.Get<IJourneyService>()`):
   - `Claimable` / `FirstClaimable` → `TryClaim(index, out rewards)` (or `ClaimAll`): rewards go to the inventory as
     *pending grants* from source `journey`; the game's reward popup settles them (`SettleAllFrom("journey")`).
   - `PendingNewJourney` → "New Journey unlocked" popup; call `MarkJourneySeen(id)` when it closes.
   - `PendingUnlock` → "Episode Unlocked!" popup; call `MarkUnlockSeen(id)` when it closes.
   - `CurrentEpisode.Data.background` for the Home background; `CurrentEpisodeIndex` (reactive) to swap it.
   - `OnChanged` fires whenever a view may need redrawing; `OnEpisodeCompleted` when an episode's last level is beaten.
4. **LiveOps** (with `com.sonat.liveops`): `LiveOpsJourneyService` registers itself at order 10 under the key `journey`.

## UI layer (`Sonat.Journey.UI`)

- **Popup contracts**: `IJourneyMapPopup` (binds `IJourneyService`), `IJourneyRewardsPopup` (`JourneyRewardRequest`),
  `IJourneyNewJourneyPopup` (`JourneyNewJourneyAnnouncement`; set `Explore` when the player slides),
  `IJourneyEpisodeUnlockedPopup` (`JourneyEpisodeAnnouncement`), and `IJourneyEpisodeCard` for an episode card on the map.
- **`JourneyFlow`**: `AnnounceOverMapAsync` is the design's return to home after an episode: it opens the map, plays
  Rewards → New Journey → Episode Unlocked over it, and completes once the player closes the map. `HasAnnouncements`
  tells whether there is anything to play; `OpenMapAsync` is for the widget. Each piece can also be called alone
  (`ClaimAndPresentAsync`, `ShowNewJourneyAsync`, `ShowEpisodeUnlockedAsync`).
- **`JourneyRewardPresenter`** (`IJourneyRewardPresenter`): opens the rewards popup and settles the `journey` grants
  when it closes. A game can register its own presenter at a higher order.
- **Missing views**: a popup with no prefab logs a warning; rewards are still credited and announcements stay pending.
- **Texts**: `JourneyText` (keys `journey.*`; data titles are keys). Translated with `com.sonat.localization`,
  otherwise the design's English. `journey.level_range` uses `{[from]}` and `{[to]}`.

## First run (existing players)

The first time the service has a level and episodes, it takes a **baseline**: every finished episode is marked
`Claimed` and seen, **without a reward**; the current episode and journey count as announced. So a new install shows
no popup, and a player updating into the feature gets no backlog. The baseline is taken after the cached LiveOps
manifest is applied, once (`JourneyState.initialized`). `JourneyService.ResetState()` (cheats/tests) clears the state
and takes it again.

## Customizing

- Subclass `LiveOpsJourneyService` (or `JourneyService` without LiveOps) and register
  `[Service(typeof(IJourneyService), 20)]`.
- `ComposePatch` layers the game's own overrides (remote config) over the LiveOps payload; `FindCachedAsset` adds a
  fallback source; `IsDataReady` holds the baseline until data is complete.

## Other pages

- [data.en.md](data.en.md) — data, the `journey` LiveOps payload, append/override, default snapshot.
- [analytics.en.md](analytics.en.md) — events.
- [package-center.md](package-center.md) — release rules.
