# Level0 grid alignment

Root cause observed in the actual editor: the window displayed terrain-sized bounds (1000 x 1000), but retained the old baked 32 x 32 preview from default bounds centered at zero. Use Terrain Bounds changed sampling settings without invalidating that map.

PathfinderWindow now follows the assigned terrain bounds by default, invalidates previews after any bake setting change, invalidates when terrain bounds change, and uses the assigned terrain's physics scene when baking. An explicit toggle allows custom bounds. A pre-bake warning reports excessive grid counts.

Level0 has a 1000 x 1000 Terrain at world origin. Cell size was changed from 1 to 2 to stay below the existing 262144-cell cap. The actual bake produced 500 x 500 cells, with XZ origin (0,0), first center (1,1), last center (999,999), and 250000 walkable cells. Saved through AssetDatabase to Assets/Data/Navigation/Level0Grid.asset and bound to the window for reload persistence. The scene and Terrain geometry were not changed.

results.json records actual Editor checks for stale-preview invalidation, stable unchanged bounds, origin and endpoint alignment, and unchanged scene dirty state. The visible green grid was checked against the Terrain in Scene view. Code verification reported zero issues. The changed package compiled successfully and the Console query at 09:36 UTC returned zero errors. After the temporary probe was removed, Unity remained in a Hold on window and subsequent CLI compile/Console requests timed out; a final post-cleanup Console report could not be obtained. No forced restart was attempted, to preserve the user's open scene state. Independent source review found no reload loop in the window code; the cause of the Editor stall is not confirmed.

AlignmentProbe.cs is the exact temporary probe source used; it refuses to overwrite an existing navigation asset. It and its meta were removed from Assets/Editor after execution. No commit or push was performed.
