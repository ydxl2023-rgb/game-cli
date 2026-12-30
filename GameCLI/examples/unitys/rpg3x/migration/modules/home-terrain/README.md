# Home Unity Terrain

## Current town bounds · 2026-12-30

HomeTerrain, HomeGrid and HomeBakeProfile cover 192 × 192 world units. X runs from −126 to 66 and Z from −90 to 102 with exclusive upper edges. The grid starts at Y = −8, the surface stays at Y = 0, and the scan center is (−30, 8, 6). One unit per cell and 32-cell partitions give 6 × 6 partitions. These bounds include the west raid origin at X = −98, the market approach and the outer NPC routes. The physical extent also keeps the gate and lumber paths editable.

Use the Home terrain and its profile for future bakes. The Editor's original 1024 expansion command belongs to the older layout. It changes the surface extent and would stretch the paths. Keep the current terrain asset and resample its three weights in world space if resizing. For control index i use the normalized coordinate i / (resolution − 1) on each axis, matching the project's URP terrain pass. The flat surface uses 33 height samples per side, a 512 control texture and a 256 base map. The original Unity asset references, weather material, layer masks and blocker thresholds are unchanged.

HomeCamera follows the same view angles and distance. Off the playable surface it can draw four grass strips with the Home material, eight triangles in all, without adding grid cells, scene colliders or an extra terrain. The strips are submitted only when a projected corner crosses the terrain boundary. Existing saves keep all valid world points. Monsters, recovering heroes and drops outside the resized grid move to its nearest edge before Home starts. Level maps use their own camera and grid.

### Evidence

Use the local run folder `runs/20261230-home-terrain-crop/`. The temporary authoring and test scripts were removed from Assets after verification.

- `authoring.txt` and `crop.txt` record the first bake and a second bake after reopening the scene. All 36,864 cell centers, heights and walkability values agree with the original subset. All 2,995 blocked cells, 485 other transforms and 14 distinct configured spawn routes were retained. Only the terrain origin changed in the scene file.
- `comparison.txt` compares the saved assets and the two fixed-camera samples. Terrain and grid assets shrank from 41,288,903 to 2,074,499 bytes. Both 60-frame noon samples averaged 334 batches and 336 draw calls with simulation paused. This measures the visible scene, not combat performance.
- `play-after-20261230-115113-335/verify.txt` records the 1080 × 1920 Play test, synthetic legacy positions, center, forest, gate, north and four outer corners. Viewport rays were checked against the terrain or the visual margin. Day and night captures were compared at the join. The before and after database hashes match.
- `crowd-after.txt` records the 16-agent Home replay. Its hash matches `crowd-before.txt`. Scene loading uses the existing Home world lifecycle and the installed PathfinderService. The development sample has no matching terrain conversion tool. No shared package or chapter changes were required.

## Earlier terrain work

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
