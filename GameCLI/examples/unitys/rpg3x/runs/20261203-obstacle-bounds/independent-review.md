# Independent obstacle-bounds review

Scope: read-only source review of GridObstacleBounds, GridBaker, GridBakeSettings/Profile, PathfinderWindow and HomeTerrainSetup, plus the implementation probe text at repository-root runs/20261203-obstacle-bounds/GridObstacleBoundsProbe.cs.txt. No Unity commands or runtime tests were executed by this reviewer.

No blocking implementation defect identified within the declared layer-based contract.

- Ignore mask is evaluated before precise validation and ordinary bounds rasterization, so it wins over both modes.
- Ground/obstacle layers are required to be disjoint. Disabled/inactive, persistent asset, preview-scene and DontSaveInEditor objects are excluded. Colliders additionally exclude triggers.
- Ordinary renderers work without colliders. Their world AABB is rasterized locally rather than checked against every map cell. Maximum Y must strictly exceed local ground plus minimumObstacleHeight; geometry entirely above agentHeight is excluded. Equal threshold is intentionally walkable.
- Precise-layer renderers do not rasterize their AABB; they require an eligible non-trigger collider on themselves or descendants. Precise colliders use exact overlap queries and retry with a larger buffer if saturated, avoiding lost hits.
- Per-cell ground heights are used, so object height below terrain does not count toward the threshold. Agent-radius erosion follows rasterization.
- All new settings round-trip through profile save/load, explicit Open(profile), window settings signature, UI, and BakePreview. Home applies a 0.05 threshold and layer9 precision while preserving the ignore mask.
- The implementation probe covers renderer-only geometry, threshold equality/excess, buried/overhead cases, arch passage and pillar, missing precise collider rejection, ignore precedence and cancellation. Parent agent must run/retain actual Unity results.

Authoring limits requiring explicit understanding:

1. Precision is per GameObject layer, not a hierarchy override. A normal-layer parent or sibling Renderer with a broad AABB can still cover an otherwise precise doorway. All renderer components representing an open arch must use a precise layer (or be ignored), alongside their actual colliders. Actual Home doorway verification is required.
2. Filtering is by PhysicsScene, not Unity Scene handle. Ordinary additive scenes share the default physics scene and contribute eligible obstacles. Independent local physics scenes, assets and preview scenes are excluded. This matches GridBaker's existing PhysicsScene input, but callers needing isolation must supply an isolated physics scene or unload unrelated geometry.
3. AABB maximum edges exactly on a grid line include the touching adjacent cell conservatively. Ordinary bounds may close narrow passages by design; use precision where shape matters.
4. A precise renderer outside the scan region can still fail validation if it lacks a collider, because validation occurs before bounds clipping. This is a conservative authoring failure rather than silently unblocked geometry.
5. Ignore masks are per object layer. Ignoring a parent does not implicitly ignore children on other layers.

This review does not certify runtime/mobile rendering performance or multi-scene isolation beyond the stated PhysicsScene contract.
