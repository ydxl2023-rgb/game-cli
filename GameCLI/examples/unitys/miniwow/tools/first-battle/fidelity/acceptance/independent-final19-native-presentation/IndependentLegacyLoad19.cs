using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;

/// <summary>External isolated legacy-load harness; runner must backup before installation and restore before Stop.</summary>
public static class IndependentLegacyLoad19
{
    private static readonly string villageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);
    private static readonly string taskKey = StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
    private static readonly string openingKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.opening);

    public static string Install(string fixture)
    {
        MiniwowFirstBattleProbe.Prepare(true);
        var village = JObject.Parse(PlayerPrefs.GetString(villageKey));
        var tasks = JObject.Parse(PlayerPrefs.GetString(taskKey));
        village.Remove("fightReceipts");
        ((JObject)village["explore"]).Remove("dispatches");
        village["lastFight"] = JObject.Parse(File.ReadAllText(fixture));
        village["passedStages"] = new JArray(101001);
        var receipts = (JArray)village["receipts"];
        if (!receipts.Values<int>().Contains(60111)) receipts.Add(60111);
        village["items"]["70001"] = 19400;
        var receipt = tasks["tasks"].Single(task => (int)task["id"] == 60111);
        receipt["status"] = (int)TaskStatus.Claimed;
        receipt["progress"] = 1;
        PlayerPrefs.SetString(villageKey, village.ToString());
        PlayerPrefs.SetString(taskKey, tasks.ToString());
        PlayerPrefs.Save();
        return Persisted();
    }

    public static string Persisted()
    {
        string village = PlayerPrefs.GetString(villageKey);
        string tasks = PlayerPrefs.GetString(taskKey);
        return new JObject { ["villageRaw"] = village, ["tasksRaw"] = tasks,
            ["openingPresent"] = PlayerPrefs.HasKey(openingKey), ["opening"] = PlayerPrefs.GetInt(openingKey),
            ["village"] = JObject.Parse(village), ["tasks"] = JObject.Parse(tasks),
            ["villageHash"] = Hash128.Compute(village).ToString(), ["tasksHash"] = Hash128.Compute(tasks).ToString() }.ToString();
    }

    /// <summary>Reinstalls the exact prior isolated archive in a new protected Play round, never a live-player archive.</summary>
    public static string InstallRaw(string fixture)
    {
        var raw = JObject.Parse(File.ReadAllText(fixture));
        PlayerPrefs.SetString(villageKey, (string)raw["villageRaw"]);
        PlayerPrefs.SetString(taskKey, (string)raw["tasksRaw"]);
        if ((bool)raw["openingPresent"]) PlayerPrefs.SetInt(openingKey, (int)raw["opening"]);
        else PlayerPrefs.DeleteKey(openingKey);
        PlayerPrefs.Save();
        return Persisted();
    }

    public static string ConstructorReadOnly()
    {
        string villageBefore = PlayerPrefs.GetString(villageKey);
        string tasksBefore = PlayerPrefs.GetString(taskKey);
        var village = new HomeVillageEntity(0);
        var snapshot = JObject.FromObject(village.Snapshot());
        bool optionalAbsent = !((JObject)snapshot["explore"]).ContainsKey("dispatches");
        village.heroes.Destroy();
        return new JObject { ["exactVillageBytesUnchanged"] = villageBefore == PlayerPrefs.GetString(villageKey),
            ["exactTaskBytesUnchanged"] = tasksBefore == PlayerPrefs.GetString(taskKey),
            ["optionalDispatchFieldAbsent"] = optionalAbsent }.ToString();
    }

    public static string Current()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        return new JObject { ["saved"] = JObject.FromObject(home.village.Snapshot()),
            ["task"] = new JObject { ["id"] = 60111, ["status"] = tasks.GetTask(60111).status.ToString(),
                ["progress"] = tasks.GetTask(60111).progress }, ["persisted"] = JObject.Parse(Persisted()) }.ToString();
    }

    public static string LateFromFile(string path)
    {
        var report = Newtonsoft.Json.JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(path));
        XPluginUtility.FireEvent(new FightFinished { report = report });
        bool accepted = XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.SettleFight(report);
        return new JObject { ["sent"] = report.attemptId, ["accepted"] = accepted, ["state"] = JObject.Parse(Current()) }.ToString();
    }
}
