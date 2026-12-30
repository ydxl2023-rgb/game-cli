using System;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>Independent synthetic recipes applied only through the production operations.</summary>
internal static class RelicProgressionTests
{
    /// <summary>Run without a Unity runtime or access to player profiles.</summary>
    private static void Main()
    {
        SynthesisAndLevels();
        StarBatch();
        ResetAndCooldown();
        ConvertAndOverflow();
        PendingDraw();
    }

    /// <summary>Stop on the first broken invariant.</summary>
    /// <param name="value">Expected condition.</param>
    /// <param name="context">Failure context.</param>
    private static void Check(bool value, string context)
    {
        if (!value)
            throw new InvalidOperationException(context);
    }

    /// <summary>Construct one synthetic recipe.</summary>
    /// <param name="id">Local test item.</param>
    /// <param name="amount">Recipe quantity.</param>
    /// <returns>Detached recipe.</returns>
    private static Dictionary<int, long> Recipe(int id, long amount)
    {
        return new Dictionary<int, long> { [id] = amount };
    }

    /// <summary>First synthesis can precede any draw.</summary>
    private static void SynthesisAndLevels()
    {
        var save = new RelicDrawSave();
        var items = new Dictionary<int, long> { [1] = 10, [2] = 15 };
        Check(!save.TrySynthesize(items, 0, 10, 0, Recipe(1, 11)), "insufficient fragments");
        Check(save.TrySynthesize(items, 0, 10, 0, Recipe(1, 4)), "first synthesis");
        Check(save.IsValid() && save.revision == 0 && save.progressRevision == 1, "zero draws");
        Check(!save.TrySynthesize(items, 0, 11, 0, Recipe(1, 4)), "stale request");
        Check(!save.TrySynthesize(items, 1, 10, 0, Recipe(1, 4)), "second synthesis");
        Check(!save.TryLevelUp(items, 1, 10, 0, 1, new HashSet<int> { 2 }, 3, Recipe(2, 3)), "map gate");
        Check(!save.TryLevelUp(items, 1, 10, 1, 2, new HashSet<int> { 3 }, 3, Recipe(2, 3)), "wrong current level");
        Check(!save.TryLevelUp(items, 1, 10, 0, 1, new HashSet<int> { 3 }, 3, Recipe(2, 16)), "overdraw material");
        Check(save.TryLevelUp(items, 1, 10, 0, 1, new HashSet<int> { 3 }, 3, Recipe(2, 3)), "level purchase");
        Check(save.IsValid(), "valid after leveling");
        Check(!save.TryLevelUp(items, 2, 10, 1, 1, new HashSet<int> { 4 }, 3, Recipe(2, 3)), "level limit");
        Check(items[1] == 6 && items[2] == 12 && save.owned[10].level == 1, "exact debit");
        Check(save.CountOwned(true, 1) == 1 && save.CountOwned(false, 0) == 1, "owned predicates");
        Console.WriteLine("PASS synthesis, replay, ownership, map gate, level cap");
    }

    /// <summary>Prepare a transition for a two-star synthetic definition.</summary>
    /// <param name="id">Target.</param>
    /// <param name="current">Prior star count.</param>
    /// <returns>One transition.</returns>
    private static RelicStarStep Step(int id, int current)
    {
        return new RelicStarStep { id = id, expectedStar = current, maxStar = 2, cost = Recipe(2, 3) };
    }

    /// <summary>Reject partial batches even when each cost could be paid separately.</summary>
    private static void StarBatch()
    {
        var save = new RelicDrawSave();
        var items = new Dictionary<int, long> { [1] = 8, [2] = 11 };
        Check(save.TrySynthesize(items, 0, 10, 1, Recipe(1, 4)), "first relic");
        Check(save.TrySynthesize(items, 1, 11, 1, Recipe(1, 4)), "second relic");
        var steps = new[] { Step(10, 0), Step(10, 1), Step(11, 0), Step(11, 1) };
        Check(!save.TryStarBatch(items, 2, steps), "cumulative cost");
        Check(!save.TryStarBatch(items, 2, new[] { Step(10, 0), Step(10, 0) }), "repeated step");
        Check(items[2] == 11 && save.owned[10].star == 0 && save.owned[11].star == 0, "partial batch");
        Check(save.TryStarBatch(items, 2, steps[..3]), "ordered star batch");
        Check(!save.TryStarBatch(items, 2, steps[..3]), "replayed star batch");
        Check(!save.TryStarUp(items, 3, 10, 2, 2, Recipe(2, 1)), "star cap");
        Check(save.TryStarUp(items, 3, 11, 1, 2, Recipe(2, 2)), "single star");
        Check(save.owned[10].star == 2 && save.owned[11].star == 2 && items[2] == 0, "final stars");
        Console.WriteLine("PASS cumulative costs, repeated steps, ordered star batch, single star, cap");
    }

    /// <summary>Refunds require an affordable fee and the exact elapsed interval.</summary>
    private static void ResetAndCooldown()
    {
        var save = new RelicDrawSave();
        var items = new Dictionary<int, long> { [1] = 8, [2] = 7 };
        Check(save.TrySynthesize(items, 0, 10, 1, Recipe(1, 4)), "synthesize");
        Check(save.TryLevelUp(items, 1, 10, 0, 1, new HashSet<int> { 1 }, 1, Recipe(2, 7)), "level");
        Check(save.TryStarUp(items, 2, 10, 0, 1, Recipe(1, 1)), "star");
        var refund = Recipe(2, 7);
        var fee = Recipe(1, 1);
        Check(!save.TryReset(items, 3, 10, 1, 100, 200, Recipe(2, 1), refund), "self-financed fee");
        Check(save.TryReset(items, 3, 10, 1, 100, 200, fee, refund), "first reset");
        Check(items[1] == 2 && items[2] == 7 && save.owned[10].star == 1, "reset terms");
        Check(!save.TryReset(items, 4, 10, 0, 301, 200, fee, refund), "reset at zero");
        Check(save.TryLevelUp(items, 4, 10, 0, 1, new HashSet<int> { 1 }, 1, Recipe(2, 7)), "level again");

        var restored = JsonSerializer.Deserialize<RelicDrawSave>(JsonSerializer.Serialize(save));
        Check(restored.IsValid() && restored.lastResetUtc == 100, "serialized cooldown");
        Check(!restored.TryReset(items, 5, 10, 1, 99, 0, fee, refund), "rollback");
        Check(!restored.TryReset(items, 5, 10, 1, 299, 200, fee, refund), "before deadline");
        Check(restored.TryReset(items, 5, 10, 1, 300, 200, fee, refund), "at deadline");
        Check(!restored.TryReset(items, 5, 10, 1, 500, 200, fee, refund), "reset replay");
        Check(items[1] == 1 && items[2] == 7 && restored.owned[10].level == 0, "exact refund");
        Console.WriteLine("PASS fee, return, star preservation, serialized cooldown and rollback");
    }

    /// <summary>Reject overflow and malformed exchanges without consuming any inputs.</summary>
    private static void ConvertAndOverflow()
    {
        var save = new RelicDrawSave();
        var items = new Dictionary<int, long> { [1] = 7, [2] = long.MaxValue };
        var reward = new Dictionary<int, long> { [3] = 2, [2] = 1 };
        Check(!save.TryConvert(items, 0, Recipe(1, 1), reward), "overflow");
        Check(!save.TryConvert(items, 0, Recipe(1, 0), Recipe(3, 1)), "zero cost");
        Check(!save.TryConvert(items, 0, Recipe(1, 1), Recipe(3, -1)), "invalid reward");
        Check(items[1] == 7 && !items.ContainsKey(3) && save.progressRevision == 0, "conversion leakage");
        Check(save.TryConvert(items, 0, Recipe(2, 4), reward), "debit before credit");
        Check(!save.TryConvert(items, 0, Recipe(2, 4), reward), "conversion replay");
        Check(items[2] == long.MaxValue - 3 && items[3] == 2, "shared ingredient");
        Console.WriteLine("PASS conversion, overlapping balances, overflow, invalid recipes");
    }

    /// <summary>Pending presentations isolate progression from draw replay.</summary>
    private static void PendingDraw()
    {
        var save = new RelicDrawSave();
        var pool = new RelicDrawPool(1, 20, 1);
        pool.AddMaterial(1, 4, 1);
        var items = new Dictionary<int, long>();
        Check(pool.TryDraw(save, items, 3, 0, 1, new Random(3)), "free draw");
        Check(!save.TrySynthesize(items, 0, 10, 0, Recipe(1, 4)), "pending draw");
        Check(save.Acknowledge(1), "acknowledge");
        Check(save.TrySynthesize(items, 0, 10, 0, Recipe(1, 4)), "after acknowledgement");
        Check(save.totalDraws == 1 && save.revision == 1 && save.progressRevision == 1, "separate sequences");
        Console.WriteLine("PASS pending presentation, draw materials, independent sequences");
    }
}
