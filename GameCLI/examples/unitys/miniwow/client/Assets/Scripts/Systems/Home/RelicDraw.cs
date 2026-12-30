using System;
using System.Collections.Generic;

/// <summary>One outcome in draw order, including conversions within the same request.</summary>
public sealed class RelicDrawResult
{
    /// <summary>Newly acquired relic, or zero for inventory output.</summary>
    public int relicId
    { get; set; }

    /// <summary>Inventory output, or zero for first ownership.</summary>
    public int itemId
    { get; set; }

    /// <summary>Units of the selected output.</summary>
    public int amount
    { get; set; }

    /// <summary>Original whole relic converted to fragments, if applicable.</summary>
    public int duplicateId
    { get; set; }
}

/// <summary>Committed presentation data survives interruption until explicitly acknowledged.</summary>
public sealed class RelicDrawReceipt
{
    /// <summary>Pool used for this draw.</summary>
    public int poolId
    { get; set; }

    /// <summary>Number of tickets actually spent.</summary>
    public long cost
    { get; set; }

    /// <summary>Ordered results after duplicate conversion.</summary>
    public List<RelicDrawResult> results
    { get; set; } = new List<RelicDrawResult>();
}

/// <summary>One distinct relic, independent of its inventory fragments.</summary>
public sealed class OwnedRelic
{
    /// <summary>First acquisition pending catalogue dismissal.</summary>
    public bool isNew
    { get; set; }

    /// <summary>Quality of the granted definition.</summary>
    public int quality
    { get; set; }

    /// <summary>Current resonance level, beginning at zero.</summary>
    public int level
    { get; set; }

    /// <summary>Current star tier, independent of resonance resets.</summary>
    public int star
    { get; set; }
}

/// <summary>Village-owned collection and shared daily allowance across pools.</summary>
public sealed partial class RelicDrawSave
{
    /// <summary>Day-gated notification for a task claimed before the collection opened.</summary>
    public bool? deferredUnlock
    { get; set; }

    /// <summary>Presentation preference independent of daily draws.</summary>
    public bool? skipMovie
    { get; set; }

    /// <summary>Version of accepted collection operations other than draws.</summary>
    public long progressRevision
    { get; set; }

    /// <summary>Unix seconds of the last accepted resonance reset.</summary>
    public long lastResetUtc
    { get; set; }

    /// <summary>Last successful request sequence, retained after acknowledgement.</summary>
    public long revision
    { get; set; }

    /// <summary>All successfully settled units, independent of capped daily progress.</summary>
    public long totalDraws
    { get; set; }

    /// <summary>Last successful calendar day, preventing clock rollback from reissuing rewards.</summary>
    public long lastDay
    { get; set; }

    /// <summary>Calendar day of the last free single draw.</summary>
    public long freeDay
    { get; set; }

    /// <summary>Only owned relics have a level entry, starting at zero.</summary>
    public Dictionary<int, OwnedRelic> owned
    { get; set; } = new Dictionary<int, OwnedRelic>();

    /// <summary>Unacknowledged presentation, already settled in inventory.</summary>
    public RelicDrawReceipt pending
    { get; set; }

    /// <summary>Reject invalid persisted records before they can issue another free draw.</summary>
    /// <returns>Whether the stored collection and optional result can be resumed.</returns>
    internal bool IsValid()
    {
        if (revision < 0 || progressRevision < 0 || lastResetUtc < 0 || totalDraws < revision
            || (revision == 0 && (lastDay != 0 || pending != null))
            || (revision == 0 && progressRevision == 0 && !skipMovie.HasValue && !deferredUnlock.HasValue)
            || (revision > 0 && lastDay <= 0) || (totalDraws - revision) % 9 != 0
            || (totalDraws - revision) / 9 > revision || freeDay < 0 || freeDay > lastDay
            || owned == null || owned.Count - totalDraws > progressRevision)
            return false;

        foreach (var pair in owned)
        {
            if (pair.Key <= 0 || pair.Value == null || pair.Value.level < 0
                || pair.Value.star < 0 || pair.Value.quality < 0)
                return false;
        }

        if (pending == null)
            return true;
        if (pending.poolId <= 0 || pending.cost < 0 || pending.results == null
            || (pending.results.Count != 1 && pending.results.Count != 10)
            || pending.results.Count > totalDraws
            || (pending.cost == 0 && (pending.results.Count != 1 || freeDay != lastDay)))
            return false;

        // Removing the pending batch must leave a feasible sequence of singles and tens.
        long previous = revision - 1;
        long extra = totalDraws - pending.results.Count - previous;
        if (extra < 0 || extra % 9 != 0 || extra / 9 > previous)
            return false;

        foreach (var grant in pending.results)
        {
            if (grant == null || grant.amount <= 0 || grant.duplicateId < 0)
                return false;
            if (grant.relicId != 0)
            {
                if (!owned.ContainsKey(grant.relicId) || grant.amount != 1 || grant.itemId != 0
                    || grant.duplicateId != 0)
                    return false;
            }
            else if (grant.itemId <= 0 || (grant.duplicateId != 0 && !owned.ContainsKey(grant.duplicateId)))
                return false;
        }

        return true;
    }

    /// <summary>Count distinct owned relics, never fragments or repeated drops.</summary>
    /// <param name="byLevel">Use a minimum resonance level instead of an exact quality.</param>
    /// <param name="parameter">Requirement from the issued task.</param>
    /// <returns>Current number of matching relics.</returns>
    internal int CountOwned(bool byLevel, int parameter)
    {
        int count = 0;
        foreach (var relic in owned.Values)
        {
            if (byLevel ? relic.level >= parameter : relic.quality == parameter)
                count++;
        }

        return count;
    }

    /// <summary>Dismiss only the result that was actually displayed.</summary>
    /// <param name="expected">Sequence displayed by the caller.</param>
    /// <returns>Whether the current result was dismissed.</returns>
    internal bool Acknowledge(long expected)
    {
        if (pending == null || expected != revision)
            return false;

        pending = null;

        return true;
    }
}

/// <summary>Exact chance for a whole relic, fragment or material before duplicate conversion.</summary>
internal sealed class RelicChance
{
    /// <summary>Whole relic or inventory item awarded by this interval.</summary>
    internal int outputId { get; }

    /// <summary>Ordinary quantity per hit.</summary>
    internal int amount { get; }

    /// <summary>Fragment ID on duplicate ownership, zero for inventory drops.</summary>
    internal int duplicateItem { get; }

    /// <summary>Fragment quantity on duplicate ownership.</summary>
    internal int duplicateAmount { get; }

    /// <summary>Product of the selected interval widths.</summary>
    internal long numerator { get; }

    /// <summary>Product of the actual sample space sizes.</summary>
    internal long denominator { get; }

    /// <summary>Freeze one interval without rounding the ratio.</summary>
    /// <param name="relic">Whole ownership identity, or zero for inventory.</param>
    /// <param name="item">Inventory or duplicate fragment identity.</param>
    /// <param name="quantity">Inventory quantity or duplicate fragment amount.</param>
    /// <param name="weight">Joint interval weight.</param>
    /// <param name="total">Joint sample space size.</param>
    internal RelicChance(int relic, int item, int quantity, long weight, long total)
    {
        outputId = relic == 0 ? item : relic;
        amount = relic == 0 ? quantity : 1;
        duplicateItem = relic == 0 ? 0 : item;
        duplicateAmount = relic == 0 ? 0 : quantity;
        numerator = weight;
        denominator = total;
    }
}

/// <summary>Integer weight intervals shared by probability display and settlement.</summary>
internal sealed class RelicDrawPool
{
    /// <summary>One contiguous interval of the configured sample space.</summary>
    private sealed class Outcome
    {
        /// <summary>Exclusive upper bound.</summary>
        public int end
        { get; set; }

        /// <summary>Whole relic identity or zero for an inventory grant.</summary>
        public int relic
        { get; set; }

        /// <summary>Material or fragment identity.</summary>
        public int item
        { get; set; }

        /// <summary>Inventory amount for material or duplicate.</summary>
        public int quantity
        { get; set; }

        /// <summary>Configured quality of a whole award.</summary>
        public int quality
        { get; set; }

        /// <summary>Optional second-stage intervals for one quality tier.</summary>
        public Outcome[] members
        { get; set; }
    }

    /// <summary>Configured pool identity.</summary>
    private readonly int poolId;

    /// <summary>Accepted currency.</summary>
    private readonly int ticketId;

    /// <summary>Price per paid draw.</summary>
    private readonly int ticketCost;

    /// <summary>Indexed once when the catalog is loaded.</summary>
    private readonly List<Outcome> outcomes = new List<Outcome>();

    /// <summary>Full weight sum including any positions beyond ten thousand.</summary>
    internal int totalWeight
    { get; private set; }

    /// <summary>Start an empty pool from its configured cost.</summary>
    /// <param name="identity">Catalog identity.</param>
    /// <param name="currency">Ticket identity.</param>
    /// <param name="price">Units per paid draw.</param>
    internal RelicDrawPool(int identity, int currency, int price)
    {
        if (identity <= 0 || currency <= 0 || price <= 0)
            throw new ArgumentException("Invalid draw pool cost or identity.");

        poolId = identity;
        ticketId = currency;
        ticketCost = price;
    }

    /// <summary>Index one material award.</summary>
    /// <param name="itemId">Item identity.</param>
    /// <param name="amount">Granted quantity.</param>
    /// <param name="weight">Selection weight.</param>
    internal void AddMaterial(int itemId, int amount, int weight)
    {
        if (weight < 0 || itemId <= 0 || amount <= 0 || itemId == ticketId)
            throw new ArgumentException("Invalid material interval.");
        if (weight == 0)
            return;

        totalWeight = checked(totalWeight + weight);
        outcomes.Add(new Outcome { end = totalWeight, item = itemId, quantity = amount });
    }

    /// <summary>Index whole ownership and fragment intervals separately.</summary>
    /// <param name="quality">Definition quality.</param>
    /// <param name="id">Collection identity.</param>
    /// <param name="fragmentId">Associated inventory item.</param>
    /// <param name="synthesis">Fragments returned for a duplicate.</param>
    /// <param name="fragmentAmount">Quantity on an ordinary fragment roll.</param>
    /// <param name="fullWeight">Whole outcome weight.</param>
    /// <param name="fragmentWeight">Fragment outcome weight.</param>
    internal void AddRelic(int quality, int id, int fragmentId, int synthesis, int fragmentAmount,
        int fullWeight, int fragmentWeight)
    {
        AddTier(quality, fullWeight, fragmentWeight, new[] { (id, fragmentId, synthesis, fragmentAmount, 1) });
    }

    /// <summary>Index a tier with independent outer and per-relic weights.</summary>
    /// <param name="quality">Common quality of the configured tier.</param>
    /// <param name="fullWeight">Outer weight of the whole branch.</param>
    /// <param name="fragmentWeight">Outer weight of the fragment branch.</param>
    /// <param name="entries">Members in configuration order with their relative weights.</param>
    internal void AddTier(int quality, int fullWeight, int fragmentWeight,
        IReadOnlyList<(int id, int fragment, int synthesis, int amount, int weight)> entries)
    {
        if (quality < 0 || entries.Count == 0 || fullWeight < 0 || fragmentWeight < 0
            || (long)totalWeight + fullWeight + fragmentWeight > int.MaxValue)
            throw new ArgumentException("Invalid tier weights.");

        var whole = new Outcome[entries.Count];
        var pieces = new Outcome[entries.Count];
        int sum = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.id <= 0 || entry.fragment <= 0 || entry.fragment == ticketId
                || entry.synthesis <= 0 || entry.amount <= 0 || entry.weight <= 0)
                throw new ArgumentException("Invalid tier member.");

            sum = checked(sum + entry.weight);
            whole[i] = new Outcome {
                end = sum, quality = quality, relic = entry.id, item = entry.fragment, quantity = entry.synthesis
            };

            pieces[i] = new Outcome { end = sum, item = entry.fragment, quantity = entry.amount };
        }

        if (fullWeight > 0)
        {
            totalWeight += fullWeight;
            outcomes.Add(new Outcome { end = totalWeight, members = whole });
        }

        if (fragmentWeight > 0)
        {
            totalWeight += fragmentWeight;
            outcomes.Add(new Outcome { end = totalWeight, members = pieces });
        }
    }

    /// <summary>Project the actual cumulative intervals once after pool construction.</summary>
    /// <returns>Immutable distribution before ownership conversion.</returns>
    internal IReadOnlyList<RelicChance> ReadChances()
    {
        var rows = new List<RelicChance>();
        int previous = 0;
        foreach (var outer in outcomes)
        {
            long width = outer.end - previous;
            previous = outer.end;
            var members = outer.members;
            if (members == null)
            {
                rows.Add(new RelicChance(0, outer.item, outer.quantity, width, totalWeight));
                continue;
            }

            long total = (long)totalWeight * members[members.Length - 1].end;
            int start = 0;
            foreach (var member in members)
            {
                rows.Add(new RelicChance(member.relic, member.item, member.quantity,
                    width * (member.end - start), total));
                start = member.end;
            }
        }

        return rows.AsReadOnly();
    }

    /// <summary>Price the same daily allowance used by settlement, including an untouched profile.</summary>
    /// <param name="save">Current optional collection section.</param>
    /// <param name="day">Current daily ledger date.</param>
    /// <param name="count">Single or ten draws.</param>
    /// <param name="afterDismiss">Preview the next price without settling a pending result.</param>
    /// <returns>Required tickets, or a negative value when the request cannot be made.</returns>
    internal long Price(RelicDrawSave save, long day, int count, bool afterDismiss = false)
    {
        if (day <= 0 || totalWeight == 0 || (count != 1 && count != 10))
            return -1;
        if (save != null && ((!afterDismiss && save.pending != null) || day < save.lastDay || day < save.freeDay
            || save.revision < 0 || save.revision == long.MaxValue || save.totalDraws > long.MaxValue - count))
            return -1;

        return count == 1 && (save == null || save.freeDay < day) ? 0 : (long)ticketCost * count;
    }

    /// <summary>Stage all grants before changing the detached village candidate.</summary>
    /// <param name="save">Private collection partition.</param>
    /// <param name="items">Private inventory partition.</param>
    /// <param name="day">Current village calendar day.</param>
    /// <param name="revision">Expected sequence before the request.</param>
    /// <param name="count">Single or ten draws.</param>
    /// <param name="random">Random source owned by the calling gameplay entity.</param>
    /// <returns>Whether the full batch can be committed.</returns>
    internal bool TryDraw(RelicDrawSave save, Dictionary<int, long> items, long day, long revision,
        int count, Random random)
    {
        long cost = Price(save, day, count);
        if (cost < 0 || revision != save.revision)
            return false;

        items.TryGetValue(ticketId, out long balance);
        if (balance < cost)
            return false;

        var receipt = new RelicDrawReceipt { poolId = poolId, cost = cost };
        var acquired = new Dictionary<int, OwnedRelic>();
        var grants = new Dictionary<int, long>();
        for (int i = 0; i < count; i++)
        {
            var drop = Select(outcomes, random.Next(totalWeight));
            var members = drop.members;
            if (members != null)
                drop = Select(members, random.Next(members[members.Length - 1].end));

            if (drop.relic != 0 && !save.owned.ContainsKey(drop.relic) && !acquired.ContainsKey(drop.relic))
            {
                acquired.Add(drop.relic, new OwnedRelic { quality = drop.quality, isNew = true });
                receipt.results.Add(new RelicDrawResult { relicId = drop.relic, amount = 1 });
                continue;
            }

            if (!grants.TryGetValue(drop.item, out long current))
                items.TryGetValue(drop.item, out current);
            if (current < 0 || current > long.MaxValue - drop.quantity)
                return false;

            grants[drop.item] = current + drop.quantity;
            receipt.results.Add(new RelicDrawResult {
                itemId = drop.item, amount = drop.quantity, duplicateId = drop.relic
            });
        }

        if (cost == 0)
            save.freeDay = day;
        else
            items[ticketId] = balance - cost;

        foreach (var pair in acquired)
            save.owned.Add(pair.Key, pair.Value);
        foreach (var pair in grants)
            items[pair.Key] = pair.Value;

        save.lastDay = day;
        save.totalDraws += count;
        save.pending = receipt;
        save.revision++;

        return true;
    }

    /// <summary>Locate the first interval whose end exceeds the roll.</summary>
    /// <param name="intervals">Outer outcomes or one selected tier.</param>
    /// <param name="roll">Zero-based position in the pool.</param>
    /// <returns>Selected configured outcome.</returns>
    private static Outcome Select(IReadOnlyList<Outcome> intervals, int roll)
    {
        int low = 0;
        int high = intervals.Count - 1;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (roll < intervals[middle].end)
                high = middle;
            else
                low = middle + 1;
        }

        return intervals[low];
    }
}
