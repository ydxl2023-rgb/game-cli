using System;
using System.Collections.Generic;

/// <summary>One unclaimed window in the village archive, including fractional gold.</summary>
public sealed class IdleProductionSave
{
    /// <summary>Highest eligible fixed stage in source order, or zero before unlock.</summary>
    public int stageId
    { get; set; }

    /// <summary>Greatest processed UTC Unix millisecond including discarded capped time.</summary>
    public long throughMs
    { get; set; }

    /// <summary>Effective duration since the last successful idle receipt.</summary>
    public long elapsedMs
    { get; set; }

    /// <summary>Whole gold waiting for the joint receive action.</summary>
    public long pending
    { get; set; }

    /// <summary>Unpaid numerator in units of one gold per hour times milliseconds.</summary>
    public long remainder
    { get; set; }

    /// <summary>Idle-only portion of each successful request.</summary>
    public Dictionary<string, long> receipts
    { get; set; } = new Dictionary<string, long>();

    /// <summary>Copies elapsed counters only. Accrual never changes the receipt dictionary.</summary>
    /// <returns>Transient preview with read-only receipt ownership.</returns>
    internal IdleProductionSave Preview()
    {
        return (IdleProductionSave)MemberwiseClone();
    }
}

/// <summary>Settles the idle portion of a detached village transaction.</summary>
internal sealed class IdleProduction : Oathx.Entity.XEntity
{
    /// <summary>Original feature configuration shared by the gate and the window.</summary>
    internal static Config.IdleSetting settings
    { get { return Config.Excel.idleSettingConfig[1048]; } }

    /// <summary>Moves the clock without retroactively applying a stage change.</summary>
    /// <param name="idle">Current village window.</param>
    /// <param name="now">UTC Unix milliseconds.</param>
    /// <returns>Whether the processed timestamp changed.</returns>
    internal static bool Accrue(IdleProductionSave idle, long now)
    {
        if (idle.stageId == 0 || now <= idle.throughMs)
            return false;

        var rate = Config.Excel.idleProductionConfig[idle.stageId];
        long duration = Math.Min(now - idle.throughMs, settings.MaxSeconds * 1000L - idle.elapsedMs);
        long numerator = checked(duration * rate.Hourly + idle.remainder);
        idle.pending = checked(idle.pending + numerator / 3600000L);
        idle.remainder = numerator % 3600000L;
        idle.elapsedMs += duration;
        idle.throughMs = now;

        return true;
    }

    /// <summary>Starts at the first qualifying observation and settles the old rate before promotion.</summary>
    /// <param name="next">Detached village with committed fixed-stage wins.</param>
    /// <param name="qualified">Real prerequisite claim state.</param>
    /// <param name="now">UTC Unix milliseconds.</param>
    /// <returns>Whether a window started, advanced or changed rate.</returns>
    internal static bool Advance(HomeVillageSave next, bool qualified, long now)
    {
        if (!qualified)
            return false;

        Config.IdleProduction best = null;
        foreach (var row in Config.Excel.idleProductionConfig.Values)
        {
            if (next.passedStages.Contains(row.ID) && (best == null || best.SourceOrder < row.SourceOrder))
                best = row;
        }

        if (best == null)
            return false;

        var idle = next.idle;
        bool changed = Accrue(idle, now);
        if (idle.stageId == best.ID)
            return changed;

        idle.throughMs = Math.Max(idle.throughMs, now);
        idle.stageId = best.ID;

        return true;
    }

    /// <summary>Checks the minimum duration and the actual whole balance.</summary>
    /// <param name="idle">Settled window.</param>
    /// <returns>Whether this source can be collected.</returns>
    internal static bool Available(IdleProductionSave idle)
    {
        return idle.stageId != 0 && idle.pending > 0 && idle.elapsedMs >= settings.MinSeconds * 1000L;
    }

    /// <summary>Credits both sources with independent receipts at a single cutoff.</summary>
    /// <param name="next">Disposable candidate owned by the village.</param>
    /// <param name="receiptId">Identity frozen by the live page.</param>
    /// <param name="tax">Displayed submitted balance.</param>
    /// <param name="goldId">Player gold item from the village configuration.</param>
    /// <param name="now">UTC Unix milliseconds.</param>
    /// <param name="total">Combined feedback amount on success.</param>
    /// <returns>Whether the candidate should be committed.</returns>
    internal static bool Receive(HomeVillageSave next, string receiptId, long tax, int goldId, long now,
        out long total)
    {
        total = 0;
        var idle = next.idle;
        if (string.IsNullOrEmpty(receiptId) || idle.receipts.ContainsKey(receiptId)
            || next.tax.collectionReceipts.ContainsKey(receiptId) || tax < 0 || tax > next.tax.balance)
            return false;

        Accrue(idle, now);
        long production = Available(idle) ? idle.pending : 0;
        if (production > 0 && Config.Excel.idleProductionConfig[idle.stageId].ItemID != goldId)
            return false;

        if (tax > long.MaxValue - production || tax > 0 && next.tax.collections == long.MaxValue)
            return false;

        long amount = tax + production;
        next.items.TryGetValue(goldId, out long balance);
        if (amount == 0 || balance > long.MaxValue - amount)
            return false;

        if (tax > 0 && !TaxEntity.ReceiveTax(next, receiptId, tax, goldId))
            return false;

        if (production > 0)
        {
            HomeVillageEntity.Add(next, goldId, production);
            idle.receipts.Add(receiptId, production);
            idle.pending = 0;
            idle.elapsedMs = 0;
        }

        total = amount;

        return true;
    }
}
