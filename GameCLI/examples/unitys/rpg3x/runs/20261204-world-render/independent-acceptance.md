# Independent World boundary acceptance

2026-12-04. Reviewer did not modify production code or control Unity.

`dotnet run --project LogicTests/LogicTests.csproj -c Release` passed 28 checks. Actual HomeWorld, Battle, Pathfinder, Maths, Behavior and Expression sources compile together without Unity assemblies.

Covered: pre-start and duplicate-start rejection; initial ticks 0/1; contiguous output through destruction; direct movement with zero path searches; stopping at the current position; invalid fixed delta leaves tick/position untouched; click request acceptance; replacing input stops prior navigation; dispose emits Despawn once; stepping disposed world rejected; repeated input sequences reproduce movement command stream; FightFrame copies source command arrays.

Static review: HomeWorld holds no Unity/Render references; HomeSceneHost binds frameProduced to renderer and owns input/resource/camera lifetime. Rendering owns interpolation, rotation, animator access and model destruction. The initial Pose snaps and later Pose samples preserve previous/current positions. Locomotion changes a parameter, not repeated Animator.Play calls. Renderer verifies fight identity and contiguous ticks before consuming commands.

Scope limits: no independent Unity render execution here (parent performed actual Home integration). Replay comparison covers operation, actor ID and X/Z values; not exhaustive all animation or 3D payload combinations. Runtime is still publicly accessible for diagnostics; callers must retain World as its sole stepping owner. Frame delivery is synchronous; a throwing subscriber is propagated to the scene host's shutdown path, not an asynchronous queue or rollback mechanism. No blocking defects found in the requested local Home slice.
