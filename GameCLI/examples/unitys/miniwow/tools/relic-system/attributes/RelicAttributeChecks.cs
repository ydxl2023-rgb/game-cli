using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Excel = Config.Excel;

/// <summary>In-memory checks against a compiled offline client and product exports.</summary>
internal static class RelicAttributeChecks
{
    private const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;

    private const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;

    private static void Require(bool condition, string label)
    {
        if (!condition)
            throw new InvalidDataException(label);
    }

    private static void Bind(string root)
    {
        var assembly = typeof(Excel).Assembly;
        Console.WriteLine("MVID=" + assembly.ManifestModule.ModuleVersionId);
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;

            string type = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            string data = File.ReadAllText(Path.Combine(root, type + ".bytes"));
            var table = (Config.IConfigData)JsonConvert.DeserializeObject(data, assembly.GetType("Config." + type));
            Require(table.GetName() == field.Name, type);
            field.SetValue(null, table.GetData());
        }
    }

    private static void Draw(HomeVillageSave village)
    {
        var type = typeof(RelicDrawSave).Assembly.GetType("RelicDrawPool", true);
        var pool = Activator.CreateInstance(type, instance, null, new object[] { 1, 190004, 1 }, null);
        var add = type.GetMethod("AddRelic", instance);
        foreach (var row in Excel.relicDefinitionConfig.Values)
        {
            add.Invoke(pool, new object[] { row.Quality, row.ID, row.FragmentID, row.Synthesis, 1, 1, 0 });
        }

        var random = new Random();
        var draw = type.GetMethod("TryDraw", instance);
        var acknowledge = typeof(RelicDrawSave).GetMethod("Acknowledge", instance);
        var save = new RelicDrawSave();
        village.relicDraw = save;
        village.items.Add(190004, 5000);
        long day = HomeVillageSave.dailyDay;
        while (save.owned.Count < Excel.relicDefinitionConfig.Count)
        {
            Require((bool)draw.Invoke(pool, new object[] { save, village.items, day, save.revision, 10, random }),
                "Synthetic batch failed");
            Require((bool)acknowledge.Invoke(save, new object[] { save.revision }), "Receipt acknowledgement");
        }

        Console.WriteLine($"PASS synthetic whole-only pool: {save.owned.Count} distinct in {save.totalDraws} draws");
    }

    private static BlacksmithAttributes Read(HomeVillageSave village, int id)
    {
        var read = typeof(BlacksmithEntity).GetMethod("CaptureAttributes", hidden, null,
            new[] { typeof(HomeVillageSave), typeof(int) }, null);

        return (BlacksmithAttributes)read.Invoke(null, new object[] { village, id });
    }

    private static void Verify(HomeVillageSave village, int hero, int trade)
    {
        var expected = new Dictionary<int, int>();
        void Include(List<int> ids, List<int> values)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                var row = Excel.relicAttributeConfig[ids[i]];
                if (row.Trade != 999 && row.Trade != trade)
                    continue;

                expected.TryGetValue(row.TypeID, out int value);
                expected[row.TypeID] = checked(value + values[i]);
            }
        }

        foreach (var row in Excel.relicLevelConfig.Values.Where(r => r.Level == 0))
            Include(row.AttributeIDs, row.AttributeValues);
        foreach (var row in Excel.relicStarConfig.Values.Where(r => r.Star == 0))
            Include(row.AttributeIDs, row.AttributeValues);
        foreach (var row in Excel.relicSetEffectConfig.Values.Where(r => r.Star == 0))
            if (Excel.relicSetConfig[row.SetID].RequiredDay <= 1)
                Include(row.AttributeIDs, row.AttributeValues);

        var full = Read(village, hero);
        var resolve = typeof(BlacksmithEntity).GetMethod("ModifierType", hidden);
        var actual = full.modifiers.GroupBy(kv => (int)resolve.Invoke(null, new object[] { kv.Key }))
            .ToDictionary(g => g.Key, g => g.Sum(kv => kv.Value));
        Require(expected.OrderBy(p => p.Key).SequenceEqual(actual.OrderBy(p => p.Key)), "Type totals " + trade);
        var scalar = typeof(BlacksmithEntity).GetMethod("ReadEquippedHealth", hidden);
        long health = (long)scalar.Invoke(null, new object[] { village, hero });
        Require(health == full.baseHealth + full.equipmentHealth, "Health path " + trade);
        Require(Read(village, hero).power == full.power, "Repeated query changed power");
        Console.WriteLine($"PASS trade={trade} hero={hero} types={actual.Count} health={health} power={full.power}");
    }

    private static ExploreHuntingSave Hunt(HomeVillageSave village)
    {
        var hunt = typeof(FightResolver).GetMethod("ResolveHunting", hidden);
        var result = (ExploreHuntingSave)hunt.Invoke(null,
            new object[] { village, village.heroId, Excel.exploreDispatchEventConfig[1], "attribute-review" });
        var lane = result.report.formation.Single();
        Require(lane.encounters.Single().rounds.Count > 0, "Missing combat rounds");
        var actor = lane.members.Single();
        Console.WriteLine($"Hunt hero={actor.ownedHeroId} HP={actor.maxHealth} ATK={actor.attack} DEF={actor.armor}");

        return result;
    }

    private static void Main(string[] args)
    {
        Bind(args[0]);
        var village = new HomeVillageSave { heroId = 125, healthPercent = 100 };
        var before = Hunt(village);
        Draw(village);
        var trades = Excel.blacksmithHeroConfig.Values.Where(r => Excel.heroGrowthConfig.ContainsKey(r.ID))
            .GroupBy(r => r.Trade).ToArray();
        Require(trades.Length == 5, "Missing trade");
        foreach (var group in trades)
            Verify(village, group.First().ID, group.Key);

        var after = Hunt(village);
        var first = before.report.formation.Single().members.Single();
        var second = after.report.formation.Single().members.Single();
        Require(second.attack > first.attack && second.maxHealth > first.maxHealth && second.armor > first.armor,
            "Battle attributes did not increase");
        Require(before.attributes.modifiers.Count == 0, "Frozen opening changed");
        Console.WriteLine("PASS offline hunting resolver before/after and unchanged earlier snapshot");
    }
}
