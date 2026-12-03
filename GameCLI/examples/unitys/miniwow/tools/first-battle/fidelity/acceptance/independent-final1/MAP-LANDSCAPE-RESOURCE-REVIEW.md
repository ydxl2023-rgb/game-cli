# Map lower landscape resource investigation

2026-12-01. Read-only source/resource investigation; no Unity operations or delivery edits. This report identifies a real material sampling defect. It does not claim a corrected render has already matched the reference.

## Confirmed implementation defect

`MiniwowBattleFidelitySetup.RestoreEffects` substitutes `Sprites/Default` for every recovered material with `_BaseMap`, moves that texture to `_MainTex`, and assigns `mainTextureScale`. For `battle-12`, the original `_BaseMap` scale is **(7,1)** and offset (0,0). Current material YAML also stores `_MainTex` scale (7,1), but references the built-in Sprites/Default shader (fileID 10753).

The actual installed Unity 2022.3.61f1 shader include `D:/Program Files/Unity 2022.3.61f1/Editor/Data/CGIncludes/UnitySprites.cginc`, `SpriteVert` line 61, assigns `OUT.texcoord = IN.texcoord`. It never reads `_MainTex_ST`. Therefore the material inspector value does not perform the original sevenfold horizontal tiling. Merely changing the camera to the source projection cannot fix that sampling loss. The installed include is retained in `installed-UnitySprites.cginc.txt`, with SHA in `map-landscape-resource-chain.json`.

The source texture is not a plain grass-only image. `extracted-resources/assets/data/models/room/textures/daoyu.png` is 1024 × 1024 and includes a forest foreground at its top. `daoyu-source-forest-band.png` is a lossless crop of that original band. Its full-file SHA-256 exactly matches the texture dependency recorded in effects.json. The referenced meshes select different vertical atlas bands while sharing horizontal UV approximately 0–1; the material's horizontal repetition is consequently significant.

## Resource/address chain checked

- Actual `UIExploreEventCom.LoadScene` reads current area's `AreaDetailScene`, concatenates `Assets/Data/Models/`, and calls `ResourceManager.LoadAsync<GameObject>`. `AttachGraph` retains instance rotation reset, scale multiplied by 60, position (0,-130,0). `OnUpdate` changes the three scene-layer X positions only when selected state is 1.
- `ResourceManager.LoadAsync` passes the location directly into `package.LoadAssetAsync<TObject>` for both automatic and manual branches. No model/material redirection was found in those inspected methods.
- Original area 1 table specifies `Room/explore_map_0`.
- Recovered explore_map_0 three renderers use material path ID 1053061750263196806, resolving to battle-12; its BaseMap texture ID is 7704907577934794253, resolving to daoyu.png.
- Mesh IDs 5542702297037025981 / 1364975069816032328 / -610959983717199118 resolve to rm_12 Object004 / Object005 / Object003 exports respectively. All three retain original atlas UV bands in the OBJ exports.
- Current native material `_MainTex` GUID resolves to `daoyu_e68b171d0e96.png`, the correctly copied source daoyu texture, not a similarly named unrelated texture.
- The extracted path manifest has only one asset identity/source bundle for each of explore_map_0.prefab, battle-12.mat, and daoyu.png. There is no duplicate extracted variant of those exact asset paths establishing a version collision. Those records are retained in `map-landscape-resource-chain.json`.

## Conclusion and remaining proof

Restore the source texture transform in the material/shader path while retaining original geometry, dependency, transparent composition, and source camera projection; do not substitute a forest-looking material or change the area configuration based on visual resemblance. Then record an actual render and compare the landscape band's trees/clouds, scale and overlap to the reference. This investigation establishes a real lost-ST defect and an available source forest atlas; it does not establish that lost ST is the only remaining cause or prove reference-version parity. Original bundle files are unavailable, so reloading the complete original bundles remains impossible from these extracted files alone.
