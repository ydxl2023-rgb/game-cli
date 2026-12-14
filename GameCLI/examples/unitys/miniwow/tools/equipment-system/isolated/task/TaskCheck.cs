using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using Config;

/// <summary>Standalone observer for all original mainline equipment requirements.</summary>
internal sealed class TaskCheck : XPlugin
{
    private static readonly BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly HomeVillageSave save = new HomeVillageSave { heroId = 125, healthPercent = 100 };
    private static readonly BlacksmithEntity forge = new BlacksmithEntity();
    private static readonly Dictionary<int, TaskProgressReported> events = new Dictionary<int, TaskProgressReported>();
    private static readonly TaskCollectionEntity tasks = new TaskCollectionEntity();
    private static readonly HomeVillageEntity village =
        (HomeVillageEntity)FormatterServices.GetUninitializedObject(typeof(HomeVillageEntity));

    public override bool Install() { return true; }
    public override bool Startup() { return true; }
    public override void Shutdown() { }
    public override void Uninstall() { }

    /// <summary>Capture the real task events without loading UI, persistence or reward modules.</summary>
    public override void DispatchEvent<T>(T entity)
    {
        var observation = (object)entity as TaskProgressReported;
        if (observation != null)
            events.Add(observation.taskId, observation);
    }

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }

    private static void Prepare()
    {
        var assembly = typeof(Excel).Assembly;
        Console.WriteLine("Assembly-CSharp MVID=" + assembly.ManifestModule.ModuleVersionId);
        foreach (var field in typeof(Excel).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (!field.IsInitOnly)
                continue;
            string name = char.ToUpperInvariant(field.Name[0]) + field.Name.Substring(1);
            var text = File.ReadAllText("Assets/Data/Jsons/Excels/" + name + ".bytes");
            var table = (IConfigData)JsonConvert.DeserializeObject(text, assembly.GetType("Config." + name));
            Require(table.GetName() == field.Name, name);
            field.SetValue(null, table.GetData());
        }

        var entities = (Dictionary<string, XEntity>)typeof(XEntityManager).GetField("entitys", hidden)
            .GetValue(XEntityManager.GetSingleton());
        entities.Add("TaskCollectionEntity", tasks);
        entities.Add("BlacksmithEntity", forge);
        var plugins = (Dictionary<string, XPlugin>)typeof(XPluginManager).GetField("plugins", hidden)
            .GetValue(XPluginManager.GetSingleton());
        plugins.Add("TaskCheck", new TaskCheck());
        typeof(HomeVillageEntity).GetField("state", hidden).SetValue(village, save);
        typeof(HomeVillageEntity).GetProperty("heroes").SetValue(village, new HeroCollectionEntity(save), null);
    }

    private static void Report()
    {
        events.Clear();
        VillageTaskObservations.ReportEquipment(village);
        Require(events.Count == 104, "unexpected event count " + events.Count);
    }

    private static void Register(JToken source)
    {
        int id = (int)source["TaskID"];
        var config = Excel.taskConfig[id];
        var args = JObject.Parse((string)source["Parameters"]);
        Require(config.TaskConditionType.ToString() == (string)source["Condition"]
            && config.FinishValue == (long)source["Target"]
            && config.Param1 == ((int?)args["Param1"] ?? 0)
            && config.Param2 == ((int?)args["Param2"] ?? 0)
            && config.Param3 == ((int?)args["Param3"] ?? 0), "configuration " + id);
        if (args["List"] != null)
            Require(args["List"].Select(x => (int)x["Id"]).SequenceEqual(
                config.ConditionItems.Select(x => x.Id)), "list filter " + id);
        Require(tasks.Dispatch(id) && !tasks.Dispatch(id), "dispatch " + id);
    }

    private static void Migration(TaskEntity original)
    {
        var config = original.configuration;
        var old = new TaskEntity(config);
        var legacy = JsonConvert.DeserializeObject<TaskReceipt>("{\"progress\":1,\"status\":0}");
        old.Restore(legacy.progress, legacy.status, legacy.forgeBaseline, legacy.forgeCarry);
        Require(!old.Apply(events[config.ID]) && old.ActivateForge(17) && old.forgeCarry == 1,
            "legacy activation " + config.ID);
        var update = new TaskProgressReported { taskId = config.ID, condition = config.TaskConditionType, value = 18 };
        Require(old.Apply(update) && old.progress == 2 && !old.Apply(update), "legacy carry " + config.ID);
        old = Restore(Receipt(old));
        update.value = 19;
        Require(old.Apply(update) && old.status == TaskStatus.Completed, "legacy restore " + config.ID);
        var claimed = new TaskEntity(config);
        claimed.Restore(config.FinishValue, TaskStatus.Claimed);
        Require(!claimed.ActivateForge(20) && !claimed.Apply(update)
            && Restore(Receipt(claimed)).status == TaskStatus.Claimed, "claimed " + config.ID);
        var zero = new TaskEntity(config);
        Require(zero.ActivateForge(0) && Restore(Receipt(zero)).forgeBaseline == 0, "zero baseline " + config.ID);
    }

    private static TaskReceipt Receipt(TaskEntity task)
    {
        return new TaskReceipt {
            id = task.configuration.ID, progress = task.progress, status = task.status,
            forgeBaseline = task.forgeBaseline, forgeCarry = task.forgeCarry
        };
    }

    private static TaskEntity Restore(TaskReceipt receipt)
    {
        var row = JsonConvert.DeserializeObject<TaskReceipt>(JsonConvert.SerializeObject(receipt));
        var task = new TaskEntity(Excel.taskConfig[row.id]);
        task.Restore(row.progress, row.status, row.forgeBaseline, row.forgeCarry);
        return task;
    }

    private static void Main(string[] args)
    {
        Prepare();
        foreach (var row in JArray.Parse(File.ReadAllText(args[0])))
            Register(row);
        var all = tasks.GetTasks();
        Require(all.Count == 104, "mainline count");
        var active = all.Where(t => t.configuration.TaskConditionType == ETaskConditionType.ForgeAnyEquipment).ToList();
        Require(active.Count == 31, "baseline count");
        var shop = save.blacksmith;
        shop.forged[110001] = 17;
        shop.sold[110001] = 6;
        Require(tasks.ActivateForgeTasks(village) && !tasks.ActivateForgeTasks(village), "one activation");
        Report();
        foreach (var task in all)
        {
            Require(!task.Apply(events[task.configuration.ID]) && task.progress == 0,
                "unrelated history " + task.configuration.ID);
        }

        foreach (var task in active)
        {
            Require(task.forgeBaseline == 17, "activation " + task.configuration.ID);
            Migration(task);
        }
        Console.WriteLine("PASS 31 issuance, zero baseline, migration, carry, replay, completed and claimed receipts");
        foreach (var recipe in Excel.blacksmithRecipeConfig.Values)
        {
            if (recipe.Tier == 1 && recipe.Quality == 1 && recipe.Slot == 1)
            {
                shop.forged[recipe.ID] = 3;
                break;
            }
        }
        Require(shop.forged.Values.Sum() == 20, "batch of three");
        foreach (var recipe in Excel.blacksmithRecipeConfig.Values)
            shop.sold[recipe.ID] = 2;
        shop.sold[110003] = 0;
        Report();
        Require(!all.Single(t => t.configuration.ID == 60435).Apply(events[60435]), "wrong listed sale");
        shop.sold[110003] = 1;
        for (int slot = 0; slot < 3; slot++)
        {
            var recipe = Excel.blacksmithRecipeConfig.Values.Where(r => r.Slot == slot)
                .OrderByDescending(r => r.Tier).ThenByDescending(r => r.Quality).First();
            shop.Owners(slot)[125] = new BlacksmithEquipment { id = slot + 1, recipeId = recipe.ID };
            shop.Owners(slot)[999999] = new BlacksmithEquipment { id = slot + 4, recipeId = recipe.ID };
        }
        Require(forge.CountEquippedHeroes(village, 1, 0, -1) == 1, "deduplicate slots and exclude unowned");
        Report();
        var receipts = new TaskCollectionSave();
        foreach (var task in all)
        {
            var cfg = task.configuration;
            var input = events[cfg.ID];
            long expected = cfg.FinishValue;
            if (cfg.TaskConditionType == ETaskConditionType.HeroEquipmentLevel)
            {
                expected = shop.Worn(125).Select(x => Excel.blacksmithRecipeConfig[x.recipeId])
                    .Any(r => r.Tier >= cfg.Param1 && r.Quality >= cfg.Param2
                        && (cfg.Param3 == -1 || r.Slot == cfg.Param3)) ? 1 : 0;
            }
            Require(input.condition == cfg.TaskConditionType && input.param1 == cfg.Param1
                && input.param2 == cfg.Param2 && input.param3 == cfg.Param3, "event shape " + cfg.ID);
            task.Apply(input);
            Require(task.progress == expected && !task.Apply(input), "observation " + cfg.ID);
            var receipt = Receipt(task);
            receipts.tasks.Add(receipt);
            var restored = Restore(receipt);
            Require(!restored.Apply(input) && restored.progress == expected && restored.status == task.status,
                "replay " + cfg.ID);
            Console.WriteLine("PASS " + cfg.ID + " " + cfg.TaskConditionType + " " + expected + "/" + cfg.FinishValue);
        }
        File.WriteAllText(args[1], JsonConvert.SerializeObject(receipts, Formatting.Indented));
        var decoded = JsonConvert.DeserializeObject<TaskCollectionSave>(File.ReadAllText(args[1]));
        Require(decoded.tasks.Count == 104, "receipt count");
        shop.armor.Clear();
        shop.rings.Clear();
        shop.equipped.Clear();
        var probe = new TaskEntity(Excel.taskConfig[60540]);
        probe.Restore(1, TaskStatus.Active);
        var empty = forge.CountEquippedHeroes(village, 1, 0, 1);
        Require(empty == 0 && probe.Apply(new TaskProgressReported {
            taskId = 60540, condition = ETaskConditionType.HeroEquipmentLevel, value = empty, param1 = 1, param3 = 1
        }) && probe.progress == 0, "active removal");
        Console.WriteLine("PASS 104 receipts, active slot removal");
        Console.WriteLine("COMPLETE");
    }
}
