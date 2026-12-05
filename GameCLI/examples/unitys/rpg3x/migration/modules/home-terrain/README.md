# Home Unity Terrain

Navigation follow-up: the user has now authorized full terrain navigation. HomeGrid/HomeBakeProfile cover1024 x1024 at one-unit cells and Home uses Partitioned search. The central-only stage below is historical. See `../partitioned-navigation/README.md` for current behavior and validation.

Latest change (2026-12-03): the user requested terrain expansion only. HomeTerrain is now **1024 x 1024**, origin **(-542, 0, -506)**, with the same center (-30, 6), height range 32 and 129 x 129 flat heightmap. Buildings and central **256 x 256 one-unit navigation grid are unchanged**. The user-created comparison Terrain (`Assets/New Terrain 1.asset`) remains in the scene but is inactive to avoid overlapping ground. Evidence: `runs/20261203-home-terrain-expand/resize.json`. The following section records the initial 256-unit conversion.

User decision (2026-12-03): use Unity world units consistently, a 256 x 256 flat Terrain, and one Unity unit per pathfinding cell. Fixed-point Battle coordinates retain their numeric type; conversion to presentation uses the same unit scale.

Home keeps its scene GUID and configured Login entry. Terrain origin is (-158, 0, -122), horizontal size 256 x 256, center (-30, 6). The retained layout bounds center is approximately (-29.68, 20.84), placing it slightly north of the terrain center without changing any model X/Z coordinate, rotation, or scale.

All 202 non-terrain instances remain: 15 buildings, 100 vegetation models, and 87 props. A common Y offset of -0.1613922 places the original ground baseline at zero. Roof attachments, chimney, well parts, ropes, bridge supports, and original partial burial retain their relative heights. Only the three original Terrain-category scene instances were removed; FBX source assets remain unchanged.

The Terrain uses a 129 x 129 zero heightmap, one 512 x 512 splatmap, one original DEMO grass texture, URP Terrain/Lit, and instanced rendering. No new bitmap artwork was generated. Geometry and texture units are independent of navigation resolution.

Navigation is baked from TerrainCollider and scene obstacles using the existing `GridBaker.Bake`, then saved to the existing HomeGrid asset, preserving runtime references. HomeGround and HomeObstacle are layers 8 and 9. `HomeBakeProfile.asset` records the 256 x 256 scan, one-unit cells, radius 0.3, clearance 1.8, and separated layer masks. The scan volume starts at Y=-8; cell elevations are absolute Y=0, not relative to that scan origin.

Use **Rpg3x > Home > Rebuild Navigation** after saving deliberate scene obstacle edits. Terrain conversion is one-shot and refuses an existing Terrain. The old Blender scene builder refuses to replace Terrain Home, and HomeAssetsSetup delegates navigation to the new profile instead of restoring its old 0.5-unit source rasterization.

Reference mechanism: `Rpg3xMainSceneBuilder` retains FBX instances and materials; `Rpg3xHomeSetup`/`HomeCamera` retain source projection; the established package `GridBaker`/`GridBakeProfile` provide physics sampling; `HomeWorld` continues loading its serialized grid and the configured hero/spawn. No replacement scene-loading or runtime movement system was introduced. Development reference drift check returned current, 559 files.

The original scene geometry is archived at `Assets/Scenes/Archive/HomeBeforeTerrain.unity`, excluded from Build Settings. It shares original asset references, so it is a layout archive rather than a self-contained old runtime snapshot. The original disk scene and old grid bytes are also archived under the run directory.

Known geometry/navigation limits: the bridge remains an elevated decorative obstacle rather than a traversable multilevel bridge; solid building footprint proxies also exclude the pavilion interior. The arch uses mesh collision and its ground passage is verified. Grass, coins, fire, scattered ground planks, and ropes do not create navigation barriers. This is still one-unit grid collision, not continuous capsule collision.

Evidence: `runs/20261203-home-terrain/`. Login, Terrain/grid dimensions, flatness, gateway, tower blocking, joystick direct movement (zero search delta), turn continuity, release, input switching, exit/reentry, and final compile/Console checks passed. All 100 seeded spawn-to-open-cell searches succeeded (Editor average 0.348 ms, P95 0.634 ms, maximum 3.256 ms). This is a specific map sample, not mobile GPU or concurrent crowd certification. Player/mobile testing remains outside this scene slice.
