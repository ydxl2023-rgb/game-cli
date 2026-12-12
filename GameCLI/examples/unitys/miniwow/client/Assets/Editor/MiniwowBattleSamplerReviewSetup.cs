using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Reads actual D3D11 sampler descriptors on the render thread without changing global quality settings.</summary>
[InitializeOnLoad]
public static class MiniwowBattleSamplerReviewSetup
{
    /// <summary>Explicit stopped Editor sampler measurement request.</summary>
    private const string requestPath = "Library/GameCLI/BattleSystem/sampler.request.json";

    /// <summary>Measured binding identity and complete sampler descriptors.</summary>
    private const string resultPath = "Library/GameCLI/BattleSystem/sampler.result.json";

    /// <summary>Frozen B-only native readback DLL identity.</summary>
    private const string bindingPath = "../tools/battle-system/assets/shader-sampler-diagnostics02/native-binding.json";

    /// <summary>Loaded callback library remains resident until Editor process shutdown.</summary>
    private static IntPtr library;

    /// <summary>Rejects replacing a resident callback binary during one Editor process.</summary>
    private static string loadedHash;

    /// <summary>Registers the existing idle request-file mechanism.</summary>
    static MiniwowBattleSamplerReviewSetup()
    {
        EditorApplication.update += Poll;
    }

    /// <summary>Binds an existing native texture resource; no pipeline state is set.</summary>
    /// <param name="texture">Unity D3D11 native resource pointer.</param>
    /// <returns>Whether the actual resource and its owning device were found.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NativeSetTarget(IntPtr texture);

    /// <summary>Resets one native snapshot marker before an ordered render event.</summary>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void NativeBegin();

    /// <summary>Returns the native UnityRenderingEvent callback pointer.</summary>
    /// <returns>Native render-thread callback.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr NativeEvent();

    /// <summary>Copies a completed read-only native sampler snapshot.</summary>
    /// <param name="buffer">Owned result buffer.</param>
    /// <param name="capacity">Buffer character capacity.</param>
    /// <returns>The completed ordered event marker, or zero if unavailable.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NativeCopy(StringBuilder buffer, int capacity);

    /// <summary>Loads the verified local diagnostic DLL.</summary>
    /// <param name="path">Verified absolute native library path.</param>
    /// <returns>Resident module handle.</returns>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryW(string path);

    /// <summary>Looks up only the five frozen diagnostic exports.</summary>
    /// <param name="module">Resident verified library.</param>
    /// <param name="name">Exact frozen export name.</param>
    /// <returns>Export pointer.</returns>
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);

    /// <summary>Measures live Unity D3D11 sampler states for requested local texture levels.</summary>
    /// <param name="request">Optional texture level subset; global quality is never written.</param>
    /// <param name="output">Owned response retains partial rows and quality readings on failures.</param>
    /// <returns>Actual render-thread diagnostics; sampler attribution remains independently unsigned.</returns>
    private static JObject Capture(JToken request, JObject output)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
            throw new InvalidOperationException("Sampler readback requires the actual Direct3D11 candidate.");

        var binding = JObject.Parse(File.ReadAllText(bindingPath));
        string path = (string)binding["path"];
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)))
                .Replace("-", string.Empty).ToLowerInvariant();
            if (actual != (string)binding["sha256"])
                throw new InvalidDataException("Native sampler reader DLL hash changed.");
        }
        if (library != IntPtr.Zero && loadedHash != (string)binding["sha256"])
            throw new InvalidDataException("Resident native sampler reader requires an Editor restart to replace.");

        if (library == IntPtr.Zero)
        {
            library = LoadLibraryW(path);
            loadedHash = (string)binding["sha256"];
        }

        if (library == IntPtr.Zero)
            throw new InvalidOperationException("Native sampler library failed to load: "
                + Marshal.GetLastWin32Error());

        var setTarget = Marshal.GetDelegateForFunctionPointer<NativeSetTarget>(GetProcAddress(library, "SetTarget"));
        var begin = Marshal.GetDelegateForFunctionPointer<NativeBegin>(GetProcAddress(library, "BeginSnapshot"));
        var callback = Marshal.GetDelegateForFunctionPointer<NativeEvent>(GetProcAddress(library, "GetRenderEvent"));
        var callbackData = Marshal.GetDelegateForFunctionPointer<NativeEvent>(
            GetProcAddress(library, "GetRenderEventAndData"));
        var copy = Marshal.GetDelegateForFunctionPointer<NativeCopy>(GetProcAddress(library, "CopySnapshot"));
        var qualityBefore = QualitySettings.anisotropicFiltering;
        var rows = new JArray();
        int[] levels = request["levels"]?.Values<int>().ToArray() ?? new[] { 1, 2 };
        if (!levels.SequenceEqual(new[] { 1, 2 }))
            throw new InvalidDataException("Binding measurement requires the exact requested levels 1 and 2.");

        var result = new JObject
        {
            ["measurementOnly"] = true,
            ["accepted"] = false,
            ["samplerAttributionAccepted"] = false,
            ["qualityBefore"] = qualityBefore.ToString(),
            ["device"] = SystemInfo.graphicsDeviceName,
            ["api"] = SystemInfo.graphicsDeviceType.ToString(),
            ["unityVersion"] = Application.unityVersion,
            ["nativeReaderSha256"] = (string)binding["sha256"],
            ["samples"] = rows
        };

        output["result"] = result;
        const string source = "Shader \"Miniwow/SamplerBindingWitness\"{Properties{_MainTex(\"Source\",2D)=\"white\"{}}"
            + "SubShader{Pass{Cull Off ZWrite Off ZTest Always\nCGPROGRAM\n#pragma target 4.0\n"
            + "#pragma vertex V\n#pragma fragment F\n"
            + "Texture2D _MainTex:register(t3);SamplerState sampler_MainTex:register(s5);"
            + "struct A{float4 p:POSITION;float2 u:TEXCOORD0;};"
            + "struct B{float4 p:SV_POSITION;float2 u:TEXCOORD0;};B V(A a){B b;b.p=a.p;b.u=a.u;return b;}"
            + "float4 F(B b):SV_Target{return _MainTex.Sample(sampler_MainTex,b.u);}\nENDCG\n}}}";

        Shader shader = null;
        Material material = null;
        Texture2D texture = null;
        Mesh mesh = null;
        RenderTexture target = null;
        Texture2D readback = null;
        Texture2D wrongTarget = null;
        var previous = RenderTexture.active;
        try
        {
            shader = ShaderUtil.CreateShaderAsset(source, true);
            material = new Material(shader);
            texture = new Texture2D(64, 64, TextureFormat.RGBA32, true, true);
            texture.SetPixels32(Enumerable.Repeat(new Color32(40, 120, 200, 255), 64 * 64).ToArray());
            texture.Apply(true, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Repeat;
            material.SetTexture("_MainTex", texture);
            wrongTarget = new Texture2D(64, 64, TextureFormat.RGBA32, true, true);
            wrongTarget.Apply(true, false);
            var witness = new JObject();
            result["witness"] = witness;
            result["witness"] = MiniwowBattleSamplerBindings.Build(shader, material, source, witness);
            mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0),
                new Vector3(-1, 1, 0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            target = new RenderTexture(16, 16, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            readback = new Texture2D(16, 16, TextureFormat.RGBAFloat, false, true);
            target.Create();

            int marker = 1;
            string nativePixelShader = null;
            foreach (int level in levels)
            {
                texture.anisoLevel = level;
                string positiveTargetIdentity = null;
                foreach (int route in new[] { 0, 1, 2 })
                {
                    bool withFlags = route != 0;
                    bool negative = route == 2;
                    if (setTarget((negative ? wrongTarget : texture).GetNativeTexturePtr()) != 1)
                        throw new InvalidDataException("Owned texture did not expose a valid D3D11 resource/device.");

                    begin();
                    using (var commands = new CommandBuffer())
                    {
                        commands.SetRenderTarget(target);
                        commands.SetViewport(new Rect(0, 0, 16, 16));
                        commands.ClearRenderTarget(false, true, Color.black);
                        commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
                        if (withFlags)
                            commands.IssuePluginEventAndDataWithFlags(callbackData(), marker,
                                CustomMarkerCallbackFlags.CustomMarkerCallbackDefault, IntPtr.Zero);
                        else
                            commands.IssuePluginEvent(callback(), marker);
                        Graphics.ExecuteCommandBuffer(commands);
                    }
                    RenderTexture.active = target;
                    readback.ReadPixels(new Rect(0, 0, 16, 16), 0, 0, false);
                    readback.Apply(false, false);
                    var text = new StringBuilder(131072);
                    int completed = copy(text, text.Capacity);

                    var captured = new JObject
                    {
                        ["callbackRoute"] = negative ? "WithFlagsWrongTarget"
                            : withFlags ? "WithFlagsDefault" : "IssuePluginEvent",
                        ["expectedMarker"] = marker,
                        ["completedMarker"] = completed,
                        ["requestedTextureAniso"] = level,
                        ["textureGetterAniso"] = texture.anisoLevel,
                        ["requestedFilter"] = texture.filterMode.ToString(),
                        ["quality"] = QualitySettings.anisotropicFiltering.ToString(),
                        ["centerPixel"] = new JArray(readback.GetPixel(8, 8).r, readback.GetPixel(8, 8).g,
                            readback.GetPixel(8, 8).b, readback.GetPixel(8, 8).a)
                    };

                    rows.Add(captured);
                    if (completed != marker)
                        throw new InvalidDataException("Ordered render-thread sampler event did not complete: "
                            + completed);

                    var native = JObject.Parse(text.ToString());
                    captured["native"] = native;
                    if ((bool?)native["truncated"] != false || native["error"] != null)
                        throw new InvalidDataException("Native snapshot is incomplete or truncated.");

                    if ((int)native["marker"] != marker || (int)native["srvCount"] != 128
                        || (int)native["samplerCount"] != 16 || native["resources"].Count() != 128
                        || native["samplers"].Count() != 16 || !(bool)native["contextDeviceMatchesTargetDevice"]
                        || !(bool)native["dataIsNull"] || (bool)native["withData"] != withFlags)
                        throw new InvalidDataException("Native snapshot marker, slots, ABI or device identity "
                            + "mismatched.");

                    var color = readback.GetPixel(8, 8);
                    if (Mathf.Abs(color.r - 40f / 255) > 1e-6f || Mathf.Abs(color.g - 120f / 255) > 1e-6f
                        || Mathf.Abs(color.b - 200f / 255) > 1e-6f || Mathf.Abs(color.a - 1) > 1e-6f)
                        throw new InvalidDataException("Owned draw center pixel did not match the witness texture.");

                    bool matched = native["resources"].Any(slot => (bool)slot["matchedTarget"]);
                    captured["observedExactTarget"] = matched;
                    captured["samplerRegisterAssociationProven"] = false;
                    if (route == 1)
                    {
                        captured["qualifiedSampler"] = MiniwowBattleSamplerBindings.Qualify(
                            (JObject)result["witness"], native, shader, material);
                        captured["samplerRegisterAssociationProven"] = true;
                        string actualPs = (string)native["pixelShaderIdentity"];
                        if (nativePixelShader != null && nativePixelShader != actualPs)
                            throw new InvalidDataException("The same owned pass changed native PS between levels.");

                        nativePixelShader = actualPs;
                        positiveTargetIdentity = (string)native["targetIdentity"];
                    }
                    if (negative)
                    {
                        int textureSlot = (int)result["witness"]["textureSlot"];
                        var actualResource = native["resources"].Single(row => (int)row["slot"] == textureSlot);
                        if ((string)native["pixelShaderIdentity"] != nativePixelShader
                            || (string)native["targetIdentity"] == positiveTargetIdentity
                            || !(bool)actualResource["hasResource"]
                            || (string)actualResource["resourceIdentity"] != positiveTargetIdentity)
                            throw new InvalidDataException("Wrong-target control did not retain the actual "
                                + "owned draw.");

                        bool rejected = false;
                        try
                        {
                            MiniwowBattleSamplerBindings.Qualify((JObject)result["witness"], native, shader, material);
                        }
                        catch (InvalidDataException exception) when (exception.Message
                            == "Exact native target must be unique at the actual compiled texture register.")
                        {
                            rejected = true;
                            captured["expectedRejection"] = exception.Message;
                        }
                        captured["wrongTargetRejected"] = rejected;
                        if (!rejected || matched || !(bool)native["hasPixelShader"])
                            throw new InvalidDataException("Actual wrong-target control did not reject the binding.");
                    }

                    marker++;
                }
            }
        }
        finally
        {
            setTarget(IntPtr.Zero);
            RenderTexture.active = previous;
            if (target)
                target.Release();
            Object.DestroyImmediate(readback);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(shader);
            Object.DestroyImmediate(wrongTarget);
            result["qualityAfter"] = QualitySettings.anisotropicFiltering.ToString();
            result["qualityUnchanged"] = QualitySettings.anisotropicFiltering == qualityBefore;
        }
        if (QualitySettings.anisotropicFiltering != qualityBefore)
            throw new InvalidDataException("Global anisotropic quality changed during the read-only measurement.");

        result["samplerAttributionAccepted"] = true;

        return result;
    }

    /// <summary>Consumes one explicit read-only sampler capture in stopped idle EditMode.</summary>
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
            if ((string)parsed["operation"] != "bindings")
                throw new InvalidDataException("Sampler review accepts only bindings.");

            result["result"] = Capture(parsed, result);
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
