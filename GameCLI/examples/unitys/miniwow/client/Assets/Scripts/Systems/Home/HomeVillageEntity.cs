using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Oathx.Entity;
using UnityEngine;

/// <summary>Configured village operations, distinct from task completion.</summary>
public enum HomeVillageAction
{
    /// <summary>Receives the rescued hero.</summary>
    Recruit = 1,
    /// <summary>Constructs the hospital.</summary>
    Repair,
    /// <summary>Purchases one herb.</summary>
    Purchase,
    /// <summary>Produces one configured batch.</summary>
    Craft,
    /// <summary>Requests hospital attendance.</summary>
    Heal
}

/// <summary>Durable recovery phase; scene movement is recreated from this intent.</summary>
public enum HeroRecoveryPhase
{
    /// <summary>No hospital visit has been requested.</summary>
    Idle,
    /// <summary>The hero is walking to the hospital.</summary>
    Traveling,
    /// <summary>The potion has been consumed and treatment is in progress.</summary>
    Healing,
    /// <summary>Treatment has completed.</summary>
    Complete
}

/// <summary>Atomic local save for village costs, results and reward receipts.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Growth keyed by the same identities as ownership and actual health.</summary>
    public Dictionary<int, HeroProgress> growth
    { get; set; } = new Dictionary<int, HeroProgress>();

    /// <summary>Committed fragment transactions keyed by hero and previous star.</summary>
    public Dictionary<string, HeroReceipt> heroReceipts
    { get; set; } = new Dictionary<string, HeroReceipt>();

    /// <summary>Experience sources committed with the same activity result and actual health.</summary>
    public Dictionary<string, HeroExperienceReceipt> heroExperienceReceipts
    { get; set; } = new Dictionary<string, HeroExperienceReceipt>();

    /// <summary>Calls made while each relative recruitment task was active.</summary>
    public Dictionary<int, long> taskCalls
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Explicit soul-sanctuary queue, durable revival deadlines and completion receipts.</summary>
    public GraveyardSave graveyard
    { get; set; } = new GraveyardSave();

    /// <summary>Unique original-unit integer health; missing owners migrate once from the legacy percentages.</summary>
    public Dictionary<int, long> healthPoints
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Hospital visits and production within the existing atomic village save.</summary>
    public HospitalSave hospital
    { get; set; }

    /// <summary>Per-hero inn service and production records in the existing atomic save.</summary>
    public InnSave inn
    { get; set; }

    /// <summary>Idle production shares the village save and never enters a hero wallet.</summary>
    public IdleProductionSave idle
    { get; set; } = new IdleProductionSave();

    /// <summary>Battle income, pending deliveries and collected village tax.</summary>
    public HomeTaxSave tax
    { get; set; } = new HomeTaxSave();

    /// <summary>Original settlement progression level; zero denotes saves written before settlement support.</summary>
    public int settlementLevel
    { get; set; }

    /// <summary>Recruitment ownership and interaction receipts.</summary>
    public RecruitSave recruit
    { get; set; } = new RecruitSave();

    /// <summary>Explicit ordered deployment, or null before the player first customizes it.</summary>
    public BattleDeploymentSave deployment
    { get; set; }

    /// <summary>Exploration results committed with village receipts.</summary>
    public ExploreSave explore
    { get; set; } = new ExploreSave();

    /// <summary>Forge inventory and receipts committed with shared costs.</summary>
    public BlacksmithSave blacksmith
    { get; set; } = new BlacksmithSave();

    /// <summary>Inventory quantities keyed by item ID.</summary>
    public Dictionary<int, long> items
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Constructed building levels.</summary>
    public Dictionary<int, int> buildings
    { get; set; } = new Dictionary<int, int>();

    /// <summary>Original target building-level identities paid by the current upgrade implementation.</summary>
    public HashSet<int> buildingUpgradeReceipts
    { get; set; } = new HashSet<int>();

    /// <summary>Original target village levels paid by the current upgrade implementation.</summary>
    public HashSet<int> settlementUpgradeReceipts
    { get; set; } = new HashSet<int>();

    /// <summary>Reward transactions already committed.</summary>
    public HashSet<int> receipts
    { get; set; } = new HashSet<int>();

    /// <summary>Owned hero configuration ID.</summary>
    public int heroId
    { get; set; }

    /// <summary>Normalized health for the offline recovery demonstration.</summary>
    public int healthPercent
    { get; set; }

    /// <summary>Personal hero currency.</summary>
    public long heroGold
    { get; set; }

    /// <summary>Personal balances of additional owned heroes, initialized once on recruitment or migration.</summary>
    public Dictionary<int, long> heroGoldById
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Whether the obtained-hero presentation has been acknowledged.</summary>
    public bool recruitmentAcknowledged
    { get; set; }

    /// <summary>Cumulative herbs purchased, independent of current stock.</summary>
    public long purchases
    { get; set; }

    /// <summary>Fixed stages passed across all attempts.</summary>
    public HashSet<int> passedStages { get; set; } = new HashSet<int>();

    /// <summary>Successful assembly attempt receipts, distinct from stage victories.</summary>
    public Dictionary<int, HashSet<string>> assemblies
    { get; set; } = new Dictionary<int, HashSet<string>>();

    /// <summary>Previously committed battle attempts.</summary>
    public HashSet<string> fightReceipts { get; set; } = new HashSet<string>();

    /// <summary>Most recent settled local battle.</summary>
    public FightReport lastFight { get; set; }

    /// <summary>Known fixed-defeat history; null preserves unknown legacy history instead of fabricating a first defeat.</summary>
    public bool? fixedFailureSeen
    { get; set; }

    /// <summary>Committed purchase quantities by original shop offer ID.</summary>
    public Dictionary<int, long> shopPurchases
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Shop clocks and periodic limits, absent in pre-market saves.</summary>
    public ShopLedgerSave shop
    { get; set; }


    /// <summary>Dated material trades only, without inferred entries for legacy totals.</summary>
    public List<ShopTradeReceipt> materialTrades
    { get; set; } = new List<ShopTradeReceipt>();

    /// <summary>Cumulative production batches.</summary>
    public long crafts
    { get; set; }

    /// <summary>Current recovery operation.</summary>
    public HeroRecoveryPhase recovery
    { get; set; }

    /// <summary>UTC treatment deadline, preserved across scene and application restarts.</summary>
    public long healingEndTicks
    { get; set; }

    /// <summary>Hospital revenue awaiting collection, distinct from player currency.</summary>
    public long hospitalRevenue
    { get; set; }

    /// <summary>Successful nonempty hospital collections, preserved independently of the uncollected balance.</summary>
    public long hospitalCollections
    { get; set; }

    /// <summary>Whether the local inn energy field has been migrated.</summary>
    public bool innEnergyInitialized
    { get; set; }

    /// <summary>Cumulative paid meals, independent of current food stock.</summary>
    public long innMeals
    { get; set; }

    /// <summary>Local normalized hero energy for the inn service.</summary>
    public int energyPercent
    { get; set; }

    /// <summary>UTC meal deadline; zero means no meal is active.</summary>
    public long innRestEndTicks
    { get; set; }

    /// <summary>Cumulative committed food batches.</summary>
    public long innCrafts
    { get; set; }

    /// <summary>Inn service revenue retained independently of player gold.</summary>
    public long innRevenue
    { get; set; }

    /// <summary>Accumulated task quest value.</summary>
    public long questValue
    { get; set; }
}

/// <summary>Owns village transactions and persists their results before reporting task observations.</summary>
public sealed partial class HomeVillageEntity : XEntity, ITaskRewardReceiver
{
    /// <summary>Reuses JSON only for privately frozen reports replaced as a unit on the next battle.</summary>
    private sealed class ArchiveWriter : JsonConverter
    {
        /// <summary>Reference keys distinguish different formations even for the same paid attempt.</summary>
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<FightReport, string> reports =
            new System.Runtime.CompilerServices.ConditionalWeakTable<FightReport, string>();

        /// <summary>Restricts this writer to combat reports.</summary>
        /// <param name="objectType">Declared property type.</param>
        /// <returns>Whether the member stores a report.</returns>
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(FightReport);
        }

        /// <summary>Reads historical reports through the ordinary report contract.</summary>
        /// <param name="reader">Incoming archive reader.</param>
        /// <param name="objectType">Expected report type.</param>
        /// <param name="existingValue">Current member value.</param>
        /// <param name="serializer">Calling serializer.</param>
        /// <returns>A newly deserialized report.</returns>
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue,
            JsonSerializer serializer)
        {
            return serializer.Deserialize(reader, objectType);
        }

        /// <summary>Embeds the complete original JSON object without introducing save references.</summary>
        /// <param name="writer">Current village document.</param>
        /// <param name="value">Frozen historical report.</param>
        /// <param name="serializer">Calling village serializer.</param>
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();

                return;
            }

            var report = (FightReport)value;
            string json = reports.GetValue(report, item => JsonConvert.SerializeObject(item));

            writer.WriteRawValue(json);
        }
    }

    /// <summary>Separates historical reports from active gameplay without changing the stored schema.</summary>
    private sealed class VillageResolver : DefaultContractResolver
    {
        /// <summary>Only persistent output includes the frozen archives.</summary>
        private readonly ArchiveWriter archives;

        /// <summary>Configures one reusable contract set.</summary>
        /// <param name="writer">Archive writer, or null for activity views.</param>
        public VillageResolver(ArchiveWriter writer)
        {
            archives = writer;
        }

        /// <summary>Keeps the standard contracts for active dispatches, including unfinished hunting.</summary>
        /// <param name="member">Village data member.</param>
        /// <param name="memberSerialization">Original JSON member policy.</param>
        /// <returns>The requested village contract.</returns>
        protected override JsonProperty CreateProperty(System.Reflection.MemberInfo member,
            MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);
            if ((member.DeclaringType == typeof(ArenaRecord) || member.DeclaringType == typeof(CampaignRecord))
                && member.Name == "archive")
                property.Ignored = archives == null;

            if (member.DeclaringType == typeof(HomeVillageSave) && member.Name == nameof(HomeVillageSave.lastFight)
                || member.DeclaringType == typeof(ExploreRandomEventSave)
                && member.Name == nameof(ExploreRandomEventSave.assembly))
            {
                property.Ignored = archives == null;
                property.Converter = archives;
            }

            return property;
        }
    }

    /// <summary>Reuses reflection contracts across all activity projections.</summary>
    private static readonly JsonSerializerSettings activitySettings = new JsonSerializerSettings
    {
        ContractResolver = new VillageResolver(null)
    };

    /// <summary>Writes full village documents while retaining no strong references to retired reports.</summary>
    private static readonly JsonSerializerSettings saveSettings = new JsonSerializerSettings
    {
        ContractResolver = new VillageResolver(new ArchiveWriter())
    };

    /// <summary>Current committed data, never exposed to callers.</summary>
    private HomeVillageSave state;

    /// <summary>Local persistence key using the existing product storage convention.</summary>
    private readonly string storageKey = StorageKey.For<HomeSystem, HomeEntity>(entity => entity.village);

    /// <summary>Exported prices, recipe and recovery values.</summary>
    public Config.VillageSetting configuration
    { get; private set; }

    /// <summary>Read-only building collection from the committed transaction.</summary>
    public BuildingEntity buildings
    { get; private set; }

    /// <summary>Persistent hero data, separate from its actor and shape.</summary>
    public HeroEntity hero
    { get { return heroes.primary; } }

    /// <summary>Owned persistent heroes, independent of world presentation.</summary>
    public HeroCollectionEntity heroes
    { get; private set; }

    /// <summary>Current recovery operation.</summary>
    public HeroRecoveryPhase recovery
    { get { return hero.recovery; } }

    /// <summary>Current durable excursion stage.</summary>
    public ExplorePhase exploration
    { get { return state.explore.phase; } }

    /// <summary>Current excursion configuration identity.</summary>
    public int journeyId
    { get { return state.explore.journeyId; } }

    /// <summary>Whether the obtained-hero page is awaiting confirmation.</summary>
    public bool awaitingRecruitmentConfirmation
    { get { return state.heroId != 0 && !state.recruitmentAcknowledged; } }

    /// <summary>Whether the rescued hero has been received and its presentation acknowledged.</summary>
    public bool initialRecruitmentComplete
    { get { return state.heroId != 0 && state.recruitmentAcknowledged; } }

    /// <summary>Remaining real-time treatment duration.</summary>
    public float remainingSeconds
    { get { return hero.remainingSeconds; } }

    /// <summary>Whether the hero owns a paid meal that has not completed yet.</summary>
    public bool dining
    { get { return IsInnServing(state.heroId); } }

    /// <summary>Actual patients occupying a paid hospital service.</summary>
    public int hospitalPatientCount
    { get { return state.hospital.visits.Values.Count(visit => visit.phase == HospitalVisitPhase.Healing); } }

    /// <summary>Committed service income awaiting collection, separate from player currency.</summary>
    public long hospitalStoredRevenue
    { get { return state.hospitalRevenue; } }

    /// <summary>Committed meal revenue awaiting collection.</summary>
    public long innStoredRevenue
    { get { return state.innRevenue; } }

    /// <summary>Durable hospital collection observations for task restoration.</summary>
    public long hospitalCollectionCount
    { get { return state.hospitalCollections; } }

    /// <summary>Current configured hospital medicine and service values.</summary>
    public BuildingService service
    { get { return buildings.GetService(configuration.BuildingID); } }

    /// <summary>Reads the original settlement level without allocating a save snapshot.</summary>
    public int settlementLevel
    { get { return state.settlementLevel; } }

    /// <summary>Current resale entries for the market countdown.</summary>
    internal IReadOnlyList<EquipmentListing> equipmentListings
    {
        get
        {
            var visible = state.blacksmith.listings.OrderByDescending(row => row.expires).Take(40);
            string json = JsonConvert.SerializeObject(visible);

            return JsonConvert.DeserializeObject<EquipmentListing[]>(json);
        }
    }

    /// <summary>Next automatic market boundary in UTC ticks.</summary>
    public long nextMarketTicks
    { get { return ShopEntity.NextRestock(state.shop.marketTicks); } }

    /// <summary>Next fixed-phase allowance recovery in UTC ticks.</summary>
    public long nextQuotaTicks
    { get { return ShopEntity.NextAllowance(state.shop); } }

    /// <summary>Actual refresh item count in the player inventory.</summary>
    public long shopRefreshCount
    { get { return Count(Config.Excel.shopSettingConfig[60019].RefreshItemID); } }

    /// <summary>Highest material tier with both stock definitions and an unlocked region.</summary>
    public int highestShopTier
    {
        get
        {
            return Config.Excel.shopGoodsConfig.Values.Where(row => row.ShopType == (int)ShopCategory.AuctionHouse
                && IsShopAreaUnlocked(row.Tier)).Select(row => row.Tier).DefaultIfEmpty().Max();
        }
    }

    /// <summary>Identity of the stock displayed by the free item warning.</summary>
    internal long marketGeneration
    { get { return state.shop.generation; } }

    /// <summary>Purchased market packs during the current generation.</summary>
    internal long marketPacks
    { get { return state.shop.marketUsage.Values.Sum(); } }


    /// <summary>Restores local transactions or starts with the existing Home-configured balance.</summary>
    /// <param name="initialGold">Existing product Home configuration balance.</param>
    public HomeVillageEntity(long initialGold)
    {
        long now = DateTime.UtcNow.Ticks;
        configuration = Config.Excel.villageSettingConfig[1];
        bool newSave = !PlayerPrefs.HasKey(storageKey);
        state = !newSave
            ? JsonConvert.DeserializeObject<HomeVillageSave>(PlayerPrefs.GetString(storageKey))
            : new HomeVillageSave();
        if (newSave)
        {
            state.items.Add(configuration.GoldID, initialGold);
            state.fixedFailureSeen = false;
            state.createdDay = HomeVillageSave.dailyDay;
        }

        bool failureMigrated = !state.fixedFailureSeen.HasValue && state.lastFight != null
            && state.lastFight.mode == FightMode.Fixed && !state.lastFight.won;
        if (failureMigrated)
            state.fixedFailureSeen = true;

        bool statueMigrated = state.RestoreStatues();
        bool growthMigrated = HeroEntity.InitializeGrowth(state, true);
        bool healthMigrated = HeroEntity.MigrateHealth(state);
        bool growthAdvanced = HeroEntity.AdvanceEarnedExperience(state);
        var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
        bool areasInitialized = explore.InitializeAreas(state, now);
        bool shopChanged = ShopEntity.Advance(state, now);
        buildings = new BuildingEntity(state.buildings);
        heroes = new HeroCollectionEntity(state);
        if (statueMigrated || growthMigrated || healthMigrated || growthAdvanced || areasInitialized
            || failureMigrated || shopChanged)
            Commit(state);

        if (state.graveyard == null)
        {
            var next = Snapshot();
            next.graveyard = new GraveyardSave();
            Commit(next);
        }

        if (state.recruit.heroes.Any(id => id != state.heroId
            && (state.heroGoldById == null || !state.heroGoldById.ContainsKey(id))))
        {
            var next = Snapshot();
            Commit(next);
        }

        if (state.settlementLevel == 0)
        {
            var next = Snapshot();
            next.settlementLevel = Config.Excel.homeSettlementConfig.Keys.Min();
            Commit(next);
        }

        if (!state.innEnergyInitialized)
        {
            var next = Snapshot();
            next.energyPercent = Config.Excel.homeInnSettingConfig[60017].InitialEnergyPercent;
            next.innEnergyInitialized = true;
            Commit(next);
        }

        if (state.inn == null)
        {
            var next = Snapshot();
            InnEntity.Migrate(next, buildings.GetService(60017));
            Commit(next);
        }

        if (state.hospital == null)
        {
            var next = Snapshot();
            HospitalEntity.Migrate(next, buildings.GetService(configuration.BuildingID));
            Commit(next);
        }
    }

    /// <summary>Releases the owned entity projections.</summary>
    public override void Destroy()
    {
        buildings.Destroy();
        heroes.Destroy();

        base.Destroy();
    }

    /// <summary>Returns a detached diagnostic or persistence snapshot.</summary>
    /// <returns>A copy that cannot mutate live state.</returns>
    public HomeVillageSave Snapshot()
    {
        return JsonConvert.DeserializeObject<HomeVillageSave>(JsonConvert.SerializeObject(state));
    }

    /// <summary>Checks the committed village reward without copying battle reports.</summary>
    /// <param name="taskId">Configured task identity.</param>
    /// <returns>Whether the village has received this reward.</returns>
    public bool HasTaskReceipt(int taskId)
    {
        return state.receipts.Contains(taskId);
    }

    /// <summary>Captures the inn counters before task notifications can change the village.</summary>
    /// <param name="meals">Completed meals.</param>
    /// <param name="collections">Collected payments.</param>
    /// <returns>Detached craft counts by product.</returns>
    public KeyValuePair<int, long>[] CaptureInnProgress(out long meals, out int collections)
    {
        meals = state.innMeals;
        collections = state.inn.collectionReceipts.Count;

        return state.inn.crafts.ToArray();
    }

    /// <summary>Captures the hospital counters before task notifications can change the village.</summary>
    /// <param name="treatments">Completed treatments.</param>
    /// <param name="collections">Collected payments.</param>
    /// <returns>Detached craft counts by product.</returns>
    public KeyValuePair<int, long>[] CaptureHospitalProgress(out long treatments, out long collections)
    {
        treatments = state.hospital.treatments;
        collections = state.hospitalCollections;

        return state.hospital.crafts.ToArray();
    }

    /// <summary>Checks the live recruitment rule without copying village inventory or fight reports.</summary>
    /// <param name="recruit">Existing recruitment rule owner.</param>
    /// <param name="stepId">Authored bubble interaction.</param>
    /// <param name="resident">Whether the resident selects its current eligible conversation.</param>
    /// <param name="tasks">Current task prerequisites.</param>
    /// <param name="home">Current actor identities and arrival states.</param>
    /// <returns>Whether this world entry is currently available.</returns>
    public bool CanShowRecruitWorldEntry(RecruitEntity recruit, int stepId, bool resident,
        TaskCollectionEntity tasks, HomeEntity home)
    {
        return recruit.CanShowWorldEntry(stepId, resident, state, tasks, home);
    }

    /// <summary>Commits one valid immediate deploy or undeploy operation.</summary>
    /// <param name="entry">Owner of deployment validation and local rules.</param>
    /// <param name="heroId">Actually owned hero selected by the player.</param>
    /// <param name="deploy">Desired membership.</param>
    /// <returns>The business outcome without committing rejected or unchanged input.</returns>
    public BattleDeploymentStatus ExecuteDeployment(BattleEntryEntity entry, int heroId, bool deploy)
    {
        var next = Snapshot();
        var result = entry.ExecuteDeployment(next, heroes, heroId, deploy);
        if (result == BattleDeploymentStatus.Applied)
        {
            Commit(next);
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            forge.CancelPurchases(new[] { heroId });
        }

        return result;
    }

    /// <summary>Commits one changed fast-deploy arrangement from the same rule owner.</summary>
    /// <param name="entry">Owner of actual eligibility and capacity rules.</param>
    /// <returns>The business outcome without spending resources for rejected or unchanged input.</returns>
    public BattleDeploymentStatus FastDeploy(BattleEntryEntity entry)
    {
        var next = Snapshot();
        var result = entry.FastDeploy(next, heroes);
        if (result == BattleDeploymentStatus.Applied)
        {
            Commit(next);
            var forge = XEntityManager.GetSingleton().QueryEntity<BlacksmithEntity>();
            forge.CancelPurchases(next.deployment.slots.Select(slot => slot.ownedHeroId));
        }

        return result;
    }

    /// <summary>Persists positions after the runtime accepts a same-attempt frozen arrangement.</summary>
    /// <param name="entry">Owner of saved formation validation.</param>
    /// <param name="report">Accepted report retaining each participant's frozen attributes.</param>
    /// <returns>Whether a valid changed arrangement committed.</returns>
    public bool SaveDeployment(BattleEntryEntity entry, FightReport report)
    {
        var next = Snapshot();
        if (!entry.SaveDeployment(next, heroes, report))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads one owned hero's committed personal balance.</summary>
    /// <param name="heroId">Owned hero identity.</param>
    /// <returns>The saved personal balance, or zero for an unowned hero.</returns>
    public long ReadHeroGold(int heroId)
    {
        return ReadHeroGold(state, heroId);
    }

    /// <summary>Reads real dispatch routes without cloning the unrelated full battle report every world frame.</summary>
    /// <returns>Detached per-hero dispatch records.</returns>
    public ExploreDispatchSave[] CaptureDispatches()
    {
        if (state.explore.dispatches == null)
            return Array.Empty<ExploreDispatchSave>();

        return JsonConvert.DeserializeObject<ExploreDispatchSave[]>(
            JsonConvert.SerializeObject(state.explore.dispatches.Values));
    }

    /// <summary>Checks whether a real map instance currently owns a hero's village presentation.</summary>
    /// <param name="heroId">Owned hero identity.</param>
    /// <returns>Whether this hero is absent from the village or owned by gathering.</returns>
    public bool IsDispatchHidden(int heroId)
    {
        if (state.explore.dispatches == null || !state.explore.dispatches.TryGetValue(heroId, out var hero))
            return false;

        return hero.phase == ExploreDispatchPhase.Moving || hero.phase == ExploreDispatchPhase.Executing
            || hero.phase == ExploreDispatchPhase.LeavingMap || hero.phase == ExploreDispatchPhase.Suspended;
    }

    /// <summary>Commits actual dispatch transitions with energy and absolute event observations.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="paused">Whether a live battle owns these heroes.</param>
    /// <param name="busyHeroes">Actual forge reservation owners excluded from new automatic departures.</param>
    /// <returns>Whether a real dispatch transaction was committed.</returns>
    public bool AdvanceDispatches(ExploreEntity explore, bool paused, int[] busyHeroes = null)
    {
        long now = DateTime.UtcNow.Ticks;
        if (!explore.NeedsDispatchUpdate(state, paused, now, busyHeroes))
            return false;

        var next = ActivityCandidate();
        if (!explore.AdvanceDispatches(next, paused, now, busyHeroes))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits a current dispatch's actual world arrival once.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="heroId">Actually arrived hero identity.</param>
    /// <param name="dispatchId">Departure identity frozen before navigation.</param>
    /// <param name="phase">Expected route-owning phase.</param>
    /// <returns>Whether the current dispatch accepted this arrival.</returns>
    public bool ArriveDispatch(ExploreEntity explore, int heroId, string dispatchId, ExploreDispatchPhase phase)
    {
        var next = ActivityCandidate();
        if (!explore.ArriveDispatch(next, heroId, dispatchId, phase, DateTime.UtcNow.Ticks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Checks the next settlement against committed task and stage-clear receipts.</summary>
    /// <param name="tasks">Current chapter task data.</param>
    /// <returns>Whether all currently supported prerequisites have been fulfilled.</returns>
    public bool CanUpgradeSettlement(TaskCollectionEntity tasks)
    {
        if (!Config.Excel.homeSettlementConfig.ContainsKey(state.settlementLevel)
            || !Config.Excel.homeSettlementConfig.TryGetValue(state.settlementLevel + 1, out var next))
            return false;

        if (next.RequiredBossID != 0 && !state.passedStages.Contains(next.RequiredBossID))
            return false;

        return next.RequiredTaskID == 0 || tasks.IsClaimed(next.RequiredTaskID);
    }

    /// <summary>Captures current original parameters for actual and future consumers without persisting a copy.</summary>
    /// <returns>Detached values from the unique committed village level.</returns>
    /// <exception cref="KeyNotFoundException">The required current-level configuration has not been loaded.</exception>
    public HomeSettlementParameters CaptureSettlementParameters()
    {
        var definition = Config.Excel.homeSettlementConfig[state.settlementLevel];

        return new HomeSettlementParameters
        {
            level = definition.ID,
            deployHero = definition.DeployHero,
            tax = definition.Tax,
            heroInitLevel = definition.HeroInitLevel,
            heroMaxLevel = definition.HeroMaxLevel,
            supplyMax = definition.SupplyMax,
            adventureTeamNum = definition.AdventureTeamNum,
            goods = definition.Goods.ToArray()
        };
    }

    /// <summary>Commits the original settlement cost and level in one save transaction.</summary>
    /// <param name="tasks">Authoritative chapter receipts.</param>
    /// <returns>Zero on success, otherwise the localized rejection.</returns>
    public int UpgradeSettlement(TaskCollectionEntity tasks)
    {
        return UpgradeSettlement(tasks, state.settlementLevel);
    }

    /// <summary>Revalidates a displayed village quote and commits its payment, level and receipt together.</summary>
    /// <param name="tasks">Authoritative chapter reward receipts.</param>
    /// <param name="expectedLevel">Displayed input level captured before confirmation.</param>
    /// <returns>Zero on success, otherwise the existing localized rejection.</returns>
    public int UpgradeSettlement(TaskCollectionEntity tasks, int expectedLevel)
    {
        if (expectedLevel != state.settlementLevel || !CanUpgradeSettlement(tasks))
            return Config.Excel.TEXT_SETTLEMENT_UNMET;

        var definition = Config.Excel.homeSettlementConfig[state.settlementLevel + 1];
        if (definition.CostItemID <= 0 || definition.Cost < 0
            || state.settlementUpgradeReceipts.Contains(definition.ID))
            return Config.Excel.TEXT_SETTLEMENT_UNMET;

        if (Count(definition.CostItemID) < definition.Cost)
            return Config.Excel.TEXT_SETTLEMENT_GOLD;

        var next = Snapshot();
        next.items[definition.CostItemID] = Count(definition.CostItemID) - definition.Cost;
        next.settlementLevel = definition.ID;
        next.settlementUpgradeReceipts.Add(definition.ID);

        Commit(next);

        return 0;
    }

    /// <summary>Evaluates an upgrade against the unique committed task and stage-clear inputs.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="tasks">Authoritative task receipts.</param>
    /// <returns>The first unmet configured requirement, or null.</returns>
    public Config.HomeBuildingCondition GetBuildingUpgradeRequirement(int buildingId, TaskCollectionEntity tasks)
    {
        return buildings.GetUpgradeRequirement(buildingId, state.settlementLevel, tasks, state.passedStages,
            state.explore.unlockedAreas);
    }

    /// <summary>Checks a displayed construction or upgrade against its authoritative current inputs.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="tasks">Authoritative task reward receipts.</param>
    /// <param name="expectedLevel">Displayed input level, including zero before construction.</param>
    /// <returns>The actual operation's present acceptance or rejection reason.</returns>
    public BuildingUpgradeStatus GetBuildingUpgradeStatus(int buildingId, TaskCollectionEntity tasks, int expectedLevel)
    {
        return buildings.GetUpgradeStatus(state, buildingId, tasks, expectedLevel);
    }

    /// <summary>Evaluates an original building requirement without allocating or exposing the save.</summary>
    /// <param name="condition">Configured feature or target-level condition.</param>
    /// <param name="tasks">Authoritative chapter reward receipts.</param>
    /// <returns>Whether its unique state owner satisfies this parameter.</returns>
    public bool IsBuildingRequirementMet(Config.HomeBuildingCondition condition, TaskCollectionEntity tasks)
    {
        return buildings.IsRequirementMet(condition, state.settlementLevel, tasks,
            state.passedStages, state.explore.unlockedAreas);
    }

    /// <summary>Commits an available zero-duration building upgrade with its original costs.</summary>
    /// <param name="buildingId">The building being upgraded.</param>
    /// <param name="tasks">Authoritative task receipts.</param>
    /// <param name="expectedLevel">Displayed input level; a repeated or stale request cannot upgrade again.</param>
    /// <returns>Whether the upgrade was committed.</returns>
    public bool UpgradeBuilding(int buildingId, TaskCollectionEntity tasks, int expectedLevel)
    {
        var next = Snapshot();
        if (!buildings.Upgrade(next, buildingId, tasks, expectedLevel))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads current inventory independently of purchase and production counters.</summary>
    /// <param name="itemId">Configured item ID.</param>
    /// <returns>Current quantity, or zero for an unowned item.</returns>
    public long Count(int itemId)
    {
        return state.items.TryGetValue(itemId, out long count) ? count : 0;
    }

    /// <summary>Executes one unlocked business operation with its actual costs and outputs.</summary>
    /// <param name="taskId">Configured onboarding operation requested by the page.</param>
    /// <param name="tasks">Authoritative task collection used only for prerequisite checks.</param>
    /// <returns>Whether a transaction was committed.</returns>
    public bool Execute(int taskId, TaskCollectionEntity tasks)
    {
        if (!Config.Excel.villageTaskConfig.TryGetValue(taskId, out var step)
            || tasks.GetTask(step.RequiredTaskID).status != TaskStatus.Claimed)
            return false;

        return Execute((HomeVillageAction)step.Action, tasks);
    }

    /// <summary>Executes an available village operation independently of the tracked task.</summary>
    /// <param name="action">Typed business intention.</param>
    /// <param name="tasks">Current feature prerequisites.</param>
    /// <returns>Whether a transaction committed.</returns>
    public bool Execute(HomeVillageAction action, TaskCollectionEntity tasks)
    {
        if ((action == HomeVillageAction.Repair || action == HomeVillageAction.Craft)
            && !buildings.IsAvailable(configuration.BuildingID, tasks))
            return false;

        var next = Snapshot();
        switch (action)
        {
            case HomeVillageAction.Recruit:
                if (!RecruitEntity.RecruitInitial(next, configuration))
                    return false;
                break;
            case HomeVillageAction.Repair:
                if (!buildings.Construct(next, configuration.BuildingID))
                    return false;
                break;
            case HomeVillageAction.Purchase:
                throw new InvalidOperationException("Purchases require the trading system's explicit confirmation.");
            case HomeVillageAction.Craft:
                var hospital = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
                if (!hospital.Execute(HospitalAction.Craft, next, this, tasks))
                    return false;
                break;
            case HomeVillageAction.Heal:
                var treatment = XEntityManager.GetSingleton().QueryEntity<HospitalEntity>();
                if (!treatment.Execute(HospitalAction.Heal, next, this, tasks,
                        firstTreatment: tasks.GetTrackedTask()?.configuration.ID == 60104))
                    return false;
                break;
            default:
                throw new InvalidOperationException("Unsupported village action: " + action);
        }

        Commit(next);

        return true;
    }

    /// <summary>Persists acknowledgment independently of the task reward receipt.</summary>
    public void ConfirmRecruitment()
    {
        var next = Snapshot();
        next.recruitmentAcknowledged = true;
        Commit(next);
    }

    /// <summary>Reads committed offer usage, including the original onboarding purchase.</summary>
    /// <param name="offer">Original configured offer.</param>
    /// <returns>Total purchased packs.</returns>
    public long Purchased(Config.ShopGoods offer)
    {
        return ShopEntity.Purchased(state, offer);
    }

    /// <summary>Reads dated purchases for one Beijing calendar day.</summary>
    /// <param name="day">Local calendar date in Beijing.</param>
    /// <returns>Immutable trade records in commit order.</returns>
    public IReadOnlyList<ShopTradeReceipt> GetMaterialTrades(DateTime day)
    {
        return state.materialTrades.Where(entry => entry.IsOnDay(day)).ToArray();
    }

    /// <summary>Settles elapsed shop clocks even while no shop page is open.</summary>
    /// <param name="now">UTC ticks of the session clock.</param>
    /// <returns>Whether the village committed a clock boundary.</returns>
    public bool AdvanceShop(long now)
    {
        if (now < nextMarketTicks && now < nextQuotaTicks && !state.blacksmith.listings.Any(row => row.expires <= now))
            return false;

        var next = ActivityCandidate();
        bool expired = BlacksmithEntity.Expire(next.blacksmith, now);
        if (!ShopEntity.Advance(next, now) && !expired)
            return false;

        Commit(next);

        return true;
    }


    /// <summary>Persists the report and the monotonic set of cleared stages together.</summary>
    /// <param name="report">Battle accepted by the runtime.</param>
    /// <returns>Whether this previously uncommitted attempt was persisted.</returns>
    public bool SettleFight(FightReport report)
    {
        if (report.mode == FightMode.Random)
            return SettleRandomFight(report);

        if (HasFightReceipt(report.attemptId))
            return false;

        var settled = report.Capture();
        if (string.IsNullOrWhiteSpace(settled.attemptId) || settled.stageId <= 0)
            throw new InvalidOperationException("A battle settlement requires a valid attempt and stage.");

        bool firstClear = settled.won && !state.passedStages.Contains(settled.stageId);
        var firstRewards = settled.firstClearRewards != null && settled.firstClearRewards.Count > 0
            ? settled.firstClearRewards.ToArray()
            : settled.firstClearReward != null ? new[] { settled.firstClearReward } : Array.Empty<FightReward>();
        var regularRewards = settled.regularRewards?.ToArray() ?? Array.Empty<FightReward>();
        if (firstClear && (firstRewards.Length == 0
            || firstRewards.Any(reward => reward == null || reward.itemId <= 0 || reward.amount < 0)))
            throw new InvalidOperationException("First-clear settlement requires frozen valid rewards.");
        if (settled.won && regularRewards.Any(reward => reward == null || reward.itemId <= 0 || reward.amount < 0))
            throw new InvalidOperationException("Regular settlement requires frozen valid rewards.");

        settled.rewardCount = 0;
        settled.grantedRewards = new List<FightReward>();
        var next = Snapshot();
        if (state.lastFight != null)
            next.fightReceipts.Add(state.lastFight.attemptId);
        next.fightReceipts.Add(settled.attemptId);
        next.lastFight = settled;
        if (firstClear)
        {
            foreach (var reward in firstRewards)
            {
                if (reward.amount == 0)
                    continue;

                Add(next, reward.itemId, reward.amount);
                settled.grantedRewards.Add(new FightReward { itemId = reward.itemId, amount = reward.amount });
            }
            next.passedStages.Add(settled.stageId);
            if (Config.Excel.idleProductionConfig.ContainsKey(settled.stageId))
            {
                var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
                IdleProduction.Advance(next, tasks.IsClaimed(IdleProduction.settings.RequiredTaskID),
                    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            }

            settled.rewardCount = firstRewards[0].amount;
        }
        if (settled.won)
            foreach (var reward in regularRewards)
            {
                if (reward.amount == 0)
                    continue;

                Add(next, reward.itemId, reward.amount);
                settled.grantedRewards.Add(new FightReward { itemId = reward.itemId, amount = reward.amount });
            }

        BattleSettlementEntity.CompleteFixed(next, settled);

        Commit(next);
        report.rewardCount = settled.rewardCount;
        report.grantedRewards = settled.grantedRewards.Select(reward => new FightReward {
            itemId = reward.itemId,
            amount = reward.amount
        }).ToList();
        report.settlement = JsonConvert.DeserializeObject<FightSettlementContext>(
            JsonConvert.SerializeObject(settled.settlement));

        return true;
    }

    /// <summary>Transfers the current hospital ledger into player gold in one durable village transaction.</summary>
    /// <param name="tasks">Current building feature prerequisites.</param>
    /// <param name="amount">Ledger quantity captured when the original collection presentation started.</param>
    /// <param name="receiptId">Exact completed income-flight identity, accepted only once.</param>
    /// <returns>Whether a nonempty collection committed.</returns>
    public bool ReceiveHospitalIncome(TaskCollectionEntity tasks, long amount, string receiptId)
    {
        int buildingId = configuration.BuildingID;
        if (buildings.Level(buildingId) <= 0 || !buildings.IsAvailable(buildingId, tasks)
            || string.IsNullOrEmpty(receiptId) || state.hospital.collectionReceipts.ContainsKey(receiptId)
            || amount <= 0 || amount > state.hospitalRevenue)
            return false;

        var next = ActivityCandidate();
        Add(next, configuration.GoldID, amount);
        next.hospitalRevenue -= amount;
        next.hospitalCollections = checked(next.hospitalCollections + 1);
        next.hospital.collectionReceipts.Add(receiptId, amount);
        next.ObserveDaily(Config.ETaskConditionType.ReceiveBuildingGold, buildingId);

        Commit(next);

        return true;
    }

    /// <summary>Records an actual eligible assembly without granting a victory or combat reward.</summary>
    /// <param name="report">Current runtime-owned assembly snapshot.</param>
    /// <returns>Whether this exact assembly attempt was newly committed.</returns>
    public bool RecordAssembly(FightReport report)
    {
        if (HasFightReceipt(report.attemptId))
            return false;

        if (report.mode == FightMode.Random)
            return RecordRandomAssembly(report);

        if (string.IsNullOrEmpty(report.attemptId) || report.formation.Count == 0
            || report.formation.Any(lane => lane.GetMembers().Length == 0)
            || report.formation.SelectMany(lane => lane.GetMembers())
                .Any(member => !heroes.Contains(member.ownedHeroId > 0 ? member.ownedHeroId : member.modelId)))
            return false;

        if (state.assemblies.TryGetValue(report.stageId, out var receipts) && receipts.Contains(report.attemptId))
            return false;

        var next = Snapshot();
        if (!next.assemblies.TryGetValue(report.stageId, out var nextReceipts))
        {
            nextReceipts = new HashSet<string>();
            next.assemblies.Add(report.stageId, nextReceipts);
        }

        nextReceipts.Add(report.attemptId);
        Commit(next);

        return true;
    }

    /// <summary>Reads existing settlement ownership without synthesizing an old assembly receipt.</summary>
    /// <param name="attemptId">Frozen battle identity.</param>
    /// <returns>Whether this attempt already completed its durable settlement.</returns>
    public bool HasFightReceipt(string attemptId)
    {
        return state.lastFight?.attemptId == attemptId || state.fightReceipts.Contains(attemptId);
    }

    /// <summary>Commits a recruitment intention with inventory and ownership.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <param name="step">Configured interaction.</param>
    /// <param name="tasks">Current task receipts.</param>
    /// <returns>Whether the interaction committed.</returns>
    public bool ExecuteRecruit(RecruitEntity recruit, Config.RecruitStep step, TaskCollectionEntity tasks)
    {
        var next = Snapshot();
        if (!recruit.Execute(next, step, tasks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads a committed recruitment receipt without copying the entire village.</summary>
    /// <param name="stepId">Configured interaction identity.</param>
    /// <returns>Whether the interaction has committed.</returns>
    public bool HasRecruitmentReceipt(int stepId)
    {
        return state.recruit.completed.Contains(stepId);
    }

    /// <summary>Finishes the original recruitment movie with no second item deduction.</summary>
    /// <param name="recruit">Recruitment rule owner.</param>
    /// <returns>Whether the pending horn operation completed.</returns>
    public bool CompleteRecruitHorn(RecruitEntity recruit)
    {
        var next = Snapshot();
        if (!recruit.CompleteHorn(next))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits the first normal-call cost, hero, result and count together.</summary>
    /// <param name="recruit">Configured recruitment rule owner.</param>
    /// <param name="step">Actual first-call configuration.</param>
    /// <param name="tasks">Current prerequisites and task states.</param>
    /// <returns>Whether the normal recruitment committed.</returns>
    public bool ExecuteRecruitCall(RecruitEntity recruit, Config.RecruitStep step, TaskCollectionEntity tasks)
    {
        return ExecuteRecruitCall(recruit, step, tasks, Guid.NewGuid().ToString("N"));
    }

    /// <summary>Commits one identified draw with its output, random state and persistent receipt.</summary>
    /// <param name="recruit">Configured recruitment rule owner.</param>
    /// <param name="step">Source-backed call definition.</param>
    /// <param name="tasks">Current prerequisite and task receipts.</param>
    /// <param name="transactionId">Stable identity shared by retries of this operation.</param>
    /// <returns>Whether this new draw committed.</returns>
    public bool ExecuteRecruitCall(RecruitEntity recruit, Config.RecruitStep step,
        TaskCollectionEntity tasks, string transactionId)
    {
        bool dynamicEnabled = RecruitEntity.IsDynamicCall(state, step);
        int multiplier = dynamicEnabled ? state.recruit.callMultiplier : 1;
        bool useDiamond = dynamicEnabled && state.recruit.callDrawn.Count > 0;

        return ExecuteRecruitCall(recruit, step, tasks, transactionId, multiplier, useDiamond,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    /// <summary>Acknowledges only the presentation of an already committed normal-call result.</summary>
    /// <returns>Whether a pending result was acknowledged.</returns>
    public bool AcknowledgeRecruitCall()
    {
        return AcknowledgeRecruitCall(state.recruit.pendingCallReceipt);
    }

    /// <summary>Acknowledges only the displayed committed result, preserving older unlabelled first results.</summary>
    /// <param name="transactionId">Receipt identity captured by the displayed result.</param>
    /// <returns>Whether the current pending result was acknowledged.</returns>
    public bool AcknowledgeRecruitCall(string transactionId)
    {
        if (state.recruit.pendingCall == 0 || transactionId != state.recruit.pendingCallReceipt)
            return false;

        var next = Snapshot();
        if (!RecruitEntity.AcknowledgeCall(next, transactionId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits a configured exploration departure without changing task progress.</summary>
    /// <param name="explore">Excursion rule owner.</param>
    /// <param name="definition">Configured introductory route.</param>
    /// <returns>Whether the departure committed.</returns>
    public bool BeginExplore(ExploreEntity explore, Config.ExploreJourney definition)
    {
        var next = Snapshot();
        if (!explore.Begin(next, definition))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits actual scene arrival in the same save as exploration state.</summary>
    /// <param name="explore">Excursion rule owner.</param>
    /// <param name="definition">Current configured route.</param>
    /// <returns>Whether the arrival committed.</returns>
    public bool ArriveExplore(ExploreEntity explore, Config.ExploreJourney definition)
    {
        var next = Snapshot();
        if (!explore.Arrive(next, definition, DateTime.UtcNow.Ticks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits elapsed exploration results once across reloads.</summary>
    /// <param name="explore">Excursion rule owner.</param>
    /// <param name="definition">Current configured route.</param>
    /// <returns>Whether the timed stage committed.</returns>
    public bool AdvanceExplore(ExploreEntity explore, Config.ExploreJourney definition)
    {
        var next = Snapshot();
        if (!explore.Advance(next, definition, DateTime.UtcNow.Ticks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits an inn operation with inventory and hero costs in one durable save.</summary>
    /// <param name="inn">Inn rule owner.</param>
    /// <param name="action">Requested transaction.</param>
    /// <param name="tasks">Current task prerequisites.</param>
    /// <param name="productId">Actual unlocked food identity.</param>
    /// <returns>Whether the transaction committed.</returns>
    public bool ExecuteInn(InnEntity inn, InnAction action, TaskCollectionEntity tasks,
        int productId = 0)
    {
        var next = Snapshot();
        if (!inn.Execute(action, next, this, tasks, productId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Persists forge costs and ownership changes in the village transaction.</summary>
    /// <param name="forge">Forge rule owner.</param>
    /// <param name="action">Requested business operation.</param>
    /// <param name="tasks">Current task prerequisites.</param>
    /// <param name="battleOccupied">Whether a battle runtime currently occupies the village.</param>
    /// <returns>Zero on success or a localized rejection.</returns>
    public int ExecuteBlacksmith(BlacksmithEntity forge, BlacksmithAction action, TaskCollectionEntity tasks,
        bool battleOccupied)
    {
        if (action == BlacksmithAction.Repair)
        {
            if (buildings.Level(forge.buildingId) > 0)
                return Config.Excel.TEXT_BLACKSMITH_REPAIRED;

            var status = GetBuildingUpgradeStatus(forge.buildingId, tasks, 0);
            if (status != BuildingUpgradeStatus.Ready)
                return status == BuildingUpgradeStatus.InsufficientMaterials
                    ? Config.Excel.TEXT_BLACKSMITH_NO_REPAIR_GOLD : Config.Excel.TEXT_BLACKSMITH_LOCKED;

            bool constructed = UpgradeBuilding(forge.buildingId, tasks, 0);
            if (constructed)
                forge.Cancel();

            return constructed ? 0 : Config.Excel.TEXT_BLACKSMITH_REPAIR_FIRST;
        }

        if (!buildings.IsAvailable(forge.buildingId, tasks))
            return Config.Excel.TEXT_BLACKSMITH_LOCKED;
        if (action == BlacksmithAction.Sell && battleOccupied)
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        var next = ActivityCandidate();
        int result = forge.Execute(action, next, tasks);
        if (result != 0)
            return result;

        if (action != BlacksmithAction.Sell)
            Commit(next);
        forge.Cancel();

        return 0;
    }

    /// <summary>Commits a validated equipment change and elapsed listings together.</summary>
    /// <param name="forge">Owner of the active shop and reservations.</param>
    /// <param name="request">Displayed operation.</param>
    /// <param name="now">UTC ticks.</param>
    /// <returns>Zero for success or a localized rejection.</returns>
    public int ChangeEquipment(BlacksmithEntity forge, ReqEquipmentOperation request, long now)
    {
        var next = ActivityCandidate();
        bool expired = BlacksmithEntity.Expire(next.blacksmith, now);
        int result = forge.Change(next, request, now);
        if (result == 0 || expired)
            Commit(next);

        return result;
    }

    /// <summary>Commits the exact counter action using the existing single village transaction.</summary>
    /// <param name="forge">Owner of the current transient reservation.</param>
    /// <param name="purchaseId">Exact purchase whose actor arrived at the counter.</param>
    /// <param name="battleOccupied">Whether a battle runtime currently occupies the village.</param>
    /// <returns>Zero only when the exchange committed.</returns>
    public int CompleteEquipmentPurchase(BlacksmithEntity forge, string purchaseId, bool battleOccupied)
    {
        if (battleOccupied)
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        var order = forge.CapturePurchases().FirstOrDefault(item => item.purchaseId == purchaseId);
        if (order != null && (InnEntity.IsServing(state, order.heroId) || HospitalEntity.IsServing(state, order.heroId)
            || state.tax.entries.Values.Any(entry => entry.heroId == order.heroId && TaxEntity.IsPending(entry))
            || state.explore.dispatches != null && state.explore.dispatches.TryGetValue(order.heroId, out var dispatch)
            && dispatch.phase != ExploreDispatchPhase.Home))
            return Config.Excel.TEXT_BLACKSMITH_BUSY;

        var next = ActivityCandidate();
        int result = forge.CompletePurchase(next, purchaseId);
        if (result != 0)
            return result;

        Commit(next);
        forge.MarkPurchaseCommitted(purchaseId);

        return 0;
    }

    /// <summary>Removes only an interrupted map action before its original world return route.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="heroId">Actual buyer being recalled.</param>
    /// <returns>Whether an existing dispatch changed.</returns>
    public bool RecallEquipmentBuyer(ExploreEntity explore, int heroId)
    {
        if (state.explore.dispatches == null || !state.explore.dispatches.TryGetValue(heroId, out var dispatch)
            || dispatch.phase == ExploreDispatchPhase.Home || dispatch.phase == ExploreDispatchPhase.Recalling
            || dispatch.phase == ExploreDispatchPhase.Returning
            || dispatch.phase == ExploreDispatchPhase.Suspended)
            return false;

        var next = ActivityCandidate();
        if (!explore.RecallForPurchase(next, heroId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Reads actual committed business progress for the configured task adapter.</summary>
    /// <param name="action">Business observation kind.</param>
    /// <returns>Absolute completion evidence.</returns>
    public long Progress(HomeVillageAction action)
    {
        switch (action)
        {
            case HomeVillageAction.Recruit: return state.heroId == configuration.HeroID ? 1 : 0;
            case HomeVillageAction.Repair: return buildings.Level(configuration.BuildingID);
            case HomeVillageAction.Purchase: return state.purchases;
            case HomeVillageAction.Craft: return state.crafts;
            case HomeVillageAction.Heal: return state.hospital.treatments;
            default: throw new InvalidOperationException("Unsupported village observation: " + action);
        }
    }

    /// <summary>Commits an entire reward batch and its receipt in the same local save.</summary>
    /// <param name="definition">Task rewards and idempotency key.</param>
    /// <returns>True after this batch or its prior receipt is durable.</returns>
    public bool Grant(Config.Task definition)
    {
        if (state.receipts.Contains(definition.ID))
            return true;

        var next = Snapshot();
        foreach (var reward in definition.Rewards)
        {
            var activation = Config.Excel.recruitResultConfig.Values
                .SingleOrDefault(result => result.AutoUseItemID > 0 && result.AutoUseItemID == reward.Id);
            if (activation != null)
                RecruitEntity.ActivateReward(next, activation, reward.Num, definition.ID);
            else if (Config.Excel.towerItemConfig.TryGetValue(reward.Id, out var seal) && seal.DefID > 0)
            {
                if (!next.GiveTotems(seal, reward.Num, "task:" + definition.ID))
                    return false;
            }
            else if (Config.Excel.taskSettingConfig[TaskConfigurationIds.settings].AutoUseItemIDs.Contains(reward.Id))
                return false;
            else
                Add(next, reward.Id, reward.Num);
        }

        next.questValue = checked(next.questValue + definition.QuestValue);
        next.receipts.Add(definition.ID);
        next.StartGrowthTrial(definition.ID);
        next.StartArena(definition.ID);
        next.StartTower(definition.ID);
        Commit(next);

        return true;
    }

    /// <summary>Acknowledges only the currently displayed durable hero-reward result.</summary>
    /// <param name="taskId">Task receipt captured by the visible widget.</param>
    /// <param name="itemId">Activation item captured by the visible widget.</param>
    /// <param name="callReceipt">Stable paid-call presentation identity, or empty for a task-owned result.</param>
    /// <returns>Whether the first pending result matched and was removed exactly once.</returns>
    public bool AcknowledgeHeroReward(int taskId, int itemId, string callReceipt = "")
    {
        var pending = state.recruit.pendingRewards.FirstOrDefault();
        if (pending == null || pending.taskId != taskId || pending.itemId != itemId
            || pending.callReceipt != callReceipt)
            return false;

        var next = Snapshot();
        RecruitEntity.AcknowledgeReward(next, taskId, itemId, callReceipt);
        Commit(next);

        return true;
    }

    /// <summary>Reads the primary hero's recovery or exploration spawn without scene dependencies.</summary>
    /// <param name="actorId">Authored actor identity.</param>
    /// <param name="position">Configured recovery destination.</param>
    /// <returns>Whether this actor requires primary recovery restoration.</returns>
    public bool TryGetRecoveryPosition(int actorId, out Vector3 position)
    {
        position = Vector3.zero;
        if (actorId != configuration.ActorID || recovery < HeroRecoveryPhase.Healing)
            return false;

        position = new Vector3(configuration.HospitalX, configuration.HospitalY, configuration.HospitalZ);
        if (exploration == ExplorePhase.Traveling || exploration == ExplorePhase.Executing
            || exploration == ExplorePhase.Returning)
        {
            var journey = Config.Excel.exploreJourneyConfig[journeyId];
            position = new Vector3(journey.ExitX, journey.ExitY, journey.ExitZ);
        }

        return true;
    }

    /// <summary>Reads an owned recruit's original arrival position.</summary>
    /// <param name="actorId">Authored actor identity.</param>
    /// <param name="heroId">Recruit configuration identity in the original iteration order.</param>
    /// <param name="position">Configured arrival position.</param>
    /// <returns>Whether this owned recruit matches the actor.</returns>
    public bool TryGetRecruitPosition(int actorId, int heroId, out Vector3 position)
    {
        var recruit = Config.Excel.recruitHeroConfig[heroId];
        position = new Vector3(recruit.EndX, recruit.EndY, recruit.EndZ);

        return actorId == recruit.ActorID && heroes.Contains(recruit.ID);
    }

    /// <summary>Reads the exit for a dispatch whose world route must resume.</summary>
    /// <param name="actorId">Authored actor identity.</param>
    /// <param name="dispatch">Detached dispatch record in saved order.</param>
    /// <param name="position">Original configured exit.</param>
    /// <returns>Whether this dispatch restores this actor at the exit.</returns>
    public bool TryGetDispatchPosition(int actorId, ExploreDispatchSave dispatch, out Vector3 position)
    {
        var definition = Config.Excel.exploreDispatchHeroConfig[dispatch.heroId];
        position = Vector3.zero;
        if (actorId != definition.ActorID || dispatch.phase == ExploreDispatchPhase.Home
            || dispatch.phase == ExploreDispatchPhase.Departing)
            return false;

        var setting = Config.Excel.exploreDispatchSettingConfig[1];
        position = new Vector3(setting.ExitX, setting.ExitY, setting.ExitZ);

        return true;
    }

    /// <summary>Checks paid inn restoration without retaining the scene's RestPoint.</summary>
    /// <param name="actorId">Authored actor identity.</param>
    /// <param name="visit">Detached paid visit.</param>
    /// <returns>Whether the scene must restore this actor at its inn mount.</returns>
    public bool ShouldRestoreAtInn(int actorId, InnVisitSave visit)
    {
        if (visit.phase != InnVisitPhase.Dining && visit.phase != InnVisitPhase.Leaving)
            return false;

        int innActorId = visit.heroId == configuration.HeroID
            ? configuration.ActorID : Config.Excel.recruitHeroConfig[visit.heroId].ActorID;

        return actorId == innActorId;
    }

    /// <summary>Checks committed conversation eligibility without cloning the village.</summary>
    /// <param name="recruit">Conversation rule owner.</param>
    /// <param name="buildingId">Original resident identity.</param>
    /// <param name="tasks">Current task receipts.</param>
    /// <returns>Whether a configured conversation is available.</returns>
    public bool HasResidentConversation(RecruitEntity recruit, int buildingId, TaskCollectionEntity tasks)
    {
        return recruit.FindStep(buildingId, state, tasks) != null;
    }

    /// <summary>Projects current gameplay without the last battle and frozen random encounter reports.</summary>
    /// <returns>Detached activity data for readers that do not consume combat history.</returns>
    internal HomeVillageSave CaptureActivity()
    {
        string json = JsonConvert.SerializeObject(state, activitySettings);

        return JsonConvert.DeserializeObject<HomeVillageSave>(json, activitySettings);
    }

    /// <summary>Captures detached catalog and buyer inputs without unrelated village history.</summary>
    /// <returns>Page-only data for recommendations, power previews and wallet displays.</returns>
    internal HomeVillageSave CaptureEquipmentView()
    {
        return new HomeVillageSave
        {
            deployment = BattleDeploymentEntity.Capture(state, heroes),
            blacksmith = CaptureEquipment(),
            totems = ReadTotems().Where(item => item.inStatue).ToDictionary(item => item.id),
            statueParts = new Dictionary<int, int>(state.statueParts),
            manor = new ManorSave { auraLevel = state.manor.auraLevel },
            heroId = state.heroId,
            heroGold = state.heroGold,
            heroGoldById = state.heroGoldById == null ? new Dictionary<int, long>()
                : new Dictionary<int, long>(state.heroGoldById),
            recruit = new RecruitSave { heroes = new HashSet<int>(state.recruit.heroes) },
            growth = state.growth.ToDictionary(pair => pair.Key, pair => new HeroProgress
            {
                level = pair.Value.level,
                star = pair.Value.star,
                exp = pair.Value.exp
            })
        };
    }

    /// <summary>Copies the equipment ledger independently of inventory and combat history.</summary>
    /// <returns>Detached ownership, stock and receipts.</returns>
    internal BlacksmithSave CaptureEquipment()
    {
        return JsonConvert.DeserializeObject<BlacksmithSave>(JsonConvert.SerializeObject(state.blacksmith));
    }

    /// <summary>Checks only world dispatch ownership, independent of legacy journeys.</summary>
    /// <param name="heroId">Owned hero identity.</param>
    /// <returns>Whether the hero is outside the Home dispatch phase.</returns>
    internal bool IsDispatched(int heroId)
    {
        return state.explore.dispatches != null && state.explore.dispatches.TryGetValue(heroId, out var hero)
            && hero.phase != ExploreDispatchPhase.Home;
    }

    /// <summary>Freezes route identities before arrival events can commit another village state.</summary>
    /// <returns>World route values without mutable hunting records.</returns>
    internal (int heroId, string dispatchId, ExploreDispatchPhase phase)[] CaptureRoutes()
    {
        var dispatches = state.explore.dispatches;
        if (dispatches == null || dispatches.Count == 0)
            return Array.Empty<(int, string, ExploreDispatchPhase)>();

        var routes = new (int, string, ExploreDispatchPhase)[dispatches.Count];
        int index = 0;
        foreach (var hero in dispatches.Values)
            routes[index++] = (hero.heroId, hero.dispatchId, hero.phase);

        return routes;
    }

    /// <summary>Reads a personal balance from an isolated village transaction.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="heroId">Owned hero identity.</param>
    /// <returns>The candidate balance, or zero for an unowned hero.</returns>
    internal static long ReadHeroGold(HomeVillageSave next, int heroId)
    {
        if (heroId <= 0)
            return 0;

        if (heroId == next.heroId)
            return next.heroGold;

        return next.recruit.heroes.Contains(heroId)
            && next.heroGoldById.TryGetValue(heroId, out long balance) ? balance : 0;
    }

    /// <summary>Deducts one owned hero's personal currency only after validating the full amount.</summary>
    /// <param name="next">Detached village candidate committed by the caller after all transaction checks.</param>
    /// <param name="heroId">Actual equipment buyer identity.</param>
    /// <param name="amount">Nonnegative configured price.</param>
    /// <returns>Whether the candidate contains the complete valid payment.</returns>
    internal static bool SpendHeroGold(HomeVillageSave next, int heroId, long amount)
    {
        if (heroId <= 0 || amount < 0 || (heroId != next.heroId && !next.recruit.heroes.Contains(heroId))
            || ReadHeroGold(next, heroId) < amount)
            return false;

        if (heroId == next.heroId)
            next.heroGold -= amount;
        else
            next.heroGoldById[heroId] -= amount;

        return true;
    }

    /// <summary>Adds a nonnegative quantity to an isolated transaction candidate.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="itemId">Item identity.</param>
    /// <param name="amount">Quantity to add.</param>
    internal static void Add(HomeVillageSave next, int itemId, long amount)
    {
        if (amount < 0)
            throw new InvalidOperationException("Village rewards cannot remove items.");

        next.items.TryGetValue(itemId, out long current);
        next.items[itemId] = checked(current + amount);
    }

    /// <summary>Reads actual area membership instead of deriving it from the highest area.</summary>
    /// <param name="area">Original region ID.</param>
    /// <returns>Whether progression has unlocked this region.</returns>
    internal bool IsShopAreaUnlocked(int area)
    {
        return state.explore.unlockedAreas.Contains(area);
    }

    /// <summary>Reads the current period identity for a pending purchase.</summary>
    /// <param name="offer">Active catalog definition.</param>
    /// <returns>Stock identity.</returns>
    internal long ShopPeriod(Config.ShopGoods offer)
    {
        return ShopEntity.Period(state.shop, offer);
    }

    /// <summary>Reads current usage without exposing the village state.</summary>
    /// <param name="offer">Active catalog definition.</param>
    /// <returns>Used packs for this limit.</returns>
    internal long ShopUsage(Config.ShopGoods offer)
    {
        return ShopEntity.Usage(state, offer);
    }

    /// <summary>Reads actual zero-cost market deliveries from persisted receipts.</summary>
    /// <param name="id">Original free offer identity.</param>
    /// <returns>Lifetime delivered units.</returns>
    internal long FreeMarketDeliveries(int id)
    {
        return state.shop.receipts.Where(receipt => receipt.IsFreeMarketDelivery(id)).Sum(receipt => receipt.amount);
    }

    /// <summary>Commits manual refresh, quota recovery and automatic restock together.</summary>
    /// <param name="shop">Shop holding the submitted refresh quote.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether the requested refresh was applied.</returns>
    internal ShopPurchaseResult RefreshMarket(ShopEntity shop, long now)
    {
        var next = Snapshot();
        bool changed = ShopEntity.Advance(next, now);
        var result = shop.ApplyRefresh(next);
        if (changed || result == ShopPurchaseResult.Success)
            Commit(next);

        return result;
    }

    /// <summary>Commits one complete shop candidate through the unique village save.</summary>
    /// <param name="shop">Trading rule owner.</param>
    /// <param name="offer">Selected and qualified catalog version.</param>
    /// <param name="quantity">Requested packs.</param>
    /// <param name="now">UTC ticks shared by all clock checks and the receipt.</param>
    /// <returns>Order outcome before visual feedback.</returns>
    internal ShopPurchaseResult Purchase(ShopEntity shop, Config.ShopGoods offer, int quantity, long now)
    {
        var next = Snapshot();
        bool changed = ShopEntity.Advance(next, now);
        if (!shop.IsCurrent(next, offer))
        {
            if (changed)
                Commit(next);

            return ShopPurchaseResult.Expired;
        }

        bool horn = offer.ItemID == Config.Excel.exploreHornSettingConfig[1].ItemID;
        if (horn)
        {
            var explore = XEntityManager.GetSingleton().QueryEntity<ExploreEntity>();
            changed |= explore.AdvanceHorn(next, now);
        }

        var result = ShopEntity.CheckPurchase(next, offer, quantity, now, out var receipt);
        if (result == ShopPurchaseResult.Success)
        {
            ShopEntity.ApplyPurchase(next, receipt);
            if (horn && next.items[offer.ItemID] >= Config.Excel.exploreHornSettingConfig[1].Capacity)
                next.explore.horn.nextRefreshTicks = 0;
        }

        if (changed || result == ShopPurchaseResult.Success)
            Commit(next);

        return result;
    }


    /// <summary>Retains private frozen reports for operations that never edit combat history.</summary>
    /// <returns>A candidate with independently owned mutable activity data.</returns>
    private HomeVillageSave ActivityCandidate()
    {
        var next = CaptureActivity();
        next.lastFight = state.lastFight;
        for (int i = 0; i < next.campaign.records.Count; i++)
            next.campaign.records[i].RetainArchive(state.campaign.records[i]);

        if (next.arena != null)
        {
            for (int i = 0; i < next.arena.records.Count; i++)
                next.arena.records[i].RetainArchive(state.arena.records[i]);
        }

        if (state.explore.randomEvents != null)
        {
            foreach (var pair in state.explore.randomEvents)
                next.explore.randomEvents[pair.Key].assembly = pair.Value.assembly;
        }

        return next;
    }

    /// <summary>Persists costs and outputs together before publishing the new state.</summary>
    /// <param name="next">Fully calculated transaction candidate.</param>
    private void Commit(HomeVillageSave next)
    {
        HeroEntity.InitializeGrowth(next, false);
        HeroEntity.AdvanceEarnedExperience(next);
        HeroEntity.MigrateHealth(next);
        if (next.heroGoldById == null)
            next.heroGoldById = new Dictionary<int, long>();

        foreach (int id in next.recruit.heroes)
        {
            if (id != next.heroId && !next.heroGoldById.ContainsKey(id))
                next.heroGoldById.Add(id, Config.Excel.recruitHeroConfig[id].InitialGold);
        }

        PlayerPrefs.SetString(storageKey, JsonConvert.SerializeObject(next, saveSettings));
        PlayerPrefs.Save();
        state = next;
        buildings.Restore(state.buildings);
        heroes.Restore(state);
    }

}

/// <summary>Detached original village outputs for implemented and explicitly deferred consumers.</summary>
public sealed class HomeSettlementParameters
{
    /// <summary>The unique committed village level that produced these values.</summary>
    public int level
    { get; set; }

    /// <summary>Actual deployed-hero capacity consumed by deployment.</summary>
    public int deployHero
    { get; set; }

    /// <summary>Actual percentage consumed by the existing tax calculation.</summary>
    public int tax
    { get; set; }

    /// <summary>Original initial level consumed only when a new hero is acquired.</summary>
    public int heroInitLevel
    { get; set; }

    /// <summary>Original settlement ceiling applied to already-earned hero experience.</summary>
    public int heroMaxLevel
    { get; set; }

    /// <summary>Original supply storage contract for the later supply system.</summary>
    public int supplyMax
    { get; set; }

    /// <summary>Original adventure-team contract for the later adventure system.</summary>
    public int adventureTeamNum
    { get; set; }

    /// <summary>Original ordered village shop goods, without granting or implementing those offers.</summary>
    public int[] goods
    { get; set; }
}
