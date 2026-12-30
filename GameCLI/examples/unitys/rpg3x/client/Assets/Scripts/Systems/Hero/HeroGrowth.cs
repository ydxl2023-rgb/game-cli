/// <summary>Resolve an authored growth row using a character template and its permanent level.</summary>
public static class HeroGrowth
{
    /// <summary>Number of level keys reserved per character template in propHeroGrowth.</summary>
    private const int levelStride = 1000;

    /// <summary>Read the same growth row for a saved hero and a roster entity.</summary>
    /// <param name="configurationId">Character template, independent of the roster identity.</param>
    /// <param name="level">Current permanent level.</param>
    /// <returns>Configured appetite, wages and permanent power targets.</returns>
    public static Config.HeroGrowth Get(int configurationId, int level)
    {
        return Config.Excel.heroGrowthConfig[configurationId * levelStride + level];
    }
}
