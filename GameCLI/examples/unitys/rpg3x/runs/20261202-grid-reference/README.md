# Grid Graph reference implementation

Reference: https://github.com/NarDevGH/Unity-AstarPathfindingProject/tree/master
Read GridGenerator.cs, GridGeneratorEditor.cs, GridNode connection routines and README. Core/AstarPath.cs identifies version 4.2.17. README declares Asset Store Free/Commercial licensing. No upstream source or assets were added to the product package.

Implemented independently in com.oathx.pathfinder:
- Persistent editor-only scan profiles, validated before application.
- Optional cardinal erosion passes after agent-radius clearance, with per-pass snapshots and cancellation.
- Grouped scan controls and separate loaded-map dimensions.
- Scene position handles for bounds and path endpoints; endpoint undo recalculates without discarding the map.
- Full-resolution cached line mesh, with native resource cleanup and compact asset Inspector.

Validation:
- Existing standard fixed A* suite rerun: 400 random maps compared with Dijkstra, 3012 checks passed.
- editor-results.json: actual Unity TerrainCollider, obstacle, erosion, cancellation, profile serialization, terrain holes, slopes, height edges and asset round-trip checks passed. Level0 mesh has four vertices/eight indices for each of its 250000 cells; disposal and endpoint/settings undo checks passed.
- code-report.json and architecture-report.json: zero issues for the package source scope. The architecture checker is not a whole-product certification.
- Final compile completed after temporary probe removal; console-final.json records the final error query.

EditorProbe.cs is the reproducible probe retained outside Assets. Initial attempts to create an additive test scene were rejected because the user had an unsaved Untitled scene; final probe uses a disposable preview scene and does not save or replace the user's scene. The obstacle fixture is smaller than one cell to avoid tangent collider contact obscuring the erosion-ring assertion.

Native input returned access denied, so manual mouse dragging and final Scene-view visual appearance were not verified. The Unity tests verify handler state transitions and full mesh contents, not visual acceptance. Existing Level0 asset and terrain were not rewritten. No commit or push.

Scope remains axis-aligned single-layer square grids, not full upstream parity (no rotated/hex/layered grids, dynamic partial updates, or RVO).
