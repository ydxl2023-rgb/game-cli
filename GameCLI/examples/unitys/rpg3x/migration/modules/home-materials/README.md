# Home scene material optimization

## Scope and references

User requested removal of `pit_building-60019-f02c3e38ee4df66b0154` and the gold around the well. Removed that pit (including its NavigationFootprint child) and coin_1001, coin_1051, coin_1090, coin_1151, coin_1184, coin_1185, coin_1191. Original FBX source assets remain available; scene instances are removed.

`Rpg3xMainSceneBuilder.CreateMaterials` defines the original solid URP Lit surfaces. Audit found 17 materials with identical shading settings and no textures. `HomeTerrainSetup.BakeNavigation` remains the navigation bake mechanism. `BuildingShape.SetHealth` remains the per-renderer damage multiplier mechanism. Development source baseline: current, 559 files.

## Asset changes

- Preserve each remaining scene object and its transform; substitute a generated mesh and shared URP Lit material through Unity Editor APIs and prefab overrides.
- Map each original submesh to a point-filtered 32x1 RGBA32 palette texel; duplicate vertices only across material boundaries and merge triangle lists into one submesh.
- Preserve source positions, normals, tangents, UV2, winding, bounds, object ownership and existing colliders. Original FBX files are not rewritten.
- `Assets/Models/Miniwow/Optimized` contains 194 derived meshes, HomePalette.asset and HomeShared.mat.
- No runtime mesh combining, atlas generation, custom shader, or additional runtime component. Terrain, characters, effects and UI materials are outside this change.
- Per-building damage uses the existing white BaseColor multiplier over the palette. Buildings remain separate for targeting, damage, culling and destruction.

## Evidence

`runs/20261210-home-materials` contains the original audit, authoring report, before/after images, navigation diff and runtime validation.

- Models: 202 -> 194 after deleting eight objects.
- Slots: 378 originally; 368 on the retained models -> 194 after merging (47.3% reduction for retained geometry).
- Materials: 17 -> 1. Retained triangles: 224966 -> 224966; all 194 bounds errors are zero.
- Top 1080x1000 comparison region excludes deleted coins; maximum channel difference 1/255, mean difference 0.0995/255. The palette has ordinary 8-bit color quantization.
- Navigation remains 1024x1024 at 1 Unity unit per cell. 69 formerly blocked cells become walkable, no new blocked cells, heights unchanged; spawn-to-four-corners bake validation passed.
- Actual login and Home entry passed; three attackable buildings installed; damage/death/restoration multipliers verified without changing the shared material. This tests presentation compatibility, not a new complete combat test.
- Independent read-only review found no blocking scene/material defect. One-shot authoring and test scripts are archived outside Assets to avoid exposing a non-idempotent menu.

Material-slot reduction is not an equivalent FPS improvement. Editor draw statistics, when recorded, include the UI and other scene rendering and are not GPU timings. No mobile/Player performance claim is made.

## Runtime batch comparison

With the Home simulation/display paused, the same 194 models were switched transiently between original mesh/material slots and optimized meshes in Play Mode. After 30 frames per variant: batches/drawCalls 753 -> 434 (42.4% reduction), setPassCalls 32 -> 32, triangles 305524 -> 305524. The final variant was restored to optimized assets; Play Mode stopped without scene saves. Final screenshot has no missing/compiling material placeholder. Console returned zero errors. Initial authoring request rejected a dirty scene; the scene was saved explicitly before the successful run.
