using Oathx.Core;

/// <summary>
/// Reports the current task after Home readiness or a committed task update.
/// </summary>
public sealed class TaskChanged : IEvent
{
    /// <summary>Newly hired station contract, absent on roster refresh.</summary>
    public int hireTaskId { get; set; }

    /// <summary>Current task, or null after the configured sequence ends.</summary>
    public TaskData task
    { get; set; }

    /// <summary>Paid portions including the first story delivery.</summary>
    public long deliveredPortions { get; set; }

    /// <summary>Completed expedition whose cargo just arrived.</summary>
    public int expeditionId { get; set; }

    /// <summary>Derived current task state.</summary>
    public TaskStatus status
    { get; set; }
}

/// <summary>
/// Requests navigation or story guidance for the active task.
/// </summary>
public sealed class TaskGuideRequested : IEvent
{
    /// <summary>Task whose guidance should be displayed.</summary>
    public int taskId
    { get; set; }

    /// <summary>Configured guide entry; zero leaves guidance to the story.</summary>
    public int guideId
    { get; set; }
}

/// <summary>
/// Reports a completed scripted interaction, not an arbitrary task completion.
/// </summary>
public sealed class TaskTalkFinished : IEvent
{
    /// <summary>Completed world minute for a time gated objective.</summary>
    public long villageMinute
    { get; set; }

    /// <summary>Task associated with the finished story interaction.</summary>
    public int taskId
    { get; set; }
}

/// <summary>
/// Requests the current task's action: guidance while active, or reward when ready.
/// </summary>
public sealed class TaskActionRequested : IEvent
{
}

/// <summary>
/// Reports a rejected task operation without advancing the flow.
/// </summary>
public sealed class TaskRequestFailed : IEvent
{
    /// <summary>Business failure returned by the server.</summary>
    public ServerError error
    { get; set; }
}

/// <summary>Request a task interaction at the player's logical position.</summary>
public sealed class TaskInteractRequested : IEvent
{
    /// <summary>Mission material collected during this sortie, or zero.</summary>
    public int collectedMaterialId { get; set; }

    /// <summary>Identity shared by all rooms of one expedition.</summary>

    public string expeditionId { get; set; }

    /// <summary>Room and route identity for the expedition checkpoint.</summary>
    public int levelNumber { get; set; }

    public int routeSeed { get; set; }

    /// <summary>One-based crop bed selected in Home.</summary>
    public int plotId { get; set; }

    /// <summary>Logical minute of the farm interaction.</summary>
    public long villageMinute { get; set; }

    /// <summary>Damaged world building for a paid reconstruction.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Recruited hero identities selected for the expedition.</summary>
    public int[] heroIds
    { get; set; }

    /// <summary>Number of expedition enemies defeated.</summary>
    public int defeatedCount
    { get; set; }

    /// <summary>Interaction requested by the player.</summary>
    public TaskOperation operation
    { get; set; }

    /// <summary>Consumable that supplied this skill.</summary>
    public int itemId { get; set; }

    /// <summary>Skill completing the environmental interaction.</summary>
    public int skillId
    { get; set; }

    /// <summary>Completed fixed-time channel duration.</summary>
    public long durationRaw
    { get; set; }

    /// <summary>Configured task identity.</summary>
    public int taskId
    { get; set; }

    /// <summary>Configured facility identity.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Fixed point world X.</summary>
    public long xRaw
    { get; set; }

    /// <summary>Fixed point world Z.</summary>
    public long zRaw
    { get; set; }
}

/// <summary>Committed purchase, order or delivery.</summary>
public sealed class ProductionChanged : IEvent
{
    /// <summary>Complete recipes paid for by this interaction.</summary>
    public long deliveredPortions { get; set; }

    /// <summary>Committed counter product or ingredient.</summary>
    public int productId { get; set; }

    /// <summary>Damaged world building for a paid reconstruction.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Interaction requested by the player.</summary>
    public TaskOperation operation
    { get; set; }

    /// <summary>Facility processing the order.</summary>
    public int facilityId
    { get; set; }

    /// <summary>Recipe task identity.</summary>
    public int taskId
    { get; set; }
}
