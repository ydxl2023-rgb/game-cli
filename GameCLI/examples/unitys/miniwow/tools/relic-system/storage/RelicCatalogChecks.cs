using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using Excel = Config.Excel;

/// <summary>Runs production rules against installed exports in an empty offline SQLite sandbox.</summary>
internal static partial class RelicStorageChecks
{
    private const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Bind(string root)
    {
        var assembly = typeof(Excel).Assembly;
        Console.WriteLine("MVID=" + assembly.ManifestModule.ModuleVersionId);
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;

            string name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            var data = File.ReadAllText(Path.Combine(root, name + ".bytes"));
            var table = (Config.IConfigData)JsonConvert.DeserializeObject(data, assembly.GetType("Config." + name));
            if (table.GetName() != field.Name)
                throw new InvalidDataException(name);

            field.SetValue(null, table.GetData());
        }
    }

    private static bool Apply(HomeVillageSave next, string operation, int id, int count = 1)
    {
        var assembly = typeof(HomeVillageSave).Assembly;
        object action = Enum.Parse(assembly.GetType("RelicOperation"), operation);
        var apply = assembly.GetType("RelicRecipes").GetMethod("TryApply", flags);
        return (bool)apply.Invoke(null, new object[] { next, action, id, next.relicDraw?.progressRevision ?? 0L, count });
    }

    private static int Modifier(HomeVillageSave village, int id)
    {
        var method = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", flags, null,
            new[] { typeof(HomeVillageSave), typeof(int) }, null);
        var attributes = (BlacksmithAttributes)method.Invoke(null, new object[] { village, 125 });
        attributes.modifiers.TryGetValue(id, out int value);
        return value;
    }

    /// <summary>Use a memory-only foreign pool to test grant validation without editing any receipt.</summary>
    private static void CheckForeignPool()
    {
        var type = typeof(RelicDrawSave).Assembly.GetType("RelicDrawPool");
        var pool = Activator.CreateInstance(type, instance, null, new object[] { 1, 190004, 1 }, null);
        type.GetMethod("AddMaterial", instance).Invoke(pool, new object[] { 70001, 1, 1 });
        var sandbox = new HomeVillageSave { relicDraw = new RelicDrawSave() };
        sandbox.items.Add(190004, 10);
        var args = new object[] { sandbox.relicDraw, sandbox.items, HomeVillageSave.dailyDay, 0L, 10, new Random() };
        Check((bool)type.GetMethod("TryDraw", instance).Invoke(pool, args), "generate foreign pool in memory");
        var validate = type.Assembly.GetType("RelicCatalog").GetMethod("ValidateOwnership", flags);
        Check(!(bool)validate.Invoke(null, new object[] { sandbox.relicDraw }), "reject unconfigured pending grants");
    }

    /// <summary>Pure validation fixtures, never loaded from or saved to a user profile.</summary>
    private static void CheckHistory(Func<RelicDrawSave, bool> valid)
    {
        RelicDrawSave Example(int total, int count, int first)
        {
            var receipt = new RelicDrawReceipt { poolId = 1, cost = count };
            for (int i = 0; i < count; i++)
            {
                receipt.results.Add(i == first ? new RelicDrawResult { relicId = 30001, amount = 1 }
                    : new RelicDrawResult { duplicateId = 30001, itemId = 180001, amount = 30 });
            }

            var data = new RelicDrawSave
            {
                revision = 2, totalDraws = total, lastDay = HomeVillageSave.dailyDay, pending = receipt
            };
            data.owned.Add(30001, new OwnedRelic { quality = 0 });
            return data;
        }

        Check(valid(Example(11, 10, 0)), "first ownership followed by repeat conversions");
        Check(valid(Example(11, 1, -1)), "historical ownership followed by duplicate");
        Check(!valid(Example(11, 10, 1)), "reject duplicate before first ownership");
        Check(!valid(Example(20, 1, -1)), "reject nineteen previous draws in one transaction");
    }

    private static void Catalog(string probabilities)
    {
        Check(Load() == null, "fresh catalog sandbox");
        CheckForeignPool();
        var initial = new HomeVillageSave { heroId = 125, healthPercent = 100 };
        new ExploreEntity().InitializeAreas(initial, DateTime.UtcNow.Ticks);
        initial.items.Add(190004, 21);
        initial.items.Add(190003, 50);
        initial.items.Add(70008, 200);
        initial.items.Add(190009, 600);
        initial.items.Add(180001, 400);
        initial.items.Add(180003, 400);
        initial.items.Add(180004, 400);
        Save(null, initial);

        var village = Load();
        Check(Apply(village, "Synthesize", 30001) && Apply(village, "Synthesize", 30003),
            "first ownership by configured recipes before any draw");
        var validate = typeof(HomeVillageSave).Assembly.GetType("RelicCatalog").GetMethod("ValidateOwnership", flags);
        bool Valid(RelicDrawSave data) => (bool)validate.Invoke(null, new object[] { data });
        CheckHistory(Valid);
        var sample = JsonConvert.DeserializeObject<RelicDrawSave>(JsonConvert.SerializeObject(village.relicDraw));
        Check(Valid(sample), "valid configured ownership");
        var entry = sample.owned[30001];
        entry.level = 31;
        Check(!Valid(sample), "reject invalid level");
        entry.level = 0;
        entry.star = 6;
        Check(!Valid(sample), "reject invalid star");
        entry.star = 0;
        entry.quality++;
        Check(!Valid(sample), "reject mismatched quality");
        entry.quality--;
        sample.owned.Remove(30001);
        sample.owned.Add(int.MaxValue, entry);
        Check(!Valid(sample), "reject unknown identity before index arithmetic");
        Check(Modifier(initial, 4107) == 0 && Modifier(village, 4107) == 140,
            "ownership reaches the equipped hero");
        Check(Modifier(village, 4114) == 100 && Apply(village, "Synthesize", 30004)
            && Modifier(village, 4114) == 300 && Modifier(village, 4113) == 300,
            "complete set contributes once");
        Save(initial, village);
        MiniwowStore.Close();
        var next = Load();
        Check(next.relicDraw.owned.Count == 3 && next.relicDraw.totalDraws == 0,
            "synthesis-only profile after restart");
        Check(!Apply(next, "Convert", 30001) && !Apply(next, "Synthesize", 30001),
            "reject premature conversion and repeat synthesis");
        Check(Apply(next, "Level", 30001) && next.items[190003] == 45, "first resonance payment");
        Check(Modifier(next, 4107) == 166 && Modifier(next, 4107) == 166,
            "resonance replaces previous effect without stacking");
        Check(!Apply(next, "Level", 30001) && next.items[190003] == 45, "map two still locked");

        var assembly = typeof(HomeVillageSave).Assembly;
        var batch = assembly.GetType("RelicRecipes").GetMethod("TryBatch", flags);
        Check((bool)batch.Invoke(null, new object[] { next, new[] { 30001, 30003 }, next.relicDraw.progressRevision }),
            "atomic two-member star payment");
        for (int i = 2; i <= 5; i++)
            Check(Apply(next, "Star", 30001), "star " + i);
        Check(Modifier(next, 4114) == 900, "current star and minimum set tier");
        Check(!Apply(next, "Star", 30001), "reject star above configured maximum");
        long before = next.items[180001];
        Check(Apply(next, "Convert", 30001, 3) && next.items[190006] == 3 && next.items[180001] == before - 3,
            "maximum star surplus conversion");
        Check(Apply(next, "Reset", 30001) && next.items[70008] == 100 && next.items[190003] == 50
            && next.relicDraw.owned[30001].star == 5, "configured refund and preserved star");
        Save(village, next);
        MiniwowStore.Close();
        village = Load();
        next = Load();
        Check(Modifier(next, 4107) == 140 && Modifier(next, 4114) == 900,
            "reset restores base resonance without losing stars or set on reopen");
        Check(Apply(next, "Level", 30001) && !Apply(next, "Reset", 30001)
            && next.items[70008] == 100, "persisted reset cooldown");
        var type = assembly.GetType("RelicCatalog");
        var catalog = Activator.CreateInstance(type, true);
        var chances = type.GetMethod("Chances", instance);
        var lines = File.ReadAllLines(probabilities);
        foreach (int poolId in new[] { 1, 2 })
        {
            var rows = (System.Collections.IEnumerable)chances.Invoke(catalog, new object[] { poolId });
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (object row in rows)
            {
                long Read(string field) => Convert.ToInt64(row.GetType().GetProperty(field, instance).GetValue(row));
                int output = checked((int)Read("outputId"));
                string prefix = poolId + ",";
                string[] fields = Array.Find(lines, line => line.StartsWith(prefix) && line.Split(',')[3] == output.ToString()).Split(',');
                var ratio = fields[11].Split('/');
                int duplicate = fields[1] == "whole" ? Excel.relicDefinitionConfig[output].FragmentID : 0;
                if (!seen.Add(output) || Read("amount") != long.Parse(fields[4]) || Read("duplicateItem") != duplicate
                    || Read("duplicateAmount") != (duplicate == 0 ? 0 : int.Parse(fields[5]))
                    || Read("numerator") * long.Parse(ratio[1]) != Read("denominator") * long.Parse(ratio[0]))
                    throw new InvalidDataException("Incorrect displayed outcome " + output);
            }

            Check(seen.Count == 50 && ReferenceEquals(rows, chances.Invoke(catalog, new object[] { poolId })),
                "probability and duplicate preview matches all 50 rows for pool " + poolId);
        }

        var draw = type.GetMethod("TryDraw", instance);
        var random = new Random();
        long day = HomeVillageSave.dailyDay;
        foreach (int pool in new[] { 1, 2 })
        {
            Check((int)type.GetMethod("TotalWeight", instance).Invoke(catalog, new object[] { pool }) == 10002,
                "pool denominator " + pool);
            foreach (int count in new[] { 1, 10 })
            {
                long revision = next.relicDraw.revision;
                var args = new object[] { pool, next, day, revision, count, random };
                Check((bool)draw.Invoke(catalog, args), "configured draw " + pool + "/" + count);
                Check(!(bool)draw.Invoke(catalog, args), "reject pending batch");
                var receipt = next.relicDraw.pending;
                Check(Valid(next.relicDraw), "accept configured pending grants " + pool + "/" + count);
                foreach (var result in receipt.results)
                {
                    int id = result.relicId > 0 ? result.relicId : result.duplicateId;
                    if (id > 0 && Excel.relicDefinitionConfig[id].PoolID != pool)
                        throw new InvalidDataException("cross-pool award");
                    if (result.duplicateId != 0 && Excel.relicDefinitionConfig[id].Synthesis != result.amount)
                        throw new InvalidDataException("duplicate amount");
                    if (result.duplicateId == 0 && result.amount != 1)
                        throw new InvalidDataException("ordinary amount");
                }

                Save(village, next);
                MiniwowStore.Close();
                village = Load();
                next = Load();
                Check(next.relicDraw.pending.results.Count == count && next.relicDraw.pending.poolId == pool,
                    "reloaded ordered receipt");
                Check((bool)typeof(RelicDrawSave).GetMethod("Acknowledge", instance).Invoke(next.relicDraw,
                    new object[] { revision + 1 }), "close presentation");
                Check(!(bool)draw.Invoke(catalog, new object[] { pool, next, day, revision, count, random }),
                    "reject stale replay");
            }
        }

        Save(village, next);
        Check(Load().items[190004] == 0 && Load().relicDraw.totalDraws == 22,
            "two configured pools, 21 tickets and one free draw");
    }
}
