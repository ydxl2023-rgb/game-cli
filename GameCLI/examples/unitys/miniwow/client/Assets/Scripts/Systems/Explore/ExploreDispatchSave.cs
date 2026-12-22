using System;

/// <summary>Durable ownership stages of one actually dispatched hero.</summary>
public enum ExploreDispatchPhase
{
    /// <summary>The hero is available in the village.</summary>
    Home,
    /// <summary>The original world actor is walking through the transfer point to the exit.</summary>
    Departing,
    /// <summary>The actual map instance is following its frozen source-derived path.</summary>
    Moving,
    /// <summary>The hero is executing its accepted local gathering event.</summary>
    Executing,
    /// <summary>The map instance is returning to the native map origin.</summary>
    LeavingMap,
    /// <summary>The original world actor is returning from the exit to its village position.</summary>
    Returning,
    /// <summary>A live battle owns the heroes, so exploration cannot issue world routes.</summary>
    Suspended,
    /// <summary>An interrupted map instance has returned its world actor for the original transfer walk.</summary>
    Recalling
}

/// <summary>Detached persisted state of one real dispatch, using plain numeric coordinates.</summary>
public sealed class ExploreDispatchSave
{
    /// <summary>Frozen accepted hunting input and output, absent for gathering or old saves.</summary>
    public ExploreHuntingSave hunting
    { get; set; }

    /// <summary>Stable owned hero configuration identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Unique departure identity used to reject retired world-arrival notifications.</summary>
    public string dispatchId
    { get; set; }

    /// <summary>Actual original exploration area.</summary>
    public int areaId
    { get; set; }

    /// <summary>Current durable dispatch stage.</summary>
    public ExploreDispatchPhase phase
    { get; set; }

    /// <summary>Current native five-point energy, independent from battle health.</summary>
    public int stamina
    { get; set; }

    /// <summary>Native capacity frozen when this hero first dispatches.</summary>
    public int staminaCapacity
    { get; set; }

    /// <summary>Accepted event configuration identity.</summary>
    public int eventId
    { get; set; }

    /// <summary>Accepted native activity controller state.</summary>
    public ExploreMapHeroState eventState
    { get; set; }

    /// <summary>Native power already accepted by the local event response and applied only at execution completion.</summary>
    public int pendingStamina
    { get; set; }

    /// <summary>Persisted random seed for the local response adapter.</summary>
    public int seed
    { get; set; }

    /// <summary>Accepted event sequence within the current departure.</summary>
    public int sequence
    { get; set; }

    /// <summary>UTC start of the current timed stage.</summary>
    public long startedTicks
    { get; set; }

    /// <summary>UTC end of the current timed stage.</summary>
    public long endTicks
    { get; set; }

    /// <summary>Native map path start horizontal coordinate.</summary>
    public float startX
    { get; set; }

    /// <summary>Native map path start vertical coordinate.</summary>
    public float startY
    { get; set; }

    /// <summary>Native quadratic control horizontal coordinate.</summary>
    public float controlX
    { get; set; }

    /// <summary>Native quadratic control vertical coordinate.</summary>
    public float controlY
    { get; set; }

    /// <summary>Native map path destination horizontal coordinate.</summary>
    public float targetX
    { get; set; }

    /// <summary>Native map path destination vertical coordinate.</summary>
    public float targetY
    { get; set; }

    /// <summary>Fork a transaction root while retaining immutable inputs.</summary>
    /// <returns>Unpublished copy. Mutable child collections must be detached before modification.</returns>
    internal ExploreDispatchSave Fork()
    {
        return (ExploreDispatchSave)MemberwiseClone();
    }
}
