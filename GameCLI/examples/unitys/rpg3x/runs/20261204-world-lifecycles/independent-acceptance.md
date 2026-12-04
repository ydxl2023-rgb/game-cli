# Independent composition lifecycle acceptance

Actual PlayWorld.cs and XActionStateMachine.cs compiled in the standalone PlayTests project; child-world interfaces are test doubles to isolate composition.

28 assertions pass: legacy state registration/values, preparation before Load, both readiness gates independently block Ready, explicit Run, both child worlds start, gameplay exit pauses both, non-running gameplay states do not advance, close idempotence and async wait, cancellation before/after Load, reentrant ready cancellation, preparation/load/update failures, and partial child Run failure rollback.

Found and returned a defect: renderer Run failure after logic Run left logic Running because state-entry failure removes Fight before Close can run ExitFight. Implementation added entry rollback; regression now passes.

Source review: HomeRenderWorld owns scene/widget/actor-view load, validates model+Animator before Ready, drains pending scene load before unload, and only unloads its own accepted load. HomeWorld retains frame subscription through final despawn, disposes logic before render and waits render.closed to complete its own close. No new source-review blocker found.

Unity execution is performed by the integration agent, not this independent test run. Player/mobile behavior not covered here.
