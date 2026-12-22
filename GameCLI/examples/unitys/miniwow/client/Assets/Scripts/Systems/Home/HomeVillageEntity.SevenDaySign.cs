using System;
using System.Linq;
using Config;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Older profiles have no sign-in activity until the configured chapter gate opens.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Login dates and granted slots in the same persistence unit as the rewards.</summary>
    public SevenDaySignSave sevenDaySign { get; set; }
}

/// <summary>Owns sign-in eligibility, grants and replayable task observations.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Counts only committed day receipts for task recovery.</summary>
    public int sevenDaySignCount
    {
        get
        {
            var saved = state.sevenDaySign;

            return saved != null && saved.IsValid(Excel.sevenDaySignDayConfig) ? saved.receipts.Count : 0;
        }
    }

    /// <summary>Records the first visit of an eligible local day and returns the current slots.</summary>
    /// <param name="snapshot">Detached page state, including the final all-received state.</param>
    /// <returns>Whether the required feature is unlocked.</returns>
    public bool TryGetSevenDaySign(out SevenDaySignSnapshot snapshot)
    {
        snapshot = null;
        var settings = Excel.sevenDaySignSettingConfig[1];
        var tasks = XEntityManager.GetSingleton().QueryEntity<TaskCollectionEntity>();
        if (!tasks || !tasks.IsClaimed(Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID))
            return false;

        var today = DateTime.Today;
        var rows = Excel.sevenDaySignDayConfig.Values.OrderBy(row => row.NeedDay).ToArray();
        var saved = state.sevenDaySign;
        if (saved != null && !saved.IsValid(Excel.sevenDaySignDayConfig))
            return false;

        if (saved == null || saved.day < rows.Length && saved.lastLogin < today.Ticks / TimeSpan.TicksPerDay)
        {
            var next = Candidate(VillageWrite.Rewards | VillageWrite.Recruit);
            next.sevenDaySign ??= new SevenDaySignSave();
            if (next.sevenDaySign.Visit(today, rows.Length))
                Commit(next);
        }

        snapshot = state.sevenDaySign.Capture(rows, today);

        return true;
    }

    /// <summary>Checks popup eligibility after applying the original chapter gate.</summary>
    /// <returns>Whether today's presentation is still due.</returns>
    public bool CanShowSevenDaySign()
    {
        return TryGetSevenDaySign(out var snapshot) && !snapshot.complete
            && state.sevenDaySign.popupDay != DateTime.Now.Day;
    }

    /// <summary>Records automatic presentation without claiming any item.</summary>
    public void RecordSevenDaySignPopup()
    {
        if (!CanShowSevenDaySign())
            return;

        var next = Candidate(VillageWrite.Rewards | VillageWrite.Recruit);
        next.sevenDaySign.popupDay = DateTime.Now.Day;
        Commit(next);
    }

    /// <summary>Deposits the selected eligible slots, hero conversions and receipts together.</summary>
    /// <param name="day">Zero for all eligible days, otherwise the original required day.</param>
    /// <param name="rewards">Detached results available only after successful commit.</param>
    /// <returns>Whether this request produced a new durable grant.</returns>
    public bool TryReceiveSevenDaySign(int day, out SevenDaySignReward[] rewards)
    {
        rewards = Array.Empty<SevenDaySignReward>();
        if (!TryGetSevenDaySign(out var snapshot))
            return false;

        var batch = snapshot.SelectRewards(day);
        if (batch.Length == 0)
            return false;

        var next = Candidate(VillageWrite.Rewards | VillageWrite.Recruit);
        foreach (var reward in batch)
        {
            var row = Excel.sevenDaySignDayConfig.Values.Single(slot => slot.NeedDay == reward.needDay);
            if (row.ItemNum <= 0 || !Excel.taskRewardDisplayConfig.TryGetValue(row.ItemID, out var display)
                || row.HeroID != display.HeroID || row.AutoUse != (row.HeroID > 0))
                return false;

            if (row.AutoUse)
                RecruitEntity.ActivateSignReward(next, row);
            else
                Add(next, row.ItemID, row.ItemNum);

            reward.status = SevenDaySignStatus.Received;
            next.sevenDaySign.Record(row);
        }

        Commit(next);
        rewards = batch;
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return true;
    }
}
