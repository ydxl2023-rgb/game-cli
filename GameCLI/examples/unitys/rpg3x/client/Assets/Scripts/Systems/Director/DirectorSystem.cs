using System.Collections.Generic;
using System.Linq;

/// <summary>Resolve the same foreground objective on the server and in the task bar.</summary>
public static class DirectorSystem
{
    /// <summary>Attendance is shared by scene visibility and task dispatch.</summary>
    public static bool WorksAtNight(Config.Facility facility)
    {
        return facility.Function is "Recruit" or "Heal" or "Explore" or "SpiritHealer" or "Cashier";
    }

    /// <summary>Apply the same prerequisite to new dispatches and previously issued tasks.</summary>
    public static bool IsOpen(TaskParameters rule, IReadOnlyDictionary<int, TaskData> tasks)
    {
        return rule.openAfter == 0 || tasks.TryGetValue(rule.openAfter, out var milestone) && milestone.claimed;
    }

    /// <summary>Choose the highest interrupt priority, preserving chapter order for ties.</summary>
    /// <param name="tasks">Committed progress, including temporarily dispatched tasks.</param>
    /// <returns>The foreground record or null when all chapters are complete.</returns>
    public static TaskData Current(IReadOnlyDictionary<int, TaskData> tasks)
    {
        TaskData current = null;
        int priority = -1;

        foreach (var chapter in Config.Excel.taskChapterConfig.Values.OrderBy(value => value.ID))
        {
            bool waiting = false;
            foreach (int id in chapter.TaskIDs)
            {
                if (!tasks.TryGetValue(id, out var task) || (task.claimed && !waiting))
                    continue;

                if (!IsOpen(TaskParameters.Definition(id), tasks))
                    continue;

                // An independent dispatch starts a new chain, even if its first step is already done.
                var rule = Config.Excel.taskDirectorConfig.Values.FirstOrDefault(value => value.TaskId == id);
                if (rule != null)
                    waiting = false;

                if (task.waitingForNpc)
                    waiting = true;

                if (waiting || task.claimed)
                    continue;

                int score = 0;
                if (rule != null)
                    score = rule.Interrupt == 0 ? -1 : rule.Priority;

                if (current == null || score > priority)
                {
                    current = task;
                    priority = score;
                }

                if (rule == null)
                    break;
            }
        }

        return current;
    }
}
