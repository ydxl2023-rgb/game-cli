# Independent original-language GPU pixel fixture

Existing `samples-apply` can author original materials and mip textures, but it depends on the stream plan and does not supply original reference pixels. ShaderUtil/D3D compilation proves neither rendered pixels nor viewport containment. The new fixture is independent of those requests and all product playback chains. It writes no product assets, installs no chapter particles and creates no recording framework.

## Short A/R entry

Copy only `payload/client/Assets/Editor/MiniwowBattleShaderGpuReviewSetup.cs` to the existing main Editor folder and formal compile. It uses the already supplied `projectile-shaders/routes.json`, `materials.json` and their frozen B Shader/mip source paths. No Shader asset or material installation is required: the fixture uses disposable ShaderUtil-created shaders, materials, textures and RTs.

In exclusive **stopped** EditMode, write this to `Library/GameCLI/BattleSystem/shader-gpu.request.json`:

```json
{"operation":"capture","programs":[10,27,41,48,50,58,61,64,69,71,128,165,185,196],"output":"Library/GameCLI/BattleSystem/gpu-min01"}
```

Read `shader-gpu.result.json`, then retain the returned `native.json` and all referenced RGBA32F files. This minimum is 14 programs/48 frames spanning the actual missing operations. Omit `programs` for all **56 programs/204 frames**. `cases.json` gives every exact source hash, keyword set, profile and feature mapping. Neither request depends on BakeMesh passing or either legal gameplay chain finishing.

Run the independent reference/comparison from this B directory (A/R owns this execution and its output):

```powershell
python gles_reference.py --native 'D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client/Library/GameCLI/BattleSystem/gpu-min01/native.json'
```

The script writes `original-glsl/` RGBA32F reference pixels and RGB previews, native previews, difference previews and `original-glsl-comparison.json` beside the native manifest. PNGs clamp RGB for viewing only; all metrics use the original floats. Use a new output folder per candidate; retain failures. The ANGLE directory can be supplied with `--angle` if the installed application version changes, and the actual driver/DLL hashes must then be retained again.

## Independent source pixels

The reference directly compiles the frozen **original GLSL 100** vertex/fragment bodies in a separate EGL/ANGLE context. Only the container's VERTEX/FRAGMENT stage guards are unpacked; shader arithmetic, branches, constants, precision declarations and sampler expressions remain original. It does not import `port.py`, execute the HLSL port as a reference, or use another copy of the converted Shader for expected pixels.

The available reference backend was actually exercised: ANGLE/EGL on **NVIDIA GeForce RTX 3050, Direct3D11**, not SwiftShader/WARP. All 56 original programs compile and render finite pixels with real original material/mip inputs. `original-gles-compile.json` and `reference-render-smoke.json` preserve driver, DLL hashes and results. These are reference-renderer development checks, not Unity/native pixel comparisons or acceptance.

This is an independent rendering of original Shader equations with controlled inputs. It is not an original-game/mobile-device screenshot or proof of the original full scene pipeline.

## Exact input contract

The Unity side renders the exact frozen 56-program port using one original representative material per program and the original 89 texture identities/all 750 decoded ASTC mip levels. No mip is regenerated. The first profile retains original material/sampler values. Declared hard/soft stress profiles activate scrolling, rotation, mask channels, auxiliary noise and custom-stream dissolve using real source textures; the stress noise sampler explicitly names the original program50 texture. No stress input becomes product data.

The fixture uses an explicit disposable Mesh with known POSITION, UV0.xyzw, UV1.xy and COLOR inputs. It **does not prove ParticleSystem vertex packing**. Native GPU uniform readback captures actual `_Time`, object-to-world/VP matrix rows and every scalar/vector uniform in the same command buffer as the effect draw. The external renderer consumes those actual inputs. Before pixel comparison it separately verifies them against the frozen original material and declared stress overrides; a shared wrong binding must not count as parity.

Stopped editor time may be zero. The fixture therefore binds explicitly declared nonzero test `_Time` values only around its own command-buffer draw, after reading the previous actual GPU value. It restores that value in the command buffer and `finally`, then GPU-reads it back and requires restoration. The port file, original global-clock mechanism and all product playback clocks remain unchanged. Captures record requested, actual, previous and restored values.

Matrices are GPU-read instead of assuming camera projection. A separate analytic UV ramp establishes one global readback row orientation with error at most `1e-5`; only this declared row normalization is allowed. There is no image registration, per-program flip or best-fit alignment. Original source blend/cull values and the known Gamma product pipeline are used. An unsupported color space, nonzero source mip bias or unqualified forced anisotropic policy fails explicitly.

## Fixed numerical and viewport gates

Each pixel/component must satisfy:

- RGB absolute difference at most `2/255 + abs(originalRGB)/512`.
- Alpha absolute difference at most `2/255`.
- Outside the asymmetric physical viewport `(13,9,63,71)` in a 96×96 RT, every component must remain within `1e-6` of the exact clear color.

All pixels are required; there is no percentile allowance, edge exemption or silent tolerance growth. Outputs must be finite. A program must have at least 32 changed reference pixels in a profile, or visible excitation coverage remains incomplete. Failures record worst location, native/reference RGBA, maximum channel errors and mismatch counts. A strict comparison flag is still a measurement, not independent R's acceptance.

UISTENCILCUT programs additionally render the actual source clip expression with asymmetric `_ClipBox=(.1,-.15,2,2)` and a separate physical-viewport case. The reference uses the original expression and actual material blend state. These test Shader clipping and the graphics viewport boundary, including additive destination blend. They do **not** establish actual product camera/layer isolation.

## Remaining native and product viewport work

1. A/R must execute this native Unity capture; it has only been compiled offline so far. R must inspect GPU input/restore evidence and run the direct original GLSL comparison, including all 56 programs.
2. Real ParticleSystem custom-data rendering remains a distinct required witness. Explicit Mesh parity cannot replace it; r06's manual-data versus enabled-native-Vector module observation must be addressed in the separate stream fixture.
3. On the actual legitimate lane playback, R must preserve camera/RT dimensions, culling/layer state and the source GroupBattle clip rectangle. At each lane boundary, verify effects crossing the world strip remain within the corresponding displayed RT, and that another lane's particles are absent from that camera. Resizing the actual strip must preserve this result. The source-compatible Shader clip and independent physical RT test do not prove cross-camera isolation by themselves.

The two legal gameplay chains remain higher-priority independent work. No later chapter particle content or model is imported here. Source drift stays stale (559 indexed reference files), with no baseline refresh. Editor assembly compile and CodeVerify pass with zero errors. No Unity GPU capture, original/native pixel parity, ParticleSystem GPU result or full-system acceptance is claimed by this package.
