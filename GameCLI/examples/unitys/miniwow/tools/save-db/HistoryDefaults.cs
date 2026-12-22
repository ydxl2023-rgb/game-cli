using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Compares original token values and verifies additions against current model defaults.</summary>
internal static class HistoryDefaults
{
    /// <summary>Counts properties introduced by model evolution.</summary>
    private static int additions;

    /// <summary>Rejects dropped or altered source values, including array order.</summary>
    /// <param name="source">Original input tree.</param>
    /// <param name="actual">Re-exported tree after an independent reopen.</param>
    private static void Compare(JToken source, JToken actual)
    {
        if (actual == null || actual.Type != source.Type)
            throw new InvalidDataException("Missing or retyped field " + source.Path);

        if (source is JObject map)
        {
            foreach (var property in map.Properties())
                Compare(property.Value, actual[property.Name]);

            foreach (var property in ((JObject)actual).Properties())
            {
                if (map.Property(property.Name) != null)
                    continue;

                additions++;
                Console.WriteLine("added " + property.Path + " " + property.Value.Type);
            }
        }
        else if (source is JArray entries)
        {
            if (entries.Count != ((JArray)actual).Count)
                throw new InvalidDataException("Array size changed " + source.Path);

            for (int i = 0; i < entries.Count; i++)
                Compare(entries[i], actual[i]);
        }
        else if (!JToken.DeepEquals(source, actual))
            throw new InvalidDataException("Changed value " + source.Path);
    }

    /// <summary>Checks every source field and validates all defaults against the product type.</summary>
    /// <typeparam name="T">Current model.</typeparam>
    /// <param name="directory">Isolated checkpoint.</param>
    /// <param name="key">Logical field.</param>
    private static void Document<T>(string directory, string key)
    {
        var raw = File.ReadAllText(Path.Combine(directory, key + ".json"));
        var actual = JObject.Parse(MiniwowStore.Export(key));
        Compare(JObject.Parse(raw), actual);
        var expected = JObject.Parse(JsonConvert.SerializeObject(JsonConvert.DeserializeObject<T>(raw)));
        if (!JToken.DeepEquals(expected, actual))
            throw new InvalidDataException("Mismatch after applying defaults " + key);

        Console.WriteLine("PASS original and typed defaults " + key);
    }

    /// <summary>Runs offline only on an existing isolated database.</summary>
    /// <returns>Process status.</returns>
    private static int Main()
    {
        var directory = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        if (!MiniwowStore.isolated || !File.Exists(Path.Combine(directory, "miniwow.db")))
            return 2;

        try
        {
            Document<HomeVillageSave>(directory, "home.homeentity.village");
            Document<TaskCollectionSave>(directory, "task.taskcollectionentity.chapterid");
            const string key = "home.homeentity.opening";
            if (MiniwowStore.Export(key) != File.ReadAllText(Path.Combine(directory, key + ".txt")))
                throw new InvalidDataException("Opening changed");

            Console.WriteLine("PASS opening additions=" + additions);

            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);

            return 1;
        }
        finally
        {
            MiniwowStore.Close();
        }
    }
}
