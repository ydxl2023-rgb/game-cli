# Independent runtime acceptance

Date: 2026-12-03

Run `dotnet run --project Acceptance.csproj`. Runtime is compiled as a separate assembly; acceptance uses public contracts only. Current result: PASS (results.txt).

Coverage: 8 fixed edge values including raw +/-1, +/-3, Int64 extrema; 10,000 seeded random raw decimal roundtrips; wait boundary and zero advance; terminal latch/reset; independent instances; post-create source mutation isolation; negative/wrong-type duration validation; unreachable/cyclic graph rejection; missing JSON fields; public TryCreate reactive high-priority preemption; repeated Stop; throwing Exit stops execution with exactly-once cleanup.

Found and returned to implementation: original decimal formatter lost raw units for +/-1 and +/-3; initial validation accepted negative and Boolean Wait durations. All reproduced failures passed after fixes.

Reactive test logic reuses developer's scenario but creates through public Service validation and a separate assembly, unlike the original direct internal-executor test. This is an integration recheck, not a wholly independent reactive test design.

Not covered by this report: Unity editor UI, group command orchestration, performance, player build or platform determinism. Root owns Unity and group integration checks.

## Extended coverage

Release rerun additionally passed: group-domain publisher drives three independent actor-domain consumers; unchanged commands preserve revision; member removal explicitly revokes command and stops its tree; a second group remains isolated. These are test bindings exercising library extensibility, not proof of product Battle group orchestration. Stop and Reset with throwing Exit both preserve Error and do not repeat cleanup.

Minimal steady-state action benchmark (.NET 9 Release, no Unity, 100 warmup frames + 1000 measured frames): 100 instances mean 0.009785 ms/frame; 1000 instances mean 0.057119 ms/frame. Allocations 40 bytes total per measurement including Stopwatch allocation. One Running leaf per tree and dictionary command consumption; excludes creation, JSON, snapshots, pathfinding, editor, and game simulation. This is a lower-complexity scheduler baseline, not a complex-combat capacity claim.

## Final registry regressions

Eleven further checks pass: valid registration, deep copy at registration, detached catalog, unknown leaf rejection, domain mismatch, missing required parameter, unexpected parameter, simultaneous literal/key, incompatible blackboard type, absent JSON domain and absent node kind. Full Release rerun remains Failures=0. Latest scheduler sample timings in results.txt are 0.006473 ms (100 instances) / 0.054796 ms (1000 instances); timing variation from prior run is expected.
