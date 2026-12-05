# Rpg3x

Rpg3x development uses the [migration development Skill](../../../skills/oathx/rpg3x-migration/SKILL.md). For UI, scene and validation work, read its [historical corrections](../../../skills/oathx/rpg3x-migration/references/corrections.md). For character/combat work, also read its [Battle/Render contract](../../../skills/oathx/rpg3x-migration/references/battle-render.md). These distinguish confirmed product requirements from current implementation facts.

Before writing or refactoring C#, study [the user-authored reference style](../../../skills/oathx/references/development/AUTHOR-STYLE.md). Match its direct workflow and avoid speculative defensive layers; retain the user’s explicit formatting corrections.

Follow [GameCLI instructions](../../../AGENTS.md) and [Oathx development rules](../../../skills/oathx/development-rules/SKILL.md).

The Unity project is `client/` (Unity 2022.3.62f2). Launch and Login are the current implemented baseline. The user has now authorized product migration from the Lua DEMO at `D:/Works/rpg3x/master/v0`, preserving its UI and gameplay using C# and the current framework. The confirmed direction is a working local version first, server integration later.

For migration work, read [RPG3X migration Agent](../../../skills/oathx/rpg3x-migration/SKILL.md) and [migration status](migration/STATUS.md). Use the old DEMO as the product design/behavior reference and current standard templates as framework patterns. Work through complete feature slices; do not present the existing sample Login as migrated authentication or add unrelated demo systems. The legacy source is read-only, including its junction targets. Do not import its Lua runtime, remote code patches, signing keys or old framework wholesale.

LocalPackages are independent snapshots of development, never links to its writable packages. Keep runtime entry in Assets/Scripts/GamePlugin.cs and UI assets in Assets/Data/Widgets/. Excel configuration sources live in config/. Verify UIStudio project identity before synchronization.

Use PowerShell 7 (`pwsh.exe`). Never modify development as a side effect. Rpg3xSetup.Build and Rpg3xIntegration installation helpers can overwrite the current scene/assets; do not rerun them as ordinary validation.

Current UI orientation (user correction, 2026-12-01): **1080×1920 portrait**. This supersedes the earlier landscape login request. Keep Login prefab layout, CanvasScaler reference resolution, Game View, Player screen orientation and UIStudio design consistent. Do not rerun historical landscape preparation scripts on current assets.

World integration code lives in `client/Assets/Scripts/Systems/World/`: shared `PlayWorld.cs`, and one subdirectory per world (`Home/` initially). Do not restore IPlayWorld. HomeSystem/HomeEntity remain under Systems/Home. Preserve script GUIDs using AssetDatabase when reorganizing Unity assets.
