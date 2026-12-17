using Oathx.Widget;

/// <summary>Bound lists in the original exploration overlays.</summary>
public partial class VMManorDungeonDialogs : VM
{
    /// <summary>Temporary materials.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> backpackItems;

    /// <summary>Committed materials.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> overviewItems;

    /// <summary>Retained sweep.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> sweepItems;

    /// <summary>Old saved exploration.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> previousItems;

    /// <summary>Replacement exploration.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> newItems;

    /// <summary>Hired workers in progress.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonWorker> backpackWorkers;

    /// <summary>Confirmed hires.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonWorker> overviewWorkers;

    /// <summary>Pending rescues.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonWorker> sweepWorkers;

    /// <summary>Materials already granted by the sweep.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonItem> sweepDrops;

    /// <summary>Owned workers sorted by power, quality and instance.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMManorDungeonDismiss> dismissals;

    /// <summary>Selectable heroes.</summary>
    [Binding(typeof(SyncScrollRect))]
    VList<VMArenaHero> heroes;
}
