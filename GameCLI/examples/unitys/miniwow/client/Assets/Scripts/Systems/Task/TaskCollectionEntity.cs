using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Newtonsoft.Json;
using UnityEngine;
using Oathx.Entity;

/// <summary>Owns issued task instances and preserves each chapter's authored task order.</summary>
[Initialize(InstallType.Startup, true)]
public sealed partial class TaskCollectionEntity : XEntity
{
    /// <summary>All issued tasks, including claimed tasks retained for duplicate-claim protection.</summary>
    private readonly Dictionary<int, TaskEntity> tasks = new Dictionary<int, TaskEntity>();

    /// <summary>Active observations across conditions in issuance order.</summary>
    private readonly TaskCandidates active = new TaskCandidates();

    /// <summary>Active recipients by condition, independent of claimed receipts.</summary>
    private readonly Dictionary<ETaskConditionType, TaskCandidates> conditions =
        new Dictionary<ETaskConditionType, TaskCandidates>();

    /// <summary>Task order copied from the current chapter definition.</summary>
    private readonly List<int> chapterTasks = new List<int>();

    /// <summary>Groups acknowledged after the original NeedSave action succeeded.</summary>
    private readonly HashSet<int> guideGroups = new HashSet<int>();

    /// <summary>Task completions still awaiting their configured dialogue.</summary>
    private readonly List<int> pendingDialogues = new List<int>();

    /// <summary>The current chapter, or zero before the first chapter is issued.</summary>
    public int chapterId
    { get; private set; }

    /// <summary>Resolve the original issued task key for the shared SQLite migration.</summary>
    /// <returns>The legacy chapter storage key.</returns>
    public static string ChapterStorageKey()
    {
        return StorageKey.For<TaskSystem, TaskCollectionEntity>(entity => entity.chapterId);
    }

    /// <summary>Restores this collection only before its first chapter is installed.</summary>
    public void Restore()
    {
        var saved = MiniwowStore.LoadTasks();
        if (saved == null)
            return;

        RestoreSnapshot(saved);
        if (tasks.Count != saved.tasks.Count)
            Save();
    }

    /// <summary>Rejects stale page actions after the chapter changes.</summary>
    /// <param name="taskId">Issued identity bound to the clicked row.</param>
    /// <returns>Whether this row still belongs to the active chapter.</returns>
    public bool IsChapterTask(int taskId)
    {
        return chapterTasks.Contains(taskId);
    }

    /// <summary>Returns the original chapter list in reward, active and claimed order.</summary>
    /// <returns>Stable order within each status follows the chapter array.</returns>
    public IReadOnlyList<TaskEntity> GetChapterTasks()
    {
        return chapterTasks.Select(id => tasks[id]).OrderBy(task =>
            task.status == TaskStatus.Completed ? 0 : task.status == TaskStatus.Active ? 1 : 2).ToArray();
    }

    /// <summary>Tests a durable group acknowledgement without starting presentation.</summary>
    /// <param name="groupId">Original guide group.</param>
    /// <returns>Whether the group has finished.</returns>
    public bool HasGuideGroup(int groupId)
    {
        return guideGroups.Contains(groupId);
    }

    /// <summary>Commits the group and retires its pending requests in one task save.</summary>
    /// <param name="groupId">Group of the successful checkpoint action.</param>
    public void SaveGuideGroup(int groupId)
    {
        if (!guideGroups.Add(groupId))
            return;

        pendingDialogues.RemoveAll(id =>
            Excel.taskGuideConfig[Excel.taskConfig[id].GuideConversationID].GroupID == groupId);
        Save();
    }

    /// <summary>Schedules only newly completed chapter tasks with a real guide.</summary>
    /// <param name="task">Task whose status just changed.</param>
    /// <returns>Whether the caller should start its delay clock.</returns>
    public bool QueueDialogue(TaskEntity task)
    {
        var row = task.configuration;
        if (task.status != TaskStatus.Completed || !chapterTasks.Contains(row.ID)
            || !Excel.taskGuideConfig.TryGetValue(row.GuideConversationID, out var guide)
            || HasGuideGroup(guide.GroupID) || pendingDialogues.Contains(row.ID))
            return false;

        pendingDialogues.Add(row.ID);

        return true;
    }

    /// <summary>Reads outstanding presentations without exposing a mutable collection.</summary>
    /// <returns>Task identities in completion order.</returns>
    public IReadOnlyList<int> GetPendingDialogues()
    {
        return pendingDialogues.ToArray();
    }

    /// <summary>Persists completed task transactions, including claim receipts.</summary>
    public void Save()
    {
        var saved = new TaskCollectionSave {
            chapterId = chapterId,
            guideGroups = new HashSet<int>(guideGroups),
            pendingDialogues = new List<int>(pendingDialogues)
        };

        try
        {
            CaptureReceipts(saved);
            MiniwowStore.SaveTasks(saved);
        }
        catch
        {
            var previous = MiniwowStore.committedTasks;
            foreach (var existing in tasks.Values)
                existing.Destroy();

            ClearTasks();
            chapterTasks.Clear();
            pendingDialogues.Clear();
            guideGroups.Clear();
            chapterId = 0;
            if (previous != null)
                RestoreSnapshot(previous);

            throw;
        }
    }

    /// <summary>Captures issuance and legacy production boundaries before accepting new forge orders.</summary>
    /// <param name="village">Restored economy supplying absolute production by definition.</param>
    /// <returns>Whether any active receipt needs saving.</returns>
    public bool ActivateForgeTasks(HomeVillageEntity village)
    {
        long? total = null;
        foreach (var task in GetActiveTasks(ETaskConditionType.ForgeAnyEquipment))
        {
            if (task.status != TaskStatus.Active || task.forgeBaseline.HasValue
                || task.configuration.TaskConditionType != ETaskConditionType.ForgeAnyEquipment)
                continue;

            total ??= village.CaptureEquipment().forged.Values.Sum();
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
        var settings = Excel.taskSettingConfig[TaskConfigurationIds.settings];
        bool transferring = chapterTasks.Contains(settings.CapabilityRequiredTaskID)
            && Excel.taskChapterConfig[chapterId].NextChapterID == id;
        var issued = new HashSet<int>();
        var candidates = new Dictionary<int, TaskEntity>();
        foreach (int taskId in chapter.TaskIDs)
        {
            if (!issued.Add(taskId))
                throw new InvalidOperationException("Repeated task in chapter: " + taskId);

            if (tasks.ContainsKey(taskId))
            {
                if (transferring && !chapterTasks.Contains(taskId) && settings.CapabilityTaskIDs.Contains(taskId))
                    continue;

                throw new InvalidOperationException("A chapter cannot reissue a claimed task: " + taskId);
            }

            candidates.Add(taskId, new TaskEntity(Excel.taskConfig[taskId], this));
        }

        foreach (var pair in candidates)
            AddTask(pair.Key, pair.Value);

        chapterTasks.Clear();
        chapterTasks.AddRange(chapter.TaskIDs);
        chapterId = id;
    }

    /// <summary>Issues an explicitly selected capability without affecting chapter ordering.</summary>
    /// <param name="id">Task configuration ID.</param>
    /// <returns>Whether a new instance was issued.</returns>
    public bool Dispatch(int id)
    {
        if (tasks.ContainsKey(id) || IsSideTask(id))
            return false;

        AddTask(id, new TaskEntity(Excel.taskConfig[id], this));

        return true;
    }

    /// <summary>Issues the configured representative tasks after their real prerequisite reward.</summary>
    /// <param name="settings">Product task settings with the original task identities.</param>
    /// <returns>Whether at least one previously unissued task was added.</returns>
    public bool DispatchCapabilities(Config.TaskSetting settings)
    {
        if (!chapterTasks.Contains(settings.CapabilityRequiredTaskID)
            || Excel.taskChapterConfig[chapterId].NextChapterID != 0
            || !IsClaimed(settings.CapabilityRequiredTaskID))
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
            if (!chapterTasks.Contains(id) && tasks.TryGetValue(id, out var representative)
                && representative.status != TaskStatus.Claimed)
                return representative;
        }

        foreach (var task in tasks.Values)
        {
            if (task.status == TaskStatus.Completed && !chapterTasks.Contains(task.configuration.ID)
                && !IsSideTask(task.configuration.ID))
                return task;
        }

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

        pendingDialogues.Clear();
        guideGroups.Clear();
        ClearTasks();
        chapterTasks.Clear();
        chapterId = 0;

        base.Destroy();
    }

    /// <summary>Freezes the active observation range across synchronous village events.</summary>
    /// <returns>Active recipients in issuance order with live state.</returns>
    internal ReadOnlySpan<TaskEntity> GetActiveTasks()
    {
        return active.Read();
    }

    /// <summary>Reads a stable subset without materializing old reward receipts.</summary>
    /// <param name="condition">Reported business condition.</param>
    /// <returns>Active recipients for this condition in issuance order.</returns>
    internal ReadOnlySpan<TaskEntity> GetActiveTasks(ETaskConditionType condition)
    {
        return conditions.TryGetValue(condition, out var group) ? group.Read() : default;
    }

    /// <summary>Selects only eligible recipients. Apply retains authoritative parameter checks.</summary>
    /// <param name="message">Absolute observation, optionally directed at one task.</param>
    /// <returns>A stable range for this dispatch, including all matching broadcast recipients.</returns>
    internal ReadOnlySpan<TaskEntity> GetProgressCandidates(TaskProgressReported message)
    {
        if (tasks.Count == 0)
            return default;

        // Apply used to reject negative reports before checking identity or status.
        if (message.value < 0)
            throw new ArgumentOutOfRangeException(nameof(message.value));

        var group = GetActiveTasks(message.condition);
        if (message.taskId == 0)
            return group;

        for (int i = 0; i < group.Length; i++)
        {
            if (group[i].configuration.ID == message.taskId)
                return group.Slice(i, 1);
        }

        return default;
    }

    /// <summary>Retires completions immediately and preserves order when restoring a live receipt.</summary>
    /// <param name="task">Task crossing the active boundary.</param>
    internal void RefreshActivity(TaskEntity task)
    {
        if (IsSideTask(task.configuration.ID) || !tasks.TryGetValue(task.configuration.ID, out var current)
            || !ReferenceEquals(current, task))
            return;

        if (task.status != TaskStatus.Active)
        {
            active.Remove(task);
            conditions[task.configuration.TaskConditionType].Remove(task);

            return;
        }

        // A directly restored existing task must recover its original position.
        active.Clear();
        conditions.Clear();
        foreach (var existing in tasks.Values)
            IndexActive(existing);
    }

    /// <summary>Checks all receipts before exposing a new chapter to the running systems.</summary>
    /// <param name="saved">Original deserialized record, including legacy optional fields.</param>
    internal void RestoreSnapshot(TaskCollectionSave saved)
    {
        if (chapterId != 0 || tasks.Count != 0)
            throw new InvalidOperationException("Cannot restore over an active task collection.");
        if (saved?.tasks == null || saved.guideGroups == null || saved.pendingDialogues == null)
            throw new InvalidOperationException("Incomplete task archive.");

        var chapter = Excel.taskChapterConfig[saved.chapterId];
        var restored = new Dictionary<int, TaskEntity>();
        foreach (var receipt in saved.tasks)
        {
            if (IsSideTask(receipt.id))
                sideOrder.Insert(0, (receipt.id, restored.Count));

            var task = new TaskEntity(Excel.taskConfig[receipt.id], this);
            task.Restore(receipt.progress, receipt.status, receipt.forgeBaseline, receipt.forgeCarry);
            restored.Add(receipt.id, task);
        }

        var pending = new HashSet<int>();
        foreach (int id in saved.pendingDialogues)
        {
            if (!restored.TryGetValue(id, out var task) || task.status == TaskStatus.Active
                || !Excel.taskGuideConfig.TryGetValue(task.configuration.GuideConversationID, out var guide)
                || !guide.NeedSave || !pending.Add(id) || saved.guideGroups.Contains(guide.GroupID))
                throw new InvalidOperationException("Invalid pending task dialogue: " + id);
        }

        var ordered = new Dictionary<int, TaskEntity>();
        foreach (int id in chapter.TaskIDs)
            ordered.Add(id, restored.TryGetValue(id, out var task)
                ? task : new TaskEntity(Excel.taskConfig[id], this));

        foreach (var pair in restored)
        {
            if (!ordered.ContainsKey(pair.Key))
                ordered.Add(pair.Key, pair.Value);
        }

        foreach (var pair in ordered)
            AddTask(pair.Key, pair.Value);

        chapterId = saved.chapterId;
        chapterTasks.AddRange(chapter.TaskIDs);
        guideGroups.UnionWith(saved.guideGroups);
        pendingDialogues.AddRange(saved.pendingDialogues);
    }

    /// <summary>Finishes acknowledgements interrupted after the economic receipt became durable.</summary>
    /// <param name="village">Restored economy that owns committed reward identities.</param>
    /// <returns>Whether the caller must persist a repaired task record.</returns>
    internal bool ReconcileRewards(HomeVillageEntity village)
    {
        bool recovered = false;
        foreach (var task in tasks.Values)
        {
            if (task.status == TaskStatus.Completed && village.HasTaskReceipt(task.configuration.ID))
                recovered |= task.Claim(village) == TaskClaimResult.Claimed;
        }

        if (recovered)
        {
            AdvanceCompletedChapter();
            DispatchCapabilities(Excel.taskSettingConfig[TaskConfigurationIds.settings]);
        }

        return recovered;
    }

    /// <summary>Publishes an issued instance after validation.</summary>
    /// <param name="id">Existing collection key.</param>
    /// <param name="task">Newly issued or restored instance.</param>
    private void AddTask(int id, TaskEntity task)
    {
        tasks.Add(id, task);
        IndexActive(task);
    }

    /// <summary>Adds only live observations, in the same order as the issued collection.</summary>
    /// <param name="task">Published task.</param>
    private void IndexActive(TaskEntity task)
    {
        if (task.status != TaskStatus.Active || IsSideTask(task.configuration.ID))
            return;

        var condition = task.configuration.TaskConditionType;
        if (!conditions.TryGetValue(condition, out var group))
        {
            group = new TaskCandidates();
            conditions.Add(condition, group);
        }

        active.Add(task);
        group.Add(task);
    }

    /// <summary>Discards both receipt and observation references before rollback or release.</summary>
    private void ClearTasks()
    {
        tasks.Clear();
        sideOrder.Clear();
        active.Clear();
        conditions.Clear();
    }

    /// <summary>Keep issued ordinals stable even when the UI restores the current chapter first.</summary>
    /// <param name="saved">Detached candidate receiving changed rows and unchanged committed receipts.</param>
    private void CaptureReceipts(TaskCollectionSave saved)
    {
        var previous = MiniwowStore.committedTasks;
        saved.tasks.Capacity = tasks.Count;
        HashSet<int> issued = null;
        if (previous != null)
        {
            if (tasks.Count > previous.tasks.Count)
                issued = new HashSet<int>();

            foreach (var row in previous.tasks)
            {
                saved.tasks.Add(CaptureReceipt(tasks[row.id], row));
                issued?.Add(row.id);
            }
            if (issued == null)
                return;
        }

        foreach (var pair in tasks)
        {
            if (issued == null || !issued.Contains(pair.Key))
                saved.tasks.Add(CaptureReceipt(pair.Value, null));
        }
    }

    /// <summary>Reuse stable persisted values without modifying the previous transaction baseline.</summary>
    /// <param name="task">Current runtime task.</param>
    /// <param name="previous">Last committed receipt, absent for newly issued tasks.</param>
    /// <returns>A stable receipt ready for the synchronous storage transaction.</returns>
    private static TaskReceipt CaptureReceipt(TaskEntity task, TaskReceipt previous)
    {
        var status = task.status == TaskStatus.Claiming ? TaskStatus.Completed : task.status;
        if (previous != null && previous.status == status && previous.progress == task.progress
            && previous.forgeBaseline == task.forgeBaseline && previous.forgeCarry == task.forgeCarry)
            return previous;

        return new TaskReceipt {
            id = task.configuration.ID,
            progress = task.progress,
            status = status,
            forgeBaseline = task.forgeBaseline,
            forgeCarry = task.forgeCarry
        };
    }

    /// <summary>Shares a stable iteration range until membership changes, including during nested dispatch.</summary>
    private sealed class TaskCandidates
    {
        /// <summary>Current members in the owner's order.</summary>
        private readonly List<TaskEntity> members = new List<TaskEntity>();

        /// <summary>Last published membership. Older readers retain their own range.</summary>
        private TaskEntity[] published;

        /// <summary>Publishes only once for each distinct membership.</summary>
        /// <returns>A read-only range that survives synchronous changes.</returns>
        public ReadOnlySpan<TaskEntity> Read()
        {
            published ??= members.ToArray();

            return published;
        }

        /// <summary>Appends a newly active task.</summary>
        /// <param name="task">Issued recipient.</param>
        public void Add(TaskEntity task)
        {
            members.Add(task);
            published = null;
        }

        /// <summary>Stops future dispatch to a completed task.</summary>
        /// <param name="task">Retiring recipient.</param>
        public void Remove(TaskEntity task)
        {
            members.Remove(task);
            published = null;
        }

        /// <summary>Discards the current range while preserving outstanding readers.</summary>
        public void Clear()
        {
            members.Clear();
            published = null;
        }
    }
}

/// <summary>Local task collection persistence payload.</summary>
public sealed class TaskCollectionSave
{
    /// <summary>Successful guide checkpoints. Legacy saves have no implied completions.</summary>
    public HashSet<int> guideGroups { get; set; } = new HashSet<int>();

    /// <summary>Interrupted dialogue requests retained across a claim or chapter change.</summary>
    public List<int> pendingDialogues { get; set; } = new List<int>();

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
