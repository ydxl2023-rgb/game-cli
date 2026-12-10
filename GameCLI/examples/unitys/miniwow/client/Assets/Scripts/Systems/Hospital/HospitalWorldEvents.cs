using Oathx.Core;

/// <summary>Releases the current hospital's world routes when its scheduling attachment is removed.</summary>
public sealed class HospitalAttachmentReleased : IEvent { }

/// <summary>Requests scene navigation after hospital access was accepted.</summary>
public sealed class HospitalNavigationRequested : IEvent
{
    /// <summary>Optional task guide owning the existing hospital route.</summary>
    public TaskPresentationAction action
    { get; set; }
}

/// <summary>Reports the patient's actual arrival without performing a transaction in the scene.</summary>
public sealed class HospitalHeroArrived : IEvent
{
    /// <summary>Actual Home attachment that installed this route.</summary>
    public HomeHospitalRuntime routeOwner
    { get; set; }

    /// <summary>Persistent visit identity frozen when the route began.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual patient identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Exact phase that owns this arrival.</summary>
    public HospitalVisitPhase phase
    { get; set; }

    /// <summary>Whether the original reachable endpoint was actually reached.</summary>
    public bool arrived
    { get; set; } = true;
}

/// <summary>Requests the scene-owned repair cost presentation.</summary>
public sealed class HospitalRepairPresentationRequested : IEvent
{
    /// <summary>Building to repair.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Whether the current inventory covers construction.</summary>
    public bool affordable
    { get; set; }
}
