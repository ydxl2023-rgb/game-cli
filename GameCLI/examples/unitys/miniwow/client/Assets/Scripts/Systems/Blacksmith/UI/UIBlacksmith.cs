using System.Linq;
using Oathx.Widget;
using UnityEngine.UI;
using UnityEngine;
using System.Collections;

/// <summary>Requests closing all forge pages.</summary>
public sealed class ReqBlacksmithClose : UIRequestEvent { }

/// <summary>Requests selection of a recipe or saved equipment.</summary>
public sealed class ReqBlacksmithSelect : UIRequestEvent
{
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
public sealed class UIBlacksmith : UIWidget<VMBlacksmith>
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

    /// <summary>Releases presentation independently of committed equipment.</summary>
    public override void Deactive()
    {
        if (production != null)
            StopCoroutine(production);

        production = null;
        upgradeGlow.gameObject.SetActive(false);
        upgradeEffect.gameObject.SetActive(false);

        base.Deactive();
    }

    /// <summary>Projects committed entity data into the selected page.</summary>
    /// <param name="forge">Recipe and transaction rules.</param>
    /// <param name="village">Committed inventory.</param>
    /// <returns>Whether the current view accepted the projection.</returns>
    public bool Invalidate(BlacksmithEntity forge, HomeVillageEntity village)
    {
        if (!vm)
            return false;

        var saved = village.Snapshot();
        var setting = Config.Excel.blacksmithSettingConfig[60002];
        vm.Gold = village.Count(setting.RepairCurrencyID).ToString();
        vm.RepairText = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_REPAIR), setting.RepairCost);
        vm.displayedLevel = village.buildings.Level(setting.ID);
        vm.BuildingTitle = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_LEVEL), vm.displayedLevel);
        vm.RepairVisible = vm.displayedLevel == 0;
        var tasks = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        var requirement = village.GetBuildingUpgradeRequirement(setting.ID, tasks);
        int nextLevelId = setting.ID * 1000 + vm.displayedLevel + 1;
        bool nextExists = Config.Excel.homeBuildingLevelConfig.ContainsKey(nextLevelId);
        vm.UpgradeVisible = !vm.RepairVisible && nextExists;
        vm.UpgradeAvailable = vm.UpgradeVisible && requirement == null;
        vm.UpgradeRequirementVisible = vm.UpgradeVisible && requirement != null;
        vm.UpgradeRequirement = string.Empty;
        var costs = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == nextLevelId)
            .OrderBy(row => row.ID).ToArray();
        bool enough = costs.All(row => village.Count(row.ItemID) >= row.Amount);
        upgradeGlow.gameObject.SetActive(vm.UpgradeAvailable && enough);
        string cost = string.Join(" / ", costs.Select(row => row.Amount.ToString()));
        vm.UpgradeCost = enough ? "<color=#FFF5E4>" + cost + "</color>"
            : "<color=#FD2B2B>" + cost + "</color>";
        if (requirement != null)
        {
            switch ((HomeBuildingConditionType)requirement.Type)
            {
                case HomeBuildingConditionType.PassedBoss:
                    var battle = Config.Excel.battleEntryConfig[requirement.Value];
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_BOSS_REQUIREMENT),
                        CommonText.Get(battle.TitleTextID), CommonText.Get(battle.NameTextID));
                    break;
                case HomeBuildingConditionType.GuildLevel:
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_REQUIREMENT),
                        CommonText.Get(Config.Excel.homeSettlementConfig[requirement.Value].NameTextID));
                    break;
                case HomeBuildingConditionType.ChapterTask:
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT),
                        Config.Excel.taskConfig[requirement.Value].Name);
                    break;
            }
        }
        vm.CatalogVisible = !vm.RepairVisible && tab != 2;
        vm.HeroVisible = !vm.RepairVisible && tab == 2;
        vm.Revenue = saved.blacksmith.revenue.ToString();
        vm.CatalogTitle = CommonText.Get(tab == 0 ? Config.Excel.TEXT_BLACKSMITH_PAPER_LIST
            : Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LIST);
        var entries = new VList<VMBlacksmithEntry>();
        if (tab == 0)
        {
            foreach (var recipe in forge.GetRecipes(village))
                entries.Add(CreateEntry(recipe, recipe.ID, false));
        }
        else if (tab == 1)
        {
            foreach (var item in saved.blacksmith.shelf)
            {
                var entry = CreateEntry(Config.Excel.blacksmithRecipeConfig[item.recipeId], item.id, true);
                if (forge.CapturePurchases().Any(order => order.equipmentId == item.id && !order.committed))
                    entry.ActionText = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_BUSY);

                entries.Add(entry);
            }
        }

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
                vm.Entries[index].ActionText = entries[index].ActionText;

        RefreshHeroes(village);

        return true;
    }

    /// <summary>Shows the current buyer's equipment choices after a real list selection.</summary>
    public void ShowTradingShelf()
    {
        SelectTab(1);
    }

    /// <summary>Displays a localized transaction result.</summary>
    /// <param name="textId">Configured feedback text.</param>
    public void ShowFeedback(int textId)
    {
        if (production != null)
            StopCoroutine(production);

        production = null;
        vm.Feedback = CommonText.Get(textId);
    }

    /// <summary>Shows only a rejected building upgrade through the original transient TipsBar.</summary>
    /// <returns>Whether the actual page displayed its current rejection.</returns>
    public bool ShowUpgradeRejected()
    {
        if (!vm)
            return false;

        vm.TransientFeedback = CommonText.Get(Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED);
        feedbackMotion.Play();

        return true;
    }

    /// <summary>Plays only the actual original successful-upgrade particle hierarchy.</summary>
    public void PlayUpgrade()
    {
        upgradeEffect.Play();
    }

    /// <summary>Plays the recovered one-second post-commit forge duration.</summary>
    public void PlayProduction()
    {
        if (production != null)
            StopCoroutine(production);

        production = StartCoroutine(AnimateProduction());
    }

    /// <summary>Binds page intentions.</summary>
    /// <returns>Whether binding succeeded.</returns>
    protected override bool Bind()
    {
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

    /// <summary>Refreshes existing buyer rows without duplicating list subscriptions.</summary>
    /// <param name="village">Committed ownership and personal currency.</param>
    private void RefreshHeroes(HomeVillageEntity village)
    {
        if (vm.Heroes == null)
            vm.Heroes = new VList<VMBlacksmithHero>();

        int[] ids = village.heroes.GetHeroIds();
        var equipped = village.Snapshot().blacksmith.equipped;
        for (int index = 0; index < ids.Length; index++)
        {
            int id = ids[index];
            var definition = Config.Excel.blacksmithHeroConfig[id];
            var row = index < vm.Heroes.Count ? vm.Heroes[index] : new VMBlacksmithHero();
            row.heroId = id;
            row.Head = definition.HeadIconPath;
            row.HeadFrame = definition.HeadFramePath;
            row.TradeIcon = definition.TradeIconPath;
            row.EmptyWeapon = definition.EmptyWeaponPath;
            row.NameText = CommonText.Get(definition.NameTextID);
            row.Power = Config.Excel.fightModelConfig.TryGetValue(id, out var model) && model.Power > 0
                ? model.Power.ToString() : "";
            row.Level = definition.BaseLevel.ToString();
            var owned = village.heroes.Find(id);
            row.FirstStarVisible = owned.initialStar >= 1;
            row.SecondStarVisible = owned.initialStar >= 2;
            row.ThirdStarVisible = owned.initialStar >= 3;
            row.HeroGold = village.ReadHeroGold(id).ToString();
            row.EquipmentVisible = equipped.TryGetValue(id, out var item);
            row.EmptyWeaponVisible = !row.EquipmentVisible;
            if (item != null)
            {
                row.Equipment = Config.Excel.blacksmithRecipeConfig[item.recipeId].IconPath;
                row.EquipmentFrame = Config.Excel.blacksmithRecipeConfig[item.recipeId].QualityFramePath;
                row.EquipmentTier = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LEVEL),
                    Config.Excel.blacksmithRecipeConfig[item.recipeId].Tier * 10);
            }

            if (index == vm.Heroes.Count)
                vm.Heroes.Add(row);
        }

        while (vm.Heroes.Count > ids.Length)
            vm.Heroes.RemoveAt(vm.Heroes.Count - 1);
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

    /// <summary>Shows the original forging duration without delaying the durable transaction.</summary>
    /// <returns>The page-owned presentation.</returns>
    private IEnumerator AnimateProduction()
    {
        vm.Feedback = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_FORGING);

        yield return new WaitForSecondsRealtime(Config.Excel.blacksmithSettingConfig[60002].ForgeSeconds);

        vm.Feedback = CommonText.Get(Config.Excel.TEXT_BLACKSMITH_SUCCESS);
        production = null;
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
            Icon = recipe.IconPath,
            ItemFrame = recipe.QualityFramePath,
            Detail = string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_PRICE), recipe.Price),
            ActionText = CommonText.Get(shelf ? Config.Excel.TEXT_BLACKSMITH_SELL : Config.Excel.TEXT_BLACKSMITH_FORGE)
        };

        return entry;
    }

    /// <summary>Refreshes the chosen display tab from authoritative entities.</summary>
    /// <param name="value">Presentation tab index.</param>
    /// <returns>Whether the display was refreshed.</returns>
    private bool SelectTab(int value)
    {
        tab = value;
        var forge = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
        var home = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        Invalidate(forge, home.village);

        return true;
    }

    /// <summary>Requests construction.</summary>
    /// <param name="button">Clicked control.</param>
    /// <returns>Whether sent.</returns>
    private bool OnRepairClick(Button button)
    {
        return Send(new ReqBlacksmithAction { action = BlacksmithAction.Repair });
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

