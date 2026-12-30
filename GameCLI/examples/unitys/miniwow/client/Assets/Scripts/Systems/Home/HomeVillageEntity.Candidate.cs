using System;
using System.Collections.Generic;

/// <summary>Explicit mutable portions of an unpublished transaction. Other references are read-only.</summary>
[Flags]
internal enum VillageWrite
{
    /// <summary>Balances, hero growth and fields written by commit reconciliation.</summary>
    Core = 0,

    /// <summary>Own the recruit records modified by this operation.</summary>
    Recruit = 1 << 0,

    /// <summary>Own the growth records modified by this operation.</summary>
    Growth = 1 << 1,

    /// <summary>Own the building records modified by this operation.</summary>
    Building = 1 << 2,

    /// <summary>Own the hospital records modified by this operation.</summary>
    Hospital = 1 << 3,

    /// <summary>Own the inn records modified by this operation.</summary>
    Inn = 1 << 4,

    /// <summary>Own the graveyard records modified by this operation.</summary>
    Graveyard = 1 << 5,

    /// <summary>Own the shop records modified by this operation.</summary>
    Shop = 1 << 6,

    /// <summary>Own the forge records modified by this operation.</summary>
    Forge = 1 << 7,

    /// <summary>Own the deployment records modified by this operation.</summary>
    Deployment = 1 << 8,

    /// <summary>Own the clears records modified by this operation.</summary>
    Clears = 1 << 9,

    /// <summary>Own the assembly records modified by this operation.</summary>
    Assembly = 1 << 10,

    /// <summary>Own the tax records modified by this operation.</summary>
    Tax = 1 << 11,

    /// <summary>Own the idle records modified by this operation.</summary>
    Idle = 1 << 12,

    /// <summary>Own the rewards records modified by this operation.</summary>
    Rewards = 1 << 13,

    /// <summary>Own the daily records modified by this operation.</summary>
    Daily = 1 << 14,

    /// <summary>Own the trial records modified by this operation.</summary>
    Trial = 1 << 15,

    /// <summary>Own the arena records modified by this operation.</summary>
    Arena = 1 << 16,

    /// <summary>Own the statue records modified by this operation.</summary>
    Statue = 1 << 17,

    /// <summary>Own the tower records modified by this operation.</summary>
    Tower = 1 << 18,

    /// <summary>Own the manor records modified by this operation.</summary>
    Manor = 1 << 19,

    /// <summary>Own the realm records modified by this operation.</summary>
    Realm = 1 << 20,

    /// <summary>Own the journey records modified by this operation.</summary>
    Journey = 1 << 21,

    /// <summary>Own the dispatch records modified by this operation.</summary>
    Dispatch = 1 << 22,

    /// <summary>Own the regions records modified by this operation.</summary>
    Regions = 1 << 23,

    /// <summary>Own the horn records modified by this operation.</summary>
    Horn = 1 << 24,

    /// <summary>Own the events records modified by this operation.</summary>
    Events = 1 << 25,

    /// <summary>Own the search records modified by this operation.</summary>
    Search = 1 << 26,

    /// <summary>Own the collection and pending draw receipt.</summary>
    Relic = 1 << 27,
}

/// <summary>Creates private transaction roots without initializing unrelated default collections.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Creates the root before the entity detaches writable partitions.</summary>
    /// <returns>Unpublished root. All references initially belong to the source.</returns>
    internal HomeVillageSave Fork()
    {
        return (HomeVillageSave)MemberwiseClone();
    }
}

/// <summary>Isolates writes while retaining read-only records from the last commit.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Detach shared balances, reconciliation fields and the requested business records.</summary>
    /// <param name="fields">Domains edited by this operation and any nested rule calls.</param>
    /// <returns>Candidate private to the current synchronous transaction.</returns>
    private HomeVillageSave Candidate(VillageWrite fields)
    {
        var next = state.Fork();
        next.items = VillageCopy.Copy(state.items);
        next.growth = VillageCopy.Copy(state.growth);
        next.healthPoints = VillageCopy.Copy(state.healthPoints);
        next.heroGoldById = VillageCopy.Copy(state.heroGoldById);
        next.idle = idleWindow;

        const VillageWrite exploration = VillageWrite.Journey | VillageWrite.Dispatch | VillageWrite.Regions
            | VillageWrite.Horn | VillageWrite.Events | VillageWrite.Search;
        if ((fields & exploration) != 0)
            next.explore = state.explore.Fork();

        if ((fields & VillageWrite.Recruit) != 0)
        {
            next.recruit = VillageCopy.Copy(next.recruit);
            next.taskCalls = VillageCopy.Copy(next.taskCalls);
        }

        if ((fields & VillageWrite.Growth) != 0)
        {
            next.heroReceipts = VillageCopy.Copy(next.heroReceipts);
        }

        if ((fields & VillageWrite.Building) != 0)
        {
            next.buildings = VillageCopy.Copy(next.buildings);
            next.buildingUpgradeReceipts = VillageCopy.Copy(next.buildingUpgradeReceipts);
            next.settlementUpgradeReceipts = VillageCopy.Copy(next.settlementUpgradeReceipts);
        }

        if ((fields & VillageWrite.Hospital) != 0)
        {
            next.hospital = VillageCopy.Copy(next.hospital);
        }

        if ((fields & VillageWrite.Inn) != 0)
        {
            next.inn = VillageCopy.Copy(next.inn);
        }

        if ((fields & VillageWrite.Graveyard) != 0)
        {
            next.graveyard = VillageCopy.Copy(next.graveyard);
        }

        if ((fields & VillageWrite.Shop) != 0)
        {
            next.shop = VillageCopy.Copy(next.shop);
            next.shopPurchases = VillageCopy.Copy(next.shopPurchases);
            next.materialTrades = VillageCopy.Copy(next.materialTrades);
        }

        if ((fields & VillageWrite.Forge) != 0)
        {
            next.blacksmith = VillageCopy.Copy(next.blacksmith);
        }

        if ((fields & (VillageWrite.Deployment | VillageWrite.Recruit)) != 0)
        {
            next.deployment = VillageCopy.Copy(next.deployment);
        }

        if ((fields & VillageWrite.Clears) != 0)
        {
            next.passedStages = VillageCopy.Copy(next.passedStages);
            next.fightReceipts = VillageCopy.Copy(next.fightReceipts);
        }

        if ((fields & VillageWrite.Assembly) != 0)
        {
            next.assemblies = VillageCopy.Copy(next.assemblies);
        }

        if ((fields & VillageWrite.Tax) != 0)
        {
            next.tax = VillageCopy.Copy(next.tax);
        }

        if ((fields & VillageWrite.Idle) != 0)
        {
            next.idle = VillageCopy.Copy(next.idle);
        }

        if ((fields & VillageWrite.Rewards) != 0)
        {
            next.receipts = VillageCopy.Copy(next.receipts);
            next.firstGiftDays = VillageCopy.Copy(next.firstGiftDays);
            next.sevenDaySign = VillageCopy.Copy(next.sevenDaySign);
        }

        if ((fields & VillageWrite.Relic) != 0)
            next.relicDraw = VillageCopy.Copy(next.relicDraw);

        if ((fields & VillageWrite.Daily) != 0)
        {
            next.daily = VillageCopy.Copy(next.daily);
        }

        if ((fields & VillageWrite.Trial) != 0)
        {
            next.growthTrial = VillageCopy.Copy(next.growthTrial);
        }

        if ((fields & VillageWrite.Arena) != 0)
        {
            next.arena = VillageCopy.Copy(next.arena);
        }

        if ((fields & VillageWrite.Statue) != 0)
        {
            next.statueParts = VillageCopy.Copy(next.statueParts);
            next.totems = VillageCopy.Copy(next.totems);
        }

        if ((fields & VillageWrite.Tower) != 0)
        {
            next.tower = VillageCopy.Copy(next.tower);
        }

        if ((fields & VillageWrite.Manor) != 0)
        {
            next.manor = VillageCopy.Copy(next.manor);
            next.campaign = VillageCopy.Copy(next.campaign);
        }

        if ((fields & VillageWrite.Realm) != 0)
        {
            next.mysticRealm = VillageCopy.Copy(next.mysticRealm);
        }

        if ((fields & VillageWrite.Dispatch) != 0)
        {
            next.heroExperienceReceipts = VillageCopy.Copy(next.heroExperienceReceipts);
        }

        if ((fields & VillageWrite.Journey) != 0)
        {
            next.explore.completed = VillageCopy.Copy(next.explore.completed);
            next.explore.counts = VillageCopy.Copy(next.explore.counts);
        }

        if ((fields & VillageWrite.Dispatch) != 0)
        {
            if (state.explore.dispatches != null)
            {
                next.explore.dispatches = new Dictionary<int, ExploreDispatchSave>(state.explore.dispatches.Count);
                foreach (var pair in state.explore.dispatches)
                    next.explore.dispatches.Add(pair.Key, pair.Value.Fork());
            }
            next.explore.eventReceipts = VillageCopy.Copy(next.explore.eventReceipts);
            next.explore.counts = VillageCopy.Copy(next.explore.counts);
        }

        if ((fields & VillageWrite.Regions) != 0)
        {
            next.explore.unlockedAreas = VillageCopy.Copy(next.explore.unlockedAreas);
            next.explore.viewedAreas = VillageCopy.Copy(next.explore.viewedAreas);
            next.explore.areaSelections = VillageCopy.Copy(next.explore.areaSelections);
            next.explore.areaLevels = VillageCopy.Copy(next.explore.areaLevels);
        }

        if ((fields & VillageWrite.Horn) != 0)
        {
            next.explore.horn = VillageCopy.Copy(next.explore.horn);
        }

        if ((fields & VillageWrite.Events) != 0)
        {
            next.explore.randomEvents = VillageCopy.Copy(next.explore.randomEvents);
        }

        if ((fields & VillageWrite.Search) != 0)
        {
            next.explore.search = VillageCopy.Copy(next.explore.search);
        }

        return next;
    }
}
