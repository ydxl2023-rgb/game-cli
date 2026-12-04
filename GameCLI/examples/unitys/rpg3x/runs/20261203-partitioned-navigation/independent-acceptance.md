# Independent partition navigation acceptance

PASS on the current runtime source using .NET Release (no Unity control).

- 1,806 Standard/Partitioned query status comparisons: 60 seeded random maps, four/eight directions, blocked endpoints, disconnected islands and height discontinuities; explicit same-region route that must leave its partition; dynamic dual-door alternate route, complete closure and reopening; 1024-square opposite corners.
- Every successful returned route checked for endpoints, adjacent steps, allowed height, all four corner-cut restrictions, exact sum of movement and wall-entry costs, and deterministic repeated output.
- Manual MoveAgent crosses partition boundaries with no increment in totalSearches.
- 27,040 independent per-cell clearance assertions compare optimized GridClearance against explicit minimum Chebyshev distance to every obstacle and the exterior boundary; preferred distances 0/1/2/5, weights 0/2.

Reproduce: `dotnet run --project AcceptanceTests/Acceptance.csproj -c Release` from this directory. Runtime sources compile directly into the test assembly so internal legality/cost helpers can be inspected. Does not claim an external-public-assembly API visibility test.

Limits: this suite verifies query correctness and direct movement. It does not by itself verify a registered crowd actor's dynamic path invalidation/replanning lifecycle, Unity bake/rendering behavior, mobile performance, streamed map residency, or global shortest path optimality. Parent agent controls Unity integration and runtime agent supplies separate performance/crowd evidence.

## Latest implementation and registered crowd follow-up

Re-ran all tests against the latest coarse A*, eight-region batches and direct-line fast path: PASS. Returned path costs still match an independent per-edge sum including penalties; segment concatenation suppresses duplicate joins and sums each segment's entry costs, so no join charge is duplicated.

Added a registered crowd lifecycle case: start (4,20), goal (58,20), a partition boundary wall at X=32 with portals Z=20/44. Begin movement, then close the initially chosen portal while the agent is away. The service invalidates the existing route, replans through Z=44, never enters the blocked portal, and reaches the destination. Observed `totalSearches=2`, `replanCount=1`, initial searches=1. Remove the obstacle and route back to the start: PASS. This case uses one registered actor, so it proves no traversal into the dynamic blocker but does not constitute a multi-actor overlap stress test.
