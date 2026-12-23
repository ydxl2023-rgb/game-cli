using System.Text.Json;
using System.Security.Cryptography;

namespace SnapSurvey;

/// <summary>Exports only aggregate type metadata, aggregate edges and snapshot counters.</summary>
internal static class Program
{
    internal static string Csv(params object[] values) =>
        string.Join(",", values.Select(v => "\"" + v.ToString()!.Replace("\"", "\"\"").ReplaceLineEndings(" ") + "\""));

    private static void Main(string[] args)
    {
        if (args.Length != 2 || !File.Exists(args[0]) || Directory.Exists(args[1]))
            throw new ArgumentException("Supply one local snapshot and a new output directory.");

        string destination = args[1];
        using var file = new Snapshot(args[0]);
        using var raw = File.OpenRead(args[0]);
        var digest = Convert.ToHexString(SHA256.HashData(raw));
        var version = file.Fixed<uint>(0)[0];
        var capture = file.Fixed<uint>(3)[0];
        var nativeNames = file.Names(5);
        var nativeTypes = file.Fixed<int>(7);
        var nativeSizes = file.Fixed<ulong>(13);
        if (nativeTypes.Length != nativeSizes.Length)
            throw new InvalidDataException("Native type and size counts differ.");

        var heap = new Heap(file);
        Directory.CreateDirectory(destination);
        var counts = heap.Export(destination);
        using (var output = File.CreateText(Path.Combine(destination, "native_types.csv")))
        {
            output.WriteLine("type,objects,native_object_bytes");
            var rows = Enumerable.Range(0, nativeTypes.Length).GroupBy(i => nativeTypes[i])
                .Select(g => (t: g.Key, n: g.Count(), b: g.Sum(i => checked((long)nativeSizes[i]))));
            foreach (var row in rows.OrderByDescending(x => x.b))
            {
                string name = row.t >= 0 && row.t < nativeNames.Length ? nativeNames[row.t] : "Unknown";
                output.WriteLine(Csv(name, row.n, row.b));
            }
        }

        counts["native_objects"] = nativeSizes.Length;
        counts["native_object_bytes"] = nativeSizes.Sum(x => checked((long)x));
        var metrics = file.Fixed<ulong>(60);
        string[] keys = ["TotalVirtualMemory", "TotalUsedMemory", "TotalReservedMemory", "TempAllocatorUsedMemory",
            "GraphicsUsedMemory", "AudioUsedMemory", "GcHeapUsedMemory", "GcHeapReservedMemory",
            "ProfilerUsedMemory", "ProfilerReservedMemory", "MemoryProfilerUsedMemory", "MemoryProfilerReservedMemory"];
        var memory = new Dictionary<string,ulong>();
        if (metrics.Length >= keys.Length)
        {
            for (int i = 0; i < keys.Length; i++)
                memory.Add(keys[i], metrics[i]);
        }

        var summary = new { digest, version, capture, counts, memory };
        string json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(destination, "summary.json"), json);
        Console.WriteLine(json);
    }
}
