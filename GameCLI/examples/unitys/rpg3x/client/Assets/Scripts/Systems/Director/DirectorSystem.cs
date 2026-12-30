using System.Collections.Generic;
using System.Linq;

/// <summary>Resolve the same foreground objective on the server and in the task bar.</summary>
public static class DirectorSystem
{
    /// <summary>Night pressure does not require a claimed ignition task or an empty quest slot.</summary>
    public static bool NightSiegeDue(CampfireRules rules, CampfireData fire, long minute, bool standing,
        long nextWave, int living, int count)
    {
        long hourMinute = minute % 1440;
        bool night = hourMinute >= rules.night || hourMinute < rules.dawn;

        return night && minute >= nextWave && living + count <= rules.nightSiege.maxAlive
            && (!standing || !rules.Burning(fire, minute));
    }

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

    /// <summary>Find a directed visit once its delivery is complete, independently of the task bar.</summary>
    public static TaskData MealOrder(IEnumerable<TaskData> records, TaskParameters service)
    {
        var tasks = records.ToDictionary(task => task.taskId);
        foreach (var task in tasks.Values)
        {
            if (task.claimed || Config.Excel.taskConfig[task.taskId].Condition != "ServeCustomers")
                continue;

            var order = TaskParameters.Definition(task.taskId);
            if (order.senderRecruitId > 0 && order.facilityId == service.facilityId
                && order.materialId == service.materialId && IsOpen(order, tasks)
                && (order.background || Current(tasks)?.taskId == task.taskId))
                return task;
        }

        return null;
    }

    /// <summary>Match a suspended restock chain to the service awaiting its delivery.</summary>
    private static bool WaitingForSupply(int facilityId, IReadOnlyDictionary<int, TaskData> tasks)
    {
        foreach (var rule in Config.Excel.taskDirectorConfig.Values)
        {
            if (rule.Mode != "Restock" || !tasks.ContainsKey(rule.TaskId))
                continue;

            var request = TaskParameters.Definition(rule.TaskId);
            if (request.facilityId == facilityId && request.followUps.Any(id =>
                tasks.TryGetValue(id, out var step) && step.waitingForNpc))
                return true;
        }

        return false;
    }

    /// <summary>Resolve the workplace needed before a local objective can be performed.</summary>
    public static int RequiredBuilding(TaskParameters step, CampfireRules fire)
    {
        if (step == null || step.trigger == "HeroDeath")
            return 0;

        if (step.guide == "Hearth" && step.shortageGuide == "Board")
            return fire.buildingId;

        int id = step.requiredFacilityId;
        if (id == 0 && !step.outdoor && step.pickupRadius == 0 && (step.activity || step.partySize > 0))
            id = step.facilityId;

        return id > 0 && Config.Excel.facilityConfig.TryGetValue(id, out var facility) ? facility.BuildingId : 0;
    }

    /// <summary>Only an empty task bar or an idle placeholder accepts a director assignment.</summary>
    public static bool IsIdle(TaskData task)
    {
        return task == null || TaskParameters.Definition(task.taskId).type == TaskType.Idle;
    }

    /// <summary>Choose the highest interrupt priority, preserving chapter order for ties.</summary>
    /// <param name="tasks">Committed progress, including temporarily dispatched tasks.</param>
    /// <returns>The foreground record or null when all chapters are complete.</returns>
    public static TaskData Current(IReadOnlyDictionary<int, TaskData> tasks)
    {
        return Current(tasks, out _);
    }

    /// <summary>Report the first blocked objective reached in chapter order, excluding future steps.</summary>
    public static TaskData Current(IReadOnlyDictionary<int, TaskData> tasks, out int restingFacility,
        HashSet<int> available = null)
    {
        restingFacility = 0;
        TaskData current = null;
        TaskData errand = null;
        int priority = -1;

        foreach (var chapter in Config.Excel.taskChapterConfig.Values.OrderBy(value => value.ID))
        {
            bool waiting = false;
            foreach (int id in chapter.TaskIDs)
            {
                if (!tasks.TryGetValue(id, out var task) || task.failed || (task.claimed && !waiting))
                    continue;

                var objective = TaskParameters.Definition(id);
                if (objective.background || !IsOpen(objective, tasks))
                    continue;

                // A patient waiting for a closed supplier cannot start treatment or the discharge story.
                if (waiting && Config.Excel.taskConfig[id].Condition == "WaitForCare"
                    && WaitingForSupply(TaskParameters.Definition(id).facilityId, tasks))
                    break;

                // An independent dispatch starts a new chain, even if its first step is already done.
                var rule = Config.Excel.taskDirectorConfig.Values.FirstOrDefault(value => value.TaskId == id);
                if (rule != null)
                    waiting = false;

                if (task.waitingForNpc && !waiting)
                {
                    available?.Add(id);
                    waiting = true;
                    if (restingFacility == 0)
                        restingFacility = TaskParameters.Definition(id).facilityId;
                }

                if (waiting || task.claimed)
                    continue;

                available?.Add(id);
                if (rule?.Mode == "Errand" || rule == null && objective.openAfter > 0
                    && Config.Excel.taskDirectorConfig.Values.Any(owner => owner.Mode == "Errand"
                        && owner.TaskId == objective.openAfter
                        && TaskParameters.Definition(owner.TaskId).followUps?.Contains(id) == true))
                {
                    errand ??= task;
                    continue;
                }

                int score = objective.priority;
                if (rule != null)
                    score = rule.Interrupt == 0 ? -1 : rule.Priority;

                if (current == null || (IsIdle(current) && !IsIdle(task))
                    || IsIdle(current) == IsIdle(task) && score > priority)
                {
                    current = task;
                    priority = score;
                }

                if (rule == null)
                    break;
            }
        }

        if (errand != null && IsIdle(current))
            return errand;

        return current;
    }
}
