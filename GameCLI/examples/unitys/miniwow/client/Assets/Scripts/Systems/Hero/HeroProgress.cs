using System;
using System.Linq;
using Config;

/// <summary>Persistent growth independent of temporary combat snapshots.</summary>
public sealed class HeroProgress
{
    /// <summary>Absolute star within the configured group.</summary>
    public int star { get; set; }

    /// <summary>Current level, preserved when the settlement grows.</summary>
    public int level { get; set; }

    /// <summary>Cumulative experience, including thresholds below the current level.</summary>
    public long exp { get; set; }
}

/// <summary>Exact fragment amounts spent at a single ownership or star transition.</summary>
public sealed class HeroReceipt
{
    /// <summary>Resulting absolute star.</summary>
    public int star { get; set; }

    /// <summary>Hero-specific fragments consumed first.</summary>
    public int dedicated { get; set; }

    /// <summary>Opted-in general fragments consumed for the remainder.</summary>
    public int general { get; set; }
}

/// <summary>Experience credited once from an actual completed activity.</summary>
public sealed class HeroExperienceReceipt
{
    /// <summary>Actual participant receiving the experience.</summary>
    public int heroId { get; set; }

    /// <summary>Experience supplied by the activity before the global maximum cap.</summary>
    public long amount { get; set; }

    /// <summary>Experience actually retained after the maximum cap.</summary>
    public long credited { get; set; }

    /// <summary>Level before applying this source.</summary>
    public int previousLevel { get; set; }

    /// <summary>Level after applying this source and current legal gates.</summary>
    public int level { get; set; }
}

/// <summary>Resolves the same growth for village services and newly frozen encounters.</summary>
public sealed partial class HeroEntity
{
    /// <summary>Current absolute star.</summary>
    public int star { get; private set; }

    /// <summary>Current configured level.</summary>
    public int level { get; private set; }

    /// <summary>Reads the current star or the configured acquisition preview.</summary>
    /// <param name="saved">Village snapshot.</param>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <returns>Absolute star.</returns>
    public static int ReadStar(HomeVillageSave saved, int heroId)
    {
        return saved.growth.TryGetValue(heroId, out var progress)
            ? progress.star : Excel.heroGrowthConfig[heroId].InitStar;
    }

    /// <summary>Reads the current level without raising existing owners to the village starting level.</summary>
    /// <param name="saved">Village snapshot.</param>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <returns>Current or preview level.</returns>
    public static int ReadLevel(HomeVillageSave saved, int heroId)
    {
        return saved.growth.TryGetValue(heroId, out var progress)
            ? progress.level : Excel.blacksmithHeroConfig[heroId].BaseLevel;
    }

    /// <summary>Copies only the skill versions available at this star.</summary>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <param name="star">Actual or preview star.</param>
    /// <returns>Ordered skill identities detached from configuration.</returns>
    public static int[] ReadSkills(int heroId, int star)
    {
        return Excel.heroSkillMapConfig[heroId * 1000 + star].Skills.ToArray();
    }

    /// <summary>Reads the current settlement limit without lowering an existing owner's level.</summary>
    /// <param name="saved">Current village candidate.</param>
    /// <param name="heroId">Actual growth identity.</param>
    /// <returns>Current legal level ceiling.</returns>
    public static int ReadLevelLimit(HomeVillageSave saved, int heroId)
    {
        var hero = Excel.heroGrowthConfig[heroId];
        int settlementLevel = Math.Max(1, saved.settlementLevel);

        return Math.Min(hero.MaxLevel, Excel.homeSettlementConfig[settlementLevel].HeroMaxLevel);
    }

    /// <summary>Checks the original current-row building prerequisite before crossing its threshold.</summary>
    /// <param name="saved">Current village candidate.</param>
    /// <param name="row">Current level's original requirement.</param>
    /// <returns>Whether the original configured building requirement has actually been met.</returns>
    public static bool MeetsLevelBuilding(HomeVillageSave saved, HeroLevel row)
    {
        if (row.NeedBuildingType == Excel.heroGrowthSettingConfig[1].NeedBuildingVillageType)
            return Math.Max(1, saved.settlementLevel) >= row.NeedBuildingLevel;

        return row.NeedBuildingType == 0 || row.NeedBuildingLevel <= 0
            || saved.buildings.TryGetValue(row.NeedBuildingType, out int actual)
                && actual >= row.NeedBuildingLevel;
    }

    /// <summary>Applies the mapped total attribute addition once to base plus equipment.</summary>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <param name="level">Level in the original level group.</param>
    /// <param name="star">Star in the original star group.</param>
    /// <param name="attributeId">Original attribute key.</param>
    /// <param name="equipment">Absolute equipment contribution before addition.</param>
    /// <param name="equipmentBonus">Combined equipment basis points before rounding.</param>
    /// <returns>Original units truncated after applying basis points.</returns>
    public static int ReadBase(int heroId, int level, int star, int attributeId, int equipment = 0,
        int equipmentBonus = 0)
    {
        var hero = Excel.heroGrowthConfig[heroId];
        var row = Excel.heroLevelConfig[hero.LevelGroup * 1000 + level];
        var bonus = Excel.heroStarConfig[hero.StarGroup * 1000 + star];
        int index = row.AttributeIDs.IndexOf(attributeId);
        int value = checked((index < 0 ? 0 : row.Values[index]) + equipment);
        int points = attributeId == 4100 ? bonus.Attack : attributeId == 4101 ? bonus.Health
            : attributeId == 4107 ? bonus.Armor : 0;

        return checked((int)((long)value * (10000 + points + equipmentBonus) / 10000));
    }

    /// <summary>Credits a validated source on the caller's existing atomic village transaction.</summary>
    /// <param name="saved">Detached candidate committed by the activity owner.</param>
    /// <param name="heroId">Actual participating owner.</param>
    /// <param name="sourceId">Permanent activity receipt, stable across retries and presentation.</param>
    /// <param name="amount">Positive experience provided by that activity's actual result.</param>
    /// <returns>Whether this source was newly accepted.</returns>
    internal static bool GrantExperience(HomeVillageSave saved, int heroId, string sourceId, long amount)
    {
        if (amount <= 0 || string.IsNullOrEmpty(sourceId) || !saved.growth.TryGetValue(heroId, out var progress)
            || heroId != saved.heroId && !saved.recruit.heroes.Contains(heroId))
            return false;

        string key = heroId + ":" + sourceId;
        if (saved.heroExperienceReceipts.ContainsKey(key))
            return false;

        var hero = Excel.heroGrowthConfig[heroId];
        long ceiling = Excel.heroLevelConfig[hero.LevelGroup * 1000 + hero.MaxLevel - 1].CostValue;
        long available = Math.Max(0, ceiling - progress.exp);
        long credited = Math.Min(available, amount);
        int previousLevel = progress.level;
        progress.exp = checked(progress.exp + credited);
        AdvanceLevel(saved, heroId, progress);

        var receipt = new HeroExperienceReceipt
        {
            heroId = heroId,
            amount = amount,
            credited = credited,
            previousLevel = previousLevel,
            level = progress.level
        };

        saved.heroExperienceReceipts.Add(key, receipt);

        return true;
    }

    /// <summary>Consumes only already-earned experience after legal settlement or building changes.</summary>
    /// <param name="saved">Detached village candidate with its latest committed prerequisites.</param>
    /// <returns>Whether at least one level changed.</returns>
    internal static bool AdvanceEarnedExperience(HomeVillageSave saved)
    {
        bool changed = false;
        foreach (var entry in saved.growth)
            changed |= AdvanceLevel(saved, entry.Key, entry.Value);

        return changed;
    }

    /// <summary>Initializes only missing owners. Existing saves predate settlement starting levels.</summary>
    /// <param name="saved">Village candidate before health projection.</param>
    /// <param name="legacy">Whether restoring pre-growth owners.</param>
    /// <returns>Whether any new records must be saved.</returns>
    internal static bool InitializeGrowth(HomeVillageSave saved, bool legacy)
    {
        bool changed = false;
        foreach (int id in saved.recruit.heroes.Append(saved.heroId))
        {
            if (id <= 0 || saved.growth.ContainsKey(id))
                continue;

            var hero = Excel.heroGrowthConfig[id];
            int start = Excel.blacksmithHeroConfig[id].BaseLevel;
            if (!legacy && Excel.homeSettlementConfig.TryGetValue(saved.settlementLevel, out var settlement))
                start = Math.Min(hero.MaxLevel, Math.Min(settlement.HeroMaxLevel, settlement.HeroInitLevel));

            var progress = new HeroProgress {
                star = hero.InitStar,
                level = start,
                exp = start == 1 ? 0 : Excel.heroLevelConfig[hero.LevelGroup * 1000 + start - 1].CostValue
            };

            saved.growth.Add(id, progress);
            changed = true;
        }

        return changed;
    }

    /// <summary>Crosses cumulative thresholds while preserving actual health and all unrelated state.</summary>
    /// <param name="saved">Detached transaction with actual prerequisite owners.</param>
    /// <param name="heroId">Owned hero being advanced.</param>
    /// <param name="progress">Growth record in the same candidate.</param>
    /// <returns>Whether its level changed.</returns>
    private static bool AdvanceLevel(HomeVillageSave saved, int heroId, HeroProgress progress)
    {
        int before = progress.level;
        int limit = ReadLevelLimit(saved, heroId);
        int group = Excel.heroGrowthConfig[heroId].LevelGroup;
        while (progress.level < limit)
        {
            var row = Excel.heroLevelConfig[group * 1000 + progress.level];
            if (row.CostValue <= 0 || progress.exp < row.CostValue || !MeetsLevelBuilding(saved, row))
                break;

            progress.level++;
        }

        return progress.level != before;
    }
}
