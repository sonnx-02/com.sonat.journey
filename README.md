# com.sonat.journey

> Journey: the level path split into episodes (a landmark, a background and a reward each), grouped in journeys.

Offline, data-driven progression. Episodes are laid end to end on the level path (episode 1 = levels 1–20,
episode 2 = levels 21–40, …, across every journey in order). Progress is the player's level, never copied: an episode
is finished when its last level is beaten, and its reward becomes claimable. The service stores only claims and the
popups already shown, by id, so LiveOps can reorder, resize or add episodes without losing them. Rewards go through
the inventory as pending grants.

**Full documentation (Vietnamese, with English translation): [`Documentation~/index.md`](Documentation~/index.md).**

## Requirements

- Unity 2022.3+
- Declared in `package.json` (list them in the game's `manifest.json` too, since Unity does not resolve nested git
  dependencies): `com.sonat.core`, `com.sonat.user.inventory`, R3, Newtonsoft JSON. The versions listed are the ones
  the package was built and tested with (core 1.8.2, user.inventory 1.5.0, R3 1.3.1, Newtonsoft 3.2.2).
- Provided by the game: an `IJourneyLevelProvider` (levels beaten), and the resource keys used by episode rewards
  registered in the inventory (package default data: `coin`).
- Optional: `com.sonat.liveops` (enables `Sonat.Journey.LiveOps`, key `journey`), `com.sonat.analytics` (enables
  events).

## Installation

The package is hosted on its owner's GitHub (private): the machine or CI that resolves it needs read access.

```json
{
  "dependencies": {
    "com.sonat.journey": "git@github.com:<owner>/com.sonat.journey.git#0.1.0"
  }
}
```

## Setup in short

1. Report progress: register an `IJourneyLevelProvider` whose `CurrentLevel` is the number of levels beaten.
2. Ship your data as `Resources/JourneyData` (**Create > Sonat > Journey > Journey Data**); without it the package
   default (one journey, three 20-level episodes) is used.
3. Read `IJourneyService` from your Home flow: `Claimable` / `FirstClaimable` + `TryClaim`, then settle the pending
   grants (source `journey`) in your reward popup; `PendingUnlock` and `PendingNewJourney` for the announcement
   popups, closed with `MarkUnlockSeen` / `MarkJourneySeen`; `CurrentEpisode` for the Home background.
   Or let `JourneyFlow.AnnounceOverMapAsync` do it all over the map (`Sonat.Journey.UI`), once views implement the
   popup contracts.

Data, the `journey` LiveOps payload and analytics are in the [documentation](Documentation~/index.md).

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

## License

MIT — see [LICENSE.md](LICENSE.md).
