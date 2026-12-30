using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>
/// Owns the player's out-of-battle heroes, resources and chapter progress.
/// </summary>
[Initialize]
public sealed class MasterEntity : XEntity
{
    /// <summary>Unposted shortage notice outside the foreground quest.</summary>
    internal bool kitchenRequest { get; set; }

    /// <summary>Latest committed daily village accounts.</summary>
    internal TownAccounts accounts { get; set; }

    /// <summary>Inventory shared by every owned hero.</summary>
    public BagEntity bag { get; } = new BagEntity();

    /// <summary>Merge one committed kill batch without replacing existing hero handles.</summary>
    /// <param name="rewards">Absolute totals from the local server.</param>
    /// <returns>Hero identities that advanced in level.</returns>
    public List<int> ApplyRewards(KillRewards rewards)
    {
        var promoted = new List<int>();
        foreach (var progress in rewards.heroes)
        {
            var hero = heros[progress.heroId];
            if (hero.level < progress.level)
                promoted.Add(hero.heroId);

            hero.ApplyProgress(progress);
        }

        if (rewards.bag != null)
            bag.Restore(rewards.bag);

        foreach (var balance in rewards.lootBalances)
            ApplyBalance(balance);

        ApplyBalance(rewards.balance);
        revision = rewards.revision;

        return promoted;
    }

    /// <summary>Restore one committed talent tree without replacing other heroes.</summary>
    /// <param name="response">Authoritative roster update.</param>
    /// <returns>True when a newer revision was applied.</returns>
    public bool ApplyTalent(TalentResponse response)
    {
        if (response.revision <= revision)
            return false;

        var hero = heros[response.hero.heroId];
        hero.Restore(response.hero);
        hero.dirty = false;
        revision = response.revision;

        return true;
    }

    /// <summary>Apply one server transaction without replacing the roster.</summary>
    public bool ApplyBag(BagResponse response)
    {
        if (response.revision <= revision)
            return false;

        var hero = heros[response.hero.heroId];
        hero.Restore(response.hero);
        hero.dirty = false;
        bag.Restore(response.bag);
        resources = new Dictionary<int, long>(response.resources);
        revision = response.revision;

        return true;
    }

    /// <summary>Server orders sorted by completion time.</summary>
    private List<ProductionData> production = new List<ProductionData>();

    /// <summary>Owned committed checkpoint, detached from protocol buffers.</summary>
    private HomeWorldCheckpoint worldCheckpoint;

    /// <summary>Permanent facility unlocks independent of world health.</summary>
    private HashSet<int> unlockedFacilities = new HashSet<int>();

    /// <summary>Persistent building entities indexed by authored identity.</summary>
    private readonly Dictionary<int, BuildingEntity> buildings = new Dictionary<int, BuildingEntity>();

    /// <summary>Check the saved defense outcome without cloning the entire world each tick.</summary>
    public bool HasDefended(int taskId)
    {
        return worldCheckpoint?.defenseTaskId == taskId && !worldCheckpoint.monsters.Any(enemy => enemy.defenseMember);
    }

    /// <summary>Read committed casualties without cloning the whole village.</summary>
    internal IReadOnlyList<HeroDeath> casualties => worldCheckpoint?.deaths;

    /// <summary>Independent copy of the latest committed Home checkpoint.</summary>
    public HomeWorldCheckpoint homeWorld
    {
        get
        {
            return CopyWorld(worldCheckpoint);
        }
        set
        {
            worldCheckpoint = CopyWorld(value);
            if (worldCheckpoint != null)
            {
                foreach (var pair in worldCheckpoint.nutrition)
                {
                    if (heros.TryGetValue(pair.Key, out var hero))
                        hero.nutrition = pair.Value;
                }
            }

            foreach (var building in buildings.Values)
                building.Destroy();

            buildings.Clear();
            if (worldCheckpoint != null)
            {
                foreach (var record in worldCheckpoint.buildings)
                {
                    var building = new BuildingEntity();
                    building.Apply(record);
                    buildings.Add(record.buildingId, building);
                }
            }
        }
    }

    /// <summary>Owned main task progression.</summary>
    public TaskEntity tasks
    { get; private set; } = new TaskEntity();

    /// <summary>
    /// Owned heroes indexed by persistent roster identity.
    /// </summary>
    private Dictionary<int, HeroEntity> heros = new Dictionary<int, HeroEntity>();

    /// <summary>
    /// Player resource quantities.
    /// </summary>
    private Dictionary<int, long> resources = new Dictionary<int, long>();

    /// <summary>Crop maturity by occupied plot.</summary>
    public Dictionary<int, long> crops { get; private set; } = new Dictionary<int, long>();

    /// <summary>
    /// Independent chapter progress records.
    /// </summary>
    private Dictionary<int, ChapterData> chapters = new Dictionary<int, ChapterData>();

    /// <summary>Apply the committed room checkpoint separately from the story reward.</summary>
    internal void UpdateChapter(ChapterData chapter)
    {
        chapters[chapter.chapterId] = CopyChapter(chapter);
    }

    /// <summary>
    /// Persistent player identity.
    /// </summary>
    public int pid
    { get; private set; }

    /// <summary>
    /// Current player VIP level.
    /// </summary>
    public int vip
    { get; private set; }

    /// <summary>
    /// Persistent identity of the manually controlled Home hero.
    /// </summary>
    public int mainHeroId
    { get; private set; }

    /// <summary>
    /// Last applied authoritative player revision.
    /// </summary>
    public long revision
    { get; private set; }

    /// <summary>
    /// Whether the stored player originated from an imported legacy save.
    /// </summary>
    public bool importedLegacy
    { get; private set; }

    /// <summary>
    /// Whether the original import recovered a backup.
    /// </summary>
    public bool recoveredFromBackup
    { get; private set; }

    /// <summary>Check a committed facility unlock.</summary>
    /// <param name="id">Facility identity.</param>
    /// <returns>Whether the facility has been unlocked.</returns>
    public bool IsFacilityUnlocked(int id)
    {
        return unlockedFacilities.Contains(id);
    }

    /// <summary>Capture detached permanent unlocks.</summary>
    /// <returns>Ordered facility identities.</returns>
    public List<int> GetUnlockedFacilities()
    {
        return unlockedFacilities.OrderBy(value => value).ToList();
    }

    /// <summary>
    /// Initialize the complete player graph from the successful login reply.
    /// </summary>
    /// <param name="data">Detached server snapshot.</param>
    /// <returns>True when the complete snapshot was accepted.</returns>
    public bool ApplyData(MasterData data)
    {
        if (data.pid <= 0 || data.revision <= 0)
            throw new InvalidOperationException("Player identity and revision must be positive.");
        if (data.pid == pid && data.revision < revision)
            return false;

        var nextHeros = new Dictionary<int, HeroEntity>();
        var nextResources = new Dictionary<int, long>(data.resources);
        var nextChapters = data.chapters.ToDictionary(pair => pair.Key, pair => CopyChapter(pair.Value));
        try
        {
            foreach (var snapshot in data.heros)
            {
                var hero = new HeroEntity(snapshot);
                hero.dirty = false;
                nextHeros.Add(hero.heroId, hero);
            }

            if (!nextHeros.TryGetValue(data.mainHeroId, out var mainHero) || !mainHero.unlocked)
                throw new InvalidOperationException("The main hero must belong to the unlocked roster.");
        }
        catch
        {
            foreach (var hero in nextHeros.Values)
                hero.Destroy();

            throw;
        }

        foreach (var hero in heros.Values)
            hero.Destroy();

        production = CopyOrders(data.production);
        tasks.Apply(data.tasks);
        unlockedFacilities = new HashSet<int>(data.unlockedFacilities);
        heros = nextHeros;
        homeWorld = data.homeWorld;
        bag.Restore(data.bag);
        resources = nextResources;
        crops = data.crops ?? new Dictionary<int, long>();
        chapters = nextChapters;
        pid = data.pid;
        vip = data.vip;
        mainHeroId = data.mainHeroId;
        revision = data.revision;
        importedLegacy = data.importedLegacy;
        recoveredFromBackup = data.recoveredFromBackup;

        return true;
    }

    /// <summary>Apply task and resource changes without rebuilding live hero handles.</summary>
    /// <param name="response">Committed task result.</param>
    /// <returns>True when this result advances the player revision.</returns>
    public bool ApplyTasks(TaskResponse response)
    {
        if (response.revision <= revision)
            return false;

        if (response.hero != null)
        {
            if (heros.TryGetValue(response.hero.heroId, out var hero))
                hero.Restore(response.hero);
            else
            {
                hero = new HeroEntity(response.hero);
                heros.Add(hero.heroId, hero);
            }

            hero.dirty = false;
        }

        production = CopyOrders(response.production);

        if (response.accounts != null)
            accounts = response.accounts;

        tasks.Apply(response.tasks);
        if (response.bag != null)
            bag.Restore(response.bag);

        if (response.crops != null)
            crops = response.crops;

        unlockedFacilities = new HashSet<int>(response.unlockedFacilities);
        resources = new Dictionary<int, long>(response.resources);
        revision = response.revision;

        return true;
    }

    /// <summary>Find a recruit independently of the main hero and shared character template.</summary>
    /// <param name="recruitTaskId">Recruitment task identity.</param>
    /// <returns>The recruited hero, or null before recruitment.</returns>
    public HeroEntity GetRecruitedHero(int recruitTaskId)
    {
        return recruitTaskId > 0 ? heros.Values.FirstOrDefault(hero => hero.recruitTaskId == recruitTaskId) : null;
    }

    /// <summary>Apply committed skill progression without replacing the live hero.</summary>
    /// <param name="response">Authoritative learning result.</param>
    /// <returns>True when the owned hero accepted the result.</returns>
    public bool ApplySkill(SkillResponse response)
    {
        if (!heros.TryGetValue(response.heroId, out var hero))
            return false;

        hero.SetSkillLevel(response.skillId, response.level);
        revision = Math.Max(revision, response.revision);

        return true;
    }

    /// <summary>
    /// Read owned hero handles in persistent identity order.
    /// </summary>
    /// <returns>An independent array of owned entity references.</returns>
    public HeroEntity[] GetHeros()
    {
        return heros.OrderBy(pair => pair.Key).Select(pair => pair.Value).ToArray();
    }

    /// <summary>
    /// Find a hero by persistent identity.
    /// </summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <returns>The owned hero, or null when absent.</returns>
    public HeroEntity GetHero(int heroId)
    {
        heros.TryGetValue(heroId, out var hero);

        return hero;
    }

    /// <summary>
    /// Find an owned hero without exposing the roster dictionary.
    /// </summary>
    /// <param name="heroId">Persistent roster identity.</param>
    /// <param name="hero">Owned hero when found.</param>
    /// <returns>Whether the roster contains this hero.</returns>
    public bool TryGetHero(int heroId, out HeroEntity hero)
    {
        return heros.TryGetValue(heroId, out hero);
    }

    /// <summary>
    /// Find the first hero using a character configuration.
    /// </summary>
    /// <param name="configurationId">Character configuration identity.</param>
    /// <returns>The matching owned entity, or null.</returns>
    public HeroEntity GetHeroByConfiguration(int configurationId)
    {
        return heros.Values.FirstOrDefault(hero => hero.configurationId == configurationId);
    }

    /// <summary>
    /// Read heroes available for play.
    /// </summary>
    /// <returns>Unlocked owned hero handles.</returns>
    public HeroEntity[] GetUnlockHeros()
    {
        return GetHeros().Where(hero => hero.unlocked).ToArray();
    }

    /// <summary>
    /// Read locked catalog entries in the roster.
    /// </summary>
    /// <returns>Locked owned hero handles.</returns>
    public HeroEntity[] GetLockHeros()
    {
        return GetHeros().Where(hero => !hero.unlocked).ToArray();
    }

    /// <summary>Apply a server-confirmed resource total.</summary>
    /// <param name="balance">Absolute balance after production.</param>
    public void ApplyBalance(TaskResource balance)
    {
        resources[balance.id] = balance.number;
    }

    /// <summary>
    /// Read a player resource quantity.
    /// </summary>
    /// <param name="configurationId">Resource configuration identity.</param>
    /// <returns>The stored quantity, or zero when absent.</returns>
    public long GetResourceValue(int configurationId)
    {
        resources.TryGetValue(configurationId, out var number);

        return number;
    }

    /// <summary>
    /// Read detached player resources.
    /// </summary>
    /// <returns>Independent resource quantities.</returns>
    public Dictionary<int, long> GetResources()
    {
        return new Dictionary<int, long>(resources);
    }

    /// <summary>
    /// Read detached chapter progress.
    /// </summary>
    /// <returns>Chapter snapshots ordered by configuration identity.</returns>
    public ChapterData[] GetChapters()
    {
        return chapters.OrderBy(pair => pair.Key).Select(pair => CopyChapter(pair.Value)).ToArray();
    }

    /// <summary>
    /// Find chapter progress by configuration identity.
    /// </summary>
    /// <param name="chapterId">Chapter configuration identity.</param>
    /// <returns>A detached chapter record, or null.</returns>
    public ChapterData GetChapterById(int chapterId)
    {
        return chapters.TryGetValue(chapterId, out var chapter) ? CopyChapter(chapter) : null;
    }

    /// <summary>Reserve the balance needed to finish outstanding tasks.</summary>
    /// <param name="resourceId">Resource to protect.</param>
    /// <returns>Minimum required balance.</returns>
    public long GetTaskReserve(int resourceId)
    {
        return TaskParameters.GetReserve(tasks.Capture(), resourceId);
    }

    /// <summary>Find the active recipe even after the player leaves the kitchen.</summary>
    public int GetProductionRecipe(int facilityId)
    {
        foreach (var order in production)
        {
            if (order.facilityId == facilityId && order.finishAt > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                return order.taskId;
        }

        return 0;
    }

    /// <summary>Resolve queued counter and task recipes in server completion order.</summary>
    public IEnumerable<(int product, int seconds, long finish)> GetProductionOrders(int facilityId, long now)
    {
        foreach (var order in production)
        {
            if (order.facilityId != facilityId || order.finishAt <= now)
                continue;

            if (order.taskId < 0)
            {
                var product = Array.Find(TownProducts.current.Menu(facilityId), item => item.id == -order.taskId);
                yield return (product.id, product.seconds, order.finishAt);

                continue;
            }

            var recipe = TaskParameters.Definition(order.taskId);
            int duration = recipe.productionSeconds > 0 ? recipe.productionSeconds : recipe.duration;
            yield return (Config.Excel.taskConfig[order.taskId].Rewards[0].Id, duration, order.finishAt);
        }
    }

    /// <summary>Count orders at one facility.</summary>
    /// <param name="facilityId">Configured facility.</param>
    /// <returns>Pending orders including the active one.</returns>
    public int GetProductionCount(int facilityId)
    {
        return production.Count(order => order.facilityId == facilityId);
    }

    /// <summary>Read the time to the next delivery at a facility.</summary>
    /// <param name="facilityId">Configured facility.</param>
    /// <returns>Remaining seconds, rounded up.</returns>
    public int GetProductionSeconds(int facilityId)
    {
        var order = production.FirstOrDefault(value => value.facilityId == facilityId);
        if (order == null)
            return 0;

        long remaining = order.finishAt - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        return (int)((Math.Max(0, remaining) + 999) / 1000);
    }

    /// <summary>Find the earliest order ready for delivery.</summary>
    /// <returns>Order identity or null when none is due.</returns>
    public ProductionData GetDueProduction()
    {
        if (production.Count == 0 || production[0].finishAt > DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
            return null;

        return CopyOrder(production[0]);
    }

    /// <summary>
    /// Export a detached complete player graph.
    /// </summary>
    /// <returns>Independent progression and nested collections.</returns>
    public MasterData Capture()
    {
        return new MasterData
        {
            bag = bag.Capture(),
            production = CopyOrders(production),
            tasks = tasks.Capture(),
            homeWorld = homeWorld,
            pid = pid,
            vip = vip,
            mainHeroId = mainHeroId,
            revision = revision,
            importedLegacy = importedLegacy,
            recoveredFromBackup = recoveredFromBackup,
            heros = GetHeros().Select(hero => hero.Capture()).ToList(),
            resources = GetResources(),
            crops = new Dictionary<int, long>(crops),
            unlockedFacilities = GetUnlockedFacilities(),
            chapters = GetChapters().ToDictionary(chapter => chapter.chapterId)
        };
    }

    /// <summary>
    /// Release the complete player graph at entity manager shutdown.
    /// </summary>
    public override void Destroy()
    {
        bag.Clear();
        production.Clear();
        tasks.Destroy();
        unlockedFacilities.Clear();
        foreach (var hero in heros.Values)
            hero.Destroy();

        heros.Clear();
        resources.Clear();
        chapters.Clear();
        pid = 0;
        vip = 0;
        mainHeroId = 0;
        kitchenRequest = false;
        accounts = null;
        homeWorld = null;
        revision = 0;
        importedLegacy = false;
        recoveredFromBackup = false;
        base.Destroy();
    }

    /// <summary>Resolve a saved building or initialize a newly authored building.</summary>
    /// <param name="id">Stable authored building identity.</param>
    /// <param name="initialHp">Configured health for a building without a saved record.</param>
    /// <returns>The master-owned persistent building entity.</returns>
    public BuildingEntity GetOrCreateBuilding(int id, Oathx.Battle.Maths.f64 initialHp)
    {
        if (!buildings.TryGetValue(id, out var building))
        {
            building = new BuildingEntity();
            building.Initialize(id, initialHp);
            buildings.Add(id, building);
        }

        return building;
    }

    /// <summary>Detach checkpoint collections from received messages and callers.</summary>
    /// <param name="source">Saved world state, or null before the first save.</param>
    /// <returns>Independent checkpoint graph.</returns>
    private static HomeWorldCheckpoint CopyWorld(HomeWorldCheckpoint source)
    {
        if (source == null)
            return null;

        var result = new HomeWorldCheckpoint
        {
            statistics = source.statistics?.Copy(),
            worldId = source.worldId,
            harvestMinutes = (long[])source.harvestMinutes.Clone(),
            nutrition = source.nutrition.ToDictionary(pair => pair.Key, pair => pair.Value.Copy()),
            meals = new System.Collections.Generic.Dictionary<int, long>(source.meals),
            deaths = source.deaths.ConvertAll(item => item.Copy()),
            fallenHeroes = new System.Collections.Generic.List<int>(source.fallenHeroes),
            elapsedRaw = source.elapsedRaw,
            lumberWorkRaw = source.lumberWorkRaw,
            defenseTaskId = source.defenseTaskId,
            nextSiegeMinute = source.nextSiegeMinute,
            killCount = source.killCount,
            groundLoot = new List<HomeLoot>(source.groundLoot),
            damageRandomState = source.damageRandomState,
            spawnRandomState = source.spawnRandomState
        };

        foreach (var item in source.recoveries)
        {
            result.recoveries.Add(new HeroRecovery
            {
                heroId = item.heroId,
                surgery = item.surgery,
                ticks = item.ticks,
                xRaw = item.xRaw,
                zRaw = item.zRaw,
                hpRaw = item.hpRaw
            });
        }

        foreach (var value in source.events)
        {
            result.events.Add(new WorldEventCheckpoint
            {
                eventId = value.eventId,
                lastMinute = value.lastMinute,
                completed = value.completed
            });
        }

        foreach (var value in source.buildings)
        {
            result.buildings.Add(new WorldBuildingCheckpoint
            {
                buildingId = value.buildingId,
                repairing = value.repairing,
                hpRaw = value.hpRaw
            });
        }

        foreach (var value in source.monsters)
        {
            result.monsters.Add(new WorldMonsterCheckpoint
            {
                actorId = value.actorId,
                characterId = value.characterId,
                campId = value.campId,
                xRaw = value.xRaw,
                yRaw = value.yRaw,
                zRaw = value.zRaw,
                hpRaw = value.hpRaw,
                defenseMember = value.defenseMember,
                targetBuildingId = value.targetBuildingId,
                nightRaider = value.nightRaider,
                hasEnteredVillage = value.hasEnteredVillage
            });
        }

        return result;
    }

    /// <summary>Detach the queue from the protocol snapshot.</summary>
    /// <param name="orders">Server orders.</param>
    /// <returns>Independent queue.</returns>
    private static List<ProductionData> CopyOrders(List<ProductionData> orders)
    {
        return orders.Select(CopyOrder).ToList();
    }

    /// <summary>Copy an order without exposing the entity record.</summary>
    /// <param name="order">Source order.</param>
    /// <returns>Independent order.</returns>
    private static ProductionData CopyOrder(ProductionData order)
    {
        return new ProductionData
        {
            facilityId = order.facilityId,
            taskId = order.taskId,
            finishAt = order.finishAt
        };
    }

    /// <summary>
    /// Copy the scalar chapter progression contract.
    /// </summary>
    /// <param name="chapter">Source progress.</param>
    /// <returns>Independent chapter progress.</returns>
    private static ChapterData CopyChapter(ChapterData chapter)
    {
        return new ChapterData
        {
            chapterId = chapter.chapterId,
            routeSeed = chapter.routeSeed,
            curLayer = chapter.curLayer,
            maxLayer = chapter.maxLayer,
            curLevel = chapter.curLevel
        };
    }
}
