using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Excel = Config.Excel;

/// <summary>Calendar arithmetic on detached objects only. No clock overrides, profile writes or reward issuance.</summary>
internal static partial class RelicStorageChecks
{
    internal static void Boundaries(string root, string evidence)
    {
        Bind(root);
        var captured = JsonConvert.DeserializeObject<Dictionary<string,string>>(File.ReadAllText(evidence));
        var sample = JsonConvert.DeserializeObject<HomeVillageSave>(captured["home.homeentity.village"]);
        var serverDay = typeof(ExploreEntity).GetMethod("CalculateServerDay", flags);
        int Day(long ticks) => (int)serverDay.Invoke(null, new object[]{sample,ticks});
        foreach(int gate in new[]{Excel.relicSettingConfig[1024].RequiredDay, Excel.relicPoolConfig[2].RequiredDay})
        {
            long boundary = sample.explore.createdDayTicks + (gate-1)*TimeSpan.TicksPerDay;
            Check(Day(boundary-1)==gate-1 && Day(boundary)==gate, "server day threshold " + gate);
        }
        var daily = new HomeVillageSave();
        var issue = typeof(HomeVillageSave).GetMethod("IssueDaily",instance);
        long first = HomeVillageSave.dailyDay;
        void Issue(long day) => issue.Invoke(daily,new object[]{day});
        bool InPool() => daily.daily.Rows().Any(r=>r.configuration.ID==80010);
        Issue(first);
        Check(!InPool(), "80010 absent from creation-day pool");
        Issue(first+1);
        Check(InPool() && daily.daily.tasks.Count==0, "80010 enters on role day two");
        var period = daily.daily;
        Issue(first+1);
        Check(ReferenceEquals(period,daily.daily), "no second issuance within day");
        Issue(first+2);
        Check(!ReferenceEquals(period,daily.daily) && InPool() && daily.daily.progress.Count==0,
            "next period resets daily pool without mutating captured profile");
        int duration=Excel.growthTrialSettingConfig[5].DurationDays;
        var trial = new GrowthTrialSave { period=sample.growthTrial.period };
        Check(!trial.IsOpen(trial.period-1,duration) && trial.IsOpen(trial.period,duration)
            && trial.IsOpen(trial.period+duration-1,duration) && !trial.IsOpen(trial.period+duration,duration),
            "trial open interval from configured duration " + duration);
    }
}

internal static class BoundaryRunner
{
    private static void Main(string[] args)
    {
        RelicStorageChecks.Boundaries(args[0],args[1]);
    }
}
