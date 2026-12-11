using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Spine;

/// <summary>Loads atlas metadata only; no GPU texture or Unity process is touched.</summary>
internal sealed class MetadataTextureLoader : TextureLoader
{
    /// <summary>Retains dimensions already provided by original atlas metadata.</summary>
    public void Load(AtlasPage page, string path) { }

    /// <summary>No GPU resource is created or disposed.</summary>
    public void Unload(object texture) { }
}

/// <summary>Inspects actual recovered skeletal color tracks with the installed runtime parser offline.</summary>
internal static class Program
{
    /// <summary>Reads original binary clips and records sampled slot colors without modifying the game.</summary>
    private static void Main(string[] args)
    {
        string root = Path.GetFullPath(args[0]);
        var models = new[] { "hero_20025", "hero_20029", "hero_20033", "moster_1_yezhu",
            "moster_33_heilang", "moster_5_chailangren", "moster_3_chailangren", "moster_37_zhizhu" };
        var records = new List<object>();
        var dataByModel = new Dictionary<string, SkeletonData>();
        foreach (string model in models)
        {
            string folder = Path.Combine(root, "extracted-resources/assets/data/spines", model);
            string atlasPath = Path.Combine(folder, model + ".atlas.txt");
            string binaryPath = Path.Combine(folder, model + ".skel.bytes");
            var atlas = new Atlas(atlasPath, new MetadataTextureLoader());
            var reader = new SkeletonBinary(atlas);
            var data = reader.ReadSkeletonData(binaryPath);
            dataByModel.Add(model, data);
            var clips = new List<object>();
            foreach (var animation in data.Animations)
            {
                if (!new[] { "hit", "evade", "idle", "battle_idle", "attack", "skill", "death" }
                    .Contains(animation.Name)) continue;
                var colors = animation.Timelines.Where(timeline => timeline.GetType().Name.Contains("RGB")
                    || timeline.GetType().Name.Contains("Color") || timeline.GetType().Name.Contains("Alpha"))
                    .Select(timeline => new { type = timeline.GetType().Name, values = timeline.Frames }).ToArray();
                var samples = new List<object>();
                for (int index = 0; index <= 20; index++)
                {
                    float time = animation.Duration * index / 20;
                    var skeleton = new Skeleton(data);
                    skeleton.SetToSetupPose();
                    animation.Apply(skeleton, 0, time, false, null, 1, MixBlend.Replace, MixDirection.In);
                    samples.Add(new { time, skeletonColor = new[] { skeleton.R, skeleton.G, skeleton.B, skeleton.A },
                        slotColors = skeleton.Slots.Select(slot => new { slot.Data.Name,
                            rgba = new[] { slot.R, slot.G, slot.B, slot.A } }).ToArray() });
                }
                clips.Add(new { name = animation.Name, duration = animation.Duration,
                    timelineTypes = animation.Timelines.GroupBy(timeline => timeline.GetType().Name)
                        .ToDictionary(group => group.Key, group => group.Count()), colorTracks = colors, samples });
            }
            records.Add(new { model, spineVersion = data.Version,
                binarySha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(binaryPath))).ToLowerInvariant(),
                atlasSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(atlasPath))).ToLowerInvariant(), clips });
        }
        string output = Path.Combine(root, "tools/first-battle/fidelity/hit-source-audit/source-clips.json");
        File.WriteAllText(output, JsonSerializer.Serialize(new
        {
            scope = "Original skeletal timelines only; not original external Animator, shader or video equivalence",
            models = records
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(new { models = records.Count, output }));
        if (args.Length > 1) CompareActual(args[1], dataByModel);
    }

    /// <summary>Compares actual room slot colors with original clip data at the captured animation time.</summary>
    private static void CompareActual(string path, Dictionary<string, SkeletonData> dataByModel)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var errors = new Dictionary<string, double>();
        var counts = new Dictionary<string, int>();
        int slotsCompared = 0;
        int tintedSkeletons = 0;
        var mismatches = new List<object>();
        foreach (var frame in document.RootElement.EnumerateArray())
            foreach (var actor in frame.GetProperty("actors").EnumerateArray())
            {
                if (actor.GetProperty("skeletonRGBA").EnumerateArray().Any(value => value.GetDouble() != 1))
                    tintedSkeletons++;
                if (actor.GetProperty("track").GetString() != "hit") continue;
                string model = Path.GetFileName(Path.GetDirectoryName(actor.GetProperty("model").GetString()));
                var data = dataByModel[model];
                var expected = new Skeleton(data);
                expected.SetToSetupPose();
                float time = actor.GetProperty("trackTime").GetSingle();
                data.FindAnimation("hit").Apply(expected, 0, time, false, null, 1, MixBlend.Replace, MixDirection.In);
                if (!errors.ContainsKey(model)) { errors.Add(model, 0); counts.Add(model, 0); }
                counts[model]++;
                foreach (var actual in actor.GetProperty("hitSlots").EnumerateArray())
                {
                    string name = actual.GetProperty("name").GetString();
                    var slot = expected.Slots.First(item => item.Data.Name == name);
                    float[] reference = { slot.R, slot.G, slot.B, slot.A };
                    float[] observed = actual.GetProperty("rgba").EnumerateArray().Select(value => value.GetSingle()).ToArray();
                    double difference = reference.Zip(observed, (left, right) => Math.Abs((double)left - right)).Max();
                    errors[model] = Math.Max(errors[model], difference);
                    slotsCompared++;
                    if (difference > .001 && mismatches.Count < 10)
                        mismatches.Add(new { model, name, time, reference, observed, difference });
                }
            }
        string output = Path.Combine(Path.GetDirectoryName(path), "hit-source-comparison.json");
        var report = new
        {
            status = errors.Values.All(value => value < .001) && tintedSkeletons == 0 ? "passed" : "requires-review",
            actualSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),
            sampleCounts = counts, slotsCompared, maximumSlotError = errors, tintedSkeletons, mismatches,
            scope = "Actual observed hit slots at captured animation time versus original byte-identical skeletal input; not video pixel identity"
        };
        File.WriteAllText(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(report));
    }
}
