# Native stream layout diagnostic delta

This diagnostic-only author delta builds on `shader-native-fix01`. It leaves the entire original `VerifyNativeStreams` method and all plan/apply UV assertions byte-identical. It changes no Shader, route, source stream order, source texture, Animator, product prefab or gameplay state. The original sealed packages remain untouched. Only this directory's new payload copy of the existing Editor author changes.

## Actual native boundary

A's `native-r04/shader-plan.json` advances beyond the living-particle and Custom1 round-trip checks but fails the first BakeMesh TEXCOORD0.zw assertion. The complete raw result is copied as `native-r04-shader-plan.json`. It does not contain the actual mesh layout, so the correct layout and cause are still unknown. This delta does not infer a Shader defect from that failure and does not substitute another expected channel.

The actual target SDK and [Unity 2022.3 renderer bindings](https://github.com/Unity-Technologies/UnityCsReference/blob/2022.3/Modules/ParticleSystem/ScriptBindings/ParticleSystemRenderer.bindings.cs) expose BakeMesh separately from Set/GetActiveVertexStreams. The [deprecated bool shim](https://github.com/Unity-Technologies/UnityCsReference/blob/2022.3/Modules/ParticleSystem/Managed/ParticleSystemRenderer.deprecated.cs) forwards `false` to `ParticleSystemBakeMeshOptions.Default`; `true` selects BakeRotationAndScale. Neither managed API text establishes that the returned Mesh preserves every live renderer custom stream in the same layout. That boundary must be measured. Source hashes and method locations are recorded in `renderer-api.json`, `renderer-deprecated-api.json` and `target-api.json`.

## A operation

Apply the one-file `copy-request.json` after checking the exact before SHA and preserve its existing `.meta`. Formal compile first. In exclusive stopped EditMode, use the existing request path `Library/GameCLI/BattleSystem/projectile-shaders.request.json` with `{"operation":"stream-diagnostics"}`. Save `projectile-shaders.result.json` as a new raw diagnostic result before any other request overwrites it.

This operation creates only an isolated Editor preview scene. It uses all four source stream-name orders and the fix01 native initialization/emission sequence. For every configuration it captures:

- Ordered source and native active stream names/integers.
- Full native ParticleSystem, renderer and camera serialized state.
- Native live particle count, lifetime, position, size, play/pause state and both Custom1/Custom2 readback vectors.
- All eight baked UV channels, including actual element counts and every Vector4, plus vertex-attribute semantic, format, dimension and stream descriptors.
- Actual mesh vertices, normals, colors, indices and renderer/particle state at each bake.

Four explicitly labelled isolated measurement scenarios distinguish API or input dependencies:

1. `original-null-material-bool-false`: exact original plan BakeMesh call and null-material fixture.
2. `original-null-material-options-default`: explicit native options overload with the same fixture.
3. `existing-source-port-material`: same fixture with a temporary existing source-port material enabling MAINUVCUSTOM/POWERCUSTOM; the original asset is not changed. If the existing shader is absent the result records that fact.
4. `native-vector-module-constant-four`: a temporary enabled native Custom1 Vector module with four known constants, followed by a small explicit simulation step and readback. This distinguishes manual custom-data storage from native module generation. Only the disposable diagnostic particle system changes.

Each bake preserves its own exception as data; per-configuration exceptions are also retained so another source order can still be measured. Every Mesh, temporary Material and preview GameObject is destroyed, and the preview scene closes in `finally`. The operation creates no persistent assets or new request framework.

## Interpretation

The response explicitly has `measurementOnly:true`, `packingAccepted:false` and `originalPlanAssertionsUnchanged:true`. The outer request's `ok:true` means the diagnostic function returned evidence; it is not a Shader, UV layout, four-configuration or GPU acceptance. Inspect all rows/scenarios and their exceptions.

The unchanged normal `plan` request still fails if its original UV assumptions do not match native results. After the actual layout is known, development and independent review must determine whether the assumption, BakeMesh witness, source stream restoration or rendered Shader input needs a justified correction. Do not move a TEXCOORD or delete an assertion based on the current exception alone. GPU renderer behavior is not proven by a mesh snapshot.

The payload compiles against actual Unity 2022.3.61f1 assemblies with zero errors. CodeVerify reports zero errors and the unchanged reviewed OX015 Editor source-particle path advisory. Source drift remains stale with 559 indexed reference files, without a baseline refresh. A's actual stopped diagnostic run and any resulting layout conclusion remain pending.
