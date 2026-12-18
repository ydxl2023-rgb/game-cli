using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Replays the shipped assembly against detached R1 archives without a storage or reward receiver.</summary>
internal static class ReviewConsumers
{
    /// <summary>Private instance access needed only to restore an existing snapshot.</summary>
    private const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Runs from the product client with a historical file and a protected route directory.</summary>
    /// <param name="args">Prior snapshot path and isolated route directory.</param>
    public static void Main(string[] args)
    {
        var assembly = typeof(Excel).Assembly;
        Console.WriteLine("Assembly-CSharp MVID={0}", assembly.ManifestModule.ModuleVersionId);
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;

            string name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + ".bytes");
            var table = (IConfigData)JsonConvert.DeserializeObject(text, assembly.GetType("Config." + name));
            if (table.GetName() != field.Name)
                throw new InvalidDataException(name);

            field.SetValue(null, table.GetData());
        }

        var older = Read(args[0], "prior", null);
        foreach (var line in File.ReadLines(Path.Combine(args[1], "transactions.jsonl")))
        {
            var tx = JObject.Parse(line);
            var label = (string)tx["label"];
            if (label != "loaded" && !label.StartsWith("visible-") && label != "restarted")
                continue;

            var file = Path.Combine(args[1], "checkpoints", Path.GetFileName((string)tx["path"]));
            older = Read(file, label, older);
        }
    }

    /// <summary>Checks the authentic snapshot, then discards all detached in-memory objects.</summary>
    /// <param name="path">Exact checkpoint from the retained route.</param>
    /// <param name="label">Business observation label.</param>
    /// <param name="older">Unmodified previous report to test delayed duplicate settlement.</param>
    /// <returns>Current actual report to supply to the next snapshot.</returns>
    private static FightReport Read(string path, string label, FightReport older)
    {
        var input = File.ReadAllBytes(path);
        var hash = SHA256.Create().ComputeHash(input);
        var obj = JObject.Parse(System.Text.Encoding.UTF8.GetString(input));
        var saved = JsonConvert.DeserializeObject<HomeVillageSave>((string)obj["home.homeentity.village"]);
        var rawTasks = (string)obj["task.taskcollectionentity.chapterid"];
        var restored = JsonConvert.DeserializeObject<TaskCollectionSave>(rawTasks);
        var tasks = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", hidden).Invoke(tasks, new object[] { restored });
        var village = (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));
        typeof(HomeVillageEntity).GetField("state", hidden).SetValue(village, saved);
        var entry = new BattleEntryEntity();
        var roster = new HeroCollectionEntity(saved);
        var snapshot = JsonConvert.SerializeObject(saved);
        var current = saved.lastFight;
        string statuses = "";
        foreach (int id in Enumerable.Range(106009, 8))
        {
            var status = entry.Check(Excel.battleEntryConfig[id], tasks, roster, saved.passedStages);
            var expected = saved.passedStages.Contains(id - 1) ? BattleEntryStatus.Available : BattleEntryStatus.Locked;
            if (status != expected)
                throw new InvalidDataException("Unexpected gate for " + id);

            statuses += status == BattleEntryStatus.Available ? "A" : "L";
        }

        bool eligible = village.CanUpgradeSettlement(tasks);
        if (saved.settlementLevel != 16 || eligible != saved.passedStages.Contains(106010))
            throw new InvalidDataException("Settlement gate");
        if (!village.HasFightReceipt(current.attemptId) || village.SettleFight(current))
            throw new InvalidDataException("Duplicate current result");
        if (older != null && (!village.HasFightReceipt(older.attemptId) || village.SettleFight(older)))
            throw new InvalidDataException("Duplicate delayed result");
        if (JsonConvert.SerializeObject(saved) != snapshot)
            throw new InvalidDataException("Duplicate submission modified village");

        Console.WriteLine("{0} {1} {2} gate={3} settlement17={4} duplicate=current:{5} older:{6}",
            label, Path.GetFileName(path), BitConverter.ToString(hash).Replace("-", ""), statuses, eligible,
            current.stageId, older == null ? 0 : older.stageId);
        if (label == "visible-106011" || label == "visible-106012" || label == "visible-106016")
        {
            var explore = new ExploreEntity();
            int steps = label == "visible-106016" ? 2 : 1;
            for (int step = 0; step < steps; step++)
            {
                int id = explore.ReadLevel(saved, 6).ID;
                long before = saved.items[83101];
                long gold = saved.items[70008];
                var result = explore.UpgradeLevel(saved, 6, id);
                int after = explore.ReadLevel(saved, 6).ID;
                bool empty = before == 0;
                var expected = empty ? ExploreUpgradeStatus.Insufficient : ExploreUpgradeStatus.Applied;
                if (id != 53 + step || result != expected || after != id + (empty ? 0 : 1)
                    || saved.items[83101] != before - (empty ? 0 : 1) || saved.items[70008] != gold + (empty ? 0 : 50))
                    throw new InvalidDataException("Unexpected detached upgrade");

                Console.WriteLine("  detached UpgradeLevel={0} row={1}->{2} 83101={3}->{4} 70008={5}->{6}",
                    result, id, after, before, saved.items[83101], gold, saved.items[70008]);
            }
        }
        if (!File.ReadAllBytes(path).SequenceEqual(input))
            throw new InvalidDataException("Checkpoint changed");

        return current;
    }
}
