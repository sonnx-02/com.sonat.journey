# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.1] - 2026-12-07

### Fixed
- A fresh import (a new clone, a deleted Library, a package update) no longer brings the base views back over a
  game's re-skinned ones. Addressables adds every imported group asset to the settings when the project has no group
  of that name, so the package `Journey` group came back with the same addresses as the game's entries.
  `JourneyAddressablesSetup` now takes the package group out again, on domain load and after the group is imported,
  while another group registers any of its addresses. A project that uses the package group as is keeps it.

## [0.1.0] - 2026-12-04

### Added
- **Journey data** (`JourneyData : ServiceConfigAsset<IJourneyService>`): journeys of episodes, each with an id, a
  title key, a level count, a thumbnail and a background address, and rewards. Game data in `Resources/JourneyData`,
  package default in `Resources/Sonat.Journey/DefaultJourneyData`.
- **`JourneyMap`**: episodes laid end to end on the level path (cumulative ranges across journeys); entries without
  an id, with a duplicate id or without levels are skipped with a warning.
- **`IJourneyService` / `JourneyService`**: episode states (Locked, Current, Claimable, Claimed) from the levels
  beaten (`IJourneyLevelProvider`), current episode and journey, progress in the current episode, claims as pending
  inventory grants (source `journey`), pending "episode unlocked" and "new journey" announcements. State stores claims
  and seen popups by id. On the first run, episodes finished before the feature existed are claimed and seen without
  a reward.
- **LiveOps** (`Sonat.Journey.LiveOps`, with `com.sonat.liveops`): `LiveOpsJourneyService` applies the static data
  `journey`, the cached manifest before the first-run baseline, and from liveops 2.0.0 (`SONAT_JOURNEY_LIVEOPS_RESOLVE`)
  a JSON Patch over the build's Default row. `journeysMode: append` adds journeys or episodes without a build.
  Schema: `LiveOps/journey.schema.json`.
- **Analytics** (with `com.sonat.analytics`): `journey_episode_complete`, `journey_reward_claim`,
  `journey_new_unlocked`.
- **UI flow** (`Sonat.Journey.UI`): popup contracts (`IJourneyMapPopup`, `IJourneyRewardsPopup`,
  `IJourneyNewJourneyPopup`, `IJourneyEpisodeUnlockedPopup`, `IJourneyEpisodeCard`), `JourneyRewardPresenter` (shows the
  rewards popup, then settles the `journey` grants), and `JourneyFlow`: `AnnounceOverMapAsync` plays the design's
  return to home (map, rewards, New Journey, Episode Unlocked), `OpenMapAsync` for the widget. A popup without a view
  logs a warning: rewards are still credited, announcements stay pending. Texts (`JourneyText`) under `journey.*`.
- **Default views** (`Runtime.UI/Assets/Prefabs`, plain art, in the read-only Addressables group `Journey`): the map
  (`JourneyMapPopup`: own canvas at sorting order 1500, the hub's section bar lifted above it while it is open, a card
  per episode, smooth scroll to the current one), the episode card (`JourneyEpisodeCardView`: thumbnail loaded through
  `IJourneyArtProvider` and cover-fitted, `???` while locked, parts per state and parts that alternate down the map),
  the Episode Unlocked and Rewards popups (`JourneyTapToClosePopup`: taps count after a short delay, then the hint
  fades in) and the New Journey popup (`JourneySlideToConfirm`). The tap-to-close and New Journey popups can draw
  their own backdrop instead of the shared popup dim.
- **`JourneyArtProvider`**: the default `IJourneyArtProvider`, Addressables when installed (`SONAT_ADDRESSABLES`),
  else `Resources`; one handle per load. A game extends it (`Init`, `Dispose`, `LoadSpriteAsync` and `Release` are
  virtual), for example to download remote art first, and registers it at a higher order.
- **Editor** (`Sonat.Journey.Editor`): `Sonat/Journey/Register Addressables`, `Sonat/Journey/Copy Group To Project` (for
  a game that re-skins the views in its own group) and `Sonat/Journey/Rebuild Default Views (package authoring)`.
