using Oathx.Core;

/// <summary>Requests scene navigation after hospital access was accepted.</summary>
public sealed class HospitalNavigationRequested : IEvent
{
    /// <summary>Optional task guide owning the existing hospital route.</summary>
    public TaskPresentationAction action
    { get; set; }
}

/// <summary>Reports the patient's actual arrival without performing a transaction in the scene.</summary>
public sealed class HospitalPatientArrived : IEvent { }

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
