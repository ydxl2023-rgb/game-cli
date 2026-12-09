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
