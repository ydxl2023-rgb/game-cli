# Presentation ownership migration

This directory preserves the native baseline for the 2026-12-09 five-class refactor. Keep `manifest.json`: it records 155 original serialized mappings, including 12 explicitly retired unused bindings. The final assets contain 143 active mappings. Do not regenerate the baseline from already migrated assets.

The fixed assets are `UIFight.prefab`, `FirstBattle/map_0.prefab`, `FirstBattle/map_11.prefab`, and `Home.unity`. `UIBattlePassage.prefab` is the unchanged structural template. The migrator preserves project identity and asset GUIDs; it uses Unity serialized properties and native prefab/scene save APIs. No YAML or `.meta` editing is part of this workflow.

## Run in the existing Miniwow Editor

Use the existing Editor for `client/`, outside Play Mode and compilation. The target Home scene must have no unsaved edits; unrelated dirty scenes are left alone. The Editor consumes an explicit UTF-8 JSON file at `tools/presentation-ownership/migration.request` (paths are relative to `client/`). For example:

```json
{"action":"verify","output":"D:/absolute/new-evidence/migration-verify.json"}
```

Supported actions are `dry-run`, `apply`, and `verify`. The request is deleted when consumed. `output` must name a writable evidence file outside Assets. Inspect the returned JSON for `error`; request consumption alone does not mean success. With the preserved manifest, `dry-run` returns the original baseline plus current verification. `apply` rejects conflicting existing bindings and composition references. Repeating it on the final assets returns `changedAssets: 0`; it does not repair a conflicting value silently. `verify` checks concrete owners, values, retired fields, missing scripts, and composition links.

The migration is intentionally fixed to these concrete types and fields. It is not a reflection-based runtime compatibility layer. Final parent classes have no obsolete serialized fields. After removing the temporary old source declarations, use native `AssetDatabase.ForceReserializeAssets` through the existing explicit `MiniwowPresentationRegression` `clean-serialization` request, then verify again.

## Rebuild bindings from current sources

The Editor consumes `tools/presentation-ownership/rebuild.request`:

```json
{"output":"D:/absolute/new-evidence/source-rebuild.json"}
```

`MiniwowPresentationRebuild` creates `Assets/PresentationOwnershipRebuild`, runs the current fixed/pool/hero/dungeon authoring chain, rebuilds the fight overlay from `UIBattlePassage` and passage/party/member/boss/route sources, and binds copied Home input/camera through current Town/Player/Hospital/Fidelity entry points. It compares all 143 active fields with the preserved native baseline. On success it natively deletes the temporary folder and verifies production assets. It rejects an existing output folder so failed evidence cannot be overwritten silently. If a run fails, preserve its JSON and inspect the temporary assets before removing them through native Unity APIs.

`MiniwowBattleAuthoring` maps the explicitly known old `Assets/Data/Widgets/BattleEntry/` source prefix to the current `Assets/Data/Widgets/Battle/` directory while reading authoring JSON. Historical source JSON stays unchanged. The fixed authoring adapter writes actual Gathering/Hud/Outcome/Effects owners, including shared artwork fanout; runtime components do not use it.

## Evidence

Implementation raw output is at repository-root `.ai-debug/five-class-implementation-20261209/`. Key files are `native-dry-run.json`, `native-source-rebuild.json`, `native-clean-serialization.json`, `native-final-idempotent-apply.json`, and `native-stripped-proxy-cleanup.json`. Independent review evidence is separate under Miniwow `.ai-debug/five-class-refactor-review-20261209/`. The delivery report in `research/code-quality/2026-12-09-presentation-ownership-refactor-delivery.md` records actual checks and their limits.
