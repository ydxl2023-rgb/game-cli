
## 2026-12-07 World base classes — self-tested

Renamed LogicWorld/HomeLogicWorld to VirtualWorld/HomeVirtualWorld and RenderWorld/HomeRenderWorld to DisplayWorld/HomeDisplayWorld. Removed world interfaces. PlayWorld owns VirtualWorld and DisplayWorld handles. All three bases directly inherit XActionStateMachine. VirtualWorld now reads lifecycle from that state machine while retaining f64 simulation updates, factory/actor ownership and ordered frames. Added Oathx.Core reference to Battle for its non-MonoBehaviour state machine; noEngineReferences remains true. DisplayWorld shares lifecycle registration, run/pause and failure/closed notifications; Home overrides presentation operations and owns scene resources. No interface adapters or mirrored lifecycle flags added.

Reference: existing XActionStateMachine AddState/SetState/GetCurrentState; existing Home loading/disposal sequence retained. AssetDatabase moves preserved script GUIDs. Source drift: current, 559 files.

Validation: 27 core + 42 Home simulation checks pass; Unity checks direct base types and completes real Login/Home, joystick motion/animation, loading cancellation, failure cleanup and reentry (PASS ALL). Console zero errors. CodeVerify code/architecture zero errors. Evidence and adapted repeatable pure logic tests are in runs/20261207-world-bases. Temporary Editor probe removed. Earlier historical test projects retain old class paths and should not be used for the current revision.
