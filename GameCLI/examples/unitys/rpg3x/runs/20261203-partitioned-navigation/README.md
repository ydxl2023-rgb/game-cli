# Partitioned navigation evidence

- `home-bake.json`: actual Unity full terrain bake; 1024 square, one-unit cells, previous central65536 cells unchanged.
- `RuntimeTests/`: same-source Release benchmarks; construction time, retained managed memory,100-query mean/P95/maximum and route costs. Synthetic cross-wall and unobstructed cases.
- `AcceptanceTests/` and `independent-acceptance.md`: independent query/step/cost/determinism and dynamic registered-agent replan validation, plus wall-clearance equivalence.
- `regression-*.txt`: pre-existing dynamic, crowd, smoothing and direct-movement regressions on the delivered source.
- `HomePartitionProbe.cs.txt`: archived temporary Unity Play Mode probe, not a production script. `unity-result.txt` ends PASS ALL. Outer Home traversal uses accelerated fixed ticks and is explicitly labeled in the log.
- `navigation-performance.json`:100 queries using Partitioned on the actual saved Home map in Unity Editor; not the synthetic .NET benchmark.
- `PartitionPreviewProbe.cs.txt`: archived Scene view callback probe. `editor-preview.json` measures actual cache geometry, budget, invalidation and service reuse.
- `code-report.json` and `architecture-report.json`: final shared GameCLI checks. One review note is the defined optional Terrain null check (returns false); no code errors are accepted.
- `final-compile.json` and `final-console.json`: final checks after temporary probes are removed from Assets.

All outputs are raw observations for their stated environments. The editor-only probes use reflection to inspect private state; runtime consumers continue to use the public facade. No new test code remains in the player or imported runtime assemblies. Git commit/push is not part of this task.
