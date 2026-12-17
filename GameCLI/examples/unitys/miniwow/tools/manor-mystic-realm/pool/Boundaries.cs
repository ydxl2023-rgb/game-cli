using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace UnityEngine
{
    public static class PlayerPrefs
    {
        private static readonly string key = StorageKey.For<TaskSystem, TaskCollectionEntity>(e => e.chapterId);
        private static string value;
        public static int writes { get; private set; }
        public static void Install(JObject data)
        {
            value = data.Value<string>(key) ?? throw new InvalidDataException();
            writes = 0;
        }

        public static TaskCollectionSave Read() => JsonConvert.DeserializeObject<TaskCollectionSave>(value);
        public static bool HasKey(string name) => name == key;
        public static string GetString(string name) => name == key ? value : throw new InvalidOperationException();
        public static void SetString(string name, string json)
        {
            if (name != key)
                throw new InvalidOperationException();

            value = json;
        }

        public static void Save() => writes++;
    }
}

namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            blacksmithHeroConfig = Load<BlacksmithHero>();
            blacksmithShopConfig = Load<BlacksmithShop>();
            heroGrowthConfig = Load<HeroGrowth>();
            recruitCallLevelConfig = Load<RecruitCallLevel>();
            recruitCallPoolConfig = Load<RecruitCallPool>();
            recruitCallQualityConfig = Load<RecruitCallQuality>();
            recruitCallSettingConfig = Load<RecruitCallSetting>();
            recruitDialogueConfig = Load<RecruitDialogue>();
            recruitHeroConfig = Load<RecruitHero>();
            recruitResultConfig = Load<RecruitResult>();
            recruitStepConfig = Load<RecruitStep>();
            villageSettingConfig = Load<VillageSetting>();
            sevenDaySignDayConfig = Load<SevenDaySignDay>();
            taskConfig = Load<Task>();
            taskChapterConfig = Load<TaskChapter>();
            taskGuideConfig = Load<TaskGuide>();
            taskSettingConfig = Load<TaskSetting>();
        }

        private static Dictionary<int, T> Load<T>()
        {
            string path = $"client/Assets/Data/Jsons/Excels/{typeof(T).Name}Config.bytes";
            return JsonConvert.DeserializeObject<Config<T>>(File.ReadAllText(path)).data;
        }
    }
}

// Unused integration boundaries cannot submit rewards, alter equipment or update any progress.
namespace Oathx.Entity
{
    public class XEntity
    {
        public XEntity(int id = 0) { }
        public virtual void Destroy() { }
    }

    public enum InstallType { Startup }
    public sealed class InitializeAttribute : Attribute
    {
        public InitializeAttribute(InstallType type, bool required) { }
    }
}

public class RuntimeSystem { }
public sealed class TaskSystem : RuntimeSystem { }
public static class TaskConfigurationIds { public const int settings = 1; }
public sealed class HomeVillageEntity : ITaskRewardReceiver
{
    public bool HasTaskReceipt(int task) => throw new NotSupportedException();
    public bool Grant(Config.Task task) => throw new NotSupportedException();
    public HomeVillageEntity CaptureEquipment() => throw new NotSupportedException();
    public Dictionary<int, long> forged => throw new NotSupportedException();
}

public sealed class TaskProgressReported
{
    public int taskId => throw new NotSupportedException();
    public Config.ETaskConditionType condition => throw new NotSupportedException();
    public int param1 => throw new NotSupportedException();
    public int param2 => throw new NotSupportedException();
    public int param3 => throw new NotSupportedException();
    public long value => throw new NotSupportedException();
    public IReadOnlyDictionary<int, long> itemCounts => throw new NotSupportedException();
}


// Only fields used by the three linked recruitment sources. The caller never serializes to disk.
public sealed class HomeVillageSave
{
    public int heroId, healthPercent;
    public long heroGold;
    public RecruitSave recruit;
    public Dictionary<int, long> items, taskCalls;
    public Dictionary<int, int> buildings;
    public int trialInputs, dailyInputs;
    public void ObserveGrowthTrial(Config.ETaskConditionType condition)
    {
        if (condition != Config.ETaskConditionType.TotalHeroRecruitmentCount)
            throw new InvalidOperationException();
        trialInputs++;
    }
    public void ObserveDaily(Config.ETaskConditionType condition)
    {
        if (condition != Config.ETaskConditionType.HeroRecruitmentCount)
            throw new InvalidOperationException();
        dailyInputs++;
    }
}

public enum ActorPhase { Waiting }
public sealed class HomeEntity
{
    public ActorPhase phase;
    public HomeEntity FindActor(int actor) => throw new NotSupportedException();
}

