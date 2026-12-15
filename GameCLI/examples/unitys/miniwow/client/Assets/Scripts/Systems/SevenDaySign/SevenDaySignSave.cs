using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Original slot controller values shared by the save, projection and page.</summary>
public enum SevenDaySignStatus
{
    /// <summary>The login threshold has been reached.</summary>
    Available = 1,

    /// <summary>This slot was deposited in the player ledger.</summary>
    Received = 2,

    /// <summary>The login threshold has not been reached.</summary>
    Locked = 3
}

/// <summary>One original slot and its status at the time of the query.</summary>
public sealed class SevenDaySignReward
{
    /// <summary>One-based threshold sent by a single-slot request.</summary>
    public int needDay { get; set; }

    /// <summary>One for available, two for received, three for locked.</summary>
    public SevenDaySignStatus status { get; set; }

    /// <summary>Original item identity before automatic activation.</summary>
    public int itemId { get; set; }

    /// <summary>Original quantity before automatic activation.</summary>
    public int itemNum { get; set; }
}

/// <summary>Detached projection of the current login and reward ledger.</summary>
public sealed class SevenDaySignSnapshot
{
    /// <summary>Distinct eligible login dates capped at the final threshold.</summary>
    public int day { get; set; }

    /// <summary>Next device-local midnight expressed in Unix seconds.</summary>
    public long nextTime { get; set; }

    /// <summary>All original slots ordered by threshold.</summary>
    public SevenDaySignReward[] rewards { get; set; }

    /// <summary>True after the last outstanding reward has been deposited.</summary>
    public bool complete
    { get { return rewards.All(row => row.status == SevenDaySignStatus.Received); } }

    /// <summary>Selects only unclaimed slots already earned by this login.</summary>
    /// <param name="requested">Zero for the batch or a positive required day.</param>
    /// <returns>Eligible slots in display order.</returns>
    internal SevenDaySignReward[] SelectRewards(int requested)
    {
        return rewards.Where(row => row.status == SevenDaySignStatus.Available
            && (requested == 0 || requested == row.needDay)).ToArray();
    }
}

/// <summary>Single non-repeating activity owned by the player profile.</summary>
public sealed class SevenDaySignSave
{
    /// <summary>Last counted local date in civil days.</summary>
    public long lastLogin { get; set; }

    /// <summary>Number of eligible dates, excluding absences.</summary>
    public int day { get; set; }

    /// <summary>Device day of month used by the original automatic popup queue.</summary>
    public int popupDay { get; set; }

    /// <summary>Actual deposited slots, including their original item and amount.</summary>
    public Dictionary<int, SevenDaySignReward> receipts { get; set; } = new Dictionary<int, SevenDaySignReward>();

    /// <summary>Rejects inconsistent saved evidence without erasing or replaying a damaged grant.</summary>
    /// <param name="rows">Active thresholds and their source rewards.</param>
    /// <returns>Whether every received slot can be reconciled with the recorded login count.</returns>
    internal bool IsValid(IReadOnlyDictionary<int, Config.SevenDaySignDay> rows)
    {
        if (lastLogin <= 0 || day < 1 || day > rows.Count || receipts == null)
            return false;

        foreach (var pair in receipts)
        {
            var receipt = pair.Value;
            if (receipt == null || pair.Key < 1 || pair.Key > day || receipt.needDay != pair.Key
                || receipt.status != SevenDaySignStatus.Received || receipt.itemId <= 0 || receipt.itemNum <= 0)
                return false;

            var row = rows.Values.FirstOrDefault(slot => slot.NeedDay == pair.Key);
            if (row == null || row.ItemID != receipt.itemId || row.ItemNum != receipt.itemNum)
                return false;
        }

        return true;
    }

    /// <summary>Counts a new login date at most once, including after clock rollback.</summary>
    /// <param name="today">Observed local date.</param>
    /// <param name="limit">Last configured day.</param>
    /// <returns>Whether the aggregate needs to be saved.</returns>
    internal bool Visit(DateTime today, int limit)
    {
        long date = today.Date.Ticks / TimeSpan.TicksPerDay;
        if (date <= lastLogin || day >= limit)
            return false;

        lastLogin = date;
        day++;

        return true;
    }

    /// <summary>Records a validated slot only in the detached candidate receiving its item.</summary>
    /// <param name="row">Source definition used for this deposit.</param>
    internal void Record(Config.SevenDaySignDay row)
    {
        receipts.Add(row.NeedDay, new SevenDaySignReward {
            needDay = row.NeedDay, status = SevenDaySignStatus.Received, itemId = row.ItemID, itemNum = row.ItemNum
        });
    }

    /// <summary>Builds display data independent of the durable receipts.</summary>
    /// <param name="rows">Slots ordered by required login day.</param>
    /// <param name="today">Local date used by the current visit.</param>
    /// <returns>Fresh display data including already committed quantities.</returns>
    internal SevenDaySignSnapshot Capture(Config.SevenDaySignDay[] rows, DateTime today)
    {
        var rewards = new SevenDaySignReward[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            receipts.TryGetValue(row.NeedDay, out var receipt);
            rewards[i] = new SevenDaySignReward {
                needDay = row.NeedDay,
                status = receipt != null ? SevenDaySignStatus.Received :
                    row.NeedDay <= day ? SevenDaySignStatus.Available : SevenDaySignStatus.Locked,
                itemId = receipt?.itemId ?? row.ItemID,
                itemNum = receipt?.itemNum ?? row.ItemNum
            };
        }

        return new SevenDaySignSnapshot {
            day = day,
            nextTime = new DateTimeOffset(today.Date.AddDays(1)).ToUnixTimeSeconds(),
            rewards = rewards
        };
    }
}
