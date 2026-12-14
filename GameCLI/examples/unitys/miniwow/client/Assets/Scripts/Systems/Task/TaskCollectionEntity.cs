using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;
using UnityEngine;
using Oathx.Entity;

/// <summary>Owns issued task instances and preserves each chapter's authored task order.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class TaskCollectionEntity : XEntity
{
    /// <summary>Storage key derived from the selected chapter member.</summary>
    private static readonly string storageKey =
        StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);

    /// <summary>All issued tasks, including claimed tasks retained for duplicate-claim protection.</summary>
    private readonly Dictionary<int, TaskEntity> tasks = new Dictionary<int, TaskEntity>();

    /// <summary>Task order copied from the current chapter definition.</summary>
    private readonly List<int> chapterTasks = new List<int>();

    /// <summary>The current chapter, or zero before the first chapter is issued.</summary>
    public int chapterId
    { get; private set; }

    /// <summary>Restores this collection only before its first chapter is installed.</summary>
    public void Restore()
    {
        if (!PlayerPrefs.HasKey(storageKey))
            return;

        string json = PlayerPrefs.GetString(storageKey);
        var saved = JsonConvert.DeserializeObject<TaskCollectionSave>(json);
        OpenChapter(saved.chapterId);
        foreach (var receipt in saved.tasks)
        {
            Dispatch(receipt.id);
            tasks[receipt.id].Restore(receipt.progress, receipt.status, receipt.forgeBaseline, receipt.forgeCarry);
        }
    }

    /// <summary>Persists completed task transactions, including claim receipts.</summary>
    public void Save()
    {
        var saved = new TaskCollectionSave { chapterId = chapterId };
        foreach (var task in tasks.Values)
        {
            saved.tasks.Add(new TaskReceipt {
                id = task.configuration.ID,
                progress = task.progress,
                status = task.status,
                forgeBaseline = task.forgeBaseline,
                forgeCarry = task.forgeCarry
            });
        }

        PlayerPrefs.SetString(storageKey, JsonConvert.SerializeObject(saved));
        PlayerPrefs.Save();
    }

    /// <summary>Captures issuance and legacy production boundaries before accepting new forge orders.</summary>
    /// <param name="village">Restored economy supplying absolute production by definition.</param>
    /// <returns>Whether any active receipt needs saving.</returns>
    public bool ActivateForgeTasks(HomeVillageEntity village)
    {
        long? total = null;
        foreach (var task in tasks.Values)
        {
            if (task.status != TaskStatus.Active || task.forgeBaseline.HasValue
                || task.configuration.TaskConditionType != ETaskConditionType.ForgeAnyEquipment)
                continue;

            total ??= village.Snapshot().blacksmith.forged.Values.Sum();
            task.ActivateForge(total.Value);
        }

        return total.HasValue;
    }

    /// <summary>Starts a chapter after its predecessor has been fully claimed.</summary>
    /// <param name="id">The explicit chapter configuration ID, not an array index.</param>
    public void OpenChapter(int id)
    {
        if (chapterId == id)
            return;

        foreach (int taskId in chapterTasks)
        {
            if (tasks[taskId].status != TaskStatus.Claimed)
                throw new InvalidOperationException("Claim the current chapter before opening another.");
        }

        var chapter = Excel.taskChapterConfig[id];
        var candidates = new Dictionary<int, TaskEntity>();
        foreach (int taskId in chapter.TaskIDs)
        {
            if (tasks.ContainsKey(taskId))
                throw new InvalidOperationException("A chapter cannot reissue a claimed task: " + taskId);

            candidates.Add(taskId, new TaskEntity(Excel.taskConfig[taskId]));
        }

        foreach (var pair in candidates)
            tasks.Add(pair.Key, pair.Value);

        chapterTasks.Clear();
        chapterTasks.AddRange(chapter.TaskIDs);
        chapterId = id;
    }

    /// <summary>Issues an explicitly selected side task without affecting chapter ordering.</summary>
    /// <param name="id">Task configuration ID.</param>
    /// <returns>Whether a new instance was issued.</returns>
    public bool Dispatch(int id)
    {
        if (tasks.ContainsKey(id))
            return false;

        tasks.Add(id, new TaskEntity(Excel.taskConfig[id]));

        return true;
    }

    /// <summary>Issues the configured representative tasks after their real prerequisite reward.</summary>
    /// <param name="settings">Product task settings with the original task identities.</param>
    /// <returns>Whether at least one previously unissued task was added.</returns>
    public bool DispatchCapabilities(Config.TaskSetting settings)
    {
        if (!IsClaimed(settings.CapabilityRequiredTaskID))
            return false;

        bool changed = false;
        foreach (int taskId in settings.CapabilityTaskIDs)
            changed |= Dispatch(taskId);

        return changed;
    }

    /// <summary>Queries an issued instance; unknown IDs expose a caller error.</summary>
    /// <param name="id">Task configuration ID.</param>
    /// <returns>The task owned by this collection.</returns>
    public TaskEntity GetTask(int id)
    {
        return tasks[id];
    }

    /// <summary>Checks a reward receipt, including tasks not yet dispatched.</summary>
    /// <param name="id">Original task identity.</param>
    /// <returns>Whether the task reward has been claimed.</returns>
    public bool IsClaimed(int id)
    {
        return tasks.TryGetValue(id, out var task) && task.status == TaskStatus.Claimed;
    }

    /// <summary>Checks an issued active task without copying the task collection.</summary>
    /// <param name="id">Original task identity.</param>
    /// <returns>Whether this task currently accepts progress.</returns>
    public bool IsActive(int id)
    {
        return tasks.TryGetValue(id, out var task) && task.status == TaskStatus.Active;
    }

    /// <summary>Tracks chapter rewards, configured capability order, then remaining issued tasks.</summary>
    /// <returns>The selected task, or null when no supported task remains.</returns>
    public TaskEntity GetTrackedTask()
    {
        foreach (int id in chapterTasks)
        {
            if (tasks[id].status == TaskStatus.Completed)
                return tasks[id];
        }

        var settings = Excel.taskSettingConfig[TaskConfigurationIds.settings];
        foreach (int id in settings.CapabilityTaskIDs)
        {
            if (tasks.TryGetValue(id, out var representative)
                && representative.status != TaskStatus.Claimed)
                return representative;
        }

        TaskEntity sideReward = null;
        foreach (var task in tasks.Values)
        {
            if (task.status == TaskStatus.Completed && !chapterTasks.Contains(task.configuration.ID)
                && (sideReward == null || task.configuration.ID < sideReward.configuration.ID))
                sideReward = task;
        }

        if (sideReward != null)
            return sideReward;

        foreach (int id in chapterTasks)
        {
            if (tasks[id].status == TaskStatus.Active)
                return tasks[id];
        }

        return null;
    }

    /// <summary>Opens an explicitly configured successor only after every current reward is claimed.</summary>
    /// <returns>Whether the chapter changed through the existing validated issuance mechanism.</returns>
    public bool AdvanceCompletedChapter()
    {
        if (chapterTasks.Count == 0)
            return false;

        foreach (int id in chapterTasks)
        {
            if (tasks[id].status != TaskStatus.Claimed)
                return false;
        }

        int nextId = Excel.taskChapterConfig[chapterId].NextChapterID;
        if (nextId == 0)
            return false;

        OpenChapter(nextId);

        return true;
    }

    /// <summary>Lists issued instances without exposing the mutable collection.</summary>
    /// <returns>A read-only copy of task references.</returns>
    public IReadOnlyList<TaskEntity> GetTasks()
    {
        return new List<TaskEntity>(tasks.Values).AsReadOnly();
    }

    /// <summary>Releases child entities when the plugin releases this collection.</summary>
    public override void Destroy()
    {
        foreach (TaskEntity task in tasks.Values)
            task.Destroy();

        tasks.Clear();
        chapterTasks.Clear();
        chapterId = 0;

        base.Destroy();
    }
}

/// <summary>Local task collection persistence payload.</summary>
public sealed class TaskCollectionSave
{
    /// <summary>The selected chapter.</summary>
    public int chapterId { get; set; }

    /// <summary>All issued task receipts.</summary>
    public List<TaskReceipt> tasks { get; set; } = new List<TaskReceipt>();
}

/// <summary>Durable progress for one issued task.</summary>
public sealed class TaskReceipt
{
    /// <summary>The task configuration ID.</summary>
    public int id { get; set; }

    /// <summary>The accepted absolute progress.</summary>
    public long progress { get; set; }

    /// <summary>The stable task status.</summary>
    public TaskStatus status { get; set; }

    /// <summary>Lifetime production at activation or first legacy migration.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public long? forgeBaseline
    { get; set; }

    /// <summary>Saved progress already earned at the start of production tracking.</summary>
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
    public long forgeCarry
    { get; set; }
}
