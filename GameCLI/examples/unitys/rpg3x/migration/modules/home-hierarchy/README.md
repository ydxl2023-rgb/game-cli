# Home hierarchy organization

## Contract

Buildings contains the current configured interactive/attackable buildings only: inn (100001), tent (100000), forgebase (99999). They remain direct children so the three existing BuildingConfig.ScenePath values remain valid. Each is currently a singleton type.

Other scene models live under `HomeWorldGeometry/Decorations/<type>/<original model name>`. Type is the existing semantic name prefix before `_`, e.g. tree, grass, barrel, planks, wellrim and wellroof. Original object names are preserved and children sorted by name. Empty former Vegetation/Props containers are removed. This classification follows currently implemented interactions; it does not add interaction behavior to decorative buildings.

## Mechanism and validation

Use Unity Editor Transform.SetParent(parent, true) on the existing model roots and EditorSceneManager.SaveScene, following the existing Home authoring workflow. Do not rewrite Unity YAML or regenerate FBX. HomeDisplayWorld.PrepareBuildings still resolves the original three configuration paths.

The authoring pass compares all 194 world matrices and renderer bounds, all collider bounds and all configured building paths before saving. Meshes, materials, colliders and navigation data are not regenerated. Run evidence in `runs/20261210-home-hierarchy` records counts, type groups and validation; temporary authoring/probe code is archived there after AssetDatabase removal.

## Result — self-tested

194 models retained: 3 interactive buildings and 191 decorations in 33 type groups. All matrices, renderer bounds and 140 collider bounds unchanged; navigation SHA256 unchanged. Actual login/Home entry passed, all three buildings installed, damage/death multipliers remain functional, every decoration name matches its type group. Console zero errors; code and architecture checks passed; independent read-only review found no blocking issue. Temporary scripts removed with UnityCLI AssetDatabase delete after archiving.
