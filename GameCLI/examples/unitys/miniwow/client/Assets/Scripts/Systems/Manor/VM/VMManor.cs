using Oathx.Widget;

/// <summary>Original manor actions with a reusable list of player-owned workers.</summary>
public partial class VMManor : VM
{
    /// <summary>Return to the town.</summary>
    [Binding]
    ButtonClick leaveClick;

    /// <summary>Open dispatch.</summary>
    [Binding]
    ButtonClick defendClick;

    /// <summary>Select available workers by power.</summary>
    [Binding]
    ButtonClick quickClick;

    /// <summary>Commit the selection.</summary>
    [Binding]
    ButtonClick dispatchClick;

    /// <summary>Open the blessing screen.</summary>
    [Binding]
    ButtonClick auraClick;

    /// <summary>Apply the quoted upgrade.</summary>
    [Binding]
    ButtonClick blessClick;

    /// <summary>Worker selection.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorWorker> workers;

    /// <summary>Permanent roster.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorWorker> roster;

    /// <summary>Source list for neighbors.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorRival> neighbors;

    /// <summary>Source list for enemies.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorRival> enemies;

    /// <summary>Source list for logs.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorLog> logs;

    /// <summary>Source list for attackHelpers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorHelper> attackHelpers;

    /// <summary>Source list for defendHelpers.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorHelper> defendHelpers;

    /// <summary>Jobs across all territories.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorQueue> queueRows;

    /// <summary>Every pending delivery stack.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorGrant> grantRows;
}
