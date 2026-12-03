# Independent source and execution review

Reviewed GridClearance, AStarPathfinder, HierarchicalPathfinder, GridPathSmoother, GridCrowd and GridAIAgent on 2026-12-03.

Accepted within the documented conservative model. Independently reran ClearanceTests (wall preference, narrow passage, zero-cost compatibility, 100 weighted Dijkstra cases) and SmoothingTests (flat shortcuts, dynamic corner rejection, height and four-way restrictions, crowd separation/determinism and search fairness): both exit 0.

Nonnegative per-entry penalties preserve the base heuristic lower bound. Static walls and exterior boundaries seed the clearance field. No walkable cell is removed, preserving narrow passage reachability. Hierarchical searches retain their existing approximate corridor semantics.

Shortcuts require every cell in their bounding rectangle to be clear, at identical height and free of configured wall penalties. This is more conservative than swept-disc line testing; near-wall and sloped sections retain original grid steps. The entire rectangle is reserved until the endpoint, preventing crossing reservations and obstacle insertion over in-flight segments. Four-way maps reject non-axis shortcuts. The original route remains available for future obstacle revalidation.

Limits: no slope smoothing, no configurable physical radius, no exact swept-disc optimization. Static shortcut safety up to half-cell radius must not be confused with crowd separation: keep the existing tested diameter 0.7-cell contract. Larger reservations can reduce throughput in dense traffic. Direct writes to DynamicGrid still bypass active reservation protection; use TrySetObstacle.
