using Oathx.Core;

/// <summary>Reports completion or interruption of a scene-owned resident route.</summary>
public sealed class HomeResidentNavigationFinished : IEvent
{
    /// <summary>Exact guide presentation that owns this route completion.</summary>
    public TaskPresentationAction action
    { get; set; }

    /// <summary>Original building requested by the route.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Whether the player reached the destination.</summary>
    public bool arrived
    { get; set; }
}

/// <summary>Returns a deferred system activation to the guide owner before opening its page.</summary>
public sealed class HomeResidentSystemReady : IEvent
{
    /// <summary>Exact presentation still entitled to open the destination.</summary>
    public TaskPresentationAction action
    { get; set; }

    /// <summary>Original destination building.</summary>
    public int buildingId
    { get; set; }
}

/// <summary>Reports manual player input superseding an unfinished guide movement.</summary>
public sealed class HomeManualMovementStarted : IEvent { }
