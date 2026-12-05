# Independent manual-input acceptance

Ran `dotnet run --project Input.csproj`: 16 assertions passed. Tests compile actual Battle, Maths, Behavior and Expression sources without stubs.

Covered persistent direction across repeated reads/updates; XZ projection; mutually exclusive direction/destination/stop; destination and stop consumed once; Reset; repeated Dispose; rejected writes and Update after disposal. Zero direction intentionally retains direct-control ownership and is not a destination request.

Read-only HomeWorld review confirms manual directional input no longer constructs A* destinations. Step passes the direction to MoveAgent, then submits accepted navigation position as Battle displacement. MoveAgent cancels the existing route first, so the subsequent navigation.Update does not allocate another route movement budget to that directly controlled actor. No blocking issue found in the input lifecycle portion.

Scope: no Unity operation performed by this reviewer. This report does not certify joystick feel, collision safety, multi-agent swept trajectories, or non-center direct-to-path transitions; the pathfinder implementation owner and integration tests cover those separately. Production files were not modified.
