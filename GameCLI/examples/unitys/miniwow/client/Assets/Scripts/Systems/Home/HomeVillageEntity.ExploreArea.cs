using System;

/// <summary>Commits exploration-owned region state through the existing village transaction.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Initializes the approved save calendar and commits only newly met original unlocks.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <returns>Whether a migration or unlock changed the saved aggregate.</returns>
    public bool InitializeExploreAreas(ExploreEntity explore)
    {
        long now = DateTime.UtcNow.Ticks;
        if (!explore.NeedsAreaUpdate(state, now))
            return false;

        var next = Candidate(VillageWrite.Regions | VillageWrite.Dispatch);
        if (!explore.InitializeAreas(next, now))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Records a viewed region only after the actual current map initialized successfully.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="areaId">Original region whose resources actually became ready.</param>
    /// <returns>Whether a new viewed receipt was committed.</returns>
    public bool MarkExploreAreaViewed(ExploreEntity explore, int areaId)
    {
        var next = Candidate(VillageWrite.Regions | VillageWrite.Dispatch);
        if (!explore.MarkAreaViewed(next, areaId))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Focuses the unlocked region for the guide without manufacturing a player selection.</summary>
    /// <param name="explore">Owner of the saved unlocked set.</param>
    /// <param name="areaId">Original guide destination. Locked regions leave the current area unchanged.</param>
    public void FocusExploreArea(ExploreEntity explore, int areaId)
    {
        if (!explore.IsAreaUnlocked(state, areaId) || explore.ReadCurrentArea(state) == areaId
            || !Config.Excel.exploreAreaConfig.ContainsKey(areaId))
            return;

        var next = Candidate(VillageWrite.Regions | VillageWrite.Dispatch);
        next.explore.currentAreaId = areaId;
        Commit(next);
    }

    /// <summary>Confirms a real region selection and recalls old world actors before a new departure.</summary>
    /// <param name="explore">Existing exploration rule owner.</param>
    /// <param name="areaId">Actually selected original region.</param>
    /// <param name="now">Current UTC instant for prerequisite checks.</param>
    /// <returns>The accepted, repeated or rejected selection status.</returns>
    public ExploreAreaSelectStatus SelectExploreArea(ExploreEntity explore, int areaId, long now)
    {
        var next = Candidate(VillageWrite.Regions | VillageWrite.Dispatch);
        var status = explore.TrySelectArea(next, areaId, now);
        if (status != ExploreAreaSelectStatus.Applied)
            return status;

        if (next.explore.dispatches != null)
            foreach (var dispatch in next.explore.dispatches.Values)
                explore.RecallForPurchase(next, dispatch.heroId);

        Commit(next);

        return status;
    }
}
