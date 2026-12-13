using System.Collections.Generic;
using Newtonsoft.Json;

/// <summary>Reusable facility interaction parameters stored in the task configuration.</summary>
public sealed class TaskParameters
{
    /// <summary>Interaction target.</summary>
    public int facilityId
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
        return condition == "InteractFacility" || condition == "RepairFacility";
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
