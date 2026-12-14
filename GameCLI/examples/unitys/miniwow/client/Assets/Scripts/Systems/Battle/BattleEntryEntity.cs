using Oathx.Entity;
using System.Linq;
using System.Collections.Generic;

/// <summary>Business outcome of a stage entry check.</summary>
public enum BattleEntryStatus
{
    /// <summary>Prerequisites are satisfied.</summary>
    Available,
    /// <summary>Required task has not been claimed.</summary>
    Locked,
    /// <summary>No owned hero is available.</summary>
    MissingHero,
    /// <summary>The selected formation is ineligible.</summary>
    InvalidParty
}

/// <summary>Owns first-stage selection independently of battle execution.</summary>
[Initialize(InstallType.Startup, true)]
public sealed class BattleEntryEntity : XEntity
{
    /// <summary>Stage selected for the future battle runtime, or zero before selection.</summary>
    public int selectedId
    { get; private set; }

    /// <summary>Selected actual discovery instance; null denotes a fixed stage.</summary>
    public string selectedEventId
    { get; private set; }

    /// <summary>Checks the original feature prerequisite and actual roster.</summary>
    /// <param name="definition">Configured stage.</param>
    /// <param name="tasks">Actual reward receipts.</param>
    /// <param name="heroes">Actually recruited heroes.</param>
    /// <param name="passedStages">Durable victories used by subsequent configured boss entries.</param>
    /// <returns>Zero when available, otherwise a localized rejection.</returns>
    public BattleEntryStatus Check(Config.BattleEntry definition, TaskCollectionEntity tasks,
        HeroCollectionEntity heroes, IReadOnlyCollection<int> passedStages = null)
    {
        if (!tasks.IsClaimed(definition.RequiredTaskID))
            return BattleEntryStatus.Locked;

        if (heroes.count == 0)
            return BattleEntryStatus.MissingHero;

        var previous = definition.Mode == 0 ? Config.Excel.battleEntryConfig.Values
            .Where(row => row.Mode == 0).TakeWhile(row => row.ID != definition.ID).LastOrDefault() : null;
        if (previous != null && (passedStages == null || !passedStages.Contains(previous.ID)))
            return BattleEntryStatus.Locked;

        return BattleEntryStatus.Available;
    }

    /// <summary>Selects a reachable stage without reporting a battle victory.</summary>
    /// <param name="definition">Requested stage.</param>
    /// <param name="tasks">Current prerequisites.</param>
    /// <param name="heroes">Current roster.</param>
    /// <param name="passedStages">Durable prerequisite stage victories.</param>
    /// <returns>Zero on successful selection, otherwise a localized rejection.</returns>
    public BattleEntryStatus Select(Config.BattleEntry definition, TaskCollectionEntity tasks,
        HeroCollectionEntity heroes, IReadOnlyCollection<int> passedStages = null)
    {
        var result = Check(definition, tasks, heroes, passedStages);
        if (result != 0)
            return result;

        selectedId = definition.ID;
        selectedEventId = null;

        return BattleEntryStatus.Available;
    }

    /// <summary>Selects an actual unhandled exploration event without charging or resolving it.</summary>
    /// <param name="randomEvent">Actual detached discovery instance.</param>
    /// <param name="tasks">Actual reward receipts.</param>
    /// <param name="heroes">Actually recruited heroes.</param>
    /// <returns>Available only for an existing retryable configured random event.</returns>
    public BattleEntryStatus SelectRandom(ExploreRandomEventSave randomEvent, TaskCollectionEntity tasks,
        HeroCollectionEntity heroes)
    {
        if (randomEvent == null || randomEvent.IsExpired(System.DateTime.UtcNow.Ticks)
            || randomEvent.status != ExploreRandomEventStatus.Available
            || !Config.Excel.exploreRandomEventConfig.TryGetValue(randomEvent.defId, out var source)
            || !source.ConsumerAvailable
            || !Config.Excel.battleEntryConfig.TryGetValue(source.BattleID, out var definition)
            || definition.Mode != 1 || definition.AreaID != randomEvent.areaId)
            return BattleEntryStatus.Locked;

        var result = Check(definition, tasks, heroes);
        if (result != BattleEntryStatus.Available)
            return result;

        selectedId = definition.ID;
        selectedEventId = randomEvent.eventId;

        return BattleEntryStatus.Available;
    }

    /// <summary>Captures durable deployment or the noncommitting legacy default projection.</summary>
    /// <param name="saved">Current detached village state.</param>
    /// <param name="roster">Single authoritative ownership collection.</param>
    /// <returns>A detached ordered arrangement.</returns>
    public BattleDeploymentSave CaptureDeployment(HomeVillageSave saved, HeroCollectionEntity roster)
    {
        return BattleDeploymentEntity.Capture(saved, roster);
    }

    /// <summary>Validates and applies one original immediate membership operation.</summary>
    /// <param name="next">Aggregate transaction candidate.</param>
    /// <param name="roster">Actual owned heroes.</param>
    /// <param name="heroId">Requested owned identity.</param>
    /// <param name="deploy">Desired membership.</param>
    /// <returns>Applied only when the aggregate must commit.</returns>
    public BattleDeploymentStatus ExecuteDeployment(HomeVillageSave next, HeroCollectionEntity roster,
        int heroId, bool deploy)
    {
        return BattleDeploymentEntity.Execute(next, roster, heroId, deploy);
    }

    /// <summary>Applies one fast-deploy transaction using the single deployment policy.</summary>
    /// <param name="next">Aggregate transaction candidate.</param>
    /// <param name="roster">Actual owned heroes.</param>
    /// <returns>Applied only when the arrangement changed.</returns>
    public BattleDeploymentStatus FastDeploy(HomeVillageSave next, HeroCollectionEntity roster)
    {
        return BattleDeploymentEntity.FastDeploy(next, roster);
    }

    /// <summary>Validates an accepted frozen arrangement for the aggregate's single commit.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <param name="roster">Single actual ownership collection.</param>
    /// <param name="report">Same-attempt response accepted by the runtime.</param>
    /// <returns>Whether valid changed positions were applied.</returns>
    public bool SaveDeployment(HomeVillageSave next, HeroCollectionEntity roster, FightReport report)
    {
        return BattleDeploymentEntity.Save(next, roster, report);
    }

    /// <summary>Freezes every deployed owned member and its actual equipment attributes.</summary>
    /// <param name="village">Current authoritative village aggregate.</param>
    /// <param name="blacksmith">The existing equipment attribute provider.</param>
    /// <param name="tasks">Actual task receipts used by original failure-tip eligibility.</param>
    /// <param name="explore">Single current-area and unlocked-area owner.</param>
    /// <returns>A real deterministic battle report, or null for an invalid arrangement.</returns>
    public FightReport Gather(HomeVillageEntity village, BlacksmithEntity blacksmith,
        TaskCollectionEntity tasks, ExploreEntity explore)
    {
        if (village.HasPaidRandomAssembly())
            return null;

        var saved = village.Snapshot();
        var deployment = CaptureDeployment(saved, village.heroes);
        if (BattleDeploymentEntity.Validate(saved, village.heroes, deployment, true)
            != BattleDeploymentStatus.Unchanged)
            return null;

        var lanes = Config.Excel.fightLaneConfig.Values.Where(row => row.StageID == selectedId)
            .OrderBy(row => row.Lane).ToArray();
        if (lanes.Length != BattleDeploymentEntity.laneCount
            || lanes.Any(lane => !deployment.slots.Any(row => row.lane == lane.Lane)))
            return null;

        var party = lanes.Select(lane => deployment.slots.Where(row => row.lane == lane.Lane)
            .OrderBy(row => row.slot).Select(row => village.heroes.Find(row.ownedHeroId)).ToArray()).ToArray();
        var attributes = party.SelectMany(lane => lane)
            .Select(hero => blacksmith.CaptureAttributes(village, hero.configurationId)).ToArray();
        if (attributes.Any(row => row == null))
            return null;

        if (Config.Excel.battleEntryConfig[selectedId].Mode == 0)
        {
            blacksmith.CancelPurchases(deployment.slots.Select(slot => slot.ownedHeroId));

            var fixedReport = FightResolver.Resolve(selectedId, party, attributes);
            fixedReport.settlement = BattleSettlementEntity.Capture(selectedId, saved, tasks, explore);

            return fixedReport;
        }

        var randomEvent = village.ReadRandomEvent(selectedEventId);
        if (randomEvent == null || randomEvent.IsExpired(System.DateTime.UtcNow.Ticks)
            || randomEvent.status != ExploreRandomEventStatus.Available
            || !Config.Excel.exploreRandomEventConfig.TryGetValue(randomEvent.defId, out var source)
            || !source.ConsumerAvailable || source.BattleID != selectedId)
            return null;

        blacksmith.CancelPurchases(deployment.slots.Select(slot => slot.ownedHeroId));

        var inputs = new FightRuleSnapshot(selectedId, attributes, randomEvent,
            Config.Excel.homeSettlementConfig[saved.settlementLevel].Tax);

        var randomReport = FightResolver.Resolve(selectedId, party, inputs);
        randomReport.settlement = BattleSettlementEntity.Capture(selectedId, saved, tasks, explore);

        return randomReport;
    }

    /// <summary>Retains the existing single-member first-stage probe boundary.</summary>
    /// <param name="roster">Actual owned heroes.</param>
    /// <param name="orderedIds">One owned hero per configured lane.</param>
    /// <returns>Legacy first-stage report, or null for invalid input.</returns>
    public FightReport Gather(HeroCollectionEntity roster, int[] orderedIds)
    {
        int count = Config.Excel.fightLaneConfig.Values.Count(row => row.StageID == selectedId);
        if (count == 0 || Config.Excel.fightRuleConfig[selectedId].Version >= 3
            || orderedIds.Length != count || orderedIds.Distinct().Count() != count)
            return null;

        var party = orderedIds.Select(roster.Find).ToArray();
        if (party.Any(hero => hero == null || hero.configurationId == 0 || hero.healthPercent <= 0
            || hero.recovery == HeroRecoveryPhase.Healing || hero.recovery == HeroRecoveryPhase.Traveling))
            return null;

        return FightResolver.Resolve(selectedId, party);
    }

    /// <summary>Releases session-local selection.</summary>
    public void Clear()
    {
        selectedId = 0;
        selectedEventId = null;
    }
}
