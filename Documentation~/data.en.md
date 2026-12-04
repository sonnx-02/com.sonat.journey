# Data and LiveOps

> Tiếng Việt: [data.md](data.md)

`JourneyData` (`ServiceConfigAsset<IJourneyService>`). Game: `Resources/JourneyData`; without it the package
default `Resources/Sonat.Journey/DefaultJourneyData` is used. LiveOps payload: static data key **`journey`**, schema
[`LiveOps/journey.schema.json`](../LiveOps/journey.schema.json).

```json
{
  "id": "journey",
  "enabled": true,
  "unlockLevel": 0,
  "journeysMode": "override",
  "journeys": [
    {
      "id": "forest_retreat",
      "title": "journey.forest_retreat",
      "episodes": [
        { "id": "cozy_beginnings", "title": "journey.episode.cozy_beginnings", "levelCount": 20,
          "thumbnail": "Journey/Thumbs/paris", "background": "Journey/Backgrounds/paris",
          "rewards": [ { "resource": "unlimited_lives", "amount": 3600 } ] }
      ]
    }
  ]
}
```

| Field | Meaning |
|---|---|
| `id` | Always `"journey"`; a patch cannot change it. |
| `enabled` | Off ⇒ everything hidden, rewards held; progress keeps following the level, so switching it back on makes finished episodes claimable. |
| `unlockLevel` | Levels to beat before the journey shows; 0 = from the start. |
| `journeysMode` | `override` (default): replaces the list. `append`: added after the build's list; a journey with a built-in id adds its new episodes (by id) to the end of that journey. Any other value ⇒ warning, overrides. |
| `journeys[].id`, `episodes[].id` | Stable ids. Claims and seen popups are stored by id: **renaming a finished episode's id makes it claimable again**. |
| `title` | Localization key; shown as is when the key is missing. |
| `levelCount` | Levels in the episode (≥ 1). |
| `thumbnail`, `background` | Addressables addresses (card picture, Home background). |
| `rewards` | `resource` + `amount`; `unlimited_lives` is in **seconds** (3600 = 1 hour). A resource the inventory does not know ⇒ skipped with a warning. |

## Validation

- A journey without an id / with a duplicate id / without a valid episode, an episode without an id / with a
  duplicate id (across every journey) / with `levelCount ≤ 0` ⇒ entry skipped with a warning; later ranges stay
  contiguous.
- A payload that does not parse ⇒ build data kept, `Data patch rejected, keeping built-in data` logged.

## Patches and order

- Every patch starts from the build's data: fields the patch names replace the build's, missing fields keep them.
- At startup `LiveOpsJourneyService` applies the cached manifest **before** the first `Refresh` (the first-run
  baseline uses it). A manifest synced later replaces it through `Apply`. An equal asset (compared by value) is not
  applied again.
- With `com.sonat.liveops` 2.0.0+ the payload may be a **JSON Patch** against the Default row (`JourneyData` as
  uploaded); `LiveOpsPayload.Resolve` applies it over that row before `ComposePatch` / `ApplyDataPatch`. A patch that
  does not apply ⇒ build data (LiveOps logs why).
- Adding episodes without a build: a JSON Patch `add` at `/journeys/<i>/episodes/-`, or a full payload with
  `journeysMode: append`.

## Changing content under a playing player

Progress is the level, so changing `levelCount` or the order moves players to another episode. Claims are kept by
id: a claimed episode stays `Claimed`; a new episode (new id) placed before the current level becomes `Claimable`.
Think twice before inserting episodes into the part of the path players have already walked.

## Default-data snapshot

`JourneyData` is a `ServiceConfigAsset<IJourneyService>` and the service is an `ILiveOpsFeature` keyed `journey`, so
the default-data upload of `com.sonat.liveops` sends the asset as the Default row after each CI build; overrides
patches are computed against that row.
