using UnityEngine;

/// <summary>Original map status-controller order, independent from durable excursion phases.</summary>
public enum ExploreMapHeroState
{
    /// <summary>No activity icon while the explorer leaves.</summary>
    None,
    /// <summary>Picking herbs at the current event.</summary>
    Herb,
    /// <summary>Fishing at the current event.</summary>
    Fishing,
    /// <summary>Mining at the current event.</summary>
    Mining,
    /// <summary>Traveling towards the next event.</summary>
    Move,
    /// <summary>Fighting at the current event.</summary>
    Battle
}

/// <summary>Detached actual exploration data consumed by the map presentation.</summary>
public sealed class ExploreMapHeroSnapshot
{
    /// <summary>Stable owned hero identity.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original exploration area identity.</summary>
    public int areaId
    { get; set; }

    /// <summary>Current position in the original map coordinate space.</summary>
    public Vector2 position
    { get; set; }

    /// <summary>Activity selected from the actual excursion phase and event.</summary>
    public ExploreMapHeroState state
    { get; set; }

    /// <summary>Actual local energy numerator, distinct from battle health.</summary>
    public int stamina
    { get; set; }

    /// <summary>Capacity using the same unit as the actual energy numerator.</summary>
    public int staminaCapacity
    { get; set; }
}
