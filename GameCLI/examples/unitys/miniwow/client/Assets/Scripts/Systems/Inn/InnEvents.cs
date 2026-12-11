using Oathx.Core;

/// <summary>Requests the inn page after its independent system has activated.</summary>
public sealed class InnOpenRequested : IEvent
{
    /// <summary>Optional task presentation owning the request; absent for manual entrance clicks.</summary>
    public TaskPresentationAction guide
    { get; set; }
}

/// <summary>Reports actual arrival of the currently owned inn world action.</summary>
public sealed class InnHeroArrived : IEvent
{
    /// <summary>Actual world helper that installed this route, never a persisted generation.</summary>
    public HomeInnRuntime routeOwner
    { get; set; }

    /// <summary>Durable visitor identity installed on the route.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual arrived hero.</summary>
    public int heroId
    { get; set; }

    /// <summary>Expected route-owning phase.</summary>
    public InnVisitPhase phase
    { get; set; }
}

/// <summary>Reports entry into the original inn income collection range.</summary>
public sealed class InnIncomeEntered : IEvent
{
    /// <summary>Actual Home attachment whose physical entry produced this queued notification.</summary>
    public HomeInnRuntime routeOwner
    { get; set; }
}

/// <summary>Requests the original income flight before crediting the player.</summary>
public sealed class InnIncomePresentationRequested : IEvent
{
    /// <summary>Frozen currently stored income.</summary>
    public long amount
    { get; set; }

    /// <summary>Persistent collection identity used at the transaction boundary.</summary>
    public string receiptId
    { get; set; }
}

/// <summary>Reports completion or interruption of the actual owned income flight.</summary>
public sealed class InnIncomePresentationFinished : IEvent
{
    /// <summary>Exact presentation whose result is reported.</summary>
    public InnIncomePresentationRequested request
    { get; set; }

    /// <summary>Whether the original collection animation completed.</summary>
    public bool succeeded
    { get; set; }
}

/// <summary>Reports only service income actually credited by the village transaction.</summary>
public sealed class InnIncomeCollected : IEvent
{
    /// <summary>Committed player-gold increase.</summary>
    public long amount
    { get; set; }
}
