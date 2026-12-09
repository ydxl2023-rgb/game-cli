using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Spine;

/// <summary>Supplies original atlas geometry without allocating textures.</summary>
internal sealed class WarningTextureLoader : TextureLoader
{
    /// <summary>Leaves the original atlas dimensions available to the native reader.</summary>
    public void Load(AtlasPage page, string path) { }

    /// <summary>No texture was allocated.</summary>
    public void Unload(object texture) { }
}

/// <summary>Names read from the actual original warning prefab.</summary>
internal static class WarningAnimationNames
{
    /// <summary>Original non-looping banner animation.</summary>
    internal const string animation = "animation";
}

/// <summary>Measures original warning pose timing without calling Unity or modifying frozen delivery.</summary>
internal static class Program
{
    /// <summary>Samples the original clip with its native data scale and target Spine implementation.</summary>
    private static void Main(string[] args)
    {
        string root = Path.GetFullPath(args[0]);
        string folder = Path.Combine(root, "extracted-resources/assets/data/spines/e_ui_bosslaixi_1");
        string binary = Path.Combine(folder, "e_ui_bosslaixi_1.skel.bytes");
        using var asset = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder,
            "e_ui_bosslaixi_1_skeletondata.asset.json")));
        var reader = new SkeletonBinary(new Atlas(Path.Combine(folder,
            "e_ui_bosslaixi_1.atlas.txt"), new WarningTextureLoader()));
        reader.Scale = asset.RootElement.GetProperty("scale").GetSingle();
        var data = reader.ReadSkeletonData(binary);
        var poses = new List<object>();
        float[] times = args.Length > 1 ? JsonSerializer.Deserialize<float[]>(File.ReadAllText(args[1]))
            : Enumerable.Range(0, 121).Select(index => index / 60f).ToArray();
        foreach (float time in times)
        {
            var skeleton = new Skeleton(data);
            var state = new AnimationState(new AnimationStateData(data));
            state.SetAnimation(0, WarningAnimationNames.animation, false);
            state.Update(time);
            state.Apply(skeleton);
            skeleton.UpdateWorldTransform(Skeleton.Physics.None);
            float[] vertices = null;
            skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            poses.Add(new
            {
                time,
                bounds = new[] { x, y, width, height },
                slots = skeleton.DrawOrder.Select(slot => new
                {
                    name = slot.Data.Name,
                    attachment = slot.Attachment?.Name,
                    rgba = new[] { slot.R, slot.G, slot.B, slot.A },
                    boneActive = slot.Bone.Active
                }).ToArray()
            });
        }
        string output = args.Length > 2 ? Path.GetFullPath(args[2])
            : Path.Combine(root, "tools/first-battle/fidelity/presentation-source/native-warning-poses.json");
        if (File.Exists(output)) throw new InvalidOperationException("Preserve earlier pose evidence; select a new output path.");
        File.WriteAllText(output, JsonSerializer.Serialize(new
        {
            scope = "Offline original binary poses using installed native Spine reader; no original external wrapper/render acceptance",
            binarySha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(binary))).ToLowerInvariant(),
            data.Version,
            scale = reader.Scale,
            clips = data.Animations.Select(animation => new { animation.Name, animation.Duration }).ToArray(),
            poses
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(new { output, frames = poses.Count }));
    }
}
