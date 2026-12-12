using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Captures isolated exact-program GPU pixels and GPU-read uniform inputs for independent original GLSL review.</summary>
[InitializeOnLoad]
public static class MiniwowBattleShaderGpuReviewSetup
{
    /// <summary>Original program, material and decoded mip inputs, without chapter particle installation.</summary>
    private const string inputRoot = "../tools/battle-system/assets/projectile-shaders/";

    /// <summary>Explicit stopped Editor request; no product playback or save data is used.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/shader-gpu.request.json";

    /// <summary>Capture manifest location returned to the exclusive native reviewer.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/shader-gpu.result.json";

    /// <summary>Controlled offscreen render dimensions, independent of product viewport scaling.</summary>
    private const int imageSize = 96;

    /// <summary>Registers only the existing idle request-file convention.</summary>
    static MiniwowBattleShaderGpuReviewSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Captures the requested exact programs, their live GPU uniform values and viewport-boundary cases.</summary>
    /// <param name="request">Optional program subset and an output path beneath the existing BattleSystem Library folder.</param>
    /// <returns>Pixel/input manifest for direct original-language rendering and independent comparison.</returns>
    private static JObject Capture(JToken request)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        var routes = JObject.Parse(File.ReadAllText(inputRoot + "routes.json"));
        var inputs = JObject.Parse(File.ReadAllText(inputRoot + "materials.json"));
        string root = Path.GetFullPath("Library/GameCLI/BattleSystem");
        string output = Path.GetFullPath((string)request["output"] ?? root + "/shader-gpu-native");
        if (!output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("GPU evidence output must remain beneath the BattleSystem Library folder.");

        Directory.CreateDirectory(output);
        string source = (string)routes["shader"]["source"];
        VerifyHash(source, (string)routes["shader"]["sha256"]);
        string shaderText = File.ReadAllText(source);
        var shader = ShaderUtil.CreateShaderAsset(shaderText, true);
        var textures = new Dictionary<string, Texture2D>();
        var frames = new JArray();
        var selected = request["programs"]?.Values<int>().ToArray();
        try
        {
            foreach (var row in routes["programs"])
            {
                int program = (int)row["program"];
                if (selected != null && !selected.Contains(program))
                    continue;

                var original = inputs["representatives"].Single(item => (int)item["program"] == program);
                var material = new Material(shader);
                var probeShader = CreateUniformProbe(shaderText, row);
                var probe = new Material(probeShader);
                var full = Quad(false, 1);
                try
                {
                    material.shaderKeywords = row["sourceKeywords"].Values<string>().Contains("UISTENCILCUT")
                        ? new[] { (string)row["keyword"], "UISTENCILCUT" } : new[] { (string)row["keyword"] };
                    ShaderUtil.CompilePass(material, 0, true);
                    if (ShaderUtil.ShaderHasError(shader) || ShaderUtil.ShaderHasError(probeShader))
                        throw new InvalidDataException("GPU fixture Shader compilation failed for program " + program);

                    var profiles = new List<string> { "original", "stress-hard", "stress-soft" };
                    if (row["sourceKeywords"].Values<string>().Contains("UISTENCILCUT"))
                        profiles.AddRange(new[] { "clip-world", "viewport" });

                    foreach (string profile in profiles)
                    {
                        ApplyFields(material, original, inputs, textures);
                        var bindings = (JObject)original["textures"].DeepClone();
                        if (profile != "original")
                            Stress(material, inputs, textures, bindings, profile);

                        probe.CopyPropertiesFromMaterial(material);
                        var mesh = Quad(profile != "original", profile == "original" ? 1 : .73f);
                        try
                        {
                            var viewport = profile == "viewport" ? new Rect(13, 9, 63, 71)
                                : new Rect(0, 0, imageSize, imageSize);
                            var pixels = new RenderTexture(imageSize, imageSize, 0, RenderTextureFormat.ARGBFloat,
                                RenderTextureReadWrite.Linear);
                            var uniforms = new RenderTexture(9 + row["uniforms"].Count(UniformValue), 1, 0,
                                RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
                            pixels.Create();
                            uniforms.Create();
                            try
                            {
                                using (var before = new CommandBuffer())
                                {
                                    before.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
                                    before.SetRenderTarget(uniforms);
                                    before.SetViewport(new Rect(0, 0, uniforms.width, 1));
                                    before.DrawMesh(full, Matrix4x4.identity, probe, 0, 0);
                                    Graphics.ExecuteCommandBuffer(before);
                                }
                                float[] previous = ReadFloat(uniforms);
                                var previousTime = new Vector4(previous[0], previous[1], previous[2], previous[3]);
                                var cpuTimeBefore = Shader.GetGlobalVector("_Time");

                                var timeState = new JObject
                                {
                                    ["cpuBefore"] = VectorToken(cpuTimeBefore),
                                    ["gpuBefore"] = VectorToken(previousTime)
                                };

                                float time = profile == "original" ? .37f : profile == "stress-hard" ? 1.3f
                                    : profile == "stress-soft" ? 2.7f : profile == "clip-world" ? 1.9f : .73f;
                                var fixtureTime = new Vector4(time / 20, time, time * 2, time * 3);
                                try
                                {
                                    using (var commands = new CommandBuffer())
                                    {
                                        commands.SetGlobalVector("_Time", fixtureTime);
                                        commands.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.identity);
                                        commands.SetRenderTarget(pixels);
                                        commands.SetViewport(new Rect(0, 0, imageSize, imageSize));
                                        commands.ClearRenderTarget(false, true,
                                            new Color(.03125f, .0625f, .125f, .25f));
                                        commands.SetViewport(viewport);
                                        commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
                                        commands.SetRenderTarget(uniforms);
                                        commands.SetViewport(new Rect(0, 0, uniforms.width, 1));
                                        commands.ClearRenderTarget(false, true, Color.clear);
                                        commands.DrawMesh(full, Matrix4x4.identity, probe, 0, 0);
                                        commands.SetGlobalVector("_Time", previousTime);
                                        Graphics.ExecuteCommandBuffer(commands);
                                    }
                                }
                                finally
                                {
                                    // CPU property storage and GPU command state may legitimately differ.
                                    Shader.SetGlobalVector("_Time", cpuTimeBefore);
                                    var cpuAfterCpuRestore = Shader.GetGlobalVector("_Time");
                                    timeState["cpuAfterCpuRestore"] = VectorToken(cpuAfterCpuRestore);
                                    using (var gpuRestore = new CommandBuffer())
                                    {
                                        gpuRestore.SetGlobalVector("_Time", previousTime);
                                        Graphics.ExecuteCommandBuffer(gpuRestore);
                                    }
                                    var cpuAfterGpuRestore = Shader.GetGlobalVector("_Time");
                                    timeState["cpuAfterGpuRestore"] = VectorToken(cpuAfterGpuRestore);
                                    File.WriteAllText(Path.Combine(output, "time-state-" + program + "-" + profile
                                        + ".json"), timeState.ToString());
                                    if (Vector4.Distance(cpuAfterCpuRestore, cpuTimeBefore) > .000001f
                                        || Vector4.Distance(cpuAfterGpuRestore, cpuTimeBefore) > .000001f)
                                        throw new InvalidDataException("GPU time restoration changed the original CPU "
                                            + "property: " + timeState);

                                }
                                string prefix = "program-" + program + "-" + profile;
                                float[] values = ReadFloat(uniforms);
                                if (Mathf.Abs(values[1] - time) > .00001f)
                                    throw new InvalidDataException("GPU fixture time override was not observed: "
                                        + values[1] + ":" + time);

                                using (var restored = new CommandBuffer())
                                {
                                    restored.SetRenderTarget(uniforms);
                                    restored.SetViewport(new Rect(0, 0, uniforms.width, 1));
                                    restored.DrawMesh(full, Matrix4x4.identity, probe, 0, 0);
                                    Graphics.ExecuteCommandBuffer(restored);
                                }
                                float[] restoredValues = ReadFloat(uniforms);
                                timeState["gpuAfterRestore"] = new JArray(restoredValues.Take(4));
                                File.WriteAllText(Path.Combine(output, "time-state-" + program + "-" + profile
                                    + ".json"), timeState.ToString());
                                if (Enumerable.Range(0, 4).Any(channel =>
                                    Mathf.Abs(restoredValues[channel] - previous[channel]) > .00001f))
                                    throw new InvalidDataException("GPU fixture did not restore its previous "
                                        + "GPU _Time: "
                                        + timeState);

                                var cpuAfterReadback = Shader.GetGlobalVector("_Time");
                                timeState["cpuAfterGpuReadback"] = VectorToken(cpuAfterReadback);
                                timeState["gpuAfterRestore"] = new JArray(restoredValues.Take(4));
                                if (Vector4.Distance(cpuAfterReadback, cpuTimeBefore) > .000001f)
                                    throw new InvalidDataException("CPU time changed during restoration verification: "
                                        + timeState);

                                timeState["cpuVerified"] = true;
                                timeState["gpuVerified"] = true;
                                File.WriteAllText(Path.Combine(output, "time-state-" + program + "-" + profile
                                    + ".json"), timeState.ToString());
                                var fields = new JObject();
                                int index = 9;
                                foreach (var uniform in row["uniforms"].Where(UniformValue))
                                {
                                    fields[(string)uniform["name"]] = new JArray(values.Skip(index * 4).Take(4));
                                    index++;
                                }
                                string file = Path.Combine(output, prefix + ".rgba32f");
                                WriteFloat(file, ReadFloat(pixels));
                                frames.Add(new JObject
                                {
                                    ["program"] = program,
                                    ["profile"] = profile,
                                    ["sourceGlsl"] = (string)row["source"],
                                    ["sourceGlslSha256"] = (string)row["sourceSha256"],
                                    ["originalMaterialSha256"] = (string)original["rawSha256"],
                                    ["pixels"] = file,
                                    ["pixelsSha256"] = Hash(file),
                                    ["time"] = new JArray(values.Take(4)),
                                    ["requestedFixtureTime"] = time,
                                    ["previousGpuTime"] = new JArray(previous.Take(4)),
                                    ["restoredGpuTime"] = new JArray(restoredValues.Take(4)),
                                    ["timeRestoration"] = timeState.DeepClone(),
                                    ["cpuAndGpuTimeRestored"] = true,
                                    ["objectToWorldRows"] = Rows(values, 1),
                                    ["viewProjectionRows"] = Rows(values, 5),
                                    ["uniformValues"] = fields,
                                    ["textureBindings"] = bindings,
                                    ["uniformDefinitions"] = row["uniforms"].DeepClone(),
                                    ["viewport"] = new JArray(viewport.x, viewport.y, viewport.width, viewport.height),
                                    ["vertexColor"] = profile == "original" ? 1 : .73f,
                                    ["stressUv"] = profile != "original",
                                    ["blendSrc"] = material.GetFloat("_BlendModeSrc"),
                                    ["blendDst"] = material.GetFloat("_BlendModeDst"),
                                    ["cull"] = material.GetFloat("_CullMode"),
                                    ["originalKeywords"] = row["sourceKeywords"].DeepClone()
                                });
                            }
                            finally
                            {
                                pixels.Release();
                                uniforms.Release();
                                Object.DestroyImmediate(pixels);
                                Object.DestroyImmediate(uniforms);
                            }
                        }
                        finally
                        {
                            Object.DestroyImmediate(mesh);
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(full);
                    Object.DestroyImmediate(probe);
                    Object.DestroyImmediate(probeShader);
                    Object.DestroyImmediate(material);
                }
            }

            var witness = CaptureRasterWitness(output);

            var manifest = new JObject
            {
                ["measurementOnly"] = true,
                ["accepted"] = false,
                ["independentOriginalPixelsRequired"] = true,
                ["width"] = imageSize,
                ["height"] = imageSize,
                ["format"] = "little-endian RGBA32F, ReadPixels row order",
                ["colorSpace"] = QualitySettings.activeColorSpace.ToString(),
                ["anisotropicFiltering"] = QualitySettings.anisotropicFiltering.ToString(),
                ["rasterWitness"] = witness,
                ["graphicsDevice"] = SystemInfo.graphicsDeviceName,
                ["graphicsApi"] = SystemInfo.graphicsDeviceType.ToString(),
                ["unityVersion"] = Application.unityVersion,
                ["portedShaderSha256"] = (string)routes["shader"]["sha256"],
                ["clear"] = new JArray(.03125f, .0625f, .125f, .25f),
                ["textureImports"] = inputs["textureImports"].DeepClone(),
                ["frames"] = frames
            };

            string path = Path.Combine(output, "native.json");
            File.WriteAllText(path, manifest.ToString());

            return new JObject { ["manifest"] = path, ["frames"] = frames.Count, ["accepted"] = false };
        }
        finally
        {
            foreach (var texture in textures.Values)
                Object.DestroyImmediate(texture);

            Object.DestroyImmediate(shader);
        }
    }

    /// <summary>Creates a known mesh with explicit TEXCOORD0.xyzw and TEXCOORD1.xy input, independent of BakeMesh.</summary>
    /// <param name="stress">Whether UV values extend beyond the source clamp range.</param>
    /// <param name="alpha">Controlled vertex alpha input.</param>
    /// <returns>A disposable clockwise quad.</returns>
    private static Mesh Quad(bool stress, float alpha)
    {
        var mesh = new Mesh();
        mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0),
            new Vector3(-1, 1, 0) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        float low = stress ? -.25f : 0;
        float high = stress ? 1.25f : 1;
        mesh.SetUVs(0, new List<Vector4> { new Vector4(low, low, .11f, .22f),
            new Vector4(high, low, .11f, .22f), new Vector4(high, high, .11f, .22f),
            new Vector4(low, high, .11f, .22f) });
        mesh.SetUVs(1, Enumerable.Repeat(new Vector4(.33f, .44f, 0, 0), 4).ToList());
        mesh.colors = Enumerable.Repeat(new Color(1, 1, 1, alpha), 4).ToArray();

        return mesh;
    }

    /// <summary>Identifies actual scalar/vector source uniforms; builtin time/matrices and samplers are captured separately.</summary>
    /// <param name="row">Frozen source uniform declaration.</param>
    /// <returns>Whether a separate GPU readback pixel is required.</returns>
    private static bool UniformValue(JToken row)
    {
        string name = (string)row["name"];

        return name != "_Time" && !name.StartsWith("hlslcc_") && (string)row["originalType"] != "sampler2D";
    }

    /// <summary>Creates an unsaved uniform readback Shader, copying source property declarations without port arithmetic.</summary>
    /// <param name="source">Frozen source-port ShaderLab text.</param>
    /// <param name="row">Only the selected program's uniform definitions.</param>
    /// <returns>Disposable native Shader.</returns>
    private static Shader CreateUniformProbe(string source, JToken row)
    {
        int start = source.IndexOf("    Properties", StringComparison.Ordinal);
        int stop = source.IndexOf("    SubShader", StringComparison.Ordinal);
        var text = new StringBuilder("Shader \"Miniwow/ShaderGpuUniformInputs\" {\n");
        text.Append(source.Substring(start, stop - start));
        text.Append("SubShader { Pass { Cull Off ZWrite Off ZTest Always\nCGPROGRAM\n#pragma target 3.0\n");
        text.Append("#pragma vertex Vert\n#pragma fragment Frag\n#include \"UnityCG.cginc\"\n");
        foreach (var uniform in row["uniforms"].Where(UniformValue))
            text.Append((string)uniform["type"] + " " + (string)uniform["name"] + ";\n");

        text.Append("float4 Vert(float4 p:POSITION):SV_POSITION{return p;}\n");
        text.Append("float4 Frag(float4 p:SV_POSITION):SV_Target { int n=(int)p.x; if(n==0)return _Time;\n");
        for (int index = 0; index < 4; index++)
        {
            text.Append("if(n==" + (index + 1) + ")return unity_ObjectToWorld[" + index + "];\n");
            text.Append("if(n==" + (index + 5) + ")return UNITY_MATRIX_VP[" + index + "];\n");
        }
        int pixel = 9;
        foreach (var uniform in row["uniforms"].Where(UniformValue))
        {
            string name = (string)uniform["name"];
            string type = (string)uniform["type"];
            string value = type.EndsWith("4") ? name : type.EndsWith("2") ? "float4(" + name + ",0,0)"
                : "float4(" + name + ",0,0,0)";
            text.Append("if(n==" + pixel + ")return " + value + ";\n");
            pixel++;
        }
        text.Append("return 0;}\nENDCG\n} } }");

        return ShaderUtil.CreateShaderAsset(text.ToString(), true);
    }

    /// <summary>Applies the original material values and exact decoded mip textures to a disposable GPU material.</summary>
    /// <param name="material">Disposable exact-program material.</param>
    /// <param name="original">Frozen original representative material.</param>
    /// <param name="inputs">Frozen texture inputs.</param>
    /// <param name="textures">Owned texture cache for this capture.</param>
    private static void ApplyFields(Material material, JToken original, JToken inputs,
        Dictionary<string, Texture2D> textures)
    {
        var raw = original["raw"]["m_SavedProperties"];
        foreach (var pair in raw["m_Floats"])
            material.SetFloat((string)pair[0], (float)pair[1]);

        foreach (var pair in raw["m_Colors"])
            material.SetVector((string)pair[0], pair[1].ToObject<Color>());

        foreach (var pair in raw["m_TexEnvs"])
        {
            string name = (string)pair[0];
            if (!material.HasProperty(name))
                continue;

            material.SetTextureScale(name, pair[1]["m_Scale"].ToObject<Vector2>());
            material.SetTextureOffset(name, pair[1]["m_Offset"].ToObject<Vector2>());
            string path = (string)original["textures"][name];
            material.SetTexture(name, path == null ? null : LoadTexture(path, inputs, textures));
        }
    }

    /// <summary>Declares controlled feature-active numeric inputs; original material cases remain untouched.</summary>
    /// <param name="material">Disposable GPU fixture material.</param>
    /// <param name="inputs">Original texture catalog.</param>
    /// <param name="textures">Owned texture cache.</param>
    /// <param name="bindings">Exact sampler source identities emitted with this frame.</param>
    /// <param name="profile">Controlled fixture case.</param>
    private static void Stress(Material material, JToken inputs, Dictionary<string, Texture2D> textures,
        JObject bindings, string profile)
    {
        material.SetVector("_Ani", new Vector4(1, 1, .17f, -.23f));
        material.SetVector("_Ani2", new Vector4(1, 1, -.13f, .19f));
        material.SetVector("_Ani3", new Vector4(1, 1, .09f, -.11f));
        material.SetVector("_MainRotate", new Vector4(31, .2f, 0, 0));
        material.SetVector("_MaskRotate", new Vector4(23, -.3f, 0, 0));
        material.SetVector("_DisRotate", new Vector4(17, .23f, 0, 0));
        material.SetVector("_DisAni1", new Vector4(1, 1, .11f, .07f));
        material.SetVector("_UVNoiseAni", new Vector4(1.4f, .6f, .07f, -.11f));
        material.SetVector("_AddColor", new Vector4(1, .7f, .9f, .9f));
        material.SetVector("_AddColor2", new Vector4(1, .8f, .6f, 1));
        material.SetVector("_AddColor3", Vector4.one);
        material.SetFloat("_MaskPower", 1);
        material.SetFloat("_UVNoiseIntensity", 1.1f);
        material.SetFloat("_Amount", .13f);
        material.SetFloat("_StartAmount", .14f);
        material.SetFloat("_DissolveScale", .25f);
        material.SetFloat("_IsSoftDissolve", profile == "stress-soft" ? 1 : 0);
        material.SetVector("_ClipBox", profile == "clip-world" ? new Vector4(.1f, -.15f, 2, 2) : Vector4.zero);
        var noise = inputs["representatives"].Single(item => (int)item["program"] == 50)["textures"]["_UVNoiseTex"];
        bindings["_UVNoiseTex"] = (string)noise;
        material.SetTexture("_UVNoiseTex", LoadTexture((string)noise, inputs, textures));
    }

    /// <summary>Loads each frozen original mip directly without regenerating it or creating a persistent asset.</summary>
    /// <param name="path">Frozen texture destination identity used as a cache key.</param>
    /// <param name="inputs">Original texture/mip source rows.</param>
    /// <param name="textures">Disposable cache owned by Capture.</param>
    /// <returns>Exact source decoded-mip native texture.</returns>
    private static Texture2D LoadTexture(string path, JToken inputs, Dictionary<string, Texture2D> textures)
    {
        if (textures.TryGetValue(path, out var cached))
            return cached;

        var row = inputs["textureImports"].Single(item => (string)item["destination"] == path);
        var texture = new Texture2D((int)row["width"], (int)row["height"], TextureFormat.RGBA32,
            (int)row["sourceMipCount"], (int)row["sourceColorSpace"] == 0);
        textures.Add(path, texture);
        foreach (var mip in row["mips"])
        {
            VerifyHash((string)mip["source"], (string)mip["sha256"]);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                ImageConversion.LoadImage(decoded, File.ReadAllBytes((string)mip["source"]), false);
                texture.SetPixels32(decoded.GetPixels32(), (int)mip["level"]);
            }
            finally
            {
                Object.DestroyImmediate(decoded);
            }
        }
        var settings = row["sourceSettings"];
        texture.filterMode = (FilterMode)(int)settings["m_FilterMode"];
        texture.wrapModeU = (TextureWrapMode)(int)settings["m_WrapU"];
        texture.wrapModeV = (TextureWrapMode)(int)settings["m_WrapV"];
        texture.anisoLevel = (int)settings["m_Aniso"];
        texture.mipMapBias = (float)settings["m_MipBias"];
        texture.Apply(false, false);

        return texture;
    }

    /// <summary>Measures the readback row orientation with an independent analytic UV ramp.</summary>
    /// <param name="output">Explicit evidence output folder.</param>
    /// <returns>Fixed global row orientation and the maximum analytic ramp error.</returns>
    private static JObject CaptureRasterWitness(string output)
    {
        const string source = "Shader \"Miniwow/ShaderGpuRasterWitness\"{SubShader{Pass{Cull Off ZWrite Off "
            + "ZTest Always\nCGPROGRAM\n#pragma vertex V\n#pragma fragment F\n"
            + "struct A{float4 p:POSITION;float2 u:TEXCOORD0;};struct B{float4 p:SV_POSITION;float2 u:TEXCOORD0;};"
            + "B V(A a){B b;b.p=a.p;b.u=a.u;return b;}float4 F(B b):SV_Target{return float4(b.u,0,1);}\n"
            + "ENDCG\n}}}";

        var shader = ShaderUtil.CreateShaderAsset(source, true);
        var material = new Material(shader);
        var mesh = Quad(false, 1);
        var target = new RenderTexture(16, 16, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        target.Create();
        try
        {
            using (var commands = new CommandBuffer())
            {
                commands.SetRenderTarget(target);
                commands.SetViewport(new Rect(0, 0, 16, 16));
                commands.ClearRenderTarget(false, true, Color.clear);
                commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
                Graphics.ExecuteCommandBuffer(commands);
            }
            float[] values = ReadFloat(target);
            bool flip = values[1] > .5f;
            float error = 0;
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int index = (y * 16 + x) * 4;
                    error = Mathf.Max(error, Mathf.Abs(values[index] - (x + .5f) / 16));
                    error = Mathf.Max(error, Mathf.Abs(values[index + 1] - (flip ? 15.5f - y : y + .5f) / 16));
                }
            }
            string path = Path.Combine(output, "raster-witness.rgba32f");
            WriteFloat(path, values);
            if (error > .00001f)
                throw new InvalidDataException("Native analytic UV ramp does not establish pixel orientation: "
                    + error);

            return new JObject
            {
                ["pixels"] = path,
                ["pixelsSha256"] = Hash(path),
                ["flipReadbackY"] = flip,
                ["analyticMaxError"] = error,
                ["width"] = 16,
                ["height"] = 16
            };
        }
        finally
        {
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(shader);
        }
    }

    /// <summary>Records a CPU or GPU time vector without substituting one state domain for the other.</summary>
    /// <param name="value">Exact vector from its explicitly named state domain.</param>
    /// <returns>All four stored components.</returns>
    private static JArray VectorToken(Vector4 value)
    {
        return new JArray(value.x, value.y, value.z, value.w);
    }

    /// <summary>Reads raw linear RGBA32F pixels without PNG, tone mapping or display conversion.</summary>
    /// <param name="target">Isolated native floating-point render target.</param>
    /// <returns>Native ReadPixels float order.</returns>
    private static float[] ReadFloat(RenderTexture target)
    {
        var previous = RenderTexture.active;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGBAFloat, false, true);
        try
        {
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            texture.Apply(false, false);

            return texture.GetRawTextureData<float>().ToArray();
        }
        finally
        {
            RenderTexture.active = previous;
            Object.DestroyImmediate(texture);
        }
    }

    /// <summary>Serializes four GPU-read matrix rows without recomputing projection assumptions.</summary>
    /// <param name="values">RGBA32F uniform-probe pixels.</param>
    /// <param name="offset">First matrix row pixel.</param>
    /// <returns>Four actual GPU rows.</returns>
    private static JArray Rows(float[] values, int offset)
    {
        return new JArray(Enumerable.Range(0, 4).Select(index =>
            new JArray(values.Skip((offset + index) * 4).Take(4))));
    }

    /// <summary>Writes byte-exact floating-point pixels for the external original-language renderer.</summary>
    /// <param name="path">Explicit output evidence path.</param>
    /// <param name="values">Native float array.</param>
    private static void WriteFloat(string path, float[] values)
    {
        var bytes = new byte[values.Length * sizeof(float)];
        Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>Returns a file's SHA256.</summary>
    /// <param name="path">Exact artifact path.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
    }

    /// <summary>Rejects drift in frozen shader and texture inputs.</summary>
    /// <param name="path">Frozen source artifact.</param>
    /// <param name="expected">Reviewed SHA256.</param>
    private static void VerifyHash(string path, string expected)
    {
        if (Hash(path) != expected)
            throw new InvalidDataException("Frozen GPU input changed: " + path);
    }

    /// <summary>Consumes an explicit capture request only in stopped idle EditMode.</summary>
    private static void Poll()
    {
        if (!File.Exists(requestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
            return;

        string request;
        try
        {
            request = File.ReadAllText(requestPath);
            File.Delete(requestPath);
        }
        catch (IOException)
        {
            return;
        }
        var result = new JObject();
        try
        {
            var parsed = JObject.Parse(request);
            if ((string)parsed["operation"] != "capture")
                throw new InvalidDataException("GPU review only accepts the explicit capture operation.");

            result["result"] = Capture(parsed);
            result["ok"] = true;
        }
        catch (Exception exception)
        {
            result["ok"] = false;
            result["exception"] = exception.ToString();
            Debug.LogException(exception);
        }
        finally
        {
            File.WriteAllText(resultPath, result.ToString());
        }
    }
}
