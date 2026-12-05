# Independent legacy state acceptance

Directly compared XFightLogic.lua Start, InitStateMachine, OnLoadUpdate and Run. Legacy prepares unlocked actors before Load, registers Load/Ready/Fight/Dead/Reset/Over, waits for scene/interface/heroes/preload gates, and enters Fight through Run. Current base preserves that lifecycle skeleton; single-hero Home and synchronous prefab preparation remain product-specific simplifications, not full old battle migration.

LifecycleTests compiles actual PlayWorld and XActionStateMachine with interface-only Logic/Render stubs. 27 assertions passed: enum identities/registration, actor preparation order, every missing gate holding Load, Ready waiting for Run, Fight-only Advance, passive Dead/Reset/Over without disposal, separate close state and one completed notification, late-load cancellation, preparation/load/fight exceptions, Ready observer reentrant close, cancellation during PrepareActors, and cancellation inside OnLoadExit suppressing Ready.

Independent defect found and fixed by parent: Start previously continued into Load after PrepareActors synchronously closed the world. Added post-preparation closing/closed check; rerun passed.

No Unity operations or production edits by this acceptance task. Parent also guarded Ready entry against closing/closed state; the added OnLoadExit cancellation regression passed. Actual scene/prefab gate behavior and asynchronous Unity cancellation are parent integration coverage.

