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

    /// <summary>Applies the mapped total attribute addition once to base plus equipment.</summary>
    /// <param name="heroId">Hero configuration identity.</param>
    /// <param name="level">Level in the original level group.</param>
    /// <param name="star">Star in the original star group.</param>
    /// <param name="attributeId">Original attribute key.</param>
    /// <param name="equipment">Absolute equipment contribution before addition.</param>
    /// <returns>Original units truncated after applying basis points.</returns>
    public static int ReadBase(int heroId, int level, int star, int attributeId, int equipment = 0)
    {
        var hero = Excel.heroGrowthConfig[heroId];
        var row = Excel.heroLevelConfig[hero.LevelGroup * 1000 + level];
        var bonus = Excel.heroStarConfig[hero.StarGroup * 1000 + star];
        int index = row.AttributeIDs.IndexOf(attributeId);
        int value = checked((index < 0 ? 0 : row.Values[index]) + equipment);
        int points = attributeId == 4100 ? bonus.Attack : attributeId == 4101 ? bonus.Health
            : attributeId == 4107 ? bonus.Armor : 0;

        return checked((int)(value * (1.0 + points / 10000.0)));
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
}
