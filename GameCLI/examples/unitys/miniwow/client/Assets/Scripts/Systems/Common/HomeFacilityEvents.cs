using Oathx.Core;

/// <summary>Reports that a facility page and its guide targets are initialized.</summary>
public sealed class HomeFacilityOpened : IEvent
{
    /// <summary>Optional guide whose page request produced this result.</summary>
    public TaskPresentationAction action
    { get; set; }

    /// <summary>Original building served by the initialized page.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Whether the page and guide targets were initialized successfully.</summary>
    public bool succeeded
    { get; set; }
}

/// <summary>Reports whether a facility page currently owns Home input.</summary>
public sealed class HomeFacilityPresentationChanged : IEvent
{
    /// <summary>Configured system owning the page.</summary>
    public int systemId
    { get; set; }

    /// <summary>Whether its page is open.</summary>
    public bool visible
    { get; set; }

    /// <summary>Whether this page explicitly replaces the main HUD while keeping the town visible.</summary>
    public bool hideMainUI
    { get; set; }

    /// <summary>Optional original building when one system serves several resident pages.</summary>
    public int buildingId
    { get; set; }
}
