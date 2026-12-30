using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

/// <summary>Applies original hero grants inside the existing village reward transaction.</summary>
public sealed partial class RecruitEntity
{
    /// <summary>Activation items share the lifetime of their recruitment table.</summary>
    private static readonly ConditionalWeakTable<IReadOnlyDictionary<int, Config.RecruitResult>,
        Dictionary<int, Config.RecruitResult>> activations = new ConditionalWeakTable<
            IReadOnlyDictionary<int, Config.RecruitResult>, Dictionary<int, Config.RecruitResult>>();

    /// <summary>Resolve the same activation rule for inventory and reward presentation.</summary>
    /// <param name="itemId">Original reward item.</param>
    /// <param name="result">Recruitment rule for immediate activation.</param>
    /// <returns>True only for a configured activation item.</returns>
    public static bool TryGetActivation(int itemId, out Config.RecruitResult result)
    {
        var table = Config.Excel.recruitResultConfig;
        if (!activations.TryGetValue(table, out var index))
            index = activations.GetValue(table, IndexActivations);

        return index.TryGetValue(itemId, out result);
    }

    /// <summary>Applies a configured AutoUse hero reward inside the caller's aggregate transaction.</summary>
    /// <param name="next">Detached village candidate, including other rewards in the same batch.</param>
    /// <param name="result">Existing recruitment result definition and original activation item.</param>
    /// <param name="amount">Number of activation items in this reward.</param>
    /// <param name="taskId">Task receipt committed by the caller with the complete batch.</param>
    public static void ActivateReward(HomeVillageSave next, Config.RecruitResult result, long amount, int taskId)
    {
        ActivateHero(next, result.ID, result.AutoUseItemID, amount, result.ChipID, result.DuplicateFragments,
            taskId, string.Empty);
    }

    /// <summary>Acknowledges the matching paid-call result inside the village candidate.</summary>
    /// <param name="next">Candidate committed by the village.</param>
    /// <param name="receiptId">Displayed receipt identity, including legacy empty receipts.</param>
    /// <returns>Whether the pending call matched.</returns>
    public static bool AcknowledgeCall(HomeVillageSave next, string receiptId)
    {
        if (next.recruit.pendingCall == 0 || receiptId != next.recruit.pendingCallReceipt)
            return false;

        if (next.recruit.HasPendingCallReward())
            return false;

        next.recruit.pendingCall = 0;
        next.recruit.pendingCallReceipt = string.Empty;
        next.recruit.pendingCallNewHero = false;
        next.recruit.pendingCallFragments = 0;
        next.recruit.pendingCallRuleVersion = 0;
        next.recruit.pendingCallCandidates = Array.Empty<int>();
        next.recruit.pendingCallMultiplier = 0;
        next.recruit.pendingCallLevelBefore = 0;
        next.recruit.pendingCallLevelAfter = 0;

        return true;
    }

    /// <summary>Acknowledges only the first matching durable reward without granting it again.</summary>
    /// <param name="next">Candidate committed by the village.</param>
    /// <param name="taskId">Displayed task receipt.</param>
    /// <param name="itemId">Displayed activation item.</param>
    /// <param name="callReceipt">Stable call presentation identity, or empty for a task-owned result.</param>
    /// <returns>Whether the first queued reward matched and was removed.</returns>
    public static bool AcknowledgeReward(HomeVillageSave next, int taskId, int itemId, string callReceipt = "")
    {
        var pending = next.recruit.pendingRewards.FirstOrDefault();
        if (pending == null || pending.taskId != taskId || pending.itemId != itemId
            || pending.callReceipt != callReceipt)
            return false;

        next.recruit.pendingRewards.RemoveAt(0);

        return true;
    }

    /// <summary>Receives the configured hero only once.</summary>
    /// <param name="next">Detached transaction candidate.</param>
    /// <param name="configuration">Configured local starting attributes.</param>
    /// <returns>Whether ownership was granted in the candidate.</returns>
    internal static bool RecruitInitial(HomeVillageSave next, Config.VillageSetting configuration)
    {
        if (next.heroId != 0)
            return false;

        next.heroId = configuration.HeroID;
        next.healthPercent = configuration.InitialHealthPercent;
        next.heroGold = configuration.HeroGold;

        return true;
    }

    /// <summary>Resolves sign-in activation independently of the recruitable draw pool.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <param name="row">Original item effect and day identity.</param>
    internal static void ActivateSignReward(HomeVillageSave next, Config.SevenDaySignDay row)
    {
        var hero = Config.Excel.heroGrowthConfig[row.HeroID];
        ActivateHero(next, hero.ID, row.ItemID, row.ItemNum, hero.ChipID, hero.TranslateChip,
            0, "SevenDaySign/" + row.NeedDay);
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>Shares ownership and duplicate conversion while the gift popup presents the reward.</summary>
    /// <param name="next">Detached village snapshot.</param>
    /// <param name="heroId">Configured hero.</param>
    /// <param name="itemId">Activation item.</param>
    /// <param name="amount">Granted units.</param>
    /// <returns>Number of fragments awarded for an already owned hero.</returns>
    internal static long ActivateFirstGift(HomeVillageSave next, int heroId, int itemId, long amount)
    {
        var hero = Config.Excel.heroGrowthConfig[heroId];
        next.items.TryGetValue(hero.ChipID, out long before);
        ActivateHero(next, hero.ID, itemId, amount, hero.ChipID, hero.TranslateChip, 0, string.Empty,
            queuePresentation: false);

        return next.items[hero.ChipID] - before;
    }
#endif

    /// <summary>Index only positive item IDs and preserve the unique rule requirement.</summary>
    /// <param name="table">Current recruitment results keyed by hero.</param>
    /// <returns>Activation rules keyed by reward item.</returns>
    private static Dictionary<int, Config.RecruitResult> IndexActivations(
        IReadOnlyDictionary<int, Config.RecruitResult> table)
    {
        var index = new Dictionary<int, Config.RecruitResult>();
        foreach (var rule in table.Values)
        {
            if (rule.AutoUseItemID > 0)
                index.Add(rule.AutoUseItemID, rule);
        }

        return index;
    }

    /// <summary>Commits ownership and its independent presentation in the same paid-call candidate.</summary>
    /// <param name="saved">Recruitment state in the detached village candidate.</param>
    /// <param name="heroId">Previously unowned hero selected by the call.</param>
    /// <param name="transactionId">Stable identity of this paid result.</param>
    private static void AddCallHero(RecruitSave saved, int heroId, string transactionId)
    {
        saved.heroes.Add(heroId);
        saved.pendingRewards.Add(new HeroRewardReceipt
        {
            heroId = heroId,
            newHero = true,
            callReceipt = transactionId
        });
    }

    /// <summary>Applies ownership and duplicate fragments before queuing the actual result.</summary>
    /// <param name="next">Detached village candidate.</param>
    /// <param name="heroId">Hero to activate.</param>
    /// <param name="itemId">Original automatic item.</param>
    /// <param name="amount">Units deposited together.</param>
    /// <param name="chipId">Hero-specific fragment.</param>
    /// <param name="duplicateFragments">Conversion rate per duplicate.</param>
    /// <param name="taskId">Source task or zero for an activity.</param>
    /// <param name="receipt">Stable presentation identity outside the chapter task ledger.</param>
    /// <param name="queuePresentation">Whether a separate hero page owns the reveal.</param>
    private static void ActivateHero(HomeVillageSave next, int heroId, int itemId, long amount, int chipId,
        int duplicateFragments, int taskId, string receipt, bool queuePresentation = true)
    {
        if (amount <= 0 || itemId <= 0 || chipId <= 0 || duplicateFragments <= 0
            || !Config.Excel.recruitHeroConfig.ContainsKey(heroId)
            || !Config.Excel.blacksmithHeroConfig.ContainsKey(heroId))
            throw new InvalidOperationException("Hero activation reward configuration is incomplete.");

        bool owned = next.heroId == heroId || next.recruit.heroes.Contains(heroId);
        long duplicates = amount - (owned ? 0 : 1);
        long fragments = checked(duplicates * duplicateFragments);
        next.items.TryGetValue(chipId, out long pieces);
        next.items[chipId] = checked(pieces + fragments);
        if (!owned)
            next.recruit.heroes.Add(heroId);

        if (!queuePresentation)
            return;

        next.recruit.pendingRewards.Add(new HeroRewardReceipt {
            taskId = taskId,
            callReceipt = receipt,
            itemId = itemId,
            heroId = heroId,
            newHero = !owned,
            fragments = fragments
        });
    }
}
