using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;

/// <summary>Durable stages of an actual hospital visit.</summary>
public enum HospitalVisitPhase
{
    /// <summary>Walking to the original waiting point.</summary>
    GoingToWait,
    /// <summary>Waiting for eligibility, medicine, funds or capacity.</summary>
    Waiting,
    /// <summary>Owns a seat while walking to the original treatment point.</summary>
    GoingToHealing,
    /// <summary>The treatment has been paid and owns its frozen deadline.</summary>
    Healing,
    /// <summary>Recovery committed; the world displays the actual gain.</summary>
    Leaving,
    /// <summary>World feedback released the hero for its next action.</summary>
    Complete
}

/// <summary>Unit of the frozen completion feedback, independent from the hero's unique actual health.</summary>
public enum HospitalRecoveryUnit
{
    /// <summary>Historical completion archives recorded percentage points.</summary>
    LegacyPercent,
    /// <summary>New completions record original-attribute integer health.</summary>
    ActualHealth
}

/// <summary>Actual cause of an unpaid service wait.</summary>
public enum HospitalWaitReason
{
    /// <summary>No unmet requirement.</summary>
    None,
    /// <summary>Building is not yet available or constructed.</summary>
    Locked,
    /// <summary>Every actual seat is reserved or occupied.</summary>
    Full,
    /// <summary>No configured medicine is in stock.</summary>
    NoMedicine,
    /// <summary>The hero cannot afford any stocked medicine.</summary>
    NoGold,
    /// <summary>A higher priority action currently owns the hero.</summary>
    Busy
}

/// <summary>One hero's durable unpaid or paid service, inside the village transaction.</summary>
public sealed class HospitalVisitSave
{
    /// <summary>Identity retained across world and application reloads.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual owner of the personal wallet and health.</summary>
    public int heroId
    { get; set; }

    /// <summary>Current service ownership stage.</summary>
    public HospitalVisitPhase phase
    { get; set; }

    /// <summary>Current unpaid shortage or competition.</summary>
    public HospitalWaitReason waitReason
    { get; set; }

    /// <summary>UTC payment time, zero before payment.</summary>
    public long startTicks
    { get; set; }

    /// <summary>Frozen UTC paid deadline, including zero-duration treatments.</summary>
    public long endTicks
    { get; set; }

    /// <summary>Actual medicine debited at arrival.</summary>
    public int productId
    { get; set; }

    /// <summary>Personal gold actually charged at arrival; legacy paid archives do not replay payment.</summary>
    public long paidGold
    { get; set; }

    /// <summary>Recovery percentage frozen at payment.</summary>
    public int recoveryPercent
    { get; set; }

    /// <summary>Actual recovered units after the capacity limit.</summary>
    public long recoveredHealth
    { get; set; }

    /// <summary>Frozen feedback unit; missing legacy fields retain their original percentage display.</summary>
    public HospitalRecoveryUnit recoveredHealthUnit
    { get; set; }


}

/// <summary>Hospital-owned records persisted only as part of the existing village aggregate.</summary>
public sealed class HospitalSave
{
    /// <summary>Actual hero visits; a completed entry may be replaced by its next visit.</summary>
    public Dictionary<int, HospitalVisitSave> visits
    { get; set; } = new Dictionary<int, HospitalVisitSave>();

    /// <summary>Cumulative actual production batches per product.</summary>
    public Dictionary<int, long> crafts
    { get; set; } = new Dictionary<int, long>();

    /// <summary>Completed treatment identities prevent replayed completion.</summary>
    public HashSet<string> treatmentReceipts
    { get; set; } = new HashSet<string>();

    /// <summary>Income collection identities prevent repeated credit.</summary>
    public Dictionary<string, long> collectionReceipts
    { get; set; } = new Dictionary<string, long>();

    /// <summary>Actual completed treatments, retaining historical completed primary service.</summary>
    public long treatments
    { get; set; }

    /// <summary>Persistent player choice, independent of page visibility.</summary>
    public bool automatic
    { get; set; }

    /// <summary>Current uncommitted automatic batch identity.</summary>
    public string workId
    { get; set; }

    /// <summary>Product selected in original recipe order.</summary>
    public int workProductId
    { get; set; }

    /// <summary>Online-only deadline of the current uncommitted batch.</summary>
    public long workEndTicks
    { get; set; }
}

/// <summary>Typed operations accepted by the village transaction owner.</summary>
public enum HospitalAction
{
    /// <summary>Constructs the hospital.</summary>
    Repair,
    /// <summary>Immediately commits a manual production batch.</summary>
    Craft,
    /// <summary>Requests a real visit, without payment.</summary>
    Heal
}

/// <summary>Owns hospital rules within the village save, without a separate wallet or clock.</summary>
[Initialize(InstallType.Startup)]
public sealed class HospitalEntity : XEntity
{
    /// <summary>Original hospital identity.</summary>
    public int buildingId
    { get { return 60018; } }

    /// <summary>Captures a detached array for existing external review observers.</summary>
    /// <param name="village">Current building collection.</param>
    /// <returns>An independent array of immutable services.</returns>
    public BuildingService[] CaptureServices(HomeVillageEntity village)
    {
        return ReadServices(village).ToArray();
    }

    /// <summary>Reads every unlocked medicine in the original configured order.</summary>
    /// <param name="village">Current building collection.</param>
    /// <returns>Read-only recipes for the current level.</returns>
    public BuildingServices ReadServices(HomeVillageEntity village)
    {
        return village.buildings.GetServices(buildingId);
    }

    /// <summary>Checks the actual supported merchant source without inventing future material offers.</summary>
    /// <param name="shop">Existing trading catalog and feature rule owner.</param>
    /// <param name="tasks">Authoritative feature prerequisites.</param>
    /// <param name="materialId">Actual medicine material displayed by the bubble.</param>
    /// <param name="village">Current inventory and real exploration area unlocks.</param>
    /// <returns>Whether the configured source guide leads to an available current material offer.</returns>
    public bool CanNavigateMaterialSource(ShopEntity shop, TaskCollectionEntity tasks, int materialId,
        HomeVillageEntity village)
    {
        if (!Config.Excel.homeBuildingItemConfig.TryGetValue(materialId, out var item)
            || item.SourceGuideID <= 0 || !shop.IsAvailable(tasks))
            return false;

        return shop.GetOffers((int)ShopCategory.AuctionHouse, village, item.Tier)
            .Any(id => Config.Excel.shopGoodsConfig[id].ItemID == materialId && shop.IsUnlocked(id, village, tasks));
    }

    /// <summary>Checks ownership that must finish before another hero action.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual hero identity.</param>
    /// <returns>Whether reserved treatment, paid healing or recovery feedback owns this hero.</returns>
    public static bool IsServing(HomeVillageSave saved, int heroId)
    {
        if (saved.hospital == null)
            return heroId == saved.heroId && saved.recovery == HeroRecoveryPhase.Healing;

        return saved.hospital.visits.TryGetValue(heroId, out var visit)
            && (visit.phase == HospitalVisitPhase.GoingToHealing || visit.phase == HospitalVisitPhase.Healing
                || visit.phase == HospitalVisitPhase.Leaving);
    }

    /// <summary>Checks a current treatment intention that takes priority over a new passive exploration departure.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <returns>Whether waiting, reserved service or actual exit still owns this treatment intention.</returns>
    public static bool IsVisiting(HomeVillageSave saved, int heroId)
    {
        if (saved.hospital == null)
            return heroId == saved.heroId && saved.recovery == HeroRecoveryPhase.Healing;

        return saved.hospital.visits.TryGetValue(heroId, out var visit) && visit.phase != HospitalVisitPhase.Complete;
    }

    /// <summary>Migrates only historical hospital data without charging, refunding or changing health.</summary>
    /// <param name="next">Detached legacy village.</param>
    /// <param name="service">Historical first medicine resolved from the committed building.</param>
    /// <returns>Whether migration was required.</returns>
    public static bool Migrate(HomeVillageSave next, BuildingService service)
    {
        if (next.hospital != null)
            return false;

        next.hospital = new HospitalSave();
        if (next.crafts > 0)
            next.hospital.crafts.Add(Config.Excel.homeBuildingGoodsConfig[600180011].ProductID, next.crafts);

        if (next.recovery == HeroRecoveryPhase.Healing)
        {
            var visit = new HospitalVisitSave
            {
                visitId = "legacy-" + next.heroId + "-" + next.healingEndTicks,
                heroId = next.heroId,
                phase = HospitalVisitPhase.Healing,
                startTicks = next.healingEndTicks - (long)(service.seconds * TimeSpan.TicksPerSecond),
                endTicks = next.healingEndTicks,
                productId = service.productId,
                recoveryPercent = service.recoveryPercent
            };

            next.hospital.visits.Add(next.heroId, visit);
        }
        else if (next.recovery == HeroRecoveryPhase.Traveling)
            Request(next, next.heroId, true);
        else if (next.recovery == HeroRecoveryPhase.Complete)
            next.hospital.treatments = 1;

        return true;
    }

    /// <summary>Applies a typed manual operation to a detached candidate.</summary>
    /// <param name="action">Requested operation.</param>
    /// <param name="next">Detached village.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Current feature prerequisites.</param>
    /// <param name="productId">Stable recipe identity; zero selects the historical first recipe.</param>
    /// <param name="heroId">Actual visitor; zero selects the primary hero.</param>
    /// <param name="firstTreatment">Whether the original introductory exception is currently active.</param>
    /// <returns>Whether a valid business change was made.</returns>
    internal bool Execute(HospitalAction action, HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, int productId = 0, int heroId = 0, bool firstTreatment = false)
    {
        if (!village.buildings.IsAvailable(buildingId, tasks))
            return false;

        if (action == HospitalAction.Repair)
            return village.buildings.Construct(next, buildingId);

        if (village.buildings.Level(buildingId) == 0)
            return false;

        if (action == HospitalAction.Heal)
            return Request(next, heroId == 0 ? next.heroId : heroId, firstTreatment);

        if (action == HospitalAction.Craft)
        {
            var medicine = ReadServices(village).FindRecipe(productId);

            return medicine != null && Craft(next, medicine);
        }

        return false;
    }

    /// <summary>Accepts a deficient owned hero without charging before actual arrival.</summary>
    /// <param name="next">Detached candidate.</param>
    /// <param name="heroId">Actual service owner.</param>
    /// <param name="firstTreatment">Original first-treatment exception; never applied to other heroes.</param>
    /// <returns>Whether a new visit was accepted.</returns>
    internal static bool Request(HomeVillageSave next, int heroId, bool firstTreatment = false)
    {
        if (next.hospital.visits.TryGetValue(heroId, out var previous)
            && previous.phase != HospitalVisitPhase.Complete)
            return false;

        long health = HeroEntity.ReadHealth(next, heroId, out long maximum);
        if (!HeroResources.WorldReady(heroId) || !CanVisit(next, heroId, health)
            || next.explore.IsAway(heroId) || InnEntity.IsServing(next, heroId)
            || health >= maximum || health * 100 > maximum * 80 && !(firstTreatment && heroId == next.heroId))
            return false;

        var visit = new HospitalVisitSave
        {
            visitId = Guid.NewGuid().ToString("N"),
            heroId = heroId,
            phase = HospitalVisitPhase.GoingToWait
        };

        next.hospital.visits[heroId] = visit;
        if (heroId == next.heroId)
            next.recovery = HeroRecoveryPhase.Traveling;

        return true;
    }

    /// <summary>Accepts only the actual current world route's arrival.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="arrival">Actual route identity and stage.</param>
    /// <param name="now">UTC arrival time.</param>
    /// <returns>Whether the current route advanced.</returns>
    internal bool Arrive(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks,
        HospitalHeroArrived arrival, long now)
    {
        if (!next.hospital.visits.TryGetValue(arrival.heroId, out var visit) || visit.visitId != arrival.visitId
            || visit.phase != arrival.phase)
            return false;

        if (!arrival.arrived)
        {
            if (visit.phase != HospitalVisitPhase.GoingToWait && visit.phase != HospitalVisitPhase.GoingToHealing)
                return false;

            visit.phase = visit.phase == HospitalVisitPhase.GoingToHealing
                ? HospitalVisitPhase.GoingToWait : HospitalVisitPhase.Complete;
            visit.waitReason = HospitalWaitReason.Busy;

            return true;
        }

        if (visit.phase == HospitalVisitPhase.GoingToWait)
        {
            visit.phase = HospitalVisitPhase.Waiting;

            return true;
        }

        if (visit.phase == HospitalVisitPhase.Leaving)
        {
            visit.phase = HospitalVisitPhase.Complete;

            return true;
        }

        if (visit.phase != HospitalVisitPhase.GoingToHealing)
            return false;

        var reason = CheckService(next, village, tasks, visit, out var medicine);
        if (reason != HospitalWaitReason.None)
        {
            visit.waitReason = reason;
            visit.phase = HospitalVisitPhase.GoingToWait;

            return true;
        }

        if (!HomeVillageEntity.SpendHeroGold(next, visit.heroId, medicine.price))
            return false;

        next.items[medicine.productId]--;
        next.hospitalRevenue = checked(next.hospitalRevenue + medicine.price);
        visit.productId = medicine.productId;
        visit.paidGold = medicine.price;
        visit.recoveryPercent = medicine.recoveryPercent;
        visit.startTicks = now;
        visit.endTicks = now + (long)(medicine.seconds * TimeSpan.TicksPerSecond);
        visit.phase = HospitalVisitPhase.Healing;
        if (visit.heroId == next.heroId)
        {
            next.recovery = HeroRecoveryPhase.Healing;
            next.healingEndTicks = visit.endTicks;
        }
        visit.waitReason = HospitalWaitReason.None;

        return true;
    }

    /// <summary>Advances paid deadlines, actual waiters and approved online-only production.</summary>
    /// <param name="next">Village state owned by the caller.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="now">UTC clock.</param>
    /// <param name="busyHeroes">Higher-priority world action owners.</param>
    /// <param name="paused">Whether gathering or combat owns the world.</param>
    /// <param name="firstTreatment">Whether the original first-treatment exception is active.</param>
    /// <param name="producedProductId">Actual successful batch output, or zero when none was produced.</param>
    /// <returns>Whether any actual business state changed.</returns>
    internal bool Advance(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks,
        long now, int[] busyHeroes, bool paused, bool firstTreatment, out int producedProductId)
    {
        bool changed = AdvanceProduction(next, village, tasks, now, out producedProductId);
        foreach (var visit in next.hospital.visits.Values)
        {
            if (visit.phase != HospitalVisitPhase.Healing || visit.endTicks > now)
                continue;

            if (!next.hospital.treatmentReceipts.Contains(visit.visitId))
            {
                long treatments = checked(next.hospital.treatments + 1);
                visit.recoveredHealth = HeroEntity.RecoverHealth(next, visit.heroId, visit.recoveryPercent);
                visit.recoveredHealthUnit = HospitalRecoveryUnit.ActualHealth;
                next.hospital.treatmentReceipts.Add(visit.visitId);
                next.hospital.treatments = treatments;
                if (visit.heroId == next.heroId)
                    next.recovery = HeroRecoveryPhase.Complete;
            }

            visit.phase = HospitalVisitPhase.Leaving;
            changed = true;
        }

        if (!paused && village.buildings.Level(buildingId) > 0
            && village.buildings.IsAvailable(buildingId, tasks))
        {
            foreach (int heroId in village.heroes.GetHeroIds())
                changed |= Request(next, heroId, heroId == next.heroId && firstTreatment);
        }

        foreach (var visit in next.hospital.visits.Values)
        {
            if (visit.phase != HospitalVisitPhase.Waiting && visit.phase != HospitalVisitPhase.GoingToWait)
                continue;

            var reason = HospitalWaitReason.Busy;
            if (!paused && !busyHeroes.Contains(visit.heroId))
            {
                long health = HeroEntity.ReadHealth(next, visit.heroId, out long maximum);
                if (CanVisit(next, visit.heroId, health) && !next.explore.IsAway(visit.heroId)
                    && !InnEntity.IsServing(next, visit.heroId))
                    reason = CheckService(next, village, tasks, visit, out _, (health, maximum));
            }

            if (visit.waitReason != reason)
            {
                visit.waitReason = reason;
                changed = true;
            }

            if (visit.phase == HospitalVisitPhase.Waiting && reason == HospitalWaitReason.None)
            {
                visit.phase = HospitalVisitPhase.GoingToHealing;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Stops an unpaid visit, leaving paid service and its receipts intact.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="heroId">Visitor selected by its actual identity.</param>
    /// <returns>Whether unpaid ownership was released.</returns>
    internal bool Cancel(HomeVillageSave next, int heroId)
    {
        if (!next.hospital.visits.TryGetValue(heroId, out var visit) || visit.phase == HospitalVisitPhase.Healing
            || visit.phase == HospitalVisitPhase.Leaving || visit.phase == HospitalVisitPhase.Complete)
            return false;

        visit.phase = HospitalVisitPhase.Complete;
        if (heroId == next.heroId)
        {
            next.recovery = next.hospital.treatments > 0 ? HeroRecoveryPhase.Complete : HeroRecoveryPhase.Idle;
            next.healingEndTicks = 0;
        }

        return true;
    }

    /// <summary>Releases unpaid visit ownership when the hospital attachment is removed.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <returns>Whether any unpaid visit was released without changing a paid deadline.</returns>
    internal bool ReleaseUnpaid(HomeVillageSave next)
    {
        bool changed = false;
        foreach (int heroId in next.hospital.visits.Keys)
            changed |= Cancel(next, heroId);

        return changed;
    }

    /// <summary>Switches production without charging an uncommitted batch.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="enabled">Persistent desired switch.</param>
    /// <returns>Whether the switch changed.</returns>
    internal bool SetAutomatic(HomeVillageSave next, bool enabled)
    {
        if (next.hospital.automatic == enabled)
            return false;

        next.hospital.automatic = enabled;
        next.hospital.workId = null;
        next.hospital.workProductId = 0;
        next.hospital.workEndTicks = 0;

        return true;
    }

    /// <summary>Checks the real seat, stock, eligibility and final personal price.</summary>
    /// <param name="next">Detached candidate.</param>
    /// <param name="village">Building projections.</param>
    /// <param name="tasks">Current prerequisites.</param>
    /// <param name="visit">Actual waiting or reserved hero.</param>
    /// <param name="medicine">First affordable stocked medicine in original order.</param>
    /// <param name="waiting">Health already checked by this waiting pass, absent on actual arrival.</param>
    /// <returns>The actual rejection reason.</returns>
    private HospitalWaitReason CheckService(HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, HospitalVisitSave visit, out BuildingService medicine,
        (long health, long maximum)? waiting = null)
    {
        medicine = null;
        int level = village.buildings.Level(buildingId);
        if (level == 0 || !village.buildings.IsAvailable(buildingId, tasks))
            return HospitalWaitReason.Locked;

        if (waiting.HasValue)
        {
            if (waiting.Value.health >= waiting.Value.maximum)
                return HospitalWaitReason.Busy;
        }
        else
        {
            long health = HeroEntity.ReadHealth(next, visit.heroId, out long maximum);
            if (!CanVisit(next, visit.heroId, health) || next.explore.IsAway(visit.heroId)
                || health >= maximum || InnEntity.IsServing(next, visit.heroId))
                return HospitalWaitReason.Busy;
        }

        int used = next.hospital.visits.Values.Count(item => item.heroId != visit.heroId
            && (item.phase == HospitalVisitPhase.GoingToHealing || item.phase == HospitalVisitPhase.Healing));
        if (used >= Config.Excel.homeBuildingLevelConfig[buildingId * 1000 + level].Capacity)
            return HospitalWaitReason.Full;

        bool stocked = false;
        foreach (var item in ReadServices(village))
        {
            if (!next.items.TryGetValue(item.productId, out long stock) || stock <= 0)
                continue;

            stocked = true;
            if (HomeVillageEntity.ReadHeroGold(next, visit.heroId) < item.price)
                continue;

            medicine = item;

            return HospitalWaitReason.None;
        }

        return stocked ? HospitalWaitReason.NoGold : HospitalWaitReason.NoMedicine;
    }

    /// <summary>Commits one actual batch and its product-specific observation together.</summary>
    /// <param name="next">Village state owned by the caller.</param>
    /// <param name="medicine">Unlocked recipe.</param>
    /// <returns>Whether material and output were exchanged.</returns>
    private bool Craft(HomeVillageSave next, BuildingService medicine)
    {
        var setting = Config.Excel.villageSettingConfig[1];
        if (!next.items.TryGetValue(medicine.materialId, out long material) || material < setting.MaterialCost)
            return false;

        next.items.TryGetValue(medicine.productId, out long stock);
        next.hospital.crafts.TryGetValue(medicine.productId, out long batches);
        long remaining = checked(material - setting.MaterialCost);
        long output = checked(stock + setting.OutputCount);
        long productCrafts = checked(batches + 1);
        long crafts = checked(next.crafts + 1);

        next.items[medicine.materialId] = remaining;
        next.items[medicine.productId] = output;
        next.hospital.crafts[medicine.productId] = productCrafts;
        next.crafts = crafts;

        return true;
    }

    /// <summary>Runs a single online batch without replaying time spent outside this attachment.</summary>
    /// <param name="next">Village state owned by the caller.</param>
    /// <param name="village">Current building projection.</param>
    /// <param name="tasks">Current availability.</param>
    /// <param name="now">Actual online time.</param>
    /// <param name="producedProductId">Output identity of this call's successful batch, or zero.</param>
    /// <returns>Whether work ownership or a batch changed.</returns>
    private bool AdvanceProduction(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks,
        long now, out int producedProductId)
    {
        producedProductId = 0;
        var saved = next.hospital;
        if (!saved.automatic || village.buildings.Level(buildingId) == 0
            || !village.buildings.IsAvailable(buildingId, tasks))
            return false;

        if (saved.workId != null && saved.workEndTicks > now)
            return false;

        var setting = Config.Excel.homeHospitalSettingConfig[buildingId];
        var medicines = ReadServices(village);
        bool changed = false;
        if (saved.workId != null)
        {
            BuildingService pending = null;
            foreach (var item in medicines)
                if (item.productId == saved.workProductId)
                {
                    pending = item;

                    break;
                }
            if (pending != null && (!next.items.TryGetValue(pending.productId, out long stock)
                || stock < setting.AutoTargetCount) && Craft(next, pending))
                producedProductId = pending.productId;

            saved.workId = null;
            saved.workProductId = 0;
            saved.workEndTicks = 0;
            changed = true;
        }

        BuildingService medicine = null;
        foreach (var item in medicines)
            if (!next.items.TryGetValue(item.productId, out long stock) || stock < setting.AutoTargetCount)
            {
                medicine = item;

                break;
            }
        if (medicine == null || !next.items.TryGetValue(medicine.materialId, out long material)
            || material < Config.Excel.villageSettingConfig[1].MaterialCost)
            return changed;

        long endTicks = checked(now + (long)(setting.AutoBatchSeconds * TimeSpan.TicksPerSecond));

        saved.workId = Guid.NewGuid().ToString("N");
        saved.workProductId = medicine.productId;
        saved.workEndTicks = endTicks;

        return true;
    }

    /// <summary>Rejects dead or unacknowledged heroes while higher-priority recovery owns them.</summary>
    /// <param name="saved">Detached or committed hero state.</param>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <param name="health">Health already read from the same input.</param>
    /// <returns>Whether living ownership permits a treatment intention.</returns>
    private static bool CanVisit(HomeVillageSave saved, int heroId, long health)
    {
        if (heroId <= 0 || heroId != saved.heroId && !saved.recruit.heroes.Contains(heroId))
            return false;

        return (heroId != saved.heroId || saved.recruitmentAcknowledged)
            && health > 0 && !GraveyardEntity.IsVisiting(saved, heroId);
    }
}
