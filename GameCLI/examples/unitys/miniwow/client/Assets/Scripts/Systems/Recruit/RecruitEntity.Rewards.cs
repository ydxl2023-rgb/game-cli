using System;
using System.Linq;

/// <summary>Applies original hero grants inside the existing village reward transaction.</summary>
public sealed partial class RecruitEntity
{
    /// <summary>Applies a configured AutoUse hero reward inside the caller's aggregate transaction.</summary>
    /// <param name="next">Detached village candidate, including other rewards in the same batch.</param>
    /// <param name="result">Existing recruitment result definition and original activation item.</param>
    /// <param name="amount">Number of activation items in this reward.</param>
    /// <param name="taskId">Task receipt committed by the caller with the complete batch.</param>
    public static void ActivateReward(HomeVillageSave next, Config.RecruitResult result, long amount, int taskId)
    {
        if (amount <= 0 || result.AutoUseItemID <= 0 || result.ChipID <= 0 || result.DuplicateFragments <= 0
            || !Config.Excel.recruitHeroConfig.ContainsKey(result.ID)
            || !Config.Excel.blacksmithHeroConfig.ContainsKey(result.ID))
            throw new InvalidOperationException("Hero activation reward configuration is incomplete.");

        bool owned = next.heroId == result.ID || next.recruit.heroes.Contains(result.ID);
        long duplicates = amount - (owned ? 0 : 1);
        long fragments = checked(duplicates * result.DuplicateFragments);
        next.items.TryGetValue(result.ChipID, out long pieces);
        next.items[result.ChipID] = checked(pieces + fragments);
        if (!owned)
            next.recruit.heroes.Add(result.ID);

        next.recruit.pendingRewards.Add(new HeroRewardReceipt {
            taskId = taskId,
            itemId = result.AutoUseItemID,
            heroId = result.ID,
            newHero = !owned,
            fragments = fragments
        });
    }

    /// <summary>Acknowledges the matching paid-call result inside the village candidate.</summary>
    /// <param name="next">Candidate committed by the village.</param>
    /// <param name="receiptId">Displayed receipt identity, including legacy empty receipts.</param>
    /// <returns>Whether the pending call matched.</returns>
    public static bool AcknowledgeCall(HomeVillageSave next, string receiptId)
    {
        if (next.recruit.pendingCall == 0 || receiptId != next.recruit.pendingCallReceipt)
            return false;

        if (next.recruit.pendingCallRuleVersion >= 3 && next.recruit.pendingCallNewHero
            && next.recruit.pendingRewards.Any(result => result.callReceipt == receiptId))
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

}
