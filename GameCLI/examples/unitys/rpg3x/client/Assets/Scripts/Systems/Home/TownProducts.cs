using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Shared village recipes. Loaded before the battle thread starts.</summary>
public sealed class TownProducts
{
    /// <summary>Kitchen facility.</summary>
    public int inn;

    /// <summary>Pharmacy facility.</summary>
    public int clinic;

    /// <summary>Ingredient vendor.</summary>
    public int shop;

    /// <summary>Settlement currency.</summary>
    public int gold;

    /// <summary>Wild crop available independently of shop opening hours.</summary>
    public TownProduct forage;

    /// <summary>Starting percentage of the hero satiety limit.</summary>
    public int initial;

    /// <summary>Percentage of the current satiety limit spent per game hour.</summary>
    public int perHour;

    /// <summary>Additional percentage spent per game hour in combat.</summary>
    public int extraCombat;

    /// <summary>Threshold for eating outside regular hours.</summary>
    public int hungry;

    /// <summary>Start hunger at this percentage.</summary>
    public int starve;

    /// <summary>Minimum satiety for the energy buff.</summary>
    public int energized;

    /// <summary>Energy attack bonus in percent.</summary>
    public int energyAttack;

    /// <summary>Energy defense bonus in percent.</summary>
    public int energyDefense;

    /// <summary>Eating animation time in simulation seconds.</summary>
    public float eatSeconds;

    /// <summary>Automatic dose thresholds in percent.</summary>
    public int medicineHp;
    public int medicineMp;

    /// <summary>Minimum game minutes between doses for one hero.</summary>
    public int medicineCooldown;

    /// <summary>All finished goods keyed by recipe, independent of facility stock.</summary>
    [JsonIgnore]
    public readonly Dictionary<int, TownProduct> products = new Dictionary<int, TownProduct>();

    /// <summary>Clear hunger at this percentage.</summary>
    public int weak;

    /// <summary>Attack reduction in percent.</summary>
    public int penalty;

    /// <summary>Maximum health lost per starvation pulse in percent.</summary>
    public int starveDamage;

    /// <summary>Game minutes between starvation pulses.</summary>
    public int starveMinutes;

    /// <summary>Delay before returning to the inn in game minutes.</summary>
    public int retry;

    /// <summary>Vendor stock.</summary>
    public TownIngredient[] materials;

    /// <summary>Fixed sale sizes indexed by order ID, independent of the inventory key.</summary>
    [JsonIgnore]
    public readonly Dictionary<int, TownOffer> offers = new Dictionary<int, TownOffer>();

    /// <summary>Recipes available at the inn.</summary>
    public TownProduct[] foods;

    /// <summary>Recipes available at the clinic.</summary>
    public TownProduct[] medicines;

    /// <summary>Catalog shared with the loaded profile.</summary>
    public static TownProducts current { get; private set; }

    /// <summary>Validate the exported catalog at login.</summary>
    /// <returns>Validated catalog.</returns>
    public static TownProducts Read()
    {
        var rules = JsonConvert.DeserializeObject<TownProducts>(
            Config.Excel.propConstById(Config.Excel.CONST_TOWN_PRODUCTS).Value);
        foreach (var part in rules.materials)
        {
            if (part.stackLimit <= 0 || part.id <= 0 || part.price <= 0 || part.packId <= 0 || part.packSize < 2
                || string.IsNullOrWhiteSpace(part.unit) || string.IsNullOrWhiteSpace(part.packUnit))
                throw new InvalidOperationException("Invalid merchant material " + part.name);

            rules.offers.Add(part.id, new TownOffer(part, 1, part.unit));
            rules.offers.Add(part.packId, new TownOffer(part, part.packSize, part.packUnit));
        }

        var ids = rules.offers.Keys.ToHashSet();
        if (rules.starve <= 0 || rules.starve >= rules.weak || rules.weak >= rules.energized
            || rules.energized > 100 || rules.eatSeconds <= 0)
            throw new InvalidOperationException("Invalid nutrition thresholds");

        if (rules.medicineHp <= 0 || rules.medicineHp >= 100 || rules.medicineMp <= 0
            || rules.medicineMp >= 100 || rules.medicineCooldown <= 0)
            throw new InvalidOperationException("Invalid medicine thresholds");

        foreach (var item in rules.foods.Concat(rules.medicines))
        {
            if (item.stackLimit <= 0 || item.price <= 0 || item.bagId <= 0 || !ids.Add(item.bagId)
                || (rules.foods.Contains(item) ? item.satiety <= 0 : item.hp <= 0 && item.mp <= 0 && item.cleanse == null))
                throw new InvalidOperationException("Invalid product " + item.name);

            if (!ids.Add(item.id) || item.costs.Length == 0 || item.seconds <= 0
                || item.costs.Any(cost => cost.number <= 0 || !rules.materials.Any(part => part.id == cost.id))
                || item.costs.Select(cost => cost.id).Distinct().Count() != item.costs.Length)
                throw new InvalidOperationException("Invalid recipe " + item.name);

            rules.products.Add(item.id, item);
        }

        current = rules;

        return rules;
    }

    /// <summary>Look up consumables by the bag identity used by loot and purchases.</summary>
    public TownProduct BagProduct(int id)
    {
        foreach (var item in products.Values)
        {
            if (item.bagId == id)
                return item;
        }

        return null;
    }

    /// <summary>Resolve the product list for one counter.</summary>
    /// <param name="facility">Visited facility identity.</param>
    /// <returns>Matching recipes or an empty list.</returns>
    public TownProduct[] Menu(int facility)
    {
        if (facility == inn)
            return foods;

        return facility == clinic ? medicines : Array.Empty<TownProduct>();
    }

    /// <summary>Format configured effects in gameplay units.</summary>
    internal static string Describe(TownProduct item)
    {
        var parts = new List<string>();
        if (item.satiety > 0)
            parts.Add($"饱食度 +{item.satiety}");

        if (item.hp > 0)
            parts.Add($"生命 +{item.hp}%");

        if (item.mp > 0)
            parts.Add($"法力 +{item.mp}%");

        if (item.cleanse != null)
            parts.Add("驱散一项可解除的负面效果");

        if (item.stat != 0)
        {
            string stat = item.stat switch { 502 => "移速", 505 => "敏捷", 507 => "耐力", 525 => "护甲", _ => "属性" };
            parts.Add($"{stat} +{item.bonus}%（{item.hours} 游戏小时）");
        }

        return string.Join("，", parts);
    }

    /// <summary>List the recipes sharing a material balance.</summary>
    internal string Uses(int id)
    {
        return string.Join("、", foods.Concat(medicines)
            .Where(value => value.costs.Any(cost => cost.id == id)).Select(value => value.name));
    }

    /// <summary>Find a vendor entry by resource identity.</summary>
    /// <param name="id">Resource identity.</param>
    /// <returns>Material or null.</returns>
    public TownIngredient Ingredient(int id)
    {
        return Array.Find(materials, item => item.id == id);
    }
}

/// <summary>One purchasable material.</summary>
public sealed class TownIngredient
{
    /// <summary>Maximum number of units in one inventory slot.</summary>
    public int stackLimit;

    /// <summary>Resource identity.</summary>
    public int id;

    /// <summary>Gold per unit.</summary>
    public int price;

    /// <summary>Display name.</summary>
    public string name;

    /// <summary>Counting unit shared by recipes and inventory.</summary>
    public string unit;

    /// <summary>Order ID for a full package.</summary>
    public int packId;

    /// <summary>Package label on the shelf.</summary>
    public string packUnit;

    /// <summary>Base units delivered in one package.</summary>
    public int packSize;
}

/// <summary>One fixed purchase backed by a single material balance.</summary>
public sealed class TownOffer
{
    /// <summary>Inventory entry shared by every size.</summary>
    public readonly TownIngredient material;

    /// <summary>Units credited per sale.</summary>
    public readonly int count;

    /// <summary>Total charge in gold.</summary>
    public readonly int price;

    /// <summary>Unit shown in the shelf's size column.</summary>
    public readonly string sizeLabel;

    /// <summary>Caption including the sale unit.</summary>
    public readonly string title;

    /// <summary>Match either a single item or a pack to the current shopping objective.</summary>
    public bool MatchesTask(int taskId, int shop)
    {
        if (taskId == 0)
            return false;

        var task = Config.Excel.taskConfig[taskId];
        return task.Condition == "PurchaseItem" && TaskParameters.Definition(taskId).facilityId == shop
            && task.Rewards.Count > 0 && task.Rewards[0].Id == material.id && count >= task.Rewards[0].Num;
    }

    /// <summary>Spend reserved gold only on the quantity requested by this objective.</summary>
    public long ReservedGold(long reserve, int purchaseTask)
    {
        if (purchaseTask == 0)
            return reserve;

        return Math.Max(0, reserve - material.price * Config.Excel.taskConfig[purchaseTask].Rewards[0].Num);
    }

    /// <summary>Build one offer from a configured unit or package.</summary>
    public TownOffer(TownIngredient material, int count, string unit)
    {
        this.material = material;
        this.count = count;
        price = checked(material.price * count);
        sizeLabel = $"1{unit}";
        title = $"{material.name} · {sizeLabel}";
    }
}

/// <summary>Output per order and effects per serving.</summary>
public sealed class TownProduct
{
    /// <summary>Maximum number of units in one inventory slot.</summary>
    public int stackLimit;

    /// <summary>Purchased portion, separate from kitchen stock.</summary>
    public int bagId;

    /// <summary>Gold per portion.</summary>
    public int price;

    /// <summary>Wild plants retain their slots while fruit regrows.</summary>
    public CampfireRules.Point[] sites;

    /// <summary>Time from harvest to ripening in village minutes.</summary>
    public int regrowMinutes;

    /// <summary>Reach of the harvesting action.</summary>
    public float radius;

    /// <summary>Resource identity.</summary>
    public int id;

    /// <summary>Points restored by a portion.</summary>
    public int satiety;

    /// <summary>Maximum health restored in percent.</summary>
    public int hp;

    /// <summary>Maximum mana restored in percent.</summary>
    public int mp;

    /// <summary>Property modified by a meal.</summary>
    public int stat;

    /// <summary>Property increase in percent.</summary>
    public int bonus;

    /// <summary>In-game duration of the bonus.</summary>
    public int hours;

    /// <summary>Real seconds per batch.</summary>
    public int seconds = 3;

    /// <summary>Display name.</summary>
    public string name;

    /// <summary>Display category.</summary>
    public string group;

    /// <summary>Ingredients consumed per batch.</summary>
    public TaskResource[] costs;

    /// <summary>Only repeat a story recipe when its ingredients match ordinary production.</summary>
    public bool Matches(IReadOnlyList<TaskResource> ingredients)
    {
        return costs.Length == ingredients.Count && costs.All(cost =>
            ingredients.Any(item => item.id == cost.id && item.number == cost.number));
    }

    /// <summary>Ordered hostile effects eligible for removal.</summary>
    public int[] cleanse;
}
