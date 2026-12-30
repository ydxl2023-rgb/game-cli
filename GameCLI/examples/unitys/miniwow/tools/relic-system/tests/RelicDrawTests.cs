using System;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>Exercises the production draw rules with synthetic pools and detached balances.</summary>
internal static class RelicDrawTests
{
    /// <summary>Run each independent scenario without a Unity process or player data.</summary>
    private static void Main()
    {
        Require(!JsonSerializer.Deserialize<RelicDrawSave>("{}").IsValid(), "invalid persisted section");
        DailyAllowance();
        ReceiptReplay();
        DetachedRoundTrip();
        BatchConversion();
        FragmentDrop();
        FailedPayments();
        OverflowRollback();
        WeightCoverage();
        TierWeights();
    }

    /// <summary>Stop the process on the first discrepancy.</summary>
    /// <param name="condition">Invariant for this operation.</param>
    /// <param name="message">Failure context.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    /// <summary>One free single is shared across pools, with no catch-up or calendar rollback.</summary>
    private static void DailyAllowance()
    {
        var first = new RelicDrawPool(1, 11, 1);
        first.AddMaterial(12, 2, 1);
        var second = new RelicDrawPool(2, 11, 1);
        second.AddMaterial(13, 3, 1);
        var items = new Dictionary<int, long> { [11] = 4 };
        var save = new RelicDrawSave();
        var random = new Random(17);

        Require(first.TryDraw(save, items, 7, 0, 1, random), "free single");
        Require(save.freeDay == 7 && items[11] == 4 && items[12] == 2, "free cost");
        Require(save.Acknowledge(1), "free receipt");
        Require(second.TryDraw(save, items, 7, 1, 1, random), "paid single in second pool");
        Require(items[11] == 3 && items[13] == 3 && save.Acknowledge(2), "shared daily allowance");
        Require(second.TryDraw(save, items, 10, 2, 1, random), "next free single");
        Require(save.freeDay == 10 && items[11] == 3 && save.Acknowledge(3), "refresh");
        Require(!first.TryDraw(save, items, 9, 3, 1, random), "rollback accepted");
        Require(save.freeDay == 10 && save.revision == 3 && save.pending == null, "rollback changed save");
        Require(first.TryDraw(save, items, 10, 3, 1, random), "paid after skipped days");
        Require(items[11] == 2 && items[12] == 4 && items[13] == 6, "skipped days accumulated");
        Console.WriteLine("PASS shared free single, paid single, skipped days, rollback");
    }

    /// <summary>Reject repeated draws and mismatched acknowledgements on either side of presentation.</summary>
    private static void ReceiptReplay()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddMaterial(12, 1, 1);
        var items = new Dictionary<int, long> { [11] = 2 };
        var save = new RelicDrawSave();
        var random = new Random(19);

        Require(pool.TryDraw(save, items, 5, 0, 1, random), "initial request");
        var receipt = save.pending;
        Require(receipt != null && save.revision == 1, "pending result");
        Require(!pool.TryDraw(save, items, 5, 0, 1, random), "duplicate request");
        Require(!pool.TryDraw(save, items, 6, 1, 1, random), "unacknowledged result replaced");
        Require(!save.Acknowledge(2) && !save.Acknowledge(0), "wrong acknowledgement");
        Require(ReferenceEquals(receipt, save.pending), "pending receipt changed");
        Require(save.Acknowledge(1) && save.pending == null, "matching acknowledgement");
        Require(!save.Acknowledge(1), "duplicate acknowledgement");
        Require(!pool.TryDraw(save, items, 5, 0, 1, random), "stale request");
        Require(items[11] == 2 && items[12] == 1 && save.revision == 1, "replay mutated balances");
        Console.WriteLine("PASS pending receipt, stale request, repeated acknowledgement");
    }

    /// <summary>Preserve unresolved receipts across a detached JSON round trip without touching player storage.</summary>
    private static void DetachedRoundTrip()
    {
        var pool = new RelicDrawPool(2, 11, 1);
        pool.AddRelic(1, 20, 21, 37, 3, 1, 0);
        var items = new Dictionary<int, long> { [11] = 10 };
        var save = new RelicDrawSave();
        var random = new Random(41);
        Require(pool.TryDraw(save, items, 12, 0, 10, random), "batch before serialization");

        var restored = JsonSerializer.Deserialize<RelicDrawSave>(JsonSerializer.Serialize(save));
        Require(restored.IsValid() && restored.totalDraws == 10, "persisted draw count");
        var receipt = restored.pending;
        Require(receipt.poolId == 2 && receipt.cost == 10 && receipt.results.Count == 10, "batch receipt");
        Require(receipt.results[0].relicId == 20 && receipt.results[0].amount == 1, "first full item");
        for (int i = 1; i < receipt.results.Count; i++)
        {
            var result = receipt.results[i];
            Require(result.itemId == 21 && result.amount == 37 && result.duplicateId == 20, $"duplicate {i}");
        }

        Require(!pool.TryDraw(restored, items, 12, 1, 1, random), "pending replay after serialization");
        Require(restored.Acknowledge(1), "restored acknowledgement");
        Require(!pool.TryDraw(restored, items, 11, 1, 1, random), "calendar rollback after paid draw");
        Require(pool.TryDraw(restored, items, 12, 1, 1, random), "free single after serialization");
        Require(restored.pending.cost == 0 && items[21] == 370, "restored ownership or free day");
        Require(restored.Acknowledge(2), "free receipt after serialization");
        Require(restored.IsValid() && restored.totalDraws == 11, "acknowledgement changed count");
        Require(!pool.TryDraw(restored, items, 12, 2, 1, random), "paid single without ticket");
        Console.WriteLine("PASS detached JSON receipt round trip, batch order and no double payment");
    }

    /// <summary>Resolve repeated full items against ownership earned earlier in the same batch.</summary>
    private static void BatchConversion()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddRelic(1, 20, 21, 37, 3, 1, 0);
        var items = new Dictionary<int, long> { [11] = 10, [21] = 4 };
        var save = new RelicDrawSave();
        var random = new Random(23);

        Require(pool.TryDraw(save, items, 7, 0, 10, random), "batch");
        Require(save.owned.Count == 1 && save.owned[20].quality == 1 && save.owned[20].level == 0, "first ownership");
        Require(items.GetValueOrDefault(11) == 0 && items[21] == 4 + 9 * 37, "same-batch conversion");
        Require(save.freeDay != 7 && save.revision == 1 && save.Acknowledge(1), "batch consumed free single");
        Require(pool.TryDraw(save, items, 7, 1, 1, random), "free single following batch");
        Require(items[21] == 4 + 10 * 37 && save.owned.Count == 1, "prior ownership conversion");
        Console.WriteLine("PASS ten tickets, nine in-batch duplicates, prior ownership, free single retained");
    }

    /// <summary>A fragment reward does not synthesize a full item automatically.</summary>
    private static void FragmentDrop()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddRelic(1, 20, 21, 37, 3, 0, 1);
        var items = new Dictionary<int, long> { [21] = 36 };
        var save = new RelicDrawSave();

        Require(pool.TryDraw(save, items, 3, 0, 1, new Random(29)), "fragment single");
        Require(items[21] == 39 && save.owned.Count == 0, "automatic synthesis");
        Console.WriteLine("PASS fragment amount and ownership separation");
    }

    /// <summary>Insufficient tickets and unsupported counts must not consume the free opportunity.</summary>
    private static void FailedPayments()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddMaterial(12, 1, 1);
        var items = new Dictionary<int, long> { [11] = 9 };
        var save = new RelicDrawSave();
        var random = new Random(31);

        foreach (int count in new[] { -1, 0, 2, 9, 10, 11 })
            Require(!pool.TryDraw(save, items, 5, 0, count, random), $"unexpected success for {count}");

        Require(save.pending == null && save.revision == 0 && items.Count == 1 && items[11] == 9, "failure cost");
        Require(pool.TryDraw(save, items, 5, 0, 1, random) && items[11] == 9, "lost free draw");
        Console.WriteLine("PASS unsupported counts and insufficient funds");
    }

    /// <summary>Late overflow must discard all tentative ownership, ticket and fragment changes.</summary>
    private static void OverflowRollback()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddRelic(1, 20, 21, 37, 3, 1, 0);
        var items = new Dictionary<int, long> { [11] = 10, [21] = long.MaxValue - 8 * 37 };
        var save = new RelicDrawSave();
        long before = save.freeDay;

        Require(!pool.TryDraw(save, items, 7, 0, 10, new Random(23)), "accepted overflow");
        Require(items.Count == 2 && items[11] == 10 && items[21] == long.MaxValue - 8 * 37, "partial deposit");
        Require(save.pending == null && save.freeDay == before && save.revision == 0, "overflow receipt");
        Require(save.owned.Count == 0, "ownership leaked on failure");
        Console.WriteLine("PASS final duplicate overflow rolls back all ten results");
    }

    /// <summary>Verify both weighted selections, including conversion after first ownership.</summary>
    private static void TierWeights()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddTier(0, 3, 5, new[] { (20, 21, 37, 3, 1), (30, 31, 44, 7, 2) });
        pool.AddMaterial(12, 1, 2);
        Require(pool.totalWeight == 10, "tier weight counted twice");
        var save = new RelicDrawSave();
        var actual = new Random(93);
        var expected = new Random(93);
        var items = new Dictionary<int, long> { [11] = 1000 };
        var owned = new HashSet<int>();
        var branches = new HashSet<int>();
        for (int i = 0; i < 1000; i++)
        {
            Require(pool.TryDraw(save, items, 1, i, 1, actual), "tier draw");
            var grant = save.pending.results[0];
            int branch = expected.Next(10);
            if (branch >= 8)
            {
                Require(grant.itemId == 12 && grant.amount == 1, "outer material");
                branches.Add(0);
            }
            else
            {
                bool first = expected.Next(3) == 0;
                int id = first ? 20 : 30;
                if (branch < 3 && owned.Add(id))
                {
                    Require(grant.relicId == id && grant.itemId == 0, "tier ownership");
                    branches.Add(id);
                }
                else
                {
                    int amount = branch < 3 ? (first ? 37 : 44) : (first ? 3 : 7);
                    Require(grant.itemId == id + 1 && grant.amount == amount, "tier fragment amount");
                    Require(grant.duplicateId == (branch < 3 ? id : 0), "tier conversion identity");
                    branches.Add(id + (branch < 3 ? 1 : 2));
                }
            }

            Require(save.Acknowledge(i + 1), "tier acknowledgement");
        }

        Require(save.CountOwned(false, 0) == 2 && save.CountOwned(false, 1) == 0, "quality projection");
        Require(save.CountOwned(true, 3) == 0 && save.CountOwned(true, 5) == 0, "level projection");
        Require(branches.Count == 7, "incomplete tier coverage");
        Console.WriteLine("PASS two-stage weights and seven distinct outcomes");
    }

    /// <summary>Compare ordinary random samples to the full integer domain, including the last two slots.</summary>
    private static void WeightCoverage()
    {
        var pool = new RelicDrawPool(1, 11, 1);
        pool.AddMaterial(12, 1, 10000);
        pool.AddMaterial(13, 1, 2);
        Require(pool.totalWeight == 10002, "weight sum");

        var items = new Dictionary<int, long>();
        var save = new RelicDrawSave();
        var actual = new Random(43);
        var reference = new Random(43);
        var seen = new HashSet<int>();
        int draws = 0;
        int tail = 0;

        while (seen.Count < 10002 && draws < 300000)
        {
            int sample = reference.Next(10002);
            seen.Add(sample);
            if (sample >= 10000)
                tail++;

            Require(pool.TryDraw(save, items, draws + 1, draws, 1, actual), "weight sweep");
            draws++;
            Require(save.Acknowledge(draws), "weight sweep acknowledgement");
            Require(items.GetValueOrDefault(13) == tail, "tail bucket");
            Require(items.GetValueOrDefault(12) == draws - tail, "main bucket");
        }

        Require(seen.Count == 10002, "seed failed to cover the domain");
        Console.WriteLine($"PASS {seen.Count} distinct slots across {draws} samples, {tail} tail hits");
    }
}
