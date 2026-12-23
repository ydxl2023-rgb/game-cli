using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Entity;
using UnityEngine;

/// <summary>Durable stages of an actual inn visit.</summary>
public enum InnVisitPhase
{
    /// <summary>Walking to the original waiting point.</summary>
    GoingToWait,
    /// <summary>Waiting for eligibility, food, funds or capacity.</summary>
    Waiting,
    /// <summary>Owns a seat while walking to the original rest point.</summary>
    GoingToRest,
    /// <summary>The meal has been paid and owns its frozen deadline.</summary>
    Dining,
    /// <summary>Recovery committed; the world displays the actual gain.</summary>
    Leaving,
    /// <summary>World feedback released the hero for its next action.</summary>
    Complete
}

/// <summary>Actual cause of an unpaid service wait.</summary>
public enum InnWaitReason
{
    /// <summary>No unmet requirement.</summary>
    None,
    /// <summary>Building is not yet available or constructed.</summary>
    Locked,
    /// <summary>Every actual seat is reserved or occupied.</summary>
    Full,
    /// <summary>No configured food is in stock.</summary>
    NoFood,
    /// <summary>The hero cannot afford any stocked food.</summary>
    NoGold,
    /// <summary>A higher priority action currently owns the hero.</summary>
    Busy
}

/// <summary>One hero's durable unpaid or paid service, inside the village transaction.</summary>
public sealed class InnVisitSave
{
    /// <summary>Identity retained across world and application reloads.</summary>
    public string visitId
    { get; set; }

    /// <summary>Actual owner of the personal wallet and stamina.</summary>
    public int heroId
    { get; set; }

    /// <summary>Current service ownership stage.</summary>
    public InnVisitPhase phase
    { get; set; }

    /// <summary>Current unpaid shortage or competition.</summary>
    public InnWaitReason waitReason
    { get; set; }

    /// <summary>UTC payment time, zero before payment.</summary>
    public long startTicks
    { get; set; }

    /// <summary>Frozen UTC paid deadline, including zero-duration meals.</summary>
    public long endTicks
    { get; set; }

    /// <summary>Actual food debited at arrival.</summary>
    public int productId
    { get; set; }

    /// <summary>Personal gold actually charged at arrival; legacy paid archives do not replay payment.</summary>
    public long paidGold
    { get; set; }

    /// <summary>Recovery percentage frozen at payment.</summary>
    public int recoveryPercent
    { get; set; }

    /// <summary>Actual recovered units after the capacity limit.</summary>
    public int recoveredPower
    { get; set; }

    /// <summary>One hundred for primary percentage, native dispatch capacity otherwise.</summary>
    public int powerCapacity
    { get; set; }
}

/// <summary>Inn-owned records persisted only as part of the existing village aggregate.</summary>
public sealed class InnSave
{
    /// <summary>Actual hero visits; a completed entry may be replaced by its next visit.</summary>
    public Dictionary<int, InnVisitSave> visits { get; set; } = new Dictionary<int, InnVisitSave>();

    /// <summary>Cumulative actual production batches per product.</summary>
    public Dictionary<int, long> crafts { get; set; } = new Dictionary<int, long>();

    /// <summary>Completed meal identities prevent replayed completion.</summary>
    public HashSet<string> mealReceipts { get; set; } = new HashSet<string>();

    /// <summary>Income collection identities prevent repeated credit.</summary>
    public Dictionary<string, long> collectionReceipts { get; set; } = new Dictionary<string, long>();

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
public enum InnAction
{
    /// <summary>Constructs the inn.</summary>
    Repair,
    /// <summary>Immediately commits a manual production batch.</summary>
    Craft
}

/// <summary>Owns inn rules within the village save, without a separate wallet or clock.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class InnEntity : XEntity
{
    /// <summary>Original inn identity.</summary>
    public int buildingId
    { get { return 60017; } }

    /// <summary>Captures a detached array for existing external review observers.</summary>
    /// <param name="village">Current building collection.</param>
    /// <returns>An independent array of immutable services.</returns>
    public BuildingService[] CaptureServices(HomeVillageEntity village)
    {
        return ReadServices(village).ToArray();
    }

    /// <summary>Reads every unlocked food in the original configured order.</summary>
    /// <param name="village">Current building collection.</param>
    /// <returns>Read-only recipes for the current level.</returns>
    public BuildingServices ReadServices(HomeVillageEntity village)
    {
        return village.buildings.GetServices(buildingId);
    }

    /// <summary>Checks ownership that must finish before another hero action.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual hero identity.</param>
    /// <returns>Whether reserved rest, paid dining or recovery feedback owns this hero.</returns>
    public static bool IsServing(HomeVillageSave saved, int heroId)
    {
        if (saved.inn == null)
            return heroId == saved.heroId && saved.innRestEndTicks != 0;

        return saved.inn.visits.TryGetValue(heroId, out var visit)
            && (visit.phase == InnVisitPhase.GoingToRest || visit.phase == InnVisitPhase.Dining
                || visit.phase == InnVisitPhase.Leaving);
    }

    /// <summary>Checks a current rest intention that takes priority over a new passive exploration departure.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <returns>Whether waiting, reserved service or actual exit still owns this rest intention.</returns>
    public static bool IsVisiting(HomeVillageSave saved, int heroId)
    {
        if (saved.inn == null)
            return heroId == saved.heroId && saved.innRestEndTicks != 0;

        return saved.inn.visits.TryGetValue(heroId, out var visit) && visit.phase != InnVisitPhase.Complete;
    }

    /// <summary>Reads the unique stamina value and its explicit unit.</summary>
    /// <param name="saved">Committed or detached village.</param>
    /// <param name="heroId">Actual hero identity.</param>
    /// <param name="capacity">Percentage or native capacity.</param>
    /// <returns>Actual available power; uncreated recruits have their original initial capacity.</returns>
    public static int ReadPower(HomeVillageSave saved, int heroId, out int capacity)
    {
        capacity = 100;
        if (heroId == saved.heroId)
            return saved.energyPercent;

        if (saved.explore.dispatches != null && saved.explore.dispatches.TryGetValue(heroId, out var dispatch))
        {
            capacity = dispatch.staminaCapacity;

            return dispatch.stamina;
        }

        capacity = Config.Excel.exploreDispatchSettingConfig[1].InitialPower;

        return capacity;
    }

    /// <summary>Migrates only historical inn data without charging, refunding or changing stamina.</summary>
    /// <param name="next">Detached legacy village.</param>
    /// <param name="service">Historical first food resolved from the committed building.</param>
    /// <returns>Whether migration was required.</returns>
    public static bool Migrate(HomeVillageSave next, BuildingService service)
    {
        if (next.inn != null)
            return false;

        next.inn = new InnSave();
        if (next.innCrafts > 0)
            next.inn.crafts.Add(service.productId, next.innCrafts);

        if (next.innRestEndTicks != 0)
        {
            var visit = new InnVisitSave
            {
                visitId = "legacy-" + next.heroId + "-" + next.innRestEndTicks,
                heroId = next.heroId,
                phase = InnVisitPhase.Dining,
                startTicks = next.innRestEndTicks - (long)(service.seconds * TimeSpan.TicksPerSecond),
                endTicks = next.innRestEndTicks,
                productId = service.productId,
                recoveryPercent = service.recoveryPercent,
                powerCapacity = 100
            };

            next.inn.visits.Add(next.heroId, visit);
            next.innRestEndTicks = 0;
        }

        return true;
    }

    /// <summary>Applies a typed manual operation to a detached candidate.</summary>
    /// <param name="action">Requested operation.</param>
    /// <param name="next">Detached village.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Current feature prerequisites.</param>
    /// <param name="productId">Stable recipe identity; zero selects the historical first recipe.</param>
    /// <returns>Whether a valid business change was made.</returns>
    internal bool Execute(InnAction action, HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, int productId = 0)
    {
        if (!village.buildings.IsAvailable(buildingId, tasks))
            return false;

        if (action == InnAction.Repair)
            return village.buildings.Construct(next, buildingId);

        if (village.buildings.Level(buildingId) == 0)
            return false;

        if (action == InnAction.Craft)
        {
            var food = ReadServices(village).FindRecipe(productId);

            return food != null && Craft(next, food);
        }

        return false;
    }

    /// <summary>Accepts only the actual current world route's arrival.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="arrival">Actual route identity and stage.</param>
    /// <param name="now">UTC arrival time.</param>
    /// <returns>Whether the current route advanced.</returns>
    internal bool Arrive(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks,
        InnHeroArrived arrival, long now)
    {
        if (!next.inn.visits.TryGetValue(arrival.heroId, out var visit) || visit.visitId != arrival.visitId
            || visit.phase != arrival.phase)
            return false;

        if (visit.phase == InnVisitPhase.GoingToWait)
        {
            visit.phase = InnVisitPhase.Waiting;

            return true;
        }

        if (visit.phase == InnVisitPhase.Leaving)
        {
            visit.phase = InnVisitPhase.Complete;

            return true;
        }

        if (visit.phase != InnVisitPhase.GoingToRest)
            return false;

        var reason = CheckService(next, village, tasks, visit, out var food);
        if (reason != InnWaitReason.None)
        {
            visit.waitReason = reason;
            visit.phase = InnVisitPhase.GoingToWait;

            return true;
        }

        if (!HomeVillageEntity.SpendHeroGold(next, visit.heroId, food.price))
            return false;

        next.items[food.productId]--;
        next.innRevenue = checked(next.innRevenue + food.price);
        visit.productId = food.productId;
        visit.paidGold = food.price;
        visit.recoveryPercent = food.recoveryPercent;
        visit.startTicks = now;
        visit.endTicks = now + (long)(food.seconds * TimeSpan.TicksPerSecond);
        visit.phase = InnVisitPhase.Dining;
        visit.waitReason = InnWaitReason.None;

        return true;
    }

    /// <summary>Advances paid deadlines, actual waiters and approved online-only production.</summary>
    /// <param name="next">Village state owned by the caller.</param>
    /// <param name="village">Current projections.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="now">UTC clock.</param>
    /// <param name="busyHeroes">Higher-priority world action owners.</param>
    /// <param name="paused">Whether gathering or combat owns the world.</param>
    /// <param name="producedProductId">Actual successful batch output, or zero when none was produced.</param>
    /// <returns>Whether any actual business state changed.</returns>
    internal bool Advance(HomeVillageSave next, HomeVillageEntity village, TaskCollectionEntity tasks,
        long now, int[] busyHeroes, bool paused, out int producedProductId)
    {
        bool changed = AdvanceProduction(next, village, tasks, now, out producedProductId);
        foreach (var visit in next.inn.visits.Values)
        {
            if (visit.phase != InnVisitPhase.Dining || visit.endTicks > now)
                continue;

            if (!next.inn.mealReceipts.Contains(visit.visitId))
            {
                int before = ReadPower(next, visit.heroId, out int capacity);
                int gain = visit.heroId == next.heroId ? visit.recoveryPercent
                    : Mathf.CeilToInt(checked(capacity * visit.recoveryPercent) / 100f);
                int after = Math.Min(capacity, checked(before + gain));
                long meals = checked(next.innMeals + 1);
                var dispatch = visit.heroId == next.heroId ? null : next.explore.dispatches[visit.heroId];

                next.inn.mealReceipts.Add(visit.visitId);
                if (visit.heroId == next.heroId)
                    next.energyPercent = after;
                else
                    dispatch.stamina = after;

                visit.recoveredPower = after - before;
                visit.powerCapacity = capacity;
                next.innMeals = meals;
            }

            visit.phase = InnVisitPhase.Leaving;
            changed = true;
        }

        // The tutorial precedes regular dispatch, so its returning hero has no dispatch row yet.
        if (!paused && IsFirstMeal(next, tasks))
            changed |= Request(next, next.heroId);

        if (!paused && next.explore.dispatches != null)
        {
            foreach (int heroId in next.explore.dispatches.Keys)
            {
                int available = ReadPower(next, heroId, out _);
                if (heroId == next.heroId)
                    available = Mathf.FloorToInt(available
                        * Config.Excel.exploreDispatchSettingConfig[1].InitialPower / 100f);

                if (heroId > 0 && available <= 0)
                    changed |= Request(next, heroId);
            }
        }

        foreach (var visit in next.inn.visits.Values)
        {
            if (visit.phase != InnVisitPhase.Waiting && visit.phase != InnVisitPhase.GoingToWait)
                continue;

            bool busy = paused || busyHeroes.Contains(visit.heroId) || !CanVisit(next, visit.heroId)
                || next.explore.IsAway(visit.heroId)
                || HospitalEntity.IsVisiting(next, visit.heroId);
            var reason = busy ? InnWaitReason.Busy : CheckService(next, village, tasks, visit, out _);
            if (visit.waitReason != reason)
            {
                visit.waitReason = reason;
                changed = true;
            }

            if (visit.phase == InnVisitPhase.Waiting && reason == InnWaitReason.None)
            {
                visit.phase = InnVisitPhase.GoingToRest;
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Switches production without charging an uncommitted batch.</summary>
    /// <param name="next">Detached village.</param>
    /// <param name="enabled">Persistent desired switch.</param>
    /// <returns>Whether the switch changed.</returns>
    internal bool SetAutomatic(HomeVillageSave next, bool enabled)
    {
        if (next.inn.automatic == enabled)
            return false;

        next.inn.automatic = enabled;
        next.inn.workId = null;
        next.inn.workProductId = 0;
        next.inn.workEndTicks = 0;

        return true;
    }

    /// <summary>Matches the original GotoRest exception for the active introductory meal.</summary>
    /// <param name="next">Detached candidate.</param>
    /// <param name="tasks">Current main task owner.</param>
    /// <returns>Whether the primary hero should eat before ordinary dispatch becomes available.</returns>
    private static bool IsFirstMeal(HomeVillageSave next, TaskCollectionEntity tasks)
    {
        if (next.innMeals != 0 || next.heroId <= 0)
            return false;

        var task = tasks.GetTrackedTask();

        return task != null && task.status == TaskStatus.Active && task.configuration.ID == 60110;
    }

    /// <summary>Queues an eligible automatic visitor without charging before actual arrival.</summary>
    /// <param name="next">Detached candidate.</param>
    /// <param name="heroId">Actual service owner.</param>
    /// <returns>Whether a new visit was accepted.</returns>
    private static bool Request(HomeVillageSave next, int heroId)
    {
        if (heroId <= 0 || heroId != next.heroId && !next.recruit.heroes.Contains(heroId)
            || !HeroResources.WorldReady(heroId) || !CanVisit(next, heroId)
            || next.explore.IsAway(heroId)
            || next.inn.visits.TryGetValue(heroId, out var previous) && previous.phase != InnVisitPhase.Complete)
            return false;

        ReadPower(next, heroId, out int capacity);

        var visit = new InnVisitSave
        {
            visitId = Guid.NewGuid().ToString("N"),
            heroId = heroId,
            phase = InnVisitPhase.GoingToWait,
            powerCapacity = capacity
        };

        next.inn.visits[heroId] = visit;

        return true;
    }

    /// <summary>Checks the real seat, stock, eligibility and final personal price.</summary>
    /// <param name="next">Detached candidate.</param>
    /// <param name="village">Building projections.</param>
    /// <param name="tasks">Current prerequisites.</param>
    /// <param name="visit">Actual waiting or reserved hero.</param>
    /// <param name="food">First affordable stocked food in original order.</param>
    /// <returns>The actual rejection reason.</returns>
    private InnWaitReason CheckService(HomeVillageSave next, HomeVillageEntity village,
        TaskCollectionEntity tasks, InnVisitSave visit, out BuildingService food)
    {
        food = null;
        int level = village.buildings.Level(buildingId);
        if (level == 0 || !village.buildings.IsAvailable(buildingId, tasks))
            return InnWaitReason.Locked;

        if (!CanVisit(next, visit.heroId) || next.explore.IsAway(visit.heroId)
            || (ReadPower(next, visit.heroId, out int capacity) >= capacity
                && !(visit.heroId == next.heroId && IsFirstMeal(next, tasks)))
            || HospitalEntity.IsVisiting(next, visit.heroId))
            return InnWaitReason.Busy;

        int used = next.inn.visits.Values.Count(item => item.heroId != visit.heroId
            && (item.phase == InnVisitPhase.GoingToRest || item.phase == InnVisitPhase.Dining));
        if (used >= Config.Excel.homeBuildingLevelConfig[buildingId * 1000 + level].Capacity)
            return InnWaitReason.Full;

        bool stocked = false;
        foreach (var item in ReadServices(village))
        {
            if (!next.items.TryGetValue(item.productId, out long stock) || stock <= 0)
                continue;

            stocked = true;
            if (HomeVillageEntity.ReadHeroGold(next, visit.heroId) < item.price)
                continue;

            food = item;

            return InnWaitReason.None;
        }

        return stocked ? InnWaitReason.NoGold : InnWaitReason.NoFood;
    }

    /// <summary>Commits one actual batch and its product-specific observation together.</summary>
    /// <param name="next">Village state owned by the caller.</param>
    /// <param name="food">Unlocked recipe.</param>
    /// <returns>Whether material and output were exchanged.</returns>
    private bool Craft(HomeVillageSave next, BuildingService food)
    {
        var setting = Config.Excel.homeInnSettingConfig[buildingId];
        if (!next.items.TryGetValue(food.materialId, out long material) || material < setting.MaterialCount)
            return false;

        next.items.TryGetValue(food.productId, out long stock);
        next.inn.crafts.TryGetValue(food.productId, out long batches);
        long remaining = checked(material - setting.MaterialCount);
        long output = checked(stock + setting.OutputCount);
        long productCrafts = checked(batches + 1);
        long crafts = checked(next.innCrafts + 1);

        next.items[food.materialId] = remaining;
        next.items[food.productId] = output;
        next.inn.crafts[food.productId] = productCrafts;
        next.innCrafts = crafts;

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
        var saved = next.inn;
        if (!saved.automatic || village.buildings.Level(buildingId) == 0
            || !village.buildings.IsAvailable(buildingId, tasks))
            return false;

        if (saved.workId != null && saved.workEndTicks > now)
            return false;

        var setting = Config.Excel.homeInnSettingConfig[buildingId];
        var foods = ReadServices(village);
        bool changed = false;
        if (saved.workId != null)
        {
            BuildingService pending = null;
            foreach (var item in foods)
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

        BuildingService food = null;
        foreach (var item in foods)
            if (!next.items.TryGetValue(item.productId, out long stock) || stock < setting.AutoTargetCount)
            {
                food = item;

                break;
            }
        if (food == null || !next.items.TryGetValue(food.materialId, out long material)
            || material < setting.MaterialCount)
            return changed;

        long endTicks = checked(now + (long)(setting.AutoBatchSeconds * TimeSpan.TicksPerSecond));

        saved.workId = Guid.NewGuid().ToString("N");
        saved.workProductId = food.productId;
        saved.workEndTicks = endTicks;

        return true;
    }

    /// <summary>Rejects dead or unacknowledged heroes while higher-priority recovery owns them.</summary>
    /// <param name="saved">Detached or committed hero state.</param>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <returns>Whether living ownership permits a rest intention.</returns>
    private static bool CanVisit(HomeVillageSave saved, int heroId)
    {
        if (GraveyardEntity.IsVisiting(saved, heroId))
            return false;

        if (heroId == saved.heroId)
            return saved.recruitmentAcknowledged && HeroEntity.ReadHealth(saved, heroId) > 0;

        if (!saved.recruit.heroes.Contains(heroId))
            return false;

        return HeroEntity.ReadHealth(saved, heroId) > 0;
    }
}
