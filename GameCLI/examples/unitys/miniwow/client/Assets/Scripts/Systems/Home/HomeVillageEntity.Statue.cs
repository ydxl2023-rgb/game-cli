using System;
using System.Collections.Generic;
using System.Linq;
using Config;
using Oathx.Entity;

/// <summary>One persisted attribute roll.</summary>
public sealed class StatueAffix
{
    /// <summary>Original attribute.</summary>
    public int defId
    { get; set; }

    /// <summary>Rolled quality.</summary>
    public int quality
    { get; set; }

    /// <summary>Fixed amount.</summary>
    public int value
    { get; set; }
}

/// <summary>Part levels and rolls belong to the village inventory.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Current part definitions independent of replacements.</summary>
    public Dictionary<int, int> statueParts
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Last accepted operation.</summary>
    public long statueRevision
    { get; set; }

    /// <summary>Total paid part levels.</summary>
    public long statueUpgrades
    { get; set; }

    /// <summary>Finds the saved level or the first configured one.</summary>
    /// <param name="part">Original part.</param>
    /// <returns>Current definition.</returns>
    internal int StatuePartId(int part)
    {
        if (statueParts.TryGetValue(part, out int id))
            return id;

        StatuePart initial = null;
        foreach (var row in Excel.statuePartConfig.Values)
        {
            if (row.Part != part || row.Lv != 1)
                continue;

            if (initial != null)
                throw new InvalidOperationException("Sequence contains more than one matching element");

            initial = row;
        }

        if (initial == null)
            throw new InvalidOperationException("Sequence contains no matching element");

        return initial.ID;
    }

    /// <summary>Completes missing rolls before projecting attributes.</summary>
    /// <returns>Whether a write is required.</returns>
    internal bool RestoreStatues()
    {
        bool changed = false;
        var occupied = new HashSet<int>();
        foreach (var pair in totems)
        {
            var seal = pair.Value;
            var definition = Excel.totemConfig[seal.defId];
            if (seal.id != pair.Key || seal.id <= 0 || seal.id > lastTotemId
                || seal.inStatue && !occupied.Add(definition.Part))
                throw new InvalidOperationException("Invalid statue identity or duplicate part.");

            int count = seal.attrList.Count;
            if (!FillAffixes(seal))
                throw new InvalidOperationException("Invalid statue rolls.");

            changed |= count != seal.attrList.Count;
        }

        return changed;
    }

    /// <summary>Replays the quality chain without replacing existing rolls.</summary>
    /// <param name="seal">Candidate instance.</param>
    /// <returns>Whether all required attributes were assigned.</returns>
    internal static bool FillAffixes(TotemInstance seal)
    {
        var definition = Excel.totemConfig[seal.defId];
        var used = new HashSet<int>(seal.attrList.Select(attr => attr.defId));
        if (used.Count != seal.attrList.Count)
            return false;

        int count = 0;
        var chain = Excel.totemConfig.Values.Where(row => row.Part == definition.Part
            && row.Tier == definition.Tier && row.Quality <= definition.Quality && row.AddNum > 0)
            .OrderBy(row => row.Quality);
        foreach (var step in chain)
        {
            for (int index = 0; index < step.AddNum; index++)
            {
                if (++count <= seal.attrList.Count)
                    continue;

                int seed = unchecked(seal.id.GetHashCode() * 397 ^ step.ID ^ index);
                foreach (char letter in seal.receipt)
                    seed = unchecked(seed * 31 + letter);

                var random = new Random(seed);
                var weights = step.RandomWeights.Select((weight, i) => used.Contains(step.RandomIDs[i])
                    ? 0 : weight).ToList();
                int slot = DrawStatueIndex(weights, random);
                if (slot < 0)
                    return false;

                int id = step.RandomIDs[slot];
                var library = Excel.statueAttributeLibConfig.Values.SingleOrDefault(row =>
                    row.AttributeID == id && row.Tier == definition.Tier);
                if (library == null)
                    return false;

                int quality = DrawStatueIndex(library.QualityWeights, random);
                if (quality < 0)
                    return false;

                used.Add(id);
                seal.attrList.Add(new StatueAffix
                {
                    defId = id,
                    quality = library.QualityIDs[quality],
                    value = library.QualityValues[quality]
                });
            }
        }

        return count == seal.attrList.Count;
    }

    /// <summary>Samples one positive interval of the configured distribution.</summary>
    /// <param name="weights">Ordered weights.</param>
    /// <param name="random">Instance stream.</param>
    /// <returns>Selected index or minus one for an empty pool.</returns>
    private static int DrawStatueIndex(List<int> weights, Random random)
    {
        int roll = random.Next(weights.Sum());
        for (int i = 0; i < weights.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
                return i;
        }

        return -1;
    }
}

/// <summary>Commits statue requests through the village ledger.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Estate feature receipt.</summary>
    public bool estateUnlocked
    {
        get { return StatueFeatureOpen(1020); }
    }

    /// <summary>Both features are acknowledged.</summary>
    public bool statueUnlocked
    {
        get { return estateUnlocked && StatueFeatureOpen(1021); }
    }

    /// <summary>Displayed request identity.</summary>
    public long statueRevision
    {
        get { return state.statueRevision; }
    }

    /// <summary>Reads the current part.</summary>
    /// <param name="part">Original part.</param>
    /// <returns>Current definition.</returns>
    public int StatuePartId(int part)
    {
        return state.StatuePartId(part);
    }

    /// <summary>Returns the previous occupant to the bag.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <param name="part">Target part.</param>
    /// <param name="id">Bag instance.</param>
    /// <returns>Whether the swap committed.</returns>
    public bool ReplaceTotem(long revision, int part, long id)
    {
        if (!AcceptStatue(revision) || !state.totems.TryGetValue(id, out var target)
            || target.inStatue || Excel.totemConfig[target.defId].Part != part)
            return false;

        var next = Candidate(VillageWrite.Statue);
        foreach (var item in next.totems.Values)
        {
            if (item.inStatue && Excel.totemConfig[item.defId].Part == part)
                item.inStatue = false;
        }

        next.statueParts[part] = next.StatuePartId(part);
        next.totems[id].inStatue = true;
        CommitStatue(next);

        return true;
    }

    /// <summary>Checks for a payable level.</summary>
    /// <param name="part">Part or zero for quick mode.</param>
    /// <returns>Whether an offer exists.</returns>
    public bool CanStrengthenStatue(int part)
    {
        return statueUnlocked && NextStrengthening(state, part) != null;
    }

    /// <summary>Buys one level or repeatedly buys the lowest affordable level.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <param name="part">Part or zero for quick mode.</param>
    /// <returns>Whether paid levels committed.</returns>
    public bool StrengthenStatue(long revision, int part)
    {
        if (!AcceptStatue(revision))
            return false;

        var next = Candidate(VillageWrite.Statue);
        var row = NextStrengthening(next, part);
        if (row == null)
            return false;

        do
        {
            next.items[row.CostItemID] -= row.CostAmount;
            next.statueParts[row.Part] = row.NextID;
            next.statueUpgrades = checked(next.statueUpgrades + 1);
            if (part != 0)
                break;

            row = NextStrengthening(next, part);
        }
        while (row != null);

        CommitStatue(next);

        return true;
    }

    /// <summary>Checks the equipped seal and its promotion material.</summary>
    /// <param name="id">Instance.</param>
    /// <returns>Whether promotion is available.</returns>
    public bool CanPromoteTotem(long id)
    {
        if (!statueUnlocked || !state.totems.TryGetValue(id, out var seal) || !seal.inStatue)
            return false;

        var row = Excel.totemConfig[seal.defId];

        return row.Quality < row.MaxQuality && row.PromotionAmount > 0
            && Count(row.PromotionItemID) >= row.PromotionAmount
            && Excel.totemConfig.TryGetValue(row.NextID, out var successor)
            && successor.Part == row.Part && successor.Tier == row.Tier && successor.Quality == row.Quality + 1;
    }

    /// <summary>Promotes the same instance without changing its origin.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <param name="id">Equipped instance.</param>
    /// <returns>Whether promotion committed.</returns>
    public bool PromoteTotem(long revision, long id)
    {
        if (!AcceptStatue(revision) || !CanPromoteTotem(id))
            return false;

        var next = Candidate(VillageWrite.Statue);
        var seal = next.totems[id];
        var row = Excel.totemConfig[seal.defId];
        seal.defId = row.NextID;
        if (!HomeVillageSave.FillAffixes(seal))
            return false;

        next.items[row.PromotionItemID] -= row.PromotionAmount;
        CommitStatue(next);

        return true;
    }

    /// <summary>Consumes a complete selection and credits configured returns.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <param name="ids">Selected bag instances.</param>
    /// <returns>Whether every item was consumed exactly once.</returns>
    public bool DecomposeTotems(long revision, List<long> ids)
    {
        return DecomposeTotems(revision, ids, out _);
    }

    /// <summary>Returns only the deltas of a successful atomic batch.</summary>
    /// <param name="revision">Displayed inventory revision.</param>
    /// <param name="ids">Bag instances selected for recycling.</param>
    /// <param name="rewards">Committed material quantities.</param>
    /// <returns>Whether every item was consumed exactly once.</returns>
    public bool DecomposeTotems(long revision, List<long> ids, out Dictionary<int, long> rewards)
    {
        rewards = null;
        if (!AcceptStatue(revision) || ids == null || ids.Count == 0 || ids.Count > 100)
            return false;

        var next = Candidate(VillageWrite.Statue);
        var amounts = new Dictionary<int, long>();
        foreach (long id in ids)
        {
            if (!next.totems.TryGetValue(id, out var seal) || seal.inStatue)
                return false;

            var row = Excel.totemConfig[seal.defId];
            next.items.TryGetValue(row.DisassemblyItemID, out long balance);
            if (row.DisassemblyAmount <= 0 || balance > long.MaxValue - row.DisassemblyAmount)
                return false;

            next.totems.Remove(id);
            Add(next, row.DisassemblyItemID, row.DisassemblyAmount);
            amounts.TryGetValue(row.DisassemblyItemID, out long total);
            amounts[row.DisassemblyItemID] = total + row.DisassemblyAmount;
        }

        CommitStatue(next);
        rewards = amounts;

        return true;
    }

    /// <summary>Counts worn seals or paid levels.</summary>
    /// <param name="task">Original filters.</param>
    /// <returns>Absolute observation.</returns>
    internal long StatueProgressFor(Config.Task task)
    {
        if (task.TaskConditionType == ETaskConditionType.CumulativeStatueUpGrade)
            return state.statueUpgrades;

        return state.totems.Values.Where(item => item.inStatue).Select(item => Excel.totemConfig[item.defId])
            .Count(row => CountsForStatue(row, task));
    }

    /// <summary>Finds the first bag entry that adds a qualifying equipped part.</summary>
    /// <param name="task">Active seal count requirement.</param>
    /// <returns>Zero-based bag index, falling back to the original first slot.</returns>
    internal int StatueGuideIndex(Config.Task task)
    {
        var counted = new HashSet<int>();
        foreach (var item in state.totems.Values)
        {
            var seal = Excel.totemConfig[item.defId];
            if (item.inStatue && CountsForStatue(seal, task))
                counted.Add(seal.Part);
        }

        int index = 0;
        foreach (var item in StatueBag(state.totems.Values, 0))
        {
            var seal = Excel.totemConfig[item.defId];
            if (!counted.Contains(seal.Part) && CountsForStatue(seal, task))
                return index;

            index++;
        }

        return 0;
    }

    /// <summary>Projects unequipped seals in the source bag order with stable acquisition ties.</summary>
    /// <param name="inventory">Current seal instances.</param>
    /// <param name="kind">Part filter, or zero for all parts.</param>
    /// <returns>Ordered instances without changing inventory.</returns>
    internal static IEnumerable<TotemInstance> StatueBag(IEnumerable<TotemInstance> inventory, int kind)
    {
        return inventory.Where(item => !item.inStatue && (kind == 0 || Excel.totemConfig[item.defId].Part == kind))
            .OrderByDescending(item => Excel.totemConfig[item.defId].Tier)
            .ThenByDescending(item => Excel.totemConfig[item.defId].Quality)
            .ThenBy(item => Excel.totemConfig[item.defId].Part).ThenBy(item => item.id);
    }

    /// <summary>Tests the same tier and quality thresholds for guidance and observation.</summary>
    /// <param name="seal">Seal definition.</param>
    /// <param name="task">Configured requirement.</param>
    /// <returns>Whether this seal counts when equipped.</returns>
    private static bool CountsForStatue(Config.Totem seal, Config.Task task)
    {
        return seal.Tier >= task.Param1 && seal.Quality / 2 >= task.Param2;
    }

    /// <summary>Checks both sides of the durable claim.</summary>
    /// <param name="feature">Feature row.</param>
    /// <returns>Whether the gate is open.</returns>
    private bool StatueFeatureOpen(int feature)
    {
        int gate = Excel.homeFeatureConfig[feature].RequiredTaskID;
        if (!HasTaskReceipt(gate))
            return false;

        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();

        return tasks.IsClaimed(gate);
    }

    /// <summary>Rejects stale requests.</summary>
    /// <param name="revision">Displayed version.</param>
    /// <returns>Whether the operation may begin.</returns>
    private bool AcceptStatue(long revision)
    {
        return revision == state.statueRevision && revision < long.MaxValue && statueUnlocked;
    }

    /// <summary>Finds an affordable equipped part with a valid successor.</summary>
    /// <param name="save">Current candidate.</param>
    /// <param name="part">One part or zero for all.</param>
    /// <returns>Current row or null.</returns>
    private static StatuePart NextStrengthening(HomeVillageSave save, int part)
    {
        return save.totems.Values.Where(item => item.inStatue)
            .Select(item => Excel.totemConfig[item.defId].Part).Where(id => part == 0 || id == part)
            .Select(id => Excel.statuePartConfig[save.StatuePartId(id)])
            .Where(row => row.CostAmount > 0 && save.items.TryGetValue(row.CostItemID, out long balance)
                && balance >= row.CostAmount && Excel.statuePartConfig.TryGetValue(row.NextID, out var successor)
                && successor.Part == row.Part && successor.Lv == row.Lv + 1)
            .OrderBy(row => row.Lv).ThenBy(row => row.Part).FirstOrDefault();
    }

    /// <summary>Persists request consumption and inventory in one write.</summary>
    /// <param name="next">Validated candidate.</param>
    private void CommitStatue(HomeVillageSave next)
    {
        next.statueRevision++;
        Commit(next);
    }
}
