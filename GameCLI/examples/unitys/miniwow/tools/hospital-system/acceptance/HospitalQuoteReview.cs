using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Independent actual product quote checks against all original hospital levels.</summary>
public static class HospitalQuoteReview
{
    /// <summary>Exercises actual service resolution on explicitly detached high-level inputs.</summary>
    /// <param name="expectationsPath">Independent original-table expectations under Library.</param>
    /// <param name="outputPath">New raw result file under Library.</param>
    /// <returns>Actual assertions; this is not a natural upgrade, payment or UI run.</returns>
    public static string Verify(string expectationsPath, string outputPath)
    {
        if (RuntimeManager.GetSingleton().QueryRuntime<HomeRuntime>())
            throw new InvalidOperationException("Run detached quotes only from normal Login after Home cleanup.");

        string library = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library"))
            + Path.DirectorySeparatorChar;
        string output = Path.GetFullPath(outputPath);
        if (!output.StartsWith(library, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new InvalidOperationException("Use a new ignored Library output.");

        var expected = JObject.Parse(File.ReadAllText(expectationsPath));
        var targets = ((JArray)expected["expectations"]).Cast<JObject>().ToArray();
        if (!expected.Value<bool>("configurationPassed") || targets.Length != 1050)
            throw new InvalidOperationException("Original-source expectations must cover all1050 valid goods.");

        string key = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
        bool existed = PlayerPrefs.HasKey(key);
        string original = PlayerPrefs.GetString(key);
        if (!existed)
            throw new InvalidOperationException("An exact protected input must already own the village key.");

        var actualRows = new JArray();
        var failures = new JArray();
        var hospital = new HospitalEntity();
        try
        {
            foreach (int level in Enumerable.Range(1, 200))
            {
                var saved = JsonConvert.DeserializeObject<HomeVillageSave>(original);
                saved.buildings[60018] = level;
                PlayerPrefs.SetString(key, JsonConvert.SerializeObject(saved));
                var village = new HomeVillageEntity(0);
                try
                {
                    var medicines = hospital.CaptureServices(village);
                    var rows = targets.Where(row => row.Value<int>("Level") == level).ToArray();
                    if (medicines.Length != rows.Length)
                        failures.Add(new JObject { ["level"] = level, ["field"] = "goods count",
                            ["actual"] = medicines.Length, ["expected"] = rows.Length });

                    for (int index = 0; index < Math.Min(medicines.Length, rows.Length); index++)
                    {
                        var medicine = medicines[index];
                        var row = new JObject
                        {
                            ["Level"] = level,
                            ["Order"] = index,
                            ["MaterialID"] = medicine.materialId,
                            ["ProductID"] = medicine.productId,
                            ["FinalPrice"] = medicine.price,
                            ["UseSeconds"] = medicine.seconds,
                            ["RecoveryPercent"] = medicine.recoveryPercent
                        };

                        actualRows.Add(row);
                        int originalBase = rows[index].Value<int>("OriginalServiceBasePrice");
                        int originalPercent = rows[index].Value<int>("OriginalPricePercent");
                        int originalFormulaPrice = Mathf.RoundToInt(originalBase * (1f + originalPercent / 100f));
                        row["OriginalRuntimeFormulaPrice"] = originalFormulaPrice;
                        row["ForcedFloat32PythonModelPrice"] = rows[index]["FinalPrice"];
                        foreach (string field in new[]
                            { "MaterialID", "ProductID", "FinalPrice", "UseSeconds", "RecoveryPercent" })
                            if (row.Value<decimal>(field) != (field == "FinalPrice"
                                ? originalFormulaPrice : rows[index].Value<decimal>(field)))
                                failures.Add(new JObject { ["level"] = level, ["order"] = index,
                                    ["field"] = field, ["actual"] = row[field], ["expected"] = field == "FinalPrice"
                                        ? (JToken)originalFormulaPrice : rows[index][field] });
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
            hospital.Destroy();
            PlayerPrefs.SetString(key, original);
            PlayerPrefs.Save();
            if (PlayerPrefs.HasKey(key) != existed || PlayerPrefs.GetString(key) != original)
                throw new InvalidOperationException("Detached quote checks did not restore the exact current key.");
        }

        var result = new JObject
        {
            ["passed"] = failures.Count == 0 && actualRows.Count == 1050,
            ["fixtureOnly"] = true,
            ["naturalHighLevelGameplayClaimed"] = false,
            ["levels"] = 200,
            ["rows"] = actualRows,
            ["failures"] = failures,
            ["originalVillageRestoredExactly"] = true,
            ["expectedSourceHashes"] = expected["sources"]
        };

        File.WriteAllText(output, result.ToString());

        return JsonConvert.SerializeObject(new
        {
            passed = result.Value<bool>("passed"),
            levels = 200,
            goods = actualRows.Count,
            failures = failures.Count,
            output,
            fixtureOnly = true,
            originalVillageRestoredExactly = true,
            wholeSystemAccepted = false
        });
    }
}
