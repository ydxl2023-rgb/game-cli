using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

// No Unity, PlayerPrefs, user data or operating-system clock writes.
// All external boundaries are test doubles. Product transaction methods compile from their asset paths.
namespace Config
{
    public sealed partial class Excel
    {
        static Excel()
        {
            manorPlunderConfig = Load<ManorPlunder>();
            manorGlobalConfig = Load<ManorGlobal>();
            manorLevelConfig = Load<ManorLevel>();
            manorResourceConfig = Load<ManorResource>();
            manorWorkerConfig = Load<ManorWorker>();
            manorWorkerQualityConfig = Load<ManorWorkerQuality>();
            manorWorkerFetterConfig = Load<ManorWorkerFetter>();
            manorAuraConfig = Load<ManorAura>();
            manorFunctionConfig = Load<ManorFunction>();
            manorItemConfig = Load<ManorItem>();
            dailySettingConfig = Load<DailySetting>();
            taskConfig = Load<Task>();
            mysticRealmGlobalConfig = Load<MysticRealmGlobal>();
            mysticRealmMainConfig = Load<MysticRealmMain>();
            mysticRealmSceneConfig = Load<MysticRealmScene>();
            mysticRealmFixLayoutConfig = Load<MysticRealmFixLayout>();
            mysticRealmWorkerConfig = Load<MysticRealmWorker>();
            mysticRealmResourceConfig = Load<MysticRealmResource>();
            mysticRealmChoiceConfig = Load<MysticRealmChoice>();
        }

        private static Dictionary<int,T> Load<T>()
        {
            string directory = "client/Assets/Data/Jsons/Excels";
            string path = $"{directory}/{typeof(T).Name}Config.bytes";
            return JsonConvert.DeserializeObject<Config<T>>(File.ReadAllText(path)).data;
        }
    }
}

namespace Oathx.Entity
{
    public sealed class XEntityManager
    {
        private static readonly XEntityManager instance = new XEntityManager();
        public static XEntityManager GetSingleton() => instance;
        public T QueryEntity<T>() where T : class => TaskCollectionEntity.Current as T;
    }
}

public enum TaskStatus { Active, Completed, Claimed }
public sealed class TaskEntity
{
    public Config.Task configuration;
    public TaskStatus status;
    public long progress;
}

public sealed class TaskCollectionEntity
{
    public static readonly TaskCollectionEntity Current = new TaskCollectionEntity();
    public static implicit operator bool(TaskCollectionEntity value) => value != null;
    public bool claimed;
    public bool IsClaimed(int id) => claimed && id == Config.Excel.manorGlobalConfig[1].UnlockTaskID;
    public List<TaskEntity> issued = new List<TaskEntity>();
    public IEnumerable<TaskEntity> GetTasks() => issued;
}

public sealed partial class HomeVillageSave
{
    public Dictionary<int,long> items = new Dictionary<int,long>();
}

public sealed partial class HomeVillageEntity
{
    public HomeVillageSave state = new HomeVillageSave();
    public int campaignStage => 1;
    public bool paid;
    public bool failWrite;
    public string Json => JsonConvert.SerializeObject(state);
    public void Restore(string json) => state = JsonConvert.DeserializeObject<HomeVillageSave>(json);
    private bool HasTaskReceipt(int id) => paid && id == Config.Excel.manorGlobalConfig[1].UnlockTaskID;
    private HomeVillageSave ActivityCandidate() => JsonConvert.DeserializeObject<HomeVillageSave>(Json);
    private void Commit(HomeVillageSave next)
    {
        if (failWrite)
            throw new IOException("write rejected");
        Restore(JsonConvert.SerializeObject(next));
    }
    private static void Add(HomeVillageSave next, int id, long amount)
    {
        if (amount < 0)
            throw new InvalidOperationException();
        next.items[id] = checked(next.items.GetValueOrDefault(id) + amount);
    }
}


// The transaction fixture does not simulate combat or UI rendering.
public class HeroCard { }
public class FightReport { }
public class UIRequestEvent { }
public sealed partial class HomeVillageEntity
{
    private long Count(int id) => state.items.GetValueOrDefault(id);
}

// Synthetic UI grouping only. This never issues a victory, changes inventory or writes a product save.
public sealed partial class HomeVillageEntity
{
    public void ExerciseRateGroups()
    {
        RecordManorGrant(state.manor, 83031, 9, -1500);
        RecordManorGrant(state.manor, 83031, 15, 1000);
        RecordManorGrant(state.manor, 83031, 3, -1500);
    }
}

public sealed partial class HomeVillageEntity
{
    // Supply counterparties only in this in-memory capacity test using the real factory.
    public void PopulateInvitePool(long unix, int count)
    {
        var random = new Random(53);
        while (state.manor.rivals.Count < count)
            CreateRival(state.manor, state.manor.level, unix, random);
    }
}
