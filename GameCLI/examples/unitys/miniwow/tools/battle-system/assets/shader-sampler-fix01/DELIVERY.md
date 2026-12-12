# ForceEnable sampler evidence and reference delta

The r08 native input is preserved unchanged as `native-r08.json` (SHA256 `d8ec0fa5dc9102cc8bd309f0024a1fbaa4c883fd31c13ae060f1424744433a3b`). It reports Gamma, Direct3D11, NVIDIA RTX3050 and ForceEnable. The original source catalog requests Bilinear filtering for all 89 textures; 87 request aniso1 and two request aniso2. The existing requested-value getter is not evidence of the effective device sampler.

## Reviewed policy, and why an actual snapshot is required

The [Unity 2022.3 Texture.anisoLevel documentation](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Texture-anisoLevel.html) specifies that Forced On preserves zero as disabled, raises levels 1–9 to 9 and clamps higher levels within 9–16. It also describes D3D11's coupled trilinear filtering when anisotropic sampling is active. The [global-limit API](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Texture.SetGlobalAnisotropicFilteringLimits.html) can alter those limits. No call was found in current product Assets/LocalPackages, but that inventory is not a native sampler measurement.

The reference therefore does not simply remove the old ForceEnable assertion or assume the default level. The new path requires a real D3D11 bound-texture snapshot for each source requested level and fails if evidence is absent or unsuitable. Original shaders, texture bytes/mips, quality settings and pixel tolerances remain unchanged.

## Narrow A request

Copy the new `MiniwowBattleSamplerReviewSetup.cs` payload to the main Editor folder, plus `native-binding.json` to its identical tools location. The binding points to the frozen B-only `native/SourceSamplerSnapshot.dll`; it does not install a native plugin into product Assets. Formal compile first. In exclusive **stopped** Editor, write:

```json
{"operation":"capture","levels":[1,2]}
```

to `Library/GameCLI/BattleSystem/sampler.request.json`; retain `sampler.result.json`. This is the minimum matching the actual 89 source textures. Omitting levels also measures 0,9,16 as control cases.

The managed fixture creates one disposable mipmapped RGBA32 texture with the source's Bilinear mode, sets only that local texture's requested level, draws it, and inserts a native render event immediately after the draw. It reads the existing global quality before/after and never writes it. It has no `_Time` writes.

The small native DLL obtains the owning D3D11 device from the actual Unity resource pointer and calls only GetImmediateContext, PSGetSamplers, PSGetShaderResources and descriptor/COM identity queries. It sets no D3D pipeline state and hooks no vtable. A snapshot is qualified only when the shader resource's COM identity matches the exact temporary target texture and a sampler is present at that combined-sampler slot. If Unity clears or substitutes state around the event, target matching fails and the result is rejected, rather than treated as evidence.

The result records actual Filter, MaxAnisotropy, address modes, mip LOD bias/range, slot/resource identity and requested/getter values. `filter=85` is D3D11_FILTER_ANISOTROPIC. Read-only capture is not permission to guess the result. The native module remains resident for callback safety; target/device references are released. All temporary graphics objects are destroyed and prior RenderTexture.active is restored.

## Reference after valid capture

Use this new script, leaving the old 0fed/5747 packages untouched:

```powershell
python gles_reference.py --native native-r08.json --sampler-evidence 'ABSOLUTE_A_SAMPLER_RESULT.json'
```

Running from this B directory writes comparison/reference pixels only beside the copied B native manifest. Referenced main pixel files are read-only. No new Unity capture is required to retry the existing program10 frames.

The reference demands matching native API, device, unchanged ForceEnable mode, Bilinear request, exact target identity and measured states for both requested1 and2. It obtains effective anisotropy from those descriptors, requires the measured anisotropic filter, and sets the GLES anisotropic limit plus trilinear minification for mipmapped inputs. It then reads GLES parameters back and records them. Missing evidence, an unexpected filter, unrepresented source level or unsupported device still asserts. No quality setting, mip data, Shader arithmetic, alignment rule or tolerance is relaxed.

After this narrow check, root/R can decide whether to continue the original 14/56 program capture. The original pixel gates, CPU/GPU restoration gates and independent-original-GLSL boundary are preserved.

## Offline validation and native boundary

C++ x64 compilation and actual Unity-assembly C# compilation pass; CodeVerify has zero errors. The native DLL exports four small diagnostic functions, is SHA-verified before loading and uses synchronized buffers. It has not been loaded into Unity by B. A must provide the native sampler result; no effective Unity sampler, r08 pixel comparison, 14/56 capture or GPU acceptance is claimed yet.
