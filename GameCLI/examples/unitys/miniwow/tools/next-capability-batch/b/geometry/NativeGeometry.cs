using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Spine;

/// <summary>Loads only original atlas metadata without allocating Unity resources.</summary>
internal sealed class LayoutTextureLoader : TextureLoader
{
    /// <summary>Original atlas dimensions suffice for the offline bounds calculation.</summary>
    /// <param name="page">Original atlas page metadata.</param>
    /// <param name="path">Unused texture path; this reader allocates no texture.</param>
    public void Load(AtlasPage page, string path) { }

    /// <summary>No texture was allocated by this reader.</summary>
    /// <param name="texture">Unused texture object.</param>
    public void Unload(object texture) { }
}

/// <summary>Measures source skeletal geometry without touching the live Unity Editor.</summary>
internal static class Program
{
    /// <summary>Records setup bounds and source clip durations for the selected original hero model.</summary>
    /// <param name="args">Explicit product root.</param>
    private static void Main(string[] args)
    {
        string root = Path.GetFullPath(args[0]);
        string[] models = { "hero_20038" };
        var records = new List<object>();
        foreach (string model in models)
        {
            string folder = Path.Combine(root, "extracted-resources/assets/data/spines", model);
            string binaryPath = Path.Combine(folder, model + ".skel.bytes");
            string assetPath = Path.Combine(folder, model + "_skeletondata.asset.json");
            using var asset = JsonDocument.Parse(File.ReadAllText(assetPath));
            float scale = asset.RootElement.GetProperty("scale").GetSingle();
            var reader = new SkeletonBinary(new Atlas(
                Path.Combine(folder, model + ".atlas.txt"), new LayoutTextureLoader()));
            reader.Scale = scale;
            var data = reader.ReadSkeletonData(binaryPath);
            var skeleton = new Skeleton(data);
            skeleton.SetToSetupPose();
            skeleton.UpdateWorldTransform(Skeleton.Physics.None);
            float[] vertices = null;
            skeleton.GetBounds(out float x, out float y, out float width, out float height, ref vertices);
            records.Add(new
            {
                model,
                spineVersion = data.Version,
                binarySha256 = Convert.ToHexString(SHA256.HashData(
                    File.ReadAllBytes(binaryPath))).ToLowerInvariant(),
                skeletonDataAssetSha256 = Convert.ToHexString(SHA256.HashData(
                    File.ReadAllBytes(assetPath))).ToLowerInvariant(),
                scale,
                bounds = new[] { x, y, width, height },
                clips = data.Animations.Select(animation => new {
                    name = animation.Name,
                    duration = animation.Duration
                }).ToArray()
            });
        }
        string output = Path.Combine(root, "tools/next-capability-batch/b/hero138-bounds.json");
        File.WriteAllText(output, JsonSerializer.Serialize(new
        {
            scope = "Recovered original geometry with source SkeletonData scale and current offline Spine reader; "
                + "external ModelGroup behavior unproven",
            models = records
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(new { output, models = records.Count }));
    }
}
