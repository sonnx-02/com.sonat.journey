# Releasing for Sonat Package Center

Sonat Package Center (Core 1.5.0+, **Sonat > Package Center**) reads this package's `package.json` at each
release tag and tells game developers whether to update, what breaks and what else the package works with.
The tool itself is documented in
[com.sonat.core `Documentation~/package-center.md`](https://github.com/SonatGameShared/com.sonat.core/blob/main/Documentation~/package-center.md);
this page is the publisher contract for this repository.

## Every release

Before creating the immutable version tag, update the `package.json` `version`, `CHANGELOG.md` and the
`sonat` block. The `sonat.update` block describes the release being tagged; rewrite it for every release.

```json
"sonat": {
  "update": {
    "priority": "recommended",
    "reason": "Fixes repeated reward grants when a transaction is retried in versions 1.3.0–1.3.1.",
    "breaking": false,
    "migration": ""
  },
  "optionalIntegrations": [
    {
      "package": "com.sonat.cheattool",
      "description": "Registers this module's cheat types when Cheat Tool is installed.",
      "minVersion": "0.1.0"
    }
  ]
}
```

- `priority` is `optional`, `recommended` or `required`. Claude may assign `required` itself, without a
  separate human gate, but the `reason` must then say what goes wrong without the update and which versions
  or conditions are affected.
- `reason` is one concrete sentence for the game developer, naming affected versions/conditions when they
  apply. "Bug fixes" is not a reason.
- `breaking` and `migration` describe the upgrade independently of priority. A patch is not automatically
  safe and a major is not automatically mandatory. Leave `migration` empty when no step is needed; ordinary
  usage instructions belong in the changelog/documentation.
- The publisher writes this metadata as part of the release; it is never left for the game developer.

## Dependencies and optional integrations

- A package this one cannot work without goes in the standard `dependencies`.
- An optional integration adds behavior only when another package is present, for example registering cheat
  types when Cheat Tool is installed, or emitting events when `com.sonat.analytics` is installed. List it in
  `sonat.optionalIntegrations` (`package`, `description`, optional `minVersion`). It is descriptive metadata:
  Package Center never installs it.
- Assembly references and `versionDefines` are only detection evidence. Do not derive compatibility
  guarantees or minimum versions from them; set `minVersion` only when the guarded code is known to need it.

## Experimental

Set `sonat.experimental: true` only when the package author explicitly says the package is experimental.
Never infer it from a 0.x version or from missing metadata; an unlabelled package stays unlabelled. When a
previously labelled package is promoted, set `sonat.experimental: false` explicitly.

## Older releases

Releases tagged before this convention carry no `sonat` metadata, and Package Center shows their guidance as
unknown. Do not backfill or guess metadata for them, and never move, delete or re-create a released tag.
Package Center reads metadata at the tag, and a tag whose `package.json` version does not match is blocked.

## New packages: register in the shared catalog

A new module must appear in `package-catalog.json` on `SonatGameShared/sonat-game-unity-packages` main so
Package Center can list it before it is installed. Either add an entry by hand:

```json
{
  "id": "com.sonat.example",
  "displayName": "Sonat Example",
  "description": "Same text as package.json description.",
  "repository": "git@github.com:SonatGameShared/com.sonat.example.git",
  "unity": "2022.3"
}
```

or add the module as a submodule of that repository and run `tools/update-package-catalog.py`. Add
`"experimental": true` to the entry only under the rule above. Registering changes discovery without a Core
release; versions, changelogs and dependencies still come from this repository's tags.
