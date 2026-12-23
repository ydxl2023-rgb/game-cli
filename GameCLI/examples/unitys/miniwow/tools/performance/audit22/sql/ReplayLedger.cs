#if !MINIWOW_OFFLINE || !UNITY_EDITOR
#error Offline isolated builds only.
#endif
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Oathx.Entity;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>Bind the normal entity projections on top of a verified imported ledger.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Install actors' data owners without advancing clocks or changing progress.</summary>
    internal void BindOwners()
    {
        configuration = Config.Excel.villageSettingConfig[1];
        buildings = new BuildingEntity(state.buildings);
        heroes = new HeroCollectionEntity(state);
    }
}

/// <summary>Replay adjacent immutable ledger states with no time or progression fabrication.</summary>
internal static class ReplayLedger
{
    /// <summary>Temporary import marker timestamps.</summary>
    private static readonly long[] ticks = new long[16];

    /// <summary>Current-thread allocation totals at import boundaries.</summary>
    private static readonly long[] bytes = new long[16];

    /// <summary>Place a timestamp in a private compilation of the storage code.</summary>
    /// <param name="index">Source-order marker index.</param>
    internal static void Mark(int index)
    {
        ticks[index] = Stopwatch.GetTimestamp();
        bytes[index] = GC.GetAllocatedBytesForCurrentThread();
    }

    /// <summary>Load exported table bytes via the application's generated contract.</summary>
    /// <param name="directory">Current config directory.</param>
    private static void LoadConfig(string directory)
    {
        var fields = typeof(Config.Excel).GetFields().Where(f => f.IsStatic && f.IsInitOnly).ToDictionary(f => f.Name);
        var loaded = new HashSet<string>();
        foreach (string path in Directory.GetFiles(directory, "*.bytes", SearchOption.AllDirectories))
        {
            var type = typeof(Config.Excel).Assembly.GetType("Config." + Path.GetFileNameWithoutExtension(path));
            if (type == null || !typeof(Config.IConfigData).IsAssignableFrom(type))
                continue;

            var table = (Config.IConfigData)JsonConvert.DeserializeObject(Encoding.UTF8.GetString(File.ReadAllBytes(path)), type);
            var field = fields[table.GetName()];
            var data = table.GetData();
            if (!field.FieldType.IsInstanceOfType(data) || !loaded.Add(field.Name))
                throw new InvalidDataException(field.Name);

            field.SetValue(null, data);
        }

        if (loaded.Count != fields.Count)
            throw new InvalidDataException("Configuration incomplete");
    }

    /// <summary>Record a transaction, excluding offline staging and verification.</summary>
    /// <param name="name">Checkpoint pair label.</param>
    /// <param name="index">Independent repetition.</param>
    /// <param name="action">Original synchronous operation.</param>
    private static void Measure(string name, int index, Action action)
    {
        var db = MiniwowStore.connection;
        long queries = db.queryCount;
        long writes = db.writeCount;
        long committed = db.commitTicks;
        long wall = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        int gc = GC.CollectionCount(0);
        long initial = GC.GetAllocatedBytesForCurrentThread();
        long begin = Stopwatch.GetTimestamp();
        action();
        long elapsed = Stopwatch.GetTimestamp() - begin;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - initial;
        int collections = GC.CollectionCount(0) - gc;
        Console.WriteLine(string.Join(",", "sample", name, index, elapsed, Stopwatch.Frequency, allocated, collections,
            db.queryCount - queries, db.writeCount - writes, db.commitTicks - committed, wall));
    }

    /// <summary>Exercise common projections separately from ledger writes.</summary>
    /// <param name="key">Source case.</param>
    /// <param name="village">Bound village owner.</param>
    /// <param name="source">Unchanged input ledger.</param>
    private static void Inspect(string key, HomeVillageEntity village, HomeVillageSave source)
    {
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        var health = village.MeasureFork(VillageWrite.Core);
        int[] heroes = village.heroes.GetHeroIds();
        for (int i = -5; i < 60; i++)
        {
            Measure(key + ".Routes", i, () => village.CaptureRoutes());
            Measure(key + ".CanDispatch", i, () => explore.NeedsDispatchUpdate(source, false, DateTime.UtcNow.Ticks));
            Measure(key + ".CaptureRecruit", i, () => village.CaptureCallView());
            Measure(key + ".CandidateHospital", i, () => village.MeasureFork(
                VillageWrite.Hospital | VillageWrite.Building | VillageWrite.Daily));
            Measure(key + ".CandidateInn", i, () => village.MeasureFork(
                VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily));
            Measure(key + ".ReadMaxHealthAll", i, () =>
            {
                foreach (int id in heroes)
                    HeroEntity.ReadMaxHealth(source, id);
            });
            Measure(key + ".MigrateHealth", i, () => HeroEntity.MigrateHealth(health));
            Measure(key + ".ReadHealthPercentAll", i, () =>
            {
                foreach (int id in heroes)
                    HeroEntity.ReadHealthPercent(source, id);
            });
            Measure(key + ".Taxes", i, () => village.CapturePendingTaxes());
            Measure(key + ".InnHospitalSix", i, () =>
            {
                for (int k = 0; k < 2; k++)
                {
                    village.CaptureInnVisits().ToDictionary(v => v.heroId);
                    village.CaptureHospitalVisits().ToDictionary(v => v.heroId);
                }
                village.CaptureInnVisits();
                village.CaptureHospitalVisits();
            });
            Measure(key + ".GrantCandidate", i, () => village.MeasureFork(VillageWrite.Rewards | VillageWrite.Recruit
                | VillageWrite.Trial | VillageWrite.Arena | VillageWrite.Tower | VillageWrite.Statue | VillageWrite.Daily));
            Measure(key + ".RestoreHeroes", i, () => village.heroes.Restore(source));
            Measure(key + ".HeroCards", i, () => village.CaptureHeroCards());
            Measure(key + ".EquipmentView", i, () => village.CaptureEquipmentView());
            Measure(key + ".Deployment", i, () => village.CaptureDeployment(out _));
        }
    }

    /// <summary>Recompute a recorded fixed formation with the original attempt and current rules.</summary>
    /// <param name="key">Legal historical branch label.</param>
    /// <param name="village">Pre-departure participant source.</param>
    /// <param name="report">Recorded post-battle formation.</param>
    private static void InspectBattle(string key, HomeVillageEntity village, FightReport report)
    {
        if (report == null || report.mode != FightMode.Fixed)
            throw new InvalidDataException("Expected fixed battle");

        int stage = report.stageId;
        var party = report.formation.OrderBy(lane => lane.number).Select(lane => lane.GetMembers()).ToArray();
        var attributes = party.SelectMany(lane => lane)
            .Select(member => village.CaptureAttributes(member.ownedHeroId)).ToArray();
        var rules = new FightRuleSnapshot(stage, attributes);
        FightReport result = null;
        for (int i = -5; i < 60; i++)
        {
            Measure(key + ".FreezeRules", i, () => new FightRuleSnapshot(stage, attributes));
            Measure(key + ".Resolve", i, () => result = FightResolver.Resolve(stage, party, rules, report.attemptId));
            Measure(key + ".Playback", i, () => result.CapturePlayback());
        }
        var baseline = JArray.FromObject(report.formation);
        var replay = JArray.FromObject(result.formation);
        bool match = JToken.DeepEquals(baseline, replay);
        var oldValues = baseline.Descendants().OfType<JValue>().ToDictionary(x => x.Path);
        var newValues = replay.Descendants().OfType<JValue>().ToDictionary(x => x.Path);
        var differences = oldValues.Keys.Union(newValues.Keys).Where(path =>
            !oldValues.ContainsKey(path) || !newValues.ContainsKey(path)
            || !JToken.DeepEquals(oldValues[path], newValues[path])).ToArray();
        Console.WriteLine("differences," + differences.Length + "," + string.Join("|", differences.Take(12)));
        var actualActions = JArray.FromObject(result.formation.SelectMany(lane => lane.encounters)
            .SelectMany(room => room.rounds).SelectMany(round => round.actions));
        var expectedActions = JArray.FromObject(report.formation.SelectMany(lane => lane.encounters)
            .SelectMany(room => room.rounds).SelectMany(round => round.actions));
        Console.WriteLine("actionMatch," + JToken.DeepEquals(actualActions, expectedActions));
        Console.WriteLine(string.Join(",", "formation", stage, report.ruleVersion, result.ruleVersion, match,
            report.won == result.won, party.Length, party.Sum(lane => lane.Length),
            result.formation.SelectMany(lane => lane.encounters).SelectMany(room => room.rounds)
                .Sum(round => round.actions.Count)));
    }
    /// <summary>Validate exact typed content after restarting the connection.</summary>
    /// <param name="name">Checkpoint key.</param>
    /// <param name="expected">Original next typed state.</param>
    private static void Equivalent(string name, object expected)
    {
        var left = JObject.Parse(MiniwowStore.Export(name));
        var right = JObject.Parse(JsonConvert.SerializeObject(expected));
        foreach (var field in right.Properties())
        {
            if (!JToken.DeepEquals(left[field.Name], field.Value))
                throw new InvalidDataException("Unexpected ledger difference in " + field.Name);
        }

        if (left.Count != right.Count)
            throw new InvalidDataException("Unexpected field count");
    }

    /// <summary>Compare a real grant or storage-only transition against the immediate child checkpoint.</summary>
    /// <param name="args">Approved isolated paths and original field names.</param>
    private static void Main(string[] args)
    {
        string root = Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR");
        string key = args[0];
        if (!MiniwowStore.isolated || !File.Exists(Path.Combine(root, "audit-only")) || IntPtr.Size != 8)
            throw new InvalidOperationException("Expected an x64 sandbox");

        if (key == "import")
        {
            Mark(0);
            MiniwowStore.LoadVillage();
            MiniwowStore.LoadTasks();
            Mark(15);
            for (int i = 1; i <= 15; i++)
                Console.WriteLine(string.Join(",", "stage", i, ticks[i] - ticks[i - 1], Stopwatch.Frequency,
                    bytes[i] - bytes[i - 1]));
            var db = MiniwowStore.importCounter;
            Console.WriteLine(string.Join(",", "staged", db.queryCount, db.writeCount, db.commitTicks, Stopwatch.Frequency));
            MiniwowStore.Close();

            return;
        }

        LoadConfig(args[1]);
        // Register the single data owner without XEntityManager.AddEntity editor-only Time.frameCount logging.
        var manager = XEntityManager.GetSingleton();
        var registry = typeof(XEntityManager).GetField("entitys", BindingFlags.NonPublic | BindingFlags.Instance);
        var owners = (Dictionary<string, XEntity>)registry.GetValue(manager);
        owners.Add(nameof(ExploreEntity), new ExploreEntity());
        int count = int.Parse(args[2]);
        int grant = int.Parse(args[3]);
        var change = args[4].Split('|');
        string villageKey = MiniwowStore.auditVillage;
        string taskKey = MiniwowStore.auditTasks;
        var nextVillage = File.ReadAllText(Path.Combine(root, "child", villageKey + ".json"));
        var nextTasks = File.ReadAllText(Path.Combine(root, "child", taskKey + ".json"));
        var expected = JsonConvert.DeserializeObject<HomeVillageSave>(nextVillage);
        var expectedTasks = JsonConvert.DeserializeObject<TaskCollectionSave>(nextTasks);
        for (int i = 0; i < count; i++)
        {
            string folder = Path.Combine(root, "copy" + i);
            if (!File.Exists(Path.Combine(folder, "miniwow.db")))
                throw new InvalidDataException(folder);

            Environment.SetEnvironmentVariable("MINIWOW_SAVE_DIR", folder);
            var before = MiniwowStore.LoadVillage();
            MiniwowStore.LoadTasks();
            var owner = HomeVillageEntity.BindLedger(before);
            owner.BindOwners();
            if (i == 0)
            {
                Inspect(key, owner, before);
                if (key == "battle1")
                    InspectBattle(key, owner, expected.lastFight);
            }

            if (grant != 0)
            {
                var config = Config.Excel.taskConfig[grant];
                bool accepted = false;
                Measure(key + ".Grant", i, () => accepted = owner.Grant(config));
                if (!accepted || !owner.HasTaskReceipt(grant))
                    throw new InvalidDataException("Reward rejected");

                Measure(key + ".Duplicate", i, () => owner.Grant(config));
            }
            else
            {
                var source = JsonConvert.DeserializeObject<HomeVillageSave>(nextVillage);
                var candidate = before.Fork();
                foreach (var field in change)
                {
                    if (field == "explore")
                    {
                        candidate.explore = before.explore.Fork();
                        candidate.explore.dispatches = source.explore.dispatches;
                        continue;
                    }

                    var property = typeof(HomeVillageSave).GetProperty(field);
                    property.SetValue(candidate, property.GetValue(source));
                }
                Measure(key + ".SaveDelta", i, () => MiniwowStore.SaveVillage(before, candidate));
                if (!JToken.DeepEquals(JToken.FromObject(expectedTasks), JToken.FromObject(MiniwowStore.committedTasks)))
                    Measure(key + ".SaveTasks", i, () => MiniwowStore.SaveTasks(expectedTasks));
            }
            MiniwowStore.Close();

            Equivalent(villageKey, expected);
            Equivalent(taskKey, expectedTasks);
            MiniwowStore.Close();
            Console.WriteLine("verified," + key + "," + i);
        }
    }
}

/// <summary>Expose the exact product keys in the offline assembly only.</summary>
public static partial class MiniwowStore
{
    /// <summary>Generated village key.</summary>
    internal static string auditVillage
    { get { return villageKey; } }

    /// <summary>Generated task key.</summary>
    internal static string auditTasks
    { get { return taskKey; } }
}
