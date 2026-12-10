using Oathx.Core;

/// <summary>Projects original player gold feedback after an actual durable hospital transfer.</summary>
public sealed class HospitalIncomeCollected : IEvent
{
    /// <summary>Actual amount already credited by the village transaction.</summary>
    public long amount
    { get; set; }
}

/// <summary>Requests the original five-coin scene presentation for a captured hospital ledger.</summary>
public sealed class HospitalIncomePresentationRequested : IEvent
{
    /// <summary>Identity accepted once by the persistent collection ledger.</summary>
    public string receiptId
    { get; set; }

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
