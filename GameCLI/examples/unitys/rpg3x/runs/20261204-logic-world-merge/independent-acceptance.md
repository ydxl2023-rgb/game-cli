# Independent merge acceptance

69 assertions pass using actual LogicWorld, HomeLogicWorld, factory, actor and package source in a standalone net9 executable with no Unity dependency (27 core + 42 Home/replay checks).

Coverage: factory duplicate registration and live-unregister prohibition; actor uniqueness, lookup, stable roster and symmetric relations including camp changes; queued input gaps, duplicates, unknown IDs, old frames and roster boundary guards; destruction and shutdown exactly once; throwing input and factory cleanup still drains all actors; actor callback mutation/shutdown/recursive stepping rejected; Home Startup/Ready/Run/Pause/Shutdown; manual motion without A*, release and input replacement stopping, fixed-dt rejection, deterministic replay, contiguous frames and immutable frame copy.

Initial compile warning about redundant Home RequireRunning was returned to integration and removed. No behavioral defect found by these tests. Unity/Player/mobile verification is not claimed by this independent .NET run. Run `dotnet run --project Tests/Tests.csproj` from this directory; raw evidence is independent-tests.txt.
