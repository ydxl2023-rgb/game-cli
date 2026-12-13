using Oathx.Core;

/// <summary>
/// Reports the current task after Home readiness or a committed task update.
/// </summary>
public sealed class TaskChanged : IEvent
{
    /// <summary>Current task, or null after the configured sequence ends.</summary>
    public TaskData task
    { get; set; }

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
