
## 2026-12-07 Unified world startup — self-tested

World lifecycle entry points are Startup(WorldConfigure), Update and Shutdown. Removed PlayWorld Start/Close and display Load/Dispose entry points. WorldConfigure supplies fightId and fixed deltaTime. HomeSystem resolves Excel settings into HomeWorldConfigure; HomeWorld forwards it to display startup and creates HomeVirtualWorldConfigure after navigation/server hero data are ready. VirtualWorld constructor now only registers states. No new lifecycle mirror fields or compatibility wrappers.

Validation: 27 core + 42 Home logic tests; Unity configuration signature assertions and real Login/Home movement/animation, loading cancellation, failure cleanup, reentry all passed. Console zero errors; CodeVerify code/architecture zero errors. Generated VS projects include all three configuration files. Temporary Editor probe archived and removed. Updated tests for this lifecycle revision live in runs/20261207-world-startup/LogicTests; older runs are historical.
