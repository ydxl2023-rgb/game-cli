using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>
/// Holds the player's task snapshot and resolves the configured main task order.
/// </summary>
public sealed class TaskEntity : XEntity
{
    /// <summary>
    /// Server progress indexed by task identity.
    /// </summary>
    private readonly Dictionary<int, TaskData> tasks = new Dictionary<int, TaskData>();

    /// <summary>Resolved once when the server snapshot changes.</summary>
    private TaskData current;

    /// <summary>Read the resolved objective without copying or selecting a task.</summary>
    internal int snapshotRevision { get; private set; }
    internal int foregroundId => current?.taskId ?? 0;
    internal long foregroundProgress => current?.progress ?? 0;

    /// <summary>Chapter heads eligible for selection in this snapshot.</summary>
    private readonly HashSet<int> available = new HashSet<int>();

    /// <summary>Keep the well unavailable until the draw request settles.</summary>
    internal bool awaitingWater { get; set; }

    /// <summary>Closed service blocking an otherwise available objective.</summary>
    public int restingFacility { get; private set; }

    /// <summary>
    /// Replace the snapshot without sharing protocol objects.
    /// </summary>
    /// <param name="data">Committed task records.</param>
    public void Apply(IEnumerable<TaskData> data)
    {
        tasks.Clear();
        foreach (var task in data)
            tasks.Add(task.taskId, Copy(task));

        available.Clear();
        current = DirectorSystem.Current(tasks, out int facility, available);
        snapshotRevision++;
        restingFacility = facility;
    }

    /// <summary>
    /// Return the selected foreground objective, including pending rewards.
    /// </summary>
    /// <returns>A detached task, or null after the configured chapters end.</returns>
    public TaskData GetCurrentTask()
    {
        return current == null ? null : Copy(current);
    }

    /// <summary>Read one saved task including a pending pickup outside the foreground chain.</summary>
    /// <param name="taskId">Configured task identity.</param>
    /// <returns>Detached progress or null before the first receipt.</returns>
    public TaskData GetTask(int taskId)
    {
        return tasks.TryGetValue(taskId, out var task) ? Copy(task) : null;
    }

    /// <summary>Resume the first unfinished step of an accepted mail chain.</summary>
    public TaskData PendingStep(TaskParameters letter)
    {
        if (letter?.followUps == null)
            return null;

        foreach (int id in letter.followUps)
        {
            if (tasks.TryGetValue(id, out var step) && !step.claimed)
                return Copy(step);
        }

        return null;
    }

    /// <summary>
    /// Resolve presentation status without storing another progression flag.
    /// </summary>
    /// <param name="taskId">Configured task identity.</param>
    /// <returns>The current status, or locked for an unavailable task.</returns>
    public TaskStatus GetStatus(int taskId)
    {
        if (!tasks.TryGetValue(taskId, out var task))
            return TaskStatus.Locked;

        if (task.claimed)
            return TaskStatus.Claimed;

        if (task.failed)
            return TaskStatus.Failed;

        if (!available.Contains(taskId))
            return TaskStatus.Locked;

        if (current?.taskId != taskId)
            return task.waitingForNpc || task.interrupted || task.progress > 0
                ? TaskStatus.Suspended : TaskStatus.Available;

        return task.progress >= Config.Excel.taskConfig[taskId].Target ? TaskStatus.Ready : TaskStatus.Active;
    }

    /// <summary>
    /// Export an independent snapshot.
    /// </summary>
    /// <returns>Detached progress records.</returns>
    public List<TaskData> Capture()
    {
        return tasks.Values.Select(Copy).ToList();
    }

    /// <summary>
    /// Copy a server task record.
    /// </summary>
    /// <param name="task">Source record.</param>
    /// <returns>A detached record.</returns>
    private static TaskData Copy(TaskData task)
    {
        return new TaskData
        {
            taskId = task.taskId,
            progress = task.progress,
            claimed = task.claimed,
            failed = task.failed,
            harvestedSlots = task.harvestedSlots,
            cargoOnly = task.cargoOnly,
            cargoVisit = task.cargoVisit,
            cargoSeed = task.cargoSeed,
            cargoXRaw = task.cargoXRaw,
            cargoZRaw = task.cargoZRaw,
            interrupted = task.interrupted,
            waitingForNpc = task.waitingForNpc
        };
    }
}

/// <summary>
/// Task presentation states derived from authoritative progress and configured order.
/// </summary>
public enum TaskStatus
{
    /// <summary>Not yet the current task.</summary>
    Locked,
    /// <summary>Waiting for its gameplay condition.</summary>
    Active,
    /// <summary>Condition met and reward not yet received.</summary>
    Ready,
    /// <summary>Reward transaction committed.</summary>
    Claimed,
    /// <summary>Eligible but not selected for the task bar.</summary>
    Available,
    /// <summary>Waiting for a service or displaced by a higher priority task.</summary>
    Suspended,
    /// <summary>This run ended without a reward.</summary>
    Failed
}
