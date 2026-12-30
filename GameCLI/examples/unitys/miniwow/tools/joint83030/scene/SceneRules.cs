using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Config;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Independent process exercising the deployed task and construction methods without opening a profile.</summary>
internal static class SceneRules
{
    /// <summary>Flags used to exercise existing internal domain operations.</summary>
    private const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Read an immutable product table or a natural historical observation.</summary>
    private static JObject Read(string path)
    {
        using (var input = File.OpenRead(path))
        using (var hash = System.Security.Cryptography.SHA256.Create())
            Console.WriteLine("{0} {1}", BitConverter.ToString(hash.ComputeHash(input)).Replace("-", ""), path);

        return JObject.Parse(File.ReadAllText(path));
    }

    /// <summary>Load only the named business table in this process.</summary>
    private static void Load<T>()
    {
        var row = Read("client/Assets/Data/Jsons/Excels/" + typeof(T).Name + "Config.bytes");
        typeof(Excel).GetField((string)row["name"]).SetValue(null, row["data"].ToObject<Dictionary<int, T>>());
    }

    /// <summary>Reject a mismatching ledger or transition.</summary>
    private static void Require(bool actual, string name)
    {
        if (!actual)
            throw new InvalidDataException(name);

        Console.WriteLine("PASS " + name);
    }

    /// <summary>Recover the historical chapter and its complete unedited receipt array.</summary>
    private static TaskCollectionEntity Restore(JObject raw)
    {
        var archive = raw.ToObject<TaskCollectionSave>();
        archive.chapterId = (int)raw["chapter"];
        var tasks = new TaskCollectionEntity();
        typeof(TaskCollectionEntity).GetMethod("RestoreSnapshot", instance).Invoke(tasks, new object[] { archive });
        Require(tasks.GetTrackedTask().configuration.ID == (int)raw["tracked"]
            && tasks.GetTrackedTask().status.ToString() == (string)raw["status"], "tracking " + raw["tracked"] + " " + raw["status"]);

        return tasks;
    }

    /// <summary>Exercise the actual rejected transaction, atomic debit and migration on detached objects.</summary>
    private static void Hospital()
    {
        const string fresh = "tools/chapter-one-closeout/acceptance/final-fresh-01/";
        var input = Read(fresh + "initial-hero-accepted-before-stop.json");
        var tasks = Restore(input);
        var natural = input["save"].ToObject<HomeVillageSave>();
        var entity = new BuildingEntity(natural.buildings);
        var upgrade = typeof(BuildingEntity).GetMethod("Upgrade", instance);
        var status = typeof(BuildingEntity).GetMethod("GetUpgradeStatus", instance);
        var empty = new HomeVillageSave();
        var before = JsonConvert.SerializeObject(empty);
        object[] args = { empty, 60018, tasks, 0 };
        Require((BuildingUpgradeStatus)status.Invoke(entity, args) == BuildingUpgradeStatus.InsufficientMaterials
            && !(bool)upgrade.Invoke(entity, args) && JsonConvert.SerializeObject(empty) == before,
            "empty inventory, rejected with InsufficientMaterials, unchanged DTO");
        args[0] = natural;
        Require((bool)upgrade.Invoke(entity, args) && natural.items[70001] == 18720
            && natural.buildings[60018] == 1 && natural.buildingUpgradeReceipts.SetEquals(new[] { 60018001 }),
            "60018 19000 -> 18720 level 1 receipt 60018001");
        string after = JsonConvert.SerializeObject(natural);
        Require(!(bool)upgrade.Invoke(entity, args) && !(bool)upgrade.Invoke(new BuildingEntity(natural.buildings), args)
            && JsonConvert.SerializeObject(natural) == after, "duplicate rejected before and after reconstruction");
        var legacy = Read(fresh + "before-claim-60101.json");
        Restore(legacy);
        var saved = legacy["save"].ToObject<HomeVillageSave>();
        var restored = new BuildingEntity(saved.buildings);
        var service = restored.GetService(60018);
        Require(saved.items[70001] == natural.items[70001] && saved.buildingUpgradeReceipts.Count == 0
            && saved.buildings[60018] == 1, "legacy repair before upgrade ledger");
        args[0] = saved;
        Require(HospitalEntity.Migrate(saved, service) && !HospitalEntity.Migrate(saved, service)
            && !(bool)upgrade.Invoke(restored, args) && saved.items[70001] == 18720
            && saved.buildings[60018] == 1 && saved.buildingUpgradeReceipts.Count == 0,
            "legacy hospital migrated once, stale repair refused, no historical receipt synthesized");
        foreach (var id in new[] { 60001, 60002, 60102, 60103, 60104, 60105, 60106, 60107, 60108, 60109, 60110 })
            Restore(Read(fresh + "before-claim-" + id + ".json"));
    }

    /// <summary>Use production wait actions and a genuinely unhandled navigation request.</summary>
    private static void Guides()
    {
        var guides = Excel.taskGuideConfig;
        var runner = new TaskGuideRunner(guides);
        Require(runner.Start(1001002), "configured wait accepted");
        runner.Tick(0.4f);
        Require(runner.Start(1001002), "restart same wait");
        runner.Tick(0.3f);
        Require(runner.nodeId == 1001002, "old timer discarded");
        runner.Tick(0.4f);
        Require(runner.nodeId == guides[1001002].NextID, "success edge");
        runner.Cancel();
        runner.Tick(5f);
        Require(runner.nodeId == 0, "cancel stops traversal");
        Require(runner.Start(1000001), "unhandled Navigate issued");
        runner.Tick(0.1f);
        Require(runner.nodeId == guides[1000001].FailureNextID && runner.nodeId == 0,
            "unhandled Navigate follows configured failure terminal");
        runner.Clear();
    }

    /// <summary>Print the actual assembly identity and fail the process on the first mismatch.</summary>
    private static void Main()
    {
        Console.WriteLine("Assembly MVID " + typeof(TaskEntity).Module.ModuleVersionId);
        Load<TaskChapter>();
        Load<TaskSetting>();
        Load<Config.Task>();
        Load<TaskGuide>();
        Load<HomeBuilding>();
        Load<HomeBuildingCost>();
        Load<HomeBuildingLevel>();
        Load<HomeBuildingCondition>();
        Load<HomeBuildingItem>();
        Load<HomeBuildingGoods>();
        Hospital();
        Guides();
    }
}
