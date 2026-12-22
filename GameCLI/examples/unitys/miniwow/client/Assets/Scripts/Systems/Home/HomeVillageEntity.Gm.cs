#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using Config;

/// <summary>Read-only projection of a configured item or a recruited hero's wallet.</summary>
public sealed class HomeGmBalance
{
    /// <summary>Item or hero identity within the selected ledger.</summary>
    public int id
    { get; set; }

    /// <summary>Configured CommonText name.</summary>
    public int nameId
    { get; set; }

    /// <summary>Committed amount shown on the row.</summary>
    public long balance
    { get; set; }
}

/// <summary>Development-only credits use the same archive as normal village transactions.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Returns permitted inventory or owned heroes, ordered by stable identity.</summary>
    /// <param name="wallets">Select personal gold rather than village inventory.</param>
    /// <returns>Detached balances without exposing the mutable archive.</returns>
    internal HomeGmBalance[] CaptureGmBalances(bool wallets)
    {
        if (wallets)
            return heroes.GetHeroIds().OrderBy(id => id).Select(id => new HomeGmBalance
            {
                id = id,
                nameId = Excel.recruitHeroConfig[id].NameTextID,
                balance = ReadHeroGold(id)
            }).ToArray();

        return GmItems().OrderBy(pair => pair.Key).Select(pair => new HomeGmBalance
        {
            id = pair.Key,
            nameId = pair.Value,
            balance = Count(pair.Key)
        }).ToArray();
    }

    /// <summary>Credits a positive amount only to an eligible balance that still matches the display.</summary>
    /// <param name="wallets">Whether the target is a personal wallet.</param>
    /// <param name="id">Selected item or owned hero.</param>
    /// <param name="expected">Balance at selection.</param>
    /// <param name="amount">Requested credit.</param>
    /// <returns>Whether a new balance was persisted.</returns>
    internal bool CreditGmBalance(bool wallets, int id, long expected, int amount)
    {
        if (amount <= 0 || expected < 0 || expected > long.MaxValue - amount)
            return false;

        if (wallets ? !heroes.Contains(id) || ReadHeroGold(id) != expected
            : !GmItems().ContainsKey(id) || Count(id) != expected)
            return false;

        var next = Candidate(VillageWrite.Horn);
        if (!wallets)
        {
            Add(next, id, amount);
            var horn = Excel.exploreHornSettingConfig[1];
            if (id == horn.ItemID && next.items[id] >= horn.Capacity && next.explore?.horn != null)
                next.explore.horn.nextRefreshTicks = 0;
        }
        else if (id == next.heroId)
            next.heroGold += amount;
        else
            next.heroGoldById[id] = expected + amount;

        Commit(next);

        return true;
    }

    /// <summary>Combines authored inventory tables, excluding automatic grants and progress counters.</summary>
    /// <returns>Permitted item IDs mapped to localized names.</returns>
    private static Dictionary<int, int> GmItems()
    {
        var items = Excel.homeBuildingItemConfig.Values.ToDictionary(row => row.ID, row => row.NameTextID);
        foreach (var material in Excel.blacksmithMaterialConfig.Values)
            items.TryAdd(material.ID, material.NameTextID);

        foreach (var reward in Excel.taskRewardDisplayConfig.Values)
        {
            // Inventory resources, crafting materials, fragments, tokens and refresh cards only.
            if (reward.ShowType == 99 || reward.ShowType == 9 || reward.ShowType == 15
                || reward.ShowType == 4 || reward.ShowType == 27 || reward.ShowType == 0)
                items.TryAdd(reward.ID, reward.NameTextID);
        }

        foreach (var id in Excel.taskSettingConfig[TaskConfigurationIds.settings].AutoUseItemIDs)
            items.Remove(id);

        foreach (var stage in Excel.dailyStageConfig.Values)
            items.Remove(stage.ItemID);

        foreach (var trial in Excel.growthTrialSettingConfig.Values)
            items.Remove(trial.ScoreItemID);

        return items;
    }
}
#endif
