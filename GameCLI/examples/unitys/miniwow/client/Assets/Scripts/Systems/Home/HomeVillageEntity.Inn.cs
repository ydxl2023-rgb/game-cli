using System;
using System.Linq;
using Newtonsoft.Json;

/// <summary>Inn operations reuse the existing atomic village transaction boundary.</summary>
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
        return JsonConvert.DeserializeObject<InnVisitSave[]>(JsonConvert.SerializeObject(state.inn.visits.Values));
    }

    /// <summary>Commits actual paid deadlines and online work without involving an open page.</summary>
    /// <param name="inn">Inn business rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="busyHeroes">Actual higher-priority action owners.</param>
    /// <param name="paused">Whether the world is owned by gathering or combat.</param>
    /// <returns>Whether a real state transition committed.</returns>
    public bool AdvanceInn(InnEntity inn, TaskCollectionEntity tasks, int[] busyHeroes, bool paused)
    {
        var next = Snapshot();
        if (!inn.Advance(next, this, tasks, DateTime.UtcNow.Ticks, busyHeroes, paused))
            return false;

        Commit(next);

        return true;
    }

    /// <summary>Commits only the current route's real inn arrival.</summary>
    /// <param name="inn">Inn rule owner.</param>
    /// <param name="tasks">Feature prerequisites.</param>
    /// <param name="arrival">World movement identity.</param>
    /// <returns>Whether the route advanced or a meal was atomically paid.</returns>
    public bool ArriveInn(InnEntity inn, TaskCollectionEntity tasks, InnHeroArrived arrival)
    {
        var next = Snapshot();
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

        var next = Snapshot();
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

        var next = Snapshot();
        next.inn.workId = null;
        next.inn.workProductId = 0;
        next.inn.workEndTicks = 0;

        Commit(next);

        return true;
    }

    /// <summary>Releases an unpaid visit without cancelling paid recovery.</summary>
    /// <param name="inn">Inn rule owner.</param>
    /// <param name="heroId">Actual visitor.</param>
    /// <returns>Whether unpaid ownership changed.</returns>
    public bool CancelInn(InnEntity inn, int heroId)
    {
        var next = Snapshot();
        if (!inn.Cancel(next, heroId))
            return false;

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

        var next = Snapshot();
        next.innRevenue -= amount;
        next.inn.collectionReceipts.Add(receiptId, amount);
        Add(next, configuration.GoldID, amount);
        Commit(next);

        return true;
    }
}
