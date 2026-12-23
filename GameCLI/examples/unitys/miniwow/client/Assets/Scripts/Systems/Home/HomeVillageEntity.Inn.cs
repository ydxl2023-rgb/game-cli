using System;

/// <summary>Inn operations persist through the existing village save owner.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Reads actual service ownership without cloning inventory or reports.</summary>
    /// <param name="heroId">Actual owned hero.</param>
    /// <returns>Whether inn rest or its completion feedback currently owns this hero.</returns>
    public bool IsInnServing(int heroId)
    {
        return InnEntity.IsServing(state, heroId);
    }

    /// <summary>Captures only current visits for the world and UI.</summary>
    /// <returns>Detached visits without exposing mutable transaction data.</returns>
    public InnVisitSave[] CaptureInnVisits()
    {
        var visits = state.inn.visits;
        if (visits.Count == 0)
            return Array.Empty<InnVisitSave>();

        var result = new InnVisitSave[visits.Count];
        int index = 0;
        foreach (var visit in visits.Values)
            result[index++] = VillageCopy.Copy(visit);

        return result;
    }

    /// <summary>Matches a route to its exact visit without projecting the whole queue.</summary>
    /// <param name="heroId">Hero currently assigned to the route.</param>
    /// <param name="visitId">Receipt captured when movement began.</param>
    /// <param name="phase">Stage that owns the movement.</param>
    /// <returns>Whether the visit still owns this route.</returns>
    public bool MatchesInnRoute(int heroId, string visitId, InnVisitPhase phase)
    {
        return state.inn.visits.TryGetValue(heroId, out var visit)
            && visit.visitId == visitId && visit.phase == phase;
    }

    /// <summary>Reads a visit's clock without exposing the mutable service record.</summary>
    /// <param name="heroId">Actual visitor identity.</param>
    /// <param name="phase">Current visit stage.</param>
    /// <param name="startTicks">Frozen paid start time.</param>
    /// <param name="endTicks">Frozen paid deadline.</param>
    /// <returns>Whether the hero has a visit record.</returns>
    public bool TryGetInnVisitTiming(int heroId, out InnVisitPhase phase, out long startTicks, out long endTicks)
    {
        phase = InnVisitPhase.Complete;
        startTicks = 0;
        endTicks = 0;
        if (!state.inn.visits.TryGetValue(heroId, out var visit))
            return false;

        phase = visit.phase;
        startTicks = visit.startTicks;
        endTicks = visit.endTicks;

        return true;
    }

    /// <summary>Commits actual paid deadlines and online work without involving an open page.</summary>
    /// <param name="inn">Inn business rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="busyHeroes">Actual higher-priority action owners.</param>
    /// <param name="paused">Whether the world is owned by gathering or combat.</param>
    /// <param name="producedProductId">Successfully saved batch output, or zero when none was produced.</param>
    /// <returns>Whether a real state transition committed.</returns>
    public bool AdvanceInn(InnEntity inn, TaskCollectionEntity tasks, int[] busyHeroes, bool paused,
        out int producedProductId)
    {
        producedProductId = 0;
        var next = Candidate(VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily);
        if (!inn.Advance(next, this, tasks, DateTime.UtcNow.Ticks, busyHeroes, paused, out int productId))
            return false;

        Commit(next);
        producedProductId = productId;

        return true;
    }

    /// <summary>Commits only the current route's real inn arrival.</summary>
    /// <param name="inn">Inn rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="arrival">World movement identity.</param>
    /// <returns>Whether the route advanced or a meal was atomically paid.</returns>
    public bool ArriveInn(InnEntity inn, TaskCollectionEntity tasks, InnHeroArrived arrival)
    {
        var next = Candidate(VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily);
        if (!inn.Arrive(next, this, tasks, arrival, DateTime.UtcNow.Ticks))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Changes the persistent production switch through the same save owner.</summary>
    /// <param name="inn">Inn rule owner.</param>
    /// <param name="enabled">Desired production switch.</param>
    /// <param name="tasks">Current building feature prerequisites.</param>
    /// <returns>Whether the switch changed.</returns>
    public bool SetInnAutomatic(InnEntity inn, bool enabled, TaskCollectionEntity tasks)
    {
        if (buildings.Level(inn.buildingId) <= 0 || !buildings.IsAvailable(inn.buildingId, tasks))
            return false;

        var next = Candidate(VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily);
        if (!inn.SetAutomatic(next, enabled))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Discards only uncommitted online work at attachment boundaries.</summary>
    /// <returns>Whether a previous work deadline was cleared.</returns>
    public bool ResetInnOnlineWork()
    {
        if (state.inn.workId == null)
            return false;

        var next = Candidate(VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily);
        next.inn.workId = null;
        next.inn.workProductId = 0;
        next.inn.workEndTicks = 0;

        Commit(next);

        return true;
    }

    /// <summary>Transfers frozen service income once after its original world presentation.</summary>
    /// <param name="receiptId">Exact completed collection identity.</param>
    /// <param name="amount">Amount frozen before the income flight.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <returns>Whether the nonempty collection committed for the first time.</returns>
    public bool ReceiveInnIncome(string receiptId, long amount, TaskCollectionEntity tasks)
    {
        if (string.IsNullOrEmpty(receiptId) || state.inn.collectionReceipts.ContainsKey(receiptId)
            || amount <= 0 || amount > state.innRevenue || buildings.Level(60017) <= 0
            || !buildings.IsAvailable(60017, tasks))
            return false;

        var next = Candidate(VillageWrite.Inn | VillageWrite.Building | VillageWrite.Dispatch | VillageWrite.Daily);
        next.innRevenue -= amount;
        next.inn.collectionReceipts.Add(receiptId, amount);
        next.ObserveDaily(Config.ETaskConditionType.ReceiveBuildingGold, 60017);
        Add(next, configuration.GoldID, amount);
        Commit(next);

        return true;
    }
}
