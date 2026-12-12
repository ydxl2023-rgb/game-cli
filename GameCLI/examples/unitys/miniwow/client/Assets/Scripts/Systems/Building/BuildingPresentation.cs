using System.Linq;

/// <summary>Formats original building data without owning progression or economic rules.</summary>
public static class BuildingPresentation
{
    /// <summary>Formats the original level and configured localized building name.</summary>
    /// <param name="buildingId">Original building identity.</param>
    /// <param name="level">Actual displayed level.</param>
    /// <returns>The original building panel title.</returns>
    public static string Title(int buildingId, int level)
    {
        if (!Config.Excel.homeBuildingConfig.TryGetValue(buildingId, out var definition))
            return CommonText.Get(Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING);

        return string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_LEVEL_NAME), level,
            CommonText.Get(definition.NameTextID));
    }

    /// <summary>Formats every aggregated material quantity in the next-level quote.</summary>
    /// <param name="village">Actual inventory and current building levels.</param>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>Actual costs with their affordability colors.</returns>
    public static string Costs(HomeVillageEntity village, int buildingId)
    {
        var costs = village.buildings.GetUpgradeCosts(buildingId);

        return string.Join(" / ", costs.Select(cost =>
        {
            string quantity = costs.Length == 1 ? cost.amount.ToString()
                : string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_MATERIAL_COST),
                    CommonText.Get(Config.Excel.homeBuildingItemConfig[cost.itemId].NameTextID), cost.amount);

            return "<color=" + (village.Count(cost.itemId) >= cost.amount ? "#FFF5E4" : "#FD2B2B")
                + ">" + quantity + "</color>";
        }));
    }

    /// <summary>Projects actual unmet prerequisites in their original configured order.</summary>
    /// <param name="village">Authoritative condition owners.</param>
    /// <param name="tasks">Actual claimed chapter tasks.</param>
    /// <param name="buildingId">Original building identity.</param>
    /// <returns>Localized descriptions of the unmet conditions.</returns>
    public static string Requirements(HomeVillageEntity village, TaskCollectionEntity tasks, int buildingId)
    {
        return string.Join("\n", village.buildings.GetUpgradeRequirements(buildingId)
            .Where(condition => !village.IsBuildingRequirementMet(condition, tasks))
            .Select(Requirement));
    }

    /// <summary>Uses the original condition description imported with its parameter.</summary>
    /// <param name="condition">Actual configured feature or level requirement.</param>
    /// <returns>The configured localized requirement, including the original context.</returns>
    public static string Requirement(Config.HomeBuildingCondition condition)
    {
        if (condition.DescriptionTextID != 0)
            return CommonText.Get(condition.DescriptionTextID);

        switch ((HomeBuildingConditionType)condition.Type)
        {
            case HomeBuildingConditionType.ChapterTask:
                return string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT),
                    Config.Excel.taskConfig[condition.Value].Name);
            case HomeBuildingConditionType.GuildLevel:
                return string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_REQUIREMENT),
                    CommonText.Get(Config.Excel.homeSettlementConfig[condition.Value].NameTextID));
            default:
                return CommonText.Get(Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING);
        }
    }

    /// <summary>Maps a current transaction refusal to its existing or configured localized feedback.</summary>
    /// <param name="status">Entity-owned validation result.</param>
    /// <returns>The appropriate stable CommonText identity.</returns>
    public static int Rejection(BuildingUpgradeStatus status)
    {
        switch (status)
        {
            case BuildingUpgradeStatus.Unavailable:
                return Config.Excel.TEXT_BUILDING_NOT_AVAILABLE;
            case BuildingUpgradeStatus.MissingConfiguration:
                return Config.Excel.TEXT_BUILDING_CONFIGURATION_MISSING;
            case BuildingUpgradeStatus.MaximumLevel:
                return Config.Excel.TEXT_BUILDING_MAXIMUM;
            default:
                return Config.Excel.TEXT_BUILDING_UPGRADE_REJECTED;
        }
    }
}
