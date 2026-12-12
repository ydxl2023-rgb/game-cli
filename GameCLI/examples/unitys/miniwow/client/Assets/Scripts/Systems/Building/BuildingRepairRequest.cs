using Oathx.Core;
using UnityEngine;

/// <summary>Original confirmation paths with different pre-commit presentation.</summary>
public enum BuildingRepairOrigin
{
    /// <summary>The world operation bubble requires navigation and the original five-item flight.</summary>
    OperationBubble,

    /// <summary>The nearby entrance opens the original type-three main function button.</summary>
    Entrance
}

/// <summary>One actual repair interaction, shared by its navigation and visual completion callbacks.</summary>
public sealed class BuildingRepairRequest
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Actual unbuilt level displayed when this interaction was accepted.</summary>
    public int expectedLevel
    { get; set; }

    /// <summary>Original first cost item represented by the source flight.</summary>
    public int itemId
    { get; set; }

    /// <summary>Original displayed quantity; every economic cost is revalidated at commit.</summary>
    public long itemCount
    { get; set; }

    /// <summary>Original world operation or nearby main-button path.</summary>
    public BuildingRepairOrigin origin
    { get; set; }
}

/// <summary>Opens the original main function button for a nearby unbuilt facility.</summary>
public sealed class BuildingRepairOpenRequested : IEvent
{
    /// <summary>Original building identity.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Optional real task navigation whose target becomes ready with this confirmation.</summary>
    public TaskPresentationAction guide
    { get; set; }

    /// <summary>Whether the active repair owner accepted the actual opening.</summary>
    public bool accepted
    { get; set; }
}

/// <summary>Hands the initialized world widget to Home for explicit scene binding.</summary>
public sealed class BuildingRepairEntriesReady : IEvent
{
    /// <summary>Actual initialized world widget owned by the UI framework.</summary>
    public UIBuildingRepairEntries widget
    { get; set; }
}

/// <summary>Requests a real existing Home navigation route for one original repair action.</summary>
public sealed class BuildingRepairNavigationRequested : IEvent
{
    /// <summary>Exact actual repair interaction owning the route.</summary>
    public BuildingRepairRequest request
    { get; set; }
}

/// <summary>Returns actual Home route arrival or interruption to its exact repair owner.</summary>
public sealed class BuildingRepairNavigationFinished : IEvent
{
    /// <summary>Exact original repair interaction.</summary>
    public BuildingRepairRequest request
    { get; set; }

    /// <summary>Whether the actual route reached the original building interaction point.</summary>
    public bool arrived
    { get; set; }
}

/// <summary>Cancels only the actual Home route owned by an unfinished original repair interaction.</summary>
public sealed class BuildingRepairNavigationCancelled : IEvent
{
    /// <summary>Exact original repair interaction whose actual movement must stop.</summary>
    public BuildingRepairRequest request
    { get; set; }
}

/// <summary>Disables and restores manual movement only during the original item flight.</summary>
public sealed class BuildingRepairMovementChanged : IEvent
{
    /// <summary>Actual visual interaction owning this movement gate.</summary>
    public BuildingRepairRequest request
    { get; set; }

    /// <summary>Whether the source flight has returned movement control.</summary>
    public bool enabled
    { get; set; }
}

/// <summary>Reports the original last-coin arrival or explicit cancellation before any repair payment.</summary>
public sealed class BuildingRepairFlightFinished : IEvent
{
    /// <summary>Exact visual interaction being completed.</summary>
    public BuildingRepairRequest request
    { get; set; }

    /// <summary>Whether every source coin reached its original target.</summary>
    public bool succeeded
    { get; set; }
}

/// <summary>Hides or restores only the main task and tab controls around the original type-three button.</summary>
public sealed class BuildingRepairConfirmationChanged : IEvent
{
    /// <summary>Whether the actual original bottom confirmation is visible.</summary>
    public bool visible
    { get; set; }
}
