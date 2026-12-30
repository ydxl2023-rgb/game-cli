using System;
using System.Collections.Generic;
using Config;

/// <summary>Collection operations priced from the installed workbook.</summary>
internal enum RelicOperation
{
    /// <summary>Consume fragments for first ownership.</summary>
    Synthesize,

    /// <summary>Advance one resonance level.</summary>
    Level,

    /// <summary>Advance one star.</summary>
    Star,

    /// <summary>Return cumulative materials and reset resonance.</summary>
    Reset,

    /// <summary>Exchange surplus fragments after maximum star.</summary>
    Convert
}

/// <summary>Current reason a collection operation can or cannot proceed.</summary>
internal enum RelicAvailability
{
    /// <summary>Unknown definition or invalid request.</summary>
    Invalid,
    /// <summary>The feature has not opened.</summary>
    Locked,
    /// <summary>Draw presentation is awaiting confirmation.</summary>
    Pending,
    /// <summary>Ownership has changed since selection.</summary>
    Stale,
    /// <summary>Synthesis requires an unowned relic.</summary>
    AlreadyOwned,
    /// <summary>The operation requires ownership.</summary>
    NotOwned,
    /// <summary>No higher resonance tier exists.</summary>
    MaxLevel,
    /// <summary>No higher star tier exists.</summary>
    MaxStar,
    /// <summary>Conversion requires maximum stars.</summary>
    RequiresMaxStar,
    /// <summary>The required exploration area is still locked.</summary>
    MapLocked,
    /// <summary>There is no paid resonance to reset.</summary>
    NoResonance,
    /// <summary>The previous reset is still cooling down.</summary>
    Cooldown,
    /// <summary>A required item has insufficient balance.</summary>
    Insufficient,
    /// <summary>A grant would exceed the inventory range.</summary>
    Capacity,
    /// <summary>The operation is affordable at this revision.</summary>
    Ready
}

/// <summary>Detached amounts for one confirmation. Never accepted as transaction input.</summary>
internal sealed class RelicQuote
{
    /// <summary>Action availability at query time.</summary>
    internal RelicAvailability status
    { get; set; }

    /// <summary>Amounts to debit, aggregated per inventory identity.</summary>
    internal IReadOnlyDictionary<int, long> costs
    { get; set; } = empty;

    /// <summary>Amounts returned by reset or conversion.</summary>
    internal IReadOnlyDictionary<int, long> grants
    { get; set; } = empty;

    /// <summary>Required area for a resonance step.</summary>
    internal int requiredMap
    { get; set; }

    /// <summary>Remaining reset delay in seconds.</summary>
    internal long seconds
    { get; set; }

    /// <summary>First item blocking the requested quantity.</summary>
    internal int missingItem
    { get; set; }

    /// <summary>Positive shortfall for the blocking item.</summary>
    internal long shortage
    { get; set; }

    /// <summary>Empty price or reward for a rejected request.</summary>
    private static readonly IReadOnlyDictionary<int, long> empty =
        new System.Collections.ObjectModel.ReadOnlyDictionary<int, long>(new Dictionary<int, long>());
}

/// <summary>Commit progression and trial eligibility through the existing village ledger.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Sequence displayed when preparing a collection operation.</summary>
    internal long relicProgressRevision
    { get { return state.relicDraw?.progressRevision ?? 0; } }

    /// <summary>Read ownership without exposing the writable record.</summary>
    /// <param name="id">Definition identity.</param>
    /// <param name="level">Current resonance level.</param>
    /// <param name="star">Current star tier.</param>
    /// <returns>Whether this exact definition is owned.</returns>
    internal bool TryGetRelic(int id, out int level, out int star)
    {
        level = 0;
        star = 0;
        if (state.relicDraw == null || !state.relicDraw.owned.TryGetValue(id, out var relic))
            return false;

        level = relic.level;
        star = relic.star;

        return true;
    }

    /// <summary>Resolve a selected operation against current inventory without publishing changes.</summary>
    /// <param name="action">Selected operation.</param>
    /// <param name="id">Configured collection identity.</param>
    /// <param name="revision">Revision shown at selection.</param>
    /// <param name="quantity">Conversion units or one for any other operation.</param>
    /// <returns>Current eligibility, costs, grants and blocking requirement.</returns>
    internal RelicQuote QuoteRelic(RelicOperation action, int id, long revision, int quantity = 1)
    {
        if (!relicOpen)
            return new RelicQuote { status = RelicAvailability.Locked };

        return RelicRecipes.Quote(state, action, id, revision, quantity, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    /// <summary>Preview an affordable change with the same equipped hero and recipes as settlement.</summary>
    /// <param name="heroId">Owned hero whose attributes are being compared.</param>
    /// <param name="action">Selected collection operation.</param>
    /// <param name="id">Configured relic identity.</param>
    /// <param name="revision">Progress sequence visible at selection.</param>
    /// <returns>Detached hero attributes after the change, or null when the action is unavailable.</returns>
    internal BlacksmithAttributes PreviewRelic(int heroId, RelicOperation action, int id, long revision)
    {
        if (revision != relicProgressRevision || state.relicDraw?.pending != null || !relicOpen
            || !heroes.Contains(heroId) || action == RelicOperation.Convert)
            return null;

        var next = Candidate(VillageWrite.Relic);
        if (!RelicRecipes.TryApply(next, action, id, revision, 1))
            return null;

        return BlacksmithEntity.CaptureAttributes(next, heroId);
    }

    /// <summary>Settle one requested operation at current catalog prices.</summary>
    /// <param name="action">Requested operation.</param>
    /// <param name="id">Selected definition.</param>
    /// <param name="revision">Expected progression sequence.</param>
    /// <param name="quantity">Number of fragment conversions, otherwise one.</param>
    /// <returns>Whether the entire transaction was committed.</returns>
    internal bool TryProgressRelic(RelicOperation action, int id, long revision, int quantity = 1)
    {
        if (revision != relicProgressRevision || state.relicDraw?.pending != null || !relicOpen)
            return false;

        var next = Candidate(VillageWrite.Relic);
        if (!RelicRecipes.TryApply(next, action, id, revision, quantity))
            return false;

        ObserveRelicTrial(next);
        Commit(next);

        return true;
    }

    /// <summary>Resolve conversion sources by material, independent of the selected relic.</summary>
    /// <param name="materialId">Requested material.</param>
    /// <param name="quality">Required source tier.</param>
    /// <returns>Whether a source tier exists.</returns>
    internal bool TryRelicConversionQuality(int materialId, out int quality)
    {
        relicCatalog ??= new RelicCatalog();

        return relicCatalog.TryConversionQuality(materialId, out quality);
    }

    /// <summary>Calculate the material bubble price from the installed recipe.</summary>
    /// <param name="itemId">Requested material.</param>
    /// <param name="amount">Units to synthesize.</param>
    /// <param name="revision">Displayed progress sequence.</param>
    /// <returns>Combined recipe price and first shortage.</returns>
    internal RelicQuote QuoteRelicMaterial(int itemId, int amount, long revision)
    {
        if (!relicOpen)
            return new RelicQuote { status = RelicAvailability.Locked };
        if (revision != relicProgressRevision || revision == long.MaxValue)
            return new RelicQuote { status = RelicAvailability.Stale };
        if (state.relicDraw?.pending != null)
            return new RelicQuote { status = RelicAvailability.Pending };
        if (amount < 1 || !Excel.relicCraftConfig.TryGetValue(itemId, out var recipe))
            return new RelicQuote();

        var costs = new Dictionary<int, long>();
        for (int i = 0; i < recipe.CostIDs.Count; i++)
            costs.Add(recipe.CostIDs[i], (long)recipe.CostAmounts[i] * amount);

        var grants = new Dictionary<int, long> { [itemId] = amount };

        return RelicRecipes.CheckBalance(state, new RelicQuote { costs = costs, grants = grants });
    }

    /// <summary>Commit the quoted recipe once using the village inventory and collection revision.</summary>
    /// <param name="itemId">Output material.</param>
    /// <param name="amount">Number to produce.</param>
    /// <param name="revision">Expected sequence.</param>
    /// <returns>Whether the order settled.</returns>
    internal bool TryCraftRelicMaterial(int itemId, int amount, long revision)
    {
        var quote = QuoteRelicMaterial(itemId, amount, revision);
        if (quote.status != RelicAvailability.Ready)
            return false;

        var next = Candidate(VillageWrite.Relic);
        next.relicDraw ??= new RelicDrawSave();
        if (!next.relicDraw.TryConvert(next.items, revision, quote.costs, quote.grants))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Exchange multiple max-star sources for a single configured material atomically.</summary>
    /// <param name="targetItemId">Requested output material.</param>
    /// <param name="sources">Exchange units keyed by relic identity.</param>
    /// <param name="revision">Progress sequence shown at confirmation.</param>
    /// <returns>Whether the complete exchange was committed.</returns>
    internal bool TryConvertRelics(int targetItemId, IReadOnlyDictionary<int, int> sources, long revision)
    {
        if (sources == null || sources.Count == 0 || sources.Count > Excel.relicDefinitionConfig.Count
            || revision != relicProgressRevision || state.relicDraw == null
            || state.relicDraw.pending != null || !relicOpen)
            return false;

        var costs = new Dictionary<int, long>();
        long total = 0;
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var pair in sources)
        {
            var quote = RelicRecipes.Quote(state, RelicOperation.Convert, pair.Key, revision, pair.Value, now);
            if (quote.status != RelicAvailability.Ready || !quote.grants.TryGetValue(targetItemId, out long amount)
                || amount > long.MaxValue - total)
                return false;

            total += amount;
            foreach (var cost in quote.costs)
            {
                if (!costs.TryAdd(cost.Key, cost.Value))
                    return false;
            }
        }

        var next = Candidate(VillageWrite.Relic);
        var grants = new Dictionary<int, long> { [targetItemId] = total };
        if (!next.relicDraw.TryConvert(next.items, revision, costs, grants))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Read the combined star cost, including shared materials across the selection.</summary>
    /// <param name="ids">Distinct selected relics.</param>
    /// <param name="revision">Progress sequence shown by the requesting view.</param>
    /// <returns>Combined price and availability, without debiting inventory.</returns>
    internal RelicQuote QuoteRelicStars(IReadOnlyList<int> ids, long revision)
    {
        if (!relicOpen)
            return new RelicQuote { status = RelicAvailability.Locked };

        return RelicRecipes.QuoteBatch(state, ids, revision, out _);
    }

    /// <summary>Advance the selected relics as one ordered payment.</summary>
    /// <param name="ids">One requested star per selected relic.</param>
    /// <param name="revision">Expected progression sequence.</param>
    /// <returns>Whether all selected upgrades were committed.</returns>
    internal bool TryStarRelics(IReadOnlyList<int> ids, long revision)
    {
        if (revision != relicProgressRevision || state.relicDraw?.pending != null || !relicOpen)
            return false;

        var next = Candidate(VillageWrite.Relic);
        if (!RelicRecipes.TryBatch(next, ids, revision))
            return false;

        ObserveRelicTrial(next);
        Commit(next);

        return true;
    }
}

/// <summary>Resolve amounts and gates from the next configured tier, never from presentation data.</summary>
internal static class RelicRecipes
{
    /// <summary>Read the installed price and availability for a single operation.</summary>
    /// <param name="village">Authoritative state or private candidate.</param>
    /// <param name="action">Requested change.</param>
    /// <param name="id">Configured identity.</param>
    /// <param name="revision">Displayed sequence.</param>
    /// <param name="quantity">Requested conversion units.</param>
    /// <param name="now">Current UTC seconds at evaluation.</param>
    /// <returns>Detached quote with all resolved debit and credit lines.</returns>
    internal static RelicQuote Quote(HomeVillageSave village, RelicOperation action, int id, long revision,
        int quantity, long now)
    {
        var save = village.relicDraw;
        if (save?.pending != null)
            return new RelicQuote { status = RelicAvailability.Pending };
        if (revision != (save?.progressRevision ?? 0) || revision < 0 || revision == long.MaxValue)
            return new RelicQuote { status = RelicAvailability.Stale };
        if (!Excel.relicDefinitionConfig.TryGetValue(id, out var row) || quantity < 1
            || (action != RelicOperation.Convert && quantity != 1))
            return new RelicQuote();

        OwnedRelic current = null;
        if (save != null)
            save.owned.TryGetValue(id, out current);
        if (action == RelicOperation.Synthesize && current != null)
            return new RelicQuote { status = RelicAvailability.AlreadyOwned };
        if (action != RelicOperation.Synthesize && current == null)
            return new RelicQuote { status = RelicAvailability.NotOwned };

        var setting = Excel.relicSettingConfig[1024];
        int prefix = checked(id * 1000);
        var result = new RelicQuote();
        switch (action)
        {
            case RelicOperation.Synthesize:
                result.costs = new Dictionary<int, long> { [row.FragmentID] = row.Synthesis };
                break;
            case RelicOperation.Level:
                if (current.level >= row.MaxLevel)
                    return new RelicQuote { status = RelicAvailability.MaxLevel };

                var level = Excel.relicLevelConfig[prefix + current.level + 1];
                result.costs = Amounts(level.CostIDs, level.CostAmounts);
                result.requiredMap = level.RequiredMap;
                if (village.explore?.unlockedAreas?.Contains(level.RequiredMap) != true)
                {
                    result.status = RelicAvailability.MapLocked;

                    return result;
                }
                break;
            case RelicOperation.Star:
                if (current.star >= row.MaxStar)
                    return new RelicQuote { status = RelicAvailability.MaxStar };

                var star = Excel.relicStarConfig[prefix + current.star + 1];
                result.costs = Amounts(star.CostIDs, star.CostAmounts);
                break;
            case RelicOperation.Reset:
                if (current.level <= 0)
                    return new RelicQuote { status = RelicAvailability.NoResonance };

                var refund = Excel.relicLevelConfig[prefix + current.level];
                result.costs = new Dictionary<int, long> { [setting.ResetItem] = setting.ResetCost };
                result.grants = Amounts(refund.RefundIDs, refund.RefundAmounts);
                if (save.lastResetUtc > 0 && now - save.lastResetUtc < setting.ResetSeconds)
                {
                    result.status = RelicAvailability.Cooldown;
                    result.seconds = setting.ResetSeconds - (now - save.lastResetUtc);

                    return result;
                }
                break;
            case RelicOperation.Convert:
                if (current.star != row.MaxStar)
                    return new RelicQuote { status = RelicAvailability.RequiresMaxStar };

                result.costs = new Dictionary<int, long> { [row.FragmentID] = (long)quantity * setting.ConvertCost };
                result.grants = new Dictionary<int, long> { [row.ConvertID] = (long)quantity * setting.ConvertAmount };
                break;
            default:
                return result;
        }

        return CheckBalance(village, result);
    }

    /// <summary>Resolve the requested recipe on a private transaction candidate.</summary>
    /// <param name="next">Detached inventory and collection.</param>
    /// <param name="action">Selected operation.</param>
    /// <param name="id">Definition key.</param>
    /// <param name="revision">Expected progression sequence.</param>
    /// <param name="quantity">Requested exchange units.</param>
    /// <returns>Whether the candidate is ready to publish.</returns>
    internal static bool TryApply(HomeVillageSave next, RelicOperation action, int id, long revision, int quantity)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var quote = Quote(next, action, id, revision, quantity, now);
        if (quote.status != RelicAvailability.Ready)
            return false;

        var row = Excel.relicDefinitionConfig[id];
        var save = next.relicDraw;
        if (action == RelicOperation.Synthesize)
        {
            save ??= new RelicDrawSave();
            if (!save.TrySynthesize(next.items, revision, id, row.Quality, quote.costs))
                return false;

            next.relicDraw = save;

            return true;
        }

        var current = save.owned[id];
        switch (action)
        {
            case RelicOperation.Level:
                return save.TryLevelUp(next.items, revision, id, current.level, row.MaxLevel,
                    next.explore.unlockedAreas, quote.requiredMap, quote.costs);
            case RelicOperation.Star:
                return save.TryStarUp(next.items, revision, id, current.star, row.MaxStar, quote.costs);
            case RelicOperation.Reset:
                return save.TryReset(next.items, revision, id, current.level, now,
                    Excel.relicSettingConfig[1024].ResetSeconds, quote.costs, quote.grants);
            case RelicOperation.Convert:
                return save.TryConvert(next.items, revision, quote.costs, quote.grants);
            default:
                return false;
        }
    }

    /// <summary>Resolve all requested star costs before publishing any of them.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <param name="ids">Selected distinct relic identities.</param>
    /// <param name="revision">Expected progression sequence.</param>
    /// <returns>Whether every requested star was funded.</returns>
    internal static bool TryBatch(HomeVillageSave next, IReadOnlyList<int> ids, long revision)
    {
        var quote = QuoteBatch(next, ids, revision, out var steps);

        return quote.status == RelicAvailability.Ready && next.relicDraw.TryStarBatch(next.items, revision, steps);
    }

    /// <summary>Resolve one star per selected owner and check the aggregate before settlement.</summary>
    /// <param name="village">Current village or candidate.</param>
    /// <param name="ids">Distinct selection in presentation order.</param>
    /// <param name="revision">Progress sequence shown on the page.</param>
    /// <param name="steps">Private debit instructions for the current transaction.</param>
    /// <returns>Combined material requirements for the whole selection.</returns>
    internal static RelicQuote QuoteBatch(HomeVillageSave village, IReadOnlyList<int> ids, long revision,
        out List<RelicStarStep> steps)
    {
        steps = null;
        if (ids == null || ids.Count == 0 || ids.Count > Excel.relicDefinitionConfig.Count)
            return new RelicQuote();

        var chosen = new HashSet<int>();
        var totals = new Dictionary<int, long>();
        steps = new List<RelicStarStep>(ids.Count);
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (int id in ids)
        {
            if (!chosen.Add(id))
                return new RelicQuote();

            var price = Quote(village, RelicOperation.Star, id, revision, 1, now);
            if (price.status != RelicAvailability.Ready && price.status != RelicAvailability.Insufficient)
                return price;

            foreach (var line in price.costs)
            {
                totals.TryGetValue(line.Key, out long subtotal);
                totals[line.Key] = checked(subtotal + line.Value);
            }

            steps.Add(new RelicStarStep {
                id = id, expectedStar = village.relicDraw.owned[id].star,
                maxStar = Excel.relicDefinitionConfig[id].MaxStar, cost = price.costs
            });
        }

        return CheckBalance(village, new RelicQuote { costs = totals });
    }

    /// <summary>Check the complete price before accepting a single operation or a batch.</summary>
    /// <param name="village">Current inventory owner.</param>
    /// <param name="result">Resolved costs and grants.</param>
    /// <returns>Availability after all debits and grants.</returns>
    internal static RelicQuote CheckBalance(HomeVillageSave village, RelicQuote result)
    {
        foreach (var line in result.costs)
        {
            village.items.TryGetValue(line.Key, out long balance);
            if (balance >= line.Value)
                continue;

            result.status = RelicAvailability.Insufficient;
            result.missingItem = line.Key;
            result.shortage = line.Value - balance;

            return result;
        }

        foreach (var grant in result.grants)
        {
            village.items.TryGetValue(grant.Key, out long balance);
            result.costs.TryGetValue(grant.Key, out long charge);
            if (balance - charge > long.MaxValue - grant.Value)
            {
                result.status = RelicAvailability.Capacity;

                return result;
            }
        }

        result.status = RelicAvailability.Ready;

        return result;
    }

    /// <summary>Aggregate duplicate cost lines without letting the caller set prices.</summary>
    /// <param name="ids">Configured inventory identities.</param>
    /// <param name="amounts">Corresponding quantities.</param>
    /// <returns>Amount required per unique inventory item.</returns>
    private static Dictionary<int, long> Amounts(List<int> ids, List<int> amounts)
    {
        var result = new Dictionary<int, long>(ids.Count);
        for (int i = 0; i < ids.Count; i++)
        {
            result.TryGetValue(ids[i], out long current);
            result[ids[i]] = checked(current + amounts[i]);
        }

        return result;
    }
}
