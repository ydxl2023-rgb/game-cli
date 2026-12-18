using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Reusable facility interaction parameters stored in the task configuration.</summary>
public sealed class TaskParameters
{
    /// <summary>Consumable required to help this guest.</summary>
    public int useItemId { get; set; }

    /// <summary>World X of the injured guest.</summary>
    public float patientX { get; set; }

    /// <summary>World Z of the injured guest.</summary>
    public float patientZ { get; set; }

    /// <summary>Preferred side of the patient for the chief.</summary>
    public float standX { get; set; }

    /// <summary>Depth of the interaction point.</summary>
    public float standZ { get; set; }

    /// <summary>Allowed distance from the interaction point.</summary>
    public float standRadius { get; set; }

    /// <summary>First patrol point after recruitment, in village coordinates.</summary>
    public float? patrolX { get; set; }

    /// <summary>Depth of the recruit's initial patrol point.</summary>
    public float? patrolZ { get; set; }

    /// <summary>Optional speech before dialogue or upon recruitment.</summary>
    public string speech { get; set; }

    /// <summary>Optional event that inserts a priority objective into the chapter.</summary>
    public string trigger { get; set; }

    /// <summary>Recruitment record of the hero requesting assistance after revival.</summary>
    public int senderRecruitId { get; set; }

    /// <summary>Objectives inserted with this event in chapter order.</summary>
    public int[] followUps { get; set; }

    /// <summary>Recruitment record providing a temporary visitor before joining the roster.</summary>
    public int visitorTaskId { get; set; }

    /// <summary>Customer appearance and village trade route.</summary>
    public int customerId { get; set; }

    /// <summary>Entrance outside the fence.</summary>
    public float entryX { get; set; }

    /// <summary>Entrance depth.</summary>
    public float entryZ { get; set; }

    /// <summary>Departure lane outside the village.</summary>
    public float exitX { get; set; }

    /// <summary>Departure depth.</summary>
    public float exitZ { get; set; }

    /// <summary>Pickup yard lateral position.</summary>
    public float yardX { get; set; }

    /// <summary>Pickup yard depth.</summary>
    public float yardZ { get; set; }

    /// <summary>Village minutes between customer visits.</summary>
    public int intervalMinutes { get; set; }

    /// <summary>Ground pickup X coordinate.</summary>
    public float pickupX
    { get; set; }

    /// <summary>Ground pickup Z coordinate.</summary>
    public float pickupZ
    { get; set; }

    /// <summary>Distance required to collect the ground item.</summary>
    public float pickupRadius
    { get; set; }

    /// <summary>Optional invasion group triggered by task completion.</summary>
    public int raidGroupId
    { get; set; }

    /// <summary>Optional notice for a wave launched by this activity.</summary>
    public string raidMessage
    { get; set; }

    /// <summary>Guide the chief to this conversation after the specified clinic reopens.</summary>
    public int guideAfterRepair
    { get; set; }

    /// <summary>Begin the handoff automatically when the recipient is in reach.</summary>
    public bool autoDeliver
    { get; set; }

    /// <summary>Walk from the tent entrance to the healer before settling the fee.</summary>
    public bool walkOut
    { get; set; }

    /// <summary>Lines shown before starting the configured interaction.</summary>
    public DialogueLine[] dialogue
    { get; set; }

    /// <summary>Committed admission that keeps this guest inside during errands.</summary>
    public int admissionTaskId
    { get; set; }

    /// <summary>Maximum distance for personal delivery along the courier route.</summary>
    public float deliveryRadius
    { get; set; }

    /// <summary>Task letters require an explicit start from the inbox.</summary>
    public VillageMailType mailType
    { get; set; }

    /// <summary>Unique story letter identity.</summary>
    public int letterId
    { get; set; }

    /// <summary>Sender shown in the inbox.</summary>
    public string author
    { get; set; }

    /// <summary>Letter title.</summary>
    public string subject
    { get; set; }

    /// <summary>Letter body.</summary>
    public string message
    { get; set; }

    /// <summary>Inclusive period opening hour.</summary>
    public int startHour
    { get; set; }

    /// <summary>Exclusive period closing hour.</summary>
    public int endHour
    { get; set; }

    /// <summary>Receipt that supersedes a newly inserted gate.</summary>
    public int skipIf
    { get; set; }

    /// <summary>Hospital admission objective.</summary>
    public int careTaskId
    { get; set; }

    /// <summary>Optional walkable admission point, independent of the doctor.</summary>
    public float? entranceX
    { get; set; }

    /// <summary>World Z of the admission point.</summary>
    public float? entranceZ
    { get; set; }

    /// <summary>Patient movement in world units per second.</summary>
    public float walkSpeed
    { get; set; }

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

    /// <summary>Test a village hour, including a period that spans midnight.</summary>
    /// <param name="hour">Current village hour.</param>
    /// <returns>Whether the period is open.</returns>
    public bool IncludesHour(int hour)
    {
        return startHour < endHour ? hour >= startHour && hour < endHour : hour >= startHour || hour < endHour;
    }

    /// <summary>Collect the story letters used by the active chapters.</summary>
    /// <returns>Configured letter content indexed by mail identity.</returns>
    public static Dictionary<int, TaskParameters> Letters()
    {
        return Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs)
            .Where(id => Config.Excel.taskConfig[id].Condition == "CollectMail")
            .Select(Read).ToDictionary(value => value.letterId);
    }

    /// <summary>Find the recruitment task assigned to a facility function.</summary>
    /// <param name="function">Configured facility function.</param>
    /// <returns>Recruitment identity and work parameters.</returns>
    public static (int id, TaskParameters job) Worker(string function)
    {
        return Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs)
            .Where(id => Config.Excel.taskConfig[id].Condition == "RecruitWorker")
            .Select(id => (id, job: Read(id)))
            .SingleOrDefault(value => Config.Excel.facilityConfig[value.job.facilityId].Function == function);
    }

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
        return condition == "GatherHerb" || condition == "BrewMedicine"
            || condition == "RescueHero" || condition == "ReceiveFreeHero" || condition == "PurchaseItem"
            || condition == "ProduceItem" || condition == "TreatHero"
            || condition == "UseFood" || condition == "CallGryphon"
            || condition == "UnlockFacility" || condition == "RecruitWorker" || condition == "StockOrder";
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

/// <summary>One exchange in an ordered task conversation.</summary>
public sealed class DialogueLine
{
    /// <summary>Speaker name.</summary>
    public string speaker
    { get; set; }

    /// <summary>Spoken text.</summary>
    public string text
    { get; set; }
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
