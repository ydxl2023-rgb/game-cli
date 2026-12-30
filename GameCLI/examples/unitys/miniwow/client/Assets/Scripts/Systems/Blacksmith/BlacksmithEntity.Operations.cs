using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;
using Config;

/// <summary>Applies equipment rules to a detached village transaction.</summary>
public sealed partial class BlacksmithEntity
{
    /// <summary>Prioritizes deployed heroes by quality, star and level, offering stock before production.</summary>
    /// <param name="saved">Village at refresh.</param>
    /// <param name="heroes">Owned roster.</param>
    /// <param name="stock">Stock of the active shop.</param>
    /// <param name="recipes">Available formulas and held papers.</param>
    /// <param name="instance">Recommended instance, or zero.</param>
    /// <param name="recipeId">Recommended definition.</param>
    /// <returns>Best eligible buyer or zero.</returns>
    public int Recommend(HomeVillageSave saved, HeroCollectionEntity heroes, BlacksmithEquipment[] stock,
        BlacksmithRecipe[] recipes, out long instance, out int recipeId)
    {
        instance = 0;
        recipeId = 0;
        var normal = recipes.Where(row => row.PaperID == 0).OrderByDescending(row => row.Tier)
            .ThenByDescending(row => row.Quality).ToArray();
        if (normal.Length == 0)
            return 0;

        var best = normal[0];
        var entry = XEntityManager.GetSingleton().QueryEntity<BattleEntryEntity>();
        var deployed = entry.CaptureDeployment(saved, heroes).slots.Select(slot => slot.ownedHeroId)
            .Where(id => !HasPurchase(id)).OrderByDescending(id => Excel.heroGrowthConfig[id].Quality)
            .ThenByDescending(id => HeroEntity.ReadStar(saved, id))
            .ThenByDescending(id => HeroEntity.ReadLevel(saved, id));
        int recipient = 0;
        foreach (int id in deployed)
        {
            var owners = saved.blacksmith.Owners(best.Slot);
            owners.TryGetValue(id, out var item);
            var equipped = item == null ? null : Excel.blacksmithRecipeConfig[item.recipeId];
            if (item != null && (item.locked || !Better(best)))
                continue;

            int trade = Excel.blacksmithHeroConfig[id].Trade;
            var pick = stock.Where(piece => !orders.Any(order => order.equipmentId == piece.id))
                .Select(piece => new { item = piece, recipe = Excel.blacksmithRecipeConfig[piece.recipeId] })
                .Where(pair => Fits(pair.recipe) && Better(pair.recipe))
                .OrderByDescending(pair => pair.recipe.Tier)
                .ThenByDescending(pair => pair.recipe.Quality).FirstOrDefault();
            if (pick != null)
            {
                instance = pick.item.id;
                recipeId = pick.recipe.ID;

                return id;
            }

            if (recipient == 0)
            {
                var plan = normal.LastOrDefault(row => Fits(row)
                    && row.Tier == best.Tier && row.Quality == best.Quality);
                if (plan != null)
                {
                    recipeId = plan.ID;
                    recipient = id;
                }
            }

            bool Fits(BlacksmithRecipe row)
            {
                return row.Trade == (int)BlacksmithTrade.Common || row.Trade == trade;
            }

            bool Better(BlacksmithRecipe row)
            {
                return equipped == null || row.Tier > equipped.Tier
                    || row.Tier == equipped.Tier && row.Quality > equipped.Quality;
            }
        }

        return recipient;
    }

    /// <summary>Quotes only eligible shortfalls for the current batch.</summary>
    /// <param name="next">Current inventory snapshot.</param>
    /// <param name="price">Total diamonds required.</param>
    /// <returns>Missing quantities by material.</returns>
    public Dictionary<int, long> Quote(HomeVillageSave next, out long price)
    {
        var missing = new Dictionary<int, long>();
        price = 0;
        if (selectedRecipe == 0 || !CanProduce(next, Excel.blacksmithRecipeConfig[selectedRecipe])
            || Stock(next) + quantity > Excel.blacksmithSettingConfig[60002].MaximumItemCount)
            return missing;

        foreach (var row in Excel.blacksmithCostConfig.Values.Where(cost => cost.RecipeID == selectedRecipe))
        {
            int unit = Excel.blacksmithMaterialConfig[row.ItemID].BuyoutPrice;
            next.items.TryGetValue(row.ItemID, out long owned);
            long shortage = (long)row.Amount * quantity - owned;
            if (unit > 0 && shortage > 0)
            {
                missing.Add(row.ItemID, shortage);
                price = checked(price + shortage * unit);
            }
        }

        return missing;
    }

    /// <summary>Returns expired listings without capacity checks or seller payment.</summary>
    /// <param name="save">Candidate ownership.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Whether any listing expired.</returns>
    internal static bool Expire(BlacksmithSave save, long now)
    {
        var expired = save.listings.Where(row => row.expires <= now).ToArray();
        foreach (var row in expired)
        {
            save.listings.Remove(row);
            save.shelf.Add(row.item);
        }

        return expired.Length != 0;
    }

    /// <summary>Revalidates one confirmed operation before the village commits.</summary>
    /// <param name="next">Detached aggregate.</param>
    /// <param name="request">Exact confirmation.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Zero for success or a localized rejection.</returns>
    internal int Change(HomeVillageSave next, ReqEquipmentOperation request, long now)
    {
        var save = next.blacksmith;
        var setting = Excel.blacksmithSettingConfig[60002];
        if (request.action == BlacksmithAction.Supply)
        {
            var quote = Quote(next, out long price);
            if (request.recipeId != selectedRecipe || request.quantity != quantity || request.price != price
                || quote.Count == 0 || request.materials == null || quote.Count != request.materials.Count
                || quote.Any(pair => !request.materials.TryGetValue(pair.Key, out long value) || value != pair.Value))
                return Excel.TEXT_BLACKSMITH_NO_SELECTION;
            if (!next.items.TryGetValue(setting.DiamondID, out long diamonds) || diamonds < price)
                return Excel.TEXT_BLACKSMITH_NO_MATERIAL;

            next.items[setting.DiamondID] -= price;
            foreach (var pair in quote)
            {
                next.items.TryGetValue(pair.Key, out long owned);
                next.items[pair.Key] = checked(owned + pair.Value);
            }

            return 0;
        }

        var ids = request.ids;
        if (ids.Length == 0 || ids.Distinct().Count() != ids.Length
            || ids.Length != 1 && request.action != BlacksmithAction.Dismantle)
            return Excel.TEXT_BLACKSMITH_NO_SELECTION;
        if (orders.Any(order => ids.Contains(order.equipmentId) || ids.Contains(order.replacedId)))
            return Excel.TEXT_BLACKSMITH_BUSY;

        if (request.action == BlacksmithAction.Buyback)
        {
            var listing = save.listings.SingleOrDefault(row => row.item.id == ids[0]);
            if (listing == null || listing.expires <= now || listing.expires != request.expires
                || listing.price != request.price
                || listing.seller != next.heroId && !next.recruit.heroes.Contains(listing.seller))
                return Excel.TEXT_BLACKSMITH_NO_STOCK;
            if (!next.items.TryGetValue(setting.RepairCurrencyID, out long gold) || gold < listing.price)
                return Excel.TEXT_BLACKSMITH_NO_GOLD;

            next.items[setting.RepairCurrencyID] -= listing.price;
            long balance = checked(HomeVillageEntity.ReadHeroGold(next, listing.seller) + listing.price);
            if (listing.seller == next.heroId)
                next.heroGold = balance;
            else
                next.heroGoldById[listing.seller] = balance;

            save.listings.Remove(listing);
            save.shelf.Add(listing.item);

            return 0;
        }

        var stock = save.shelf.Where(piece => ids.Contains(piece.id)
            && Excel.blacksmithRecipeConfig[piece.recipeId].BuildingID == buildingId).ToArray();
        if (request.action == BlacksmithAction.Dismantle)
        {
            if (stock.Length != ids.Length || stock.Any(piece => piece.locked))
                return Excel.TEXT_BLACKSMITH_NO_STOCK;

            foreach (var piece in stock)
            {
                var recipe = Excel.blacksmithRecipeConfig[piece.recipeId];
                var current = Excel.blacksmithEnhanceConfig[piece.recipeId * 100 + piece.level];
                Refund(next, recipe.ReturnItems, recipe.ReturnAmounts);
                Refund(next, current.ReturnItems, current.ReturnAmounts);
                save.shelf.Remove(piece);
            }

            return 0;
        }

        var worn = save.equipped.Values.Concat(save.armor.Values).Concat(save.rings.Values);
        var item = stock.SingleOrDefault() ?? worn.SingleOrDefault(piece => piece.id == ids[0]);
        if (item == null)
            return Excel.TEXT_BLACKSMITH_NO_STOCK;
        if (request.action == BlacksmithAction.Lock && item.locked == request.locked)
        {
            item.locked = !item.locked;

            return 0;
        }

        if (request.action != BlacksmithAction.Enhance || stock.Length != 0 || item.level != request.level)
            return Excel.TEXT_BLACKSMITH_NO_SELECTION;

        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        if (!explore.IsAreaUnlocked(next, setting.EnhanceMapID))
            return Excel.TEXT_BLACKSMITH_LOCKED;

        int key = item.recipeId * 100 + item.level;
        var definition = Excel.blacksmithRecipeConfig[item.recipeId];
        if (definition.UpgradeLib.Count == 0 || !Excel.blacksmithEnhanceConfig.TryGetValue(key + 1, out var following)
            || following.RecipeID != item.recipeId || following.Level != item.level + 1)
            return Excel.TEXT_EQUIPMENT_MAX_LEVEL;

        var row = Excel.blacksmithEnhanceConfig[key];
        for (int i = 0; i < row.NeedItems.Count; i++)
            if (!next.items.TryGetValue(row.NeedItems[i], out long owned) || owned < row.NeedAmounts[i])
                return Excel.TEXT_BLACKSMITH_NO_MATERIAL;

        for (int i = 0; i < row.NeedItems.Count; i++)
            next.items[row.NeedItems[i]] -= row.NeedAmounts[i];

        for (int i = 0; i < item.affixes.Count; i++)
        {
            var current = Excel.blacksmithAffixPackConfig[item.affixes[i]];
            var grades = Excel.blacksmithAffixPackConfig.Values.Where(grade => grade.Pack == current.Pack)
                .OrderBy(grade => grade.ID).GroupBy(grade => grade.UpgradeNeed)
                .OrderBy(group => group.Key).Select(group => group.First()).ToArray();
            int index = Array.FindIndex(grades, grade => grade.UpgradeNeed == current.UpgradeNeed)
                + 1 + Draw(save, setting.GradeWeights);
            item.affixes[i] = grades[Math.Min(index, grades.Length - 1)].ID;
        }

        item.level = following.Level;
        for (int i = 0; i < definition.UpgradeLevels.Count; i++)
            if (definition.UpgradeLevels[i] == item.level)
                item.affixes.Add(Roll(save, definition.UpgradeLib[i]));

        next.ObserveSide(ETaskConditionType.EquipmentEnhancementCount);

        return 0;
    }

    /// <summary>Counts stock that consumes capacity at this shop.</summary>
    /// <param name="next">Detached village.</param>
    /// <returns>Shelf count including reserved items.</returns>
    internal int Stock(HomeVillageSave next)
    {
        return next.blacksmith.shelf.Count(item =>
            Excel.blacksmithRecipeConfig[item.recipeId].BuildingID == buildingId);
    }

    /// <summary>Checks a live building and batch before quoting or spending.</summary>
    /// <param name="next">Village with actual paper holdings.</param>
    /// <param name="recipe">Selected definition.</param>
    /// <returns>Whether this order is available.</returns>
    private bool CanProduce(HomeVillageSave next, BlacksmithRecipe recipe)
    {
        if (recipe.BuildingID != buildingId || !next.buildings.TryGetValue(buildingId, out int level)
            || level <= 0 || quantity < 1 || quantity > Excel.blacksmithSettingConfig[60002].MaxQuantity)
            return false;

        if (recipe.PaperID == 0)
            return Excel.homeBuildingLevelConfig[buildingId * 1000 + level].NormalFormula.Contains(recipe.ID);

        return Excel.blacksmithShopConfig[buildingId].TierFormula.Contains(recipe.ID)
            && next.items.TryGetValue(recipe.PaperID, out long papers) && papers >= quantity;
    }

    /// <summary>Advances the same rejection-sampled generator used by recruitment on an independent stream.</summary>
    /// <param name="save">Uncommitted random state.</param>
    /// <param name="weights">Ordered source weights.</param>
    /// <returns>Zero-based winning row.</returns>
    private static int Draw(BlacksmithSave save, IList<int> weights)
    {
        uint total = checked((uint)weights.Sum());
        uint threshold = unchecked(0u - total) % total;
        uint state = save.randomState ?? BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
        do
        {
            state = unchecked(state * 1664525u + 1013904223u);
        }
        while (state < threshold);

        save.randomState = state;
        int value = (int)(state % total);
        for (int i = 0; i < weights.Count; i++)
        {
            value -= weights[i];
            if (value < 0)
                return i;
        }

        throw new InvalidOperationException("Invalid equipment weights.");
    }

    /// <summary>Draws a pack then a concrete grade for a single independent slot.</summary>
    /// <param name="save">Detached forge ledger.</param>
    /// <param name="lib">Configured library identity.</param>
    /// <returns>Concrete affix row identity.</returns>
    private static int Roll(BlacksmithSave save, int lib)
    {
        var choices = Excel.blacksmithAffixLibConfig.Values.Where(row => row.Lib == lib)
            .OrderBy(row => row.ID).ToArray();
        int pack = choices[Draw(save, choices.Select(row => row.Weight).ToArray())].PackID;
        var grades = Excel.blacksmithAffixPackConfig.Values.Where(row => row.Pack == pack)
            .OrderBy(row => row.ID).ToArray();

        return grades[Draw(save, grades.Select(row => row.Weight).ToArray())].ID;
    }

    /// <summary>Credits one configured disassembly component.</summary>
    /// <param name="next">Candidate village bag.</param>
    /// <param name="items">Item identities.</param>
    /// <param name="amounts">Parallel amounts.</param>
    private static void Refund(HomeVillageSave next, List<int> items, List<int> amounts)
    {
        for (int i = 0; i < items.Count; i++)
        {
            next.items.TryGetValue(items[i], out long owned);
            next.items[items[i]] = checked(owned + amounts[i]);
        }
    }
}
