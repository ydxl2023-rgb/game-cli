using System;
using System.Collections.Generic;
using Config;

/// <summary>Build both weighted exploration pools once per village session.</summary>
internal sealed class RelicCatalog
{
    /// <summary>Configured price, weights and grants keyed by the exploration choice.</summary>
    private readonly Dictionary<int, RelicDrawPool> pools = new Dictionary<int, RelicDrawPool>();

    /// <summary>Read-only probability rows indexed alongside their source pools.</summary>
    private readonly Dictionary<int, IReadOnlyList<RelicChance>> chances =
        new Dictionary<int, IReadOnlyList<RelicChance>>();

    /// <summary>Read-only ownership groups keyed by pool and quality.</summary>
    private readonly Dictionary<(int pool, int quality), IReadOnlyList<int>> groups =
        new Dictionary<(int pool, int quality), IReadOnlyList<int>>();

    /// <summary>Source tier for each shared conversion output.</summary>
    private readonly Dictionary<int, int> conversionQuality = new Dictionary<int, int>();

    /// <summary>Group the original member weights before indexing the independent outer probabilities.</summary>
    internal RelicCatalog()
    {
        var setting = Excel.relicSettingConfig[1024];
        if (setting.FreeLimit != 1 || setting.MaterialAmount < 1 || setting.FragmentAmount < 1)
            throw new InvalidOperationException("Invalid collection draw settings.");

        var tiers = new Dictionary<(int pool, int quality), List<(int, int, int, int, int)>>();
        foreach (var row in Excel.relicDefinitionConfig.Values)
        {
            if (conversionQuality.TryGetValue(row.ConvertID, out int quality) && row.Quality != quality)
                throw new InvalidOperationException("Ambiguous collection conversion material.");

            conversionQuality[row.ConvertID] = row.Quality;
            var key = (row.PoolID, row.Quality);
            if (!tiers.TryGetValue(key, out var members))
            {
                members = new List<(int, int, int, int, int)>();
                tiers.Add(key, members);
            }

            members.Add((row.ID, row.FragmentID, row.Synthesis, setting.FragmentAmount, row.Weight));
        }

        foreach (var row in Excel.relicPoolConfig.Values)
        {
            var pool = new RelicDrawPool(row.ID, row.TicketID, row.Price);
            for (int i = 0; i < row.Qualities.Count; i++)
            {
                int quality = row.Qualities[i];
                var key = (row.ID, quality);
                pool.AddTier(quality, row.WholeWeights[i], row.FragmentWeights[i], tiers[key]);
                groups.Add(key, tiers[key].ConvertAll(member => member.Item1).AsReadOnly());
                tiers.Remove(key);
            }

            for (int i = 0; i < row.MaterialIDs.Count; i++)
                pool.AddMaterial(row.MaterialIDs[i], setting.MaterialAmount, row.MaterialWeights[i]);

            pools.Add(row.ID, pool);
            chances.Add(row.ID, pool.ReadChances());
        }

        if (tiers.Count != 0)
            throw new InvalidOperationException("Unassigned collection tier.");
    }

    /// <summary>Read the source tier for a conversion output.</summary>
    /// <param name="materialId">Output identity.</param>
    /// <param name="quality">Required source quality.</param>
    /// <returns>Whether the material has a conversion recipe.</returns>
    internal bool TryConversionQuality(int materialId, out int quality)
    {
        return conversionQuality.TryGetValue(materialId, out quality);
    }

    /// <summary>Reject inconsistent ownership before any hero snapshot can consume the profile.</summary>
    /// <param name="save">Deserialized optional section.</param>
    /// <returns>Whether all saved tiers and qualities match installed definitions.</returns>
    internal static bool ValidateOwnership(RelicDrawSave save)
    {
        if (save == null || !save.IsValid())
            return false;

        foreach (var pair in save.owned)
        {
            var relic = pair.Value;
            if (!Excel.relicDefinitionConfig.TryGetValue(pair.Key, out var row)
                || row.Quality != relic.quality || relic.level > row.MaxLevel || relic.star > row.MaxStar)
                return false;

            int prefix = checked(pair.Key * 1000);
            if (!Excel.relicLevelConfig.ContainsKey(prefix + relic.level)
                || !Excel.relicStarConfig.ContainsKey(prefix + relic.star))
                return false;
        }

        var receipt = save.pending;
        if (receipt == null)
            return true;
        if (!Excel.relicPoolConfig.TryGetValue(receipt.poolId, out var pool)
            || (receipt.cost != 0 && receipt.cost != (long)pool.Price * receipt.results.Count))
            return false;

        var catalog = new RelicCatalog();
        var rows = catalog.Chances(receipt.poolId);
        var seen = new HashSet<int>();
        foreach (var grant in receipt.results)
        {
            if (grant.relicId != 0 && !seen.Add(grant.relicId))
                return false;
            if (grant.duplicateId != 0)
                seen.Add(grant.duplicateId);
            if (!MatchesDrop(rows, grant))
                return false;
        }

        return true;
    }

    /// <summary>Return the denominator used by the actual draw, without rounding individual outcomes.</summary>
    /// <param name="id">Configured pool key.</param>
    /// <returns>Sum of the outer intervals.</returns>
    internal int TotalWeight(int id)
    {
        return pools[id].totalWeight;
    }

    /// <summary>Resolve the selected pool and quality without scanning other definitions.</summary>
    /// <param name="id">Configured pool.</param>
    /// <param name="quality">Selected rarity.</param>
    /// <returns>Stable membership in configuration order.</returns>
    internal IReadOnlyList<int> Group(int id, int quality)
    {
        return groups.TryGetValue((id, quality), out var members) ? members : Array.Empty<int>();
    }

    /// <summary>Read immutable chances without rebuilding display rows.</summary>
    /// <param name="id">Requested pool.</param>
    /// <returns>Configured outcomes or an empty list for an unknown pool.</returns>
    internal IReadOnlyList<RelicChance> Chances(int id)
    {
        return chances.TryGetValue(id, out var rows) ? rows : Array.Empty<RelicChance>();
    }

    /// <summary>Read the actual cost for a configured pool.</summary>
    /// <param name="id">Validated pool.</param>
    /// <param name="save">Optional ownership ledger.</param>
    /// <param name="count">Requested draw count.</param>
    /// <param name="afterDismiss">Preview the next price without settling a pending result.</param>
    /// <returns>Price or a negative value if unavailable.</returns>
    internal long Price(int id, RelicDrawSave save, int count, bool afterDismiss = false)
    {
        return pools[id].Price(save, HomeVillageSave.dailyDay, count, afterDismiss);
    }

    /// <summary>Roll one paid or free request against an unpublished candidate.</summary>
    /// <param name="id">Validated pool identity.</param>
    /// <param name="next">Detached village with its own collection and balance ledgers.</param>
    /// <param name="day">Calendar day when confirmation was accepted.</param>
    /// <param name="revision">Expected draw revision.</param>
    /// <param name="count">Requested size.</param>
    /// <param name="random">Gameplay random stream.</param>
    /// <returns>Whether the result is ready for atomic publication.</returns>
    internal bool TryDraw(int id, HomeVillageSave next, long day, long revision, int count, Random random)
    {
        return pools[id].TryDraw(next.relicDraw, next.items, day, revision, count, random);
    }

    /// <summary>Validate each outstanding grant against the exact pool before resuming presentation.</summary>
    /// <param name="rows">Configured intervals for this receipt only.</param>
    /// <param name="grant">One persisted output in draw order.</param>
    /// <returns>Whether the grant can be produced by the selected pool.</returns>
    private static bool MatchesDrop(IReadOnlyList<RelicChance> rows, RelicDrawResult grant)
    {
        foreach (var row in rows)
        {
            if (grant.duplicateId != 0)
            {
                if (row.outputId == grant.duplicateId && row.duplicateItem == grant.itemId
                    && row.duplicateAmount == grant.amount)
                    return true;
            }
            else if (row.amount == grant.amount && (row.duplicateItem != 0
                ? row.outputId == grant.relicId : row.outputId == grant.itemId))
                return true;
        }

        return false;
    }
}
