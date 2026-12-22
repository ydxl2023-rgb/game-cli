using System;
using System.Linq;
using Config;

/// <summary>Detached display projection of one hero, including the next star preview.</summary>
public sealed class HeroCard
{
    /// <summary>Stable hero identity.</summary>
    public int heroId { get; private set; }

    /// <summary>Original profession.</summary>
    public int profession { get; private set; }

    /// <summary>Original rarity.</summary>
    public int quality { get; private set; }

    /// <summary>Original display priority.</summary>
    public int sort { get; private set; }

    /// <summary>Owned star or zero when locked.</summary>
    public int star { get; private set; }

    /// <summary>Current level.</summary>
    public int level { get; private set; }

    /// <summary>Experience within the current threshold.</summary>
    public int exp { get; private set; }

    /// <summary>Experience interval for this level.</summary>
    public int nextExp { get; private set; }

    /// <summary>Original hero maximum, independent of the temporary settlement ceiling.</summary>
    public int maxLevel { get; private set; }

    /// <summary>Current legal settlement ceiling.</summary>
    public int levelLimit { get; private set; }

    /// <summary>Whether the hero has reached its original final level.</summary>
    public bool maximumLevel { get; private set; }

    /// <summary>Whether earned experience is waiting for an actual prerequisite change.</summary>
    public bool levelBlocked { get; private set; }

    /// <summary>Configured star limit.</summary>
    public int maxStar { get; private set; }

    /// <summary>Current row fragment cost.</summary>
    public int cost { get; private set; }

    /// <summary>Available dedicated fragments.</summary>
    public int chips { get; private set; }

    /// <summary>Available general fragments.</summary>
    public int general { get; private set; }

    /// <summary>Dedicated activation requirement.</summary>
    public int unlockCost { get; private set; }

    /// <summary>General fragment identity.</summary>
    public int generalId { get; private set; }

    /// <summary>Dedicated fragment identity.</summary>
    public int chipId { get; private set; }

    /// <summary>Settlement capacity.</summary>
    public int maxDeploy { get; private set; }

    /// <summary>Current attack bonus in basis points.</summary>
    public int bonus { get; private set; }

    /// <summary>Next attack bonus in basis points.</summary>
    public int nextBonus { get; private set; }

    /// <summary>Local normalized combat rating.</summary>
    public long power { get; private set; }

    /// <summary>Current formation membership.</summary>
    public bool deployed { get; private set; }

    /// <summary>Localized display name.</summary>
    public string name { get; private set; }

    /// <summary>Source half portrait.</summary>
    public string portrait { get; private set; }

    /// <summary>Worn instances from the same detached projection as combat values.</summary>
    public BlacksmithEquipment[] equipment
    { get; private set; }

    /// <summary>Committed affix sums keyed by source attribute.</summary>
    public System.Collections.Generic.IReadOnlyDictionary<int, int> modifiers
    { get; private set; }

    /// <summary>Detached inventory used to preview current enhancement costs.</summary>
    public System.Collections.Generic.IReadOnlyDictionary<int, long> inventory
    { get; private set; }

    /// <summary>Actual exploration gate for enhancement.</summary>
    public bool enhancementUnlocked
    { get; private set; }

    /// <summary>Health, attack and armor including equipment.</summary>
    public long[] attributes { get; private set; }

    /// <summary>Next star projection in the same units.</summary>
    public long[] nextAttributes { get; private set; }

    /// <summary>Learned versions.</summary>
    public Config.HeroAbility[] skills { get; private set; }

    /// <summary>Next star versions.</summary>
    public Config.HeroAbility[] nextSkills { get; private set; }

    /// <summary>All versions in unlock order.</summary>
    public Config.HeroAbility[] allSkills { get; private set; }

    /// <summary>Projects grouped attributes only when the player opens the details.</summary>
    public HeroStat[] stats
    { get { return HeroStat.Capture(this); } }

    /// <summary>Projects a single card without creating a new owner.</summary>
    /// <param name="saved">Detached village state.</param>
    /// <param name="hero">Source growth parameters.</param>
    /// <param name="roster">Current deployed slots.</param>
    private HeroCard(HomeVillageSave saved, HeroGrowth hero, BattleDeploymentSave roster)
    {
        heroId = hero.ID;
        var definition = Excel.blacksmithHeroConfig[heroId];
        profession = definition.Trade;
        quality = hero.Quality;
        sort = hero.Sort;
        name = CommonText.Get(definition.NameTextID);
        portrait = hero.Portrait;
        maxStar = hero.MaxStar;
        maxDeploy = BattleDeploymentEntity.Capacity(saved);
        deployed = roster.slots.Any(slot => slot.ownedHeroId == heroId);
        chipId = hero.ChipID;
        generalId = hero.GeneralFragment;
        unlockCost = hero.UnlockChip;
        saved.items.TryGetValue(chipId, out long stock);
        saved.items.TryGetValue(generalId, out long shared);
        chips = (int)Math.Min(stock, int.MaxValue);
        general = (int)Math.Min(shared, int.MaxValue);
        var explore = Oathx.Entity.XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        enhancementUnlocked = explore.IsAreaUnlocked(saved, Excel.blacksmithSettingConfig[60002].EnhanceMapID);

        star = saved.growth.TryGetValue(heroId, out var progress) ? progress.star : 0;
        int preview = star == 0 ? hero.InitStar : star;
        int following = Math.Min(maxStar, preview + 1);
        var current = Excel.heroStarConfig[hero.StarGroup * 1000 + preview];
        cost = current.CostValue;
        bonus = current.Attack;
        nextBonus = Excel.heroStarConfig[hero.StarGroup * 1000 + following].Attack;
        level = HeroEntity.ReadLevel(saved, heroId);
        maxLevel = hero.MaxLevel;
        levelLimit = HeroEntity.ReadLevelLimit(saved, heroId);
        maximumLevel = level >= maxLevel;
        int levelKey = hero.LevelGroup * 1000 + level;
        int threshold = level == 1 ? 0 : Excel.heroLevelConfig[levelKey - 1].CostValue;
        var levelRow = Excel.heroLevelConfig[levelKey];
        nextExp = maximumLevel ? 0 : Math.Max(0, levelRow.CostValue - threshold);
        exp = progress == null || maximumLevel ? 0
            : (int)Math.Min(int.MaxValue, Math.Max(0, progress.exp - threshold));
        levelBlocked = progress != null && !maximumLevel && progress.exp >= levelRow.CostValue
            && (level >= levelLimit || !HeroEntity.MeetsLevelBuilding(saved, levelRow));

        var actual = BlacksmithEntity.CaptureAttributes(saved, heroId, preview);
        equipment = actual.equipment;
        modifiers = actual.modifiers;
        var next = BlacksmithEntity.CaptureAttributes(saved, heroId, following);
        attributes = Totals(actual);
        nextAttributes = Totals(next);
        power = actual.power;
        skills = actual.skillIds.Select(id => Excel.heroAbilityConfig[id]).ToArray();
        nextSkills = next.skillIds.Select(id => Excel.heroAbilityConfig[id]).ToArray();
        allSkills = Enumerable.Range(1, maxStar).SelectMany(value => HeroEntity.ReadSkills(heroId, value))
            .Distinct().Select(id => Excel.heroAbilityConfig[id]).ToArray();
    }

    /// <summary>Builds the original roster from one coherent village snapshot.</summary>
    /// <param name="village">Owner of the current roster.</param>
    /// <returns>Owned and locked cards with stable identities.</returns>
    public static HeroCard[] Capture(HomeVillageEntity village)
    {
        return village.CaptureHeroCards();
    }

    /// <summary>Projects each hero from one roster and one inventory copy.</summary>
    /// <param name="saved">Current village, read only during the call.</param>
    /// <param name="roster">Independent ordered slots.</param>
    /// <returns>Cards with detached inventory and equipment.</returns>
    internal static HeroCard[] Build(HomeVillageSave saved, BattleDeploymentSave roster)
    {
        var items = VillageCopy.Copy(saved.items);

        return Excel.heroGrowthConfig.Values.Select(hero =>
            new HeroCard(saved, hero, roster) { inventory = items }).ToArray();
    }

    /// <summary>Combines the already scaled components exactly once.</summary>
    /// <param name="value">Original-unit combat projection.</param>
    /// <returns>Health, attack and armor in display order.</returns>
    private static long[] Totals(BlacksmithAttributes value)
    {
        return new long[] {
            value.baseHealth + value.equipmentHealth,
            value.baseAttack + value.equipmentAttack,
            value.baseArmor + value.equipmentArmor
        };
    }
}
