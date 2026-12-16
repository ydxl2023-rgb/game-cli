using System.Linq;
using Oathx.Widget;
using UnityEngine.UI;
using UnityEngine;
using System.Collections;

/// <summary>Requests the source of a displayed cost.</summary>
public sealed class ReqForgeMaterial : UIRequestEvent
{
    /// <summary>Follow the selected source.</summary>
    public bool jump
    { get; set; }

    /// <summary>Selected original jump.</summary>
    public int sourceIndex
    { get; set; }

    /// <summary>Actual material identity.</summary>
    public int itemId
    { get; set; }
}

/// <summary>Confirms exact equipment identities and displayed preconditions.</summary>
public sealed class ReqEquipmentOperation : UIRequestEvent
{
    /// <summary>Operation being confirmed.</summary>
    public BlacksmithAction action
    { get; set; }

    /// <summary>Exact instance identities.</summary>
    public long[] ids
    { get; set; } = System.Array.Empty<long>();

    /// <summary>Displayed enhancement level.</summary>
    public int level
    { get; set; }

    /// <summary>Displayed protection flag.</summary>
    public bool locked
    { get; set; }

    /// <summary>Quoted recipe.</summary>
    public int recipeId
    { get; set; }

    /// <summary>Quoted batch.</summary>
    public int quantity
    { get; set; }

    /// <summary>Confirmed total.</summary>
    public long price
    { get; set; }

    /// <summary>Confirmed deficits.</summary>
    public System.Collections.Generic.Dictionary<int, long> materials
    { get; set; }

    /// <summary>Listed deadline.</summary>
    public long expires
    { get; set; }
}

/// <summary>Requests closing all forge pages.</summary>
public sealed class ReqBlacksmithClose : UIRequestEvent { }

/// <summary>Requests current entity inputs for the selected presentation tab.</summary>
public sealed class ReqBlacksmithRefresh : UIRequestEvent { }

/// <summary>Requests selection of a recipe or saved equipment.</summary>
public sealed class ReqBlacksmithSelect : UIRequestEvent
{
    /// <summary>Open the buyer confirmation from detail.</summary>
    public bool trade
    { get; set; }


    /// <summary>Selected stable identity.</summary>
    public long identity
    { get; set; }

    /// <summary>Whether the selection belongs to the shelf.</summary>
    public bool shelf
    { get; set; }
}

/// <summary>Requests a forge business operation.</summary>
public sealed class ReqBlacksmithAction : UIRequestEvent
{
    /// <summary>Operation to validate and commit.</summary>
    public BlacksmithAction action
    { get; set; }
}

/// <summary>Requests changing the pending quantity.</summary>
public sealed class ReqBlacksmithQuantity : UIRequestEvent
{
    /// <summary>Requested step.</summary>
    public int delta
    { get; set; }
}

/// <summary>Cancels the confirmation without spending resources.</summary>
public sealed class ReqBlacksmithCancel : UIRequestEvent { }

/// <summary>Requests trading for a specific owned hero from the original buyer list.</summary>
public sealed class ReqBlacksmithSelectHero : UIRequestEvent
{
    /// <summary>Owned buyer identity.</summary>
    public int heroId
    { get; set; }
}

/// <summary>Requests a forge upgrade from the level actually displayed by this page.</summary>
public sealed class ReqBlacksmithUpgrade : UIRequestEvent
{
    /// <summary>Committed input level captured by the displayed original building panel.</summary>
    public int expectedLevel
    { get; set; }
}

/// <summary>Requests the original contextual guide for the displayed building's unmet prerequisite.</summary>
public sealed class ReqBlacksmithUpgradeGo : UIRequestEvent { }

/// <summary>Closes only the already committed forge upgrade result.</summary>
public sealed class ReqBlacksmithUpgradeClose : UIRequestEvent { }

/// <summary>Displays recipes, saved equipment and the recruited hero.</summary>
[Config("Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed partial class UIBlacksmith : UIWidget<VMBlacksmith>
{
    /// <summary>Original transient refusal bar, owned and cancelled with this actual page.</summary>
    [SerializeField]
    private GrowthFeedbackMotion feedbackMotion;

    /// <summary>Original affordability glow released with its page-owned render surface.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeGlow;

    /// <summary>Original successful-upgrade emitters released after completion or page closure.</summary>
    [SerializeField]
    private BuildingUpgradeEffect upgradeEffect;

    /// <summary>Selected presentation tab, independent of saved game data.</summary>
    private int tab;

    /// <summary>Page-owned post-commit forging presentation.</summary>
    private Coroutine production;

    /// <summary>Whether this page's displayed confirmation is waiting for its refusal or committed result.</summary>
    private bool upgradePending;

    /// <summary>Releases presentation independently of committed equipment.</summary>
    public override void Deactive()
    {
        buyerSnapshot = null;
        ReleaseProduction();
        ReleaseCatalog();
        upgradeGlow.gameObject.SetActive(false);
        upgradeEffect.gameObject.SetActive(false);

        base.Deactive();
    }

    /// <summary>Projects committed entity data into the selected page.</summary>
    /// <param name="forge">Recipe and transaction rules.</param>
    /// <param name="village">Committed inventory.</param>
    /// <param name="tasks">Current upgrade prerequisites.</param>
    /// <param name="gathering">Whether the actual battle assembly owns the deployed group.</param>
    /// <returns>Whether the current view accepted the projection.</returns>
    public bool Invalidate(BlacksmithEntity forge, HomeVillageEntity village, TaskCollectionEntity tasks,
        bool gathering = false)
    {
        if (!vm)
            return false;

        var saved = village.CaptureEquipmentView();
        var setting = Config.Excel.blacksmithSettingConfig[60002];
        vm.Gold = village.Count(setting.RepairCurrencyID).ToString();
        vm.displayedLevel = village.buildings.Level(forge.buildingId);
        vm.BuildingTitle = BuildingPresentation.Title(forge.buildingId, vm.displayedLevel);
        var status = village.GetBuildingUpgradeStatus(forge.buildingId, tasks, vm.displayedLevel);
        bool unavailable = status == BuildingUpgradeStatus.MissingConfiguration
            || status == BuildingUpgradeStatus.Unavailable;
        vm.RepairVisible = vm.displayedLevel == 0 && !unavailable;
        bool nextExists = status == BuildingUpgradeStatus.Ready || status == BuildingUpgradeStatus.InsufficientMaterials
            || status == BuildingUpgradeStatus.ConditionUnmet;
        vm.UpgradeVisible = unavailable || (!vm.RepairVisible && nextExists);
        vm.UpgradeAvailable = vm.UpgradeVisible && (status == BuildingUpgradeStatus.Ready
            || status == BuildingUpgradeStatus.InsufficientMaterials);
        vm.UpgradeRequirementVisible = unavailable
            || (vm.UpgradeVisible && status == BuildingUpgradeStatus.ConditionUnmet);
        vm.UpgradeRequirement = status == BuildingUpgradeStatus.MissingConfiguration
            ? CommonText.Get(Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING)
            : status == BuildingUpgradeStatus.Unavailable ? CommonText.Get(Config.Excel.TEXT_BUILDING_NOT_AVAILABLE)
            : BuildingPresentation.Requirements(village, tasks, forge.buildingId);
        vm.UpgradeCost = nextExists ? BuildingPresentation.Costs(village, forge.buildingId) : string.Empty;
        vm.RepairText = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_REPAIR), vm.UpgradeCost);
        upgradeGlow.gameObject.SetActive(vm.UpgradeAvailable && status == BuildingUpgradeStatus.Ready);
        vm.MaximumVisible = status == BuildingUpgradeStatus.MaximumLevel;

        vm.CatalogVisible = !vm.RepairVisible && tab != 2;
        vm.HeroVisible = !vm.RepairVisible && tab == 2;
        vm.Revenue = saved.blacksmith.Income(forge.buildingId).ToString();
        vm.CatalogTitle = CommonText.Get(tab == 0 ? Config.Excel.TEXT_BLACKSMITH_PAPER_LIST
            : Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LIST);
        RefreshCatalog(forge, village, saved);
        var entries = new VList<VMBlacksmithEntry>();
        int displayed = 0;
        var orders = forge.CapturePurchases();
        if (tab == 0)
        {
            foreach (var recipe in forge.GetRecipes(village).Where(MatchesRecipe))
            {
                var entry = CreateEntry(recipe, recipe.ID, false);
                entry.sourceIndex = entries.Count;
                if (recipe.PaperID != 0)
                    entry.Detail = ExploreNumberText.Format(village.Count(recipe.PaperID));

                entry.Suggested = recommendedItem == 0 && recommendedRecipe == recipe.ID;
                entries.Add(entry);
            }
        }
        else if (tab == 1)
        {
            foreach (var item in saved.blacksmith.shelf.OrderByDescending(piece =>
                         Config.Excel.blacksmithRecipeConfig[piece.recipeId].Tier)
                     .ThenByDescending(piece => Config.Excel.blacksmithRecipeConfig[piece.recipeId].Quality))
            {
                if (!MatchesAttribute(item)
                    || Config.Excel.blacksmithRecipeConfig[item.recipeId].BuildingID != forge.buildingId)
                    continue;

                var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];
                bool busy = orders.Any(order => order.equipmentId == item.id && !order.committed);
                if (expanded)
                {
                    SetDetailedRow(displayed++, recipe, item, busy);
                    continue;
                }

                var entry = CreateEntry(recipe, item.id, true);

                entry.ActionText = CommonText.Get(item.locked
                    ? Config.Excel.TEXT_GEAR_LOCK : Config.Excel.TEXT_GEAR_DETAIL);
                if (busy)
                    entry.ActionText = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_BUSY);

                entries.Add(entry);
            }
        }

        while (vm.DetailedItems.Count > displayed)
            vm.DetailedItems.RemoveAt(vm.DetailedItems.Count - 1);

        if (vm.Entries == null)
            vm.Entries = entries;
        else if (!SameEntries(entries))
        {
            vm.Entries.Clear();
            foreach (VMBlacksmithEntry entry in entries)
                vm.Entries.Add(entry);
        }
        else
            for (int index = 0; index < entries.Count; index++)
            {
                vm.Entries[index].ActionText = entries[index].ActionText;
                vm.Entries[index].Detail = entries[index].Detail;
                vm.Entries[index].Suggested = entries[index].Suggested;
            }

        buyerSnapshot = saved;
        buyerSlot = Config.Excel.blacksmithShopConfig[forge.buildingId].Slot;
        buyerId = forge.selectedHero;
        RefreshDeal(forge, saved);
        vm.GatheringNote = gathering;
        if (vm.HeroVisible || gathering)
            RefreshHeroes(forge, village, saved);

        return true;
    }

    /// <summary>Checks a pending confirmation against this page's current filtered catalog.</summary>
    /// <param name="recipeId">Original formula identity.</param>
    /// <returns>Whether the formula remains selectable.</returns>
    public bool DisplaysRecipe(int recipeId)
    {
        return vm && tab == 0 && vm.Entries != null
            && vm.Entries.Exists(row => !row.shelf && row.identity == recipeId);
    }

    /// <summary>Selects the buyer's equipment tab for the caller's subsequent Invalidate.</summary>
    public void ShowTradingShelf()
    {
        ShowDeal();
    }

    /// <summary>Shows a localized transaction result above the active tab for the original tip lifetime.</summary>
    /// <param name="textId">Configured feedback text.</param>
    public void ShowFeedback(int textId)
    {
        vm.TransientFeedback = CommonText.Get(textId);
        feedbackMotion.Play();
    }

    /// <summary>Shows only a rejected building upgrade through the original transient TipsBar.</summary>
    /// <param name="status">Current entity-owned refusal.</param>
    /// <returns>Whether the actual page displayed its current rejection.</returns>
    public bool ShowUpgradeRejected(BuildingUpgradeStatus status = BuildingUpgradeStatus.StaleLevel)
    {
        if (!vm)
            return false;

        ShowFeedback(BuildingPresentation.Rejection(status));

        return true;
    }

    /// <summary>Plays only the actual original successful-upgrade particle hierarchy.</summary>
    public void PlayUpgrade()
    {
        upgradeEffect.Play();
    }

    /// <summary>Releases the displayed confirmation after refusal or closing its committed result.</summary>
    public void CompleteUpgrade()
    {
        upgradePending = false;
    }

    /// <summary>Binds page intentions.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
        BindProduction();
        BindCatalog();
        BindDeal();
        vm.CloseClick = Send<ReqBlacksmithClose>;
        vm.RepairClick = OnRepairClick;
        vm.RecipesClick = OnRecipesClick;
        vm.ShelfClick = OnShelfClick;
        vm.HeroClick = OnHeroClick;
        vm.CollectClick = OnCollectClick;
        vm.UpgradeClick = OnUpgradeClick;
        vm.UpgradeGo = Send<ReqBlacksmithUpgradeGo>;

        return true;
    }

    /// <summary>Refreshes world-ready buyers while retaining accepted counter actions and current confirmations.</summary>
    /// <param name="forge">Actual accepted purchases and current uncommitted selection.</param>
    /// <param name="village">Committed ownership and personal currency.</param>
    /// <param name="saved">Page-local inventory snapshot.</param>
    private void RefreshHeroes(BlacksmithEntity forge, HomeVillageEntity village, HomeVillageSave saved)
    {
        if (vm.Heroes == null)
            vm.Heroes = new VList<VMBlacksmithHero>();

        if (vm.GatheringNote)
        {
            vm.Heroes.Clear();

            return;
        }

        var pending = forge.CapturePurchases();
        var trades = saved.blacksmith.shelf.Where(piece => !pending.Any(order => order.equipmentId == piece.id))
            .Select(piece => Config.Excel.blacksmithRecipeConfig[piece.recipeId])
            .Where(recipe => recipe.BuildingID == forge.buildingId).Select(recipe => recipe.Trade).Distinct().ToArray();
        var best = village.buildings.GetNormalFormula(forge.buildingId)
            .Select(key => Config.Excel.blacksmithRecipeConfig[key])
            .OrderByDescending(recipe => recipe.Tier).ThenByDescending(recipe => recipe.Quality).FirstOrDefault();
        int slot = Config.Excel.blacksmithShopConfig[forge.buildingId].Slot;
        var equipped = saved.blacksmith.Owners(slot);
        var ids = BattleDeploymentEntity.Capture(saved, village.heroes).slots.Select(entry => entry.ownedHeroId)
            .Where(HeroResources.WorldReady).Concat(pending.Select(order => order.heroId)).Distinct()
            .Where(village.heroes.Contains).OrderBy(State).ThenBy(Satisfied)
            .ThenByDescending(key => Config.Excel.heroGrowthConfig[key].Quality).ToArray();
        for (int index = 0; index < ids.Length; index++)
        {
            int id = ids[index];
            var definition = Config.Excel.blacksmithHeroConfig[id];
            var row = index < vm.Heroes.Count ? vm.Heroes[index] : new VMBlacksmithHero();
            row.sourceIndex = index;
            row.heroId = id;
            row.Head = definition.HeadIconPath;
            row.HeadFrame = definition.HeadFramePath;
            row.TradeIcon = definition.TradeIconPath;
            row.EmptyWeapon = slot == 1 ? definition.EmptyWeaponPath : emptySlots[slot];
            row.NameText = CommonText.Get(definition.NameTextID);
            row.Power = string.Format(CommonText.Get(Config.Excel.TEXT_FORGE_DEAL_POWER),
                ExploreNumberText.Format(BlacksmithEntity.CaptureAttributes(saved, id).power));
            var owned = village.heroes.Find(id);
            row.Level = owned.level.ToString();
            int stars = (owned.star - 1) % 3 + 1;
            row.FirstStarVisible = stars >= 1;
            row.SecondStarVisible = stars >= 2;
            row.ThirdStarVisible = stars >= 3;
            row.HeroGold = string.Format(CommonText.Get(Config.Excel.TEXT_FORGE_DEAL_GOLD),
                ExploreNumberText.Format(village.ReadHeroGold(id)));
            int state = State(id);
            row.CanDeal = state == 0;
            row.DealState = state == 0 ? string.Empty : CommonText.Get(state == 1
                ? Config.Excel.TEXT_FORGE_DEAL_PICKUP : Config.Excel.TEXT_FORGE_DEAL_RESTOCK);
            row.EquipmentVisible = equipped.TryGetValue(id, out var item);
            row.EmptyWeaponVisible = !row.EquipmentVisible;
            if (item != null)
            {
                var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];
                row.Equipment = recipe.IconPath;
                row.EquipmentFrame = recipe.QualityFramePath;
                row.EquipmentTier = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LEVEL),
                    recipe.Tier * 10);
                row.EquipmentSatisfied = Satisfied(id);
                row.EquipmentBelow = !row.EquipmentSatisfied;
                row.WornEnhanced = item.level > 0;
                row.WornStrength = "+" + item.level;
                row.WornStarOne = recipe.Stars > 0;
                row.WornStarTwo = recipe.Stars > 1;
                row.WornStarThree = recipe.Stars > 2;
            }

            if (index == vm.Heroes.Count)
            {
                row.WornInspect = button => InspectWorn(row.heroId);
                vm.Heroes.Add(row);
            }
        }

        while (vm.Heroes.Count > ids.Length)
            vm.Heroes.RemoveAt(vm.Heroes.Count - 1);

        int State(int id)
        {
            if (pending.Any(order => order.heroId == id))
                return 1;

            return trades.Contains((int)BlacksmithTrade.Common)
                || trades.Contains(Config.Excel.blacksmithHeroConfig[id].Trade) ? 0 : 2;
        }

        bool Satisfied(int id)
        {
            if (!equipped.TryGetValue(id, out var item))
                return false;

            var recipe = Config.Excel.blacksmithRecipeConfig[item.recipeId];

            return best == null || recipe.Tier > best.Tier
                || recipe.Tier == best.Tier && recipe.Quality >= best.Quality;
        }
    }

    /// <summary>Preserves existing rows when their stable identities have not changed.</summary>
    /// <param name="entries">Requested presentation rows.</param>
    /// <returns>Whether current row identities match.</returns>
    private bool SameEntries(VList<VMBlacksmithEntry> entries)
    {
        if (vm.Entries.Count != entries.Count)
            return false;

        for (int i = 0; i < entries.Count; i++)
        {
            if (vm.Entries[i].identity != entries[i].identity || vm.Entries[i].shelf != entries[i].shelf)
                return false;
        }

        return true;
    }

    /// <summary>Builds one display row.</summary>
    /// <param name="recipe">Original recipe.</param>
    /// <param name="id">Row identity.</param>
    /// <param name="shelf">Whether the row is a saved weapon.</param>
    /// <returns>Display-only row.</returns>
    private VMBlacksmithEntry CreateEntry(Config.BlacksmithRecipe recipe, long id, bool shelf)
    {
        var entry = new VMBlacksmithEntry {
            identity = id,
            shelf = shelf,
            Title = CommonText.Get(recipe.NameTextID),
            Icon = !shelf && recipe.PaperID != 0 ? recipe.PaperIconPath : recipe.IconPath,
            ItemFrame = recipe.QualityFramePath,
            Detail = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_PRICE), recipe.Price),
            ActionText = CommonText.Get(shelf ? Config.Excel.TEXT_BLACKSMITH_SELL : Config.Excel.TEXT_BLACKSMITH_FORGE)
        };

        return entry;
    }

    /// <summary>Selects the display tab and requests its current entity inputs.</summary>
    /// <param name="value">Presentation tab index.</param>
    /// <returns>Whether the refresh intention was sent.</returns>
    private bool SelectTab(int value)
    {
        ReleaseCatalog();
        tab = value;

        return Send(new ReqBlacksmithRefresh());
    }

    /// <summary>Requests construction.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether sent.</returns>
    private bool OnRepairClick(Button button)
    {
        if (!vm)
            return false;

        if (upgradePending)
            return false;

        upgradePending = true;

        return Send(new ReqBlacksmithUpgrade { expectedLevel = vm.displayedLevel });
    }

    /// <summary>Shows recipe rows.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether selected.</returns>
    private bool OnRecipesClick(Button button)
    {
        return SelectTab(0);
    }

    /// <summary>Shows saved equipment.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether selected.</returns>
    private bool OnShelfClick(Button button)
    {
        return SelectTab(1);
    }

    /// <summary>Shows the recruited hero.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether selected.</returns>
    private bool OnHeroClick(Button button)
    {
        return SelectTab(2);
    }

    /// <summary>Requests the displayed upgrade without spending in the view.</summary>
    /// <param name="button">Original upgrade control.</param>
    /// <returns>Whether this fresh intention was dispatched.</returns>
    private bool OnUpgradeClick(Button button)
    {
        if (!vm)
            return false;

        if (upgradePending)
            return false;

        upgradePending = true;

        return Send(new ReqBlacksmithUpgrade { expectedLevel = vm.displayedLevel });
    }

    /// <summary>Requests collection of earned income.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether sent.</returns>
    private bool OnCollectClick(Button button)
    {
        return Send(new ReqBlacksmithAction { action = BlacksmithAction.Collect });
    }
}

