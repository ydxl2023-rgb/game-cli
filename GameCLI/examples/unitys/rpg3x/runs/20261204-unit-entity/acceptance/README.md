# UnitEntity acceptance — 2026-12-04

Run from this directory with `dotnet run --project Acceptance.csproj`.

Result: prior HeroEntity regression **37 assertions**, new UnitEntity acceptance **2113 assertions**, all passed. See `results.txt`.

The harness compiles the actual current Hero/UnitEntity, generated configuration classes, and **actual Entity XNumerical.cs** (including Property and EncryValue). It loads the actual exported Config.bytes JSON. Only XEntity lifecycle shell and UnityEngine.Debug.Log are host stubs. This is not a Unity scene/runtime test; Unity acceptance is performed independently by the main task.

Coverage:
- Exact UnitEntity/XEntity/HeroEntity inheritance.
- All 52 defined properties across all 5 playable heroes at initialization, SetLevel, AddExperience and Restore.
- Derived attack/defense/maximum health/mana/recovery from exported constants; filled HP/MP; fractional speed and default reserved attributes.
- Isolated Property and CopyAttrs snapshots, complete persistence roundtrip, unchanged exported template objects.
- Invalid level restore, missing derived constant, scaled integer overflow: unchanged progression and all numerical attributes after rejection.
- Real Property encoded integer semantics versus decoded two-decimal final values; positive/negative half rounding, percent multiplier, large base + additive overflow avoidance.
- Sparse invalid property rejection.

`LegacyRegression.cs` preserves the earlier acceptance fixture, with entrypoint renamed Run and the XEntity stub upgraded to inherit the real numerical implementation. Its original formatting is retained to minimize regression-fixture churn.

