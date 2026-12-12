# Separate CPU/GPU time-state restoration delta

The original `shader-gpu-fixture01` package (manifest `5747496f…`) remains sealed and its capture is held. Its statement that time binding occurred only inside the owned CommandBuffer was inaccurate: the old finally block explicitly called `Shader.SetGlobalVector`, using a GPU-read original as a CPU property restoration value. A matching GPU readback did not prove CPU property restoration. This independent delta corrects that boundary without changing any port Shader, original GLSL, material, texture, product clock or ParticleSystem fixture.

## Exact restored domains

For every isolated frame, the new author records two distinct originals before the controlled time binding:

- `cpuBefore`: `Shader.GetGlobalVector("_Time")`.
- `gpuBefore`: the existing actual GPU uniform-probe pixels.

They may differ and are never substituted for each other. The controlled draw still uses the declared fixture input and captures actual GPU uniforms. Cleanup explicitly restores the CPU property with `cpuBefore` through Shader.SetGlobalVector, then independently issues a cleanup CommandBuffer restoring `gpuBefore`. CPU state is read after its own setter, after the GPU restore and after GPU verification. GPU state is independently sampled again and compared with its own original. Both checks must succeed. If this actual target API cannot preserve both domains, capture fails; no equivalence is assumed.

The implementation therefore **does explicitly write the global CPU property during restoration**, using its own original value. It also writes GPU command state during the controlled sample and GPU restoration. It does not claim these API state domains are equivalent or that the callback has no global writes. The product's original `_Time` clock mechanism remains unchanged, and neither state domain is left intentionally bound to a fixture time.

Per-frame `time-state-PROGRAM-PROFILE.json` records partial restoration evidence even when verification fails. The native frame includes `timeRestoration` with every CPU/GPU before/after vector, separate verified flags and `cpuAndGpuTimeRestored`. CPU comparisons use vector distance at most `1e-6`; GPU components use the existing `1e-5` input-readback bound. The updated independent comparison script also checks the separate restoration contract before processing any pixels.

## Minimal A entry

Apply `copy-request.json` to replace only the GPU Editor fixture (`955173c2…` → the new payload SHA), preserving its meta if already imported. If the held original was never installed, install the new payload directly. This is separate from Native-fix03 and cannot block its plan/real ParticleSystem GPU operations.

Formal compile, then use the existing GPU request with a small first capture:

```json
{"operation":"capture","programs":[10],"output":"Library/GameCLI/BattleSystem/gpu-time-check01"}
```

Retain `shader-gpu.result.json`, native manifest and every time-state file. Require all three profiles, separate CPU/GPU originals, successful restoration of each domain and no exceptions. Do not proceed to the 14-program/full56 captures if either domain fails or is unobserved.

Use this delta's `gles_reference.py` for comparison. It preserves the independent original-GLSL rendering code and adds the separate-domain evidence gate. The original 5747 script is not rewritten. Distinct synthetic CPU/GPU originals are accepted by the gate; swapping either domain's restored value is rejected. These negative checks do not claim Unity restoration was tested.

The new payload compiles against the actual Unity assemblies and CodeVerify reports zero errors. All previous packages are hash-checked unchanged. Actual Unity time binding/restoration and GPU pixel parity remain pending A/R. The earlier original-language hardware render smoke remains evidence of that renderer only, not evidence that this native restoration has passed.
