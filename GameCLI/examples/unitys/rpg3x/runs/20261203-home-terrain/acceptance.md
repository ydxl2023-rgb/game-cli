# Independent static acceptance

Status: PASS within read-only static scope. Unity runtime, UI interaction and screenshots are owned by the implementing agent and must be reported separately.

- Reviewed HomeTerrainSetup.cs, Home.unity, archived HomeBeforeTerrain.unity, HomeGrid.asset, HomeBakeProfile.asset, layout.json and source scene-layout.json.
- Compared serialized prefab transform overrides independently: 205 original instances, 202 retained; all retained X/Z positions, rotations and scales unchanged. Reported common Y offset is -0.1613922, maximum position residual 2.1e-7.
- Three old Terrain-category instances removed; source FBX assets retained. Attached roofs, chimney and ropes keep original relative placement instead of dropping independently to ground.
- Terrain origin (-158,0,-122), size (256,32,256), horizontal center (-30,6); authored heightmap 129 and all-zero flat height initialization.
- Grid serialized size 256x256, fixed-point cellSize 4294967296 (=1), 65536 cells, 62710 walkable and 2826 blocked. Ground layer 8 and obstacle layer 9 are disjoint in profile. Scan originY=-8 is the volume lower bound; runtime height values are absolute world Y.
- Authoring validates spawn registration, four surrounding destinations and flat walkable elevations before replacing navigation asset. Prior scene is archived and dirty-scene/Play Mode guards prevent accidental scene replacement.
- Source HomeAssetsSetup now routes Terrain navigation to the new bake method rather than rebuilding the old 0.5-unit source-triangle grid.

No blocking static defects found. Bounds-based building footprints intentionally exclude interiors (including pavilion); the preserved raised bridge is a decorative obstacle, not a traversable bridge. This differs from the original navigation and must remain an explicit delivery limitation. Mesh obstacle collision and 1-unit discretization require runtime doorway and movement checks; static comparison alone cannot prove them. Terrain visual material, render efficiency and mobile performance are not certified by this review.
