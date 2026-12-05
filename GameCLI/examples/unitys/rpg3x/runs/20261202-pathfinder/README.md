# Pathfinder acceptance

Delivered local UPM packages `com.oathx.pathfinder` and shared `com.oathx.maths`, installed in the RPG3X manifest. Existing fixed-point sources and metadata were moved, not duplicated. Battle and Render reference the shared maths assembly.

## Runtime

Run `dotnet run --project RuntimeTests/RuntimeTests.csproj` from this directory. Tests compile actual package sources. runtime-results.json records 400 random maps and 3012 checks, including independent Dijkstra comparison, deterministic replay, four/eight-way movement, corner blocking, steps, endpoints, disconnected maps, negative world coordinates and immutable source arrays.

## Editor

editor-results.json records actual Unity 2022.3 Editor physics baking of temporary TerrainCollider, obstacles, terrain holes, slopes, high platforms, agent-radius erosion, asset save/reload, cancellation and invalid masks. The height discontinuity test closes the independent review finding: two flat surfaces at height 0 and 2, cell size 1, radius 0.75, max step 0.5 block both edge cells without blocking the next interior cell.

EditorProbe.cs is the reproducible probe source. It was temporarily copied to Assets/Editor and triggered by Library/PathfinderProbe.request on compilation. The test used an additive scene with dedicated layers at coordinates near (10000,10000), restored the prior active scene, deleted its temporary asset and scene, and the probe source/meta were removed from Assets afterward. No Home scene navigation asset was generated or authored scene modified.

The Grid Baker window was opened through its real editor API and visually inspected using computer use. Controls for terrain bounds, slope, step, footprint, ground/obstacle layers, bake/save and path preview were visible. No claim is made for a visual gameplay movement test.

## Regression and static checks

- battle-regression.json: existing 30 Battle checks pass after maths extraction.
- Legacy Unity-built Battle regression groups pass after explicitly loading oathx.maths.dll.
- code-report.json: package Runtime, Unity adapter and Editor have no code style errors.
- architecture-report.json: no issues in package scope. Existing third-party maths style/transpiler branch limitations remain documented in Maths/Runtime/fp/IMPORT.md; this is not a whole-repository clean pass.
- Development reference drift check: 559 files current.
- Independent agent reviewed Editor logic. Radius treatment at height discontinuities and stale preview on failed bake were corrected and re-reviewed successfully.
- Final compile and Console evidence are in compile.json and console.json.

No commit, push, server deployment, NavMesh runtime use, full Battle movement integration or dynamic avoidance is included.
