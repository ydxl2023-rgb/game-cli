/// <summary>Exploration growth uses the village's existing atomic inventory and save transaction.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Advances original horn supply only when its persisted deadline or daily boundary changes.</summary>
    /// <param name="explore">Existing exploration rules owner.</param>
    /// <returns>Whether the aggregate committed a supply change.</returns>
    public bool AdvanceExploreHorn(ExploreEntity explore)
    {
        long now = System.DateTime.UtcNow.Ticks;
        if (!explore.NeedsHornUpdate(state, now))
            return false;

        var next = Candidate(VillageWrite.Regions | VillageWrite.Horn);
        if (!explore.AdvanceHorn(next, now))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits one original-priced horn purchase with its permanent request receipt.</summary>
    /// <param name="explore">Existing exploration rules owner.</param>
    /// <param name="purchaseId">Identity retained by the real displayed buy button.</param>
    /// <returns>Actual purchase result without a second reward grant.</returns>
    public ExploreHornStatus BuyExploreHorn(ExploreEntity explore, string purchaseId)
    {
        var next = Candidate(VillageWrite.Regions | VillageWrite.Horn);
        var status = explore.BuyHorn(next, purchaseId, System.DateTime.UtcNow.Ticks);
        if (status == ExploreHornStatus.Applied)
            Commit(next);

        return status;
    }

    /// <summary>Commits one explicit manual level transition with its exact cost and actual reward.</summary>
    /// <param name="explore">Existing exploration rules owner.</param>
    /// <param name="areaId">Original exploration area.</param>
    /// <param name="expectedCurrentId">Current row captured by the player's upgrade button.</param>
    /// <returns>The accepted or rejected original transition.</returns>
    public ExploreUpgradeStatus UpgradeExploreLevel(ExploreEntity explore, int areaId, int expectedCurrentId)
    {
        var next = Candidate(VillageWrite.Regions | VillageWrite.Horn);
        var status = explore.UpgradeLevel(next, areaId, expectedCurrentId);
        if (status == ExploreUpgradeStatus.Applied)
            Commit(next);

        return status;
    }
}
