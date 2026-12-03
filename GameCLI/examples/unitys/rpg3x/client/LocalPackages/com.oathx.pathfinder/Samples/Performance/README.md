# Pathfinder performance sample

Open `Scenes/PathfinderPerformance.unity` and press Play. The scene is stored inside the writable local package; `Tools > Oathx > Pathfinder > Create Performance Scene` can generate it if absent. The generator does not overwrite existing scenes.

Select `Pathfinder Performance` before Play to configure gridWidth/gridHeight (16–500), agentCount (1–512), searchesPerFrame (1–32), sampleCount and seed. Defaults: 128x128, 32 agents, 2 queries/frame, 200 samples, seed731.

Phase 1 executes 8 warmup queries followed by seeded independent random start/goal queries, recording synchronous FindPath time only. Phase 2 starts autonomous agent patrol. These are distinct tests; the reported benchmark is not a simultaneous moving-agent or frame-rate benchmark. Initialization, target selection, SetPath validation, movement, rendering and report serialization are outside timing. The frame budget limits the number of requests, not individual query duration. Benchmarking continues when the application loses focus and restores the prior background setting on exit.

Dark ground, gray fences with gaps, cyan agents. Obstacles are merged visually into continuous runs without changing grid occupancy. GridAIAgent stores pure fixed-point positions, validates paths and moves through every waypoint. With Dynamic Avoidance enabled (default), GridCrowd uses 1/30-second fixed steps, at most four steps per rendered frame, sharing the frame query budget. Red obstacles alternately block a future route cell and disappear every 90 ticks. With the option disabled, the legacy independent followers may overlap.

Report: `Application.persistentDataPath/pathfinder-performance.json`. Records mean/p50/p95/max milliseconds, success/failure counts, total expanded cells and environment. Allocation-counter support is calibrated using a known allocation. If unsupported, allocationSupported=false and allocatedBytes=-1, not zero allocation. Use Unity Profiler for allocation inspection in that environment.

## Measured baseline (2026-12-03)

Unity2022.3.62f2 Editor, Intel i7-11700F, seed731, 8warmup+200measured queries, 2queries/frame:

| Grid | Mean ms | P50 ms | P95 ms | Max ms | Expanded cells total | Success |
|---|---:|---:|---:|---:|---:|---:|
|128x128|0.715|0.216|2.683|4.730|150977|200/200|
|500x500|14.756|7.477|56.091|75.234|2885021|200/200|

Both runs used the generated fence map, not Level0 terrain. Timings are machine/editor-specific; they are not throughput guarantees for production or mobile. The 500x500 case shows long searches can exceed a frame budget. These original measurements predate workspace reuse and hierarchical search; current searches reuse working arrays. Incremental time-sliced search remains unimplemented. Unity allocation counter was unavailable on this host.

Evidence: product `runs/20261203-pathfinder-performance/` contains original reports, agent movement tests, patrol verification, source checks and screenshot. No runtime Battle integration or damage logic was added.

## Updated search modes

Search Mode now selects Standard (optimal cached A*) or Hierarchical (default, regional corridor). Earlier measurements above are the original allocation-heavy baseline. See `runs/20261203-hierarchical-pathfinder` for paired updated results. Reports include algorithm, preprocessingMilliseconds, queryChecksum and totalPathCost. Query time excludes one-time precomputation; same-instance calls are serialized. `visitedCells` is a legacy report field: for Hierarchical it sums coarse region expansions and fine cell expansions. The hierarchical mode may trade longer paths for lower latency; it is not time-sliced. Dynamic avoidance is coordinated separately by GridCrowd.

## Dynamic run

After the static query phase, 600 fixed ticks produce `Application.persistentDataPath/pathfinder-dynamic.json`: obstacle changes, search/replan/wait counts, completed destinations, sampled overlaps, blocked occupancy and Crowd.Update mean/P95/max milliseconds. Replans include congestion sidesteps as well as invalid paths. Collision checks run outside timing with agent diameter0.7 cells; the results are tick samples, backed by conservative segment reservations, not a general continuous collision engine.

The timing excludes target selection, obstacle placement, collision validation, rendering and report writing. This sample uses safe obstacle placement through GridCrowd.TrySetObstacle; direct layer insertion could cover an in-flight segment. Local reservations prevent crossing but do not guarantee freedom from deadlock in all crowds. Repeated runs with identical fixed inputs are deterministic; a rendered-frame request budget means different rendering schedules can change when queries execute.

## Wall preference and smoothing

The Inspector now exposes Wall Clearance Cells (default2), Wall Penalty (default2) and Smooth Paths (defaulttrue). Set clearance/penalty to0 and disable smoothing for the earlier behavior. Library constructors remain opt-in for compatibility. Reports record these settings; totalPathCost includes wall penalties when enabled, so compare geometry separately.

Smoothing tests at most eight original waypoints and reserves the complete flat, clear bounding rectangle. Obstacles, terrain height changes and nonzero clearance penalties prevent shortcuts; four-way maps only merge axis-aligned sections. Occupied long segments fall back to shorter sections. This is conservative straight-segment simplification, not curved motion. `skippedWaypoints` reports actual intermediate grid points removed from accepted movement segments.

Use radius0.35 cells for the existing crowd sample. Smoothing checks and larger reservations add work and can increase congestion; this feature improves route shape, not guaranteed throughput. Updated evidence is in product runs/20261203-path-smoothing.

## Unified public entry

The sample now uses only PathfinderService for queries, obstacle changes, movement updates and immutable agent-state snapshots. Internal algorithms and followers are no longer publicly accessible. Dynamic Avoidance selects the service avoidance option; disabling it retains independent follower behavior for comparison. Each service owns its configuration at creation; later edits to the options object do not change it. Historical benchmark source harnesses that compile runtime sources into the same test assembly remain implementation tests, not public usage examples.
