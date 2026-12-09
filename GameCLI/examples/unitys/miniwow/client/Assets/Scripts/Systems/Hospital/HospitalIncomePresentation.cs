using Oathx.Core;

/// <summary>Requests the original five-coin scene presentation for a captured hospital ledger.</summary>
public sealed class HospitalIncomePresentationRequested : IEvent
{
    /// <summary>Captured nonempty ledger; income produced later remains outside this transfer.</summary>
    public long amount
    { get; set; }
}

/// <summary>Reports completion or cancellation of one exact original collection presentation.</summary>
public sealed class HospitalIncomePresentationFinished : IEvent
{
    /// <summary>Exact hospital request that owns this completion.</summary>
    public HospitalIncomePresentationRequested request
    { get; set; }

    /// <summary>Whether the source half-second request callback was reached normally.</summary>
    public bool succeeded
    { get; set; }
}
