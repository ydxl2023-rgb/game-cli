using System;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Core;
using Oathx.Entity;

/// <summary>Focused rule boundary observations without injected persistent economy.</summary>
public static class HomeStructureRuleReview
{
    /// <summary>Repeats an already accepted real task receipt and compares the complete live aggregate.</summary>
    public static string RepeatActivation()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        XPluginUtility.FireEvent(new TaskClaimRequested { taskId = 60753 });
        string after = JsonConvert.SerializeObject(home.village.Snapshot());
        return JsonConvert.SerializeObject(new { unchanged = before == after });
    }

    /// <summary>Exercises the moved duplicate-conversion rule only on an actual detached village snapshot.</summary>
    public static string DetachedDuplicate()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        string before = JsonConvert.SerializeObject(home.village.Snapshot());
        var next = home.village.Snapshot();
        var config = Config.Excel.recruitResultConfig[138];
        next.items.TryGetValue(config.ChipID, out long pieces);
        int count = next.recruit.heroes.Count;
        RecruitEntity.ActivateReward(next, config, 1, 60753);
        var result = next.recruit.pendingRewards.Last();
        return JsonConvert.SerializeObject(new { detachedOnly = true,
            liveUnchanged = before == JsonConvert.SerializeObject(home.village.Snapshot()),
            sameHeroCount = count == next.recruit.heroes.Count, result.newHero, result.fragments,
            actualDelta = next.items[config.ChipID] - pieces, expectedDelta = config.DuplicateFragments });
    }

    /// <summary>Repeats a real collected tax receipt through the migrated aggregate adapter.</summary>
    public static string RepeatTaxReceipt()
    {
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var before = home.village.Snapshot();
        var receipt = before.tax.collectionReceipts.First();
        bool accepted = home.village.ReceiveTax(receipt.Key, receipt.Value);
        return JsonConvert.SerializeObject(new { accepted,
            unchanged = JsonConvert.SerializeObject(before) == JsonConvert.SerializeObject(home.village.Snapshot()) });
    }
}
