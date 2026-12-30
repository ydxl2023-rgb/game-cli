# Full Home partitioned navigation

The [current Home surface](../home-terrain/README.md) uses 192 × 192 one-unit cells with 32-cell partitions. The original measurements below cover the larger 1024 × 1024 layout.

## Historical full-map measurements

The user confirmed 1024 x 1204 was a typo: deliver **1024 x 1024 Unity units**, one-unit cells, complete terrain coverage, and partitioned search optimization. This supersedes the previous central-only navigation stage.

## Delivered behavior

- HomeGrid and HomeBakeProfile now cover X[-542,482], Z[-506,518]. All 1,048,576 cells were sampled against the current TerrainCollider and obstacle layer. 1,045,750 are walkable and 2,826 blocked. The previous 65,536 central cells match exactly in world-space walkability and height.
- HomeWorld constructs the same public PathfinderService with Partitioned and clusterSize=32. Joystick input still calls MoveAgent directly; no per-tick route request was introduced.
- PartitionedPathfinder builds static connected regions and crossing portals. Queries try a checked adjacent straight route first when no wall penalty applies; otherwise deterministic coarse A* selects regions, then batches of up to eight route regions with neighboring regions are refined and concatenated. Each returned step obeys the existing height, corner and dynamic occupancy rules. Segment failure uses full standard A* as a correctness fallback.
- Existing dynamic revision handling and GridCrowd reservations remain the lifecycle owners. Registered-agent validation closes a cross-partition door after movement begins, observes replanCount=1 and totalSearches=2, and reaches the alternate exit without traversing the blocker.
- GridClearance stops propagating distances once penalties become zero; disabled penalties allocate no full-size clearance work arrays. Its cost definition is unchanged.
- Editor accepts at most 1,048,576 cells. The million-cell preview uses one coarse partition-outline mesh, visible near detail chunks (maximum128), and at most four new detailed chunks per repaint. Terrain changes invalidate cached sampled geometry. Endpoint dragging reuses the preview search service; large maps use Partitioned, small maps retain Standard.

Reference mechanisms retained: existing AStarPathfinder detailed search and costs, DynamicGrid revisions, GridCrowd scheduling, GridBaker physical sampling, HomeWorld fixed-time movement and source camera. No new Battle/Render boundary or Unity NavMesh dependency. Development source drift check: current (559 files). External callers still use PathfinderService, not internal algorithm classes.

## Evidence

`runs/20261203-partitioned-navigation/` records:

- 1,806 independent Standard/Partitioned status comparisons, deterministic paths, exact returned costs, four/eight directions, height limits, disconnected regions, same-region detours, and dynamic door closure/reopening.
- 27,040 independent wall-clearance assertions against explicit obstacle/boundary distances.
- Existing dynamic, crowd, smoothing and direct movement regressions pass.
- Actual Login -> Home, one-unit full map, gate route, tower blocking, pointer-driven joystick with zero A* search delta, animation/turns/release/input replacement and exit/reentry pass.
- The actual Home runtime accepts an outer-region target (160.5,150.5), then reaches it after 2,416 accelerated fixed ticks. This proves the real Actor/navigation/renderer chain crosses the previous central boundary; it is not represented as real-time manual traversal or a mobile device measurement.
- Actual Scene view checks: far overview4096 vertices/8192 indices/one mesh; near22 detailed chunks, maximumfour added per repaint; height-change invalidation releases geometry and repeated endpoint queries reuse the same service.

## Measured tradeoffs

Actual Home Unity Editor: 100 seeded spawn-to-open-cell queries, all successful; average0.860ms, P951.578ms, maximum7.548ms. Bake plus validation was about4.47s in the Editor.

Synthetic1024 wall map, .NET Release, same machine,100 queries per case: Standard cross-wall average112.804ms/P95126.721ms, old Hierarchical27.037ms/P9531.156ms, Partitioned4.415ms/P955.784ms. Partitioned cost1670.161 versus Standard1663.675 (+0.39%). Straight unobstructed case0.084ms at equal cost. These scenarios do not establish an all-map speed guarantee.

Partitioned construction151.83ms and approximately40.23MB retained managed service memory in the standalone benchmark, versus Standard34.61MB. This excludes the shared input map and Unity assets. **The full map remains resident.** No streaming/unloading or asynchronous per-frame search budget is claimed. Worst-case dynamic fallback can still perform a full-grid search. Partitioned output is not guaranteed globally shortest. The existing bridge/pavilion navigation exclusions remain unchanged. No Player/mobile hardware performance certification was performed.
