using System;
using System.Linq;
using Config;

/// <summary>Publishes ownership, fragment costs and progression through the village transaction.</summary>
public sealed partial class HomeVillageEntity
{
    /// <summary>Activates a missing owner with dedicated fragments only.</summary>
    /// <param name="heroId">Requested hero identity.</param>
    /// <returns>Whether a new owner was committed.</returns>
    public bool ComposeHero(int heroId)
    {
        return CommitHero(heroId, 0, false);
    }

    /// <summary>Confirms the displayed current-star cost against the latest inventory.</summary>
    /// <param name="heroId">Requested owner identity.</param>
    /// <param name="expectedStar">Star displayed before confirmation.</param>
    /// <param name="useGeneral">Explicit permission to cover a shortfall.</param>
    /// <returns>Whether exactly one star was committed.</returns>
    public bool UpgradeHero(int heroId, int expectedStar, bool useGeneral)
    {
        return expectedStar > 0 && CommitHero(heroId, expectedStar, useGeneral);
    }

    /// <summary>Reads activation-relative recruitment and current deployed growth from committed state.</summary>
    /// <param name="task">Active task configuration.</param>
    /// <returns>Absolute progress for this activation.</returns>
    internal long HeroProgressFor(Config.Task task)
    {
        if (task.TaskConditionType == ETaskConditionType.HeroRecruitmentCount)
            return state.taskCalls.TryGetValue(task.ID, out long count) ? count : 0;

        if (task.TaskConditionType == ETaskConditionType.TotalHeroRecruitmentCount)
            return state.recruit.regularCount;

        var roster = BattleDeploymentEntity.Capture(state, heroes);

        return roster.slots.Sum(slot => HeroEntity.ReadStar(state, slot.ownedHeroId)
            - Excel.heroGrowthConfig[slot.ownedHeroId].InitStar);
    }

    /// <summary>Validates the full transition before modifying a detached candidate.</summary>
    /// <param name="heroId">Stable owner identity.</param>
    /// <param name="previous">Zero for composition or the expected owned star.</param>
    /// <param name="useGeneral">Whether to spend the matching general fragment after dedicated stock.</param>
    /// <returns>Whether the single durable transition succeeded.</returns>
    private bool CommitHero(int heroId, int previous, bool useGeneral)
    {
        string key = heroId + ":" + previous;
        if (!Excel.heroGrowthConfig.TryGetValue(heroId, out var hero) || state.heroReceipts.ContainsKey(key)
            || heroes.Contains(heroId) != (previous > 0) || previous >= hero.MaxStar
            || previous > 0 && HeroEntity.ReadStar(state, heroId) != previous)
            return false;

        int target = previous == 0 ? hero.InitStar : previous + 1;
        if (!Excel.heroStarConfig.ContainsKey(hero.StarGroup * 1000 + target)
            || !Excel.heroSkillMapConfig.TryGetValue(heroId * 1000 + target, out var map)
            || map.Skills.Count == 0 || map.Skills.Any(id => !Excel.heroAbilityConfig.ContainsKey(id)))
            return false;

        int cost = hero.UnlockChip;
        if (previous > 0)
        {
            if (!Excel.heroStarConfig.TryGetValue(hero.StarGroup * 1000 + previous, out var row))
                return false;

            cost = row.CostValue;
        }

        state.items.TryGetValue(hero.ChipID, out long pieces);
        state.items.TryGetValue(hero.GeneralFragment, out long available);
        if (cost <= 0 || pieces < 0)
            return false;

        int dedicated = (int)Math.Min(pieces, cost);
        int remainder = cost - dedicated;
        if (remainder > 0 && (!useGeneral || available < remainder || hero.GeneralFragment == hero.ChipID))
            return false;

        var next = Candidate(VillageWrite.Growth | VillageWrite.Recruit | VillageWrite.Trial);
        if (dedicated > 0)
            next.items[hero.ChipID] = pieces - dedicated;
        if (remainder > 0)
            next.items[hero.GeneralFragment] = available - remainder;

        if (previous == 0)
            next.recruit.heroes.Add(heroId);
        else
        {
            next.growth[heroId].star = target;
            next.ObserveGrowthTrial(ETaskConditionType.HeroBreakthrougCount);
        }

        var receipt = new HeroReceipt {
            star = target,
            dedicated = dedicated,
            general = remainder
        };

        next.heroReceipts.Add(key, receipt);
        Commit(next);

        return true;
    }
}
