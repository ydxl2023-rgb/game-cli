using System;
using System.IO;
using System.Text.Json;
class Program
{
    static void Main(string[] args)
    {
        var mode = args.Length > 0 ? args[0] : "smoke";
        var results = NavigationBenchmark.Run(mode, Console.WriteLine);
        File.WriteAllText(args.Length > 1 ? args[1] : mode + ".json", JsonSerializer.Serialize(results,
            new JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));
    }
}
