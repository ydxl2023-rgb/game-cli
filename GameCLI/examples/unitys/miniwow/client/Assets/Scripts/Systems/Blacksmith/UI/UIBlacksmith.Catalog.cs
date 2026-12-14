using System.Linq;
using System.Collections.Generic;
using Oathx.Widget;
using Config;
using UnityEngine.UI;

/// <summary>Projects the active catalog, its item details and multi-selection.</summary>
public sealed partial class UIBlacksmith
{
    /// <summary>Original shared catalog viewport below its active toolbar.</summary>
    [UnityEngine.SerializeField]
    private UnityEngine.RectTransform catalogScroll;

    /// <summary>Full-width stock viewport using the same catalog bounds.</summary>
    [UnityEngine.SerializeField]
    private UnityEngine.RectTransform detailedScroll;

    /// <summary>Quality-controlled card title background.</summary>
    [UnityEngine.SerializeField]
    private Image detailHeading;

    /// <summary>Recovered quality colors in original order.</summary>
    [UnityEngine.SerializeField]
    private UnityEngine.Color[] qualityColors;

    /// <summary>Whether detailed stock rows are selected.</summary>
    private bool expanded;

    /// <summary>Equipment instance currently inspected.</summary>
    private long detailId;

    /// <summary>Original single-result deal target, excluded from shelf inspection.</summary>
    [UnityEngine.SerializeField]
    private TaskGuideTarget resultGuide;

    /// <summary>Current displayed lock state.</summary>
    private bool protectedItem;

    /// <summary>Current formula tier, zero for all.</summary>
    private int tier;

    /// <summary>Profession filter, negative for all.</summary>
    private int profession = -1;

    /// <summary>Selected original affix identity.</summary>
    private int attribute;

    /// <summary>Highest permanent formula tier of the current building.</summary>
    private int availableTier;

    /// <summary>Original six dropdown entries in tier order.</summary>
    [UnityEngine.SerializeField]
    private Button[] tierButtons;

    /// <summary>Disabled artwork of each unavailable tier.</summary>
    [UnityEngine.SerializeField]
    private Image[] tierLocks;

    /// <summary>Attribute options derived from real shelf items.</summary>
    private int[] attributes;

    /// <summary>Actual recommended owner.</summary>
    private int recommendedHero;

    /// <summary>Recommended saved item, or zero for crafting.</summary>
    private long recommendedItem;

    /// <summary>Recommended recipe when no better item is available.</summary>
    private int recommendedRecipe;

    /// <summary>Shows the original detail state for this instance.</summary>
    /// <param name="item">Saved shelf piece.</param>
    public void ShowDetail(BlacksmithEquipment item)
    {
        detailId = item.id;
        resultGuide.Select(finishedItems?.Length == 1 && finishedItems[0].id == item.id && forgeFinish.activeSelf);
        protectedItem = item.locked;
        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        detailHeading.color = qualityColors[recipe.Quality];
        vm.GearName = CommonText.Get(recipe.NameTextID) + (item.level > 0 ? " +" + item.level : string.Empty);
        vm.GearType = QualityType(recipe);
        vm.GearIcon = recipe.IconPath;
        vm.GearFrame = recipe.QualityFramePath;
        vm.GearStats = Stats(item);
        vm.GearAffixes = Affixes(item);
        vm.LockTitle = CommonText.Get(item.locked ? Excel.TEXT_GEAR_UNLOCK : Excel.TEXT_GEAR_LOCK);
        vm.BreakTitle = CommonText.Get(Excel.TEXT_GEAR_DISASSEMBLE);
        vm.DealTitle = CommonText.Get(Excel.TEXT_BLACKSMITH_SELL);
        vm.DetailPanel = true;
    }

    /// <summary>Reads original attributes at the requested level without generating a piece.</summary>
    /// <param name="recipeId">Equipment definition.</param>
    /// <param name="level">Current enhancement level, zero for previews.</param>
    /// <returns>Base stat lines.</returns>
    internal static string Stats(int recipeId, int level)
    {
        var row = Excel.blacksmithEnhanceConfig[recipeId * 100 + level];
        var values = new Dictionary<int, int> { [4100] = row.Attack, [4101] = row.Health, [4107] = row.Armor };

        return string.Join("\n", values.Where(pair => pair.Value != 0).Select(pair =>
            CommonText.Get(Excel.blacksmithAttributeConfig[pair.Key].NameTextID) + " +" + pair.Value));
    }

    /// <summary>Formats independent rolled slots in their original order.</summary>
    /// <param name="item">Equipment instance.</param>
    /// <returns>Localized affix rows.</returns>
    internal static string Affixes(BlacksmithEquipment item)
    {
        if (item.affixes.Count == 0)
            return CommonText.Get(Excel.TEXT_AUCTION_NO_AFFIX);

        return string.Join("\n", item.affixes.Select(id =>
        {
            var row = Excel.blacksmithAffixPackConfig[id];
            var kind = Excel.blacksmithAttributeConfig[row.AttributeID];

            return CommonText.Get(kind.NameTextID) + " +" + (kind.Percent == 0
                ? row.AttributeValue.ToString() : (row.AttributeValue / 100m).ToString("0.##") + "%");
        }));
    }

    /// <summary>Projects the current level without including previous level rows.</summary>
    /// <param name="item">Equipment instance.</param>
    /// <returns>Base stat lines.</returns>
    private static string Stats(BlacksmithEquipment item)
    {
        return Stats(item.recipeId, item.level);
    }

    /// <summary>Resets page-local selection on tab change or close.</summary>
    private void ReleaseCatalog()
    {
        ReleaseDeal();
        expanded = false;
        detailId = 0;
        tier = 0;
        vm.TierPopup = false;
        vm.PaperHelp = false;
        profession = -1;
        attribute = 0;
        vm.DetailPanel = false;
        vm.BatchPanel = false;
        vm.BatchItems?.Clear();
    }

    /// <summary>Tests the selected recipe filters.</summary>
    /// <param name="recipe">Available recipe.</param>
    /// <returns>Whether displayed.</returns>
    private bool MatchesRecipe(BlacksmithRecipe recipe)
    {
        return (tier == 0 || recipe.Tier == tier)
            && (profession == -1 || recipe.Trade == (int)BlacksmithTrade.Common || recipe.Trade == profession);
    }

    /// <summary>Projects only stock in this shop and selected affix.</summary>
    /// <param name="item">Stored equipment.</param>
    /// <returns>Whether the selected affix exists.</returns>
    private bool MatchesAttribute(BlacksmithEquipment item)
    {
        return attribute == 0 || item.affixes.Any(id => Excel.blacksmithAffixPackConfig[id].AttributeID == attribute);
    }

    /// <summary>Refreshes controls from one committed snapshot.</summary>
    /// <param name="forge">Shop selection.</param>
    /// <param name="village">Live village.</param>
    /// <param name="saved">Detached equipment ledger.</param>
    private void RefreshCatalog(BlacksmithEntity forge, HomeVillageEntity village, HomeVillageSave saved)
    {
        var stock = saved.blacksmith.shelf.Where(item =>
            Excel.blacksmithRecipeConfig[item.recipeId].BuildingID == forge.buildingId).ToArray();
        var recipes = forge.GetRecipes(village);
        int highest = recipes.Where(row => row.PaperID == 0).Select(row => row.Tier).DefaultIfEmpty().Max();
        if (tier == 0 || highest != availableTier)
            tier = highest;

        availableTier = highest;
        for (int index = 0; index < tierButtons.Length; index++)
        {
            tierButtons[index].interactable = index < highest;
            tierLocks[index].enabled = index >= highest;
        }
        attributes = stock.SelectMany(item => item.affixes).Select(id =>
            Excel.blacksmithAffixPackConfig[id].AttributeID).Distinct().OrderBy(id => id).ToArray();
        if (!attributes.Contains(attribute))
            attribute = 0;

        float inset = tab == 1 ? 165 : 94.5f;
        catalogScroll.offsetMax = new UnityEngine.Vector2(catalogScroll.offsetMax.x, -inset);
        catalogScroll.gameObject.SetActive(tab == 0 || tab == 1 && !expanded);
        detailedScroll.gameObject.SetActive(tab == 1 && expanded);
        vm.StockTools = tab == 1;
        vm.RecipeTools = tab == 0;
        vm.StockCount = string.Format(CommonText.Get(Excel.TEXT_GEAR_STORAGE),
            stock.Length, Excel.blacksmithSettingConfig[60002].MaximumItemCount);
        vm.StockModeName = CommonText.Get(expanded ? Excel.TEXT_GEAR_SIMPLE : Excel.TEXT_GEAR_DETAIL);
        vm.BatchName = CommonText.Get(Excel.TEXT_GEAR_DISASSEMBLE);
        vm.BatchTitle = CommonText.Get(Excel.TEXT_GEAR_BATCH);
        vm.TierName = tier == 0 ? CommonText.Get(Excel.TEXT_GEAR_ALL)
            : string.Format(CommonText.Get(Excel.TEXT_MARKET_TIER), tier * 10);
        vm.TradeName = profession == -1 ? Excel.blacksmithHeroConfig[forge.selectedHero].TradeIconPath
            : Excel.blacksmithHeroConfig.Values.First(row => row.Trade == profession).TradeIconPath;
        vm.AffixName = CommonText.Get(attribute == 0 ? Excel.TEXT_GEAR_ALL
            : Excel.blacksmithAttributeConfig[attribute].NameTextID);
        if (detailId != 0)
        {
            var detail = stock.SingleOrDefault(item => item.id == detailId);
            if (detail != null)
                ShowDetail(detail);
            else
                CloseDetail();
        }

        if (vm.BatchPanel)
        {
            var pending = forge.CapturePurchases().Select(order => order.equipmentId).ToArray();
            var selected = SelectedPieces();
            vm.BatchItems.Clear();
            foreach (var item in stock.Where(piece => !piece.locked && !pending.Contains(piece.id)))
            {
                var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
                vm.BatchItems.Add(new VMForgeStock {
                    identity = item.id,
                    PieceSelected = selected.Contains(item.id),
                    PieceIcon = recipe.IconPath,
                    PieceFrame = recipe.QualityFramePath,
                    PieceStats = Stats(item) + "\n" + Affixes(item)
                });
            }
        }

        recommendedHero = forge.Recommend(saved, village.heroes, stock, recipes,
            out recommendedItem, out recommendedRecipe);
        vm.RecommendVisible = recommendedHero != 0;
        if (recommendedHero != 0)
        {
            var hero = Excel.blacksmithHeroConfig[recommendedHero];
            vm.RecommendHead = hero.HeadIconPath;
            vm.RecommendName = CommonText.Get(hero.NameTextID);
            vm.RecommendText = CommonText.Get(Excel.TEXT_GEAR_RECOMMEND)
                + CommonText.Get(recommendedItem == 0 ? Excel.TEXT_BLACKSMITH_FORGE : Excel.TEXT_BLACKSMITH_SELL)
                + CommonText.Get(Excel.blacksmithRecipeConfig[recommendedRecipe].NameTextID);
        }
    }

    /// <summary>Projects an existing instance into a reusable detailed row.</summary>
    /// <param name="index">Visible row.</param>
    /// <param name="recipe">Source definition.</param>
    /// <param name="item">Actual stock.</param>
    /// <param name="busy">Current reservation.</param>
    private void SetDetailedRow(int index, BlacksmithRecipe recipe, BlacksmithEquipment item, bool busy)
    {
        var row = index < vm.DetailedItems.Count ? vm.DetailedItems[index] : new VMForgeShelf();
        row.identity = item.id;
        row.locked = item.locked;
        row.ShelfFrame = recipe.QualityFramePath;
        row.ShelfIcon = recipe.IconPath;
        row.ShelfPrice = recipe.Price.ToString();
        row.ShelfStats = busy ? CommonText.Get(Excel.TEXT_BLACKSMITH_BUSY) : Affixes(item);
        row.ShelfProtection = CommonText.Get(item.locked ? Excel.TEXT_GEAR_UNLOCK : Excel.TEXT_GEAR_LOCK);
        row.ShelfDismantle = CommonText.Get(Excel.TEXT_GEAR_DISASSEMBLE);
        if (index == vm.DetailedItems.Count)
            vm.DetailedItems.Add(row);
    }

    /// <summary>Reads the pending check marks from the bound list.</summary>
    /// <returns>Unique displayed stock identities.</returns>
    private long[] SelectedPieces()
    {
        var ids = new List<long>();
        foreach (VMForgeStock row in vm.BatchItems)
            if (row.PieceSelected)
                ids.Add(row.identity);

        return ids.ToArray();
    }

    /// <summary>Releases the current detail and any single-piece result.</summary>
    /// <returns>Whether closed.</returns>
    private bool CloseDetail()
    {
        detailId = 0;
        vm.DetailPanel = false;
        FinishSingleProduction();

        return true;
    }

    /// <summary>Switches the shared information page.</summary>
    /// <param name="visible">Requested visibility.</param>
    /// <returns>Whether handled.</returns>
    private bool SetHelp(bool visible)
    {
        vm.PaperHelp = visible;

        return true;
    }

    /// <summary>Expands or dismisses the original tier dropdown.</summary>
    /// <param name="visible">Requested dropdown visibility.</param>
    /// <returns>Whether handled.</returns>
    private bool SetTierPopup(bool visible)
    {
        vm.TierPopup = visible;

        return true;
    }

    /// <summary>Selects an available building tier and scrolls to the first paper.</summary>
    /// <param name="value">One-based tier.</param>
    /// <returns>Whether the filter was applied.</returns>
    private bool SelectTier(int value)
    {
        if (value < 1 || value > availableTier)
            return false;

        tier = value;
        vm.TierPopup = false;
        catalogScroll.GetComponent<ScrollRect>().verticalNormalizedPosition = 1;

        return Send(new ReqBlacksmithRefresh());
    }

    /// <summary>Binds current stable identities instead of list offsets.</summary>
    private void BindCatalog()
    {
        vm.DetailedItems = new VList<VMForgeShelf>();
        vm.BatchItems = new VList<VMForgeStock>();
        vm.DetailPanel = false;
        vm.BatchPanel = false;
        vm.DetailClose = button => CloseDetail();
        vm.DetailLock = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Lock, ids = new[] { detailId }, locked = protectedItem
        });
        vm.DetailBreak = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Dismantle, ids = new[] { detailId }
        });
        vm.DetailTrade = button =>
        {
            long id = detailId;
            CloseDetail();

            return Send(new ReqBlacksmithSelect { identity = id, shelf = true, trade = true });
        };
        vm.BatchOpen = button =>
        {
            vm.BatchPanel = true;

            return Send(new ReqBlacksmithRefresh());
        };
        vm.BatchClose = button =>
        {
            vm.BatchPanel = false;
            vm.BatchItems.Clear();

            return true;
        };
        vm.BatchConfirm = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Dismantle,
            ids = SelectedPieces()
        });
        vm.PaperTitle = CommonText.Get(Excel.TEXT_EQUIPMENT_FORGE_TITLE);
        vm.PaperExplanation = CommonText.Get(Excel.TEXT_EQUIPMENT_FORGE_INFO);
        vm.PaperInfo = button => SetHelp(true);
        vm.PaperInfoClose = button => SetHelp(false);
        vm.TierFilter = button => SetTierPopup(true);
        vm.TierDismiss = button => SetTierPopup(false);
        vm.TierChoice1 = button => SelectTier(1);
        vm.TierChoice2 = button => SelectTier(2);
        vm.TierChoice3 = button => SelectTier(3);
        vm.TierChoice4 = button => SelectTier(4);
        vm.TierChoice5 = button => SelectTier(5);
        vm.TierChoice6 = button => SelectTier(6);
        vm.TradeFilter = button =>
        {
            profession = profession == 4 ? -1 : profession + 1;

            return Send(new ReqBlacksmithRefresh());
        };
        vm.AffixFilter = button =>
        {
            attribute = attributes.FirstOrDefault(id => id > attribute);

            return Send(new ReqBlacksmithRefresh());
        };
        vm.StockMode = button =>
        {
            expanded = !expanded;

            return Send(new ReqBlacksmithRefresh());
        };
        vm.RecommendClick = button =>
        {
            long instance = recommendedItem;
            if (instance != 0)
                Send(new ReqBlacksmithSelectHero { heroId = recommendedHero });

            return Send(new ReqBlacksmithSelect {
                identity = instance != 0 ? instance : recommendedRecipe,
                shelf = instance != 0,
                trade = true
            });
        };
    }
}
