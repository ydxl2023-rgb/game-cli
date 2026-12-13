using Config;

/// <summary>Reads separately authored resource readiness without granting ownership or gameplay eligibility.</summary>
public static class HeroResources
{
    /// <summary>Checks the exact configured battle identity and its reviewed native resource closure.</summary>
    /// <param name="heroId">Actual hero configuration identity.</param>
    /// <returns>Whether that hero's battle resource contract is ready.</returns>
    public static bool BattleReady(int heroId)
    {
        return Excel.heroResourceConfig.TryGetValue(heroId, out var resource) && resource.BattleReady
            && Excel.fightModelConfig.ContainsKey(heroId) && Excel.blacksmithHeroConfig.ContainsKey(heroId);
    }

    /// <summary>Checks the separately installed world actor required for actual navigation and recovery.</summary>
    /// <param name="heroId">Actual hero configuration identity.</param>
    /// <returns>Whether a world actor is formally bound for that same identity.</returns>
    public static bool WorldReady(int heroId)
    {
        if (!Excel.heroResourceConfig.TryGetValue(heroId, out var resource) || !resource.WorldReady)
            return false;

        if (heroId == Excel.villageSettingConfig[1].HeroID)
            return true;

        return Excel.recruitHeroConfig.TryGetValue(heroId, out var hero) && hero.ActorID > 0
            && !string.IsNullOrEmpty(hero.Model) && !string.IsNullOrEmpty(hero.SkeletonPath);
    }
}
