# Home flat Terrain validation

- `layout.json`: before/after positions and original rotations/scales for 202 retained FBX instances; 3 removed source terrain instances; Terrain dimensions and grid bake measurements.
- `acceptance.md`: independent static layout, scene, and navigation audit.
- `HomeTerrainProbe.cs.txt`: archived temporary Play Mode probe; not shipped under Assets.
- `unity-result.txt`: actual Login button event through Home initialization, terrain and navigation assertions, pointer-driven joystick movement, animation, input replacement, release, exit and reentry. Ends with PASS ALL.
- `navigation-performance.json`: 100 seeded queries on the new map, all successful; includes actual Editor timings.
- `terrain-overview.png`: separate top-down inspection camera, not the gameplay view.
- `home-camera.png`: actual Home perspective rendered at 1080 x 1920 before the runtime hero is spawned.
- `home-runtime.png`: UnityCLI Game View capture including hero and joystick. The editor panel capture is 506 x 857; this is not claimed to be a native 1080 x 1920 screenshot.
- `code-report.json` / `architecture-report.json`: GameCLI static checks on the three edited editor source files. The existing Rpg3xMainSceneBuilder scene asset path is an OX027 false positive for editor authoring; runtime still resolves Home through scene configuration. Do not rewrite this raw diagnostic as zero errors.
- `final-console.json`: post-cleanup Unity Console check.

Conversion initially refused an unsaved editor scene. A disk backup was taken and Home saved through UnityCLI; the saved scene had no Git content difference. The successful conversion then ran. Play Mode cleared the earlier refusal diagnostic; the final Console check records the actual subsequent error state.

Original terrain source meshes, source FBX shape, X/Z positions, rotations, scales and configuration tables were not rewritten. Ground is Y=0 with a uniform object translation of -0.1613922. A single original DEMO grass texture was imported read-only. Terrain material and collision data were authored through Unity APIs, never by editing YAML.

No Player or physical mobile device test was performed. Bridge and pavilion interior traversal are intentionally excluded by static footprints; the gate ground passage is tested. Performance numbers cover the sampled path queries only.
