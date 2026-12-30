using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>Transactions owned by the forge.</summary>
public enum BlacksmithAction
{
    /// <summary>Constructs the first forge.</summary>
    Repair,
    /// <summary>Consumes the selected recipe materials.</summary>
    Forge,
    /// <summary>Transfers the selected equipment to the recruited hero.</summary>
    Sell,
    /// <summary>Transfers earned income into the shared wallet.</summary>
    Collect,
    /// <summary>Protects or releases one piece.</summary>
    Lock,
    /// <summary>Recovers materials from selected stock.</summary>
    Dismantle,
    /// <summary>Advances a worn item one level.</summary>
    Enhance,
    /// <summary>Buys listed equipment back for the store.</summary>
    Buyback,
    /// <summary>Buys confirmed missing materials only.</summary>
    Supply
}

/// <summary>Equipment identity, independent of its UI representation.</summary>
public sealed class BlacksmithEquipment
{
    /// <summary>Current enhancement level.</summary>
    public int level
    { get; set; }

    /// <summary>Protected from transfer and dismantling.</summary>
    public bool locked
    { get; set; }

    /// <summary>Ordered rolled affix identities.</summary>
    public List<int> affixes
    { get; set; } = new List<int>();

    /// <summary>Unique saved instance identity.</summary>
    public long id
    { get; set; }

    /// <summary>Original equipment definition.</summary>
    public int recipeId
    { get; set; }
}

/// <summary>One unsold instance with immutable sale terms.</summary>
public sealed class EquipmentListing
{
    /// <summary>Transferred item.</summary>
    public BlacksmithEquipment item
    { get; set; }

    /// <summary>Original owner.</summary>
    public int seller
    { get; set; }

    /// <summary>Frozen gold price.</summary>
    public long price
    { get; set; }

    /// <summary>UTC deadline in ticks.</summary>
    public long expires
    { get; set; }
}

/// <summary>Forge data persisted atomically with village inventory.</summary>
public sealed class BlacksmithSave
{
    /// <summary>Next unique equipment identity.</summary>
    public long nextId
    { get; set; } = 1;

    /// <summary>Equipment available for trading.</summary>
    public List<BlacksmithEquipment> shelf
    { get; set; } = new List<BlacksmithEquipment>();

    /// <summary>Equipped weapons keyed by hero identity.</summary>
    public Dictionary<int, BlacksmithEquipment> equipped
    { get; set; } = new Dictionary<int, BlacksmithEquipment>();

    /// <summary>Armor by hero.</summary>
    public Dictionary<int, BlacksmithEquipment> armor
    { get; set; } = new Dictionary<int, BlacksmithEquipment>();

    /// <summary>Rings by hero.</summary>
    public Dictionary<int, BlacksmithEquipment> rings
    { get; set; } = new Dictionary<int, BlacksmithEquipment>();

    /// <summary>Committed affix stream.</summary>
    public uint? randomState
    { get; set; }

    /// <summary>Exclusive resale ownership.</summary>
    public List<EquipmentListing> listings
    { get; set; } = new List<EquipmentListing>();

    /// <summary>Uncollected armor and ring proceeds.</summary>
    public Dictionary<int, long> income
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Cumulative production by recipe.</summary>
    public Dictionary<int, long> forged
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Cumulative sales by recipe.</summary>
    public Dictionary<int, long> sold
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Uncollected weapon proceeds retained from existing saves.</summary>
    public long revenue
    { get; set; }

    /// <summary>Resolves a slot to its only ownership map.</summary>
    /// <param name="slot">Configured equipment type.</param>
    /// <returns>Hero to item map.</returns>
    public Dictionary<int, BlacksmithEquipment> Owners(int slot)
    {
        switch (slot)
        {
            case 0: return armor;
            case 1: return equipped;
            case 2: return rings;
            default: throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }

    /// <summary>Enumerates all worn pieces in slot order.</summary>
    /// <param name="heroId">Owned hero.</param>
    /// <returns>Only occupied slots.</returns>
    public IEnumerable<BlacksmithEquipment> Worn(int heroId)
    {
        for (int slot = 0; slot < 3; slot++)
            if (Owners(slot).TryGetValue(heroId, out var item))
                yield return item;
    }

    /// <summary>Reads proceeds for one shop.</summary>
    /// <param name="building">Shop identity.</param>
    /// <returns>Unclaimed personal payments.</returns>
    public long Income(int building)
    {
        return building == 60002 ? revenue : income.TryGetValue(building, out long value) ? value : 0;
    }

    /// <summary>Writes proceeds on the detached transaction.</summary>
    /// <param name="building">Shop identity.</param>
    /// <param name="amount">New unclaimed gold.</param>
    internal void SetIncome(int building, long amount)
    {
        if (building == 60002)
            revenue = amount;
        else
            income[building] = amount;
    }
}

/// <summary>Transient reservation retained until the original counter action finishes.</summary>
public sealed class BlacksmithPurchase
{
    /// <summary>Unique identity of this particular accepted purchase.</summary>
    public string purchaseId
    { get; set; }

    /// <summary>Actual shelf equipment instance reserved by the buyer.</summary>
    public long equipmentId
    { get; set; }

    /// <summary>Actually owned hero whose personal wallet pays.</summary>
    public int heroId
    { get; set; }

    /// <summary>Original slot occupant at reservation.</summary>
    public long replacedId
    { get; set; }

    /// <summary>Original recipe frozen when the reservation was accepted.</summary>
    public int recipeId
    { get; set; }

    /// <summary>Original personal price frozen before navigation.</summary>
    public long price
    { get; set; }

    /// <summary>Whether durable exchange committed and only the final wait remains.</summary>
    public bool committed
    { get; set; }
}

/// <summary>Owns forge selections and validates complete economy transactions.</summary>
[Initialize(InstallType.Startup, true)]
public sealed partial class BlacksmithEntity : XEntity
{
    /// <summary>Single owner of accepted reservations and their final counter wait.</summary>
    private readonly List<BlacksmithPurchase> orders = new List<BlacksmithPurchase>();

    /// <summary>Current shop independent of pending counter orders.</summary>
    public int buildingId
    { get; private set; } = 60002;

    /// <summary>Owned hero explicitly selected for the current trading page.</summary>
    public int selectedHero
    { get; private set; }

    /// <summary>Selected recipe, or zero before selection.</summary>
    public int selectedRecipe
    { get; private set; }

    /// <summary>Selected shelf instance, or zero before selection.</summary>
    public long selectedEquipment
    { get; private set; }

    /// <summary>Quantity awaiting explicit confirmation.</summary>
    public int quantity
    { get; private set; }

    /// <summary>Changes the catalog without canceling walking buyers.</summary>
    /// <param name="building">Configured shop.</param>
    public void SelectShop(int building)
    {
        Cancel();
        buildingId = building;
    }

    /// <summary>Checks the recovered chapter reward prerequisite.</summary>
    /// <param name="tasks">Authoritative task collection.</param>
    /// <returns>Whether the forge is accessible.</returns>
    public bool IsAvailable(TaskCollectionEntity tasks)
    {
        var setting = Config.Excel.blacksmithSettingConfig[60002];

        return tasks.IsClaimed(setting.RequiredTaskID);
    }

    /// <summary>Finds the configured construction task only after legal construction has committed.</summary>
    /// <param name="village">Authoritative village and building state.</param>
    /// <param name="tasks">Committed feature access receipts.</param>
    /// <returns>The satisfied construction definition, or null before access or construction.</returns>
    public Config.Task GetConstructionTask(HomeVillageEntity village, TaskCollectionEntity tasks)
    {
        if (!IsAvailable(tasks))
            return null;

        var setting = Config.Excel.blacksmithSettingConfig[60002];
        var definition = Config.Excel.taskConfig[setting.ConstructionTaskID];
        if (definition.TaskConditionType != Config.ETaskConditionType.BuildingUpLevelTo
            || definition.Param1 != setting.ID || definition.FinishValue != 1)
            throw new InvalidOperationException("Forge construction task does not match its building.");

        return village.buildings.Level(setting.ID) >= definition.FinishValue ? definition : null;
    }

    /// <summary>Returns recipes available at the constructed level.</summary>
    /// <param name="village">Committed village state.</param>
    /// <returns>Ordered configuration rows.</returns>
    public Config.BlacksmithRecipe[] GetRecipes(HomeVillageEntity village)
    {
        int[] unlocked = village.buildings.GetNormalFormula(buildingId);
        var papers = Config.Excel.blacksmithShopConfig[buildingId].TierFormula;

        return Config.Excel.blacksmithRecipeConfig.Values.Where(row => row.BuildingID == buildingId
            && (row.PaperID == 0 ? unlocked.Contains(row.ID)
                : papers.Contains(row.ID) && village.Count(row.PaperID) > 0))
            .OrderByDescending(row => row.Quality).ThenByDescending(row => row.Stars).ToArray();
    }

    /// <summary>Counts committed instances matching one original tier, quality and slot parameter tuple.</summary>
    /// <param name="totals">Committed manufacture or counter-sale totals keyed by actual recipe.</param>
    /// <param name="tier">Original equipment tier, displayed as ten levels per tier.</param>
    /// <param name="quality">Original equipment quality.</param>
    /// <param name="slot">Original equipment type.</param>
    /// <returns>The cumulative count from the existing unique business ledger.</returns>
    public long CountEquipment(System.Collections.Generic.IReadOnlyDictionary<int, long> totals,
        int tier, int quality, int slot)
    {
        long result = 0;
        foreach (var pair in totals)
        {
            var recipe = Config.Excel.blacksmithRecipeConfig[pair.Key];
            if (recipe.Tier == tier && recipe.Quality == quality && (slot == -1 || recipe.Slot == slot))
                result = checked(result + pair.Value);
        }

        return result;
    }

    /// <summary>Calculates the original maximum shortcut from recipe costs and available inventory.</summary>
    /// <param name="village">Committed ingredient inventory.</param>
    /// <returns>Maximum selectable quantity, keeping one selectable when materials are missing.</returns>
    public int GetMaximumQuantity(HomeVillageEntity village)
    {
        if (selectedRecipe == 0)
            return 1;

        var setting = Config.Excel.blacksmithSettingConfig[60002];
        long maximum = Math.Min(setting.MaxQuantity, setting.MaximumItemCount - village.Stock(this));
        var recipe = Config.Excel.blacksmithRecipeConfig[selectedRecipe];
        if (recipe.PaperID != 0)
            maximum = Math.Min(maximum, village.Count(recipe.PaperID));

        foreach (var cost in Config.Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == selectedRecipe))
            maximum = Math.Min(maximum, village.Count(cost.ItemID) / cost.Amount);

        return (int)Math.Max(1, maximum);
    }

    /// <summary>Selects a recipe without spending resources.</summary>
    /// <param name="id">Configured recipe identity.</param>
    public void SelectRecipe(int id)
    {
        var recipe = Config.Excel.blacksmithRecipeConfig[id];
        selectedRecipe = recipe.ID;
        quantity = 1;
    }

    /// <summary>Selects a shelf instance without transferring ownership.</summary>
    /// <param name="id">Persistent equipment identity.</param>
    public void SelectEquipment(long id)
    {
        selectedEquipment = id;
    }

    /// <summary>Selects an actually owned buyer without transferring equipment or currency.</summary>
    /// <param name="village">Current authoritative ownership.</param>
    /// <param name="heroId">Requested owned hero key.</param>
    /// <returns>Whether this owned buyer was selected.</returns>
    public bool SelectHero(HomeVillageEntity village, int heroId)
    {
        if (!village.heroes.Contains(heroId))
            return false;

        Cancel();
        selectedHero = heroId;

        return true;
    }

    /// <summary>Captures original-unit attributes from the single committed equipment ownership record.</summary>
    /// <param name="village">Authoritative village aggregate.</param>
    /// <param name="heroId">Actually owned hero key.</param>
    /// <returns>A detached attribute projection, or null for an unowned hero.</returns>
    public BlacksmithAttributes CaptureAttributes(HomeVillageEntity village, int heroId)
    {
        if (!village.heroes.Contains(heroId))
            return null;

        return village.CaptureAttributes(heroId);
    }

    /// <summary>Counts real equipped owners independently of equipment pieces and distinct slots.</summary>
    /// <param name="village">Authoritative village aggregate.</param>
    /// <returns>Number of actually owned heroes wearing an equipment instance.</returns>
    public int CountEquippedHeroes(HomeVillageEntity village)
    {
        return CountEquippedHeroes(village, 0, 0, -1);
    }

    /// <summary>Counts owned heroes whose worn equipment meets one original tier and quality requirement.</summary>
    /// <param name="village">Authoritative ownership and equipment state.</param>
    /// <param name="tier">Minimum original equipment tier.</param>
    /// <param name="quality">Minimum original equipment quality.</param>
    /// <param name="slot">Exact original equipment type.</param>
    /// <returns>Owned heroes satisfying the actual configured equipment requirement.</returns>
    public int CountEquippedHeroes(HomeVillageEntity village, int tier, int quality, int slot)
    {
        int count = 0;
        foreach (int id in village.heroes.GetHeroIds())
            if (village.WearsEquipment(id, tier, quality, slot))
                count++;

        return count;
    }

    /// <summary>Counts the real equipment instances worn by one owned hero.</summary>
    /// <param name="village">Authoritative village aggregate.</param>
    /// <param name="heroId">Requested owned hero key.</param>
    /// <returns>Equipped pieces across all three slots.</returns>
    public int CountEquippedPieces(HomeVillageEntity village, int heroId)
    {
        return village.heroes.Contains(heroId) ? village.WornCount(heroId) : 0;
    }

    /// <summary>Returns the actual distinct slot types without pretending one weapon occupies several parts.</summary>
    /// <param name="village">Authoritative village aggregate.</param>
    /// <param name="heroId">Requested owned hero key.</param>
    /// <returns>Detached configured slot identities.</returns>
    public int[] GetEquippedSlots(HomeVillageEntity village, int heroId)
    {
        if (!village.heroes.Contains(heroId))
            return Array.Empty<int>();

        var saved = village.CaptureEquipment();

        return saved.Worn(heroId).Select(item => Config.Excel.blacksmithRecipeConfig[item.recipeId].Slot).ToArray();
    }

    /// <summary>Changes quantity within the recovered per-order limit.</summary>
    /// <param name="delta">Quantity step.</param>
    public void ChangeQuantity(int delta)
    {
        var setting = Config.Excel.blacksmithSettingConfig[60002];
        quantity = (int)Math.Max(1, Math.Min(setting.MaxQuantity, (long)quantity + delta));
    }

    /// <summary>Discards page-owned selections.</summary>
    public void Cancel()
    {
        selectedRecipe = 0;
        selectedEquipment = 0;
        quantity = 0;
    }

    /// <summary>Captures accepted counter actions without exposing their mutable ownership.</summary>
    /// <returns>Detached reservations, including committed actions still waiting.</returns>
    public BlacksmithPurchase[] CapturePurchases()
    {
        if (orders.Count == 0)
            return Array.Empty<BlacksmithPurchase>();

        var result = new BlacksmithPurchase[orders.Count];
        for (int index = 0; index < orders.Count; index++)
        {
            var order = orders[index];

            result[index] = new BlacksmithPurchase
            {
                purchaseId = order.purchaseId,
                equipmentId = order.equipmentId,
                heroId = order.heroId,
                replacedId = order.replacedId,
                recipeId = order.recipeId,
                price = order.price,
                committed = order.committed
            };
        }

        return result;
    }

    /// <summary>Checks whether one hero is reserved or completing the original final wait.</summary>
    /// <param name="heroId">Actually owned buyer identity.</param>
    /// <returns>Whether this hero still owns a counter action.</returns>
    public bool HasPurchase(int heroId)
    {
        foreach (var order in orders)
            if (order.heroId == heroId)
                return true;

        return false;
    }

    /// <summary>Checks the original buyer without copying the order or other pending actions.</summary>
    /// <param name="purchaseId">Exact reservation reaching its payment boundary.</param>
    /// <param name="heroId">Owner of the first matching reservation.</param>
    /// <returns>Whether that action still exists.</returns>
    public bool TryGetBuyer(string purchaseId, out int heroId)
    {
        foreach (var order in orders)
        {
            if (order.purchaseId != purchaseId)
                continue;

            heroId = order.heroId;

            return true;
        }

        heroId = 0;

        return false;
    }

    /// <summary>Freezes only the buyer identities needed by the service and dispatch clocks.</summary>
    /// <returns>Detached identities in reservation order, including final waits.</returns>
    public int[] CapturePurchaseHeroes()
    {
        if (orders.Count == 0)
            return Array.Empty<int>();

        var result = new int[orders.Count];
        for (int index = 0; index < orders.Count; index++)
            result[index] = orders[index].heroId;

        return result;
    }

    /// <summary>Releases only the matching reservation or completed counter action.</summary>
    /// <param name="purchaseId">Original accepted action identity.</param>
    /// <returns>Whether this action was released.</returns>
    public bool CancelPurchase(string purchaseId)
    {
        return orders.RemoveAll(order => order.purchaseId == purchaseId) != 0;
    }

    /// <summary>Releases selected heroes' actions, or every action when the session ends.</summary>
    /// <param name="heroIds">Heroes being taken over, or null for all actions.</param>
    public void CancelPurchases(IEnumerable<int> heroIds = null)
    {
        if (heroIds == null)
            orders.Clear();
        else
        {
            var selected = new HashSet<int>(heroIds);
            orders.RemoveAll(order => selected.Contains(order.heroId));
        }
    }

    /// <summary>Retains a committed exchange only for the original final presentation wait.</summary>
    /// <param name="purchaseId">Action whose village transaction already committed.</param>
    /// <returns>Whether the current uncommitted action was marked.</returns>
    public bool MarkPurchaseCommitted(string purchaseId)
    {
        var order = orders.FirstOrDefault(item => item.purchaseId == purchaseId);
        if (order == null || order.committed)
            return false;

        order.committed = true;

        return true;
    }

    /// <summary>Exchanges the exact reserved instance on a detached village candidate.</summary>
    /// <param name="next">Candidate committed by the village owner only on success.</param>
    /// <param name="purchaseId">Counter action that actually arrived and finished its initial wait.</param>
    /// <returns>Zero on success, otherwise a localized rejection.</returns>
    public int CompletePurchase(HomeVillageSave next, string purchaseId)
    {
        var order = orders.FirstOrDefault(item => item.purchaseId == purchaseId);
        if (order == null || order.committed)
            return Config.Excel.TEXT_BLACKSMITH_NO_SELECTION;

        var recipe = Config.Excel.blacksmithRecipeConfig[order.recipeId];
        if (!next.buildings.TryGetValue(recipe.BuildingID, out int shopLevel) || shopLevel <= 0)
            return Config.Excel.TEXT_BLACKSMITH_REPAIR_FIRST;

        var equipment = next.blacksmith.shelf.FirstOrDefault(item => item.id == order.equipmentId);
        if (equipment == null || equipment.recipeId != order.recipeId)
            return Config.Excel.TEXT_BLACKSMITH_NO_STOCK;

        if (order.heroId != next.heroId && !next.recruit.heroes.Contains(order.heroId))
            return Config.Excel.TEXT_BLACKSMITH_NO_HERO;

        if (HeroEntity.ReadHealth(next, order.heroId) <= 0 || GraveyardEntity.IsVisiting(next, order.heroId))
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        var owners = next.blacksmith.Owners(recipe.Slot);
        owners.TryGetValue(order.heroId, out var previous);
        if (previous != null && previous.locked)
            return Config.Excel.TEXT_EQUIPMENT_LOCKED;
        if (recipe.Price != order.price || (previous?.id ?? 0) != order.replacedId)
            return Config.Excel.TEXT_BLACKSMITH_NO_SELECTION;

        var hero = Config.Excel.blacksmithHeroConfig[order.heroId];
        if (recipe.Trade != (int)BlacksmithTrade.Common && recipe.Trade != hero.Trade)
            return Config.Excel.TEXT_BLACKSMITH_INCOMPATIBLE;

        if (!HomeVillageEntity.SpendHeroGold(next, order.heroId, order.price))
            return Config.Excel.TEXT_BLACKSMITH_NO_GOLD;

        var saved = next.blacksmith;
        saved.SetIncome(recipe.BuildingID, checked(saved.Income(recipe.BuildingID) + order.price));
        saved.shelf.Remove(equipment);
        if (previous != null)
        {
            var setting = Config.Excel.blacksmithSettingConfig[60002];
            var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
            if (explore.IsAreaUnlocked(next, setting.AuctionMapID))
            {
                saved.listings.Add(new EquipmentListing {
                    item = previous,
                    seller = order.heroId,
                    price = Config.Excel.blacksmithRecipeConfig[previous.recipeId].AuctionPrice,
                    expires = DateTime.UtcNow.AddSeconds(setting.EquipmentSoldInvalidTime).Ticks
                });
            }
            else
                saved.shelf.Add(previous);
        }

        owners[order.heroId] = equipment;
        next.blacksmith.sold.TryGetValue(recipe.ID, out long count);
        next.blacksmith.sold[recipe.ID] = checked(count + 1);

        return 0;
    }

    /// <summary>Reads original-unit attributes from the same detached transaction used by health and equipment.</summary>
    /// <param name="village">Committed or candidate village data.</param>
    /// <param name="heroId">Actually owned hero identity.</param>
    /// <returns>Detached base and equipped attributes without another state source.</returns>
    internal static BlacksmithAttributes CaptureAttributes(HomeVillageSave village, int heroId)
    {
        return CaptureAttributes(village, heroId, HeroEntity.ReadStar(village, heroId));
    }

    /// <summary>Projects the requested star with the same level and actual equipment as a committed owner.</summary>
    /// <param name="village">Detached village state.</param>
    /// <param name="heroId">Source hero identity.</param>
    /// <param name="previewStar">Star being evaluated, or zero for the current star.</param>
    /// <returns>Original-unit attributes and the learned versions for this star.</returns>
    internal static BlacksmithAttributes CaptureAttributes(HomeVillageSave village, int heroId, int previewStar)
    {
        int star = previewStar > 0 ? previewStar : HeroEntity.ReadStar(village, heroId);
        int level = HeroEntity.ReadLevel(village, heroId);

        var result = new BlacksmithAttributes
        {
            heroId = heroId,
            level = level,
            star = star,
            skillIds = HeroEntity.ReadSkills(heroId, star),
            ruleVersion = Config.Excel.blacksmithSettingConfig[60002].AttributeVersion,
            baseAttack = HeroEntity.ReadBase(heroId, level, star, 4100),
            baseHealth = HeroEntity.ReadBase(heroId, level, star, 4101),
            baseArmor = HeroEntity.ReadBase(heroId, level, star, 4107)
        };

        result.equipment = village.blacksmith.Worn(heroId).Select(VillageCopy.Copy).ToArray();
        result.equipmentIds = result.equipment.Select(item => item.id).ToArray();
        result.equipmentHealth = CalculateEquipment(village, heroId, level, star, result.baseHealth, result);

        var rule = Config.Excel.fightRuleConfig[Config.Excel.exploreDispatchSettingConfig[1].HuntingRuleID];
        result.power = FightResolver.NormalizeHero(result, rule, out _, out _, out _);

        return result;
    }

    /// <summary>Reads equipped health in original units without creating display or battle data.</summary>
    /// <param name="village">Exact committed, preview or transaction state.</param>
    /// <param name="heroId">Owned hero.</param>
    /// <returns>Base and equipped health using the display projection's integer arithmetic.</returns>
    internal static long ReadEquippedHealth(HomeVillageSave village, int heroId)
    {
        int star = HeroEntity.ReadStar(village, heroId);
        int level = HeroEntity.ReadLevel(village, heroId);
        int baseHealth = HeroEntity.ReadBase(heroId, level, star, 4101);
        int equipment = CalculateEquipment(village, heroId, level, star, baseHealth, null);

        return checked((long)baseHealth + equipment);
    }

    /// <summary>Validates and mutates only an isolated save candidate.</summary>
    /// <param name="action">Requested operation.</param>
    /// <param name="next">Detached save candidate.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <returns>Zero on success, otherwise a localized feedback ID.</returns>
    internal int Execute(BlacksmithAction action, HomeVillageSave next, TaskCollectionEntity tasks)
    {
        if (buildingId == 60002 && !IsAvailable(tasks))
            return Config.Excel.TEXT_BLACKSMITH_LOCKED;

        var setting = Config.Excel.blacksmithSettingConfig[60002];
        if (action == BlacksmithAction.Repair)
            throw new InvalidOperationException("Construction is owned by the village building transaction.");

        if (!next.buildings.TryGetValue(buildingId, out int currentLevel) || currentLevel <= 0)
            return Config.Excel.TEXT_BLACKSMITH_REPAIR_FIRST;

        switch (action)
        {
            case BlacksmithAction.Forge:
                return Forge(next);
            case BlacksmithAction.Sell:
                return ReservePurchase(next);
            case BlacksmithAction.Collect:
                next.items.TryGetValue(setting.RepairCurrencyID, out long current);
                long income = next.blacksmith.Income(buildingId);
                next.items[setting.RepairCurrencyID] = checked(current + income);
                next.blacksmith.SetIncome(buildingId, 0);
                if (income > 0)
                    next.ObserveDaily(Config.ETaskConditionType.ReceiveBuildingGold, buildingId);

                return 0;
            default:
                throw new InvalidOperationException("Unsupported forge operation: " + action);
        }
    }

    /// <summary>Resolves a shared modifier key for both hero details and frozen battle inputs.</summary>
    /// <param name="attributeId">Common attribute or a trade-specific attribute without a common definition.</param>
    /// <returns>Attribute type used by the combat rules.</returns>
    internal static int ModifierType(int attributeId)
    {
        if (Config.Excel.blacksmithAttributeConfig.TryGetValue(attributeId, out var attribute))
            return attribute.TypeID;

        return Config.Excel.relicAttributeConfig[attributeId].TypeID;
    }

    /// <summary>Applies shared bonuses, worn items and statues without building a full snapshot for health.</summary>
    /// <param name="village">State being evaluated.</param>
    /// <param name="heroId">Actual hero key.</param>
    /// <param name="level">Hero level from this state.</param>
    /// <param name="star">Current or preview star.</param>
    /// <param name="baseHealth">Already evaluated ungeared health.</param>
    /// <param name="display">Optional destination of modifiers, attack and armor.</param>
    /// <returns>Equipped health delta after the common star and percentage calculation.</returns>
    private static int CalculateEquipment(HomeVillageSave village, int heroId, int level, int star,
        int baseHealth, BlacksmithAttributes display)
    {
        var modifiers = display?.modifiers;
        var bonuses = HomeVillageEntity.AddAuraModifiers(village, modifiers);
        int trade = Config.Excel.blacksmithHeroConfig[heroId].Trade;
        var relics = HomeVillageEntity.AddRelicModifiers(village, trade, modifiers);
        bonuses.flat = checked(bonuses.flat + relics.flat);
        bonuses.percent = checked(bonuses.percent + relics.percent);

        (int attack, int health, int armor) values = default;
        for (int slot = 0; slot < 3; slot++)
        {
            if (!village.blacksmith.Owners(slot).TryGetValue(heroId, out var item))
                continue;

            var row = Config.Excel.blacksmithEnhanceConfig[item.recipeId * 100 + item.level];
            if (display != null)
            {
                values.attack += row.Attack;
                values.armor += row.Armor;
            }

            values.health += row.Health;
            foreach (int id in item.affixes)
            {
                var affix = Config.Excel.blacksmithAffixPackConfig[id];
                if (modifiers != null)
                {
                    modifiers.TryGetValue(affix.AttributeID, out int value);
                    modifiers[affix.AttributeID] = checked(value + affix.AttributeValue);
                }
                else if (affix.AttributeID == 4101)
                    bonuses.flat = checked(bonuses.flat + affix.AttributeValue);
                else if (affix.AttributeID == 4113)
                    bonuses.percent = checked(bonuses.percent + affix.AttributeValue);
            }
        }

        values = HomeVillageEntity.AddStatueAttributes(village, trade, values, display == null);
        if (display != null)
        {
            display.equipmentAttack = HeroEntity.ReadBase(heroId, level, star, 4100,
                checked(values.attack + Bonus(4100)), Bonus(4112)) - display.baseAttack;
            bonuses.flat = Bonus(4101);
            bonuses.percent = Bonus(4113);
        }

        int health = HeroEntity.ReadBase(heroId, level, star, 4101,
            checked(values.health + bonuses.flat), bonuses.percent) - baseHealth;
        if (display != null)
            display.equipmentArmor = HeroEntity.ReadBase(heroId, level, star, 4107,
                checked(values.armor + Bonus(4107)), Bonus(4114)) - display.baseArmor;

        return health;

        int Bonus(int id)
        {
            return modifiers.TryGetValue(id, out int value) ? value : 0;
        }
    }

    /// <summary>Commits materials and unique output instances together.</summary>
    /// <param name="next">Detached save candidate.</param>
    /// <returns>Localized rejection or zero.</returns>
    private int Forge(HomeVillageSave next)
    {
        if (selectedRecipe == 0 || quantity <= 0
            || quantity > Config.Excel.blacksmithSettingConfig[60002].MaxQuantity)
            return Config.Excel.TEXT_BLACKSMITH_NO_SELECTION;

        var recipe = Config.Excel.blacksmithRecipeConfig[selectedRecipe];
        if (!CanProduce(next, recipe))
            return Config.Excel.TEXT_BLACKSMITH_REPAIR_FIRST;
        if (Stock(next) + quantity > Config.Excel.blacksmithSettingConfig[60002].MaximumItemCount)
            return Config.Excel.TEXT_EQUIPMENT_CAPACITY;

        // Both the next identity and the absolute task observation must fit before committing.
        if (next.blacksmith.nextId <= 0 || next.blacksmith.nextId > long.MaxValue - quantity)
            return Config.Excel.TEXT_EQUIPMENT_CAPACITY;

        long remaining = long.MaxValue - quantity;
        foreach (long produced in next.blacksmith.forged.Values)
        {
            if (produced < 0 || produced > remaining)
                return Config.Excel.TEXT_EQUIPMENT_CAPACITY;

            remaining -= produced;
        }

        var costs = Config.Excel.blacksmithCostConfig.Values.Where(row => row.RecipeID == selectedRecipe).ToArray();
        foreach (var cost in costs)
        {
            if (!next.items.TryGetValue(cost.ItemID, out long owned) || owned < (long)cost.Amount * quantity)
                return Config.Excel.TEXT_BLACKSMITH_NO_MATERIAL;
        }

        foreach (var cost in costs)
            next.items[cost.ItemID] -= (long)cost.Amount * quantity;

        if (recipe.PaperID != 0)
            next.items[recipe.PaperID] -= quantity;

        for (int i = 0; i < quantity; i++)
        {
            var equipment = new BlacksmithEquipment {
                id = next.blacksmith.nextId++,
                recipeId = selectedRecipe
            };

            foreach (int lib in recipe.InitLib)
                equipment.affixes.Add(Roll(next.blacksmith, lib));

            next.blacksmith.shelf.Add(equipment);
        }

        next.blacksmith.forged.TryGetValue(selectedRecipe, out long count);
        next.blacksmith.forged[selectedRecipe] = checked(count + quantity);

        return 0;
    }

    /// <summary>Reserves one compatible actual shelf instance without spending personal currency.</summary>
    /// <param name="next">Current detached village state used to validate the quote.</param>
    /// <returns>Localized rejection or zero when the original counter action was accepted.</returns>
    private int ReservePurchase(HomeVillageSave next)
    {
        var equipment = next.blacksmith.shelf.FirstOrDefault(item => item.id == selectedEquipment);
        if (equipment == null)
            return Config.Excel.TEXT_BLACKSMITH_NO_STOCK;

        int buyer = selectedHero != 0 ? selectedHero : next.heroId;
        if (buyer == 0 || (buyer != next.heroId && !next.recruit.heroes.Contains(buyer)))
            return Config.Excel.TEXT_BLACKSMITH_NO_HERO;

        if (!HeroResources.WorldReady(buyer))
            return Config.Excel.TEXT_HERO_RESOURCE_UNAVAILABLE;

        if (HeroEntity.ReadHealth(next, buyer) <= 0 || GraveyardEntity.IsVisiting(next, buyer))
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        if (orders.Any(order => order.heroId == buyer || order.equipmentId == equipment.id))
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        var recipe = Config.Excel.blacksmithRecipeConfig[equipment.recipeId];
        if (recipe.BuildingID != buildingId)
            return Config.Excel.TEXT_BLACKSMITH_NO_STOCK;

        next.blacksmith.Owners(recipe.Slot).TryGetValue(buyer, out var previous);
        if (previous != null && previous.locked)
            return Config.Excel.TEXT_EQUIPMENT_LOCKED;

        var hero = Config.Excel.blacksmithHeroConfig[buyer];
        if (recipe.Trade != (int)BlacksmithTrade.Common && recipe.Trade != hero.Trade)
            return Config.Excel.TEXT_BLACKSMITH_INCOMPATIBLE;

        if (HomeVillageEntity.ReadHeroGold(next, buyer) < recipe.Price)
            return Config.Excel.TEXT_BLACKSMITH_NO_GOLD;

        orders.Add(new BlacksmithPurchase {
            purchaseId = Guid.NewGuid().ToString("N"),
            equipmentId = equipment.id,
            heroId = buyer,
            recipeId = recipe.ID,
            replacedId = previous?.id ?? 0,
            price = recipe.Price
        });

        return 0;
    }
}

/// <summary>Original trade boundary needed by compatible equipment transactions.</summary>
internal enum BlacksmithTrade
{
    /// <summary>Equipment usable by every hero trade in the original configuration.</summary>
    Common = 999
}

/// <summary>Detached original-unit battle input derived from committed ownership, never a second saved truth.</summary>
public sealed class BlacksmithAttributes
{
    /// <summary>Summed affix, aura and collection values by attribute ID.</summary>
    public Dictionary<int, int> modifiers
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Worn instances at capture.</summary>
    public BlacksmithEquipment[] equipment
    { get; set; } = Array.Empty<BlacksmithEquipment>();

    /// <summary>Configured original-unit attribute projection version.</summary>
    public int ruleVersion
    { get; set; }

    /// <summary>Actually owned hero key.</summary>
    public int heroId
    { get; set; }

    /// <summary>Actual level at capture.</summary>
    public int level
    { get; set; }

    /// <summary>Evaluated total star at capture.</summary>
    public int star
    { get; set; }

    /// <summary>Ordered learned skill versions, absent on old hunting records.</summary>
    public int[] skillIds
    { get; set; }

    /// <summary>Local normalized combat rating for roster display and fast deployment.</summary>
    public long power
    { get; set; }

    /// <summary>Ungeared attack at this level and star in original absolute units.</summary>
    public int baseAttack
    { get; set; }

    /// <summary>Ungeared health at this level and star in original absolute units.</summary>
    public int baseHealth
    { get; set; }

    /// <summary>Ungeared armor at this level and star in original absolute units.</summary>
    public int baseArmor
    { get; set; }

    /// <summary>Original absolute attack provided by all equipped slots.</summary>
    public int equipmentAttack
    { get; set; }

    /// <summary>Original absolute health provided by all equipped slots.</summary>
    public int equipmentHealth
    { get; set; }

    /// <summary>Original absolute armor provided by all equipped slots.</summary>
    public int equipmentArmor
    { get; set; }

    /// <summary>Equipment instances that produced these values.</summary>
    public long[] equipmentIds
    { get; set; } = Array.Empty<long>();
}
