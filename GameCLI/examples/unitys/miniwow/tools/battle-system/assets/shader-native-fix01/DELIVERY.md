# Native shader stream fixture initialization fix

This is a one-file author delta over the sealed `projectile-shaders` package. The original package, Shader, 56 operation ports, 69 routes, texture mip inputs, four source stream orders and all source hashes remain unchanged. Only a new payload copy of `MiniwowBattleProjectileShaderSetup.cs` is written here; the main project and the sealed B Editor source are untouched.

## Actual failure and correction boundary

A's stopped native plan returned `ok:false` in `client/Library/GameCLI/BattleSystem/native-r03/shader-plan.json`. `SetCustomParticleData` rejected one custom-data row because the live particle count was zero after the previous `SetParticles` call. The complete original result is copied as `native-r03-shader-plan.json`.

The previous fixture already assigned both Particle.startLifetime and remainingLifetime to 10. The Unity 2022.3 struct source confirms that they write separate lifetime fields. Therefore this fix does not claim a missing lifetime assignment caused the failure. The failing assumption was that a fresh, stopped preview-scene ParticleSystem already contained a live native particle after SetParticles; the author did not verify that assumption before setting custom data. The exact native reason for the rejected SetParticles state is not inferred from managed source.

The replacement uses the native emission lifecycle explicitly: configure a single-particle fixture, disable automatic emission/shape, initialize with `Simulate(0,false,true,false)`, call `Play(false)`, then emit one particle through `Emit(EmitParams,1)` with explicit lifetime, size, color, position and zero velocity. `Simulate(.01f,false,false,false)` advances without resetting it and pauses; `Pause(false)` freezes the fixture before custom data and mesh baking. The author then requires GetParticles and particleCount both to report one particle with positive remaining lifetime and startLifetime 10. It sets and reads back the one Custom1 vector before calling the original BakeMesh check.

The same four source stream configurations and both TEXCOORD assertions are preserved verbatim. No catch-and-skip, synthesized mesh, assertion removal or non-native fallback is added. Additional native results report particleCount, startLifetime, remainingLifetime and customDataCount. Shader global `_Time`, original TrailRenderer.time, source scene resources, gameplay state and Player behavior are unchanged.

## Reviewed APIs and product difference

The [Unity 2022.3 ParticleSystem bindings](https://github.com/Unity-Technologies/UnityCsReference/blob/2022.3/Modules/ParticleSystem/ScriptBindings/ParticleSystem.bindings.cs) route Simulate, Play, Pause, Set/GetParticles and Emit to native ParticleSystem operations. The [source structs](https://github.com/Unity-Technologies/UnityCsReference/blob/2022.3/Modules/ParticleSystem/Managed/ParticleSystemStructs.cs) show EmitParams.startLifetime sets the explicit native lifetime override flag. `bindings-reference.json` and `structs-reference.json` record source hashes, method lines and reviewed contracts. `target-api.xml.json` records the actual installed 2022.3.61f1 SDK overloads used by the patch. The offline compile uses the installed target Unity assemblies.

The source ParticleObject Play mechanism remains the product reference. This change is confined to an Editor-only synthetic one-particle witness for native vertex-stream packing; the witness now goes through native emission instead of assuming direct particle-array injection succeeded. It adds no product resource or runtime particle framework.

## A integration and verification

Use `copy-request.json` to replace only the main existing Editor source after checking its before SHA256. Preserve its `.meta`. No Unity assets, shaders, tables or other source file are copied. The payload's before/after hashes are exact and independent of the original manifest.

After A's formal compile, stopped exclusive EditMode should send `{"operation":"plan"}` to `Library/GameCLI/BattleSystem/projectile-shaders.request.json`. Preserve the new result separately. Require four stream results, each with one live particle, positive remaining lifetime, customDataCount one, nonempty baked vertices and the original successful Custom1 channel checks. A failure must return to development; do not skip the bake step. Once plan passes, the unchanged apply/compile operation still must compile all 69 source combinations and retain raw ShaderUtil diagnostics.

The actual installed Unity assemblies compile the new payload with zero errors. CodeVerify reports zero errors and the unchanged reviewed OX015 advisory for Editor-only source particle path resolution. All previous sealed package hashes are verified. Source drift remains stale with 559 indexed files; no baseline was refreshed. Native emission, mesh baking, 69-program ShaderUtil compilation and GPU review remain pending A/R; the offline result is not a native pass.
