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

    /// <summary>
    /// Replace the snapshot without sharing protocol objects.
    /// </summary>
    /// <param name="data">Committed task records.</param>
    public void Apply(IEnumerable<TaskData> data)
    {
        tasks.Clear();
        foreach (var task in data)
            tasks.Add(task.taskId, Copy(task));
    }

    /// <summary>Merge a newly activated event without replacing main story progress.</summary>
    /// <param name="task">Server insertion.</param>
    /// <returns>True on the first notification.</returns>
    public bool Activate(TaskData task)
    {
        return tasks.TryAdd(task.taskId, Copy(task));
    }

    /// <summary>
    /// Resolve the first unclaimed task in chapter order, including pending rewards.
    /// </summary>
    /// <returns>A detached task, or null after the configured chapters end.</returns>
    public TaskData GetCurrentTask()
    {
        foreach (var chapter in Config.Excel.taskChapterConfig.Values.OrderBy(value => value.ID))
        {
            foreach (var id in chapter.TaskIDs)
            {
                if (tasks.TryGetValue(id, out var task) && !task.claimed)
                    return Copy(task);
            }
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

        if (GetCurrentTask()?.taskId != taskId)
            return TaskStatus.Locked;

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
            claimed = task.claimed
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
    Claimed
}
