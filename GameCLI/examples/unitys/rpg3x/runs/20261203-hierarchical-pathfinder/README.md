# Hierarchical pathfinding comparison

Implementation and validation record for the optional regional-corridor finder.

The fine-grid A* retains exact shortest-path behavior. A reusable workspace and precomputed valid edge masks avoid per-query full-grid initialization and repeated height/corner checks. Finder instances serialize searches; maps remain immutable, and returned paths own their result arrays.

The hierarchical variant divides the map into clusters and labels connected walkable regions within each cluster. Walls may split one cluster into several regions. Regional connectivity is built only from legal traversable boundary edges. A regional route plus adjacent regions defines a detailed-search corridor. The final route consists of valid neighboring grid cells, not straight-line shortcuts. It may be longer than the global optimum; it is not a time-sliced search, and dynamic graph updates are not implemented.

Unity comparisons use identical grid dimensions, obstacle generation, seed, 8 warmup and 200 measured queries. Check queryChecksum for identical inputs. preprocessingMilliseconds is reported separately from per-query timing. totalPathCost allows an aggregate quality comparison, while the standalone test checks individual paths and stretch. Unity allocation-counter unavailability must not be interpreted as zero allocations.

## Actual results

Unity 2022.3.62f2 Editor / i7-11700F, 500x500, 200 searches, queryChecksum=-580384513076092758:

| Implementation | Mean ms | P95 ms | Max ms | Construction ms | Total path cost |
|---|---:|---:|---:|---:|---:|
|Original baseline (previous task)|14.756|56.091|75.234|not measured|not recorded|
|Cached Standard|10.891|45.600|65.170|68.310|61026.850|
|Hierarchical final|4.134|11.443|18.630|106.912|67022.114|

All queries succeeded. Compared with cached Standard, final mean speedup is2.63x, and total path cost increased9.82%. The first hierarchical run measured3.542ms; both reports are retained to show timing variation instead of selecting only the faster result. The final run includes immutable-result sharing to avoid duplicate path-array allocations. Max18.63ms still exceeds a60Hz frame budget. The two-request-per-frame limit does not preempt an individual request.

3012 original checks passed. 3000 random hierarchy queries matched reachability, and every successful route passed step validation; maximum observed stretch1.56877 in the random cases. Workspace tests cover generation rollover, failed-query recovery, immutable results and100 parallel callers serialized by the finder. Hierarchical PlayMode patrol also completed a route while31 agents remained moving.

Code verification: one OX020 review is intentional optional-region handling (`regions == null` means unrestricted full-map search); no code errors. Architecture check covers only package source scope. Independent review found no blocking correctness issue. Coarse `visitedCount` includes regions as well as fine cells. No runtime damage, dynamic avoidance or frame-budgeted asynchronous search was added.
