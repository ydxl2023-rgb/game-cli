using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Oathx.Core
{
    public interface IEvent { }
    public static class XPluginUtility
    {
        public static Action<IEvent> fire;
        public static readonly Queue<IEvent> queued = new();
        public static void FireEvent(IEvent value) { fire(value); }
        public static void PostEvent(IEvent value) { queued.Enqueue(value); }
    }
}
namespace Oathx.Entity
{
    public enum InstallType { Startup }
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class InitializeAttribute : Attribute
    {
        public InitializeAttribute(InstallType type, bool enabled) { }
    }
    public class XEntity
    {
        public XEntity(int id = 0) { }
        public virtual void Destroy() { }
    }
    public sealed class XEntityManager
    {
        public static readonly XEntityManager singleton = new();
        public HomeEntity home;
        public TaskCollectionEntity tasks;
        public static XEntityManager GetSingleton() { return singleton; }
        public bool TryGetEntity(string name, out XEntity entity) { entity = home; return home != null; }
        public T QueryEntity<T>() { return (T)(object)tasks; }
    }
}
namespace Oathx.Widget
{
    public sealed class UISystem
    {
        public static UISystem GetSingleton() { return new UISystem(); }
        public bool TryGetWidget<T>(out T widget) { widget = default; return false; }
    }
}
namespace UnityEngine
{
    public static class PlayerPrefs
    {
        public static readonly Dictionary<string, string> values = new();
        public static bool HasKey(string key) { return values.ContainsKey(key); }
        public static string GetString(string key) { return values[key]; }
        public static void SetString(string key, string value) { values[key] = value; }
        public static void Save() { }
    }
}
namespace Config
{
    public sealed class RewardItem
    {
        public int Id { get; set; }
        public int Num { get; set; }
    }
    public sealed class Task
    {
        public int ID { get; set; }
        public long FinishValue { get; set; }
        public ETaskConditionType TaskConditionType { get; set; }
        public ETaskConditionShape TaskConditionShape { get; set; }
        public int Param1 { get; set; }
        public int Param2 { get; set; }
        public int Param3 { get; set; }
        public List<RewardItem> ConditionItems { get; set; } = new();
        public List<RewardItem> Rewards { get; set; } = new();
        public int QuestValue { get; set; }
    }
    public sealed class TaskChapter
    {
        public int ID { get; set; }
        public List<int> TaskIDs { get; set; }
        public int NextChapterID { get; set; }
    }
    public static class Excel
    {
        public static Dictionary<int, Task> taskConfig;
        public static Dictionary<int, TaskChapter> taskChapterConfig;
    }
}
public static class StorageKey
{
    public static string For<TSystem, TEntity>(Expression<Func<TEntity, object>> expression) { return "fixture-only"; }
}
public sealed class TestGuides { public void Cancel() { } }
public sealed class TaskPresentationAction { }
public sealed class UITaskFinish { public void Show(int id) { } }
public sealed class HomeReady : Oathx.Core.IEvent { }
public sealed class HomeEntity : Oathx.Entity.XEntity
{
    public bool initialized = true;
    public TestVillage village = new();
    public bool IsInitialized() { return initialized; }
    public static bool operator !(HomeEntity value) { return value is null; }
}
public sealed class TestVillage
{
    public object heroes = new();
    public HomeVillageSave state = new();
    public HomeVillageSave Snapshot()
    {
        return Newtonsoft.Json.JsonConvert.DeserializeObject<HomeVillageSave>(
            Newtonsoft.Json.JsonConvert.SerializeObject(state));
    }
}
public sealed class HomeVillageSave
{
    public HashSet<int> passedStages { get; set; } = new();
    public Dictionary<int, HashSet<string>> assemblies { get; set; } = new();
    public bool deploymentValid { get; set; } = true;
    public BattleDeploymentSave deployment { get; set; } = new();
}
public sealed class BattleDeploymentSave { public List<int> slots { get; set; } = new(); }
public enum BattleDeploymentStatus { Unchanged, Invalid }
public static class BattleDeploymentEntity
{
    public static BattleDeploymentSave Capture(HomeVillageSave saved, object heroes) { return saved.deployment; }
    public static BattleDeploymentStatus Validate(HomeVillageSave saved, object heroes,
        BattleDeploymentSave deployed, bool gathering)
    {
        return saved.deploymentValid ? BattleDeploymentStatus.Unchanged : BattleDeploymentStatus.Invalid;
    }
}
