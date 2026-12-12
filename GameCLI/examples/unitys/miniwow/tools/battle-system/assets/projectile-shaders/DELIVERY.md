# Exact original shader mechanism extension

This independent package implements the 56 original UberParticleShader programs missing from the two existing ports. It routes the other 13 programs used by the audited mainline particle set to their existing shaders. It does not install the 134 later particle prefabs, chapter models, gameplay configuration, ownership or rewards. The frozen foundation, projectile fixture, and Animator packages remain unchanged.

## Content versus mechanism result

The 192-stage source scope references 190 distinct required basic/skill plays. The missing 160 plays reference 134 particle roots. Actual original bundles contain 962 ParticleSystem/Renderer pairs, nine standalone TrailRenderers and six Animators; no extra LineRenderer, MeshRenderer/MeshFilter, SkinnedMeshRenderer, SpriteRenderer or MonoBehaviour family occurs. Materials comprise 423 original Uber material objects and 42 native `Particles/Standard Unlit` objects. There are 69 distinct original Uber programs in this missing-particle audit. All raw CAB/PathID, material hashes, native component trees, bundle hashes and play consumers remain in `projectile-audit/mechanisms.json`.

Of the 56 previously unrouted programs, 18 already have equivalent arithmetic combinations in the old ports, but their routes and native content had not been installed. The other 38 contain real primitive/composition gaps. `mechanism-difference.json` identifies every program, consumer material, original uniform line, old capability, missing operation and new source/target hash. New code implements both groups through exact program routes.

| Source feature | Programs requiring the added computation |
| --- | --- |
| First-mask UV clamp | 27, 102, 128 |
| First-mask rotation | 110, 112, 121, 128, 129, 163 |
| First-mask scrolling | 43, 58, 164 |
| Second-mask scrolling | 196 |
| Mask RGB multiplication | 164, 165 |
| Different two-mask channel composition | 128, 185, 192 |
| Noise alpha instead of red | 50, 98, 188, 194 |
| Noise also displaces mask/dissolve UV | 16, 41, 50, 57, 61, 71 |
| Custom-stream dissolve amount | 48, 50, 53, 55, 56, 57, 58, 59, 61, 62, 64, 71, 108, 181, 182 |
| Dissolve scrolling | 59, 61, 62, 181, 182 |
| Dissolve rotation | 71 |
| Two dissolve samples averaged | 64 |
| Rotation plus main scroll in one program | 98, 192, 193, 194, 195, 196 |
| Main scroll plus alpha mask | 11, 16, 112 |
| Rotation plus dissolve | 108 |
| Vertex-alpha dissolve plus alpha mask | 69, 129 |

## Operation-preserving port

`port.py` reads the actual previously extracted GLSL programs, preserving every arithmetic assignment, constant, branch, sample channel and execution order. The generated Shader contains a separate `SourceVert` and `SourceFrag` branch for each exact original program. `programs/program-N.hlsl` is the individually reviewable target for the corresponding `projectile-audit/program-N.glsl`. `routes.json` records original keyword sets, full source uniform/attribute mappings, hashes and every original material consumer.

Only language/interface conversions occur: GLSL vector types and scalar splats become HLSL types/swizzles, `fract`/`texture2D` become `frac`/`tex2D`, attributes/varyings become explicit semantics, and original column-array matrix access becomes access to transposed native Unity matrices. ShaderLab Float-backed integer toggle properties retain numeric 0/1 comparisons. Main UV, mask UV and dissolve UV remain distinct. This avoids substituting a different dissolve, mask or noise formula for a source combination. The original blend, depth, culling and stencil property names/state are preserved. The original `_Time` clock is unchanged.

The new Shader uses one 56-way `SOURCE_PROGRAM_N` local keyword axis. `UISTENCILCUT` is a separate metadata keyword so original clip-consumer detection remains expressible; its exact arithmetic is already frozen inside each selected program. This creates at most 112 new variants, not an exponential axis per original effect feature. `Route(material, rawOriginalMaterial)` requires an exact original keyword set. Unknown combinations fail. Existing source programs select the unchanged old shaders; the author does not rewrite old material assets or GUIDs.

## Actual vertex streams and native validation

The original bundles identify Unity **2022.3.62f2c1**; the target is **2022.3.61f1**. The [official Unity 2022.3 enum source](https://raw.githubusercontent.com/Unity-Technologies/UnityCsReference/2022.3/Modules/ParticleSystem/Managed/ParticleSystemEnums.cs) and the installed target DLL's reflected 53 stream names/integers match. Hashes and values are frozen in `source-stream-enum.json` and `target-stream-enum.json`. The [Unity vertex-stream documentation](https://docs.unity3d.com/2022.3/Documentation/Manual/PartSysVertexStreams.html) describes the TEXCOORD packing contract; the target's actual behavior is verified rather than assumed.

`vertex-streams.json` freezes every actual renderer's ordered stream names/integers, source component hash, attached material programs, and full enabled CustomDataModule curves. There are 141 custom-stream renderers with four distinct orders: 136 Position/Normal/Color/UV/Custom1XYZW, three Position/Color/UV, one Position/Normal/Color/UV/Custom1XY and one Position/Normal/UV/Color/Custom1XYZW. There are 139 enabled native custom-data modules. All enabled source Custom1 modes are Vector.

The new native plan builds isolated preview-scene particles for all four orders and calls actual `SetActiveVertexStreams`, `SetCustomParticleData` and `BakeMesh`. It requires original Custom1.xy in TEXCOORD0.zw and Custom1.zw in TEXCOORD1.xy. Therefore source `MAINUVCUSTOM` consumes Custom1.xy, `POWERCUSTOM` consumes Custom1.z, and `DISSOLVECOLORCUSTOM` consumes Custom1.w for these source orders. Failure is returned with the original exception. This native check has not been executed offline.

`ApplyOriginalStreams(root, exactParticleKey)` is the explicit future content-author hook after the existing `MiniwowOpeningEffectsSetup.CreateEffect`, which restores the full source native ParticleSystem and CustomDataModule fields. The hook resolves target enums by **name**, preserves source order, calls native stream APIs, reads the list back, and verifies Custom1 mode/component count. It does not reinterpret arbitrary integers, add missing chapter particles, alter source curves or introduce a runtime stream framework.

## Minimal A import and compile entry

Copy the new Editor file `client/Assets/Editor/MiniwowBattleProjectileShaderSetup.cs` and the three runtime input files `routes.json`, `materials.json`, `vertex-streams.json` to identical relative paths. The Shader source remains available at the absolute B source path frozen by `routes.json`; copying the whole package is also supported. The exact new target is `Assets/Data/Widgets/Battle/SourceBattleProjectileParticle.shader`.

Use `client/Library/GameCLI/BattleSystem/projectile-shaders.request.json`; read `projectile-shaders.result.json`. Operations:

| Operation | Native behavior |
| --- | --- |
| `plan` | Verify Shader input SHA, run four native stream bake checks, report counts; save no persistent assets. |
| `apply` | Run plan checks, install only the new Shader preserving its repeat-run GUID, then synchronously compile all 69 actual source combinations. |
| `compile` | Require the installed exact Shader SHA; synchronously compile all 56 new and 13 existing source combinations without saving materials. |
| `samples-apply` | Also author isolated original representative materials/textures for GPU review; no particle or gameplay assets. |

The listener waits while playing, compiling, importing or building. It uses the existing request-file/Poll pattern, verifies product identity, restores `ShaderUtil.allowAsyncCompilation` in `finally`, and records the full exception on failure. Every actual variant is forced with `ShaderUtil.CompilePass(material, 0, true)`, then diagnostics for all three shaders are returned. Checking only the default variant is insufficient.

The optional sample operation uses one actual original material per new program: 56 separate materials, 89 original shared textures. Every original ASTC 8x8 mip is independently decoded with exact source byte offset/length and SHA evidence. Native `Texture2D` assets receive those decoded RGBA mip levels with `Apply(false,false)`, preserving source dimensions, mip count, sRGB flag, filter, wrap, anisotropy and mip bias; mips are not regenerated. Textures/materials live solely under `Assets/Data/Widgets/Battle/ShaderSamples`. No existing PNG/material is overwritten. These are shader review inputs, not later chapter content. R can inspect original sampler/uniform/stream inputs independently and perform GPU/visual comparisons; material authoring is not itself visual acceptance.

## Clip and lifetime source facts

`ParticleObject.Initialize` identifies materials with UISTENCILCUT; `BattleScene.CreateParticle` calls `Clip(GetClipRect())`. GroupBattleController derives the rectangle from camera horizontal extent and the lane's source world Y strip. Clip writes `(-centerX/halfWidth,-centerY/halfHeight,1/halfWidth,1/halfHeight)` and explicitly uses zero for a zero extent. The source/target fragment retains alpha when `max(abs(worldXY*box.zw+box.xy))<=1`. Consequently a zero box **passes every fragment**.

The original 24-effect package has eight UISTENCILCUT materials across seven effects, the bounded five-effect projectile package has zero, and the audited 134 missing particles have 87 materials across 61 effects. Every original default ClipBox in these groups is (0,0,0,0). No default ClipBox value, old keyword or GUID is silently changed. The target uses a separate RenderTexture/camera viewport per lane instead of the source's shared-camera world strips. R must validate viewport containment and camera isolation, including effects crossing a lane boundary; shader compilation does not prove this product difference equivalent.

Original ParticleObject.Speed modifies particle simulation speed, the root Animator and Spine time scale. It does not change Shader `_Time` or `TrailRenderer.time`. Original Play clears trails. The projectile fixture retains .2/.3 source trail lifetimes. Original Scatter does not apply caster direction to localScale; Normal/Curve do. The independent Animator package records four active simple native controllers and two null controllers separately.

## Verification and remaining native work

Actual Windows D3DCompile compiles all 112 vertex/fragment stages with zero errors or warnings. The Editor author compiles against the installed target Unity assemblies with zero errors. CodeVerify has zero errors and one reviewed OX015 advisory: original non-UI particle path resolution inside an Editor author is not runtime UI discovery. Source drift remains stale with 559 indexed reference files; no baseline was refreshed.

The frozen previous packages are SHA-checked during sealing. Formal Unity import, native stream baking, 69-variant ShaderUtil results, GPU output, viewport containment and independent visual review remain pending A/R. No full-mainline resource installation or system acceptance is claimed.
