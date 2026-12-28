using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Backpack categories from propItem, independent of item use and equipment rules.</summary>
public enum BagCategory
{
    Currency = 0,
    Equipment = 1,
    Food = 2,
    Medicine = 3,
    Gems = 4,
    Miscellaneous = 5
}

/// <summary>Shared inventory owned by the local player.</summary>
public sealed class BagEntity
{
    /// <summary>Loose items in inventory order.</summary>
    public IReadOnlyList<ItemEntity> items
    { get; private set; } = new List<ItemEntity>();

    /// <summary>Installed expansion packs in placement order.</summary>
    public IReadOnlyList<ItemEntity> packs
    { get; private set; } = new List<ItemEntity>();

    /// <summary>Number of pack anchors in the original bag.</summary>
    public const int packSlots = 5;

    /// <summary>Unexpanded capacity from the original constant table.</summary>
    public static int baseCapacity => int.Parse(Excel.propConstById(Excel.CONST_MAXBAGSLOT).Value);

    /// <summary>Total capacity including equipped bags.</summary>
    public int capacity => baseCapacity + packs.Sum(item => item.GetConfiguration().Value);

    /// <summary>Equipment always owns one slot regardless of the configured limit.</summary>
    public static int StackLimit(Item item)
    {
        return item.PartType > 0 ? 1 : System.Math.Max(1, item.StackLimit);
    }

    /// <summary>Split a balance without allocating an instance per unit.</summary>
    public static IEnumerable<int> Stacks(long amount, int limit)
    {
        if (limit <= 0)
            throw new System.ArgumentOutOfRangeException(nameof(limit));

        while (amount > 0)
        {
            int size = (int)System.Math.Min(amount, limit);
            yield return size;
            amount -= size;
        }
    }

    /// <summary>Resolve loose instances by their configured inventory category.</summary>
    public IEnumerable<ItemEntity> GetItems(BagCategory category)
    {
        return items.Where(item => item.GetConfiguration().BagCategory == (int)category);
    }

    /// <summary>Restore a committed inventory.</summary>
    public void Restore(BagData data)
    {
        Clear();
        items = data.items.Select(item => new ItemEntity(item)).ToArray();
        packs = data.packs.Select(item => new ItemEntity(item)).ToArray();
    }

    /// <summary>Release owned item entities.</summary>
    public void Clear()
    {
        foreach (var item in items.Concat(packs))
            item.Destroy();

        items = packs = System.Array.Empty<ItemEntity>();
    }

    /// <summary>Detach the complete inventory for a player snapshot.</summary>
    public BagData Capture()
    {
        return new BagData
        {
            items = items.Select(item => item.Capture()).ToList(),
            packs = packs.Select(item => item.Capture()).ToList()
        };
    }
}
