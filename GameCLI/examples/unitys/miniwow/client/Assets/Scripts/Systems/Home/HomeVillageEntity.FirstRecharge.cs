using System;
using System.Collections.Generic;
using Oathx.Core;

/// <summary>Stores the per-profile day marker with the existing village.</summary>
public sealed partial class HomeVillageSave
{
    /// <summary>Local day of month of the last automatic first recharge preview, zero on older saves.</summary>
    public int firstRechargePopupDay
    { get; set; }

    /// <summary>Local test gift start date, independent of any purchase.</summary>
    public long firstGiftStartTicks { get; set; }

    /// <summary>Already granted gift days, indexed from one.</summary>
    public List<int> firstGiftDays { get; set; }
}

/// <summary>Owns the automatic popup receipt in the existing player snapshot.</summary>
public sealed partial class HomeVillageEntity
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>Reads the earliest local gift date without starting the calendar on preview.</summary>
    /// <param name="day">One-based offer tab.</param>
    /// <returns>Null for an already granted or invalid day.</returns>
    public DateTime? FirstGiftDate(int day)
    {
        if (!Config.Excel.firstRechargeConfig.ContainsKey(day) || state.firstGiftDays?.Contains(day) == true)
            return null;

        var start = state.firstGiftStartTicks == 0 ? DateTime.Today : new DateTime(state.firstGiftStartTicks);

        return start.AddDays(day - 1);
    }

    /// <summary>Commits the development gift with its day marker in the same save.</summary>
    /// <param name="day">Selected offer tab.</param>
    /// <param name="rewards">Configured items for the common reward presentation.</param>
    /// <returns>True for a new grant.</returns>
    public bool TryReceiveFirstGift(int day, out Dictionary<int, long> rewards)
    {
        rewards = null;
        var date = FirstGiftDate(day);
        var settings = Config.Excel.firstRechargeSettingConfig[1];
        if (!date.HasValue || date.Value > DateTime.Today
            || !state.receipts.Contains(Config.Excel.homeFeatureConfig[settings.FeatureID].RequiredTaskID))
            return false;

        var next = Candidate(VillageWrite.Rewards | VillageWrite.Recruit);
        var batch = new Dictionary<int, long>();
        foreach (var item in Config.Excel.firstRechargeConfig[day].Rewards)
        {
            if (item.Num <= 0 || !Config.Excel.taskRewardDisplayConfig.TryGetValue(item.Id, out var display))
                return false;

            if (display.HeroID > 0)
            {
                long pieces = RecruitEntity.ActivateFirstGift(next, display.HeroID, item.Id, item.Num);
                if (pieces > 0)
                {
                    batch.Add(Config.Excel.heroGrowthConfig[display.HeroID].ChipID, pieces);

                    continue;
                }
            }
            else
                Add(next, item.Id, item.Num);

            batch.Add(item.Id, item.Num);
        }

        if (batch.Count == 0)
            return false;

        if (next.firstGiftStartTicks == 0)
            next.firstGiftStartTicks = date.Value.Ticks;

        next.firstGiftDays ??= new List<int>();
        next.firstGiftDays.Add(day);
        Commit(next);
        rewards = batch;
        XPluginUtility.FireEvent(new HomeVillageChanged());

        return true;
    }
#endif

    /// <summary>Checks the same local calendar component as the source popup queue.</summary>
    /// <returns>Whether this profile can receive today's automatic preview.</returns>
    public bool CanShowFirstRecharge()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (state.firstGiftDays?.Count == Config.Excel.firstRechargeConfig.Count)
            return false;
#endif
        return state.firstRechargePopupDay != DateTime.Now.Day;
    }

    /// <summary>Records presentation without granting anything or touching the purchase state.</summary>
    public void RecordFirstRechargePopup()
    {
        var next = Candidate(VillageWrite.Rewards | VillageWrite.Recruit);
        next.firstRechargePopupDay = DateTime.Now.Day;
        Commit(next);
    }
}
