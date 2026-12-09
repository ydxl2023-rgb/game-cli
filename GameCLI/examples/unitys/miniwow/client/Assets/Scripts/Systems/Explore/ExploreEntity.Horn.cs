using System;
using System.Collections.Generic;

/// <summary>Durable original horn supply state inside the existing exploration aggregate.</summary>
public sealed class ExploreHornSave
{
    /// <summary>UTC deadline of the next natural horn recovery, or zero while full.</summary>
    public long nextRefreshTicks
    { get; set; }

    /// <summary>Product-confirmed local calendar day represented as an integer date key.</summary>
    public long dayKey
    { get; set; }

    /// <summary>Actual paid buys committed during this local day.</summary>
    public int purchased
    { get; set; }

    /// <summary>Actual purchase identities preventing replayed debit and repeated rewards.</summary>
    public HashSet<string> purchases
    { get; set; } = new HashSet<string>();
}

/// <summary>Result of a real horn purchase, independent of showing its reward feedback.</summary>
public enum ExploreHornStatus
{
    /// <summary>The diamond debit and horn credit committed together.</summary>
    Applied,
    /// <summary>This exact request already committed.</summary>
    AlreadyApplied,
    /// <summary>The daily purchase allowance has been exhausted.</summary>
    DailyLimit,
    /// <summary>The actual diamond inventory cannot pay.</summary>
    Insufficient,
    /// <summary>The original horn capacity would be exceeded.</summary>
    Capacity,
    /// <summary>The request does not identify a real purchase.</summary>
    Unavailable
}

/// <summary>Applies the original horn costs, capacity and timer through the existing save transaction.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Checks whether a supply transaction is due without cloning the aggregate every frame.</summary>
    /// <param name="saved">Current committed village state.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether the supply clock requires an actual transaction.</returns>
    public bool NeedsHornUpdate(HomeVillageSave saved, long now)
    {
        var horn = saved.explore.horn;
        if (horn == null)
            return true;

        var setting = Config.Excel.exploreHornSettingConfig[1];
        long today = new DateTime(now, DateTimeKind.Utc).AddHours(setting.ResetUtcOffsetHours).Date.Ticks;
        if (horn.dayKey < today)
            return true;

        saved.items.TryGetValue(setting.ItemID, out long count);

        return count >= setting.Capacity ? horn.nextRefreshTicks != 0
            : horn.nextRefreshTicks == 0 || horn.nextRefreshTicks <= now;
    }

    /// <summary>Advances natural recovery and the explicitly confirmed local daily boundary.</summary>
    /// <param name="next">Detached village state, committed by its aggregate owner.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether this transaction changed the supply state or actual inventory.</returns>
    public bool AdvanceHorn(HomeVillageSave next, long now)
    {
        var setting = Config.Excel.exploreHornSettingConfig[1];
        long today = new DateTime(now, DateTimeKind.Utc).AddHours(setting.ResetUtcOffsetHours).Date.Ticks;
        bool changed = false;
        if (next.explore.horn == null)
        {
            next.explore.horn = new ExploreHornSave
            {
                dayKey = today
            };

            changed = true;
        }

        var horn = next.explore.horn;
        if (horn.dayKey < today)
        {
            horn.dayKey = today;
            horn.purchased = 0;
            changed = true;
        }

        next.items.TryGetValue(setting.ItemID, out long count);
        if (count >= setting.Capacity)
        {
            if (horn.nextRefreshTicks != 0)
            {
                horn.nextRefreshTicks = 0;
                changed = true;
            }

            return changed;
        }

        long interval = setting.RefreshSeconds * TimeSpan.TicksPerSecond;
        if (horn.nextRefreshTicks == 0)
        {
            horn.nextRefreshTicks = now + interval;

            return true;
        }
        if (now < horn.nextRefreshTicks)
            return changed;

        long elapsed = 1 + (now - horn.nextRefreshTicks) / interval;
        long recovered = Math.Min(setting.Capacity - count, checked(elapsed * setting.RefreshAmount));
        next.items[setting.ItemID] = count + recovered;
        horn.nextRefreshTicks = count + recovered >= setting.Capacity ? 0
            : checked(horn.nextRefreshTicks + elapsed * interval);

        return true;
    }

    /// <summary>Purchases one original supply bundle, with a durable request receipt.</summary>
    /// <param name="next">Detached existing village transaction.</param>
    /// <param name="purchaseId">Identity frozen by the actual original buy control.</param>
    /// <param name="now">Current UTC ticks for recovery and the confirmed daily boundary.</param>
    /// <returns>The exact purchase status.</returns>
    public ExploreHornStatus BuyHorn(HomeVillageSave next, string purchaseId, long now)
    {
        if (string.IsNullOrEmpty(purchaseId))
            return ExploreHornStatus.Unavailable;
        if (next.explore.horn != null && next.explore.horn.purchases.Contains(purchaseId))
            return ExploreHornStatus.AlreadyApplied;

        AdvanceHorn(next, now);
        var setting = Config.Excel.exploreHornSettingConfig[1];
        var horn = next.explore.horn;
        if (horn.purchased >= setting.DayBuyLimit)
            return ExploreHornStatus.DailyLimit;

        next.items.TryGetValue(setting.ItemID, out long count);
        if (count + setting.OnceBuyNum > setting.Capacity)
            return ExploreHornStatus.Capacity;
        if (!next.items.TryGetValue(setting.CostItemID, out long balance) || balance < setting.CostAmount)
            return ExploreHornStatus.Insufficient;

        next.items[setting.CostItemID] = balance - setting.CostAmount;
        next.items[setting.ItemID] = checked(count + setting.OnceBuyNum);
        horn.purchased++;
        horn.purchases.Add(purchaseId);
        if (count + setting.OnceBuyNum >= setting.Capacity)
            horn.nextRefreshTicks = 0;

        return ExploreHornStatus.Applied;
    }
}
