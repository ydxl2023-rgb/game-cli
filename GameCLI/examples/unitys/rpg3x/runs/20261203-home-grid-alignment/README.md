# Home grid preview alignment

The live Grid Baker retained a different grid/profile: bounds center (500, 300, 500), size (1000, 602, 1000), cell size 2, default ground layer and no obstacle layer. Home's saved grid itself was unchanged and correctly centered at (-30, 6).

`HomeTerrainSetup.InspectNavigation` opens the explicit HomeGrid, HomeBakeProfile and active HomeTerrain. Menu: Rpg3x > Home > Inspect Navigation. The current editor window was switched to this combination.

`PathfinderWindow.LoadPreview` now restores XZ bake bounds, cell size, diagonal and step settings from the saved grid and disables following the entire terrain bounds. A surface that does not cover the saved grid, or is inactive, is replaced by an active covering terrain. This prevents a loaded map from being drawn against stale scan bounds or immediately invalidated by a larger terrain. Opening with a profile also restores the correct ground/obstacle masks.

`window-before.json` and `window-after.json` record actual EditorWindow state. `verification.json` validates the live window, HomeTerrain reference, scan bounds and all 66,049 generated preview corner positions: X[-158,98], Z[-122,134], Y=0.04 above the flat ground. The central grid and terrain centers agree. HomeGrid.asset is unchanged; the visible navigation region remains 256 x 256 within the 1024 x 1024 terrain.

The temporary probe is archived outside Assets. Compilation and Console checks pass. Static code check has one review note for the optional terrain null check (defined outcome: false); architecture has no issues. No runtime movement change or new million-cell grid is part of this fix.
