using Oathx.Widget;

/// <summary>One lord returned by the manor search or enemy list.</summary>
public partial class VMManorRival : VM
{
    /// <summary>Identity used by the search result actions.</summary>
    public long uid
    { get; set; }

    /// <summary>Position in the current neighbor list, negative for enemies.</summary>
    public int sourceIndex
    { get; set; }

    /// <summary>Resource definition IDs in the advertised order.</summary>
    public int[] resources
    { get; set; }

    /// <summary>Whether this enemy is pinned.</summary>
    public bool starred
    { get; set; }

    /// <summary>Whether the player has an active raid here.</summary>
    public bool looting
    { get; set; }

    /// <summary>Whether this neighbor has a pending invitation.</summary>
    public bool invited
    { get; set; }

    /// <summary>Local lord name.</summary>
    [Binding(typeof(SyncText))]
    string displayName;

    /// <summary>Visit this lord.</summary>
    [Binding]
    ButtonClick goClick;

    /// <summary>Toggle this enemy's pin.</summary>
    [Binding]
    ButtonClick topClick;

    /// <summary>Open this neighbor's invitation.</summary>
    [Binding]
    ButtonClick inviteClick;
}
