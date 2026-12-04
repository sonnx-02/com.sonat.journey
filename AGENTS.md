# Package release rules (Sonat Package Center)

For every release, update `package.json` version, `CHANGELOG.md` and `sonat.update` before creating the immutable version tag. See `Documentation~/package-center.md` for the schema.

- Set `sonat.update.priority` to optional/recommended/required and give a concrete `reason`, including affected versions/conditions when applicable. Claude may assign `required` without a separate human gate, but must then state why and which versions or cases are affected.
- `breaking` and `migration` are independent of priority. Never infer that a patch is automatically safe or that every major update is mandatory.
- Required dependencies belong in `package.json` `dependencies`. Optional integrations (extra behavior when another package is present, such as registering cheat types when Cheat Tool is installed) belong in `sonat.optionalIntegrations` and must never be auto-installed.
- Missing guidance stays unknown. Do not invent compatibility guarantees or minimum versions from assembly references, and do not backfill metadata for releases tagged before this convention.
- Set `sonat.experimental: true` only when the author explicitly considers the package experimental; never infer it from a 0.x version. Unlabelled packages stay unlabelled.
- This package lives on its owner's own GitHub, not in SonatGameShared: do **not** register it in the shared
  catalog (`package-catalog.json`) or push it to SonatGameShared until the owner moves it there. Released versions
  come from this repository's own tags.
