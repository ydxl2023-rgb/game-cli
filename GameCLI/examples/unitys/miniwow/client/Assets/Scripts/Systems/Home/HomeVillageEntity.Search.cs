/// <summary>Atomic inventory, schedule and random discovery transactions in the existing village aggregate.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Reads the actual search resource.</summary>
    /// <returns>Current owned search tickets.</returns>
    public long SearchBalance()
    {
        return Count(Config.Excel.exploreSearchConfig[1].TicketID);
    }

    /// <summary>Reads the real schedule without advancing the clock from a page.</summary>
    /// <returns>Next UTC deadline or zero before unlock.</returns>
    public long SearchDeadline()
    {
        var settings = Config.Excel.exploreSearchConfig[1];
        if (!HasTaskReceipt(Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID))
            return 0;

        return state.explore.search?.nextRefreshTicks ?? 0;
    }

    /// <summary>Commits due schedule changes and unpaid expiries together.</summary>
    /// <param name="explore">Original exploration rules owner.</param>
    /// <param name="now">UTC ticks of the session clock.</param>
    /// <returns>Whether the archive changed.</returns>
    public bool AdvanceRandomEvents(ExploreEntity explore, long now)
    {
        if (!explore.NeedsEventUpdate(state, now))
            return false;

        var next = Candidate(VillageWrite.Events | VillageWrite.Search);
        explore.AdvanceEvents(next, now);

        Commit(next);

        return true;
    }

    /// <summary>Commits an accepted paid batch exactly once.</summary>
    /// <param name="explore">Original exploration rules owner.</param>
    /// <param name="areaId">Actual displayed region.</param>
    /// <param name="requestId">Unique button intention.</param>
    /// <returns>Business result without granting a second batch for a repeated intention.</returns>
    public ExploreSearchStatus SearchRandomEvents(ExploreEntity explore, int areaId, string requestId)
    {
        var next = Candidate(VillageWrite.Events | VillageWrite.Search);
        var result = explore.SearchEvents(next, areaId, requestId, System.DateTime.UtcNow.Ticks);
        if (result == ExploreSearchStatus.Applied)
            Commit(next);

        return result;
    }
}
