# Native Vector fixture correction and real ParticleSystem GPU witness

The r06 native observation is preserved verbatim (2,050,242 bytes, SHA256 `b5b5c0644a14492c9317cf7cc253d4fd2847bce349ded0d5cd225aee99345b62`). All four source name orders round-trip through the active-stream API. Manual Custom1 storage reads (.11,.22,.33,.44), while Custom2 remains zero and the particle stays alive. With CustomData disabled, all three material/API comparison scenarios return zero custom UV fields. Enabling the native Custom1 Vector module and simulating produces the original expected layout in every applicable configuration. `r06-observation.json` contains the exact channel tables.

## Minimal normal plan correction

The new payload adds only native CustomData Vector initialization to the existing normal stream fixture: enable Custom1 Vector with four constant values before emission/simulation. Source 139 enabled modules, their original curves/component counts and original resource assets are not changed. The source stream order, live particle checks, BakeMesh call and both existing UV assertions remain unchanged. The diagnostic method and its manual-versus-native scenarios remain unchanged.

This follows actual r06 evidence, not a changed TEXCOORD assumption or a Shader calculation change. For XY and XYZW fixture cases, known native constants exercise their declared packing. The no-Custom configuration still follows the original ordinary-UV plan condition.

## A stopped operations

Apply the single Editor-source `copy-request.json` over fix02 (`d7e84…19f70`) and preserve its `.meta`; formal compile first. Use the existing `projectile-shaders.request.json` / `projectile-shaders.result.json` route.

1. `{"operation":"plan"}` retains all four original checks and must now pass the native module initialization.
2. `{"operation":"stream-gpu"}` separately verifies real live ParticleSystem rendering through a preview **Camera.Render → RGBA32F RT → ReadPixels** path. It never calls BakeMesh and never creates or submits an explicit Mesh.

The GPU operation creates four disposable native particle systems using the exact source stream-name orders and enabled native Vector constants. An independent simple input-readout Shader reports actual TEXCOORD0.zw/TEXCOORD1.xy for Custom1XYZW, and TEXCOORD0.zw for Custom1XY. Each rendered custom pixel must match its known input within vector distance .0002. The no-Custom configuration uses a float2 UV input and verifies a varying ordinary UV gradient instead of assuming hardware defaults for absent float4 components. Every case requires a live particle and at least 64 actually drawn pixels.

This is a real ParticleSystemRenderer/camera witness; the separate 56-program explicit-Mesh fixture cannot replace it. The readout Shader is not a source-effect approximation: it only reveals the vertex attributes delivered to the GPU. Effect pixel parity is still owned by the separate original-GLSL comparison.

Each configuration writes raw RGBA32F pixels and a viewing PNG beneath `Library/GameCLI/BattleSystem/particle-stream-gpu`, plus source names, live/custom state, actual center pixel and source renderer/module serialized state in the result. Preserve the result and files in a new A/R evidence folder before another run overwrites them. PNG conversion is not used for numeric assertions.

## Source/target API and cleanup

The product's actual `GameCliUguiImporter.RenderPreview` and `MiniwowUiAdaptationSetup` already use NewPreviewScene, explicit Camera.scene, a temporary render target, Camera.Render and ReadPixels with cleanup. The witness follows that mechanism, using floating-point targets for exact attribute values instead of UI image output. The target Unity 2022.3.61f1 SDK confirms Camera.scene restricts rendering to that scene and Camera.Render performs manual rendering.

Only the preview scene is rendered. Camera/RT, live particles, temporary material/Shader and readback images are destroyed, prior RenderTexture.active is restored and the preview scene closes in finally. No product asset, source module switch, Shader calculation, gameplay state or clock is changed. In particular this payload contains no explicit Shader/CommandBuffer global `_Time` writes. The separately held GPU56 package's time restoration issue is not imported into this file.

Actual Unity assemblies compile this payload with zero errors; CodeVerify has zero errors and the unchanged reviewed Editor non-UI path advisory. All old packages remain byte-identical. The new normal plan, actual PS GPU rendering and subsequent 69-program compilation must still run under A's exclusive stopped Unity. This package does not claim those native results or independent acceptance.
