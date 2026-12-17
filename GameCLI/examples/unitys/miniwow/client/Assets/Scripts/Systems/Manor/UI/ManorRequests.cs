using System.Collections.Generic;

/// <summary>Original resource refresh choices.</summary>
public enum ManorRefresh
{
    /// <summary>Interval grant.</summary>
    Free,
    /// <summary>Daily stepped ticket cost.</summary>
    Ticket = 2,
    /// <summary>Level-specific timber card.</summary>
    Timber = 3
}

/// <summary>Player decisions sent to the manor owner.</summary>
public enum ManorCommand
{
    /// <summary>Close operation.</summary>
    Close,
    /// <summary>Preview operation.</summary>
    Preview,
    /// <summary>Dispatch operation.</summary>
    Dispatch,
    /// <summary>Recall operation.</summary>
    Recall,
    /// <summary>Refresh operation.</summary>
    Refresh,
    /// <summary>Upgrade operation.</summary>
    Upgrade,
    /// <summary>Bless operation.</summary>
    Bless,
    /// <summary>Reward operation.</summary>
    Reward,
    /// <summary>Recover operation.</summary>
    Recover,
    /// <summary>Train operation.</summary>
    Train,
    /// <summary>BuyPopulation operation.</summary>
    BuyPopulation
}

/// <summary>One request for the state displayed at the time of the click.</summary>
public sealed class ReqManor
{
    /// <summary>Player decision.</summary>
    public ManorCommand command
    { get; set; }

    /// <summary>Expected revision.</summary>
    public long revision
    { get; set; }

    /// <summary>Source location.</summary>
    public int index
    { get; set; }

    /// <summary>Resource refresh offer.</summary>
    public ManorRefresh refresh
    { get; set; }

    /// <summary>Recovery item count.</summary>
    public int quantity
    { get; set; }

    /// <summary>Selected persistent identities.</summary>
    public List<long> workers
    { get; set; } = new List<long>();
}
