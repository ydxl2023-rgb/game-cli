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
    BuyPopulation,
    /// <summary>Read or refresh the local neighborhood.</summary>
    Search,
    /// <summary>Pin or unpin an opponent.</summary>
    Star,
    /// <summary>Offer a real hauling queue to eligible local helpers.</summary>
    Invite,
    /// <summary>Remove a raider with a kick card.</summary>
    Kick,
    /// <summary>Confirm one diamond purchase independently from card use.</summary>
    BuyCard
}

/// <summary>One request for the state displayed at the time of the click.</summary>
public sealed class ReqManor
{
    /// <summary>Detached projected team, available only on a successful preview.</summary>
    public ManorPoint preview
    { get; internal set; }

    /// <summary>Player decision.</summary>
    public ManorCommand command
    { get; set; }

    /// <summary>Territory owner or opponent identity.</summary>
    public long uid
    { get; set; } = 1;

    /// <summary>Stable resource identity.</summary>
    public long resourceId
    { get; set; }

    /// <summary>Optional invitation beneficiary.</summary>
    public long helpTarget
    { get; set; }

    /// <summary>Original invitation timestamp.</summary>
    public long shareTime
    { get; set; }

    /// <summary>Whether to displace the current attacker.</summary>
    public bool insert
    { get; set; }

    /// <summary>Additional power cards.</summary>
    public int cardNum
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
