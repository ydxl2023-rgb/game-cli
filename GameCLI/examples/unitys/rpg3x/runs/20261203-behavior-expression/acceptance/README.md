# Independent expression acceptance

Public API checks compile runtime sources into a separate Runtime assembly, with no Unity references. Run `dotnet run --project Acceptance.csproj -c Release`.

All 25 assertions passed; raw output is results.txt. Covers exact fixed literals including raw 1 and signed minimum, checked arithmetic overflow, division/modulo zero, boolean short circuit, cache identity, Query versus Command permission, isolated contexts, expression result to fixed blackboard, command rejection in conditions without side effects, unknown method/variable and wrong condition type rejection before execution, command once per activation and Reset reactivation.

Found during implementation: multiplication overflow initially wrapped; reported to implementers and fixed. Temporary ExpressionException constructor rename compilation regression also reported and fixed. No implementation source was changed by this acceptance agent.

Not covered: Unity Editor UI, Player/IL2CPP, cross-platform determinism, performance, arbitrary custom callback safety. Parent owns Unity integration checks.

Extended acceptance: 36 assertions pass. Added non-executing Inspect with throwing Query/Command callbacks, invalid dead-branch type rejection, nested boolean inference, immutable catalog parameter views and unregister updates, cached Evaluate permission recheck after method replacement, abs(min)/division overflow, and ReactiveSelector expression guard preemption with exactly one Exit.
