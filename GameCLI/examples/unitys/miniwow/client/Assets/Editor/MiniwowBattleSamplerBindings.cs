using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

/// <summary>Cross-checks one owned witness pass, its compiled sample registers, and its native draw snapshot.</summary>
public static class MiniwowBattleSamplerBindings
{
    /// <summary>Trusted system compiler remains resident; no downloaded compiler is loaded.</summary>
    private static IntPtr compilerLibrary;

    /// <summary>Disassembles a validated DXBC container synchronously.</summary>
    /// <param name="bytes">Complete compiled DXBC.</param>
    /// <param name="length">Byte count.</param>
    /// <param name="flags">Native disassembly flags.</param>
    /// <param name="comments">Optional native comment pointer.</param>
    /// <param name="blob">Returned owned ID3DBlob.</param>
    /// <returns>Native HRESULT.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int Disassemble(byte[] bytes, UIntPtr length, uint flags, IntPtr comments, out IntPtr blob);

    /// <summary>Reads an ID3DBlob pointer without creating a managed COM wrapper.</summary>
    /// <param name="blob">Live owned blob.</param>
    /// <returns>Blob buffer pointer.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate IntPtr BlobPointer(IntPtr blob);

    /// <summary>Reads the native SIZE_T of an owned blob.</summary>
    /// <param name="blob">Live owned blob.</param>
    /// <returns>Buffer byte count.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate UIntPtr BlobSize(IntPtr blob);

    /// <summary>Releases exactly the reference returned by D3DDisassemble.</summary>
    /// <param name="blob">Live owned blob.</param>
    /// <returns>Remaining COM reference count.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint BlobRelease(IntPtr blob);

    /// <summary>Compiles the same owned Shader/pass used by the subsequent DrawMesh command.</summary>
    /// <param name="shader">Actual owned Shader instance.</param>
    /// <param name="material">Actual owned Material instance passed to DrawMesh.</param>
    /// <param name="source">Exact immutable witness source.</param>
    /// <param name="partial">Response-owned partial evidence survives a rejected compiler/layout result.</param>
    /// <returns>Source, instance, variant, bytecode, and independent texture/sampler register evidence.</returns>
    public static JObject Build(Shader shader, Material material, string source, JObject partial)
    {
        string directory = "Library/GameCLI/BattleSystem/sampler-bindings01/"
            + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");
        Directory.CreateDirectory(directory);
        partial["artifactDirectory"] = directory;
        partial["shaderSourceSha256"] = Hash(Encoding.UTF8.GetBytes(source));
        partial["shaderInstanceId"] = shader.GetInstanceID();
        partial["materialInstanceId"] = material.GetInstanceID();
        File.WriteAllText(Path.Combine(directory, "witness.shader.txt"), source);
        ShaderUtil.CompilePass(material, 0, true);
        var data = ShaderUtil.GetShaderData(shader);
        if (material.shader != shader || !ShaderUtil.IsPassCompiled(material, 0)
            || material.passCount != 1 || material.shaderKeywords.Length != 0
            || data.SubshaderCount != 1 || data.ActiveSubshaderIndex != 0 || data.ActiveSubshader.PassCount != 1)
            throw new InvalidDataException("Witness must keep the same compiled single Shader/pass "
                + "and empty keywords.");

        var pass = data.ActiveSubshader.GetPass(0);
        File.WriteAllText(Path.Combine(directory, "actual-pass-source.txt"), pass.SourceCode);
        var runtime = pass.CompileVariant(ShaderType.Fragment, material.shaderKeywords, ShaderCompilerPlatform.D3D,
            BuildTarget.StandaloneWindows64, Graphics.activeTier, false);
        var external = pass.CompileVariant(ShaderType.Fragment, material.shaderKeywords, ShaderCompilerPlatform.D3D,
            BuildTarget.StandaloneWindows64, Graphics.activeTier, true);
        File.WriteAllBytes(Path.Combine(directory, "unity-variant.bin"), runtime.ShaderData ?? Array.Empty<byte>());
        File.WriteAllBytes(Path.Combine(directory, "external-variant.bin"), external.ShaderData ?? Array.Empty<byte>());
        if (!runtime.Success || !external.Success)
            throw new InvalidDataException("Owned pass variant compilation failed; preserve both outputs.");

        byte[] runtimeDxbc = ExtractDxbc(runtime.ShaderData);
        byte[] externalDxbc = ExtractDxbc(external.ShaderData);
        File.WriteAllBytes(Path.Combine(directory, "unity-variant.dxbc"), runtimeDxbc);
        File.WriteAllBytes(Path.Combine(directory, "external-variant.dxbc"), externalDxbc);
        if (!runtimeDxbc.SequenceEqual(externalDxbc))
            throw new InvalidDataException("Unity-format and external-format compiled DXBC differ; "
                + "do not infer identity.");

        string assembly = ReadAssembly(runtimeDxbc);
        File.WriteAllText(Path.Combine(directory, "fragment.asm"), assembly);
        string[] sampleLines = assembly.Split('\n').Select(line => line.Trim())
            .Where(line => line.StartsWith("sample", StringComparison.Ordinal)).ToArray();
        if (sampleLines.Length != 1 || !Regex.IsMatch(assembly, @"(?m)^\s*ps_4_0\s*$")
            || Regex.IsMatch(assembly, @"(?m)^\s*(if(?:_nz|_z)?|else|endif|switch|loop|call|callc|retc)\b"))
            throw new InvalidDataException("Witness requires exactly one unconditional ps_4_0 sample instruction.");

        var registers = Regex.Match(sampleLines[0], @"^sample\s+.+,\s*t(\d+)(?:\.[xyzw]+)?,\s*s(\d+)\s*$");
        if (!registers.Success || int.Parse(registers.Groups[1].Value) != 3
            || int.Parse(registers.Groups[2].Value) != 5)
            throw new InvalidDataException("Actual compiled sample did not preserve distinct t3 and s5.");

        var bindings = runtime.TextureBindings;
        var externalBindings = external.TextureBindings;
        if (bindings.Length != 1 || externalBindings.Length != 1 || bindings[0].Name != "_MainTex"
            || bindings[0].Index != 3 || bindings[0].SamplerIndex != 5
            || externalBindings[0].Name != bindings[0].Name || externalBindings[0].Index != bindings[0].Index
            || externalBindings[0].SamplerIndex != bindings[0].SamplerIndex)
            throw new InvalidDataException("Both actual pass resource layouts must agree with the compiled "
                + "sample registers.");

        return new JObject
        {
            ["artifactDirectory"] = directory,
            ["shaderSourceSha256"] = Hash(Encoding.UTF8.GetBytes(source)),
            ["actualPassSourceSha256"] = Hash(Encoding.UTF8.GetBytes(pass.SourceCode)),
            ["shaderInstanceId"] = shader.GetInstanceID(),
            ["materialInstanceId"] = material.GetInstanceID(),
            ["materialShaderInstanceId"] = material.shader.GetInstanceID(),
            ["subshaderCount"] = data.SubshaderCount,
            ["activeSubshaderIndex"] = data.ActiveSubshaderIndex,
            ["passCount"] = material.passCount,
            ["drawPassIndex"] = 0,
            ["keywords"] = new JArray(material.shaderKeywords),
            ["enabledGlobalKeywords"] = new JArray(Shader.enabledGlobalKeywords.Select(keyword => keyword.name)),
            ["graphicsTier"] = Graphics.activeTier.ToString(),
            ["compilerPlatform"] = ShaderCompilerPlatform.D3D.ToString(),
            ["compilerTarget"] = BuildTarget.StandaloneWindows64.ToString(),
            ["unityVariantSha256"] = Hash(runtime.ShaderData),
            ["externalVariantSha256"] = Hash(external.ShaderData),
            ["matchedDxbcSha256"] = Hash(runtimeDxbc),
            ["systemDisassemblerPath"] = Path.Combine(Environment.SystemDirectory, "d3dcompiler_47.dll"),
            ["systemDisassemblerSha256"] = Hash(File.ReadAllBytes(
                Path.Combine(Environment.SystemDirectory, "d3dcompiler_47.dll"))),
            ["sampleInstruction"] = sampleLines[0],
            ["textureName"] = bindings[0].Name,
            ["textureSlot"] = bindings[0].Index,
            ["samplerSlot"] = bindings[0].SamplerIndex,
            ["proofMechanism"] = "same-owned-Shader-Material-pass-command-provenance-and-native-snapshot",
            ["directNativePsBytecodeIdentityProven"] = false
        };
    }

    /// <summary>Qualifies independent t/s slots against this draw's live native identity and descriptor.</summary>
    /// <param name="witness">The compiled owned-pass evidence.</param>
    /// <param name="native">The same ordered draw's native snapshot.</param>
    /// <param name="shader">Still-live owned Shader.</param>
    /// <param name="material">Still-live owned DrawMesh Material.</param>
    /// <returns>One qualified descriptor with explicit independent register association.</returns>
    public static JObject Qualify(JObject witness, JObject native, Shader shader, Material material)
    {
        if (shader.GetInstanceID() != (int)witness["shaderInstanceId"]
            || material.GetInstanceID() != (int)witness["materialInstanceId"] || material.shader != shader
            || material.shaderKeywords.Length != 0 || material.passCount != 1
            || Graphics.activeTier.ToString() != (string)witness["graphicsTier"]
            || ShaderUtil.GetShaderData(shader).ActiveSubshaderIndex != 0
            || !(bool)native["withData"] || !(bool)native["hasPixelShader"]
            || !(bool)native["contextDeviceMatchesTargetDevice"] || (int)native["contextType"] != 0)
            throw new InvalidDataException("Owned Shader/material/pass or actual native PS/context "
                + "provenance changed.");

        int textureSlot = (int)witness["textureSlot"];
        int samplerSlot = (int)witness["samplerSlot"];
        var resources = native["resources"].Where(row => (bool)row["matchedTarget"]).ToArray();
        if (resources.Length != 1 || (int)resources[0]["slot"] != textureSlot
            || !(bool)resources[0]["hasResource"]
            || (string)resources[0]["resourceIdentity"] != (string)native["targetIdentity"])
            throw new InvalidDataException("Exact native target must be unique at the actual compiled "
                + "texture register.");

        var sampler = native["samplers"].Single(row => (int)row["slot"] == samplerSlot);
        if (!(bool)sampler["hasSampler"] || (int)sampler["filter"] != 85
            || (int)sampler["maxAnisotropy"] <= 1 || (int)sampler["maxAnisotropy"] > 16)
            throw new InvalidDataException("The compiled sample's independent sampler register is "
                + "unavailable or unsupported.");

        var qualified = (JObject)sampler.DeepClone();
        qualified["textureSlot"] = textureSlot;
        qualified["samplerSlot"] = samplerSlot;
        qualified["pixelShaderIdentity"] = (string)native["pixelShaderIdentity"];
        qualified["targetIdentity"] = (string)native["targetIdentity"];
        qualified["compiledDxbcSha256"] = (string)witness["matchedDxbcSha256"];
        qualified["directNativePsBytecodeIdentityProven"] = false;

        return qualified;
    }

    /// <summary>Loads only the compiler at the actual Windows system path.</summary>
    /// <param name="path">Absolute system path.</param>
    /// <returns>Resident module handle.</returns>
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryW(string path);

    /// <summary>Looks up the documented disassembly export.</summary>
    /// <param name="module">Resident system compiler.</param>
    /// <param name="name">Exact export name.</param>
    /// <returns>Export pointer.</returns>
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);

    /// <summary>Finds exactly one structurally valid, bounded DXBC container in Unity's platform bytecode.</summary>
    /// <param name="bytes">Compiler-owned platform bytecode.</param>
    /// <returns>The unique validated complete DXBC.</returns>
    private static byte[] ExtractDxbc(byte[] bytes)
    {
        if (bytes == null || bytes.Length < 36 || bytes.Length > 4194304)
            throw new InvalidDataException("Unexpected compiled witness bytecode size.");

        var found = new List<byte[]>();
        for (int start = 0; start <= bytes.Length - 36; start++)
        {
            if (Encoding.ASCII.GetString(bytes, start, 4) != "DXBC")
                continue;

            uint size = BitConverter.ToUInt32(bytes, start + 24);
            uint chunks = BitConverter.ToUInt32(bytes, start + 28);
            if (chunks < 1 || chunks > 64 || size < 32 + chunks * 4 || size > bytes.Length - start)
                continue;

            var ranges = new List<Tuple<uint, uint>>();
            int programs = 0;
            bool valid = true;
            for (int index = 0; index < chunks; index++)
            {
                uint offset = BitConverter.ToUInt32(bytes, start + 32 + index * 4);
                if (offset < 32 + chunks * 4 || offset > size - 8)
                {
                    valid = false;
                    break;
                }
                uint length = BitConverter.ToUInt32(bytes, start + (int)offset + 4);
                if (length > size - offset - 8 || ranges.Any(range => offset < range.Item2
                    && offset + length + 8 > range.Item1))
                {
                    valid = false;
                    break;
                }
                string kind = Encoding.ASCII.GetString(bytes, start + (int)offset, 4);
                if (kind == "SHDR" || kind == "SHEX")
                    programs++;

                ranges.Add(Tuple.Create(offset, offset + length + 8));
            }
            if (!valid || programs != 1)
                continue;

            var container = new byte[(int)size];
            Buffer.BlockCopy(bytes, start, container, 0, container.Length);
            found.Add(container);
        }
        if (found.Count != 1)
            throw new InvalidDataException("Expected exactly one valid compiled DXBC container; no guessed decoding.");

        return found[0];
    }

    /// <summary>Reads assembly using only the documented system disassembler and balanced ID3DBlob ownership.</summary>
    /// <param name="bytes">Validated complete DXBC.</param>
    /// <returns>Bounded actual assembly text.</returns>
    private static string ReadAssembly(byte[] bytes)
    {
        if (compilerLibrary == IntPtr.Zero)
            compilerLibrary = LoadLibraryW(Path.Combine(Environment.SystemDirectory, "d3dcompiler_47.dll"));

        if (compilerLibrary == IntPtr.Zero)
            throw new InvalidDataException("System D3D compiler could not be loaded.");

        var disassemble = Marshal.GetDelegateForFunctionPointer<Disassemble>(
            GetProcAddress(compilerLibrary, "D3DDisassemble"));
        IntPtr blob;
        int result = disassemble(bytes, (UIntPtr)bytes.Length, 0, IntPtr.Zero, out blob);
        if (blob == IntPtr.Zero)
            throw new InvalidDataException("D3DDisassemble did not return a blob: " + result);

        IntPtr table = Marshal.ReadIntPtr(blob);
        var release = Marshal.GetDelegateForFunctionPointer<BlobRelease>(Marshal.ReadIntPtr(table, IntPtr.Size * 2));
        try
        {
            if (result < 0)
                throw new InvalidDataException("D3DDisassemble failed: " + result);

            var pointer = Marshal.GetDelegateForFunctionPointer<BlobPointer>(
                Marshal.ReadIntPtr(table, IntPtr.Size * 3));
            var size = Marshal.GetDelegateForFunctionPointer<BlobSize>(Marshal.ReadIntPtr(table, IntPtr.Size * 4));
            ulong length = size(blob).ToUInt64();
            if (length < 1 || length > 262144)
                throw new InvalidDataException("Unexpected disassembly size.");

            return Marshal.PtrToStringAnsi(pointer(blob), (int)length).TrimEnd('\0');
        }
        finally
        {
            release(blob);
        }
    }

    /// <summary>Records byte identity without equating compiled data to a native PS pointer.</summary>
    /// <param name="bytes">Exact owned source or compiled bytes.</param>
    /// <returns>Lowercase SHA256.</returns>
    private static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
    }
}
