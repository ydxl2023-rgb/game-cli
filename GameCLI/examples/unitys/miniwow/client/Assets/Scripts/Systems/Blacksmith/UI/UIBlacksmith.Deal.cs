using System.Linq;
using Config;
using Oathx.Widget;
using UnityEngine;

/// <summary>Hero-specific replacement list with the original stock and profession filters.</summary>
public sealed partial class UIBlacksmith
{
    /// <summary>Read-only detail popup for stock comparisons and worn equipment.</summary>
    [SerializeField]
    private UIForgePreview equipmentPreview;

    /// <summary>Original empty armor and ring art, indexed by source slot.</summary>
    [SerializeField]
    private string[] emptySlots;

    /// <summary>Latest detached display snapshot shared by the fixed row listeners.</summary>
    private HomeVillageSave buyerSnapshot;

    /// <summary>Active shop equipment slot.</summary>
    private int buyerSlot;

    /// <summary>Hero currently selected for a stock comparison.</summary>
    private int buyerId;

    /// <summary>Source-sized popup within the full-screen buyer layer.</summary>
    [SerializeField]
    private RectTransform dealPanel;

    /// <summary>Original evaluation artwork by UpgradeNeed.</summary>
    [SerializeField]
    private string[] dealGrades;

    /// <summary>Current equipment header with the original quality tint.</summary>
    [SerializeField]
    private UnityEngine.UI.Image dealHeading;

    /// <summary>Selected total attribute type, zero for all stock.</summary>
    private int dealType;

    /// <summary>Reservation submitted through this buyer page.</summary>
    private long dealRequest;

    /// <summary>Suppresses the second title and close button while the confirmation covers this list.</summary>
    /// <param name="covered">Whether the sale confirmation is displayed.</param>
    public void SetDealCovered(bool covered)
    {
        dealPanel.gameObject.SetActive(!covered);
    }

    /// <summary>Resolves original quality and equipment type names for all detail modes.</summary>
    /// <param name="recipe">Equipment definition.</param>
    /// <returns>Localized quality and slot.</returns>
    internal static string QualityType(BlacksmithRecipe recipe)
    {
        int[] names = { Excel.TEXT_GEAR_QUALITY1, Excel.TEXT_GEAR_QUALITY2, Excel.TEXT_GEAR_QUALITY3,
            Excel.TEXT_GEAR_QUALITY4, Excel.TEXT_GEAR_QUALITY5 };

        return CommonText.Get(names[recipe.Quality]) + "." + CommonText.Get(recipe.Slot == 0 ? Excel.TEXT_GEAR_ARMOR
            : recipe.Slot == 1 ? Excel.TEXT_GEAR_WEAPON : Excel.TEXT_GEAR_RING);
    }

    /// <summary>Binds the original page controls once.</summary>
    private void BindDeal()
    {
        vm.PreviewGroup = new VList<VMForgePreview> { new VMForgePreview() };
        vm.DealList = new VList<VMDealItem>();
        vm.DealOptions = new VList<VMDealOption>();
        vm.DealClose = button =>
        {
            ReleaseDeal();

            return true;
        };
        vm.DealToggle = button =>
        {
            vm.DealChecked = !vm.DealChecked;
            foreach (VMDealItem entry in vm.DealList)
            {
                entry.DealBasics = !vm.DealChecked;
                entry.DealExtras = vm.DealChecked;
            }

            return true;
        };
        vm.DealTrade = button => SetInstruction(true);
        vm.DealDismissTrade = button => SetInstruction(false);
        vm.DealFilter = button => SetPicker(vm.DealOptions.Count > 0);
        vm.DealCollapse = button => SetPicker(false);
        vm.DealCancelFilter = button => FilterDeal(0);
        vm.DealJump = button => SelectTab(0);
    }

    /// <summary>Opens the buyer popup before refreshing its snapshot.</summary>
    private void ShowDeal()
    {
        ReleaseDeal();
        var bounds = ((RectTransform)dealPanel.parent).rect;
        var size = dealPanel.rect.size;
        dealPanel.localScale = Vector3.one * Mathf.Min(1f, bounds.width / size.x, bounds.height / size.y);
        vm.DealPage = true;
    }

    /// <summary>Releases page-local choices and row callbacks.</summary>
    private void ReleaseDeal()
    {
        equipmentPreview.Hide();
        dealType = 0;
        dealRequest = 0;
        vm.DealPage = false;
        vm.DealPicker = false;
        vm.DealChecked = false;
        vm.DealInstruction = false;
        vm.DealList?.Clear();
        vm.DealOptions?.Clear();
    }

    /// <summary>Shows the original profession legend.</summary>
    /// <param name="visible">Requested visibility.</param>
    /// <returns>Whether the control was handled.</returns>
    private bool SetInstruction(bool visible)
    {
        vm.DealInstruction = visible;

        return true;
    }

    /// <summary>Toggles the affix dropdown.</summary>
    /// <param name="visible">Requested visibility.</param>
    /// <returns>Whether the control was handled.</returns>
    private bool SetPicker(bool visible)
    {
        vm.DealPicker = visible;

        return true;
    }

    /// <summary>Filters the real local shelf and closes its dropdown.</summary>
    /// <param name="type">Selected total attribute.</param>
    /// <returns>Whether the page requested a refresh.</returns>
    private bool FilterDeal(int type)
    {
        dealType = type;
        vm.DealPicker = false;

        return Send(new ReqBlacksmithRefresh());
    }

    /// <summary>Builds the deal view from the same detached snapshot as the parent catalog.</summary>
    /// <param name="forge">Selected buyer and shop.</param>
    /// <param name="saved">Current detached inventory and wallet.</param>
    private void RefreshDeal(BlacksmithEntity forge, HomeVillageSave saved)
    {
        if (!vm.DealPage)
            return;

        int id = forge.selectedHero;
        var orders = forge.CapturePurchases();
        if (id == 0 || orders.Any(order => order.heroId == id && order.equipmentId == dealRequest))
        {
            ReleaseDeal();

            return;
        }

        var hero = Excel.blacksmithHeroConfig[id];
        var owners = saved.blacksmith.Owners(Excel.blacksmithShopConfig[forge.buildingId].Slot);
        owners.TryGetValue(id, out var current);
        long gold = HomeVillageEntity.ReadHeroGold(saved, id);
        vm.DealBuyer = CommonText.Get(hero.NameTextID);
        vm.DealLevel = HeroEntity.ReadLevel(saved, id).ToString();
        vm.DealPower = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_POWER),
            BlacksmithEntity.CaptureAttributes(saved, id).power);
        vm.DealGold = gold.ToString();
        vm.DealProfession = hero.TradeIconPath;
        vm.DealPortrait = Excel.heroGrowthConfig[id].Portrait.Replace("Illus_", "");
        RefreshWorn(current);
        var stock = saved.blacksmith.shelf.Where(item =>
            Excel.blacksmithRecipeConfig[item.recipeId].BuildingID == forge.buildingId).ToArray();
        RefreshOptions(stock);
        var reserved = orders.Where(order => !order.committed).ToDictionary(order => order.equipmentId);
        var rows = stock.Where(item => dealType == 0 || item.affixes.Any(key => DealKind(key).TypeID == dealType))
            .OrderByDescending(item => Fits(item)).ThenBy(item => reserved.ContainsKey(item.id))
            .ThenByDescending(item => Excel.blacksmithRecipeConfig[item.recipeId].Tier)
            .ThenByDescending(item => Excel.blacksmithRecipeConfig[item.recipeId].Quality)
            .ThenByDescending(item => PreviewPower(item)).ToArray();
        vm.DealEmpty = rows.Length == 0;
        for (int index = 0; index < rows.Length; index++)
        {
            var item = rows[index];
            reserved.TryGetValue(item.id, out var pending);
            RefreshDealRow(index, item, current, Fits(item), pending, gold);
        }

        while (vm.DealList.Count > rows.Length)
            vm.DealList.RemoveAt(vm.DealList.Count - 1);

        bool Fits(BlacksmithEquipment item)
        {
            int trade = Excel.blacksmithRecipeConfig[item.recipeId].Trade;

            return trade == (int)BlacksmithTrade.Common || trade == hero.Trade;
        }

        // The local save has no server meta.power. Use the same hero projection as combat on the detached copy.
        long PreviewPower(BlacksmithEquipment item)
        {
            owners[id] = item;
            try
            {
                return BlacksmithEntity.CaptureAttributes(saved, id).power;
            }
            finally
            {
                if (current != null)
                    owners[id] = current;
                else
                    owners.Remove(id);
            }
        }
    }

    /// <summary>Displays only the buyer's currently worn slot.</summary>
    /// <param name="item">Current piece, if present.</param>
    private void RefreshWorn(BlacksmithEquipment item)
    {
        vm.DealBare = item == null;
        vm.DealWorn = item != null;
        if (item == null)
            return;

        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        dealHeading.color = qualityColors[recipe.Quality];
        vm.DealWornName = CommonText.Get(recipe.NameTextID) + (item.level > 0 ? " +" + item.level : "");
        vm.DealWornType = QualityType(recipe);
        vm.DealWornIcon = recipe.IconPath;
        vm.DealWornFrame = recipe.QualityFramePath;
        vm.DealWornStats = Stats(item);
        vm.DealWornAffixes = Affixes(item);
        vm.DealWornGradeVisible1 = item.affixes.Count >= 1;
        if (vm.DealWornGradeVisible1)
            vm.DealWornGrade1 = Grade(item.affixes[0]);
        vm.DealWornGradeVisible2 = item.affixes.Count >= 2;
        if (vm.DealWornGradeVisible2)
            vm.DealWornGrade2 = Grade(item.affixes[1]);
        vm.DealWornGradeVisible3 = item.affixes.Count >= 3;
        if (vm.DealWornGradeVisible3)
            vm.DealWornGrade3 = Grade(item.affixes[2]);
        vm.DealWornGradeVisible4 = item.affixes.Count >= 4;
        if (vm.DealWornGradeVisible4)
            vm.DealWornGrade4 = Grade(item.affixes[3]);
    }

    /// <summary>Resolves a rolled identifier to the actual attribute row.</summary>
    /// <param name="key">Rolled affix key.</param>
    /// <returns>Original attribute row.</returns>
    private static BlacksmithAttribute DealKind(int key)
    {
        return Excel.blacksmithAttributeConfig[Excel.blacksmithAffixPackConfig[key].AttributeID];
    }

    /// <summary>Collects distinct types in local shelf order.</summary>
    /// <param name="stock">Actual local inventory.</param>
    private void RefreshOptions(BlacksmithEquipment[] stock)
    {
        var types = stock.SelectMany(item => item.affixes).Select(DealKind).GroupBy(kind => kind.TypeID).ToArray();
        if (!types.Any(group => group.Key == dealType))
            dealType = 0;

        vm.DealSelected = CommonText.Get(Excel.TEXT_FORGE_DEAL_SELECT);
        for (int index = 0; index < types.Length; index++)
        {
            var entry = index < vm.DealOptions.Count ? vm.DealOptions[index] : new VMDealOption();
            entry.typeId = types[index].Key;
            entry.DealOptionName = CommonText.Get(types[index].First().NameTextID);
            if (entry.typeId == dealType)
                vm.DealSelected = entry.DealOptionName;

            if (index == vm.DealOptions.Count)
            {
                entry.DealPick = button => FilterDeal(entry.typeId);
                vm.DealOptions.Add(entry);
            }
        }

        while (vm.DealOptions.Count > types.Length)
            vm.DealOptions.RemoveAt(vm.DealOptions.Count - 1);
    }

    /// <summary>Resolves one original evaluation icon.</summary>
    /// <param name="id">Rolled affix.</param>
    /// <returns>Asset path.</returns>
    private string Grade(int id)
    {
        return dealGrades[Excel.blacksmithAffixPackConfig[id].UpgradeNeed];
    }

    /// <summary>Updates one recycled comparison row.</summary>
    /// <param name="index">Visible row index.</param>
    /// <param name="item">Offered piece.</param>
    /// <param name="current">Worn slot.</param>
    /// <param name="fits">Whether the profession matches.</param>
    /// <param name="pending">Accepted collection, if any.</param>
    /// <param name="gold">Personal wallet.</param>
    private void RefreshDealRow(int index, BlacksmithEquipment item, BlacksmithEquipment current,
        bool fits, BlacksmithPurchase pending, long gold)
    {
        var row = index < vm.DealList.Count ? vm.DealList[index] : new VMDealItem();
        row.sourceIndex = index;
        var recipe = Excel.blacksmithRecipeConfig[item.recipeId];
        row.identity = item.id;
        row.DealIcon = recipe.IconPath;
        row.DealFrame = recipe.QualityFramePath;
        row.DealTier = string.Format(CommonText.Get(Excel.TEXT_HERO_PAGE_LEVEL), recipe.Tier * 10);
        row.DealStarOne = recipe.Stars > 0;
        row.DealStarTwo = recipe.Stars > 1;
        row.DealStarThree = recipe.Stars > 2;
        row.DealEnhance = item.level > 0 ? "+" + item.level : string.Empty;
        row.DealName = CommonText.Get(recipe.NameTextID);
        row.DealBasics = !vm.DealChecked;
        row.DealExtras = vm.DealChecked;
        row.DealComparison = CompareStats(item, current);
        row.DealRolls = Affixes(item);
        row.DealGradeVisible1 = item.affixes.Count >= 1;
        if (row.DealGradeVisible1)
            row.DealGrade1 = Grade(item.affixes[0]);
        row.DealGradeVisible2 = item.affixes.Count >= 2;
        if (row.DealGradeVisible2)
            row.DealGrade2 = Grade(item.affixes[1]);
        row.DealGradeVisible3 = item.affixes.Count >= 3;
        if (row.DealGradeVisible3)
            row.DealGrade3 = Grade(item.affixes[2]);
        row.DealGradeVisible4 = item.affixes.Count >= 4;
        if (row.DealGradeVisible4)
            row.DealGrade4 = Grade(item.affixes[3]);
        row.DealReady = fits && pending == null;
        row.DealStatus = !fits ? CommonText.Get(Excel.TEXT_FORGE_DEAL_WRONG) : pending == null
            ? string.Empty : CommonText.Get(Excel.blacksmithHeroConfig[pending.heroId].NameTextID)
            + "\n" + CommonText.Get(Excel.TEXT_FORGE_DEAL_PICKUP);
        row.DealPrice = gold >= recipe.Price ? recipe.Price.ToString() : "<color=#c93116>" + recipe.Price + "</color>";
        if (index == vm.DealList.Count)
        {
            row.DealIconClick = button => InspectStock(row.identity);
            row.DealButton = button => RequestDeal(row);
            vm.DealList.Add(row);
        }
    }

    /// <summary>Displays the latest equipped item for the clicked row.</summary>
    /// <param name="id">Displayed hero.</param>
    /// <returns>Whether the piece still exists.</returns>
    private bool InspectWorn(int id)
    {
        return buyerSnapshot.blacksmith.Owners(buyerSlot).TryGetValue(id, out var item)
            && equipmentPreview.Inspect(buyerSnapshot, id, item);
    }

    /// <summary>Displays read-only comparison details for an existing shelf item.</summary>
    /// <param name="identity">Saved instance identity.</param>
    /// <returns>Whether the piece still exists.</returns>
    private bool InspectStock(long identity)
    {
        var item = buyerSnapshot.blacksmith.shelf.FirstOrDefault(piece => piece.id == identity);

        return item != null && equipmentPreview.Inspect(buyerSnapshot, buyerId, item);
    }

    /// <summary>Requests a reservation for the piece chosen on this buyer's page.</summary>
    /// <param name="row">Bound stock entry.</param>
    /// <returns>Whether the control was handled.</returns>
    private bool RequestDeal(VMDealItem row)
    {
        if (!vm || !vm.DealPage || !row.DealReady)
            return false;

        var item = buyerSnapshot.blacksmith.shelf.FirstOrDefault(piece => piece.id == row.identity);
        if (item == null)
            return false;

        long gold = HomeVillageEntity.ReadHeroGold(buyerSnapshot, buyerId);
        long price = Excel.blacksmithRecipeConfig[item.recipeId].Price;
        bool locked = buyerSnapshot.blacksmith.Owners(buyerSlot).TryGetValue(buyerId, out var old) && old.locked;
        if (gold < price || locked)
        {
            vm.TransientFeedback = CommonText.Get(locked ? Excel.TEXT_EQUIPMENT_LOCKED : Excel.TEXT_BLACKSMITH_NO_GOLD);
            feedbackMotion.Play();

            return true;
        }

        dealRequest = row.identity;

        return Send(new ReqBlacksmithSelect { trade = true, shelf = true, identity = row.identity });
    }

    /// <summary>Compares matching enhanced base attributes only.</summary>
    /// <param name="item">Offered piece.</param>
    /// <param name="current">Current slot or null.</param>
    /// <returns>Localized comparison rows.</returns>
    private static string CompareStats(BlacksmithEquipment item, BlacksmithEquipment current)
    {
        var offer = Excel.blacksmithEnhanceConfig[item.recipeId * 100 + item.level];
        var old = current == null ? null : Excel.blacksmithEnhanceConfig[current.recipeId * 100 + current.level];

        return string.Join("\n", new[] {
            Line(4100, offer.Attack, old?.Attack), Line(4101, offer.Health, old?.Health),
            Line(4107, offer.Armor, old?.Armor)
        }.Where(line => line != null));

        string Line(int key, int value, int? previous)
        {
            if (value == 0)
                return null;

            var text = CommonText.Get(Excel.blacksmithAttributeConfig[key].NameTextID) + " + " + value;
            if (previous == value)
                return text;

            return value < previous ? "<color=#c93116>" + text + " ↓</color>"
                : "<color=#417b13>" + text + " ↑</color>";
        }
    }
}
