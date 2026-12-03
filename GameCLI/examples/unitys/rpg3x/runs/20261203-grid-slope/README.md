# Terrain-following grid preview

The old preview assigned the cell center elevation to all four corners, creating horizontal squares on slopes. GridPreviewMesh now samples a shared (width+1) x (depth+1) corner lattice from the assigned TerrainData, including its world Y offset. Adjacent cells use identical corner coordinates. Without a matching Terrain, corner height is approximated from neighboring baked cell centers. Navigation data and walkability rules are unchanged.

Actual Level0 check: 251001 corners, maximum sampled height error 0, terrain elevation range 1.995971. Unity Scene view was inspected after Bake Preview: red/green edges follow the raised terrain. The existing 500 x 500 bake returned 249770 walkable cells. Code verification: zero issues. Temporary probe removed and compilation completed.

Grid edges are straight segments between sampled corners, so sub-cell curvature remains an approximation. Re-bake after sculpting. No terrain or saved navigation asset was overwritten.
