using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Reusable facility interaction parameters stored in the task configuration.</summary>
public sealed class TaskParameters
{
    /// <summary>Enemy group in the world spawn configuration.</summary>
    public int groupId
    { get; set; }

    /// <summary>Required number of healthy recruits.</summary>
    public int partySize
    { get; set; }

    /// <summary>Completed task that consumed the expedition supplies.</summary>
    public int supplyTaskId
    { get; set; }

    /// <summary>Interaction target.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Facility that must already be operational before this activity.</summary>
    public int requiredFacilityId
    { get; set; }

    /// <summary>Skill required by a learning or environmental task.</summary>
    public int skillId
    { get; set; }

    /// <summary>Character template for the recruited hero.</summary>
    public int heroConfigId
    { get; set; }

    /// <summary>Display name for the recruit.</summary>
    public string heroName
    { get; set; }

    /// <summary>Required rescue record.</summary>
    public int rescueTaskId
    { get; set; }

    /// <summary>Recruit record identifying the patient.</summary>
    public int recruitTaskId
    { get; set; }

    /// <summary>Time spent clearing the obstruction.</summary>
    public int clearSeconds
    { get; set; }

    /// <summary>Duration of the main interaction in seconds.</summary>
    public int duration
    { get; set; }

    /// <summary>Active work seconds per delivery.</summary>
    public int productionSeconds
    { get; set; }

    /// <summary>Currency and quantity per delivery.</summary>
    public TaskResource output
    { get; set; }

    /// <summary>Find the recruitment task assigned to a facility function.</summary>
    /// <param name="function">Configured facility function.</param>
    /// <returns>Recruitment identity and work parameters.</returns>
    public static (int id, TaskParameters job) Worker(string function)
    {
        return Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs)
            .Where(id => Config.Excel.taskConfig[id].Condition == "RecruitWorker")
            .Select(id => (id, job: Read(id)))
            .Single(value => Config.Excel.facilityConfig[value.job.facilityId].Function == function);
    }

    /// <summary>Action button caption.</summary>
    public string caption
    { get; set; }

    /// <summary>Caption during debris removal.</summary>
    public string clearCaption
    { get; set; }

    /// <summary>Resources consumed once when the interaction succeeds.</summary>
    public List<TaskResource> costs
    { get; set; } = new List<TaskResource>();

    /// <summary>Facilities unlocked when rewards are committed.</summary>
    public List<int> unlockFacilities
    { get; set; } = new List<int>();

    /// <summary>Recognize configured facility task conditions.</summary>
    /// <param name="condition">Condition name from the task table.</param>
    /// <returns>Whether the condition uses a facility target.</returns>
    public static bool IsFacility(string condition)
    {
        return condition == "InteractFacility" || condition == "RepairFacility" || condition == "UnlockFacility";
    }

    /// <summary>Recognize interactive tasks that do not unlock their destination.</summary>
    /// <param name="condition">Configured completion rule.</param>
    /// <returns>Whether the action uses the facility prompt.</returns>
    public static bool IsActivity(string condition)
    {
        return condition == "RescueHero" || condition == "ReceiveFreeHero" || condition == "PurchaseItem"
            || condition == "ProduceItem" || condition == "TreatHero"
            || condition == "UseFood" || condition == "CallGryphon"
            || condition == "UnlockFacility" || condition == "RecruitWorker";
    }

    /// <summary>Protect the largest pending resource deficit along the remaining task chain.</summary>
    /// <param name="records">Current progress and reward receipts.</param>
    /// <param name="resourceId">Resource spent by the proposed trade.</param>
    /// <returns>Minimum balance needed before the next task.</returns>
    public static long GetReserve(IEnumerable<TaskData> records, int resourceId)
    {
        var progress = records.ToDictionary(value => value.taskId);
        long deficit = 0;
        long reserve = 0;
        foreach (var chapter in Config.Excel.taskChapterConfig.Values.OrderBy(value => value.ID))
        {
            foreach (int id in chapter.TaskIDs)
            {
                if (!progress.TryGetValue(id, out var task) || task.claimed)
                    continue;

                var config = Config.Excel.taskConfig[id];
                if (task.progress < config.Target && (IsFacility(config.Condition) || IsActivity(config.Condition)))
                {
                    deficit += Read(id).costs.Where(cost => cost.id == resourceId).Sum(cost => cost.number);
                    reserve = System.Math.Max(reserve, deficit);
                }

                deficit -= config.Rewards.Where(reward => reward.Id == resourceId).Sum(reward => reward.Num);
            }
        }

        return reserve;
    }

    /// <summary>Read typed parameters without interpreting task identities.</summary>
    /// <param name="taskId">Configured task.</param>
    /// <returns>Detached interaction parameters.</returns>
    public static TaskParameters Read(int taskId)
    {
        return JsonConvert.DeserializeObject<TaskParameters>(Config.Excel.taskConfig[taskId].Parameters);
    }
}

/// <summary>Configured resource quantity.</summary>
public sealed class TaskResource
{
    /// <summary>Resource identity.</summary>
    public int id
    { get; set; }

    /// <summary>Required amount.</summary>
    public long number
    { get; set; }
}
