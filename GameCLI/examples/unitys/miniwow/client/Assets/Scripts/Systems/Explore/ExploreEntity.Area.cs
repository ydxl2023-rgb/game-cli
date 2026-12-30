using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Result of selecting an original exploration area.</summary>
public enum ExploreAreaSelectStatus
{
    /// <summary>The unlocked destination became the current area.</summary>
    Applied,
    /// <summary>The selected destination was already current.</summary>
    AlreadySelected,
    /// <summary>A configured boss or calendar prerequisite is unmet.</summary>
    Locked,
    /// <summary>The requested destination is not configured.</summary>
    Unavailable
}

/// <summary>Detached state of one original area, independent of its current selection.</summary>
public sealed class ExploreAreaSnapshot
{
    /// <summary>Original area identity.</summary>
    public int configId
    { get; set; }

    /// <summary>Original continent group identity.</summary>
    public int stageId
    { get; set; }

    /// <summary>Whether the original stage visibility rule exposes this area.</summary>
    public bool visible
    { get; set; }

    /// <summary>Whether the authoritative exploration unlock set contains this area.</summary>
    public bool unlocked
    { get; set; }

    /// <summary>Whether this area is the current departure destination.</summary>
    public bool current
    { get; set; }

    /// <summary>Whether every original fixed boss in this area has a real clear receipt.</summary>
    public bool passed
    { get; set; }

    /// <summary>Whether this area has actually been visited.</summary>
    public bool viewed
    { get; set; }

    /// <summary>Current original area-level row identity.</summary>
    public int levelId
    { get; set; }

    /// <summary>Current area-local manual level.</summary>
    public int level
    { get; set; }

    /// <summary>First unmet original fixed-boss prerequisite, or zero.</summary>
    public int requiredBattleId
    { get; set; }

    /// <summary>Localized original description of the same unmet fixed-boss prerequisite, or zero.</summary>
    public int requiredBattleTextId
    { get; set; }

    /// <summary>Original calendar day needed by this destination.</summary>
    public int requiredServerDay
    { get; set; }

    /// <summary>UTC deadline of the configured local calendar gate, independent of boss clears.</summary>
    public long unlockTicks
    { get; set; }

    /// <summary>Read-only exported original area definition.</summary>
    public Config.ExploreArea definition
    { get; set; }
}

/// <summary>Detached original stage visibility and selection state.</summary>
public sealed class ExploreStageSnapshot
{
    /// <summary>Original stage identity.</summary>
    public int configId
    { get; set; }

    /// <summary>Whether at least one area in this stage is unlocked.</summary>
    public bool unlocked
    { get; set; }

    /// <summary>Whether this stage is unlocked, current, or the next original preview stage.</summary>
    public bool visible
    { get; set; }

    /// <summary>Whether the current area belongs to this stage.</summary>
    public bool current
    { get; set; }

    /// <summary>Read-only original stage definition.</summary>
    public Config.ExploreStage definition
    { get; set; }
}

/// <summary>Owns original region unlocks, the confirmed local calendar and area selection rules.</summary>
public sealed partial class ExploreEntity
{
    /// <summary>Checks for missing migration state or a newly met gate without cloning the aggregate.</summary>
    /// <param name="saved">Current committed aggregate.</param>
    /// <param name="now">Actual UTC ticks for the approved local day boundary.</param>
    /// <returns>Whether initialization or a new unlock needs an aggregate transaction.</returns>
    public bool NeedsAreaUpdate(HomeVillageSave saved, long now)
    {
        var areas = saved.explore;
        if (areas.createdDayTicks == 0 || areas.currentAreaId == 0
            || areas.unlockedAreas == null || areas.viewedAreas == null)
            return true;

        int day = ReadServerDay(saved, now);

        return Config.Excel.exploreAreaConfig.Values.Any(area => !areas.unlockedAreas.Contains(area.ID)
            && day >= area.RequiredServerDay && area.RequiredBossIDs.All(saved.passedStages.Contains));
    }

    /// <summary>Initializes only missing region state without changing existing progression or receipts.</summary>
    /// <param name="next">Detached aggregate transaction.</param>
    /// <param name="now">Current UTC ticks used only for a missing calendar origin.</param>
    /// <returns>Whether initialization or a newly met area prerequisite changed this transaction.</returns>
    public bool InitializeAreas(HomeVillageSave next, long now)
    {
        bool changed = false;
        if (next.explore.createdDayTicks == 0)
        {
            next.explore.createdDayTicks = AreaDayStart(now);
            changed = true;
        }
        if (next.explore.unlockedAreas == null)
        {
            next.explore.unlockedAreas = new HashSet<int>();
            changed = true;
        }
        if (next.explore.currentAreaId == 0)
        {
            next.explore.currentAreaId = Config.Excel.exploreAreaConfig.Keys.Min();
            changed = true;
        }
        if (next.explore.viewedAreas == null)
        {
            next.explore.viewedAreas = new HashSet<int>();
            changed = true;
        }

        return RefreshAreaUnlocks(next, now) || changed;
    }

    /// <summary>Extends the single unlocked-area set after actual clears or a local day boundary.</summary>
    /// <param name="next">Detached aggregate with an initialized calendar and unlock collection.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>Whether at least one original area became unlocked.</returns>
    public bool RefreshAreaUnlocks(HomeVillageSave next, long now)
    {
        int day = ReadServerDay(next, now);
        bool changed = false;
        foreach (var area in Config.Excel.exploreAreaConfig.Values)
        {
            if (day >= area.RequiredServerDay && area.RequiredBossIDs.All(next.passedStages.Contains))
                changed |= next.explore.unlockedAreas.Add(area.ID);
        }

        return changed;
    }

    /// <summary>Reads the current destination without treating it as an unlock receipt.</summary>
    /// <param name="saved">Committed or detached aggregate.</param>
    /// <returns>Selected original area, with the original first area only for unmigrated saves.</returns>
    public int ReadCurrentArea(HomeVillageSave saved)
    {
        return saved.explore.currentAreaId == 0 ? Config.Excel.exploreAreaConfig.Keys.Min()
            : saved.explore.currentAreaId;
    }

    /// <summary>Reads the confirmed creation day using the existing supply time-zone configuration.</summary>
    /// <param name="saved">Aggregate with an optional legacy calendar origin.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>One on creation or migration day, increasing at each Beijing midnight.</returns>
    public int ReadServerDay(HomeVillageSave saved, long now)
    {
        return CalculateServerDay(saved, now);
    }

    /// <summary>Reads a real area unlock without relying on the selected destination.</summary>
    /// <param name="saved">Committed or detached aggregate.</param>
    /// <param name="areaId">Original area identity.</param>
    /// <returns>Whether the unique exploration-owned collection contains this area.</returns>
    public bool IsAreaUnlocked(HomeVillageSave saved, int areaId)
    {
        return saved.explore.unlockedAreas != null && saved.explore.unlockedAreas.Contains(areaId);
    }

    /// <summary>Records a viewed area only after its actual map initialization succeeded.</summary>
    /// <param name="next">Detached aggregate transaction.</param>
    /// <param name="areaId">The successfully initialized current map identity.</param>
    /// <returns>Whether the actual view produced a new receipt.</returns>
    public bool MarkAreaViewed(HomeVillageSave next, int areaId)
    {
        if (ReadCurrentArea(next) != areaId || !IsAreaUnlocked(next, areaId))
            return false;
        if (next.explore.viewedAreas == null)
            next.explore.viewedAreas = new HashSet<int>();

        return next.explore.viewedAreas.Add(areaId);
    }

    /// <summary>Projects all original stage groups, including the next locked preview.</summary>
    /// <param name="saved">Committed or detached aggregate.</param>
    /// <returns>Detached stage records ordered by original identity.</returns>
    public ExploreStageSnapshot[] ReadStages(HomeVillageSave saved)
    {
        int currentArea = ReadCurrentArea(saved);
        int currentStage = Config.Excel.exploreAreaConfig[currentArea].StageID;
        var unlocked = Config.Excel.exploreStageConfig.Values
            .Where(stage => stage.AreaIDs.Any(areaId => IsAreaUnlocked(saved, areaId)))
            .Select(stage => stage.ID).ToArray();
        int highest = Math.Max(currentStage, unlocked.Length == 0 ? currentStage : unlocked.Max());

        return Config.Excel.exploreStageConfig.Values.OrderBy(stage => stage.ID).Select(stage =>
            new ExploreStageSnapshot
            {
                configId = stage.ID,
                unlocked = unlocked.Contains(stage.ID),
                visible = stage.ID == currentStage || unlocked.Contains(stage.ID) || stage.ID == highest + 1,
                current = stage.ID == currentStage,
                definition = stage
            }).ToArray();
    }

    /// <summary>Projects original area states and unmet gates without creating progression or rewards.</summary>
    /// <param name="saved">Committed or detached aggregate.</param>
    /// <param name="now">Current UTC ticks for the visible calendar countdown.</param>
    /// <returns>Detached original area records ordered by identity.</returns>
    public ExploreAreaSnapshot[] ReadAreas(HomeVillageSave saved, long now)
    {
        var visibleStages = ReadStages(saved).Where(stage => stage.visible).Select(stage => stage.configId).ToArray();
        int currentArea = ReadCurrentArea(saved);
        long dayStart = saved.explore.createdDayTicks == 0 ? AreaDayStart(now) : saved.explore.createdDayTicks;

        return Config.Excel.exploreAreaConfig.Values.OrderBy(area => area.ID).Select(area =>
        {
            var currentLevel = ReadLevel(saved, area.ID);
            int requiredBattleIndex = area.RequiredBossIDs.FindIndex(boss => !saved.passedStages.Contains(boss));

            return new ExploreAreaSnapshot
            {
                configId = area.ID,
                stageId = area.StageID,
                visible = visibleStages.Contains(area.StageID),
                unlocked = IsAreaUnlocked(saved, area.ID),
                current = area.ID == currentArea,
                passed = area.BossIDs.Count > 0 && area.BossIDs.All(saved.passedStages.Contains),
                viewed = saved.explore.viewedAreas != null && saved.explore.viewedAreas.Contains(area.ID),
                levelId = currentLevel == null ? 0 : currentLevel.ID,
                level = currentLevel == null ? 0 : currentLevel.Level,
                requiredBattleId = requiredBattleIndex < 0 ? 0 : area.RequiredBossIDs[requiredBattleIndex],
                requiredBattleTextId = requiredBattleIndex < 0 ? 0 : area.RequiredBossTextIDs[requiredBattleIndex],
                requiredServerDay = area.RequiredServerDay,
                unlockTicks = dayStart + Math.Max(0, area.RequiredServerDay - 1) * TimeSpan.TicksPerDay,
                definition = area
            };
        }).ToArray();
    }

    /// <summary>Accepts a selected unlocked destination while leaving existing event ownership unchanged.</summary>
    /// <param name="next">Detached aggregate; the owner commits only an applied result.</param>
    /// <param name="areaId">Original selected destination.</param>
    /// <param name="now">Current UTC ticks used to recheck a newly reached calendar boundary.</param>
    /// <returns>Applied, repeated selection, unmet prerequisite or an unknown area.</returns>
    public ExploreAreaSelectStatus TrySelectArea(HomeVillageSave next, int areaId, long now)
    {
        if (!Config.Excel.exploreAreaConfig.ContainsKey(areaId))
            return ExploreAreaSelectStatus.Unavailable;

        InitializeAreas(next, now);
        if (!IsAreaUnlocked(next, areaId))
            return ExploreAreaSelectStatus.Locked;
        if (ReadCurrentArea(next) == areaId)
            return ExploreAreaSelectStatus.AlreadySelected;

        next.explore.currentAreaId = areaId;
        if (next.explore.areaSelections == null)
            next.explore.areaSelections = new Dictionary<int, long>();

        next.explore.areaSelections.TryGetValue(areaId, out long selections);
        next.explore.areaSelections[areaId] = checked(selections + 1);

        return ExploreAreaSelectStatus.Applied;
    }

    /// <summary>Shares the same calendar with projections that run before entity activation.</summary>
    /// <param name="saved">Committed, preview or transaction state.</param>
    /// <param name="now">Current UTC ticks.</param>
    /// <returns>One-based day at the configured daily boundary.</returns>
    internal static int CalculateServerDay(HomeVillageSave saved, long now)
    {
        if (saved.explore.createdDayTicks == 0)
            return 1;

        return (int)Math.Max(1, 1 + (AreaDayStart(now) - saved.explore.createdDayTicks) / TimeSpan.TicksPerDay);
    }

    /// <summary>Converts an actual UTC instant to the configured local midnight expressed in UTC ticks.</summary>
    /// <param name="now">Actual UTC ticks.</param>
    /// <returns>The UTC instant corresponding to the current Beijing calendar midnight.</returns>
    private static long AreaDayStart(long now)
    {
        int offset = Config.Excel.exploreHornSettingConfig[1].ResetUtcOffsetHours;

        return new DateTime(now, DateTimeKind.Utc).AddHours(offset).Date.AddHours(-offset).Ticks;
    }
}
