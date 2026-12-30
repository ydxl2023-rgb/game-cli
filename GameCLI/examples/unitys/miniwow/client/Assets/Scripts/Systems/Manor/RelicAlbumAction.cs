using System.Collections.Generic;

/// <summary>Actions understood by the catalog and its overlay pages.</summary>
internal enum RelicAlbumAction
{
    /// <summary>Close action.</summary>
    Close,
    /// <summary>Explore action.</summary>
    Explore,
    /// <summary>Select action.</summary>
    Select,
    /// <summary>Filter action.</summary>
    Filter,
    /// <summary>Inspect action.</summary>
    Inspect,
    /// <summary>Shift action.</summary>
    Shift,
    /// <summary>Toggle action.</summary>
    Toggle,
    /// <summary>Show crafting cost.</summary>
    Recipe,
    /// <summary>Commit material recipe.</summary>
    Craft,
    /// <summary>Show exchange donors.</summary>
    Exchange,
    /// <summary>Navigate to gold collection.</summary>
    Tax,
    /// <summary>Set action.</summary>
    Set,
    /// <summary>Reset action.</summary>
    Reset,
    /// <summary>Cost action.</summary>
    Cost,
    /// <summary>Batch action.</summary>
    Batch,
    /// <summary>Progress action.</summary>
    Progress,
    /// <summary>Convert action.</summary>
    Convert
}

/// <summary>Intent captured against the displayed state.</summary>
internal sealed class ReqRelicAlbum : UIRequestEvent
{
    /// <summary>Requested page action.</summary>
    public RelicAlbumAction action { get; set; }

    /// <summary>Requested crafting amount.</summary>
    public int amount { get; set; }

    /// <summary>Requested progression step.</summary>
    public RelicOperation operation { get; set; }

    /// <summary>Displayed ownership revision.</summary>
    public long revision { get; set; }

    /// <summary>Relic, set, filter or exchange target.</summary>
    public int id { get; set; }

    /// <summary>Batch members in order.</summary>
    public IReadOnlyList<int> ids { get; set; }

    /// <summary>Exchange units keyed by source relic.</summary>
    public IReadOnlyDictionary<int,int> sources { get; set; }
}
