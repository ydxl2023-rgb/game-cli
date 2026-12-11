using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>Independent detached runtime quotes for all original200 inn levels.</summary>
public static class InnQuoteMatrixReview
{
    /// <summary>Calls actual CaptureServices against declared level inputs and original-table expectations.</summary>
    /// <param name="expectationsPath">Ignored file produced independently from recovered original tables.</param>
    /// <param name="outputPath">New ignored raw runtime quote report.</param>
    /// <returns>Counts and actual assertion results, without a natural gameplay or UI claim.</returns>
    public static string Verify(string expectationsPath, string outputPath)
    {
        if (RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>())
            throw new InvalidOperationException("Run detached quote checks from normal Login after Home cleanup.");

        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        string output = Path.GetFullPath(outputPath);
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a new Library quote report.");

        var expected = JObject.Parse(File.ReadAllText(expectationsPath));
        var rows = ((JArray)expected["expectations"]).Cast<JObject>().ToArray();
        if (rows.Length != 1050 || !expected.Value<bool>("configurationPassed"))
            throw new InvalidOperationException("Original-source expectations must cover all1050 valid rows.");

        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        bool existed = PlayerPrefs.HasKey(key);
        string original = PlayerPrefs.GetString(key);
        if (!existed)
            throw new InvalidOperationException("The scoped input must already own its saved village.");

        var actualRows = new JArray();
        var failures = new JArray();
        var inn = new InnEntity();
        try
        {
            foreach (int level in Enumerable.Range(1, 200))
            {
                var saved = JsonConvert.DeserializeObject<HomeVillageSave>(original);
                saved.buildings[60017] = level;
                PlayerPrefs.SetString(key, JsonConvert.SerializeObject(saved));
                var village = new HomeVillageEntity(0);
                try
                {
                    var foods = inn.CaptureServices(village);
                    var targets = rows.Where(row => row.Value<int>("Level") == level).ToArray();
                    if (foods.Length != targets.Length)
                        failures.Add(new JObject { ["level"] = level, ["field"] = "recipe count",
                            ["expected"] = targets.Length, ["actual"] = foods.Length });

                    for (int index = 0; index < Math.Min(foods.Length, targets.Length); index++)
                    {
                        var food = foods[index];
                        var target = targets[index];
                        var actual = new JObject { ["Level"] = level, ["Order"] = index,
                            ["MaterialID"] = food.materialId, ["ProductID"] = food.productId,
                            ["FinalPrice"] = food.price, ["UseSeconds"] = food.seconds,
                            ["RecoveryPercent"] = food.recoveryPercent };
                        actualRows.Add(actual);
                        foreach (string field in new[] { "MaterialID", "ProductID", "FinalPrice", "UseSeconds", "RecoveryPercent" })
                            if (actual.Value<decimal>(field) != target.Value<decimal>(field))
                                failures.Add(new JObject { ["level"] = level, ["order"] = index,
                                    ["field"] = field, ["expected"] = target[field], ["actual"] = actual[field] });
                    }
                }
                finally
                {
                    village.Destroy();
                }
            }
        }
        finally
        {
            inn.Destroy();
            PlayerPrefs.SetString(key, original);
            PlayerPrefs.Save();
            if (PlayerPrefs.HasKey(key) != existed || PlayerPrefs.GetString(key) != original)
                throw new InvalidOperationException("Detached quote fixture did not restore the exact current village key.");
        }

        var report = new JObject { ["passed"] = failures.Count == 0 && actualRows.Count == 1050,
            ["fixtureOnly"] = true, ["naturalGameplayClaimed"] = false, ["levels"] = 200,
            ["rows"] = actualRows, ["failures"] = failures, ["originalVillageRestoredExactly"] = true,
            ["expectedSourceHashes"] = expected["sources"] };
        File.WriteAllText(output, report.ToString());

        return JsonConvert.SerializeObject(new { passed = (bool)report["passed"], levels = 200,
            quotes = actualRows.Count, failures = failures.Count, output, originalVillageRestoredExactly = true,
            fixtureOnly = true, completeSystemAccepted = false });
    }
}
